using System;
using System.Collections.Generic;
using System.Globalization;
using ForsakenLords.Core;
using ForsakenLords.Persistence;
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

    public enum CommandPingKind { Move, AttackMove, AttackTarget, Gather }
    public enum PendingOrderCursorKind { Move, AttackMove, Patrol, Bombard }

    public struct CommandPingFx
    {
        public Vector2 Pos;
        public Color Color;
        public CommandPingKind Kind;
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
        public float DropFromAir;
        public bool IsXeno;
        public bool IsHeavyOrHero;
        public bool HitGround;
        public float Age;
        public const float Duration = 1.35f;
    }

    public struct SkyBeamFx
    {
        public Vector2 Pos;
        public Color Color;
        public float Delay;
        public float Life;
        public float MaxLife;
        public bool ImpactFired;
    }

    public struct BladeHurricaneFx
    {
        public Vector2 Pos;
        public float Radius;
        public Color Color;
        public float Life;
        public float MaxLife;
    }

    public struct ArrowFanFx
    {
        public Vector2 Pos;
        public float BaseAngle;
        public Color Color;
        public float Life;
        public float MaxLife;
    }

    public struct BuildingRuinAnim
    {
        public Vector2 Pos;
        public Vector2 Size;
        public bool IsXeno;
        public float Life;
        public float MaxLife;
    }

    public sealed class FallingTreeAnim
    {
        public Sprite2D Sprite = null!;
        public Vector2 BasePos;
        public float FallSign;
        public float BaseScale;
        public float Age;
        public const float Duration = 0.65f;
    }

    public struct LightningArcFx
    {
        public Vector2 A;
        public Vector2 B;
        public Color CoreColor;
        public Color GlowColor;
        public float Life;
        public float MaxLife;
    }

    public struct RainRippleFx
    {
        public Vector2 Pos;
        public float Life;
        public float MaxLife;
    }

    public struct WeatherParticle
    {
        public Vector2 Offset; // Offset relative to camera viewport center
        public Vector2 Vel;
        public float Size;
        public float Phase;
        public float Len;
    }

    public struct DragonBreathFx
    {
        public Vector2 Origin;
        public Vector2 Target;
        public int ShooterId;
        public float Life;
        public float MaxLife;
    }

    public struct ScorchPatchFx
    {
        public Vector2 Pos;
        public float Radius;
        public bool IsAcid;
        public float Life;
        public float MaxLife;
    }

    public struct DeathStainFx
    {
        public Vector2 Pos;
        public float Radius;
        public byte Kind; // 0=Crown crimson-earth, 1=Xeno bio-ichor, 2=Hero/Boss arcane-gold ash
        public float Life;
        public float MaxLife;
    }

    public struct AmbientCritter
    {
        public Vector2 Pos;
        public Vector2 Home;
        public Vector2 Vel;
        public float Timer;
        public float Phase;
        public float HopPhase;
        public float FacingSign; // +1 right, -1 left (persistent when idle!)
        public byte Kind; // 0=Sheep, 1=Deer, 2=Raven, 3=BioBeetle
        public bool Fleeing;
    }

    public sealed class UnitAnimState
    {
        public float WheelAngle;
        public float WingPhase;
        public int LastWingSign = 1;
        public Vector2 LastPos;
        public bool HasLastPos;
        public float SpawnPopTimer = 0.32f;
        public float VisualFacing;
        public bool HasVisualFacing;
        public bool FacingFlipH;
        public float FlyLift;
        public float DustTimer;
        public Vector2 VisualOffset;
        public bool ShowingBackSprite;
        public bool FacingNorth;
        public float VisualBank;
        public float WalkBlend;
        public float WalkCycleDist;
        public int WalkDirRow;
        public int WalkFrameCol;
        public bool UsingWalkSheet;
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
        private static readonly Color[] _volcanicStonePalette =
        {
            new(0.34f, 0.29f, 0.30f),
            new(0.28f, 0.24f, 0.25f),
            new(0.31f, 0.26f, 0.28f),
            new(0.25f, 0.22f, 0.23f)
        };
        private static readonly Color[] _ashlarStonePalette =
        {
            new(0.38f, 0.37f, 0.34f),
            new(0.33f, 0.32f, 0.30f),
            new(0.36f, 0.35f, 0.32f),
            new(0.30f, 0.30f, 0.28f)
        };
        private SimulationWorld? _world;
        private Image? _terrainImage;
        private ImageTexture? _terrainTex;
        private Image? _splatImage;
        private ImageTexture? _splatTex;
        private Image? _lavaMaskImage;
        private ImageTexture? _lavaMaskTex;
        private Sprite2D? _terrainSprite;
        private ShaderMaterial? _terrainMat;
        private Image? _fogImage;
        private ImageTexture? _fogTex;
        private byte[] _fogBytes = Array.Empty<byte>();
        private float _fogSyncCooldown;
        private Sprite2D? _fogSprite;
        private ShaderMaterial? _fogMat;
        public event Action? OnThunderStrike;
        public event Action<bool>? OnWingFlap;
        private Font? _fontBold;

        private Node2D? _spriteLayer;
        private TopFxCanvas? _topFxLayer;
        private OverFogBeaconCanvas? _overFogBeaconLayer;
        private CanvasModulate? _dayNightMod;

        private ShaderMaterial? _sharedForestMat;
        private ShaderMaterial? _sharedGrassMat;
        private byte[] _terrainBytes = Array.Empty<byte>();
        private readonly Dictionary<int, Sprite2D> _unitSprites = new();
        private readonly Dictionary<int, ShaderMaterial?> _unitMats = new();
        private struct UnitDynShaderState
        {
            public float SwayAmp, BreathAmp, Bank, AnimMode, WalkAmp, ActionSwing, HitFlash, HealFlash, EmissiveBoost, WindGust;
            public Vector4 UvRect;
        }
        private struct BldgDynShaderState
        {
            public float BreathAmp, HitFlash, BuildPct, Damage, WindGust;
            public bool SeenConstructed;
            public int SeenKeepTier;
            public TowerUpgradeMode SeenTowerMode;
        }
        private readonly Dictionary<int, (FactionId Faction, FactionId Local, bool Colorblind, bool Emissive, uint EmissiveRgba)> _unitShaderCache = new();
        private readonly Dictionary<int, UnitDynShaderState> _unitDynShaderCache = new();
        private readonly Dictionary<int, Sprite2D> _buildingSprites = new();
        private readonly Dictionary<int, ShaderMaterial?> _buildingMats = new();
        private readonly Dictionary<int, (FactionId Faction, FactionId Local, bool Colorblind, bool Emissive, uint EmissiveRgba)> _buildingShaderCache = new();
        private readonly Dictionary<int, BldgDynShaderState> _buildingDynShaderCache = new();
        private readonly Dictionary<int, float> _buildingSmokeTimers = new();
        private readonly Dictionary<(int tx, int ty), (Sprite2D Sprite, Vector2 BasePos)> _propSpritesByTile = new();
        private readonly Dictionary<(int tx, int ty), float> _propShakeTimers = new();
        private readonly Dictionary<int, float> _hitStopTimers = new();
        private readonly Dictionary<int, bool> _hitStopFired = new();
        private readonly List<Sprite2D> _propSprites = new();
        private readonly List<Sprite2D> _decorSprites = new();
        private readonly List<Sprite2D> _stumpSprites = new();
        private const int PropChunkTiles = 16;
        private readonly Dictionary<(int cx, int cy), List<Sprite2D>> _propChunks = new();
        private readonly HashSet<(int cx, int cy)> _visiblePropChunks = new();
        private (int x0, int y0, int x1, int y1) _lastPropChunkRange = (-999, -999, -999, -999);
        private readonly List<FallingTreeAnim> _fallingTrees = new();
        private readonly List<RainRippleFx> _rainRipples = new();
        private static readonly string[] _sealedRelicLabels =
        {
            "SEALED (0)", "SEALED (1)", "SEALED (2)", "SEALED (3)", "SEALED (4)",
            "SEALED (5)", "SEALED (6)", "SEALED (7)", "SEALED (8)", "SEALED (9)"
        };
        private readonly Dictionary<BuildingType, string> _dojoBadgeCache = new();
        private readonly Dictionary<(int Id, SquadOrderType Order, string Name), string> _squadZoneLabelCache = new();
        private int _lastFollowUnitId = -1;
        private string _lastFollowUnitName = "";
        private string _lastFollowTag = "RALLY";
        private readonly WeatherParticle[] _weatherPool = new WeatherParticle[120];
        private readonly AmbientCritter[] _critters = new AmbientCritter[48];
        private bool _crittersReady;
        private readonly List<int> _staleIds = new();
        private readonly HashSet<int> _seenUnitIds = new();
        private readonly List<Vector2> _placedLabels = new(16);
        private readonly Dictionary<int, (int Key, string Text)> _bldgHpTextCache = new();
        private readonly Dictionary<int, (int Key, string Text)> _bldgPillTextCache = new();
        private static readonly Dictionary<UnitType, string> _upperUnitNameCache = new();
        private static readonly Dictionary<string, string> _upperLabelCache = new(StringComparer.Ordinal);

        private static string GetCachedUpperUnitName(UnitType ut, bool truncate13 = false)
        {
            if (!_upperUnitNameCache.TryGetValue(ut, out var s))
            {
                s = ut == UnitType.Ballista ? "BALLISTA" : GameCatalog.GetUnit(ut).Name.ToUpperInvariant();
                _upperUnitNameCache[ut] = s;
            }
            return (truncate13 && s.Length > 13) ? s.Substring(0, 13) : s;
        }

        private static string GetCachedUpperLabel(string raw)
        {
            if (!_upperLabelCache.TryGetValue(raw, out var s))
            {
                s = raw.ToUpperInvariant();
                if (_upperLabelCache.Count < 128) _upperLabelCache[raw] = s;
            }
            return s;
        }

        // Pre-cached StringName uniform keys (zero per-frame C#->C++ StringName allocations)
        private static readonly StringName SnTime = new("u_time");
        private static readonly StringName SnSwayAmp = new("u_sway_amp");
        private static readonly StringName SnWindGust = new("u_wind_gust");
        private static readonly StringName SnBreathAmp = new("u_breath_amp");
        private static readonly StringName SnBank = new("u_bank");
        private static readonly StringName SnAnimMode = new("u_anim_mode");
        private static readonly StringName SnWingPhase = new("u_wing_phase");
        private static readonly StringName SnWalkPhase = new("u_walk_phase");
        private static readonly StringName SnWalkAmp = new("u_walk_amp");
        private static readonly StringName SnUvRect = new("u_uv_rect");
        private static readonly StringName SnActionSwing = new("u_action_swing");
        private static readonly StringName SnHitFlash = new("u_hit_flash");
        private static readonly StringName SnHealFlash = new("u_heal_flash");
        private static readonly StringName SnBuildPct = new("u_build_pct");
        private static readonly StringName SnBuildCol = new("u_build_col");
        private static readonly StringName SnUnbuiltCol = new("u_unbuilt_col");
        private static readonly StringName SnDamage = new("u_damage");
        private static readonly StringName SnDamageCol = new("u_damage_col");
        private static readonly StringName SnDissolve = new("u_dissolve");
        private static readonly StringName SnDissolveCol = new("u_dissolve_col");
        private static readonly StringName SnNight = new("u_night");
        private static readonly StringName SnTeamCol = new("u_team_col");
        private static readonly StringName SnTeamTint = new("u_team_tint");
        private static readonly StringName SnRimCol = new("u_rim_col");
        private static readonly StringName SnRimStrength = new("u_rim_strength");
        private static readonly StringName SnEmissiveCol = new("u_emissive_col");
        private static readonly StringName SnEmissiveBoost = new("u_emissive_boost");

        private Rect2 GetWorldCullRect(float padPx = 240f)
        {
            Rect2 vpRect = GetViewportRect();
            Transform2D inv = GetCanvasTransform().AffineInverse();
            Vector2 w0 = inv * vpRect.Position;
            Vector2 w1 = inv * vpRect.End;
            float minX = MathF.Min(w0.X, w1.X) - padPx;
            float minY = MathF.Min(w0.Y, w1.Y) - padPx;
            float maxX = MathF.Max(w0.X, w1.X) + padPx;
            float maxY = MathF.Max(w0.Y, w1.Y) + padPx;
            return new Rect2(minX, minY, maxX - minX, maxY - minY);
        }

        private readonly List<FloatingText> _floats = new();
        private readonly List<FxParticle> _particles = new();
        private readonly List<SpellRingFx> _spellRings = new();
        private readonly List<CommandPingFx> _commandPings = new();
        private readonly List<LightPillarFx> _pillars = new();
        private readonly List<SkyBeamFx> _skyBeams = new();
        private readonly List<BladeHurricaneFx> _hurricanes = new();
        private readonly List<ArrowFanFx> _arrowFans = new();
        private readonly List<LightningArcFx> _lightningArcs = new();
        private readonly List<CorpseAnim> _corpses = new();
        private readonly List<BuildingRuinAnim> _ruins = new();
        private readonly List<DragonBreathFx> _dragonBreaths = new();
        private readonly List<ScorchPatchFx> _scorchPatches = new();
        private readonly List<DeathStainFx> _deathStains = new();
        private readonly Dictionary<int, Sprite2D> _worldObjSprites = new();
        private readonly HashSet<int> _worldObjSeen = new();
        private readonly HashSet<int> _selectedUnitSet = new();
        private static readonly Vector2[] _creepRingBuf = new Vector2[33];
        private readonly Dictionary<int, UnitAnimState> _unitAnimStates = new();
        private readonly List<(int tx, int ty)> _staleProps = new();
        private readonly Dictionary<int, float> _unitAmbientTimers = new();

        // Action animation & living-world telemetry counters (read by RtsAiJudge)
        public int ActionPoseFramesRendered { get; private set; }
        public int WalkSheetFramesRendered { get; private set; }
        public int IdleMarkersRendered { get; private set; }
        public int SlashArcsRendered { get; private set; }
        public int CastBeamsRendered { get; private set; }
        public int CorpsesSpawned { get; private set; }
        public int TreeChopsShaken { get; private set; }
        public int BuildingFxPulses { get; private set; }
        public int DecorPropsPlaced { get; private set; }
        public int WeatherParticlesRendered { get; private set; }
        public int CosmeticHeroAura { get; set; }
        public int CosmeticKeepBanner { get; set; }
        public int CosmeticHeroSkin { get; set; }
        public bool ColorblindMode { get; set; }
        public int StumpsCreated { get; private set; }

        private float _animTime;
        private float _lastDmgTextTime;
        private float _lastCounterTextTime;
        private float _lastCritFxTime;
        private const int MaxScorchPatches = 48;
        private const int MaxSpellRings = 36;
        private const int MaxLightPillars = 16;
        private const int MaxLightningArcs = 24;
        private const int MaxCorpses = 24;
        private const int MaxRuins = 12;
        private const int MaxCommandPings = 16;
        private const int MaxSkyBeams = 24;
        private const int MaxHurricanes = 12;
        private const int MaxFallingTrees = 20;
        private const int MaxArrowFans = 16;
        private const int MaxDragonBreaths = 12;
        private const int MaxDeathStains = 32;
        private float _lightningAlpha;
        private float _lightningTimer = 11f;
        private float _rainRippleTimer;
        private float _currentWindGust = 0.35f;
        private readonly Dictionary<int, int> _lastStrideSign = new();
        public bool IsTitleDiorama { get; set; }
        public bool IsCutsceneActive { get; set; }
        public float TopHudSafePx { get; set; } = 74f;
        public FactionId LocalFaction { get; set; } = FactionId.Player;
        public bool RevealAllUnits { get; set; }
        private const int MaxParticles = 384;
        private readonly Random _fxRng = new(77);

        // UI state reflected in world space
        public int SelectedUnitId { get; set; } = -1;
        public List<int> SelectedUnitIds { get; } = new();
        public int SelectedBuildingId { get; set; } = -1;
        public int SelectedSquadId { get; set; } = -1;
        public bool ShowAllZones { get; set; }
        public int SquadZoneCirclesDrawnLastFrame { get; private set; }
        public BuildingType? PlacingBuildingType { get; set; }
        public Vector2 CursorWorldPos { get; set; }
        public SquadOrderType? PendingZoneOrder { get; set; }
        public bool PendingMoveMode { get; set; }
        public PendingOrderCursorKind? PendingOrderCursor { get; set; }
        public bool SuppressWorldHover { get; set; }
        public bool SuppressBuildingGhost { get; set; }
        public bool SuppressPendingReticle { get; set; }
        public int PendingRallyBuildingId { get; set; } = -1;
        public int PendingAssignSquadId { get; set; } = -1;
        public int HoveredAbilityHeroId { get; set; } = -1;
        public bool HoveredAbilityIsUlt { get; set; }

        public static readonly Color[] SquadColors =
        {
            new(0.96f, 0.78f, 0.24f), // Co. 1: Gold
            new(0.28f, 0.84f, 0.98f), // Co. 2: Cyan
            new(0.80f, 0.46f, 1.00f), // Co. 3: Violet
            new(0.36f, 0.94f, 0.56f), // Co. 4: Emerald
            new(1.00f, 0.48f, 0.36f), // Co. 5: Coral
            new(0.54f, 0.70f, 1.00f)  // Co. 6: Sky
        };

        // Deuteranopia/protanopia-safe cool palette (zero amber/gold/coral overlap with hostile orange/amber)
        public static readonly Color[] SquadColorsColorblind =
        {
            new(0.22f, 0.92f, 1.00f), // Co. 1: Bright Cyan
            new(0.42f, 0.72f, 1.00f), // Co. 2: Sky Blue
            new(0.30f, 0.52f, 1.00f), // Co. 3: Royal Blue
            new(0.18f, 0.88f, 0.84f), // Co. 4: Teal
            new(0.62f, 0.58f, 1.00f), // Co. 5: Periwinkle Indigo
            new(0.76f, 0.86f, 1.00f)  // Co. 6: Ice Lavender
        };

        public static Color GetSquadColor(int colorIndex, bool colorblind)
        {
            var pal = colorblind ? SquadColorsColorblind : SquadColors;
            return pal[(uint)colorIndex % (uint)pal.Length];
        }

        private Color GetSquadPaletteColor(int colorIndex) => GetSquadColor(colorIndex, ColorblindMode);

        private readonly Dictionary<int, (int Num, Color Col)> _localSquadLookup = new();
        private bool _frameAltShowBars;

        private void RebuildLocalSquadLookup()
        {
            _localSquadLookup.Clear();
            if (_world == null) return;
            int idx = 0;
            for (int i = 0; i < _world.Squads.Count; i++)
            {
                var sq = _world.Squads[i];
                if (sq.Faction != LocalFaction) continue;
                idx++;
                _localSquadLookup[sq.Id] = (idx, GetSquadPaletteColor(sq.ColorIndex));
            }
        }

        private int GetPlayerCompanyNumber(int squadId, out Color color)
        {
            if (squadId >= 0 && _localSquadLookup.TryGetValue(squadId, out var entry))
            {
                color = entry.Col;
                return entry.Num;
            }
            color = GetSquadPaletteColor(0);
            return 0;
        }

        private static readonly Color[] _champDiscCols =
        {
            new(1f, 0.28f, 0.24f, 1f),
            new(0.32f, 0.98f, 0.48f, 1f),
            new(0.34f, 0.84f, 1f, 1f)
        };
        private CanvasItemMaterial? _unshadedMat;

        private sealed partial class OverFogBeaconCanvas : Node2D
        {
            public WorldRenderer? OwnerRenderer;
            public override void _Draw() => OwnerRenderer?.DrawOverFogObjectiveBeacons(this);
        }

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

            _unshadedMat = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
            _topFxLayer = new TopFxCanvas
            {
                Name = "TopFxLayer",
                ZIndex = 10,
                OwnerRenderer = this,
                Material = _unshadedMat
            };
            AddChild(_topFxLayer);

            if (SpriteVault.FantasySpriteShader != null)
            {
                _sharedForestMat = new ShaderMaterial { Shader = SpriteVault.FantasySpriteShader };
                _sharedForestMat.SetShaderParameter("u_sway_amp", 0.015f);
                _sharedForestMat.SetShaderParameter("u_sway_speed", 1.85f);
                _sharedForestMat.SetShaderParameter("u_breath_amp", 0.008f);
                _sharedForestMat.SetShaderParameter("u_rim_col", new Color(0.46f, 0.82f, 0.44f));
                _sharedForestMat.SetShaderParameter("u_rim_strength", 0.16f);

                _sharedGrassMat = new ShaderMaterial { Shader = SpriteVault.FantasySpriteShader };
                _sharedGrassMat.SetShaderParameter("u_sway_amp", 0.022f);
                _sharedGrassMat.SetShaderParameter("u_sway_speed", 2.9f);
                _sharedGrassMat.SetShaderParameter("u_breath_amp", 0.0f);
                _sharedGrassMat.SetShaderParameter("u_rim_col", new Color(0.55f, 0.88f, 0.42f));
                _sharedGrassMat.SetShaderParameter("u_rim_strength", 0.12f);
            }

            InitWeatherPool();
        }

        private void InitWeatherPool()
        {
            for (int i = 0; i < _weatherPool.Length; i++)
            {
                _weatherPool[i] = new WeatherParticle
                {
                    Offset = new Vector2((float)(_fxRng.NextDouble() - 0.5) * 1650f, (float)(_fxRng.NextDouble() - 0.5) * 980f),
                    Vel = new Vector2(-120f - (float)_fxRng.NextDouble() * 80f, 520f + (float)_fxRng.NextDouble() * 240f),
                    Size = 1.6f + (float)_fxRng.NextDouble() * 2.2f,
                    Phase = (float)(_fxRng.NextDouble() * Math.PI * 2.0),
                    Len = 14f + (float)_fxRng.NextDouble() * 14f
                };
            }
        }

        public void BindWorld(SimulationWorld world)
        {
            _world = world;
            _animTime = 0f;
            SelectedUnitId = -1;
            SelectedBuildingId = -1;
            SelectedSquadId = -1;
            HoveredAbilityHeroId = -1;
            HoveredAbilityIsUlt = false;
            SelectedUnitIds.Clear();
            _bldgHpTextCache.Clear();
            _bldgPillTextCache.Clear();
            _floats.Clear();
            _particles.Clear();
            _spellRings.Clear();
            _commandPings.Clear();
            _pillars.Clear();
            _skyBeams.Clear();
            _hurricanes.Clear();
            _arrowFans.Clear();
            _lightningArcs.Clear();
            _ruins.Clear();
            _dragonBreaths.Clear();
            _scorchPatches.Clear();
            _deathStains.Clear();
            ActionPoseFramesRendered = 0;
            WalkSheetFramesRendered = 0;
            IdleMarkersRendered = 0;
            SlashArcsRendered = 0;
            CastBeamsRendered = 0;
            CorpsesSpawned = 0;
            TreeChopsShaken = 0;
            BuildingFxPulses = 0;
            DecorPropsPlaced = 0;
            WeatherParticlesRendered = 0;
            StumpsCreated = 0;
            _rainRipples.Clear();
            _lightningAlpha = 0f;
            _lastStrideSign.Clear();
            ClearDynamicSprites();
            BakeTerrainTexture();
            _world.Map.FullTerrainRebuildNeeded = false;
            _world.Map.ChangedTiles.Clear();
            _world.Map.DepletedForestTiles.Clear();
            _world.Map.DepletedOreTiles.Clear();
            RebuildPropSprites();
            InitAmbientCritters();
            InitFogOverlay();
            SyncFogTexture(force: true);
        }

        public void ClearTransientFx()
        {
            _floats.Clear();
            _particles.Clear();
            _spellRings.Clear();
            _commandPings.Clear();
            _pillars.Clear();
            _skyBeams.Clear();
            _hurricanes.Clear();
            _arrowFans.Clear();
            _lightningArcs.Clear();
            _ruins.Clear();
            _dragonBreaths.Clear();
            _scorchPatches.Clear();
            _deathStains.Clear();
            foreach (var ft in _fallingTrees) ft.Sprite.QueueFree();
            foreach (var c in _corpses) c.Sprite.QueueFree();
            _fallingTrees.Clear();
            _corpses.Clear();
            _propShakeTimers.Clear();
            _hitStopTimers.Clear();
            _hitStopFired.Clear();
            _lightningAlpha = 0f;
            QueueRedraw();
            _topFxLayer?.QueueRedraw();
        }

        private void ClearDynamicSprites()
        {
            foreach (var sp in _unitSprites.Values) { sp.Material = null; sp.QueueFree(); }
            foreach (var sp in _buildingSprites.Values) { sp.Material = null; sp.QueueFree(); }
            foreach (var sp in _worldObjSprites.Values) sp.QueueFree();
            foreach (var sp in _propSprites) sp.QueueFree();
            foreach (var sp in _decorSprites) sp.QueueFree();
            foreach (var sp in _stumpSprites) sp.QueueFree();
            foreach (var ft in _fallingTrees) ft.Sprite.QueueFree();
            foreach (var c in _corpses) { c.Sprite.Material = null; c.Sprite.QueueFree(); }
            _unitSprites.Clear();
            _unitMats.Clear();
            _unitShaderCache.Clear();
            _unitDynShaderCache.Clear();
            _unitAmbientTimers.Clear();
            _unitAnimStates.Clear();
            _buildingSprites.Clear();
            _buildingMats.Clear();
            _buildingShaderCache.Clear();
            _buildingDynShaderCache.Clear();
            _buildingSmokeTimers.Clear();
            _worldObjSprites.Clear();
            _worldObjSeen.Clear();
            _selectedUnitSet.Clear();
            _propSpritesByTile.Clear();
            _propShakeTimers.Clear();
            _hitStopTimers.Clear();
            _hitStopFired.Clear();
            _propSprites.Clear();
            _decorSprites.Clear();
            _stumpSprites.Clear();
            _propChunks.Clear();
            _visiblePropChunks.Clear();
            _lastPropChunkRange = (-999, -999, -999, -999);
            _fallingTrees.Clear();
            _corpses.Clear();
        }

        public override void _ExitTree()
        {
            ClearDynamicSprites();
            if (_terrainSprite != null && GodotObject.IsInstanceValid(_terrainSprite)) _terrainSprite.Material = null;
            if (_fogSprite != null && GodotObject.IsInstanceValid(_fogSprite)) _fogSprite.Material = null;
            _terrainMat = null;
            _fogMat = null;
            _world = null;
            base._ExitTree();
        }

        public void SpawnFloatingText(Vector2 pos, string text, Color color, float duration = 1.05f, int fontSize = 16)
        {
            if (string.IsNullOrEmpty(text)) return;
            // Clean any raw [ULT] brackets from display text
            string clean = text.Replace(" [ULT]", "");
            if (_floats.Count > 55) _floats.RemoveAt(0);
            // Anti-overlap stacker: bump vertically if another recent label sits nearby (width-aware for hero names)
            Vector2 p = pos;
            float myHalfW = MathF.Max(60f, clean.Length * 4.2f);
            for (int pass = 0; pass < 6; pass++)
            {
                bool collided = false;
                for (int i = 0; i < _floats.Count; i++)
                {
                    var o = _floats[i];
                    float minDx = myHalfW + MathF.Max(55f, o.Text.Length * 4.2f);
                    if (MathF.Abs(o.Position.X - p.X) < minDx && MathF.Abs(o.Position.Y - p.Y) < 25f)
                    {
                        p.Y = o.Position.Y - 25f;
                        collided = true;
                    }
                }
                if (!collided) break;
            }
            _floats.Add(new FloatingText
            {
                Position = p,
                Text = clean,
                Color = color,
                Life = duration,
                MaxLife = duration,
                FontSize = fontSize
            });
        }

        public void SpawnCommandPing(Vector2 worldPos, Color color, CommandPingKind kind = CommandPingKind.Move)
        {
            var ping = new CommandPingFx { Pos = worldPos, Color = color, Kind = kind, Life = 0.65f, MaxLife = 0.65f };
            if (_commandPings.Count < MaxCommandPings) _commandPings.Add(ping);
            else
            {
                int idx = 0;
                float minLife = _commandPings[0].Life;
                for (int i = 1; i < _commandPings.Count; i++)
                    if (_commandPings[i].Life < minLife) { minLife = _commandPings[i].Life; idx = i; }
                _commandPings[idx] = ping;
            }
            SpawnBurst(worldPos, color, 8, 56f, 2.8f, 0.42f);
        }

        private void AddScorchPatch(in ScorchPatchFx fx)
        {
            var ext = fx;
            if (ext.MaxLife < 12f)
            {
                const float persistMult = 6.0f;
                ext.Life *= persistMult;
                ext.MaxLife *= persistMult;
            }
            if (_scorchPatches.Count < MaxScorchPatches) { _scorchPatches.Add(ext); return; }
            int idx = 0;
            float minLife = _scorchPatches[0].Life;
            for (int i = 1; i < _scorchPatches.Count; i++)
                if (_scorchPatches[i].Life < minLife) { minLife = _scorchPatches[i].Life; idx = i; }
            _scorchPatches[idx] = ext;
        }

        private void AddSpellRing(in SpellRingFx fx)
        {
            if (_spellRings.Count < MaxSpellRings) { _spellRings.Add(fx); return; }
            int idx = 0;
            float minLife = _spellRings[0].Life;
            for (int i = 1; i < _spellRings.Count; i++)
                if (_spellRings[i].Life < minLife) { minLife = _spellRings[i].Life; idx = i; }
            _spellRings[idx] = fx;
        }

        private void AddLightPillar(in LightPillarFx fx)
        {
            if (_pillars.Count < MaxLightPillars) { _pillars.Add(fx); return; }
            int idx = 0;
            float minLife = _pillars[0].Life;
            for (int i = 1; i < _pillars.Count; i++)
                if (_pillars[i].Life < minLife) { minLife = _pillars[i].Life; idx = i; }
            _pillars[idx] = fx;
        }

        private void AddLightningArc(in LightningArcFx fx)
        {
            if (_lightningArcs.Count < MaxLightningArcs) { _lightningArcs.Add(fx); return; }
            int idx = 0;
            float minLife = _lightningArcs[0].Life;
            for (int i = 1; i < _lightningArcs.Count; i++)
                if (_lightningArcs[i].Life < minLife) { minLife = _lightningArcs[i].Life; idx = i; }
            _lightningArcs[idx] = fx;
        }

        private void AddSkyBeam(in SkyBeamFx fx)
        {
            if (_skyBeams.Count < MaxSkyBeams) { _skyBeams.Add(fx); return; }
            int idx = 0;
            float minLife = _skyBeams[0].Life;
            for (int i = 1; i < _skyBeams.Count; i++)
                if (_skyBeams[i].Life < minLife) { minLife = _skyBeams[i].Life; idx = i; }
            _skyBeams[idx] = fx;
        }

        private void AddHurricane(in BladeHurricaneFx fx)
        {
            if (_hurricanes.Count < MaxHurricanes) { _hurricanes.Add(fx); return; }
            int idx = 0;
            float minLife = _hurricanes[0].Life;
            for (int i = 1; i < _hurricanes.Count; i++)
                if (_hurricanes[i].Life < minLife) { minLife = _hurricanes[i].Life; idx = i; }
            _hurricanes[idx] = fx;
        }

        private void AddArrowFan(in ArrowFanFx fx)
        {
            if (_arrowFans.Count < MaxArrowFans) { _arrowFans.Add(fx); return; }
            int idx = 0;
            float minLife = _arrowFans[0].Life;
            for (int i = 1; i < _arrowFans.Count; i++)
                if (_arrowFans[i].Life < minLife) { minLife = _arrowFans[i].Life; idx = i; }
            _arrowFans[idx] = fx;
        }

        private void AddDragonBreath(in DragonBreathFx fx)
        {
            if (_dragonBreaths.Count < MaxDragonBreaths) { _dragonBreaths.Add(fx); return; }
            int idx = 0;
            float minLife = _dragonBreaths[0].Life;
            for (int i = 1; i < _dragonBreaths.Count; i++)
                if (_dragonBreaths[i].Life < minLife) { minLife = _dragonBreaths[i].Life; idx = i; }
            _dragonBreaths[idx] = fx;
        }

        private void AddDeathStain(in DeathStainFx fx)
        {
            if (_deathStains.Count < MaxDeathStains) { _deathStains.Add(fx); return; }
            int idx = 0;
            float minLife = _deathStains[0].Life;
            for (int i = 1; i < _deathStains.Count; i++)
                if (_deathStains[i].Life < minLife) { minLife = _deathStains[i].Life; idx = i; }
            _deathStains[idx] = fx;
        }

        private void SpawnBurst(Vector2 pos, Color col, int count, float speed, float size, float life, bool rise = false, bool ambient = false)
        {
            if (ambient && _particles.Count >= (MaxParticles * 3) / 4) return;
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

        private bool IsEventVisibleToLocal(SimEvent ev)
        {
            if (IsTitleDiorama || _world == null || ev.Faction == LocalFaction) return true;
            Int2 et = _world.Map.WorldToTile(ev.Position);
            if (_world.Map.GetFog(et.X, et.Y) == FogState.Visible) return true;
            if (ev.Kind == SimEventKind.BuildingDestroyed && _world.Map.GetFog(et.X, et.Y) != FogState.Unexplored) return true;
            if (ev.Kind == SimEventKind.AttackMagic && !string.IsNullOrEmpty(ev.Text))
            {
                var parts = ev.Text.Split('|');
                if (ev.Text.StartsWith("FIRE", StringComparison.Ordinal) && parts.Length >= 3
                    && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float tx)
                    && float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ty))
                {
                    Int2 tt = _world.Map.WorldToTile(new Vec2(tx, ty));
                    if (_world.Map.GetFog(tt.X, tt.Y) == FogState.Visible) return true;
                }
                else if ((ev.Text.StartsWith("LIGHTNING|", StringComparison.Ordinal) || ev.Text.StartsWith("BIOGLAIVE|", StringComparison.Ordinal)) && parts.Length >= 5
                    && float.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float lx2)
                    && float.TryParse(parts[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ly2))
                {
                    Int2 lt = _world.Map.WorldToTile(new Vec2(lx2, ly2));
                    if (_world.Map.GetFog(lt.X, lt.Y) == FogState.Visible) return true;
                }
            }
            return false;
        }

        public void ConsumeSimEvents(List<SimEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                if (!IsEventVisibleToLocal(ev)) continue;
                var p = new Vector2(ev.Position.X, ev.Position.Y);
                switch (ev.Kind)
                {
                    case SimEventKind.Damage:
                        if (ev.Text == "XENO_BLEED")
                        {
                            SpawnBurst(p + new Vector2(0, -8f), new Color(0.54f, 0.14f, 0.42f, 0.88f), 5, 42f, 3.4f, 0.62f);
                            SpawnBurst(p + new Vector2(0, -4f), new Color(0.32f, 0.90f, 0.30f, 0.72f), 2, 28f, 2.4f, 0.46f);
                        }
                        else SpawnBurst(p + new Vector2(0, -8), new Color(1f, 0.72f, 0.34f), 4, 62f, 2.8f, 0.32f);
                        if (ev.Text == "AMBUSH" && _animTime - _lastCounterTextTime > 0.75f)
                        {
                            _lastCounterTextTime = _animTime;
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 32f, Color = new Color(0.84f, 0.42f, 1f), Life = 0.26f, MaxLife = 0.26f });
                            SpawnBurst(p + new Vector2(0, -8f), new Color(0.88f, 0.44f, 1f), 6, 94f, 3.0f, 0.30f);
                            SpawnFloatingText(p + new Vector2(0f, -40f), "AMBUSH!", new Color(0.92f, 0.48f, 1f), 0.92f, 15);
                        }
                        else if (ev.Text == "HIGH_GROUND" && _animTime - _lastCounterTextTime > 0.75f)
                        {
                            _lastCounterTextTime = _animTime;
                            SpawnFloatingText(p + new Vector2(0f, -38f), "HIGH!", new Color(0.56f, 0.94f, 1f), 0.78f, 13);
                        }
                        else if (ev.Text == "COUNTER" && _animTime - _lastCounterTextTime > 0.75f)
                        {
                            _lastCounterTextTime = _animTime;
                            SpawnFloatingText(p + new Vector2(0f, -40f), "COUNTER!", new Color(1f, 0.88f, 0.30f), 0.85f, 13);
                        }
                        else if (ev.Text == "RESIST" && _animTime - _lastCounterTextTime > 0.75f)
                        {
                            _lastCounterTextTime = _animTime;
                            SpawnBurst(p + new Vector2(0, -8f), new Color(0.76f, 0.88f, 1f), 4, 68f, 2.3f, 0.24f);
                            SpawnFloatingText(p + new Vector2(0f, -38f), "RESIST", new Color(0.72f, 0.78f, 0.88f), 0.76f, 12);
                        }
                        if ((ev.Text == "COUNTER" || ev.Value >= 38f) && _animTime - _lastCritFxTime > 0.12f)
                        {
                            _lastCritFxTime = _animTime;
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = ev.Value >= 38f ? 30f : 24f, Color = new Color(1f, 0.84f, 0.28f), Life = 0.22f, MaxLife = 0.22f });
                            SpawnBurst(p + new Vector2(0, -8f), new Color(1f, 0.90f, 0.42f), 6, 104f, 2.8f, 0.26f);
                        }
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
                        if (ev.Text == "XENO_MELEE")
                        {
                            SpawnBurst(p + new Vector2(0, -8), new Color(0.52f, 0.98f, 0.28f), 4, 78f, 2.6f, 0.28f);
                            SpawnBurst(p + new Vector2(0, -8), new Color(0.70f, 0.26f, 0.92f), 2, 58f, 2.2f, 0.24f);
                        }
                        else SpawnBurst(p + new Vector2(0, -8), new Color(1f, 0.90f, 0.58f), 5, 80f, 2.4f, 0.25f);
                        break;
                    case SimEventKind.AttackRanged:
                        if (ev.Text == "SIEGE")
                        {
                            // Torsion bowstring release puff & brass/gold sparks at ballista launch
                            SpawnBurst(p + new Vector2(0, -10f), new Color(0.86f, 0.80f, 0.68f, 0.72f), 7, 68f, 3.8f, 0.42f, rise: true);
                            SpawnBurst(p + new Vector2(0, -8f), new Color(1f, 0.84f, 0.36f), 6, 95f, 2.8f, 0.30f);
                        }
                        else if (ev.Text == "SIEGE_HIT")
                        {
                            // Timber splinters, stone debris, iron sparks & crisp impact shockwave!
                            SpawnBurst(p + new Vector2(0, -6f), new Color(0.56f, 0.38f, 0.20f), 10, 128f, 3.6f, 0.56f);
                            SpawnBurst(p + new Vector2(0, -6f), new Color(0.76f, 0.74f, 0.70f, 0.85f), 8, 92f, 4.8f, 0.72f, rise: true);
                            SpawnBurst(p + new Vector2(0, -8f), new Color(1f, 0.78f, 0.30f), 9, 138f, 2.8f, 0.34f);
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = ev.Value > 1.2f ? 62f : 42f, Color = new Color(1f, 0.72f, 0.28f), Life = 0.36f, MaxLife = 0.36f });
                        }
                        else if (ev.Text == "TREBUCHET")
                        {
                            // Heavy counterweight release dust plume & iron creak sparks
                            SpawnBurst(p + new Vector2(0, -14f), new Color(0.82f, 0.76f, 0.64f, 0.78f), 10, 82f, 4.8f, 0.56f, rise: true);
                            SpawnBurst(p + new Vector2(0, -10f), new Color(1f, 0.76f, 0.28f), 7, 108f, 2.8f, 0.34f);
                        }
                        else if (ev.Text == "BOULDER_HIT")
                        {
                            // Trebuchet boulder crater: scorch patch, dust plume, rock shards & dual impact shockwaves!
                            AddScorchPatch(new ScorchPatchFx { Pos = p, Radius = 44f, Life = 3.0f, MaxLife = 3.0f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 86f, Color = new Color(1f, 0.78f, 0.36f), Life = 0.46f, MaxLife = 0.46f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 48f, Color = new Color(0.84f, 0.74f, 0.58f), Life = 0.32f, MaxLife = 0.32f });
                            SpawnBurst(p + new Vector2(0, -6f), new Color(0.52f, 0.46f, 0.38f), 14, 148f, 4.4f, 0.62f);
                            SpawnBurst(p + new Vector2(0, -4f), new Color(0.76f, 0.72f, 0.64f, 0.82f), 10, 88f, 6.2f, 0.90f, rise: true);
                            SpawnBurst(p + new Vector2(0, -8f), new Color(1f, 0.64f, 0.20f), 10, 128f, 3.2f, 0.36f);
                        }
                        else if (string.IsNullOrEmpty(ev.Text) || ev.Text is "ARROW" or "BOLT")
                        {
                            SpawnBurst(p + new Vector2(0, -10f), new Color(1f, 0.96f, 0.82f, 0.86f), 2, 54f, 2.0f, 0.18f, ambient: true);
                        }
                        break;
                    case SimEventKind.AttackMagic:
                        if (ev.Text != null && ev.Text.StartsWith("FIRE", StringComparison.Ordinal))
                        {
                            Vector2 targetPos = p + new Vector2(120f, 0f);
                            var parts = ev.Text.Split('|');
                            if (parts.Length >= 3
                                && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float tx)
                                && float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ty))
                            {
                                targetPos = new Vector2(tx, ty);
                            }
                            int shooterId = -1;
                            if (_world != null)
                            {
                                float bestD = 36f;
                                for (int ui = 0; ui < _world.Units.Count; ui++)
                                {
                                    var cand = _world.Units[ui];
                                    if (cand.IsAlive && (cand.Type == UnitType.Dragon || cand.Type == UnitType.EmberDrake) && cand.Faction == ev.Faction)
                                    {
                                        float dd = Vec2.Distance(cand.Position, ev.Position);
                                        if (dd < bestD) { bestD = dd; shooterId = cand.Id; }
                                    }
                                }
                            }
                            if (shooterId >= 0)
                            {
                                AddDragonBreath(new DragonBreathFx
                                {
                                    Origin = p + new Vector2(0, -34f),
                                    Target = targetPos,
                                    ShooterId = shooterId,
                                    Life = 0.62f,
                                    MaxLife = 0.62f
                                });
                                AddSpellRing(new SpellRingFx { Pos = targetPos, MaxRadius = 64f, Color = new Color(1f, 0.54f, 0.14f), Life = 0.44f, MaxLife = 0.44f });
                                SpawnBurst(p + new Vector2(0, -32f), new Color(1f, 0.72f, 0.22f), 14, 118f, 4.6f, 0.50f);
                                SpawnBurst(p + new Vector2(0, -34f), new Color(0.18f, 0.14f, 0.12f, 0.68f), 6, 48f, 5.2f, 0.85f, rise: true);
                            }
                            else
                            {
                                // Ground magma/fire impact (e.g. MagmaBehemoth) — avoid floating mid-air dragon breath cone
                                AddScorchPatch(new ScorchPatchFx { Pos = targetPos, Radius = 44f, Life = 2.8f, MaxLife = 2.8f });
                                AddSpellRing(new SpellRingFx { Pos = targetPos, MaxRadius = 68f, Color = new Color(1f, 0.46f, 0.10f), Life = 0.48f, MaxLife = 0.48f });
                                SpawnBurst(targetPos + new Vector2(0, -6f), new Color(1f, 0.62f, 0.16f), 14, 112f, 4.4f, 0.52f);
                                SpawnBurst(targetPos + new Vector2(0, -4f), new Color(0.22f, 0.16f, 0.14f, 0.68f), 6, 46f, 5.0f, 0.80f, rise: true);
                            }
                        }
                        else if (ev.Text == "SUNFIRE")
                        {
                            SpawnBurst(p + new Vector2(0, -14f), new Color(1f, 0.70f, 0.18f), 12, 86f, 3.8f, 0.44f);
                        }
                        else if (ev.Text != null && ev.Text.StartsWith("LIGHTNING|", StringComparison.Ordinal))
                        {
                            var lp = ev.Text.Split('|');
                            if (lp.Length >= 5
                                && float.TryParse(lp[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float lx1)
                                && float.TryParse(lp[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ly1)
                                && float.TryParse(lp[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float lx2)
                                && float.TryParse(lp[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float ly2))
                            {
                                AddLightningArc(new LightningArcFx { A = new Vector2(lx1, ly1 - 12f), B = new Vector2(lx2, ly2 - 12f), CoreColor = new Color(0.88f, 0.98f, 1f), GlowColor = new Color(0.32f, 0.80f, 1f), Life = 0.28f, MaxLife = 0.28f });
                                SpawnBurst(new Vector2(lx2, ly2 - 10f), new Color(0.58f, 0.92f, 1f), 8, 92f, 3.2f, 0.34f);
                            }
                        }
                        else if (ev.Text != null && ev.Text.StartsWith("BIOGLAIVE|", StringComparison.Ordinal))
                        {
                            var bp = ev.Text.Split('|');
                            if (bp.Length >= 5
                                && float.TryParse(bp[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float bx1)
                                && float.TryParse(bp[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float by1)
                                && float.TryParse(bp[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float bx2)
                                && float.TryParse(bp[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float by2))
                            {
                                AddLightningArc(new LightningArcFx { A = new Vector2(bx1, by1 - 12f), B = new Vector2(bx2, by2 - 12f), CoreColor = new Color(0.56f, 1f, 0.34f), GlowColor = new Color(0.68f, 0.24f, 0.96f), Life = 0.24f, MaxLife = 0.24f });
                                SpawnBurst(new Vector2(bx2, by2 - 10f), new Color(0.54f, 1f, 0.28f), 7, 84f, 3.0f, 0.30f);
                            }
                        }
                        else if (ev.Text == "ACID" || ev.Text == "ACID_HIT")
                        {
                            SpawnBurst(p + new Vector2(0, -8f), new Color(0.42f, 0.98f, 0.28f), 8, 68f, 3.2f, 0.42f);
                            if (ev.Text == "ACID_HIT" && ev.Value > 12f)
                                AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = ev.Value, Color = new Color(0.46f, 0.98f, 0.26f), Life = 0.34f, MaxLife = 0.34f });
                        }
                        else if (ev.Text == "FROST_HIT")
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 26f, Color = new Color(0.52f, 0.92f, 1f), Life = 0.28f, MaxLife = 0.28f });
                            SpawnBurst(p + new Vector2(0, -8f), new Color(0.62f, 0.96f, 1f), 7, 62f, 2.8f, 0.34f);
                        }
                        else if (ev.Text == "ARCANE_HIT")
                        {
                            SpawnBurst(p + new Vector2(0, -8f), new Color(0.48f, 0.78f, 1f), 6, 56f, 2.8f, 0.32f);
                        }
                        else if (ev.Text == "CLEAVE_HIT")
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(42f, ev.Value), Color = new Color(1f, 0.84f, 0.28f), Life = 0.28f, MaxLife = 0.28f });
                            SpawnBurst(p + new Vector2(0, -8f), new Color(1f, 0.88f, 0.36f), 7, 72f, 2.8f, 0.30f);
                        }
                        else if (ev.Text == "BILE_BURST")
                        {
                            AddScorchPatch(new ScorchPatchFx { Pos = p, Radius = 40f, IsAcid = true, Life = 3.2f, MaxLife = 3.2f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 96f, Color = new Color(0.46f, 1f, 0.22f), Life = 0.52f, MaxLife = 0.52f });
                            SpawnBurst(p + new Vector2(0, -10f), new Color(0.50f, 1f, 0.20f), 18, 128f, 4.4f, 0.58f);
                            SpawnBurst(p + new Vector2(0, -6f), new Color(0.42f, 0.16f, 0.56f, 0.90f), 10, 86f, 3.8f, 0.65f, rise: true);
                        }
                        else if (ev.Text == "CEREBRATE")
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 92f, Color = new Color(0.84f, 0.32f, 0.96f), Life = 0.50f, MaxLife = 0.50f });
                            SpawnBurst(p + new Vector2(0, -10f), new Color(0.88f, 0.36f, 1f), 14, 92f, 3.6f, 0.55f);
                        }
                        else if (ev.Text == "LIGHTNING")
                        {
                            SpawnBurst(p + new Vector2(0, -16f), new Color(0.62f, 0.94f, 1f), 8, 76f, 3.0f, 0.32f);
                        }
                        else if (ev.Text == "WARD")
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(140f, ev.Value), Color = new Color(0.42f, 0.92f, 1f), Life = 0.60f, MaxLife = 0.60f });
                            SpawnBurst(p + new Vector2(0, -8f), new Color(0.62f, 0.96f, 1f), 16, 72f, 3.2f, 0.68f, rise: true);
                        }
                        else
                        {
                            SpawnBurst(p + new Vector2(0, -10), ev.Text == "HEAL" ? new Color(0.42f, 1f, 0.74f) : new Color(0.48f, 0.88f, 1f), 6, 56f, 2.8f, 0.38f);
                        }
                        break;
                    case SimEventKind.GatherChop:
                        if (ev.Text == "XENO")
                            SpawnBurst(p + new Vector2(0, -6), new Color(0.50f, 0.96f, 0.30f), 4, 54f, 2.6f, 0.38f);
                        else
                            SpawnBurst(p + new Vector2(0, -6), new Color(0.66f, 0.44f, 0.20f), 4, 58f, 2.6f, 0.38f);
                        SpawnBurst(p + new Vector2(0, -24), new Color(0.28f, 0.64f, 0.26f), 4, 48f, 3.2f, 0.62f);
                        if (_world != null)
                        {
                            Int2 tt = _world.Map.WorldToTile(ev.Position);
                            _propShakeTimers[(tt.X, tt.Y)] = 0.28f;
                            TreeChopsShaken++;
                        }
                        break;
                    case SimEventKind.GatherMine:
                        SpawnBurst(p + new Vector2(0, -6), ev.Text == "XENO" ? new Color(0.62f, 0.98f, 0.36f) : new Color(1f, 0.86f, 0.28f), 6, 78f, 2.7f, 0.40f);
                        if (_world != null)
                        {
                            Int2 tt = _world.Map.WorldToTile(ev.Position);
                            _propShakeTimers[(tt.X, tt.Y)] = 0.22f;
                        }
                        break;
                    case SimEventKind.BuildHammer:
                        if (ev.Text == "XENO_MORPH")
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 64f, Color = new Color(0.58f, 0.96f, 0.34f), Life = 0.55f, MaxLife = 0.55f });
                            SpawnBurst(p, new Color(0.46f, 0.92f, 0.36f, 0.85f), 14, 72f, 4.2f, 0.65f, rise: true);
                        }
                        else SpawnBurst(p + new Vector2(0, -8), new Color(0.98f, 0.84f, 0.44f), 4, 62f, 2.6f, 0.34f);
                        BuildingFxPulses++;
                        break;
                    case SimEventKind.TowerFired:
                        if (ev.Text == "CANNON")
                        {
                            SpawnBurst(p, new Color(0.76f, 0.72f, 0.66f, 0.80f), 8, 66f, 4.4f, 0.44f, rise: true);
                            SpawnBurst(p, new Color(1f, 0.80f, 0.28f), 9, 108f, 3.4f, 0.30f);
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 32f, Color = new Color(1f, 0.72f, 0.24f), Life = 0.24f, MaxLife = 0.24f });
                        }
                        else if (ev.Text == "FROST")
                        {
                            SpawnBurst(p, new Color(0.46f, 0.90f, 1f), 8, 80f, 3.2f, 0.34f);
                            SpawnBurst(p, new Color(0.86f, 0.98f, 1f), 4, 54f, 2.2f, 0.28f, rise: true);
                        }
                        else if (ev.Text == "PLASMA")
                        {
                            SpawnBurst(p, new Color(0.78f, 0.38f, 1f), 9, 88f, 3.4f, 0.34f);
                            SpawnBurst(p, new Color(0.94f, 0.74f, 1f), 4, 62f, 2.2f, 0.26f);
                        }
                        else if (ev.Text == "ACID")
                            SpawnBurst(p, new Color(0.46f, 0.98f, 0.30f), 8, 78f, 3.2f, 0.32f);
                        else
                            SpawnBurst(p, new Color(1f, 0.84f, 0.36f), 6, 70f, 2.8f, 0.28f);
                        break;
                    case SimEventKind.OrderIssued:
                        {
                            string oTxt = ev.Text ?? "";
                            if (string.Equals(oTxt, "BOSS_TELEGRAPH_WARN", StringComparison.Ordinal))
                            {
                                if (_world == null || _world.Map.GetFog(_world.Map.WorldToTile(ev.Position).X, _world.Map.WorldToTile(ev.Position).Y) == FogState.Visible)
                                    AddSpellRing(new SpellRingFx
                                    {
                                        Pos = p,
                                        MaxRadius = ev.Value > 10f ? ev.Value : 86f,
                                        Color = ColorblindMode ? new Color(0.96f, 0.28f, 0.86f, 0.92f) : new Color(1f, 0.24f, 0.14f, 0.92f),
                                        Life = 0.72f,
                                        MaxLife = 0.72f
                                    });
                                break;
                            }
                            if (oTxt is "XENO_BURROW" or "XENO_UNBURROW")
                            {
                                bool isUnburrow = oTxt == "XENO_UNBURROW";
                                AddSpellRing(new SpellRingFx
                                {
                                    Pos = p,
                                    MaxRadius = isUnburrow ? 46f : 38f,
                                    Color = isUnburrow ? new Color(0.56f, 1f, 0.34f, 0.84f) : new Color(0.76f, 0.34f, 0.96f, 0.80f),
                                    Life = 0.42f,
                                    MaxLife = 0.42f
                                });
                                SpawnBurst(p + new Vector2(0f, 4f), new Color(0.36f, 0.24f, 0.16f, 0.92f), 9, 72f, 3.8f, 0.44f, rise: true);
                                SpawnBurst(p + new Vector2(0f, 2f), new Color(0.68f, 0.32f, 0.94f, 0.86f), 6, 56f, 2.8f, 0.38f, rise: true);
                                break;
                            }
                            if (oTxt.StartsWith("GUARDIAN_SEAL|", StringComparison.Ordinal))
                            {
                                Color wardCol = ColorblindMode ? new Color(0.96f, 0.34f, 0.88f, 0.90f) : new Color(1f, 0.28f, 0.24f, 0.90f);
                                AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 64f, Color = wardCol, Life = 0.56f, MaxLife = 0.56f });
                                SpawnBurst(p, wardCol, 10, 74f, 3.0f, 0.44f);
                                break;
                            }
                            if (oTxt.StartsWith("RELIC STORM:", StringComparison.Ordinal) || oTxt.StartsWith("SUPPLY_CACHE|", StringComparison.Ordinal))
                            {
                                Color dropCol = new(1f, 0.88f, 0.34f, 0.92f);
                                AddSkyBeam(new SkyBeamFx { Pos = p, Color = dropCol, Delay = 0f, Life = 0.68f, MaxLife = 0.68f });
                                AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 94f, Color = dropCol, Life = 0.62f, MaxLife = 0.62f });
                                SpawnBurst(p, dropCol, 14, 92f, 3.4f, 0.58f, rise: true);
                                break;
                            }
                            if (ev.Faction != LocalFaction
                                || oTxt.StartsWith("TUTORIAL_", StringComparison.Ordinal)
                                || oTxt.StartsWith("SURVIVAL_", StringComparison.Ordinal)
                                || oTxt.StartsWith("CONSUMABLE_", StringComparison.Ordinal)
                                || oTxt.StartsWith("RELIC_DROPPED", StringComparison.Ordinal)
                                || oTxt.StartsWith("WAR BLESSING", StringComparison.Ordinal)
                                || oTxt.StartsWith("EARLY_WAVE_", StringComparison.Ordinal)
                                || oTxt.StartsWith("FORSAKEN VANGUARD", StringComparison.Ordinal)
                                || oTxt.StartsWith("WAVE ", StringComparison.Ordinal)
                                || oTxt.StartsWith("REINFORCEMENTS:", StringComparison.Ordinal)
                                || oTxt.StartsWith("ALERT:", StringComparison.Ordinal)
                                || oTxt.StartsWith("HIVE MIND:", StringComparison.Ordinal)
                                || oTxt.StartsWith("IRON CROWN:", StringComparison.Ordinal)
                                || oTxt.StartsWith("CALL TO ARMS!", StringComparison.Ordinal)
                                || oTxt.Contains("Captured! (+8 Ore", StringComparison.Ordinal))
                                break;
                            CommandPingKind pKind = oTxt.Contains("Attack-Move", StringComparison.OrdinalIgnoreCase)
                                ? CommandPingKind.AttackMove
                                : (oTxt.Contains("ATTACK", StringComparison.OrdinalIgnoreCase)
                                    ? CommandPingKind.AttackTarget
                                    : (oTxt.Contains("GATHER", StringComparison.OrdinalIgnoreCase) || oTxt.Contains("MINE", StringComparison.OrdinalIgnoreCase) || oTxt.Contains("CHOP", StringComparison.OrdinalIgnoreCase) || oTxt.Contains("BUILD", StringComparison.OrdinalIgnoreCase) || oTxt.Contains("REPAIR", StringComparison.OrdinalIgnoreCase)
                                        ? CommandPingKind.Gather
                                        : CommandPingKind.Move));
                            Color oCol = pKind is CommandPingKind.AttackMove or CommandPingKind.AttackTarget
                                ? (ColorblindMode ? new Color(1f, 0.68f, 0.14f) : new Color(1f, 0.30f, 0.28f))
                                : (pKind == CommandPingKind.Gather || oTxt.Contains("RALLY", StringComparison.OrdinalIgnoreCase) || oTxt.Contains("CANCEL", StringComparison.OrdinalIgnoreCase)
                                    ? new Color(1f, 0.84f, 0.30f)
                                    : (oTxt.Contains("XENO", StringComparison.OrdinalIgnoreCase)
                                        ? (ColorblindMode ? new Color(0.56f, 0.68f, 1f) : new Color(0.84f, 0.36f, 0.98f))
                                        : (ColorblindMode ? new Color(0.22f, 0.92f, 1f) : new Color(0.38f, 0.98f, 0.52f))));
                            SpawnCommandPing(p, oCol, pKind);
                            break;
                        }
                    case SimEventKind.ResourceDeposit:
                        {
                            bool isDual = ev.Text.Contains("Timb", StringComparison.Ordinal) && ev.Text.Contains("Ore", StringComparison.Ordinal);
                            bool isTimber = !isDual && (ev.Text.EndsWith('T') || ev.Text.Contains("Timb", StringComparison.Ordinal));
                            Color rc = isDual ? new Color(0.82f, 0.96f, 0.44f) : (isTimber ? new Color(0.55f, 0.92f, 0.45f) : new Color(1f, 0.84f, 0.35f));
                            string unitSuffix = isTimber ? " Timb" : " Ore";
                            string displayText = isDual ? ev.Text : (ev.Text.Contains("CAMP")
                                ? $"+{(int)ev.Value} Ore CAMP"
                                : $"+{(int)ev.Value}{unitSuffix}");
                            bool coalesced = false;
                            // Coalesce rapid identical Keep/bounty resource-deposit popups within 0.35s
                            if (!isDual && !ev.Text.Contains("CAMP"))
                            {
                                for (int f = _floats.Count - 1; f >= 0; f--)
                                {
                                    var prev = _floats[f];
                                    if (prev.MaxLife - prev.Life <= 0.35f && prev.Text.StartsWith('+') && prev.Text.EndsWith(unitSuffix)
                                        && prev.Position.DistanceTo(p + new Vector2(0, -20)) < 96f)
                                    {
                                        var numPart = prev.Text.AsSpan(1, prev.Text.Length - 1 - unitSuffix.Length).Trim();
                                        if (int.TryParse(numPart, out int prevVal))
                                        {
                                            int nextVal = prevVal + (int)ev.Value;
                                            prev.Text = $"+{nextVal}{unitSuffix}";
                                            prev.Life = 1.15f;
                                            prev.MaxLife = 1.15f;
                                            coalesced = true;
                                            break;
                                        }
                                    }
                                }
                            }
                            if (!coalesced)
                                SpawnFloatingText(p + new Vector2(0, -20), displayText, rc, 1.15f);
                            SpawnBurst(p + new Vector2(0, -10), rc, 5, 44f, 2.5f, 0.48f);
                            break;
                        }
                    case SimEventKind.Heal:
                        SpawnFloatingText(p + new Vector2(0, -18), ev.Text, new Color(0.42f, 1f, 0.72f), 0.95f);
                        if (!string.IsNullOrEmpty(ev.Text) && ev.Text.Contains("SALVE", StringComparison.Ordinal))
                        {
                            Color svCol = new(0.32f, 0.98f, 0.62f);
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 158f, Color = svCol, Life = 0.65f, MaxLife = 0.65f });
                            AddLightPillar(new LightPillarFx { Pos = p, Color = svCol, Width = 40f, Life = 0.62f, MaxLife = 0.62f });
                            SpawnBurst(p + new Vector2(0, -10), svCol, 16, 92f, 3.6f, 0.66f, rise: true);
                        }
                        else
                            SpawnBurst(p + new Vector2(0, -10), new Color(0.42f, 1f, 0.74f), 6, 36f, 3.0f, 0.56f, rise: true);
                        break;
                    case SimEventKind.UnitEvolved:
                    case SimEventKind.UpgradeComplete:
                    case SimEventKind.BuildingComplete:
                        {
                            bool isXenoFx = (_world != null && _world.GetFaction(ev.Faction).Race == RaceId.XenoHive)
                                || (!string.IsNullOrEmpty(ev.Text) && (ev.Text.Contains("XENO", StringComparison.OrdinalIgnoreCase)
                                    || ev.Text.Contains("Lair", StringComparison.OrdinalIgnoreCase)
                                    || ev.Text.Contains("Apex", StringComparison.OrdinalIgnoreCase)
                                    || ev.Text.Contains("Bio-", StringComparison.OrdinalIgnoreCase)
                                    || ev.Text.Contains("Carapace", StringComparison.OrdinalIgnoreCase)));
                            Color priCol = isXenoFx ? new Color(0.50f, 0.98f, 0.30f) : new Color(1f, 0.86f, 0.36f);
                            Color secCol = isXenoFx ? new Color(0.78f, 0.34f, 1.0f) : new Color(1f, 0.68f, 0.22f);
                            bool isTierUp = ev.Kind == SimEventKind.UpgradeComplete && !string.IsNullOrEmpty(ev.Text)
                                && (ev.Text.Contains("Stronghold", StringComparison.OrdinalIgnoreCase)
                                    || ev.Text.Contains("Citadel", StringComparison.OrdinalIgnoreCase)
                                    || ev.Text.Contains("Lair", StringComparison.OrdinalIgnoreCase)
                                    || ev.Text.Contains("Apex", StringComparison.OrdinalIgnoreCase));
                            if (isTierUp)
                            {
                                AddLightPillar(new LightPillarFx { Pos = p, Color = priCol, Width = 64f, Life = 1.15f, MaxLife = 1.15f });
                                AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 155f, Color = priCol, Life = 0.82f, MaxLife = 0.82f });
                                SpawnBurst(p + new Vector2(0, -14), priCol, 20, 118f, 4.2f, 0.88f, rise: true);
                                SpawnBurst(p + new Vector2(0, -10), secCol, 12, 134f, 3.8f, 0.72f);
                                SpawnFloatingText(p + new Vector2(0, -68f), GetCachedUpperLabel(ev.Text), priCol, 1.55f, 18);
                            }
                            else
                            {
                                SpawnBurst(p + new Vector2(0, -10), priCol, 14, 88f, 3.8f, 0.68f);
                                if (ev.Kind == SimEventKind.UnitEvolved)
                                {
                                    SpawnBurst(p + new Vector2(0, -8), secCol, 8, 76f, 3.2f, 0.64f, rise: true);
                                    AddLightPillar(new LightPillarFx { Pos = p, Color = priCol, Width = 26f, Life = 0.56f, MaxLife = 0.56f });
                                }
                                else if (isXenoFx || ev.Kind == SimEventKind.BuildingComplete)
                                    SpawnBurst(p + new Vector2(0, -6), secCol, 6, 72f, 3.0f, 0.62f, rise: true);
                                if (ev.Kind == SimEventKind.BuildingComplete)
                                    AddLightPillar(new LightPillarFx { Pos = p, Color = priCol, Width = 34f, Life = 0.62f, MaxLife = 0.62f });
                                AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = ev.Kind == SimEventKind.BuildingComplete ? 110f : 72f, Color = priCol, Life = 0.56f, MaxLife = 0.56f });
                            }
                            break;
                        }
                    case SimEventKind.Promoted:
                    case SimEventKind.CommanderOrder:
                        {
                            bool isXenoEv = _world != null && _world.GetFaction(ev.Faction).Race == RaceId.XenoHive;
                            Color prPri = isXenoEv ? new Color(0.50f, 0.98f, 0.28f) : new Color(1f, 0.86f, 0.36f);
                            // Shown cleanly in top-center HUD toast lane so combat HP bars stay readable
                            SpawnBurst(p + new Vector2(0, -10), prPri, 14, 88f, 3.8f, 0.68f);
                            if (isXenoEv)
                                SpawnBurst(p + new Vector2(0, -8), new Color(0.78f, 0.34f, 1f), 6, 72f, 3.2f, 0.62f, rise: true);
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 78f, Color = prPri, Life = 0.56f, MaxLife = 0.56f });
                            if (ev.Kind == SimEventKind.CommanderOrder)
                                AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 118f, Color = prPri, Life = 0.72f, MaxLife = 0.72f });
                            if (ev.Kind == SimEventKind.Promoted && !string.IsNullOrEmpty(ev.Text)
                                && (ev.Text.Contains("Commander", StringComparison.OrdinalIgnoreCase)
                                    || ev.Text.Contains("Hero", StringComparison.OrdinalIgnoreCase)
                                    || ev.Text.Contains("Brood", StringComparison.OrdinalIgnoreCase)))
                            {
                                AddSkyBeam(new SkyBeamFx { Pos = p, Color = isXenoEv ? new Color(0.76f, 0.36f, 1f) : new Color(1f, 0.88f, 0.38f), Delay = 0f, Life = 0.64f, MaxLife = 0.64f });
                            }
                            break;
                        }
                    case SimEventKind.HeroAscended:
                    case SimEventKind.HeroLevelUp:
                        {
                            bool isEnemyHero = ev.Faction != LocalFaction;
                            bool isXenoEv = _world != null && _world.GetFaction(ev.Faction).Race == RaceId.XenoHive;
                            Color hTxtCol = isEnemyHero ? new Color(1f, 0.94f, 0.45f) : (isXenoEv ? new Color(0.60f, 1f, 0.42f) : new Color(1f, 0.94f, 0.45f));
                            Color hBurstCol = isEnemyHero ? new Color(1f, 0.30f, 0.24f) : (isXenoEv ? new Color(0.52f, 0.98f, 0.30f) : new Color(1f, 0.88f, 0.30f));
                            Color hRingCol = isEnemyHero ? new Color(1f, 0.26f, 0.24f) : (isXenoEv ? new Color(0.52f, 0.98f, 0.30f) : new Color(1f, 0.88f, 0.32f));
                            Color hPillarCol = isEnemyHero ? new Color(1f, 0.28f, 0.26f) : (isXenoEv ? new Color(0.78f, 0.34f, 1f) : new Color(1f, 0.88f, 0.36f));
                            SpawnFloatingText(p + new Vector2(0, -60), ev.Kind == SimEventKind.HeroLevelUp ? ev.Text : "ASCENDED!", hTxtCol, 1.45f, 17);
                            SpawnBurst(p + new Vector2(0, -12), hBurstCol, 22, 115f, 4.4f, 0.85f);
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 120f, Color = hRingCol, Life = 0.70f, MaxLife = 0.70f });
                            AddLightPillar(new LightPillarFx { Pos = p, Color = hPillarCol, Width = 48f, Life = 1.0f, MaxLife = 1.0f });
                            if (ev.Kind == SimEventKind.HeroLevelUp)
                                AddSkyBeam(new SkyBeamFx { Pos = p, Color = hTxtCol, Delay = 0f, Life = 0.72f, MaxLife = 0.72f });
                            break;
                        }
                    case SimEventKind.HeroAbilityCast:
                        if (ev.Text == "FIREBREATH" || ev.Text == "SUNFIRE_HIT")
                        {
                            bool isSunfire = ev.Text == "SUNFIRE_HIT";
                            AddScorchPatch(new ScorchPatchFx
                            {
                                Pos = p,
                                Radius = Math.Max(isSunfire ? 34f : 48f, ev.Value),
                                Life = isSunfire ? 2.4f : 4.2f,
                                MaxLife = isSunfire ? 2.4f : 4.2f
                            });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(54f, ev.Value * 1.25f), Color = isSunfire ? new Color(1f, 0.72f, 0.18f) : new Color(1f, 0.44f, 0.08f), Life = 0.52f, MaxLife = 0.52f });
                            SpawnBurst(p, new Color(1f, 0.58f, 0.12f), 20, 128f, 4.8f, 0.62f);
                            SpawnBurst(p, new Color(0.18f, 0.14f, 0.12f, 0.76f), 12, 68f, 6.8f, 1.15f, rise: true);
                            break;
                        }
                        bool isUlt = ev.Text.Contains("ULT");
                        bool isXenoCast = (_world != null && _world.GetFaction(ev.Faction).Race == RaceId.XenoHive)
                            || ev.Text.Contains("APEX FRENZY") || ev.Text.Contains("PLAGUE CLOUD") || ev.Text.Contains("BROOD SURGE")
                            || ev.Text.Contains("SWARM CALL") || ev.Text.Contains("HIVE_CALL") || ev.Text.Contains("HIVE_PULSE")
                            || ev.Text.Contains("CHITIN") || ev.Text.Contains("GLAIVE") || ev.Text.Contains("PSIONIC");
                        Color ultCol = isXenoCast ? new Color(0.56f, 0.98f, 0.30f) : new Color(1f, 0.78f, 0.28f);
                        Color ultSecCol = isXenoCast ? new Color(0.76f, 0.34f, 0.98f) : new Color(1f, 0.90f, 0.46f);
                        string? floatLbl = FormatFloatingAbilityText(ev.Text);
                        if (!string.IsNullOrEmpty(floatLbl))
                            SpawnFloatingText(p + new Vector2(0, -36), floatLbl, isUlt ? ultCol : new Color(0.75f, 0.94f, 1f), isUlt ? 1.65f : 1.35f, isUlt ? 20 : 16);
                        AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(80f, ev.Value), Color = isUlt ? ultCol : (isXenoCast ? new Color(0.56f, 0.96f, 0.34f) : new Color(0.45f, 0.88f, 1f)), Life = isUlt ? 0.75f : 0.55f, MaxLife = isUlt ? 0.75f : 0.55f });
                        SpawnBurst(p, isUlt ? ultCol : (isXenoCast ? new Color(0.68f, 0.36f, 0.96f) : new Color(0.55f, 0.92f, 1f)), isUlt ? 26 : 14, isUlt ? 150f : 120f, isUlt ? 4.4f : 3.6f, 0.62f);
                        if (ev.Text.Contains("CHITIN_SLAM"))
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 135f, Color = new Color(0.54f, 0.98f, 0.26f), Life = 0.60f, MaxLife = 0.60f });
                            SpawnBurst(p, new Color(0.68f, 0.28f, 0.94f), 16, 132f, 4.2f, 0.58f);
                        }
                        else if (ev.Text.Contains("PSIONIC_BILE"))
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 160f, Color = new Color(0.84f, 0.32f, 0.98f), Life = 0.64f, MaxLife = 0.64f });
                            SpawnBurst(p, new Color(0.52f, 1f, 0.26f), 18, 128f, 4.0f, 0.60f);
                        }
                        if (isUlt || ev.Text.Contains("WARHORN") || ev.Text.Contains("WAR_BANNER") || ev.Text.Contains("HIVE_CALL") || ev.Text.Contains("HIVE_PULSE"))
                            AddLightPillar(new LightPillarFx { Pos = p, Color = isXenoCast ? new Color(0.64f, 0.98f, 0.32f) : new Color(1f, 0.82f, 0.32f), Width = (ev.Text.Contains("WARHORN") || ev.Text.Contains("HIVE_PULSE")) ? 54f : 62f, Life = 0.88f, MaxLife = 0.88f });
                        if (isUlt)
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(136f, ev.Value * 1.45f), Color = ultSecCol, Life = 0.92f, MaxLife = 0.92f });
                        if (ev.Text.Contains("APEX FRENZY"))
                        {
                            AddHurricane(new BladeHurricaneFx { Pos = p, Radius = 110f, Color = new Color(0.58f, 1f, 0.30f), Life = 0.92f, MaxLife = 0.92f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 155f, Color = new Color(0.76f, 0.28f, 0.98f), Life = 0.72f, MaxLife = 0.72f });
                        }
                        else if (ev.Text.Contains("PLAGUE CLOUD"))
                        {
                            for (int pi = 0; pi < 3; pi++)
                            {
                                float pa = pi * Mathf.Tau / 3f;
                                AddScorchPatch(new ScorchPatchFx { Pos = p + new Vector2(MathF.Cos(pa) * 44f, MathF.Sin(pa) * 32f), Radius = 48f, IsAcid = true, Life = 4.2f, MaxLife = 4.2f });
                            }
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 200f, Color = new Color(0.46f, 1f, 0.24f), Life = 0.86f, MaxLife = 0.86f });
                            SpawnBurst(p, new Color(0.56f, 1f, 0.28f), 26, 132f, 4.4f, 0.72f, rise: true);
                        }
                        else if (ev.Text.Contains("BROOD SURGE"))
                        {
                            AddArrowFan(new ArrowFanFx { Pos = p, BaseAngle = (float)(_fxRng.NextDouble() * Math.PI * 2.0), Color = new Color(0.46f, 1f, 0.34f), Life = 0.65f, MaxLife = 0.65f });
                            AddLightPillar(new LightPillarFx { Pos = p, Color = new Color(0.76f, 0.32f, 0.98f), Width = 44f, Life = 0.75f, MaxLife = 0.75f });
                        }
                        else if (ev.Text.Contains("SWARM CALL"))
                        {
                            for (int si = 0; si < 4; si++)
                                AddSpellRing(new SpellRingFx { Pos = p + new Vector2((si - 1.5f) * 28f, 22f), MaxRadius = 46f, Color = new Color(0.68f, 0.34f, 0.98f), Life = 0.62f, MaxLife = 0.62f });
                        }
                        else if (ev.Text.Contains("CALL BANNER"))
                        {
                            for (int bi = 0; bi < 3; bi++)
                                AddLightPillar(new LightPillarFx { Pos = p + new Vector2((bi - 1) * 32f, 24f), Color = new Color(1f, 0.86f, 0.32f), Width = 28f, Life = 0.82f, MaxLife = 0.82f });
                        }
                        else if (ev.Text.Contains("STARFALL") || ev.Text.Contains("ASTRAL_STORM"))
                        {
                            for (int k = 0; k < 5; k++)
                            {
                                float ang = k * Mathf.Tau / 5f;
                                AddSkyBeam(new SkyBeamFx { Pos = p + new Vector2(MathF.Cos(ang) * 78f, MathF.Sin(ang) * 56f), Color = new Color(0.52f, 0.92f, 1f), Delay = k * 0.08f, Life = 0.52f, MaxLife = 0.52f });
                            }
                        }
                        else if (ev.Text.Contains("ARCHON_SLAM"))
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(120f, ev.Value * 1.15f), Color = new Color(0.48f, 0.86f, 1f), Life = 0.58f, MaxLife = 0.58f });
                            AddHurricane(new BladeHurricaneFx { Pos = p, Radius = Math.Max(84f, ev.Value * 0.78f), Color = new Color(0.48f, 0.90f, 1f), Life = 0.55f, MaxLife = 0.55f });
                        }
                        else if (ev.Text.Contains("HOLY_SMITE"))
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(108f, ev.Value), Color = new Color(1f, 0.92f, 0.44f), Life = 0.56f, MaxLife = 0.56f });
                            SpawnBurst(p, new Color(1f, 0.95f, 0.54f), 18, 98f, 3.8f, 0.62f, rise: true);
                        }
                        else if (ev.Text.Contains("METEOR"))
                        {
                            AddSkyBeam(new SkyBeamFx { Pos = p, Color = new Color(1f, 0.46f, 0.12f), Delay = 0f, Life = 0.42f, MaxLife = 0.42f });
                            AddScorchPatch(new ScorchPatchFx { Pos = p, Radius = Math.Max(52f, ev.Value * 0.65f), Life = 3.2f, MaxLife = 3.2f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(88f, ev.Value), Color = new Color(1f, 0.48f, 0.10f), Life = 0.58f, MaxLife = 0.58f });
                            SpawnBurst(p, new Color(1f, 0.52f, 0.12f), 22, 132f, 4.4f, 0.60f);
                        }
                        else if (ev.Text.Contains("BILE_NOVA") || ev.Text.Contains("BROODLINGS"))
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(96f, ev.Value), Color = new Color(0.46f, 0.96f, 0.28f), Life = 0.60f, MaxLife = 0.60f });
                            SpawnBurst(p, new Color(0.68f, 0.32f, 0.94f), 18, 120f, 4.0f, 0.58f);
                        }
                        else if (ev.Text.Contains("TECTONIC_GORE"))
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(120f, ev.Value), Color = new Color(0.92f, 0.38f, 0.16f), Life = 0.62f, MaxLife = 0.62f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(68f, ev.Value * 0.56f), Color = new Color(1f, 0.82f, 0.28f), Life = 0.40f, MaxLife = 0.40f });
                            AddScorchPatch(new ScorchPatchFx { Pos = p, Radius = 58f, Life = 2.8f, MaxLife = 2.8f });
                            SpawnBurst(p, new Color(0.86f, 0.94f, 0.26f), 22, 138f, 4.4f, 0.58f);
                        }
                        else if (ev.Text.Contains("TRANSFUSE") || ev.Text.Contains("INJECT_LARVA"))
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(78f, ev.Value), Color = new Color(0.36f, 1f, 0.52f), Life = 0.58f, MaxLife = 0.58f });
                            SpawnBurst(p, new Color(0.46f, 1f, 0.42f), 16, 86f, 3.6f, 0.64f, rise: true);
                        }
                        else if (ev.Text.Contains("TOWN_PORTAL_DEPART"))
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(96f, ev.Value), Color = new Color(0.32f, 0.84f, 1f), Life = 0.72f, MaxLife = 0.72f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 56f, Color = new Color(1f, 0.88f, 0.36f), Life = 0.56f, MaxLife = 0.56f });
                            SpawnBurst(p, new Color(0.46f, 0.90f, 1f), 18, 92f, 3.6f, 0.70f, rise: true);
                        }
                        else if (ev.Text.Contains("TOWN_PORTAL"))
                        {
                            AddSkyBeam(new SkyBeamFx { Pos = p, Color = new Color(0.42f, 0.88f, 1f), Delay = 0f, Life = 0.72f, MaxLife = 0.72f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(120f, ev.Value), Color = new Color(1f, 0.88f, 0.34f), Life = 0.76f, MaxLife = 0.76f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 68f, Color = new Color(0.36f, 0.88f, 1f), Life = 0.58f, MaxLife = 0.58f });
                            SpawnBurst(p, new Color(0.58f, 0.94f, 1f), 22, 108f, 3.6f, 0.72f, rise: true);
                        }
                        else if (ev.Text.Contains("IGNITE"))
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(120f, ev.Value), Color = new Color(1f, 0.38f, 0.08f), Life = 0.62f, MaxLife = 0.62f });
                            SpawnBurst(p, new Color(1f, 0.64f, 0.16f), 24, 148f, 4.2f, 0.58f);
                        }
                        else if (ev.Text.Contains("CLEAVE") || ev.Text.Contains("AVATAR"))
                        {
                            AddHurricane(new BladeHurricaneFx { Pos = p, Radius = Math.Max(90f, ev.Value * 0.85f), Color = new Color(1f, 0.86f, 0.32f), Life = ev.Text.Contains("AVATAR") ? 0.95f : 0.55f, MaxLife = ev.Text.Contains("AVATAR") ? 0.95f : 0.55f });
                        }
                        else if (ev.Text.Contains("ACID_VOLLEY"))
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(95f, ev.Value), Color = new Color(0.46f, 0.96f, 0.24f), Life = 0.52f, MaxLife = 0.52f });
                            SpawnBurst(p, new Color(0.56f, 0.98f, 0.26f), 16, 128f, 3.8f, 0.48f);
                        }
                        else if (ev.Text.Contains("VOLLEY") || ev.Text.Contains("BARRAGE"))
                        {
                            AddArrowFan(new ArrowFanFx { Pos = p, BaseAngle = (float)(_fxRng.NextDouble() * Math.PI * 2.0), Color = new Color(0.45f, 1f, 0.68f), Life = 0.55f, MaxLife = 0.55f });
                        }
                        else if (ev.Text.Contains("MOLTEN_SLAM"))
                        {
                            float sr = Math.Max(110f, ev.Value);
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = sr, Color = new Color(1f, 0.38f, 0.08f), Life = 0.66f, MaxLife = 0.66f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = sr * 0.62f, Color = new Color(1f, 0.86f, 0.28f), Life = 0.44f, MaxLife = 0.44f });
                            AddScorchPatch(new ScorchPatchFx { Pos = p, Radius = Math.Max(56f, sr * 0.55f), Life = 3.8f, MaxLife = 3.8f });
                            SpawnBurst(p, new Color(1f, 0.54f, 0.12f), 24, 146f, 4.6f, 0.62f, rise: true);
                        }
                        else if (ev.Text.Contains("QUAKE_SLAM"))
                        {
                            float qr = Math.Max(104f, ev.Value);
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = qr, Color = new Color(0.76f, 0.58f, 0.34f), Life = 0.62f, MaxLife = 0.62f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = qr * 0.58f, Color = new Color(0.92f, 0.78f, 0.48f), Life = 0.40f, MaxLife = 0.40f });
                            AddScorchPatch(new ScorchPatchFx { Pos = p, Radius = Math.Max(48f, qr * 0.48f), Life = 3.2f, MaxLife = 3.2f });
                            SpawnBurst(p, new Color(0.68f, 0.54f, 0.36f), 20, 134f, 4.4f, 0.58f);
                        }
                        else if (ev.Text.Contains("PHASE_STRIKE"))
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(92f, ev.Value), Color = new Color(0.78f, 0.30f, 1f), Life = 0.58f, MaxLife = 0.58f });
                            AddLightPillar(new LightPillarFx { Pos = p, Color = new Color(0.72f, 0.28f, 1f), Width = 44f, Life = 0.72f, MaxLife = 0.72f });
                            SpawnBurst(p, new Color(0.86f, 0.46f, 1f), 18, 128f, 3.8f, 0.54f);
                        }
                        else if (ev.Text.Contains("GLAIVE_STORM"))
                        {
                            AddHurricane(new BladeHurricaneFx { Pos = p, Radius = Math.Max(96f, ev.Value * 0.90f), Color = new Color(0.56f, 1f, 0.32f), Life = 0.80f, MaxLife = 0.80f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(120f, ev.Value), Color = new Color(0.76f, 0.30f, 0.98f), Life = 0.64f, MaxLife = 0.64f });
                        }
                        else if (ev.Text.Contains("RALLY") || ev.Text.Contains("WARD_SCROLL"))
                        {
                            bool isWard = ev.Text.Contains("WARD_SCROLL");
                            Color bwCol = isWard ? new Color(0.36f, 0.90f, 1f) : new Color(1f, 0.86f, 0.30f);
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(136f, ev.Value), Color = bwCol, Life = 0.68f, MaxLife = 0.68f });
                            AddLightPillar(new LightPillarFx { Pos = p, Color = bwCol, Width = 46f, Life = 0.78f, MaxLife = 0.78f });
                            SpawnBurst(p, bwCol, 18, 86f, 3.6f, 0.68f, rise: true);
                        }
                        else if (ev.Text.Contains("MAGMA_NOVA"))
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(120f, ev.Value * 1.15f), Color = new Color(1f, 0.44f, 0.10f), Life = 0.65f, MaxLife = 0.65f });
                            SpawnBurst(p, new Color(1f, 0.56f, 0.14f), 20, 140f, 4.2f, 0.58f, rise: true);
                        }
                        else if (ev.Text == "CALL_TO_ARMS!")
                        {
                            Color bellCol = new(1f, 0.84f, 0.28f);
                            AddLightPillar(new LightPillarFx { Pos = p, Color = bellCol, Width = 58f, Life = 0.90f, MaxLife = 0.90f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 185f, Color = bellCol, Life = 0.78f, MaxLife = 0.78f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 112f, Color = new Color(1f, 0.94f, 0.58f), Life = 0.54f, MaxLife = 0.54f });
                            SpawnBurst(p, bellCol, 18, 96f, 3.6f, 0.70f, rise: true);
                        }
                        else if (ev.Text == "RELAY_CAPTURED!")
                        {
                            Color capCol = ev.Faction == LocalFaction
                                ? (isXenoCast ? new Color(0.76f, 0.38f, 1f) : new Color(0.32f, 0.88f, 1f))
                                : new Color(1f, 0.34f, 0.24f);
                            AddSkyBeam(new SkyBeamFx { Pos = p, Color = capCol, Delay = 0f, Life = 0.78f, MaxLife = 0.78f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(148f, ev.Value), Color = capCol, Life = 0.76f, MaxLife = 0.76f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 84f, Color = new Color(1f, 0.98f, 0.90f), Life = 0.50f, MaxLife = 0.50f });
                            SpawnBurst(p, capCol, 22, 118f, 3.8f, 0.70f, rise: true);
                        }
                        else if (ev.Text.StartsWith("BLESSING:", StringComparison.Ordinal))
                        {
                            Color blsCol = new(0.92f, 0.72f, 1f);
                            AddSkyBeam(new SkyBeamFx { Pos = p, Color = blsCol, Delay = 0f, Life = 0.76f, MaxLife = 0.76f });
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 168f, Color = blsCol, Life = 0.72f, MaxLife = 0.72f });
                            SpawnBurst(p, new Color(1f, 0.88f, 0.44f), 20, 102f, 3.8f, 0.74f, rise: true);
                        }
                        else if (ev.Text.Contains("NOVA"))
                        {
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(110f, ev.Value * 1.15f), Color = new Color(0.68f, 0.96f, 1f), Life = 0.65f, MaxLife = 0.65f });
                        }
                        break;
                    case SimEventKind.RelicCollected:
                        SpawnFloatingText(p + new Vector2(0, -34), ev.Text, new Color(1f, 0.84f, 0.28f), 1.75f, 17);
                        SpawnBurst(p, new Color(1f, 0.88f, 0.36f), 16, 95f, 3.8f, 0.72f);
                        AddLightPillar(new LightPillarFx { Pos = p, Color = new Color(1f, 0.88f, 0.30f), Width = 32f, Life = 0.65f, MaxLife = 0.65f });
                        AddSkyBeam(new SkyBeamFx { Pos = p, Color = new Color(1f, 0.88f, 0.36f), Delay = 0f, Life = 0.62f, MaxLife = 0.62f });
                        var relicClaimRing = new SpellRingFx { Pos = p, MaxRadius = 92f, Color = new Color(1f, 0.88f, 0.34f), Life = 0.58f, MaxLife = 0.58f };
                        AddSpellRing(relicClaimRing);
                        break;
                    case SimEventKind.BuildingDestroyed:
                        {
                            float wTiles = 2f, hTiles = 2f;
                            string rawText = ev.Text ?? "";
                            bool isWardPylon = rawText.Contains("|WARD_PYLON", StringComparison.Ordinal);
                            string dimText = isWardPylon ? rawText.Substring(0, rawText.IndexOf('|')) : rawText;
                            var parts = dimText.Split('x');
                            if (dimText == "Bio-Creep Node") { wTiles = 1f; hTiles = 1f; }
                            else if (parts.Length == 2 && float.TryParse(parts[0], out float wt) && float.TryParse(parts[1], out float ht))
                            { wTiles = wt; hTiles = ht; }
                            bool isXenoBld = dimText == "Bio-Creep Node" || (_world != null && _world.GetFaction(ev.Faction).Race == RaceId.XenoHive) || GameCatalog.IsXenoBuilding((BuildingType)(int)MathF.Round(ev.Value));
                            var ruinFx = new BuildingRuinAnim
                            {
                                Pos = p,
                                Size = new Vector2(wTiles * WorldMap.TileSize, hTiles * WorldMap.TileSize),
                                IsXeno = isXenoBld,
                                Life = 2.6f,
                                MaxLife = 2.6f
                            };
                            if (_ruins.Count < MaxRuins) _ruins.Add(ruinFx);
                            else
                            {
                                int rIdx = 0;
                                float rMinLife = _ruins[0].Life;
                                for (int ri = 1; ri < _ruins.Count; ri++)
                                    if (_ruins[ri].Life < rMinLife) { rMinLife = _ruins[ri].Life; rIdx = ri; }
                                _ruins[rIdx] = ruinFx;
                            }
                            AddScorchPatch(new ScorchPatchFx
                            {
                                Pos = p,
                                Radius = Math.Max(36f, MathF.Max(wTiles, hTiles) * 22f),
                                IsAcid = isXenoBld,
                                Life = 5.5f,
                                MaxLife = 5.5f
                            });
                            if (isWardPylon)
                            {
                                AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 145f, Color = new Color(0.36f, 0.94f, 1f), Life = 0.78f, MaxLife = 0.78f });
                                AddLightPillar(new LightPillarFx { Pos = p, Color = new Color(0.45f, 0.94f, 1f), Width = 54f, Life = 0.95f, MaxLife = 0.95f });
                                SpawnBurst(p, new Color(0.48f, 0.96f, 1f), 22, 165f, 4.4f, 0.78f);
                                SpawnBurst(p, new Color(1f, 0.88f, 0.36f), 14, 130f, 3.8f, 0.72f, rise: true);
                                SpawnFloatingText(p + new Vector2(0, -44f), "WARD SHATTERED!", new Color(0.45f, 0.96f, 1f), 1.45f, 18);
                            }
                            else if (isXenoBld)
                            {
                                AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(82f, wTiles * 34f), Color = new Color(0.50f, 0.98f, 0.28f), Life = 0.64f, MaxLife = 0.64f });
                                SpawnBurst(p, new Color(0.44f, 0.14f, 0.56f, 0.92f), 22, 118f, 7.8f, 1.15f, rise: true);
                                SpawnBurst(p, new Color(0.50f, 0.98f, 0.24f), 18, 140f, 4.6f, 0.72f);
                            }
                            else
                            {
                                AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = Math.Max(82f, wTiles * 34f), Color = new Color(0.92f, 0.58f, 0.26f), Life = 0.64f, MaxLife = 0.64f });
                                SpawnBurst(p, new Color(0.28f, 0.25f, 0.22f, 0.92f), 26, 120f, 8.5f, 1.25f, rise: true);
                                SpawnBurst(p, new Color(0.56f, 0.44f, 0.32f), 16, 148f, 4.6f, 0.72f);
                                SpawnBurst(p, new Color(1f, 0.52f, 0.16f), 18, 135f, 4.8f, 0.65f);
                            }
                            break;
                        }
                    case SimEventKind.UnitDied:
                        {
                            ParseUnitDiedMeta(ev.Text, out UnitType dut, out _, out HeroLineage deadLineage, out _, out _);
                            bool isVoidDeath = dut is UnitType.VoidStalker or UnitType.VoidStinger;
                            bool isStormFlyer = dut == UnitType.GryphonRider;
                            bool isXenoDeath = dut is UnitType.Scytheling or UnitType.AcidSpitter or UnitType.Ravager
                                or UnitType.Mutalisk or UnitType.Cerebrate or UnitType.Drone
                                or UnitType.BileBomber or UnitType.SporeLurker or UnitType.BroodQueen
                                or UnitType.HiveLeviathan or UnitType.Broodlord;
                            bool isSiegeDeath = dut is UnitType.Ballista or UnitType.Catapult;
                            bool isCrystalDeath = dut == UnitType.CrystalBasilisk;
                            bool isStoneBone = dut is UnitType.ForestGolem or UnitType.BoneColossus or UnitType.MagmaBehemoth;
                            bool isDragonDeath = dut is UnitType.Dragon or UnitType.EmberDrake;
                            if (deadLineage != HeroLineage.None)
                            {
                                Color hFallCol = isXenoDeath ? new Color(0.76f, 0.36f, 1.0f) : new Color(1.0f, 0.88f, 0.42f);
                                AddLightPillar(new LightPillarFx { Pos = p, Color = hFallCol, Width = 30f, Life = 0.90f, MaxLife = 0.90f });
                                AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 92f, Color = hFallCol, Life = 0.68f, MaxLife = 0.68f });
                                SpawnBurst(p + new Vector2(0, -10), hFallCol, 14, 96f, 3.6f, 0.78f, rise: true);
                            }
                            if (isVoidDeath)
                            {
                                SpawnBurst(p + new Vector2(0, -6), new Color(0.76f, 0.34f, 1f), 11, 92f, 3.8f, 0.56f);
                                SpawnBurst(p + new Vector2(0, -6), new Color(0.36f, 0.94f, 1f), 7, 74f, 3.0f, 0.48f, rise: true);
                            }
                            else if (isStormFlyer)
                            {
                                SpawnBurst(p + new Vector2(0, -8), new Color(0.46f, 0.92f, 1f), 12, 108f, 3.6f, 0.52f);
                                SpawnBurst(p + new Vector2(0, -8), new Color(0.94f, 0.96f, 1f), 8, 66f, 3.2f, 0.62f, rise: true);
                            }
                            else if (isXenoDeath)
                            {
                                SpawnBurst(p + new Vector2(0, -6), new Color(0.46f, 0.96f, 0.24f), 9, 80f, 3.6f, 0.54f);
                                SpawnBurst(p + new Vector2(0, -6), new Color(0.66f, 0.26f, 0.88f), 6, 62f, 3.2f, 0.48f);
                                if (dut is UnitType.HiveLeviathan or UnitType.Broodlord or UnitType.BroodQueen or UnitType.Ravager or UnitType.SporeLurker)
                                {
                                    AddScorchPatch(new ScorchPatchFx
                                    {
                                        Pos = p,
                                        Radius = dut is UnitType.HiveLeviathan or UnitType.Broodlord ? 38f : 28f,
                                        IsAcid = true,
                                        Life = 3.2f,
                                        MaxLife = 3.2f
                                    });
                                }
                            }
                            else if (isSiegeDeath)
                            {
                                SpawnBurst(p + new Vector2(0, -6), new Color(0.56f, 0.38f, 0.20f), 10, 96f, 3.8f, 0.56f);
                                SpawnBurst(p + new Vector2(0, -6), new Color(1f, 0.78f, 0.32f), 6, 112f, 2.6f, 0.36f);
                            }
                            else if (isCrystalDeath)
                            {
                                SpawnBurst(p + new Vector2(0, -6), new Color(0.54f, 0.94f, 1f), 14, 108f, 4.0f, 0.58f);
                                SpawnBurst(p + new Vector2(0, -8), new Color(0.90f, 0.98f, 1f), 8, 86f, 3.0f, 0.50f, rise: true);
                                AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 64f, Color = new Color(0.54f, 0.94f, 1f), Life = 0.46f, MaxLife = 0.46f });
                            }
                            else if (isStoneBone)
                            {
                                SpawnBurst(p + new Vector2(0, -6), new Color(0.76f, 0.74f, 0.68f), 12, 86f, 4.2f, 0.58f);
                                if (dut == UnitType.MagmaBehemoth)
                                {
                                    SpawnBurst(p + new Vector2(0, -8), new Color(1f, 0.54f, 0.14f), 12, 112f, 4.0f, 0.68f, rise: true);
                                    AddScorchPatch(new ScorchPatchFx
                                    {
                                        Pos = p,
                                        Radius = 36f,
                                        IsAcid = false,
                                        Life = 3.4f,
                                        MaxLife = 3.4f
                                    });
                                }
                            }
                            else if (isDragonDeath)
                            {
                                SpawnBurst(p + new Vector2(0, -8), new Color(1f, 0.52f, 0.16f), 14, 98f, 4.4f, 0.60f, rise: true);
                                AddScorchPatch(new ScorchPatchFx
                                {
                                    Pos = p,
                                    Radius = 36f,
                                    IsAcid = false,
                                    Life = 3.4f,
                                    MaxLife = 3.4f
                                });
                            }
                            else
                                SpawnBurst(p + new Vector2(0, -6), new Color(0.88f, 0.32f, 0.28f), 10, 74f, 3.4f, 0.52f);
                            if (deadLineage != HeroLineage.None)
                            {
                                bool foeHero = ev.Faction != LocalFaction;
                                Color soulCol = foeHero ? new Color(0.94f, 0.30f, 0.48f) : new Color(1f, 0.90f, 0.44f);
                                var heroDeathPillar = new LightPillarFx { Pos = p, Color = soulCol, Width = 44f, Life = 0.95f, MaxLife = 0.95f };
                                AddLightPillar(heroDeathPillar);
                                AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 115f, Color = soulCol, Life = 0.68f, MaxLife = 0.68f });
                                SpawnBurst(p + new Vector2(0, -10), soulCol, 18, 92f, 3.8f, 0.85f, rise: true);
                            }
                            if (SimulationWorld.IsNeutralBoss(dut))
                            {
                                var bossDeathRing = new SpellRingFx { Pos = p, MaxRadius = 148f, Color = new Color(1f, 0.78f, 0.24f), Life = 0.78f, MaxLife = 0.78f };
                                AddSpellRing(bossDeathRing);
                                SpawnBurst(p + new Vector2(0, -10), new Color(1f, 0.84f, 0.32f), 22, 138f, 4.6f, 0.76f);
                                SpawnBurst(p + new Vector2(0, -10), new Color(0.32f, 0.28f, 0.26f, 0.86f), 14, 72f, 6.2f, 1.05f, rise: true);
                            }
                            SpawnCorpseFromEvent(p, ev.Faction, ev.Text);
                            break;
                        }
                    case SimEventKind.UnitTrained:
                        {
                            bool isXenoSpawn = (!string.IsNullOrEmpty(ev.Text) && ev.Text.StartsWith("XENO_", StringComparison.Ordinal))
                                || (_world != null && _world.GetFaction(ev.Faction).Race == RaceId.XenoHive);
                            Color trRingCol = isXenoSpawn ? new Color(0.50f, 0.98f, 0.30f, 0.80f) : new Color(1f, 0.88f, 0.38f, 0.78f);
                            Color trSparkCol = isXenoSpawn ? new Color(0.76f, 0.34f, 1f, 0.86f) : new Color(0.52f, 0.90f, 1f, 0.84f);
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = isXenoSpawn ? 42f : 38f, Color = trRingCol, Life = 0.42f, MaxLife = 0.42f });
                            SpawnBurst(p + new Vector2(0, -6), trRingCol, 6, 56f, 2.8f, 0.44f, rise: true);
                            SpawnBurst(p + new Vector2(0, -8), trSparkCol, 4, 48f, 2.4f, 0.40f, rise: true);
                            break;
                        }
                    case SimEventKind.SquadOrder:
                        {
                            if (ev.Faction != LocalFaction) break;
                            string sqTxt = ev.Text ?? "";
                            Color sqCol = sqTxt.Contains("Attack", StringComparison.OrdinalIgnoreCase)
                                ? (ColorblindMode ? new Color(1f, 0.68f, 0.14f, 0.90f) : new Color(1f, 0.32f, 0.26f, 0.90f))
                                : (sqTxt.Contains("Hunt", StringComparison.OrdinalIgnoreCase)
                                    ? new Color(1f, 0.72f, 0.25f, 0.88f)
                                    : (sqTxt.Contains("Hold", StringComparison.OrdinalIgnoreCase) || sqTxt.Contains("Gather", StringComparison.OrdinalIgnoreCase)
                                        ? new Color(0.34f, 0.88f, 1f, 0.88f)
                                        : new Color(1f, 0.86f, 0.36f, 0.88f)));
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 52f, Color = sqCol, Life = 0.48f, MaxLife = 0.48f });
                            SpawnBurst(p + new Vector2(0, -6), sqCol, 6, 62f, 2.8f, 0.42f);
                            break;
                        }
                    case SimEventKind.UnderAttack:
                        {
                            if (ev.Faction != LocalFaction) break;
                            bool isHighAlert = ev.Text is "KEEP" or "HERO" or "WORKERS";
                            Color uaCol = ColorblindMode ? new Color(1f, 0.66f, 0.14f, 0.92f) : new Color(1f, 0.26f, 0.20f, 0.90f);
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = isHighAlert ? 92f : 64f, Color = uaCol, Life = 0.64f, MaxLife = 0.64f });
                            if (isHighAlert)
                                AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 50f, Color = uaCol, Life = 0.44f, MaxLife = 0.44f });
                            break;
                        }
                    case SimEventKind.ObjectiveUpdated:
                        {
                            if (ev.Position.X <= 16f && ev.Position.Y <= 16f) break;
                            bool isXenoObj = _world != null && _world.GetFaction(LocalFaction).Race == RaceId.XenoHive;
                            Color objCol = isXenoObj ? new Color(0.52f, 0.98f, 0.34f) : new Color(1f, 0.88f, 0.34f);
                            AddSpellRing(new SpellRingFx { Pos = p, MaxRadius = 115f, Color = objCol, Life = 0.78f, MaxLife = 0.78f });
                            AddLightPillar(new LightPillarFx { Pos = p, Color = objCol, Width = 36f, Life = 0.78f, MaxLife = 0.78f });
                            SpawnBurst(p + new Vector2(0, -10), objCol, 14, 108f, 3.8f, 0.72f, rise: true);
                            break;
                        }
                }
            }
        }

        private static void ParseUnitDiedMeta(string meta, out UnitType ut, out OfficerRank rank, out HeroLineage lineage, out float facing, out LieutenantArchetype ltArch)
        {
            ut = UnitType.Footman;
            rank = OfficerRank.Soldier;
            lineage = HeroLineage.None;
            facing = 0f;
            ltArch = LieutenantArchetype.None;
            if (string.IsNullOrEmpty(meta)) return;
            var p = meta.Split('|');
            if (p.Length >= 4)
            {
                if (int.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ui) && Enum.IsDefined((UnitType)ui)) ut = (UnitType)ui;
                if (int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ri) && Enum.IsDefined((OfficerRank)ri)) rank = (OfficerRank)ri;
                if (int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int li) && Enum.IsDefined((HeroLineage)li)) lineage = (HeroLineage)li;
                if (float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedFacing) && float.IsFinite(parsedFacing)) facing = parsedFacing;
                if (p.Length >= 5 && int.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ai) && Enum.IsDefined((LieutenantArchetype)ai)) ltArch = (LieutenantArchetype)ai;
            }
        }

        private static readonly string[] _coDigits = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        private static readonly string[] _vetStars = { "", "*", "**", "***" };
        private static readonly string[] _heroLvLabels = { "LV.0", "LV.1", "LV.2", "LV.3", "LV.4", "LV.5", "LV.6", "LV.7", "LV.8", "LV.9", "LV.10" };

        private static void ResolveWalkSheetDir(UnitAnimState st, float dirX, float dirY, WalkSheetLayout layout, bool facingNorth, bool flipH, out int row, out bool outFlipH)
        {
            if (layout == WalkSheetLayout.FiveDir)
            {
                // Warcraft-2 5-direction sprite sheet: 0=S, 1=SE, 2=E, 3=NE, 4=N (mirror horizontally for W/SW/NW)
                if (dirY > 0.80f) { row = 0; outFlipH = false; }
                else if (dirY > 0.30f) { row = 1; outFlipH = dirX < 0f; }
                else if (dirY > -0.30f) { row = 2; outFlipH = dirX < 0f; }
                else if (dirY > -0.80f) { row = 3; outFlipH = dirX < 0f; }
                else { row = 4; outFlipH = false; }
                return;
            }
            if (layout == WalkSheetLayout.ThreeDir)
            {
                if (dirY < -0.42f) st.WalkDirRow = 2;
                else if (dirY > 0.38f) st.WalkDirRow = 0;
                else if (dirY > -0.22f && dirY < 0.20f) st.WalkDirRow = 1;
                row = st.WalkDirRow;
                outFlipH = flipH;
                return;
            }
            row = facingNorth ? 1 : 0;
            outFlipH = flipH;
        }

        private static float GetDesiredUnitSize(UnitType ut, bool isHero, bool isCommander, bool isLieutenant, bool isMounted)
        {
            float baseSize = ut switch
            {
                UnitType.Dragon => 104f,
                UnitType.GryphonRider or UnitType.Mutalisk => 84f,
                UnitType.Cerebrate => 86f,
                UnitType.HiveLeviathan => 102f,
                UnitType.BroodQueen => 82f,
                UnitType.ForestGolem => 94f,
                UnitType.EmberDrake => 98f,
                UnitType.VoidStalker => 88f,
                UnitType.BoneColossus => 104f,
                UnitType.MagmaBehemoth => 106f,
                UnitType.Broodlord => 102f,
                UnitType.CarapaceCharger => 76f,
                UnitType.PlasmaMantis => 68f,
                UnitType.ArtilleryBeetle => 84f,
                UnitType.WraithScreecher => 78f,
                UnitType.RoyalGuard => 74f,
                UnitType.VoidStinger => 66f,
                UnitType.CrystalBasilisk => 82f,
                UnitType.DireWolf => 58f,
                UnitType.Sapper => 60f,
                UnitType.Ravager => 78f,
                UnitType.SporeLurker => 74f,
                UnitType.BileBomber => 54f,
                UnitType.AcidSpitter => 64f,
                UnitType.Scytheling => 54f,
                UnitType.Drone => 56f,
                UnitType.Catapult => 86f,
                UnitType.Ballista => 74f,
                UnitType.Berserker => 64f,
                UnitType.Crossbowman => 60f,
                UnitType.Warlock => 60f,
                UnitType.KnightRider => 76f,
                UnitType.HorseArcher => 74f,
                UnitType.PaladinRider => 76f,
                UnitType.Champion => 68f,
                UnitType.Templar => 65f,
                UnitType.Warden => 63f,
                UnitType.Footman => 62f,
                UnitType.Spellbow => 60f,
                UnitType.Archer => 58f,
                UnitType.Acolyte => 60f,
                _ => 54f
            };
            if (isHero) return MathF.Min(114f, MathF.Max(baseSize * 1.08f, 78f));
            if (isCommander) return MathF.Min(110f, MathF.Max(baseSize * 1.05f, 76f));
            if (isLieutenant) return MathF.Min(108f, MathF.Max(baseSize * 1.04f, isMounted ? 80f : 70f));
            return baseSize;
        }

        private void SpawnCorpseFromEvent(Vector2 pos, FactionId faction, string meta)
        {
            if (_spriteLayer == null || _corpses.Count > 24) return;
            ParseUnitDiedMeta(meta, out UnitType ut, out OfficerRank rank, out HeroLineage lineage, out float facing, out LieutenantArchetype ltArch);

            Texture2D? tex = SpriteVault.ForCorpse(ut, rank, lineage, ltArch, faction);
            if (tex == null) return;
            var spec = GameCatalog.GetUnit(ut);
            ShaderMaterial? mat = SpriteVault.FantasySpriteShader != null
                ? new ShaderMaterial { Shader = SpriteVault.FantasySpriteShader }
                : null;
            if (mat != null)
            {
                mat.SetShaderParameter(SnSwayAmp, 0f);
                mat.SetShaderParameter(SnBreathAmp, 0f);
                mat.SetShaderParameter(SnHitFlash, 0.55f);
                mat.SetShaderParameter(SnDissolve, 0f);
                mat.SetShaderParameter(SnUvRect, new Vector4(0f, 0f, 1f, 1f));
                mat.SetShaderParameter(SnDissolveCol, spec.IsXeno ? new Color(0.46f, 0.96f, 0.24f, 1f) : new Color(0.95f, 0.42f, 0.14f, 1f));
                ApplyFactionShaderParams(mat, faction, LocalFaction, false, Colors.White, ColorblindMode);
            }

            float size = GetDesiredUnitSize(ut, lineage != HeroLineage.None, rank == OfficerRank.Commander, rank == OfficerRank.Lieutenant, spec.IsMounted);
            float baseScale = size / Math.Max(1, tex.GetWidth());
            float fallSign = MathF.Cos(facing) < 0f ? 1f : -1f;
            float airDrop = spec.IsFlying ? 28f : 0f;
            Vector2 startP = pos + new Vector2(0, 8f - airDrop);
            var sp = new Sprite2D
            {
                Texture = tex,
                Material = mat,
                Position = startP,
                Offset = new Vector2(0, -tex.GetHeight() * 0.445f),
                Scale = Vector2.One * baseScale,
                FlipH = MathF.Cos(facing) < -0.20f,
                TextureFilter = TextureFilterEnum.Linear,
                ZIndex = -1
            };
            _spriteLayer.AddChild(sp);
            CorpsesSpawned++;
            if (_corpses.Count >= MaxCorpses)
            {
                int oldIdx = 0;
                float maxAge = _corpses[0].Age;
                for (int ci = 1; ci < _corpses.Count; ci++)
                    if (_corpses[ci].Age > maxAge) { maxAge = _corpses[ci].Age; oldIdx = ci; }
                var old = _corpses[oldIdx];
                old.Sprite.Material = null;
                old.Sprite.QueueFree();
                _corpses.RemoveAt(oldIdx);
            }
            _corpses.Add(new CorpseAnim
            {
                Sprite = sp,
                Mat = mat,
                StartPos = startP,
                KnockDir = new Vector2(-MathF.Cos(facing), -MathF.Sin(facing)) * 18f,
                FallSign = fallSign,
                BaseScale = baseScale,
                DropFromAir = airDrop,
                IsXeno = spec.IsXeno,
                IsHeavyOrHero = lineage != HeroLineage.None || spec.MaxHp >= 220f || spec.IsMounted || spec.IsSiege
            });
        }

        public override void _Process(double delta)
        {
            float dt = (float)delta;
            _animTime += dt;
            if (_animTime > 3600f) _animTime -= 3600f;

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

            for (int i = _skyBeams.Count - 1; i >= 0; i--)
            {
                var sb = _skyBeams[i];
                if (sb.Delay > 0f) { sb.Delay -= dt; _skyBeams[i] = sb; continue; }
                sb.Life -= dt;
                if (!sb.ImpactFired && sb.Life <= sb.MaxLife * 0.25f)
                {
                    sb.ImpactFired = true;
                    AddSpellRing(new SpellRingFx { Pos = sb.Pos, MaxRadius = 56f, Color = sb.Color, Life = 0.42f, MaxLife = 0.42f });
                    SpawnBurst(sb.Pos, sb.Color, 10, 110f, 3.6f, 0.45f);
                }
                if (sb.Life <= 0f) _skyBeams.RemoveAt(i);
                else _skyBeams[i] = sb;
            }

            for (int i = _hurricanes.Count - 1; i >= 0; i--)
            {
                var h = _hurricanes[i];
                h.Life -= dt;
                if (h.Life <= 0f) _hurricanes.RemoveAt(i);
                else _hurricanes[i] = h;
            }

            for (int i = _arrowFans.Count - 1; i >= 0; i--)
            {
                var af = _arrowFans[i];
                af.Life -= dt;
                if (af.Life <= 0f) _arrowFans.RemoveAt(i);
                else _arrowFans[i] = af;
            }

            for (int i = _lightningArcs.Count - 1; i >= 0; i--)
            {
                var la = _lightningArcs[i];
                la.Life -= dt;
                if (la.Life <= 0f) _lightningArcs.RemoveAt(i);
                else _lightningArcs[i] = la;
            }

            for (int i = _dragonBreaths.Count - 1; i >= 0; i--)
            {
                var db = _dragonBreaths[i];
                db.Life -= dt;
                if (db.Life <= 0f) _dragonBreaths.RemoveAt(i);
                else _dragonBreaths[i] = db;
            }

            while (_scorchPatches.Count > 48) _scorchPatches.RemoveAt(0);
            for (int i = _scorchPatches.Count - 1; i >= 0; i--)
            {
                var spf = _scorchPatches[i];
                // Linger scorched craters & acid pools for ~12s while emitting embers/fumes only during initial 3.5s
                float decayScale = spf.Life < spf.MaxLife * 0.72f ? 0.25f : 1.0f;
                spf.Life -= dt * decayScale;
                if (spf.Life <= 0f) { _scorchPatches.RemoveAt(i); continue; }
                if (spf.Life > spf.MaxLife * 0.45f && _fxRng.NextDouble() < dt * 3.5)
                    SpawnBurst(spf.Pos + new Vector2((float)(_fxRng.NextDouble() - 0.5) * spf.Radius * 0.8f, (float)(_fxRng.NextDouble() - 0.5) * spf.Radius * 0.4f),
                        spf.IsAcid ? new Color(0.50f, 0.98f, 0.24f, 0.82f) : new Color(1f, 0.48f, 0.12f, 0.78f), 1, 34f, 2.4f, 0.55f, rise: true);
                _scorchPatches[i] = spf;
            }

            while (_deathStains.Count > 36) _deathStains.RemoveAt(0);
            for (int i = _deathStains.Count - 1; i >= 0; i--)
            {
                var ds = _deathStains[i];
                ds.Life -= dt;
                if (ds.Life <= 0f) _deathStains.RemoveAt(i);
                else _deathStains[i] = ds;
            }

            // Targeted pine-tree chop shudder & ore vein glint shake
            _staleProps.Clear();
            foreach (var kv in _propShakeTimers)
            {
                float rem = kv.Value - dt;
                if (_propSpritesByTile.TryGetValue(kv.Key, out var entry))
                {
                    if (rem > 0f)
                    {
                        float sway = MathF.Sin(rem * 52f) * 5.2f * (rem / 0.28f);
                        entry.Sprite.Position = entry.BasePos + new Vector2(sway, 0f);
                    }
                    else entry.Sprite.Position = entry.BasePos;
                }
                if (rem <= 0f) _staleProps.Add(kv.Key);
                else _propShakeTimers[kv.Key] = rem;
            }
            for (int i = 0; i < _staleProps.Count; i++) _propShakeTimers.Remove(_staleProps[i]);

            _staleIds.Clear();
            foreach (var kv in _hitStopTimers)
            {
                float rem = kv.Value - dt;
                if (rem <= 0f) _staleIds.Add(kv.Key);
                else _hitStopTimers[kv.Key] = rem;
            }
            for (int i = 0; i < _staleIds.Count; i++) _hitStopTimers.Remove(_staleIds[i]);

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
                if (t < 0.14f)
                {
                    // Stage 1: dramatic hit-stagger recoil
                    float st = t / 0.14f;
                    float arc = MathF.Sin(st * MathF.PI);
                    c.Sprite.Position = c.StartPos + c.KnockDir * (st * 0.22f) + new Vector2(0, -3.2f * arc);
                    c.Sprite.Rotation = -c.FallSign * 0.18f * arc;
                    c.Sprite.Scale = new Vector2(c.BaseScale * (1f + 0.06f * st), c.BaseScale * (1f - 0.06f * st));
                }
                else if (t < 0.44f)
                {
                    // Stage 2: accelerating gravity topple
                    float ft = (t - 0.14f) / 0.30f;
                    float easeFall = ft * ft * (3f - 2f * ft);
                    c.Sprite.Position = c.StartPos + c.KnockDir * (0.22f + easeFall * 0.78f) + new Vector2(0, easeFall * (6.5f + c.DropFromAir));
                    c.Sprite.Rotation = c.FallSign * easeFall * 1.38f;
                    c.Sprite.Scale = new Vector2(c.BaseScale * (1f + easeFall * 0.09f), c.BaseScale * (1f - easeFall * 0.24f));
                }
                else
                {
                    // Stage 3: ground impact, aftermath stain & micro-bounce settle
                    Vector2 impactPos = c.StartPos + c.KnockDir + new Vector2(0, 6.5f + c.DropFromAir);
                    if (!c.HitGround)
                    {
                        c.HitGround = true;
                        byte kind = c.IsHeavyOrHero ? (byte)2 : (c.IsXeno ? (byte)1 : (byte)0);
                        AddDeathStain(new DeathStainFx
                        {
                            Pos = impactPos,
                            Radius = c.IsHeavyOrHero ? 26f : 17f,
                            Kind = kind,
                            Life = 5.5f,
                            MaxLife = 5.5f
                        });
                        if (c.IsXeno)
                            SpawnBurst(impactPos, new Color(0.46f, 0.94f, 0.22f, 0.90f), 7, 68f, 3.0f, 0.48f);
                        else if (c.IsHeavyOrHero)
                        {
                            SpawnBurst(impactPos, new Color(1f, 0.80f, 0.30f, 0.92f), 9, 64f, 3.1f, 0.72f, rise: true);
                            SpawnBurst(impactPos, new Color(0.68f, 0.58f, 0.44f, 0.75f), 6, 78f, 3.4f, 0.50f);
                        }
                        else
                            SpawnBurst(impactPos, new Color(0.72f, 0.62f, 0.48f, 0.78f), 5, 58f, 2.8f, 0.44f);
                    }
                    if (t < 0.62f)
                    {
                        float bt = (t - 0.44f) / 0.18f;
                        float bounce = MathF.Sin(bt * MathF.PI) * (1f - bt);
                        c.Sprite.Position = impactPos + new Vector2(0, -3.8f * bounce);
                        c.Sprite.Rotation = c.FallSign * (1.38f - 0.09f * bounce);
                    }
                    else
                    {
                        c.Sprite.Position = impactPos;
                        c.Sprite.Rotation = c.FallSign * 1.38f;
                    }
                    c.Sprite.Scale = new Vector2(c.BaseScale * 1.09f, c.BaseScale * 0.76f);
                }
                if (c.Mat != null)
                {
                    c.Mat.SetShaderParameter(SnHitFlash, Math.Max(0f, 0.55f - t * 2.4f));
                    float dissolve = t > 0.56f ? Math.Clamp((t - 0.56f) / 0.44f, 0f, 1f) : 0f;
                    c.Mat.SetShaderParameter(SnDissolve, dissolve);
                }
            }

            for (int i = _fallingTrees.Count - 1; i >= 0; i--)
            {
                var ft = _fallingTrees[i];
                ft.Age += dt;
                if (ft.Age >= FallingTreeAnim.Duration)
                {
                    ft.Sprite.QueueFree();
                    _fallingTrees.RemoveAt(i);
                    continue;
                }
                float t = ft.Age / FallingTreeAnim.Duration;
                float ease = t * t;
                ft.Sprite.Rotation = ft.FallSign * ease * 1.42f;
                ft.Sprite.Position = ft.BasePos + new Vector2(ft.FallSign * ease * 18f, ease * 8f);
                ft.Sprite.Modulate = new Color(1f, 1f, 1f, Math.Clamp(1f - MathF.Max(0f, t - 0.35f) / 0.65f, 0f, 1f));
            }

            for (int i = _rainRipples.Count - 1; i >= 0; i--)
            {
                var rr = _rainRipples[i];
                rr.Life -= dt;
                if (rr.Life <= 0f) _rainRipples.RemoveAt(i);
                else _rainRipples[i] = rr;
            }

            if (_lightningAlpha > 0f) _lightningAlpha = Math.Max(0f, _lightningAlpha - dt * 3.8f);

            if (_world != null && _dayNightMod != null)
            {
                float nf = _world.NightFactor;
                Color dayCol = new(1.0f, 0.99f, 0.96f);
                Color nightCol = new(0.36f, 0.44f, 0.72f);
                Color baseCol = dayCol.Lerp(nightCol, nf);

                float wi = _world.WeatherIntensity;
                if (_world.CurrentWeather == WeatherKind.Rain && wi > 0.01f)
                    baseCol = baseCol.Lerp(baseCol * new Color(0.76f, 0.82f, 0.94f), wi * 0.65f);
                else if (_world.CurrentWeather == WeatherKind.Storm && wi > 0.01f)
                {
                    baseCol = baseCol.Lerp(baseCol * new Color(0.60f, 0.66f, 0.82f), wi * 0.80f);
                    _lightningTimer -= dt;
                    if (_lightningTimer <= 0f)
                    {
                        _lightningTimer = 9f + (float)_fxRng.NextDouble() * 7f;
                        _lightningAlpha = 0.60f;
                        OnThunderStrike?.Invoke();
                        if (_world != null)
                        {
                            float bx = Math.Clamp(_world.Map.WorldWidth * 0.25f + (float)_fxRng.NextDouble() * _world.Map.WorldWidth * 0.5f, 120f, _world.Map.WorldWidth - 120f);
                            float by = Math.Clamp(_world.Map.WorldHeight * 0.20f + (float)_fxRng.NextDouble() * _world.Map.WorldHeight * 0.6f, 120f, _world.Map.WorldHeight - 120f);
                            Int2 ltTile = _world.Map.WorldToTile(new Vec2(bx, by));
                            if (_world.Map.GetFog(ltTile.X, ltTile.Y) == FogState.Visible)
                                AddLightningArc(new LightningArcFx { A = new Vector2(bx - 36f, by - 360f), B = new Vector2(bx, by), Life = 0.26f, MaxLife = 0.26f });
                        }
                    }
                    if (_lightningAlpha > 0.01f)
                        baseCol = baseCol.Lerp(new Color(0.95f, 0.98f, 1.0f), _lightningAlpha * 0.65f);
                }
                else if (_world.CurrentWeather == WeatherKind.Misty && wi > 0.01f)
                    baseCol = baseCol.Lerp(new Color(0.84f, 0.90f, 0.94f), wi * 0.25f);

                // Clamp Night x Storm luminance floor so dark Xeno/Crown silhouettes remain readable on mobile
                baseCol = new Color(Math.Max(0.36f, baseCol.R), Math.Max(0.40f, baseCol.G), Math.Max(0.56f, baseCol.B), 1f);
                _dayNightMod.Color = baseCol;
                _currentWindGust = _world!.WindStrength * (0.76f + 0.34f * MathF.Sin(_animTime * 0.95f));
            }

            if (_sharedForestMat != null)
            {
                _sharedForestMat.SetShaderParameter(SnTime, _animTime);
                _sharedForestMat.SetShaderParameter(SnWindGust, _currentWindGust);
            }
            if (_sharedGrassMat != null)
            {
                _sharedGrassMat.SetShaderParameter(SnTime, _animTime);
                _sharedGrassMat.SetShaderParameter(SnWindGust, _currentWindGust * 1.15f);
            }
            if (_terrainMat != null)
            {
                _terrainMat.SetShaderParameter(SnTime, _animTime);
                _terrainMat.SetShaderParameter(SnNight, _world?.NightFactor ?? 0f);
            }
            if (_fogMat != null)
                _fogMat.SetShaderParameter(SnTime, _animTime);

            if (_world != null)
            {
                if (_fogSprite != null) _fogSprite.Visible = !IsTitleDiorama;
                if (_world.Map.FullTerrainRebuildNeeded)
                {
                    _world.Map.FullTerrainRebuildNeeded = false;
                    _world.Map.ChangedTiles.Clear();
                    _world.Map.DepletedForestTiles.Clear();
                    _world.Map.DepletedOreTiles.Clear();
                    BakeTerrainTexture();
                    RebuildPropSprites();
                }
                else if (_world.Map.TerrainDirty)
                {
                    ApplyIncrementalTerrainChanges();
                }
                if (_fogSyncCooldown > 0f) _fogSyncCooldown -= dt;
            if (_world.Map.FogDirty && _fogSyncCooldown <= 0f) SyncFogTexture();
                UpdateWeatherParticles(dt);
                UpdateAmbientCritters(dt);
                EmitAmbientUnitParticles(dt);
                EmitAmbientBuildingParticles(dt);
                SyncEntitySprites((float)delta);
                UpdatePropChunkVisibility();
            }

            QueueRedraw();
            _topFxLayer?.QueueRedraw();
            _overFogBeaconLayer?.QueueRedraw();
        }

        private void UpdateWeatherParticles(float dt)
        {
            if (_world == null) return;
            var w = _world.CurrentWeather;
            float wi = _world.WeatherIntensity;
            float speedMul = w == WeatherKind.Storm ? 1.38f : 1.0f;
            var cam = GetViewport().GetCamera2D();
            Vector2 visSpan = cam != null ? (GetViewportRect().Size / new Vector2(MathF.Max(0.25f, cam.Zoom.X), MathF.Max(0.25f, cam.Zoom.Y))) : new Vector2(1280f, 720f);
            float halfW = MathF.Max(860f, visSpan.X * 0.56f);
            float halfH = MathF.Max(520f, visSpan.Y * 0.56f);
            float spanW = halfW * 2f;
            float spanH = halfH * 2f;

            for (int i = 0; i < _weatherPool.Length; i++)
            {
                var wp = _weatherPool[i];
                if (w == WeatherKind.Rain || w == WeatherKind.Storm)
                {
                    wp.Offset += new Vector2(wp.Vel.X * speedMul * (0.65f + _currentWindGust * 0.55f), wp.Vel.Y * speedMul) * dt;
                }
                else if (w == WeatherKind.Misty)
                {
                    wp.Offset += new Vector2((24f + _currentWindGust * 20f) * dt, MathF.Sin(_animTime * 0.45f + wp.Phase) * 6f * dt);
                }
                else
                {
                    // Gentle firefly/pollen drift
                    wp.Offset += new Vector2(MathF.Cos(_animTime * 0.9f + wp.Phase) * 16f * dt + _currentWindGust * 10f * dt,
                                             MathF.Sin(_animTime * 1.25f + wp.Phase * 1.3f) * 12f * dt);
                }
                if (wp.Offset.Y > halfH) wp.Offset.Y -= spanH;
                if (wp.Offset.Y < -halfH) wp.Offset.Y += spanH;
                if (wp.Offset.X < -halfW) wp.Offset.X += spanW;
                if (wp.Offset.X > halfW) wp.Offset.X -= spanW;
                _weatherPool[i] = wp;
            }

            if ((w == WeatherKind.Rain || w == WeatherKind.Storm) && wi > 0.25f)
            {
                _rainRippleTimer -= dt;
                if (_rainRippleTimer <= 0f)
                {
                    _rainRippleTimer = w == WeatherKind.Storm ? 0.06f : 0.11f;
                    Vector2 camPos = cam?.Position ?? new Vector2(_world.Map.WorldWidth * 0.5f, _world.Map.WorldHeight * 0.5f);
                    Vector2 rp = camPos + new Vector2((float)(_fxRng.NextDouble() - 0.5) * spanW * 0.85f, (float)(_fxRng.NextDouble() - 0.5) * spanH * 0.85f);
                    if (_rainRipples.Count > 24) _rainRipples.RemoveAt(0);
                    _rainRipples.Add(new RainRippleFx { Pos = rp, Life = 0.45f, MaxLife = 0.45f });
                }
            }
        }

        private Color GetGroundStepDustColor(Vec2 worldPos, bool alreadyOnCreep, float alpha, out bool isVolcanicAsh)
        {
            isVolcanicAsh = false;
            if (_world == null) return new Color(0.70f, 0.60f, 0.44f, alpha);
            if (alreadyOnCreep
                || _world.IsOnFriendlyCreep(FactionId.Player, worldPos)
                || _world.IsOnFriendlyCreep(FactionId.Enemy, worldPos))
                return new Color(0.58f, 0.34f, 0.78f, alpha);
            var tilePos = _world.Map.WorldToTile(worldPos);
            var tile = _world.Map.GetTile(tilePos.X, tilePos.Y);
            if (tile == TileKind.Bridge)
                return new Color(0.76f, 0.76f, 0.78f, alpha * 0.85f);
            if (_world.Preset is MapPreset.ObsidianCaldera or MapPreset.CalderaRing)
            {
                isVolcanicAsh = true;
                return new Color(0.42f, 0.36f, 0.34f, alpha);
            }
            if (tile == TileKind.Dirt && (
                _world.Map.GetTile(tilePos.X - 1, tilePos.Y) == TileKind.Water ||
                _world.Map.GetTile(tilePos.X + 1, tilePos.Y) == TileKind.Water ||
                _world.Map.GetTile(tilePos.X, tilePos.Y - 1) == TileKind.Water ||
                _world.Map.GetTile(tilePos.X, tilePos.Y + 1) == TileKind.Water))
                return new Color(0.68f, 0.86f, 0.96f, alpha * 0.92f);
            return new Color(0.70f, 0.60f, 0.44f, alpha);
        }

        private void EmitAmbientUnitParticles(float dt)
        {
            if (_world == null) return;
            var map = _world.Map;
            Rect2 ambCull = GetWorldCullRect(200f);
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside) continue;
                if (!IsTitleDiorama && !ambCull.HasPoint(new Vector2(u.Position.X, u.Position.Y))) continue;
                if (!IsTitleDiorama && !RevealAllUnits && u.Faction != LocalFaction)
                {
                    Int2 ut = map.WorldToTile(u.Position);
                    if (map.GetFog(ut.X, ut.Y) != FogState.Visible || !_world.IsUnitDetected(u, LocalFaction)) continue;
                }

                bool moving = u.Velocity.Length() > 14f;
                bool working = u.State == UnitState.Gathering || u.State == UnitState.Building;
                bool retreating = u.State == UnitState.Retreating;
                bool isDragon = u.Type is UnitType.Dragon or UnitType.EmberDrake;
                bool isElemBoss = u.Type is UnitType.MagmaBehemoth or UnitType.CrystalBasilisk or UnitType.VoidStalker or UnitType.BoneColossus or UnitType.ForestGolem;
                if (!moving && !working && !isDragon && !isElemBoss) continue;

                float t = _unitAmbientTimers.TryGetValue(u.Id, out float prev) ? prev - dt : 0.1f;
                if (t > 0f) { _unitAmbientTimers[u.Id] = t; continue; }

                Vector2 p = new(u.Position.X, u.Position.Y);
                if (isDragon)
                {
                    // Trailing molten embers & ash sparks drifting behind Dragon's wings
                    _unitAmbientTimers[u.Id] = moving ? 0.14f : 0.28f;
                    Vector2 back = new(-MathF.Cos(u.FacingAngle), -MathF.Sin(u.FacingAngle));
                    SpawnBurst(p + back * 18f + new Vector2(0, -34f), new Color(1f, 0.56f, 0.16f, 0.88f), 1, 28f, 2.6f, 0.55f, rise: true, ambient: true);
                    if (moving)
                        SpawnBurst(p + back * 22f + new Vector2(0, -28f), new Color(0.28f, 0.22f, 0.22f, 0.44f), 1, 20f, 3.6f, 0.62f, rise: true, ambient: true);
                }
                else if (isElemBoss && !moving)
                {
                    _unitAmbientTimers[u.Id] = 0.38f;
                    Color eCol = u.Type switch
                    {
                        UnitType.MagmaBehemoth => new Color(1.0f, 0.50f, 0.12f, 0.85f),
                        UnitType.CrystalBasilisk => new Color(0.42f, 0.94f, 1.0f, 0.80f),
                        UnitType.VoidStalker => new Color(0.76f, 0.34f, 1.0f, 0.82f),
                        UnitType.BoneColossus => new Color(0.56f, 0.92f, 0.84f, 0.72f),
                        _ => new Color(0.72f, 0.96f, 0.42f, 0.74f)
                    };
                    Vector2 eOff = new((float)(_fxRng.NextDouble() - 0.5) * 28f, -14f - (float)_fxRng.NextDouble() * 14f);
                    SpawnBurst(p + eOff, eCol, 1, 24f, 2.6f, 0.62f, rise: true, ambient: true);
                }
                else if (moving && (u.Type == UnitType.Ballista || u.Type == UnitType.Catapult))
                {
                    // Twin wheel-track dust plumes (or aqua wakes in shallow water fords) behind rolling siege carriage
                    _unitAmbientTimers[u.Id] = 0.16f;
                    Int2 swt = _world.Map.WorldToTile(u.Position);
                    if (_world.Map.GetTile(swt.X, swt.Y) == TileKind.Water)
                    {
                        if (_rainRipples.Count < 32)
                            _rainRipples.Add(new RainRippleFx { Pos = p + new Vector2(0f, 8f), Life = 0.50f, MaxLife = 0.50f });
                        SpawnBurst(p + new Vector2(0f, 6f), new Color(0.76f, 0.94f, 1.0f, 0.78f), 2, 36f, 2.4f, 0.36f, rise: true, ambient: true);
                    }
                    else
                    {
                        Vector2 back = new(-MathF.Cos(u.FacingAngle), -MathF.Sin(u.FacingAngle));
                        Vector2 side = new(-back.Y, back.X);
                        Color trackCol = GetGroundStepDustColor(u.Position, u.OnCreep, 0.62f, out bool volcanic);
                        SpawnBurst(p + back * 14f + side * 12f + new Vector2(0, 8f), trackCol, 1, 22f, 3.0f, 0.44f, ambient: true);
                        SpawnBurst(p + back * 14f - side * 12f + new Vector2(0, 8f), trackCol, 1, 22f, 3.0f, 0.44f, ambient: true);
                        if (volcanic && _fxRng.Next(3) == 0)
                            SpawnBurst(p + back * 14f + new Vector2(0, 6f), new Color(1f, 0.56f, 0.16f, 0.78f), 1, 20f, 2.2f, 0.46f, rise: true, ambient: true);
                    }
                }
                else if (moving && u.Spec.IsMounted && (!u.IsHero || (SpriteVault.PreservesOwnHeroSilhouette(u.Type) && u.CampaignHeroId != CampaignHeroId.Kael)))
                {
                    bool heroKeepsHorse = !u.IsHero || (SpriteVault.PreservesOwnHeroSilhouette(u.Type) && u.CampaignHeroId != CampaignHeroId.Kael);
                    if (heroKeepsHorse)
                    {
                        // Rapid twin hoofbeat dust plumes (or aqua splashes in water fords) synced to cavalry gallop
                        _unitAmbientTimers[u.Id] = 0.11f;
                        Int2 cwt = _world.Map.WorldToTile(u.Position);
                        if (_world.Map.GetTile(cwt.X, cwt.Y) == TileKind.Water)
                        {
                            if (_rainRipples.Count < 32)
                                _rainRipples.Add(new RainRippleFx { Pos = p + new Vector2(0f, 8f), Life = 0.46f, MaxLife = 0.46f });
                            SpawnBurst(p + new Vector2(0f, 6f), new Color(0.78f, 0.95f, 1.0f, 0.80f), 2, 42f, 2.4f, 0.34f, rise: true, ambient: true);
                        }
                        else
                        {
                            Vector2 back = new(-MathF.Cos(u.FacingAngle), -MathF.Sin(u.FacingAngle));
                            Color hoofCol = GetGroundStepDustColor(u.Position, u.OnCreep, 0.68f, out bool volcanic);
                            SpawnBurst(p + back * 12f + new Vector2(0, 8f), hoofCol, 2, 34f, 3.2f, 0.42f, ambient: true);
                            if (volcanic && _fxRng.Next(3) == 0)
                                SpawnBurst(p + back * 12f + new Vector2(0, 6f), new Color(1f, 0.56f, 0.16f, 0.78f), 1, 22f, 2.2f, 0.48f, rise: true, ambient: true);
                        }
                    }
                }
                else if (moving && u.Spec.IsFlying)
                {
                    // Non-Dragon flyers emit airy wing/bio-spore wisps in flight instead of mid-air ground dust!
                    _unitAmbientTimers[u.Id] = 0.24f;
                    Vector2 back = new(-MathF.Cos(u.FacingAngle), -MathF.Sin(u.FacingAngle));
                    Color wispCol = u.Spec.IsXeno ? new Color(0.58f, 0.96f, 0.42f, 0.44f) : new Color(0.86f, 0.92f, 1f, 0.42f);
                    SpawnBurst(p + back * 14f + new Vector2(0, -28f), wispCol, 1, 22f, 2.4f, 0.42f, rise: true, ambient: true);
                }
                else if (moving && !u.Spec.IsFlying)
                {
                    // Synchronized footstep dust puffs at exact contact peaks (locked to walk-sheet contact frames when active!)
                    bool useSheetStep = _unitAnimStates.TryGetValue(u.Id, out var stepSt) && stepSt.UsingWalkSheet;
                    int strideSign;
                    if (useSheetStep)
                    {
                        int prevS = _lastStrideSign.TryGetValue(u.Id, out int ps) ? ps : 0;
                        strideSign = stepSt!.WalkFrameCol == 0 ? 1 : (stepSt.WalkFrameCol == 2 ? -1 : prevS);
                    }
                    else
                    {
                        strideSign = MathF.Sin(u.AnimPhase) >= 0f ? 1 : -1;
                    }
                    bool stepHit = strideSign != 0 && (!_lastStrideSign.TryGetValue(u.Id, out int prevSign) || prevSign != strideSign);
                    if (strideSign != 0) _lastStrideSign[u.Id] = strideSign;
                    if (stepHit)
                    {
                        _unitAmbientTimers[u.Id] = retreating ? 0.14f : 0.22f;
                        Int2 wt = _world.Map.WorldToTile(u.Position);
                        bool wading = _world.Map.GetTile(wt.X, wt.Y) == TileKind.Water;
                        if (wading)
                        {
                            if (_rainRipples.Count < 32)
                                _rainRipples.Add(new RainRippleFx { Pos = p + new Vector2(0f, 8f), Life = 0.48f, MaxLife = 0.48f });
                            SpawnBurst(p + new Vector2(0f, 6f), new Color(0.78f, 0.94f, 1.0f, 0.78f), 2, 34f, 2.2f, 0.34f, rise: true, ambient: true);
                        }
                        else
                        {
                            Vector2 back = new(-MathF.Cos(u.FacingAngle), -MathF.Sin(u.FacingAngle));
                            Color stepCol = GetGroundStepDustColor(u.Position, u.OnCreep, 0.62f, out bool volcanic);
                            SpawnBurst(p + back * 8f + new Vector2(0, 8), stepCol, retreating ? 2 : 1, 24f, 2.8f, 0.38f, ambient: true);
                            if (volcanic && _fxRng.Next(4) == 0)
                                SpawnBurst(p + back * 8f + new Vector2(0, 6f), new Color(1f, 0.56f, 0.16f, 0.78f), 1, 18f, 2.1f, 0.44f, rise: true, ambient: true);
                        }
                    }
                    else _unitAmbientTimers[u.Id] = 0.05f;
                }
                else if (u.State == UnitState.Gathering && u.TargetTile.HasValue)
                {
                    _unitAmbientTimers[u.Id] = 0.45f;
                    Color chip = _world.Map.GetTile(u.TargetTile.Value.X, u.TargetTile.Value.Y) == TileKind.Forest
                        ? new Color(0.64f, 0.42f, 0.20f)
                        : new Color(1.0f, 0.86f, 0.30f);
                    SpawnBurst(p + new Vector2(MathF.Cos(u.FacingAngle) * 14f, -4f), chip, 2, 48f, 2.4f, 0.36f, ambient: true);
                }
                else if (u.State == UnitState.Building)
                {
                    _unitAmbientTimers[u.Id] = 0.46f;
                    SpawnBurst(p + new Vector2(MathF.Cos(u.FacingAngle) * 12f, -4f), new Color(0.96f, 0.82f, 0.46f), 2, 52f, 2.3f, 0.34f, ambient: true);
                }
            }
        }

        private void EmitAmbientBuildingParticles(float dt)
        {
            if (_world == null) return;
            Rect2 ambCull = GetWorldCullRect(220f);
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                if (!IsTitleDiorama && !ambCull.HasPoint(new Vector2(b.Center.X, b.Center.Y))) continue;
                if (b.Faction != LocalFaction && !IsBuildingFootprintVisible(b)) continue;

                float t = _buildingSmokeTimers.TryGetValue(b.Id, out float prev) ? prev - dt : 0.2f;
                if (t > 0f) { _buildingSmokeTimers[b.Id] = t; continue; }

                Vector2 c = new(b.Center.X, b.Center.Y);
                if (!b.IsConstructed)
                {
                    _buildingSmokeTimers[b.Id] = 0.42f;
                    if (!b.IsMorphing && b.BuildProgress <= 0.01f) continue;
                    Vector2 bp = c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 44f, 8f);
                    if (b.Spec.IsOrganic)
                    {
                        Color sporeCol = _fxRng.Next(2) == 0 ? new Color(0.50f, 0.98f, 0.28f, 0.72f) : new Color(0.76f, 0.34f, 0.98f, 0.66f);
                        SpawnBurst(bp, sporeCol, 2, 26f, 3.4f, 0.72f, rise: true);
                    }
                    else
                    {
                        SpawnBurst(bp, new Color(0.82f, 0.74f, 0.58f, 0.55f), 2, 28f, 4.2f, 0.65f, rise: true);
                        if (_fxRng.NextDouble() < 0.45)
                            SpawnBurst(bp + new Vector2(0f, -6f), new Color(1.0f, 0.86f, 0.40f, 0.90f), 1, 46f, 2.4f, 0.42f, rise: true);
                    }
                    continue;
                }

                // Damaged building smoke & flames (violet/lime bio-ichor mist for Xeno organic structures)
                if (b.HpRatio < 0.55f)
                {
                    _buildingSmokeTimers[b.Id] = b.HpRatio < 0.28f ? 0.16f : 0.28f;
                    if (b.Spec.IsOrganic)
                    {
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 32f, -12f), new Color(0.54f, 0.20f, 0.68f, 0.72f), 2, 38f, 6.0f, 0.90f, rise: true);
                        if (b.HpRatio < 0.28f)
                            SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 28f, -6f), new Color(0.56f, 0.96f, 0.24f, 0.88f), 2, 42f, 4.0f, 0.48f, rise: true);
                    }
                    else
                    {
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 32f, -12f), new Color(0.18f, 0.18f, 0.20f, 0.72f), 2, 42f, 6.2f, 0.95f, rise: true);
                        if (b.HpRatio < 0.28f)
                            SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 28f, -6f), new Color(1f, 0.48f, 0.12f, 0.92f), 2, 48f, 4.2f, 0.45f, rise: true);
                    }
                    continue;
                }

                // Active research/evolution visual signifier
                if (b.ActiveUpgrade != UpgradeKind.None)
                {
                    _buildingSmokeTimers[b.Id] = 0.22f;
                    if (b.Spec.IsOrganic)
                    {
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 34f, -18f), new Color(0.32f, 0.98f, 0.78f, 0.88f), 1, 34f, 3.0f, 0.72f, rise: true, ambient: true);
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 28f, -12f), new Color(0.76f, 0.36f, 1f, 0.78f), 1, 28f, 2.8f, 0.68f, rise: true, ambient: true);
                    }
                    else
                    {
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 30f, -18f), new Color(1f, 0.88f, 0.36f, 0.92f), 1, 38f, 2.8f, 0.68f, rise: true, ambient: true);
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 24f, -14f), new Color(0.52f, 0.88f, 1f, 0.78f), 1, 32f, 2.6f, 0.64f, rise: true, ambient: true);
                    }
                    continue;
                }

                switch (b.Type)
                {
                    case BuildingType.Keep:
                        _buildingSmokeTimers[b.Id] = 0.48f;
                        SpawnBurst(c + new Vector2(-26f, -54f), new Color(0.82f, 0.84f, 0.88f, 0.42f), 1, 28f, 5.2f, 1.15f, rise: true, ambient: true);
                        break;
                    case BuildingType.Hovel:
                        _buildingSmokeTimers[b.Id] = 0.55f;
                        SpawnBurst(c + new Vector2(18f, -34f), new Color(0.84f, 0.84f, 0.88f, 0.42f), 1, 24f, 4.2f, 1.05f, rise: true, ambient: true);
                        break;
                    case BuildingType.LumberMill:
                        _buildingSmokeTimers[b.Id] = 0.36f;
                        SpawnBurst(c + new Vector2(26f, 6f), new Color(0.84f, 0.66f, 0.36f, 0.85f), 2, 42f, 2.2f, 0.42f, ambient: true);
                        break;
                    case BuildingType.Blacksmith:
                        _buildingSmokeTimers[b.Id] = b.WorkPulseTimer > 0f ? 0.16f : 0.30f;
                        SpawnBurst(c + new Vector2(-14f, -38f), new Color(0.32f, 0.28f, 0.28f, 0.50f), 1, 36f, 5.2f, 1.05f, rise: true, ambient: true);
                        SpawnBurst(c + new Vector2(8f, -2f), new Color(1f, 0.62f, 0.18f, 0.92f), b.WorkPulseTimer > 0f ? 3 : 1, 56f, 2.5f, 0.45f, rise: true, ambient: true);
                        break;
                    case BuildingType.Barracks:
                        {
                            bool ownTr = b.Faction == LocalFaction && (b.ActiveTraineeIds.Count > 0 || b.TrainQueue.Count > 0);
                            _buildingSmokeTimers[b.Id] = ownTr ? 0.24f : 0.95f;
                            if (ownTr)
                                SpawnBurst(c + new Vector2(0, -10f), new Color(1f, 0.86f, 0.40f), 2, 54f, 2.4f, 0.36f, ambient: true);
                            break;
                        }
                    case BuildingType.ArcaneSanctum:
                        {
                            bool ownTr = b.Faction == LocalFaction && (b.ActiveTraineeIds.Count > 0 || b.TrainQueue.Count > 0);
                            _buildingSmokeTimers[b.Id] = ownTr ? 0.18f : 0.34f;
                            SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 32f, -14f), new Color(0.45f, 0.92f, 1f, 0.85f), 1, 36f, 2.8f, 0.78f, rise: true, ambient: true);
                            break;
                        }
                    case BuildingType.Watchtower:
                        _buildingSmokeTimers[b.Id] = 0.26f;
                        SpawnBurst(c + new Vector2(0, -40f),
                            b.TowerMode == TowerUpgradeMode.ArcaneFrost ? new Color(0.42f, 0.90f, 1f, 0.88f)
                                : (b.TowerMode == TowerUpgradeMode.HeavyCannon ? new Color(1f, 0.52f, 0.16f, 0.88f) : new Color(1f, 0.58f, 0.16f, 0.85f)),
                            1, 44f, 2.6f, 0.52f, rise: true, ambient: true);
                        break;
                    case BuildingType.AltarOfLords:
                        _buildingSmokeTimers[b.Id] = 0.22f;
                        float ang = _animTime * 2.4f + b.Id;
                        SpawnBurst(c + new Vector2(MathF.Cos(ang) * 28f, -16f + MathF.Sin(ang) * 14f), new Color(1f, 0.86f, 0.32f, 0.92f), 1, 34f, 3.0f, 0.72f, rise: true, ambient: true);
                        break;
                    case BuildingType.Stables:
                        {
                            bool ownTr = b.Faction == LocalFaction && (b.ActiveTraineeIds.Count > 0 || b.TrainQueue.Count > 0);
                            _buildingSmokeTimers[b.Id] = ownTr ? 0.26f : 0.65f;
                            SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 44f, 18f), new Color(0.84f, 0.72f, 0.44f, 0.58f), ownTr ? 2 : 1, 28f, 2.8f, 0.55f, ambient: true);
                            break;
                        }
                    case BuildingType.DragonRoost:
                        {
                            bool ownTr = b.Faction == LocalFaction && b.TrainQueue.Count > 0;
                            _buildingSmokeTimers[b.Id] = ownTr ? 0.14f : 0.26f;
                            SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 32f, -38f), new Color(1f, 0.48f, 0.14f, 0.94f), ownTr ? 3 : 1, 46f, 3.4f, 0.72f, rise: true, ambient: true);
                            SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 24f, -44f), new Color(0.24f, 0.20f, 0.22f, 0.56f), 1, 30f, 5.2f, 1.05f, rise: true, ambient: true);
                            break;
                        }
                    case BuildingType.SiegeWorkshop:
                        {
                            bool ownTr = b.Faction == LocalFaction && b.TrainQueue.Count > 0;
                            _buildingSmokeTimers[b.Id] = ownTr ? 0.18f : 0.34f;
                            SpawnBurst(c + new Vector2(-20f, -44f), new Color(0.28f, 0.26f, 0.28f, 0.54f), 1, 32f, 5.0f, 1.05f, rise: true, ambient: true);
                            SpawnBurst(c + new Vector2(12f, -4f), new Color(1f, 0.62f, 0.18f, 0.88f), ownTr ? 2 : 1, 48f, 2.4f, 0.46f, rise: true, ambient: true);
                            break;
                        }
                    case BuildingType.Overhive:
                        _buildingSmokeTimers[b.Id] = 0.28f;
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 60f, -26f), new Color(0.68f, 0.28f, 0.96f, 0.72f), 1, 28f, 3.4f, 0.95f, rise: true, ambient: true);
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 52f, -12f), new Color(0.50f, 1f, 0.28f, 0.78f), 1, 24f, 2.8f, 0.80f, rise: true, ambient: true);
                        break;
                    case BuildingType.BroodPit:
                        _buildingSmokeTimers[b.Id] = 0.38f;
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 32f, -6f), new Color(0.52f, 0.98f, 0.26f, 0.74f), 1, 22f, 3.2f, 0.65f, rise: true, ambient: true);
                        break;
                    case BuildingType.SpawningPool:
                        {
                            bool ownTr = b.Faction == LocalFaction && b.TrainQueue.Count > 0;
                            _buildingSmokeTimers[b.Id] = ownTr ? 0.22f : 0.34f;
                            SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 44f, 2f), new Color(0.42f, 1f, 0.26f, 0.82f), ownTr ? 2 : 1, 26f, 3.0f, 0.62f, rise: true, ambient: true);
                            break;
                        }
                    case BuildingType.SporeNest:
                        _buildingSmokeTimers[b.Id] = 0.36f;
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 36f, -18f), new Color(0.76f, 0.30f, 0.96f, 0.68f), 1, 24f, 3.2f, 0.90f, rise: true, ambient: true);
                        break;
                    case BuildingType.SpineCrawler:
                        _buildingSmokeTimers[b.Id] = 0.44f;
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 24f, 12f),
                            b.TowerMode == TowerUpgradeMode.VenomAcid ? new Color(0.50f, 1f, 0.20f, 0.82f)
                                : (b.TowerMode == TowerUpgradeMode.BioPlasma ? new Color(0.84f, 0.34f, 1f, 0.88f) : new Color(0.42f, 0.92f, 0.26f, 0.52f)),
                            1, b.TowerMode != TowerUpgradeMode.None ? 28f : 18f, 3.6f, 0.75f, rise: true, ambient: true);
                        break;
                    case BuildingType.BioSpire:
                        _buildingSmokeTimers[b.Id] = 0.28f;
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 24f, -40f), new Color(0.78f, 0.36f, 1f, 0.86f), 1, 34f, 2.8f, 0.76f, rise: true, ambient: true);
                        break;
                    case BuildingType.EvoChamber:
                        _buildingSmokeTimers[b.Id] = 0.32f;
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 34f, -10f), new Color(0.28f, 0.96f, 0.72f, 0.78f), 1, 26f, 2.8f, 0.80f, rise: true, ambient: true);
                        break;
                    case BuildingType.SporeCannon:
                        _buildingSmokeTimers[b.Id] = 0.38f;
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 22f, -32f),
                            b.TowerMode == TowerUpgradeMode.VenomAcid ? new Color(0.50f, 1f, 0.20f, 0.82f)
                                : (b.TowerMode == TowerUpgradeMode.BioPlasma ? new Color(0.84f, 0.34f, 1f, 0.88f) : new Color(0.48f, 1f, 0.34f, 0.74f)),
                            1, b.TowerMode != TowerUpgradeMode.None ? 38f : 30f, 3.2f, 0.68f, rise: true, ambient: true);
                        break;
                    case BuildingType.AbyssalDen:
                        _buildingSmokeTimers[b.Id] = 0.26f;
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 44f, -24f), new Color(0.96f, 0.26f, 0.34f, 0.84f), 1, 32f, 3.2f, 0.78f, rise: true, ambient: true);
                        SpawnBurst(c + new Vector2((float)(_fxRng.NextDouble() - 0.5) * 38f, -14f), new Color(0.70f, 0.24f, 0.96f, 0.66f), 1, 26f, 3.0f, 0.86f, rise: true, ambient: true);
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
            foreach (var sp in _decorSprites) sp.QueueFree();
            foreach (var sp in _stumpSprites) sp.QueueFree();
            _propSprites.Clear();
            _decorSprites.Clear();
            _stumpSprites.Clear();
            _propChunks.Clear();
            _visiblePropChunks.Clear();
            _lastPropChunkRange = (-999, -999, -999, -999);
            _propSpritesByTile.Clear();
            _propShakeTimers.Clear();
            DecorPropsPlaced = 0;

            if (_world == null || _spriteLayer == null) return;
            Texture2D? pineTex = SpriteVault.PropPineCluster;
            Texture2D? oakTex = SpriteVault.PropOakTree;
            Texture2D? ancientTex = SpriteVault.PropAncientPine;
            Texture2D? oreTex = SpriteVault.PropOreVein;
            Texture2D? boulderTex = SpriteVault.PropBoulderMossy;
            Texture2D? riverRockTex = SpriteVault.PropRiverRocks;
            Texture2D? grassTex = SpriteVault.PropGrassTuft;
            Texture2D? flowerTex = SpriteVault.PropWildflowerBush;
            Texture2D? pillarTex = SpriteVault.PropRuinedPillar;
            bool isCaldera = _world.Preset is MapPreset.ObsidianCaldera or MapPreset.CalderaRing;

            var map = _world.Map;
            float ts = WorldMap.TileSize;
            static int Hash2(int x, int y) => ((x * 374761393) ^ (y * 668265263)) & 0x7FFFFFFF;

            for (int ty = 0; ty < map.Height; ty++)
            {
                for (int tx = 0; tx < map.Width; tx++)
                {
                    TileKind kind = map.GetTile(tx, ty);
                    int h = Hash2(tx, ty);
                    if (kind == TileKind.Forest && (pineTex != null || oakTex != null || ancientTex != null || SpriteVault.PropAshTree != null))
                    {
                        bool nearEdge = tx <= 3 || ty <= 3 || tx >= map.Width - 4 || ty >= map.Height - 4;
                        int pick = h % 100;
                        bool useAshTree = isCaldera && SpriteVault.PropAshTree != null && pick < 86;
                        Texture2D? tTex = useAshTree ? SpriteVault.PropAshTree
                            : (nearEdge && ancientTex != null && pick < 45) ? ancientTex
                            : (pick < 36 && oakTex != null) ? oakTex
                            : (pick < 56 && ancientTex != null) ? ancientTex
                            : (pineTex ?? oakTex ?? ancientTex);
                        if (tTex == null) continue;
                        float jx = ((h & 15) - 7.5f) * 0.55f;
                        float jy = (((h >> 4) & 15) - 7.5f) * 0.45f;
                        float sz = 72f + (h % 18);
                        Vector2 bp = new((tx + 0.5f) * ts + jx, (ty + 0.5f) * ts + 8f + jy);
                        var sp = new Sprite2D
                        {
                            Texture = tTex,
                            Position = bp,
                            Offset = new Vector2(0, -tTex.GetHeight() * 0.22f),
                            Scale = Vector2.One * (sz / Math.Max(1, tTex.GetWidth())),
                            FlipH = ((tx * 17 + ty * 31) & 1) == 1,
                            Modulate = (isCaldera && !useAshTree) ? new Color(0.72f, 0.56f, 0.48f) : Colors.White,
                            Material = _sharedForestMat,
                            TextureFilter = TextureFilterEnum.Linear
                        };
                        _spriteLayer.AddChild(sp);
                        _propSprites.Add(sp);
                        _propSpritesByTile[(tx, ty)] = (sp, bp);
                    }
                    else if (kind == TileKind.OreVein && oreTex != null)
                    {
                        Texture2D useOre = (map.GetResource(tx, ty) >= 300 && SpriteVault.PropOreVeinRich != null) ? SpriteVault.PropOreVeinRich : oreTex;
                        Vector2 bp = new((tx + 0.5f) * ts, (ty + 0.5f) * ts + 4f);
                        var sp = new Sprite2D
                        {
                            Texture = useOre,
                            Position = bp,
                            Offset = new Vector2(0, -useOre.GetHeight() * 0.08f),
                            Scale = Vector2.One * (64f / Math.Max(1, useOre.GetWidth())),
                            FlipH = ((tx * 13 + ty * 7) & 1) == 1,
                            TextureFilter = TextureFilterEnum.Linear
                        };
                        _spriteLayer.AddChild(sp);
                        _propSprites.Add(sp);
                        _propSpritesByTile[(tx, ty)] = (sp, bp);
                    }
                    else if (kind == TileKind.Stone && boulderTex != null)
                    {
                        bool interior = tx > 0 && ty > 0 && tx < map.Width - 1 && ty < map.Height - 1;
                        bool showBorderRock = !interior && (h % 3 == 0);
                        if (interior || showBorderRock)
                        {
                            float sz = interior ? (64f + (h % 20)) : (56f + (h % 16));
                            Vector2 bp = new((tx + 0.5f) * ts, (ty + 0.5f) * ts + 6f);
                            Texture2D sTex = (isCaldera && SpriteVault.PropObsidianSpire != null && (h % 100) < 62) ? SpriteVault.PropObsidianSpire : boulderTex;
                            var sp = new Sprite2D
                            {
                                Texture = sTex,
                                Position = bp,
                                Offset = new Vector2(0, -sTex.GetHeight() * 0.16f),
                                Scale = Vector2.One * (sz / Math.Max(1, sTex.GetWidth())),
                                FlipH = (h & 2) != 0,
                                TextureFilter = TextureFilterEnum.Linear
                            };
                            _spriteLayer.AddChild(sp);
                            _decorSprites.Add(sp);
                            DecorPropsPlaced++;
                        }
                    }
                    else if (kind == TileKind.Cliff && boulderTex != null)
                    {
                        // Sculpted mossy/granite cliff plateau crags instead of flat rectangles
                        bool edgeSouth = map.GetTile(tx, ty + 1) != TileKind.Cliff;
                        bool showCrag = edgeSouth || (h % 100) < 72;
                        if (showCrag)
                        {
                            float sz = edgeSouth ? (76f + (h % 16)) : (66f + (h % 22));
                            Vector2 bp = new((tx + 0.5f) * ts + ((h & 7) - 3.5f) * 1.8f, (ty + 0.5f) * ts + (edgeSouth ? 6f : 0f));
                            var sp = new Sprite2D
                            {
                                Texture = boulderTex,
                                Position = bp,
                                Offset = new Vector2(0, -boulderTex.GetHeight() * 0.22f),
                                Scale = new Vector2(sz / Math.Max(1, boulderTex.GetWidth()), sz * 1.08f / Math.Max(1, boulderTex.GetWidth())),
                                FlipH = (h & 1) != 0,
                                Modulate = edgeSouth ? new Color(0.76f, 0.74f, 0.80f) : new Color(0.90f, 0.88f, 0.94f),
                                TextureFilter = TextureFilterEnum.Linear
                            };
                            _spriteLayer.AddChild(sp);
                            _decorSprites.Add(sp);
                            DecorPropsPlaced++;
                        }
                    }
                    else if (kind == TileKind.Water && riverRockTex != null)
                    {
                        bool adjLand = map.GetTile(tx - 1, ty) is TileKind.Grass or TileKind.Dirt
                            || map.GetTile(tx + 1, ty) is TileKind.Grass or TileKind.Dirt
                            || map.GetTile(tx, ty - 1) is TileKind.Grass or TileKind.Dirt
                            || map.GetTile(tx, ty + 1) is TileKind.Grass or TileKind.Dirt;
                        if (adjLand && (h % 100) < 26)
                        {
                            Vector2 bp = new((tx + 0.5f) * ts, (ty + 0.5f) * ts + 4f);
                            var sp = new Sprite2D
                            {
                                Texture = riverRockTex,
                                Position = bp,
                                Offset = new Vector2(0, -riverRockTex.GetHeight() * 0.10f),
                                Scale = Vector2.One * ((42f + (h % 12)) / Math.Max(1, riverRockTex.GetWidth())),
                                FlipH = (h & 4) != 0,
                                TextureFilter = TextureFilterEnum.Linear
                            };
                            _spriteLayer.AddChild(sp);
                            _decorSprites.Add(sp);
                            DecorPropsPlaced++;
                        }
                    }
                    else if (kind == TileKind.Grass && (grassTex != null || flowerTex != null || isCaldera) && map.BuildingOccupancy[map.Index(tx, ty)] < 0)
                    {
                        bool nearFeature = map.GetTile(tx - 1, ty) is TileKind.Forest or TileKind.Stone or TileKind.Dirt or TileKind.Lava
                            || map.GetTile(tx + 1, ty) is TileKind.Forest or TileKind.Stone or TileKind.Dirt or TileKind.Lava
                            || map.GetTile(tx, ty - 1) is TileKind.Forest or TileKind.Stone or TileKind.Dirt or TileKind.Lava
                            || map.GetTile(tx, ty + 1) is TileKind.Forest or TileKind.Stone or TileKind.Dirt or TileKind.Lava;
                        float areaScale = Math.Clamp((64f * 44f) / Math.Max(1f, map.Width * map.Height), 0.45f, 1.0f);
                        int chance = (int)MathF.Round((nearFeature ? 38f : 16f) * areaScale);
                        if ((h % 100) < chance)
                        {
                            Texture2D? gTex = null;
                            if (isCaldera)
                            {
                                int cp = (h >> 8) % 100;
                                if (cp < 20 && SpriteVault.PropLavaVent != null) gTex = SpriteVault.PropLavaVent;
                                else if (cp < 34 && SpriteVault.PropCalderaBrazier != null) gTex = SpriteVault.PropCalderaBrazier;
                                else if (cp < 48 && SpriteVault.PropXenoRibcage != null) gTex = SpriteVault.PropXenoRibcage;
                                else if (cp < 62 && SpriteVault.PropBonePile != null) gTex = SpriteVault.PropBonePile;
                                else if (cp < 78 && SpriteVault.PropObsidianSpire != null) gTex = SpriteVault.PropObsidianSpire;
                                else gTex = grassTex ?? flowerTex;
                            }
                            else
                            {
                                int mp = (h >> 8) % 100;
                                if (_world.Preset == MapPreset.ShatteredHighland && mp < 14 && SpriteVault.PropHighlandCairn != null)
                                    gTex = SpriteVault.PropHighlandCairn;
                                else if (mp < 7 && SpriteVault.PropXenoRibcage != null)
                                    gTex = SpriteVault.PropXenoRibcage;
                                else if (!nearFeature && mp >= 86 && mp < 93 && SpriteVault.PropShrubBerry != null)
                                    gTex = SpriteVault.PropShrubBerry;
                                else
                                {
                                    bool isFlower = flowerTex != null && mp < (nearFeature ? 40 : 48);
                                    gTex = isFlower ? flowerTex : (grassTex ?? flowerTex);
                                }
                            }
                            if (gTex != null)
                            {
                                float sz = isCaldera && (gTex == SpriteVault.PropLavaVent || gTex == SpriteVault.PropObsidianSpire || gTex == SpriteVault.PropBonePile || gTex == SpriteVault.PropCalderaBrazier || gTex == SpriteVault.PropXenoRibcage)
                                    ? (44f + (h % 18))
                                    : (gTex == SpriteVault.PropHighlandCairn || gTex == SpriteVault.PropXenoRibcage ? (42f + (h % 14))
                                    : (gTex == flowerTex ? (28f + (h % 12)) : (24f + (h % 14))));
                                Vector2 bp = new((tx + 0.5f) * ts + ((h & 7) - 3.5f) * 3.0f, (ty + 0.5f) * ts + (((h >> 3) & 7) - 3.5f) * 2.5f);
                                float alpha = nearFeature ? 0.84f : 0.70f;
                                var sp = new Sprite2D
                                {
                                    Texture = gTex,
                                    Position = bp,
                                    Offset = new Vector2(0, -gTex.GetHeight() * 0.14f),
                                    Scale = Vector2.One * (sz / Math.Max(1, gTex.GetWidth())),
                                    FlipH = (h & 1) != 0,
                                    Modulate = new Color(0.95f, 1.0f, 0.90f, alpha),
                                    Material = _sharedGrassMat,
                                    TextureFilter = TextureFilterEnum.Linear,
                                    ZIndex = -1
                                };
                                _spriteLayer.AddChild(sp);
                                _decorSprites.Add(sp);
                                DecorPropsPlaced++;
                            }
                        }
                    }
                }
            }

            // Neutral Relic Camp landmarks: ancient weathered rune pillars & campfire war-banner
            for (int c = 0; c < map.NeutralCampTiles.Count; c++)
            {
                var ct = map.NeutralCampTiles[c];
                if (pillarTex != null)
                {
                    for (int s = 0; s < 2; s++)
                    {
                        float ox = s == 0 ? -94f : 92f;
                        float oy = s == 0 ? -62f : 58f;
                        Vector2 bp = new((ct.X + 0.5f) * ts + ox, (ct.Y + 0.5f) * ts + oy);
                        var sp = new Sprite2D
                        {
                            Texture = pillarTex,
                            Position = bp,
                            Offset = new Vector2(0, -pillarTex.GetHeight() * 0.24f),
                            Scale = Vector2.One * (68f / Math.Max(1, pillarTex.GetWidth())),
                            FlipH = s == 1,
                            TextureFilter = TextureFilterEnum.Linear
                        };
                        _spriteLayer.AddChild(sp);
                        _decorSprites.Add(sp);
                        DecorPropsPlaced++;
                    }
                }
                if (SpriteVault.PropCampBanner != null)
                {
                    Vector2 bp = new((ct.X + 1.15f) * ts, (ct.Y - 0.15f) * ts);
                    var sp = new Sprite2D
                    {
                        Texture = SpriteVault.PropCampBanner,
                        Position = bp,
                        Offset = new Vector2(0, -SpriteVault.PropCampBanner.GetHeight() * 0.24f),
                        Scale = Vector2.One * (62f / Math.Max(1, SpriteVault.PropCampBanner.GetWidth())),
                        TextureFilter = TextureFilterEnum.Linear
                    };
                    _spriteLayer.AddChild(sp);
                    _decorSprites.Add(sp);
                    DecorPropsPlaced++;
                }
            }

            // Wooden plank river ford walkways at key river crossings
            if (SpriteVault.PropBridgeFord != null)
            {
                for (int ty = 2; ty < map.Height - 2; ty++)
                    for (int tx = 2; tx < map.Width - 2; tx++)
                    {
                        if (map.GetTile(tx, ty) != TileKind.Dirt) continue;
                        bool waterBothNS = map.GetTile(tx, ty - 2) == TileKind.Water && map.GetTile(tx, ty + 2) == TileKind.Water;
                        bool waterBothEW = map.GetTile(tx - 2, ty) == TileKind.Water && map.GetTile(tx + 2, ty) == TileKind.Water;
                        bool nearBridge = map.GetTile(tx - 1, ty) == TileKind.Bridge || map.GetTile(tx + 1, ty) == TileKind.Bridge
                            || map.GetTile(tx, ty - 1) == TileKind.Bridge || map.GetTile(tx, ty + 1) == TileKind.Bridge;
                        if (!nearBridge && (waterBothNS || waterBothEW) && ((tx + ty) % 3 == 0))
                        {
                            Vector2 bp = new((tx + 0.5f) * ts, (ty + 0.5f) * ts);
                            var sp = new Sprite2D
                            {
                                Texture = SpriteVault.PropBridgeFord,
                                Position = bp,
                                Scale = Vector2.One * (56f / Math.Max(1, SpriteVault.PropBridgeFord.GetWidth())),
                                TextureFilter = TextureFilterEnum.Linear,
                                Modulate = new Color(0.92f, 0.90f, 0.86f, 0.88f),
                                ZIndex = -2
                            };
                            _spriteLayer.AddChild(sp);
                            _decorSprites.Add(sp);
                            DecorPropsPlaced++;
                        }
                    }
            }

            // Forest perimeter fallen mossy logs & woodland berry bramble shrubs
            if (SpriteVault.PropFallenLog != null || SpriteVault.PropShrubBerry != null)
            {
                var placedLogs = new List<Int2>();
                for (int ty = 2; ty < map.Height - 2; ty++)
                    for (int tx = 2; tx < map.Width - 2; tx++)
                    {
                        if (map.GetTile(tx, ty) != TileKind.Grass || map.BuildingOccupancy[map.Index(tx, ty)] >= 0) continue;
                        bool adjForest = map.GetTile(tx - 1, ty) == TileKind.Forest || map.GetTile(tx + 1, ty) == TileKind.Forest
                            || map.GetTile(tx, ty - 1) == TileKind.Forest || map.GetTile(tx, ty + 1) == TileKind.Forest;
                        if (!adjForest) continue;
                        bool adjWater = map.GetTile(tx - 1, ty) == TileKind.Water || map.GetTile(tx + 1, ty) == TileKind.Water
                            || map.GetTile(tx, ty - 1) == TileKind.Water || map.GetTile(tx, ty + 1) == TileKind.Water;
                        if (adjWater) continue;
                        int hh = Hash2(tx + 19, ty + 37);
                        if ((hh % 100) < 9 && SpriteVault.PropFallenLog != null)
                        {
                            bool tooClose = false;
                            for (int li = 0; li < placedLogs.Count; li++)
                            {
                                if (Math.Abs(placedLogs[li].X - tx) < 3 && Math.Abs(placedLogs[li].Y - ty) < 3)
                                { tooClose = true; break; }
                            }
                            if (tooClose) continue;
                            placedLogs.Add(new Int2(tx, ty));
                            Vector2 bp = new((tx + 0.5f) * ts, (ty + 0.5f) * ts + 4f);
                            var sp = new Sprite2D
                            {
                                Texture = SpriteVault.PropFallenLog,
                                Position = bp,
                                Scale = Vector2.One * (46f / Math.Max(1, SpriteVault.PropFallenLog.GetWidth())),
                                FlipH = (hh & 1) != 0,
                                TextureFilter = TextureFilterEnum.Linear,
                                ZIndex = -1
                            };
                            _spriteLayer.AddChild(sp);
                            _decorSprites.Add(sp);
                            DecorPropsPlaced++;
                        }
                        else if ((hh % 100) >= 9 && (hh % 100) < 20 && SpriteVault.PropShrubBerry != null)
                        {
                            Vector2 bp = new((tx + 0.5f) * ts, (ty + 0.5f) * ts + 2f);
                            var sp = new Sprite2D
                            {
                                Texture = SpriteVault.PropShrubBerry,
                                Position = bp,
                                Offset = new Vector2(0, -SpriteVault.PropShrubBerry.GetHeight() * 0.14f),
                                Scale = Vector2.One * (40f / Math.Max(1, SpriteVault.PropShrubBerry.GetWidth())),
                                FlipH = (hh & 2) != 0,
                                Material = _sharedGrassMat,
                                TextureFilter = TextureFilterEnum.Linear,
                                ZIndex = -1
                            };
                            _spriteLayer.AddChild(sp);
                            _decorSprites.Add(sp);
                            DecorPropsPlaced++;
                        }
                    }
            }

            // Iconic world background landmarks (Watermill, Ruined Castle, Varion Statue, Crashed Pod, Starwarden Obelisk)
            for (int li = 0; li < map.Landmarks.Count; li++)
            {
                var lm = map.Landmarks[li];
                Texture2D? lTex = SpriteVault.ForLandmark(lm.Kind);
                if (lTex == null) continue;
                float sz = lm.Kind switch
                {
                    LandmarkKind.RuinedCastle => 148f,
                    LandmarkKind.Watermill => 128f,
                    LandmarkKind.CrashedPod => 122f,
                    LandmarkKind.VarionStatue => 116f,
                    LandmarkKind.StarwardenObelisk => 86f,
                    _ => 112f
                };
                Vector2 bp = new(lm.Position.X, lm.Position.Y);
                var sp = new Sprite2D
                {
                    Texture = lTex,
                    Position = bp,
                    Offset = new Vector2(0, -lTex.GetHeight() * 0.24f),
                    Scale = Vector2.One * (sz / Math.Max(1, lTex.GetWidth())),
                    Modulate = lm.Kind == LandmarkKind.StarwardenObelisk ? new Color(0.82f, 0.94f, 1.0f) : Colors.White,
                    TextureFilter = TextureFilterEnum.Linear
                };
                _spriteLayer.AddChild(sp);
                _decorSprites.Add(sp);
                DecorPropsPlaced++;
            }
            RebuildPropChunks();
        }

        private void RebuildPropChunks()
        {
            _propChunks.Clear();
            _visiblePropChunks.Clear();
            _lastPropChunkRange = (-999, -999, -999, -999);
            float chunkPx = PropChunkTiles * WorldMap.TileSize;
            void BucketList(List<Sprite2D> list)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var sp = list[i];
                    if (!GodotObject.IsInstanceValid(sp)) continue;
                    var key = ((int)MathF.Floor(sp.Position.X / chunkPx), (int)MathF.Floor(sp.Position.Y / chunkPx));
                    if (!_propChunks.TryGetValue(key, out var bucket))
                    {
                        bucket = new List<Sprite2D>(32);
                        _propChunks[key] = bucket;
                    }
                    bucket.Add(sp);
                    sp.Visible = true;
                    _visiblePropChunks.Add(key);
                }
            }
            BucketList(_propSprites);
            BucketList(_decorSprites);
        }

        private void UpdatePropChunkVisibility()
        {
            if (_propChunks.Count == 0 || _world == null) return;
            var cam = GetViewport().GetCamera2D();
            if (cam == null) return;
            float zx = MathF.Max(0.25f, cam.Zoom.X);
            float zy = MathF.Max(0.25f, cam.Zoom.Y);
            Vector2 vp = GetViewportRect().Size;
            float halfW = (vp.X * 0.5f) / zx + 260f;
            float halfH = (vp.Y * 0.5f) / zy + 260f;
            Vector2 cp = cam.Position;
            float chunkPx = PropChunkTiles * WorldMap.TileSize;
            int x0 = (int)MathF.Floor((cp.X - halfW) / chunkPx);
            int y0 = (int)MathF.Floor((cp.Y - halfH) / chunkPx);
            int x1 = (int)MathF.Floor((cp.X + halfW) / chunkPx);
            int y1 = (int)MathF.Floor((cp.Y + halfH) / chunkPx);
            var range = (x0, y0, x1, y1);
            if (range == _lastPropChunkRange) return;
            _lastPropChunkRange = range;

            foreach (var kv in _propChunks)
            {
                var k = kv.Key;
                bool want = k.cx >= x0 && k.cx <= x1 && k.cy >= y0 && k.cy <= y1;
                bool had = _visiblePropChunks.Contains(k);
                if (want == had) continue;
                if (want) _visiblePropChunks.Add(k);
                else _visiblePropChunks.Remove(k);
                var bucket = kv.Value;
                for (int i = 0; i < bucket.Count; i++)
                {
                    var sp = bucket[i];
                    if (GodotObject.IsInstanceValid(sp)) sp.Visible = want;
                }
            }
        }

        private void InitAmbientCritters()
        {
            _crittersReady = false;
            Array.Clear(_critters, 0, _critters.Length);
            if (_world == null) return;
            var map = _world.Map;
            bool xenoFlavor = map.Preset is MapPreset.ObsidianCaldera or MapPreset.CalderaRing;
            int targetCritters = Math.Clamp((int)MathF.Round(24f * (map.Width * map.Height) / (88f * 60f)), 18, _critters.Length);
            var rng = new Random(map.Seed ^ 0x44A1);
            int placed = 0;
            for (int attempt = 0; attempt < 640 && placed < targetCritters; attempt++)
            {
                int tx = rng.Next(6, Math.Max(7, map.Width - 6));
                int ty = rng.Next(6, Math.Max(7, map.Height - 6));
                if (map.GetTile(tx, ty) != TileKind.Grass || !map.IsWalkable(tx, ty)) continue;
                Vec2 p = map.TileToWorldCenter(tx, ty);
                if (Vec2.Distance(p, map.TileToWorldCenter(map.PlayerKeepTile.X, map.PlayerKeepTile.Y)) < 260f) continue;
                if (Vec2.Distance(p, map.TileToWorldCenter(map.EnemyKeepTile.X, map.EnemyKeepTile.Y)) < 260f) continue;
                bool occupied = false;
                for (int bi = 0; bi < _world.Buildings.Count; bi++)
                {
                    var b = _world.Buildings[bi];
                    if (b.IsAlive && Vec2.Distance(p, b.Center) < 92f) { occupied = true; break; }
                }
                if (occupied) continue;
                byte kind = xenoFlavor
                    ? (byte)(placed % 3 == 0 ? 2 : 3)
                    : (byte)(placed % 10 < 4 ? 0 : (placed % 10 < 7 ? 1 : (placed % 10 < 9 ? 2 : 3)));
                _critters[placed] = new AmbientCritter
                {
                    Pos = new Vector2(p.X, p.Y),
                    Home = new Vector2(p.X, p.Y),
                    Vel = Vector2.Zero,
                    Timer = 1.0f + (float)rng.NextDouble() * 3.5f,
                    Phase = (float)rng.NextDouble() * MathF.Tau,
                    HopPhase = (float)rng.NextDouble() * MathF.Tau,
                    FacingSign = rng.NextDouble() < 0.5 ? -1f : 1f,
                    Kind = kind,
                    Fleeing = false
                };
                placed++;
            }
            _crittersReady = placed > 0;
        }

        private void UpdateAmbientCritters(float dt)
        {
            if (!_crittersReady || _world == null) return;
            for (int i = 0; i < _critters.Length; i++)
            {
                var c = _critters[i];
                if (c.Home == Vector2.Zero) continue;
                c.Timer -= dt;
                // Flee from nearby moving/fighting visible ground units (ravens soar unbothered; never leak fogged enemy armies!)
                Vector2 flee = Vector2.Zero;
                if (c.Kind != 2)
                {
                    for (int u = 0; u < _world.Units.Count; u++)
                    {
                        var un = _world.Units[u];
                        if (!un.IsAlive || un.IsHiddenInside || un.Spec.IsFlying) continue;
                        if (!IsTitleDiorama && !RevealAllUnits && un.Faction != LocalFaction)
                        {
                            Int2 ut = _world.Map.WorldToTile(un.Position);
                            if (_world.Map.GetFog(ut.X, ut.Y) != FogState.Visible) continue;
                        }
                        float dx = c.Pos.X - un.Position.X;
                        float dy = c.Pos.Y - un.Position.Y;
                        if (dx * dx + dy * dy < 92f * 92f)
                        {
                            float d = MathF.Max(1f, MathF.Sqrt(dx * dx + dy * dy));
                            flee += new Vector2(dx / d, dy / d);
                        }
                    }
                }
                if (flee.LengthSquared() > 0.01f)
                {
                    c.Vel = flee.Normalized() * (c.Kind == 1 ? 62f : (c.Kind == 0 ? 40f : 34f));
                    c.Fleeing = true;
                    c.Timer = 1.2f;
                }
                else if (c.Timer <= 0f)
                {
                    c.Fleeing = false;
                    float ang = (float)_fxRng.NextDouble() * MathF.Tau;
                    float spd = c.Kind == 2 ? 38f : (c.Kind == 1 ? 16f : (c.Kind == 0 ? 11f : 13f));
                    if (_fxRng.NextDouble() < (c.Kind == 2 ? 0.12 : 0.48))
                        c.Vel = Vector2.Zero;
                    else
                    {
                        float homeRadius = c.Kind == 2 ? 520f : 210f;
                        Vector2 toHome = c.Home - c.Pos;
                        if (toHome.Length() > homeRadius)
                            c.Vel = toHome.Normalized() * spd;
                        else
                            c.Vel = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * spd;
                    }
                    c.Timer = 1.8f + (float)_fxRng.NextDouble() * 3.2f;
                }

                // Persistent facing hysteresis so critters never snap/flip when idle or moving vertically
                if (c.FacingSign == 0f) c.FacingSign = 1f;
                if (MathF.Abs(c.Vel.X) > 3.0f) c.FacingSign = c.Vel.X < 0f ? -1f : 1f;

                // Continuous gait phase accumulation (zero teleport jump when switching walk <-> flee)
                if (c.Vel.LengthSquared() > 4f)
                    c.HopPhase += dt * (c.Fleeing ? 12.5f : (c.Kind == 2 ? 9.5f : 5.2f));
                else if (c.Kind == 2)
                    c.HopPhase += dt * 7.2f;

                Vector2 next = c.Pos + c.Vel * dt;
                if (c.Kind == 2)
                {
                    float pad = 96f;
                    next.X = Math.Clamp(next.X, pad, _world.Map.WorldWidth - pad);
                    next.Y = Math.Clamp(next.Y, pad, _world.Map.WorldHeight - pad);
                    c.Pos = next;
                }
                else if (_world.Map.IsWalkable((int)(next.X / WorldMap.TileSize), (int)(next.Y / WorldMap.TileSize)))
                {
                    c.Pos = next;
                }
                else
                {
                    // Wall-slide on X or Y instead of bouncing back and pinning into the threat
                    Vector2 slideX = new(c.Pos.X + c.Vel.X * dt, c.Pos.Y);
                    Vector2 slideY = new(c.Pos.X, c.Pos.Y + c.Vel.Y * dt);
                    if (MathF.Abs(c.Vel.X) > 1f && _world.Map.IsWalkable((int)(slideX.X / WorldMap.TileSize), (int)(slideX.Y / WorldMap.TileSize)))
                        c.Pos = slideX;
                    else if (MathF.Abs(c.Vel.Y) > 1f && _world.Map.IsWalkable((int)(slideY.X / WorldMap.TileSize), (int)(slideY.Y / WorldMap.TileSize)))
                        c.Pos = slideY;
                    else
                    {
                        c.Vel = Vector2.Zero;
                        c.Fleeing = false;
                        c.Timer = 0.7f;
                    }
                }
                _critters[i] = c;
            }
        }

        private void SyncEntitySprites(float dt)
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
                _buildingShaderCache.Remove(id);
                _buildingDynShaderCache.Remove(id);
                _buildingSmokeTimers.Remove(id);
                _bldgHpTextCache.Remove(id);
                for (int k = 0; k < 5; k++) _bldgPillTextCache.Remove(id * 8 + k);
            }

            Rect2 spriteCull = GetWorldCullRect(300f);
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                bool inView = IsTitleDiorama || b.Id == SelectedBuildingId || spriteCull.HasPoint(new Vector2(b.Center.X, b.Center.Y));
                if (!inView)
                {
                    if (_buildingSprites.TryGetValue(b.Id, out var offSp)) offSp.Visible = false;
                    continue;
                }
                bool visible = IsTitleDiorama || b.Faction == LocalFaction || IsBuildingFootprintExplored(b);
                bool bLive = IsTitleDiorama || b.Faction == LocalFaction || IsBuildingFootprintVisible(b);
                int bKeepTier = _world.GetFaction(b.Faction).KeepTier;
                Texture2D? tex = SpriteVault.ForBuilding(b, bKeepTier);
                if (tex == null) continue;

                if (!_buildingSprites.TryGetValue(b.Id, out var sp))
                {
                    ShaderMaterial? mat = SpriteVault.FantasySpriteShader != null
                        ? new ShaderMaterial { Shader = SpriteVault.FantasySpriteShader }
                        : null;
                    if (mat != null)
                    {
                        // Initialize static per-building shader uniforms once at creation (eliminates redundant per-frame UBO writes!)
                        mat.SetShaderParameter(SnSwayAmp, b.Type is BuildingType.Keep or BuildingType.Overhive ? 0.008f : (b.Spec.IsOrganic ? 0.006f : 0.003f));
                        mat.SetShaderParameter(SnBank, 0f);
                        mat.SetShaderParameter(SnWalkAmp, 0f);
                        mat.SetShaderParameter(SnActionSwing, 0f);
                        mat.SetShaderParameter(SnDissolve, 0f);
                        mat.SetShaderParameter(SnBuildCol, b.Spec.IsOrganic ? new Color(0.48f, 0.98f, 0.28f, 1f) : new Color(1.0f, 0.84f, 0.34f, 1f));
                        mat.SetShaderParameter(SnUnbuiltCol, b.Spec.IsOrganic ? new Color(0.28f, 0.12f, 0.38f, 1f) : new Color(0.52f, 0.66f, 0.85f, 1f));
                        mat.SetShaderParameter(SnDamageCol, b.Spec.IsOrganic ? new Color(0.48f, 0.98f, 0.24f, 1f) : new Color(1.0f, 0.36f, 0.08f, 1f));
                    }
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
                else if (bLive && sp.Texture != tex)
                {
                    sp.Texture = tex;
                }

                sp.Visible = visible;
                if (!visible) continue;

                float targetW = b.Type switch
                {
                    BuildingType.Keep or BuildingType.Overhive => 200f,
                    BuildingType.AltarOfLords => 194f,
                    BuildingType.DragonRoost => 196f,
                    BuildingType.AbyssalDen => 196f,
                    BuildingType.ChitinFoundry => 182f,
                    BuildingType.SynapseSpire => 162f,
                    BuildingType.MyceliumExtractor => 136f,
                    BuildingType.Barracks or BuildingType.SpawningPool or BuildingType.SporeNest => 180f,
                    BuildingType.Stables => 180f,
                    BuildingType.ArcheryRange => 176f,
                    BuildingType.ArcaneSanctum => 176f,
                    BuildingType.Blacksmith or BuildingType.EvoChamber => 142f,
                    BuildingType.SiegeWorkshop => 186f,
                    BuildingType.BioSpire => 170f,
                    BuildingType.SporeCannon => 142f,
                    _ => 132f
                };
                float recoilY = bLive && b.Type is BuildingType.Watchtower or BuildingType.SporeCannon or BuildingType.SpineCrawler && b.FireAnimTimer > 0f
                    ? MathF.Sin((b.FireAnimTimer / 0.35f) * MathF.PI) * 3.5f : 0f;
                float workSquash = bLive && b.WorkPulseTimer > 0f ? (0.5f + 0.5f * MathF.Sin(_animTime * 11f + b.Id)) * 0.032f : 0f;
                float baseScale = targetW / Math.Max(1, (sp.Texture ?? tex).GetWidth());

                float shakeX = bLive && b.HitFlashTimer > 0f ? MathF.Sin(_animTime * 95f + b.Id) * 2.8f : 0f;
                sp.Position = new Vector2(b.Center.X + shakeX, b.Center.Y + b.HeightTiles * WorldMap.TileSize * 0.14f + recoilY);
                sp.Offset = new Vector2(0, -(sp.Texture ?? tex).GetHeight() * 0.12f);
                sp.Scale = new Vector2(baseScale * (1f + workSquash), baseScale * (1f - workSquash));

                var bm = _buildingMats[b.Id];
                if (bm != null)
                {
                    bm.SetShaderParameter(SnTime, _animTime + b.Id * 0.7f);
                    bool hadBState = _buildingDynShaderCache.TryGetValue(b.Id, out var prevB);
                    float bBreath = b.Spec.IsOrganic ? 0.022f : (b.Faction == LocalFaction && (b.ActiveTraineeIds.Count > 0 || b.TrainQueue.Count > 0) ? 0.008f : 0.0f);
                    float bHit = bLive && b.HitFlashTimer > 0f ? Math.Clamp(b.HitFlashTimer / 0.14f, 0f, 1f) : 0f;
                    float bBuild = (bLive || !hadBState) ? b.BuildRatio : prevB.BuildPct;
                    bool bSeenConstructed = (bLive || !hadBState) ? b.IsConstructed : prevB.SeenConstructed;
                    int bSeenKeepTier = (bLive || !hadBState) ? bKeepTier : prevB.SeenKeepTier;
                    TowerUpgradeMode bSeenTowerMode = (bLive || !hadBState) ? b.TowerMode : prevB.SeenTowerMode;
                    if (hadBState && prevB.SeenTowerMode == TowerUpgradeMode.None && bSeenTowerMode != TowerUpgradeMode.None && (b.Faction == LocalFaction || bLive))
                    {
                        Color twCol = bSeenTowerMode switch
                        {
                            TowerUpgradeMode.ArcaneFrost => new Color(0.38f, 0.92f, 1f),
                            TowerUpgradeMode.HeavyCannon => new Color(1f, 0.62f, 0.18f),
                            TowerUpgradeMode.VenomAcid => new Color(0.50f, 1f, 0.22f),
                            TowerUpgradeMode.BioPlasma => new Color(0.84f, 0.36f, 1f),
                            _ => new Color(1f, 0.86f, 0.36f)
                        };
                        Vector2 twPos = new(b.Center.X, b.Center.Y);
                        AddSpellRing(new SpellRingFx { Pos = twPos, MaxRadius = 86f, Color = twCol, Life = 0.58f, MaxLife = 0.58f });
                        SpawnBurst(twPos + new Vector2(0f, -14f), twCol, 16, 98f, 3.6f, 0.62f, rise: true);
                    }
                    float bDmg = (bLive || !hadBState) ? (b.IsConstructed ? Math.Clamp(1f - b.HpRatio, 0f, 1f) : 0f) : prevB.Damage;
                    float bWind = _currentWindGust * 0.35f;
                    if (!hadBState || MathF.Abs(prevB.BreathAmp - bBreath) > 0.0005f) bm.SetShaderParameter(SnBreathAmp, bBreath);
                    if (!hadBState || MathF.Abs(prevB.HitFlash - bHit) > 0.005f) bm.SetShaderParameter(SnHitFlash, bHit);
                    if (!hadBState || MathF.Abs(prevB.BuildPct - bBuild) > 0.002f) bm.SetShaderParameter(SnBuildPct, bBuild);
                    if (!hadBState || MathF.Abs(prevB.Damage - bDmg) > 0.005f) bm.SetShaderParameter(SnDamage, bDmg);
                    if (!hadBState || MathF.Abs(prevB.WindGust - bWind) > 0.004f) bm.SetShaderParameter(SnWindGust, bWind);
                    _buildingDynShaderCache[b.Id] = new BldgDynShaderState { BreathAmp = bBreath, HitFlash = bHit, BuildPct = bBuild, Damage = bDmg, WindGust = bWind, SeenConstructed = bSeenConstructed, SeenKeepTier = bSeenKeepTier, SeenTowerMode = bSeenTowerMode };
                    bool emissive = b.Spec.IsOrganic || b.Type is BuildingType.ArcaneSanctum or BuildingType.Watchtower or BuildingType.AltarOfLords or BuildingType.Blacksmith or BuildingType.DragonRoost or BuildingType.SiegeWorkshop;
                    Color eCol = b.Spec.IsOrganic
                        ? new Color(0.42f, 0.96f, 0.34f)
                        : b.Type switch
                    {
                        BuildingType.Watchtower => bSeenTowerMode == TowerUpgradeMode.ArcaneFrost
                            ? new Color(0.42f, 0.90f, 1f)
                            : new Color(1f, 0.62f, 0.20f),
                        BuildingType.Blacksmith or BuildingType.SiegeWorkshop => new Color(1f, 0.44f, 0.14f),
                        BuildingType.DragonRoost => new Color(1f, 0.42f, 0.10f),
                        BuildingType.AltarOfLords => new Color(1f, 0.86f, 0.32f),
                        _ => new Color(0.45f, 0.88f, 1f)
                    };
                    var bKey = (b.Faction, LocalFaction, ColorblindMode, emissive, eCol.ToRgba32());
                    if (!_buildingShaderCache.TryGetValue(b.Id, out var prevBKey) || prevBKey != bKey)
                    {
                        _buildingShaderCache[b.Id] = bKey;
                        ApplyFactionShaderParams(bm, b.Faction, LocalFaction, emissive, eCol, ColorblindMode);
                    }
                }
            }

            // 2. Units (O(N) alive-set stale pruning!)
            _seenUnitIds.Clear();
            for (int i = 0; i < _world.Units.Count; i++)
                if (_world.Units[i].IsAlive) _seenUnitIds.Add(_world.Units[i].Id);
            _staleIds.Clear();
            foreach (var id in _unitSprites.Keys)
                if (!_seenUnitIds.Contains(id)) _staleIds.Add(id);
            for (int i = 0; i < _staleIds.Count; i++)
            {
                int id = _staleIds[i];
                _unitSprites[id].QueueFree();
                _unitSprites.Remove(id);
                _unitMats.Remove(id);
                _unitShaderCache.Remove(id);
                _unitDynShaderCache.Remove(id);
                _unitAmbientTimers.Remove(id);
                _unitAnimStates.Remove(id);
                _lastStrideSign.Remove(id);
                _hitStopFired.Remove(id);
            }
            // Also prune off-screen/fogged dead units that created _unitAnimStates without ever allocating a Sprite2D
            if (_unitAnimStates.Count > _seenUnitIds.Count)
            {
                _staleIds.Clear();
                foreach (var kv in _unitAnimStates) if (!_seenUnitIds.Contains(kv.Key)) _staleIds.Add(kv.Key);
                for (int si = 0; si < _staleIds.Count; si++) _unitAnimStates.Remove(_staleIds[si]);
            }

            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive) continue;

                if (!_unitAnimStates.TryGetValue(u.Id, out var animSt))
                {
                    animSt = new UnitAnimState
                    {
                        WingPhase = u.Id * 1.7f,
                        LastPos = new Vector2(u.Position.X, u.Position.Y),
                        HasLastPos = true,
                        VisualFacing = u.FacingAngle,
                        HasVisualFacing = true
                    };
                    _unitAnimStates[u.Id] = animSt;
                }
                if (animSt.SpawnPopTimer > 0f)
                    animSt.SpawnPopTimer = Math.Max(0f, animSt.SpawnPopTimer - dt);

                // Smooth facing angle interpolation so units pivot naturally
                if (!animSt.HasVisualFacing) { animSt.VisualFacing = u.FacingAngle; animSt.HasVisualFacing = true; }
                else
                {
                    float angDiff = Mathf.Wrap(u.FacingAngle - animSt.VisualFacing, -Mathf.Pi, Mathf.Pi);
                    animSt.VisualFacing += angDiff * Math.Clamp(dt * 12f, 0f, 1f);
                }

                Vector2 curPos = new(u.Position.X, u.Position.Y);
                float disp = animSt.HasLastPos ? curPos.DistanceTo(animSt.LastPos) : 0f;
                animSt.LastPos = curPos;
                animSt.HasLastPos = true;

                float dirX = MathF.Cos(animSt.VisualFacing);
                float dirY = MathF.Sin(animSt.VisualFacing);
                if (!animSt.FacingNorth && dirY < -0.40f) animSt.FacingNorth = true;
                else if (animSt.FacingNorth && dirY > -0.22f) animSt.FacingNorth = false;
                bool facingNorth = animSt.FacingNorth;
                bool movingEarly = u.Velocity.Length() > 5f;
                animSt.WalkBlend += ((movingEarly ? 1f : 0f) - animSt.WalkBlend) * Math.Clamp(dt * 12f, 0f, 1f);
                if (movingEarly && disp > 0.05f && disp < 120f)
                    animSt.WalkCycleDist += disp;
                bool isDragon = u.Type is UnitType.Dragon or UnitType.EmberDrake;
                bool isGryphon = u.Type is UnitType.GryphonRider or UnitType.Mutalisk or UnitType.Broodlord;
                bool isHoverPsi = u.Type == UnitType.Cerebrate;
                bool isBallista = (u.Type == UnitType.Ballista || u.Type == UnitType.Catapult) && !u.IsHero;
                bool isMounted = u.Spec.IsMounted && !u.IsHero;

                Int2 t = map.WorldToTile(u.Position);
                bool visible = !u.IsHiddenInside && (IsTitleDiorama || RevealAllUnits || u.Faction == LocalFaction || (map.GetFog(t.X, t.Y) == FogState.Visible && _world.IsUnitDetected(u, LocalFaction)));

                if (isHoverPsi)
                    animSt.WingPhase += dt * 3.8f;

                if (isDragon || isGryphon)
                {
                    animSt.WingPhase += dt * (movingEarly ? 9.2f : 6.4f);
                    int wingSign = MathF.Sin(animSt.WingPhase) >= 0f ? 1 : -1;
                    if (visible && spriteCull.HasPoint(curPos) && wingSign == 1 && animSt.LastWingSign == -1)
                    {
                        bool isXenoFlyer = u.Type is UnitType.Mutalisk or UnitType.Broodlord;
                        if (!isXenoFlyer)
                        {
                            SpawnBurst(curPos + new Vector2(6f, 16f), new Color(0.82f, 0.72f, 0.56f, 0.34f), 4, 42f, 3.4f, 0.40f, rise: true, ambient: true);
                            if (isDragon || u.Type == UnitType.GryphonRider) OnWingFlap?.Invoke(isDragon);
                        }
                    }
                    animSt.LastWingSign = wingSign;
                }
                else if (isBallista && disp > 0.05f && disp < 120f)
                {
                    animSt.WheelAngle += disp * (dirX >= -0.05f ? 1f : -1f) * 0.11f;
                }

                bool isCarrying = (u.Type == UnitType.Peasant || u.Type == UnitType.Drone)
                    && !u.IsMilitia
                    && u.CarriedAmount > 0
                    && (u.State == UnitState.ReturningResource || u.State == UnitState.Moving || u.State == UnitState.Idle
                        || (movingEarly && (u.State == UnitState.Gathering || u.State == UnitState.Building)));
                bool inWindup = false;
                bool inAction = false;
                TileKind? gatherKind = null;
                if ((u.Type == UnitType.Peasant || u.Type == UnitType.Drone) && u.State == UnitState.Gathering && u.TargetTile.HasValue)
                    gatherKind = _world.Map.GetTile(u.TargetTile.Value.X, u.TargetTile.Value.Y);

                if (isDragon)
                {
                    inAction = u.CastAnimTimer > 0.04f || u.AttackAnimTimer > 0.04f;
                    inWindup = !inAction && MathF.Cos(animSt.WingPhase) > 0f; // apex-aligned downstroke keyframe
                }
                else if (isGryphon)
                {
                    inAction = u.AttackAnimTimer > 0.04f || u.CastAnimTimer > 0.04f;
                    inWindup = !inAction && MathF.Cos(animSt.WingPhase) > 0f; // apex-aligned downstroke keyframe
                }
                else if (!movingEarly && (u.Type == UnitType.Peasant || u.Type == UnitType.Drone) && (u.State == UnitState.Gathering || u.State == UnitState.Building))
                {
                    if (u.AttackAnimTimer > 0.04f) inAction = true;
                    else inWindup = true; // Overhead raised axe / pickaxe anticipation between swings (stationary at target only!)
                }
                else if (u.AttackAnimTimer > 0.04f)
                {
                    if (u.IsBossSlam)
                    {
                        // True boss post-telegraph slam follow-through (never triggered by ordinary hero abilities!)
                        inAction = true;
                        inWindup = false;
                    }
                    else
                    {
                        bool hasWindupArt = (u.Type == UnitType.Footman && !u.IsHero && !u.IsLieutenant && !facingNorth)
                            || u.Type is UnitType.ForestGolem or UnitType.VoidStalker or UnitType.BoneColossus or UnitType.MagmaBehemoth;
                        float normA = Math.Clamp(u.AttackAnimTimer / MathF.Max(0.20f, u.AttackAnimDuration), 0f, 1f);
                        if (hasWindupArt && normA > 0.62f) inWindup = true;
                        else inAction = true;
                    }
                }
                else if (u.CastAnimTimer > 0.04f)
                {
                    inAction = true;
                }

                bool inUnitView = IsTitleDiorama || u.BossTelegraphTimer > 0f || u.Id == SelectedUnitId || _selectedUnitSet.Contains(u.Id) || spriteCull.HasPoint(new Vector2(u.Position.X, u.Position.Y));
                bool effVisible = visible && inUnitView;
                if (!effVisible)
                {
                    if (_unitSprites.TryGetValue(u.Id, out var hiddenSp)) hiddenSp.Visible = false;
                    continue;
                }

                Texture2D? tex = SpriteVault.ForUnitDirectional(u, facingNorth, inAction, gatherKind, inWindup, isCarrying);
                if (tex == null) continue;
                if (inAction || inWindup) ActionPoseFramesRendered++;

                if (!_unitSprites.TryGetValue(u.Id, out var sp))
                {
                    ShaderMaterial? mat = SpriteVault.FantasySpriteShader != null
                        ? new ShaderMaterial { Shader = SpriteVault.FantasySpriteShader }
                        : null;
                    if (mat != null)
                    {
                        mat.SetShaderParameter(SnBuildPct, 1.0f);
                        mat.SetShaderParameter(SnDissolve, 0f);
                        mat.SetShaderParameter(SnUvRect, new Vector4(0f, 0f, 1f, 1f));
                    }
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

                sp.Visible = true;

                bool moving = u.Velocity.Length() > 5f;
                bool retreating = u.State == UnitState.Retreating;
                if (dirX < -0.20f) animSt.FacingFlipH = true;
                else if (dirX > 0.20f) animSt.FacingFlipH = false;

                // Warcraft-2 style distance-driven multi-frame directional walk sprite sheet
                UnitWalkSheet? walkSheet = (movingEarly && !inAction && !inWindup && !u.IsBurrowed && !isDragon && !isGryphon && !isBallista && !isHoverPsi)
                    ? SpriteVault.TryGetWalkSheet(u, isCarrying)
                    : null;
                bool usingWalkSheet = walkSheet != null;
                float cellW, cellH;
                Vector4 uvRect;
                if (walkSheet != null)
                {
                    int cols = Math.Max(1, walkSheet.Cols);
                    int rows = Math.Max(1, walkSheet.Rows);
                    int walkCol = ((int)MathF.Floor((animSt.WalkCycleDist / MathF.Max(8f, walkSheet.StridePixels)) * cols)) % cols;
                    if (walkCol < 0) walkCol += cols;
                    ResolveWalkSheetDir(animSt, dirX, dirY, walkSheet.Layout, facingNorth, animSt.FacingFlipH, out int walkRow, out bool sheetFlipH);
                    walkRow = Math.Clamp(walkRow, 0, rows - 1);
                    animSt.WalkDirRow = walkRow;
                    animSt.WalkFrameCol = walkCol;
                    animSt.UsingWalkSheet = true;
                    WalkSheetFramesRendered++;
                    if (sp.Texture != walkSheet.Texture) sp.Texture = walkSheet.Texture;
                    if (sp.Hframes != cols) sp.Hframes = cols;
                    if (sp.Vframes != rows) sp.Vframes = rows;
                    int frameIdx = walkRow * cols + walkCol;
                    if (sp.Frame != frameIdx) sp.Frame = frameIdx;
                    sp.FlipH = sheetFlipH;
                    cellW = MathF.Max(1f, walkSheet.Texture.GetWidth() / (float)cols);
                    cellH = MathF.Max(1f, walkSheet.Texture.GetHeight() / (float)rows);
                    uvRect = new Vector4(walkCol / (float)cols, walkRow / (float)rows, 1f / cols, 1f / rows);
                }
                else
                {
                    animSt.UsingWalkSheet = false;
                    if (sp.Hframes != 1) sp.Hframes = 1;
                    if (sp.Vframes != 1) sp.Vframes = 1;
                    if (sp.Frame != 0) sp.Frame = 0;
                    if (sp.Texture != tex) sp.Texture = tex;
                    sp.FlipH = animSt.FacingFlipH;
                    cellW = MathF.Max(1f, tex.GetWidth());
                    cellH = MathF.Max(1f, tex.GetHeight());
                    uvRect = new Vector4(0f, 0f, 1f, 1f);
                }

                // Continuous smooth 8-direction yaw banking (eliminates abrupt angle snapping!)
                float targetBank = MathF.Abs(dirX) * 0.18f;
                animSt.VisualBank += (targetBank - animSt.VisualBank) * Math.Clamp(dt * 10f, 0f, 1f);
                float bank = animSt.VisualBank;
                float dirScaleY = facingNorth ? 0.97f : (dirY > 0.35f ? 1.02f : 1.0f);

                float hop = 0f;
                float tilt = 0f;
                float squash = 0f;
                float actScaleX = 1f, actScaleY = 1f;
                float actionSwing = 0f;
                Vector2 lunge = Vector2.Zero;
                int animMode = (isDragon || isGryphon) ? 1 : (isBallista ? 2 : (isMounted ? 3 : 0));

                if (isDragon || isGryphon)
                {
                    // True soaring aerodynamic pitch + head-thrust when breathing fire or diving on attack (Dragon, Griffin & Vesperwing!)
                    tilt = moving ? Math.Clamp(u.Velocity.X / 140f, -1f, 1f) * 0.14f : MathF.Sin(_animTime * 2.1f + u.Id) * 0.03f;
                    float flyAtkNorm = u.CastAnimTimer > 0f
                        ? Math.Clamp(u.CastAnimTimer / 0.50f, 0f, 1f)
                        : (u.AttackAnimTimer > 0f ? Math.Clamp(u.AttackAnimTimer / 0.28f, 0f, 1f) : 0f);
                    if (flyAtkNorm > 0f)
                    {
                        float bp = MathF.Sin(flyAtkNorm * MathF.PI);
                        lunge = new Vector2(dirX, dirY) * (bp * 13.5f);
                        tilt += (sp.FlipH ? -1f : 1f) * bp * 0.16f;
                        actScaleX = 1f + bp * 0.09f;
                        actScaleY = 1f + bp * 0.04f;
                    }
                    float wingFlap = MathF.Sin(animSt.WingPhase);
                    float warpAtten = inWindup ? 0.35f : 0.65f;
                    actScaleX *= 1f + wingFlap * 0.032f * warpAtten;
                    actScaleY *= 1f - wingFlap * 0.048f * warpAtten;
                }
                else if (isHoverPsi)
                {
                    // Hovering psychic Cerebrate: smooth levitation pitch, zero biped leg-stride shear!
                    tilt = moving ? Math.Clamp(u.Velocity.X / 180f, -1f, 1f) * 0.08f : MathF.Sin(_animTime * 2.4f + u.Id) * 0.03f;
                    squash = MathF.Sin(_animTime * 3.0f + u.Id) * 0.03f;
                    if (u.CastAnimTimer > 0f)
                    {
                        float castP = MathF.Sin(Math.Clamp(u.CastAnimTimer / 0.50f, 0f, 1f) * MathF.PI);
                        actScaleX = 1f + castP * 0.07f;
                        actScaleY = 1f + castP * 0.07f;
                    }
                }
                else if (isBallista)
                {
                    // Zero humanoid bounce! Subtle wheeled carriage axle rumble + sharp firing RECOIL backward
                    hop = moving ? MathF.Sin(animSt.WheelAngle * 4f) * 1.1f : 0f;
                    if (u.AttackAnimTimer > 0f)
                    {
                        float rec = Math.Clamp(u.AttackAnimTimer / 0.28f, 0f, 1f);
                        float kick = MathF.Sin(rec * MathF.PI);
                        lunge = new Vector2(-dirX, -dirY) * (kick * 11.5f);
                        tilt -= (sp.FlipH ? -1f : 1f) * kick * 0.11f;
                        actionSwing = kick * 0.95f;
                        actScaleX = 1f - kick * 0.06f;
                        actScaleY = 1f + kick * 0.05f;
                    }
                    else if (u.AttackCooldownTimer > 0f && u.Spec.AttackCooldown > 0.2f)
                    {
                        // Gradual torsion bow-arm cocking tension as reload finishes
                        float reloadDone = Math.Clamp(1f - u.AttackCooldownTimer / u.Spec.AttackCooldown, 0f, 1f);
                        actionSwing = -0.52f * reloadDone;
                    }
                }
                else if (isMounted)
                {
                    // When a real mounted walk sheet drives hoof frames, suppress fake gallop bounce/tilt/squash!
                    if (usingWalkSheet)
                    {
                        hop = (animSt.WalkFrameCol == 1 || animSt.WalkFrameCol == 3) ? 1.6f : 0f;
                        tilt = dirX * 0.022f * animSt.WalkBlend;
                        squash = 0f;
                    }
                    else
                    {
                        // Continuous smooth 2-peak cavalry gallop gait (no half-cycle ground freeze!) + lance/bow action
                        float gallopWave = 0.5f - 0.5f * MathF.Cos(u.AnimPhase * 2f);
                        hop = gallopWave * 5.8f * animSt.WalkBlend;
                        tilt = MathF.Cos(u.AnimPhase) * 0.075f * animSt.WalkBlend + MathF.Sin(_animTime * 2.2f + u.Id) * 0.014f * (1f - animSt.WalkBlend);
                        squash = MathF.Sin(u.AnimPhase * 2f) * 0.038f * animSt.WalkBlend + MathF.Sin(_animTime * 2.6f + u.Id) * 0.015f * (1f - animSt.WalkBlend);
                    }
                    if (u.AttackAnimTimer > 0f)
                    {
                        float norm = Math.Clamp(u.AttackAnimTimer / MathF.Max(0.20f, u.AttackAnimDuration), 0f, 1f);
                        float st = MathF.Sin(norm * MathF.PI);
                        if (u.Spec.IsRanged)
                        {
                            lunge = new Vector2(-dirX, -dirY) * (st * 3.5f);
                            tilt -= (sp.FlipH ? -1f : 1f) * st * 0.07f;
                            actionSwing = -st * 0.35f;
                        }
                        else
                        {
                            lunge = new Vector2(dirX, dirY) * (st * 15f);
                            tilt += (sp.FlipH ? -1f : 1f) * st * 0.17f;
                            actionSwing = st * 0.78f;
                            actScaleX = 1f + st * 0.09f;
                            actScaleY = 1f - st * 0.05f;
                        }
                    }
                }
                else
                {
                    // When a real Warcraft-2 walk sheet drives leg frames, suppress fake pogo-hop, wobble & squash!
                    if (usingWalkSheet)
                    {
                        hop = (animSt.WalkFrameCol == 1 || animSt.WalkFrameCol == 3) ? 1.4f : 0f;
                        tilt = dirX * 0.024f * animSt.WalkBlend;
                        squash = 0f;
                    }
                    else
                    {
                        // Toned-down double-frequency stride paired with counter-scissoring leg shader
                        float strideBounce = 0.5f - 0.5f * MathF.Cos(u.AnimPhase * 2f);
                        hop = strideBounce * (retreating ? 2.4f : 1.8f) * animSt.WalkBlend;
                        tilt = (MathF.Sin(u.AnimPhase) * (retreating ? 0.036f : 0.026f) + dirX * 0.032f) * animSt.WalkBlend;
                        squash = MathF.Sin(u.AnimPhase * 2f) * 0.022f * animSt.WalkBlend + MathF.Sin(_animTime * 2.6f + u.Id) * 0.016f * (1f - animSt.WalkBlend);
                    }

                    bool isHeavy = u.IsHero || u.Type is UnitType.Champion or UnitType.Templar or UnitType.KnightRider or UnitType.Ravager or UnitType.HiveLeviathan or UnitType.RoyalGuard or UnitType.Berserker or UnitType.ForestGolem or UnitType.BoneColossus or UnitType.MagmaBehemoth;
                    if (u.AttackAnimTimer > 0f && !isCarrying)
                    {
                        if (u.IsBossSlam)
                        {
                            // True boss post-telegraph slam follow-through
                            float slamT = Math.Clamp(u.AttackAnimTimer / MathF.Max(0.20f, u.AttackAnimDuration), 0f, 1f);
                            float st = MathF.Sin(slamT * MathF.PI);
                            lunge = new Vector2(dirX, dirY) * (st * 14.5f);
                            actionSwing = 1.15f * st;
                            tilt += (sp.FlipH ? -1f : 1f) * st * 0.22f;
                            actScaleX = 1f + st * 0.11f;
                            actScaleY = 1f - st * 0.07f;
                        }
                        else
                        {
                            // Smooth C1 ease-in-out windup -> strike -> follow-through -> settle (zero jumps!)
                            float norm = Math.Clamp(u.AttackAnimTimer / MathF.Max(0.20f, u.AttackAnimDuration), 0f, 1f);
                            if (isHeavy && norm > 0.42f && norm < 0.50f && !_hitStopFired.ContainsKey(u.Id))
                            {
                                _hitStopFired[u.Id] = true;
                                _hitStopTimers[u.Id] = 0.032f;
                            }
                            if (_hitStopTimers.ContainsKey(u.Id)) norm = 0.46f;
                            float prog = 1f - norm; // 0 = start, 1 = end
                            float curve;
                            if (prog < 0.30f)
                                curve = -MathF.Sin((prog / 0.30f) * MathF.PI * 0.5f) * 0.45f; // smooth anticipation pull-back
                            else if (prog < 0.62f)
                            {
                                float st = (prog - 0.30f) / 0.32f;
                                curve = -0.45f + (0.5f - 0.5f * MathF.Cos(st * MathF.PI)) * 1.45f; // C1 drive to +1.0 strike peak
                            }
                            else
                            {
                                float rc = (prog - 0.62f) / 0.38f;
                                curve = (0.5f + 0.5f * MathF.Cos(rc * MathF.PI)); // C1 settle to 0
                            }
                            lunge = new Vector2(dirX, dirY) * (curve * 12.5f);
                            actionSwing = curve * 1.05f;
                            tilt += (sp.FlipH ? -1f : 1f) * curve * 0.22f;
                            actScaleX = 1f + MathF.Abs(curve) * 0.08f;
                            actScaleY = 1f - MathF.Max(0f, curve) * 0.06f;
                        }
                    }
                    else
                    {
                        _hitStopFired.Remove(u.Id);
                        if (u.CastAnimTimer > 0f)
                        {
                            float castP = MathF.Sin(Math.Clamp(u.CastAnimTimer / 0.50f, 0f, 1f) * MathF.PI);
                            hop += castP * 6.5f;
                            actionSwing = castP * 0.48f * MathF.Sin(_animTime * 11f);
                            actScaleX = 1f - castP * 0.03f;
                            actScaleY = 1f + castP * 0.06f;
                        }
                        else if (u.Spec.IsRanged && u.State == UnitState.Combat && u.AttackCooldownTimer > 0.04f && u.AttackCooldownTimer < 0.30f)
                        {
                            float draw = Math.Clamp((0.30f - u.AttackCooldownTimer) / 0.26f, 0f, 1f);
                            lunge = new Vector2(-dirX, -dirY) * (draw * 3.2f);
                            tilt -= (sp.FlipH ? -1f : 1f) * draw * 0.09f;
                            actionSwing = -0.32f * draw;
                        }
                        else if (!moving && (u.State == UnitState.Gathering || u.State == UnitState.Building))
                        {
                            // Synced directly to simulation gather cycle (0.80s period) so strikes hit on exact particle/SFX frame!
                            float gCycle = (u.GatherProgress % 0.80f) / 0.80f;
                            float sw = MathF.Sin(gCycle * MathF.Tau);
                            hop += MathF.Max(0f, -sw) * 1.2f;
                            actionSwing = -0.48f * sw;
                            tilt -= (sp.FlipH ? -1f : 1f) * (0.08f + sw * 0.08f);
                            actScaleX = 1f - sw * 0.03f;
                            actScaleY = 1f + sw * 0.04f;
                        }
                        else if (isCarrying && moving)
                        {
                            hop *= 0.72f;
                            actScaleX = 1.04f;
                            actScaleY = 0.96f;
                        }
                    }
                }

                // Smooth ease-out cubic spawn pop-in anchored to feet (never pops from zero!)
                if (animSt.SpawnPopTimer > 0f)
                {
                    float pt = Math.Clamp(1f - animSt.SpawnPopTimer / 0.32f, 0f, 1f);
                    float ease = 1f - MathF.Pow(1f - pt, 3f);
                    actScaleX *= 0.35f + 0.65f * ease;
                    actScaleY *= 0.20f + 0.80f * ease;
                }

                // Target directional hit-flinch recoil away from incoming blow
                Vector2 recoil = Vector2.Zero;
                if (u.HitFlashTimer > 0f)
                {
                    float hf = Math.Clamp(u.HitFlashTimer / 0.14f, 0f, 1f);
                    Vector2 rd = u.LastHitFromDir.LengthSquared() > 0.01f ? new Vector2(u.LastHitFromDir.X, u.LastHitFromDir.Y) : new Vector2(-dirX, -dirY);
                    recoil = rd * (hf * 5.5f);
                    tilt += (rd.X >= 0f ? 1f : -1f) * hf * 0.16f;
                }

                float desiredSize = GetDesiredUnitSize(u.Type, u.IsHero, u.IsCommander, u.IsLieutenant, u.Spec.IsMounted);
                bool isFlying = u.Spec.IsFlying;
                float flyLift = isFlying ? (30f + MathF.Sin(animSt.WingPhase - 1.1f) * 8.5f) : 0f;
                animSt.FlyLift = flyLift;
                animSt.VisualOffset = lunge + recoil;
                animSt.ShowingBackSprite = tex == SpriteVault.UnitBallistaBack || tex == SpriteVault.UnitCatapultBack;
                if (isFlying) hop = 0f;
                sp.ZIndex = isFlying ? 5 : 0; // Effective Z=7: strictly above ground sprites (2), strictly below _topFxLayer (10)!
                float baseScale = desiredSize / cellW;
                sp.Position = new Vector2(u.Position.X, u.Position.Y + 8f - hop - flyLift) + lunge + recoil;
                sp.Offset = new Vector2(0, -cellH * 0.445f); // true foot-contact pivot (y=242/256)
                sp.Rotation = tilt;
                sp.Scale = new Vector2(baseScale * (1f - squash * 0.5f) * actScaleX, baseScale * (1f + squash) * dirScaleY * actScaleY);
                bool hasBurrowedArt = u.Type == UnitType.SporeLurker && SpriteVault.UnitXenoSporeLurkerBurrowed != null;
                if (u.IsBurrowed)
                {
                    if (hasBurrowedArt)
                    {
                        sp.Position = new Vector2(u.Position.X, u.Position.Y + 6f);
                        sp.Rotation = 0f;
                        sp.Scale = new Vector2(baseScale * 0.92f, baseScale * 0.92f);
                    }
                    else
                    {
                        // Legacy fallback squash when bespoke burrowed sprite is absent
                        sp.Position = new Vector2(u.Position.X, u.Position.Y + 14f);
                        sp.Rotation = 0f;
                        sp.Scale = new Vector2(baseScale * 0.72f, baseScale * 0.28f);
                    }
                }

                var um = _unitMats[u.Id];
                if (um != null)
                {
                    um.SetShaderParameter(SnTime, _animTime + u.Id * 0.43f);
                    float uWind = _currentWindGust * 0.45f;
                    float uSway = u.IsBurrowed ? 0f : (u.IsLieutenant ? 0.015f : 0.008f);
                    float uBreath = u.IsBurrowed ? 0.010f : (isBallista ? 0.0f : 0.018f);
                    float uBank = (isBallista || u.IsBurrowed || usingWalkSheet) ? 0f : bank;
                    float uWalkAmp = (usingWalkSheet || !moving || isHoverPsi || u.IsBurrowed)
                        ? 0.0f
                        : (isBallista ? 0.028f : (isMounted ? 0.046f : (retreating ? 0.054f : 0.044f)));
                    if (u.IsBurrowed) actionSwing = 0f;
                    float uHit = u.HitFlashTimer > 0f ? Math.Clamp(u.HitFlashTimer / 0.14f, 0f, 1f) : 0f;
                    float uHeal = u.HealFlashTimer > 0f ? Math.Clamp(u.HealFlashTimer / 0.45f, 0f, 1f) : 0f;
                    float uEmBoost = isDragon ? (u.CastAnimTimer > 0f ? 1.85f : 0.52f) : -1f;
                    bool hadUState = _unitDynShaderCache.TryGetValue(u.Id, out var prevU);
                    if (!hadUState || MathF.Abs(prevU.WindGust - uWind) > 0.004f) um.SetShaderParameter(SnWindGust, uWind);
                    if (!hadUState || MathF.Abs(prevU.SwayAmp - uSway) > 0.0005f) um.SetShaderParameter(SnSwayAmp, uSway);
                    if (!hadUState || MathF.Abs(prevU.BreathAmp - uBreath) > 0.0005f) um.SetShaderParameter(SnBreathAmp, uBreath);
                    if (!hadUState || MathF.Abs(prevU.Bank - uBank) > 0.004f) um.SetShaderParameter(SnBank, uBank);
                    if (!hadUState || MathF.Abs(prevU.AnimMode - animMode) > 0.001f) um.SetShaderParameter(SnAnimMode, animMode);
                    if (isDragon || isGryphon) um.SetShaderParameter(SnWingPhase, animSt.WingPhase);
                    if (uWalkAmp > 0.001f || !hadUState || prevU.WalkAmp > 0.001f) um.SetShaderParameter(SnWalkPhase, isBallista ? animSt.WheelAngle : u.AnimPhase);
                    if (!hadUState || MathF.Abs(prevU.WalkAmp - uWalkAmp) > 0.001f) um.SetShaderParameter(SnWalkAmp, uWalkAmp);
                    if (!hadUState || MathF.Abs(prevU.ActionSwing - actionSwing) > 0.004f) um.SetShaderParameter(SnActionSwing, actionSwing);
                    if (!hadUState || MathF.Abs(prevU.HitFlash - uHit) > 0.005f) um.SetShaderParameter(SnHitFlash, uHit);
                    if (!hadUState || MathF.Abs(prevU.HealFlash - uHeal) > 0.005f) um.SetShaderParameter(SnHealFlash, uHeal);
                    if (!hadUState || prevU.UvRect != uvRect) um.SetShaderParameter(SnUvRect, uvRect);
                    bool emissive = isDragon || u.Type == UnitType.Acolyte || u.IsHero || u.BuffTimer > 0f || u.CastAnimTimer > 0f || u.OnCreep;
                    int heroSkin = (u.IsHero && u.Faction == LocalFaction) ? CosmeticHeroSkin : 0;
                    Color eCol = isDragon ? new Color(1f, 0.48f, 0.10f)
                        : (u.IsHero ? (heroSkin > 0
                            ? new Color(PlayerProfileData.GetHeroSkinEmissive(heroSkin).R, PlayerProfileData.GetHeroSkinEmissive(heroSkin).G, PlayerProfileData.GetHeroSkinEmissive(heroSkin).B)
                            : (u.Spec.IsXeno ? new Color(0.84f, 0.36f, 0.98f) : new Color(1f, 0.86f, 0.34f)))
                        : (u.BuffTimer > 0f ? (u.Spec.IsXeno ? new Color(0.62f, 1f, 0.30f) : new Color(1f, 0.66f, 0.22f))
                        : (u.OnCreep ? new Color(0.46f, 0.96f, 0.34f) : new Color(0.45f, 0.96f, 0.88f))));
                    var uKey = (u.Faction, LocalFaction, ColorblindMode, emissive, eCol.ToRgba32());
                    bool uKeyChanged = !_unitShaderCache.TryGetValue(u.Id, out var prevUKey) || prevUKey != uKey;
                    if (uKeyChanged)
                    {
                        _unitShaderCache[u.Id] = uKey;
                        ApplyFactionShaderParams(um, u.Faction, LocalFaction, emissive, eCol, ColorblindMode);
                    }
                    if (isDragon && (!hadUState || uKeyChanged || MathF.Abs(prevU.EmissiveBoost - uEmBoost) > 0.01f))
                        um.SetShaderParameter(SnEmissiveBoost, uEmBoost);
                    _unitDynShaderCache[u.Id] = new UnitDynShaderState
                    {
                        SwayAmp = uSway, BreathAmp = uBreath, Bank = uBank, AnimMode = animMode,
                        WalkAmp = uWalkAmp, ActionSwing = actionSwing, HitFlash = uHit, HealFlash = uHeal, EmissiveBoost = uEmBoost, WindGust = uWind,
                        UvRect = uvRect
                    };
                }
                // Multiplicative status tinting so Hero Skins / Slow / Summoned / Burrowed compose cleanly instead of overwriting!
                Color modCol = Colors.White;
                if (u.IsHero && u.Faction == LocalFaction && CosmeticHeroSkin > 0)
                {
                    var st = PlayerProfileData.GetHeroSkinTint(CosmeticHeroSkin);
                    modCol *= new Color(st.R, st.G, st.B, 1f);
                }
                if (u.IsSummoned) modCol *= new Color(0.72f, 0.92f, 1f, 0.82f);
                if (u.SlowTimer > 0f) modCol *= u.SlowIsAcid ? new Color(0.70f, 1f, 0.62f, 1f) : new Color(0.68f, 0.86f, 1f, 1f);
                if (u.IsBurrowed) modCol *= hasBurrowedArt ? new Color(0.88f, 0.78f, 1f, 0.88f) : new Color(0.54f, 0.34f, 0.76f, 0.24f);
                sp.Modulate = modCol;
            }

            SyncWorldObjectSprites();
        }

        private void SyncWorldObjectSprites()
        {
            if (_world == null || _spriteLayer == null) return;
            _worldObjSeen.Clear();

            void UpsertObjSprite(int key, Texture2D? tex, Vector2 pos, float targetPx, float offsetYFrac, bool visible)
            {
                if (tex == null) return;
                _worldObjSeen.Add(key);
                if (!_worldObjSprites.TryGetValue(key, out var sp) || !IsInstanceValid(sp))
                {
                    sp = new Sprite2D { TextureFilter = TextureFilterEnum.Linear, ZIndex = 0 };
                    _spriteLayer.AddChild(sp);
                    _worldObjSprites[key] = sp;
                }
                sp.Texture = tex;
                sp.Visible = visible;
                if (!visible) return;
                float sc = targetPx / Math.Max(1, tex.GetWidth());
                sp.Position = pos;
                sp.Offset = new Vector2(0, -tex.GetHeight() * offsetYFrac);
                sp.Scale = new Vector2(sc, sc);
            }

            for (int i = 0; i < _world.CreepNodes.Count; i++)
            {
                var cn = _world.CreepNodes[i];
                if (!cn.IsAlive || SpriteVault.PropBioCreepNode == null) continue;
                Int2 cnt = _world.Map.WorldToTile(cn.Position);
                bool vis = cn.Faction == LocalFaction || _world.Map.GetFog(cnt.X, cnt.Y) == FogState.Visible;
                float pulse = 0.94f + 0.06f * MathF.Sin(_animTime * 3.0f + cn.PulsePhase);
                UpsertObjSprite(100000 + cn.Id, SpriteVault.PropBioCreepNode, new Vector2(cn.Position.X, cn.Position.Y), 58f * pulse, 0.08f, vis);
            }
            for (int i = 0; i < _world.ControlBeacons.Count; i++)
            {
                var cb = _world.ControlBeacons[i];
                if (SpriteVault.PropStarwardenRelay == null) continue;
                Int2 bt = _world.Map.WorldToTile(cb.Position);
                bool vis = cb.Owner == LocalFaction || _world.Map.GetFog(bt.X, bt.Y) != FogState.Unexplored;
                UpsertObjSprite(200000 + cb.Id, SpriteVault.PropStarwardenRelay, new Vector2(cb.Position.X, cb.Position.Y), 76f, 0.18f, vis);
            }
            for (int i = 0; i < _world.Shrines.Count; i++)
            {
                var sh = _world.Shrines[i];
                Int2 st = _world.Map.WorldToTile(sh.Position);
                bool vis = _world.Map.GetFog(st.X, st.Y) != FogState.Unexplored;
                Texture2D? tex = sh.Kind == ShrineKind.HealingFountain ? SpriteVault.PropShrineFountain
                    : (sh.Kind == ShrineKind.ShrineOfFury ? SpriteVault.PropShrineFury : SpriteVault.PropMerchantCamp);
                float sz = sh.Kind == ShrineKind.MerchantCamp ? 100f : 92f;
                UpsertObjSprite(300000 + sh.Id, tex, new Vector2(sh.Position.X, sh.Position.Y + 6f), sz, 0.08f, vis);
            }

            List<int>? staleObjs = null;
            foreach (var kv in _worldObjSprites)
                if (!_worldObjSeen.Contains(kv.Key)) (staleObjs ??= new List<int>()).Add(kv.Key);
            if (staleObjs != null)
            {
                for (int i = 0; i < staleObjs.Count; i++)
                {
                    if (_worldObjSprites.TryGetValue(staleObjs[i], out var sp) && IsInstanceValid(sp)) sp.QueueFree();
                    _worldObjSprites.Remove(staleObjs[i]);
                }
            }
        }

        private static void ApplyFactionShaderParams(ShaderMaterial mat, FactionId faction, FactionId localFaction, bool emissive, Color emissiveCol, bool colorblind = false)
        {
            if (faction == localFaction)
            {
                mat.SetShaderParameter(SnTeamCol, colorblind ? new Color(0.16f, 0.80f, 1.0f) : new Color(0.24f, 0.58f, 0.98f));
                mat.SetShaderParameter(SnTeamTint, colorblind ? 0.36f : 0.0f);
                mat.SetShaderParameter(SnRimCol, colorblind ? new Color(0.42f, 0.94f, 1.0f) : new Color(0.55f, 0.84f, 1.0f));
                mat.SetShaderParameter(SnRimStrength, colorblind ? 0.32f : 0.24f);
            }
            else if (faction == FactionId.Ally)
            {
                mat.SetShaderParameter(SnTeamCol, new Color(0.20f, 0.86f, 0.64f));
                mat.SetShaderParameter(SnTeamTint, 0.45f);
                mat.SetShaderParameter(SnRimCol, new Color(0.48f, 0.98f, 0.78f));
                mat.SetShaderParameter(SnRimStrength, 0.28f);
            }
            else if (faction == FactionId.Rogue)
            {
                mat.SetShaderParameter(SnTeamCol, new Color(0.95f, 0.50f, 0.12f));
                mat.SetShaderParameter(SnTeamTint, 0.72f);
                mat.SetShaderParameter(SnRimCol, new Color(1.0f, 0.68f, 0.28f));
                mat.SetShaderParameter(SnRimStrength, 0.30f);
            }
            else if (faction != FactionId.Neutral)
            {
                mat.SetShaderParameter(SnTeamCol, colorblind ? new Color(0.98f, 0.62f, 0.12f) : new Color(0.88f, 0.20f, 0.18f));
                mat.SetShaderParameter(SnTeamTint, 0.72f);
                mat.SetShaderParameter(SnRimCol, colorblind ? new Color(1.0f, 0.76f, 0.26f) : new Color(1.0f, 0.42f, 0.34f));
                mat.SetShaderParameter(SnRimStrength, 0.30f);
            }
            else
            {
                mat.SetShaderParameter(SnTeamCol, new Color(0.76f, 0.56f, 0.24f));
                mat.SetShaderParameter(SnTeamTint, 0.55f);
                mat.SetShaderParameter(SnRimCol, new Color(0.95f, 0.78f, 0.42f));
                mat.SetShaderParameter(SnRimStrength, 0.22f);
            }

            mat.SetShaderParameter(SnEmissiveCol, emissiveCol);
            mat.SetShaderParameter(SnEmissiveBoost, emissive ? 0.65f : 0.0f);
        }

        private static float ValueNoise2D(float x, float y)
        {
            int ix = (int)MathF.Floor(x);
            int iy = (int)MathF.Floor(y);
            float fx = x - ix;
            float fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            static float H(int px, int py) => (((px * 374761393) ^ (py * 668265263)) & 1023) / 1023f;
            float a = H(ix, iy), b = H(ix + 1, iy), c = H(ix, iy + 1), d = H(ix + 1, iy + 1);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        private Color ComputeTerrainPixel(WorldMap map, int px, int py, int pxPerTile)
        {
            float wx = (px + 0.5f) / pxPerTile;
            float wy = (py + 0.5f) / pxPerTile;
            int tx = Math.Clamp((int)wx, 0, map.Width - 1);
            int ty = Math.Clamp((int)wy, 0, map.Height - 1);

            Color TileCol(TileKind k) => map.Preset switch
            {
                MapPreset.ShatteredHighland => k switch
                {
                    TileKind.Grass => new Color(0.22f, 0.30f, 0.16f),
                    TileKind.Dirt => new Color(0.36f, 0.31f, 0.24f),
                    TileKind.Forest => new Color(0.11f, 0.21f, 0.12f),
                    TileKind.OreVein => new Color(0.26f, 0.23f, 0.20f),
                    TileKind.Water => new Color(0.08f, 0.22f, 0.40f),
                    TileKind.Stone => new Color(0.20f, 0.21f, 0.26f),
                    TileKind.Bridge => new Color(0.42f, 0.31f, 0.20f),
                    TileKind.Cliff => new Color(0.14f, 0.14f, 0.18f),
                    TileKind.Lava => new Color(0.84f, 0.26f, 0.06f),
                    _ => new Color(0.22f, 0.30f, 0.16f)
                },
                MapPreset.CrownBasin => k switch
                {
                    TileKind.Grass => new Color(0.16f, 0.33f, 0.17f),
                    TileKind.Dirt => new Color(0.43f, 0.33f, 0.20f),
                    TileKind.Forest => new Color(0.09f, 0.22f, 0.12f),
                    TileKind.OreVein => new Color(0.25f, 0.23f, 0.19f),
                    TileKind.Water => new Color(0.07f, 0.28f, 0.48f),
                    TileKind.Stone => new Color(0.18f, 0.20f, 0.24f),
                    TileKind.Bridge => new Color(0.44f, 0.32f, 0.20f),
                    TileKind.Cliff => new Color(0.13f, 0.14f, 0.17f),
                    TileKind.Lava => new Color(0.84f, 0.26f, 0.06f),
                    _ => new Color(0.16f, 0.33f, 0.17f)
                },
                _ => k switch
                {
                    TileKind.Grass => new Color(0.19f, 0.34f, 0.14f),
                    TileKind.Dirt => new Color(0.42f, 0.31f, 0.20f),
                    TileKind.Forest => new Color(0.10f, 0.22f, 0.11f),
                    TileKind.OreVein => new Color(0.24f, 0.22f, 0.19f),
                    TileKind.Water => new Color(0.07f, 0.24f, 0.46f),
                    TileKind.Stone => new Color(0.18f, 0.19f, 0.23f),
                    TileKind.Bridge => new Color(0.44f, 0.32f, 0.20f),
                    TileKind.Cliff => new Color(0.13f, 0.13f, 0.17f),
                    TileKind.Lava => new Color(0.88f, 0.28f, 0.06f),
                    _ => new Color(0.19f, 0.34f, 0.14f)
                }
            };

            // Continuous bilinear blending across tile borders (zero checkerboard!)
            float sx = wx - 0.5f, sy = wy - 0.5f;
            int x0 = Math.Clamp((int)MathF.Floor(sx), 0, map.Width - 1);
            int y0 = Math.Clamp((int)MathF.Floor(sy), 0, map.Height - 1);
            int x1 = Math.Clamp(x0 + 1, 0, map.Width - 1);
            int y1 = Math.Clamp(y0 + 1, 0, map.Height - 1);
            float fx = sx - MathF.Floor(sx);
            float fy = sy - MathF.Floor(sy);
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            Color c00 = TileCol(map.GetTile(x0, y0));
            Color c10 = TileCol(map.GetTile(x1, y0));
            Color c01 = TileCol(map.GetTile(x0, y1));
            Color c11 = TileCol(map.GetTile(x1, y1));
            float r = (c00.R * (1f - fx) + c10.R * fx) * (1f - fy) + (c01.R * (1f - fx) + c11.R * fx) * fy;
            float g = (c00.G * (1f - fx) + c10.G * fx) * (1f - fy) + (c01.G * (1f - fx) + c11.G * fx) * fy;
            float b = (c00.B * (1f - fx) + c10.B * fx) * (1f - fy) + (c01.B * (1f - fx) + c11.B * fx) * fy;

            float nLarge = ValueNoise2D(wx * 0.24f, wy * 0.24f) - 0.5f;
            float nMed = ValueNoise2D(wx * 0.85f + 13.7f, wy * 0.85f + 7.3f) - 0.5f;
            float nFine = ValueNoise2D(wx * 3.1f + 41.2f, wy * 3.1f + 19.5f) - 0.5f;
            float shade = nLarge * 0.105f + nMed * 0.06f + nFine * 0.032f;

            TileKind k = map.GetTile(tx, ty);
            bool adjWater = map.GetTile(tx - 1, ty) == TileKind.Water || map.GetTile(tx + 1, ty) == TileKind.Water
                || map.GetTile(tx, ty - 1) == TileKind.Water || map.GetTile(tx, ty + 1) == TileKind.Water;
            bool adjLand = map.GetTile(tx - 1, ty) != TileKind.Water || map.GetTile(tx + 1, ty) != TileKind.Water
                || map.GetTile(tx, ty - 1) != TileKind.Water || map.GetTile(tx, ty + 1) != TileKind.Water;

            if (k == TileKind.Grass)
            {
                r += shade * 0.85f; g += shade * 1.18f; b += shade * 0.52f;
                if (nLarge > 0.20f) { r += 0.030f; g += 0.024f; }
                if (adjWater) { r = r * 0.65f + 0.13f; g = g * 0.65f + 0.12f; b = b * 0.65f + 0.08f; }
            }
            else if (k == TileKind.Dirt)
            {
                // Subtle worn flagstone & pebble road texture
                float pebble = ValueNoise2D(wx * 4.8f + 9.1f, wy * 4.8f + 3.7f);
                r += shade + (pebble > 0.66f ? 0.055f : 0f);
                g += shade * 0.90f + (pebble > 0.66f ? 0.048f : 0f);
                b += shade * 0.72f + (pebble > 0.66f ? 0.036f : 0f);
                if (adjWater) { r -= 0.05f; g -= 0.04f; b -= 0.02f; } // wet ford bank
            }
            else if (k == TileKind.Water)
            {
                if (adjLand)
                {
                    // Shallow turquoise shoreline edge
                    r += 0.06f + nMed * 0.05f; g += 0.14f + nMed * 0.09f; b += 0.12f + nMed * 0.10f;
                }
                else
                {
                    // Deep river cobalt
                    r -= 0.03f; g += nMed * 0.06f; b += 0.04f + nMed * 0.10f;
                }
            }
            else
            {
                r += shade; g += shade * 0.90f; b += shade * 0.75f;
            }

            // Warm worn foundation apron around Player & Enemy Keeps
            float dp = MathF.Sqrt((wx - (map.PlayerKeepTile.X + 1.5f)) * (wx - (map.PlayerKeepTile.X + 1.5f)) + (wy - (map.PlayerKeepTile.Y + 1.5f)) * (wy - (map.PlayerKeepTile.Y + 1.5f)));
            float de = MathF.Sqrt((wx - (map.EnemyKeepTile.X + 1.5f)) * (wx - (map.EnemyKeepTile.X + 1.5f)) + (wy - (map.EnemyKeepTile.Y + 1.5f)) * (wy - (map.EnemyKeepTile.Y + 1.5f)));
            if (dp < 3.4f || de < 3.4f)
            {
                float d = MathF.Min(dp, de);
                float apron = Math.Clamp(1f - d / 3.4f, 0f, 1f) * 0.32f;
                r = r * (1f - apron) + 0.44f * apron;
                g = g * (1f - apron) + 0.36f * apron;
                b = b * (1f - apron) + 0.25f * apron;
            }

            // Natural deep-forest/shadow vignette border along outer 2.6 tiles (no harsh void edge)
            float edgeTiles = MathF.Min(MathF.Min(wx, map.Width - wx), MathF.Min(wy, map.Height - wy));
            if (edgeTiles < 2.6f)
            {
                float ef = Math.Clamp(edgeTiles / 2.6f, 0f, 1f);
                float vig = 0.34f + 0.66f * (ef * ef * (3f - 2f * ef));
                r = r * vig + 0.028f * (1f - vig);
                g = g * vig + 0.055f * (1f - vig);
                b = b * vig + 0.036f * (1f - vig);
            }

            return new Color(Math.Clamp(r, 0f, 1f), Math.Clamp(g, 0f, 1f), Math.Clamp(b, 0f, 1f));
        }

        private void BakeTerrainTexture()
        {
            if (_world == null) return;
            var map = _world.Map;
            map.TerrainDirty = false;

            // 1. Primary path: crisp GPU hand-painted splatmap terrain shader (512x512 seamless tiles!)
            if (SpriteVault.FantasyTerrainShader != null && SpriteVault.TileGrass != null
                && SpriteVault.TileDirt != null && SpriteVault.TileWater != null && SpriteVault.TileStone != null)
            {
                _splatImage = Image.CreateEmpty(map.Width, map.Height, false, Image.Format.Rgba8);
                _lavaMaskImage = Image.CreateEmpty(map.Width, map.Height, false, Image.Format.R8);
                for (int ty = 0; ty < map.Height; ty++)
                    for (int tx = 0; tx < map.Width; tx++)
                    {
                        _splatImage.SetPixel(tx, ty, EncodeSplatPixel(map, tx, ty));
                        _lavaMaskImage.SetPixel(tx, ty, EncodeLavaPixel(map, tx, ty));
                    }

                _splatTex = ImageTexture.CreateFromImage(_splatImage);
                _lavaMaskTex = ImageTexture.CreateFromImage(_lavaMaskImage);
                if (_terrainSprite == null)
                {
                    _terrainSprite = new Sprite2D
                    {
                        Name = "GpuFantasyTerrain",
                        Centered = false,
                        ZIndex = -5,
                        TextureFilter = TextureFilterEnum.LinearWithMipmaps
                    };
                    AddChild(_terrainSprite);
                }
                bool isCaldera = map.Preset is MapPreset.ObsidianCaldera or MapPreset.CalderaRing;
                Texture2D grassTex = (isCaldera && SpriteVault.TileVolcanicRock != null) ? SpriteVault.TileVolcanicRock : SpriteVault.TileGrass;
                Texture2D grassLushTex = (!isCaldera && SpriteVault.TileGrassLush != null) ? SpriteVault.TileGrassLush : grassTex;
                Texture2D dirtTex = SpriteVault.TileDirt;
                Texture2D waterTex = SpriteVault.TileWater;
                Texture2D lavaTex = SpriteVault.TileLava ?? SpriteVault.TileWater;
                _terrainMat = new ShaderMaterial { Shader = SpriteVault.FantasyTerrainShader };
                _terrainMat.SetShaderParameter("u_splat_tex", _splatTex);
                _terrainMat.SetShaderParameter("u_lava_mask", _lavaMaskTex);
                _terrainMat.SetShaderParameter("u_grass_tex", grassTex);
                _terrainMat.SetShaderParameter("u_grass_lush_tex", grassLushTex);
                _terrainMat.SetShaderParameter("u_dirt_tex", dirtTex);
                _terrainMat.SetShaderParameter("u_water_tex", waterTex);
                _terrainMat.SetShaderParameter("u_lava_tex", lavaTex);
                _terrainMat.SetShaderParameter("u_stone_tex", SpriteVault.TileStone);
                _terrainMat.SetShaderParameter("u_map_tiles", new Vector2(map.Width, map.Height));
                _terrainMat.SetShaderParameter("u_is_lava", isCaldera ? 1.0f : 0.0f);
                _terrainMat.SetShaderParameter("u_night", _world?.NightFactor ?? 0f);
                Vector3 biomeTint = map.Preset switch
                {
                    MapPreset.ObsidianCaldera => new Vector3(1.06f, 0.88f, 0.82f),
                    MapPreset.CalderaRing => new Vector3(1.08f, 0.84f, 0.78f),
                    MapPreset.ShatteredHighland => new Vector3(0.95f, 0.92f, 0.88f),
                    MapPreset.BastionHighlands => new Vector3(0.92f, 0.98f, 1.03f),
                    MapPreset.CrownBasin => new Vector3(0.94f, 1.04f, 1.00f),
                    MapPreset.SunkenCitadel => new Vector3(0.88f, 0.98f, 1.08f),
                    MapPreset.SunkenRuinsCrossroads => new Vector3(1.04f, 0.98f, 0.88f),
                    MapPreset.ShatteredArchipelago => new Vector3(0.92f, 1.05f, 1.08f),
                    MapPreset.TwinContinents => new Vector3(0.96f, 1.03f, 0.98f),
                    MapPreset.EmeraldDelta => new Vector3(0.90f, 1.08f, 0.96f),
                    _ => new Vector3(1.02f, 1.02f, 0.96f)
                };
                _terrainMat.SetShaderParameter("u_biome_tint", biomeTint);
                _terrainSprite.Texture = grassTex;
                _terrainSprite.Scale = new Vector2(map.WorldWidth / grassTex.GetWidth(), map.WorldHeight / grassTex.GetHeight());
                _terrainSprite.Material = _terrainMat;
                _terrainSprite.Visible = true;
                return;
            }

            // 2. Fallback CPU bilinear terrain if shader/tiles unavailable
            if (_terrainSprite != null) _terrainSprite.Visible = false;
            const int pxPerTile = 8;
            int iw = map.Width * pxPerTile;
            int ih = map.Height * pxPerTile;
            if (_terrainBytes.Length != iw * ih * 3) _terrainBytes = new byte[iw * ih * 3];

            for (int py = 0; py < ih; py++)
            {
                int rowOff = py * iw;
                for (int px = 0; px < iw; px++)
                {
                    Color col = ComputeTerrainPixel(map, px, py, pxPerTile);
                    int off = (rowOff + px) * 3;
                    _terrainBytes[off] = (byte)(col.R * 255f);
                    _terrainBytes[off + 1] = (byte)(col.G * 255f);
                    _terrainBytes[off + 2] = (byte)(col.B * 255f);
                }
            }

            _terrainImage = Image.CreateFromData(iw, ih, false, Image.Format.Rgb8, _terrainBytes);
            _terrainTex = ImageTexture.CreateFromImage(_terrainImage);
        }

        private static Color EncodeSplatPixel(WorldMap map, int tx, int ty)
        {
            TileKind k = map.GetTile(tx, ty);
            float r = (k == TileKind.Dirt || k == TileKind.Bridge) ? 1f : 0f;
            float g = k == TileKind.Water ? 1f : 0f;
            float b = (k == TileKind.Stone || k == TileKind.Cliff) ? 1f : 0f;
            float a = k == TileKind.Forest ? 1f : 0f;
            // Subtle worn courtyard apron around Player & Enemy Keeps
            float dp = MathF.Sqrt((tx - (map.PlayerKeepTile.X + 1)) * (tx - (map.PlayerKeepTile.X + 1)) + (ty - (map.PlayerKeepTile.Y + 1)) * (ty - (map.PlayerKeepTile.Y + 1)));
            float de = MathF.Sqrt((tx - (map.EnemyKeepTile.X + 1)) * (tx - (map.EnemyKeepTile.X + 1)) + (ty - (map.EnemyKeepTile.Y + 1)) * (ty - (map.EnemyKeepTile.Y + 1)));
            if (dp < 3.2f || de < 3.2f)
                r = Math.Max(r, Math.Clamp(1f - MathF.Min(dp, de) / 3.2f, 0f, 1f) * 0.72f);
            return new Color(r, g, b, a);
        }

        private static Color EncodeLavaPixel(WorldMap map, int tx, int ty)
        {
            float l = map.GetTile(tx, ty) == TileKind.Lava ? 1f : 0f;
            return new Color(l, 0f, 0f, 1f);
        }

        private void ApplyIncrementalTerrainChanges()
        {
            if (_world == null) return;
            var map = _world.Map;
            map.TerrainDirty = false;

            if (map.ChangedTiles.Count > 0)
            {
                if (_splatImage != null && _splatTex != null)
                {
                    for (int i = 0; i < map.ChangedTiles.Count; i++)
                    {
                        var ct = map.ChangedTiles[i];
                        _splatImage.SetPixel(ct.X, ct.Y, EncodeSplatPixel(map, ct.X, ct.Y));
                        _lavaMaskImage?.SetPixel(ct.X, ct.Y, EncodeLavaPixel(map, ct.X, ct.Y));
                    }
                    _splatTex.Update(_splatImage);
                    if (_lavaMaskImage != null && _lavaMaskTex != null)
                        _lavaMaskTex.Update(_lavaMaskImage);
                    map.ChangedTiles.Clear();
                }
                else if (_terrainImage != null && _terrainTex != null)
                {
                    const int pxPerTile = 8;
                    int iw = map.Width * pxPerTile;
                    int ih = map.Height * pxPerTile;
                    for (int i = 0; i < map.ChangedTiles.Count; i++)
                    {
                        var ct = map.ChangedTiles[i];
                        int x0 = Math.Max(0, (ct.X - 2) * pxPerTile);
                        int x1 = Math.Min(iw - 1, (ct.X + 3) * pxPerTile - 1);
                        int y0 = Math.Max(0, (ct.Y - 2) * pxPerTile);
                        int y1 = Math.Min(ih - 1, (ct.Y + 3) * pxPerTile - 1);
                        for (int py = y0; py <= y1; py++)
                        {
                            for (int px = x0; px <= x1; px++)
                            {
                                Color col = ComputeTerrainPixel(map, px, py, pxPerTile);
                                int off = (py * iw + px) * 3;
                                _terrainBytes[off] = (byte)(col.R * 255f);
                                _terrainBytes[off + 1] = (byte)(col.G * 255f);
                                _terrainBytes[off + 2] = (byte)(col.B * 255f);
                                _terrainImage.SetPixel(px, py, col);
                            }
                        }
                    }
                    map.ChangedTiles.Clear();
                    _terrainTex.Update(_terrainImage);
                }
            }

            // Spawn falling-tree animations & persistent stumps for chopped trees
            if (map.DepletedForestTiles.Count > 0 && _spriteLayer != null)
            {
                for (int i = 0; i < map.DepletedForestTiles.Count; i++)
                {
                    var dt = map.DepletedForestTiles[i];
                    if (_propSpritesByTile.TryGetValue((dt.X, dt.Y), out var entry))
                    {
                        _propSpritesByTile.Remove((dt.X, dt.Y));
                        _propSprites.Remove(entry.Sprite);
                        if (_fallingTrees.Count >= MaxFallingTrees)
                        {
                            _fallingTrees[0].Sprite.QueueFree();
                            _fallingTrees.RemoveAt(0);
                        }
                        _fallingTrees.Add(new FallingTreeAnim
                        {
                            Sprite = entry.Sprite,
                            BasePos = entry.BasePos,
                            FallSign = ((dt.X + dt.Y) & 1) == 0 ? 1f : -1f,
                            BaseScale = entry.Sprite.Scale.X
                        });
                        SpawnBurst(entry.BasePos + new Vector2(0, -18f), new Color(0.28f, 0.62f, 0.24f), 10, 68f, 3.6f, 0.72f);
                    }
                    if (SpriteVault.PropTreeStump != null)
                    {
                        Vector2 spPos = new((dt.X + 0.5f) * WorldMap.TileSize, (dt.Y + 0.5f) * WorldMap.TileSize + 8f);
                        var stump = new Sprite2D
                        {
                            Texture = SpriteVault.PropTreeStump,
                            Position = spPos,
                            Offset = new Vector2(0, -SpriteVault.PropTreeStump.GetHeight() * 0.14f),
                            Scale = Vector2.One * (36f / Math.Max(1, SpriteVault.PropTreeStump.GetWidth())),
                            TextureFilter = TextureFilterEnum.Linear,
                            ZIndex = -1
                        };
                        _spriteLayer.AddChild(stump);
                        _stumpSprites.Add(stump);
                        StumpsCreated++;
                    }
                }
                map.DepletedForestTiles.Clear();
            }

            if (map.DepletedOreTiles.Count > 0)
            {
                for (int i = 0; i < map.DepletedOreTiles.Count; i++)
                {
                    var ot = map.DepletedOreTiles[i];
                    Vector2 orePos = new((ot.X + 0.5f) * WorldMap.TileSize, (ot.Y + 0.5f) * WorldMap.TileSize);
                    if (_propSpritesByTile.TryGetValue((ot.X, ot.Y), out var entry))
                    {
                        orePos = entry.BasePos;
                        _propSpritesByTile.Remove((ot.X, ot.Y));
                        _propSprites.Remove(entry.Sprite);
                        entry.Sprite.QueueFree();
                    }
                    SpawnBurst(orePos + new Vector2(0, -4f), new Color(0.78f, 0.68f, 0.48f, 0.90f), 8, 56f, 3.2f, 0.55f, rise: true);
                    Texture2D? pitTex = SpriteVault.DecalCrater ?? SpriteVault.PropRubbleCrown;
                    if (pitTex != null && _spriteLayer != null)
                    {
                        var pit = new Sprite2D
                        {
                            Texture = pitTex,
                            Position = orePos + new Vector2(0, 2f),
                            Scale = Vector2.One * (38f / Math.Max(1, pitTex.GetWidth())),
                            Modulate = new Color(0.68f, 0.62f, 0.56f, 0.78f),
                            TextureFilter = TextureFilterEnum.Linear,
                            ZIndex = -1
                        };
                        _spriteLayer.AddChild(pit);
                        _stumpSprites.Add(pit);
                    }
                }
                map.DepletedOreTiles.Clear();
            }
        }

        private void InitFogOverlay()
        {
            if (_world == null) return;
            _fogSprite?.QueueFree();

            var map = _world.Map;
            _fogImage = Image.CreateEmpty(map.Width, map.Height, false, Image.Format.R8);
            _fogTex = ImageTexture.CreateFromImage(_fogImage);
            _fogBytes = Array.Empty<byte>();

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
                _fogMat = new ShaderMaterial { Shader = shader };
                _fogMat.SetShaderParameter("fog_tex", _fogTex);
                _fogSprite.Material = _fogMat;
            }
            AddChild(_fogSprite);
            if (_overFogBeaconLayer == null)
            {
                _overFogBeaconLayer = new OverFogBeaconCanvas
                {
                    Name = "OverFogBeaconLayer",
                    ZIndex = 25,
                    OwnerRenderer = this,
                    Material = _unshadedMat
                };
                AddChild(_overFogBeaconLayer);
            }
        }

        private void DrawOverFogObjectiveBeacons(CanvasItem ci)
        {
            if (_world == null) return;
            for (int i = 0; i < _world.RelicDrops.Count; i++)
            {
                var rd = _world.RelicDrops[i];
                if (rd.Collected || !rd.IsObjectiveRelic) continue;
                Int2 rt = _world.Map.WorldToTile(rd.Position);
                if (_world.Map.GetFog(rt.X, rt.Y) != FogState.Unexplored) continue;
                bool sealedByGuards = _world.IsObjectiveRelicSealed(rd, out int sealGuards);
                Vector2 rp = new(rd.Position.X, rd.Position.Y + MathF.Sin(_animTime * 4f + rd.Id) * 4f);
                float pulse = 0.5f + 0.5f * MathF.Sin(_animTime * (sealedByGuards ? 5.8f : 4.5f) + rd.Id);
                Color glowCol = sealedByGuards
                    ? (ColorblindMode ? new Color(1f, 0.62f, 0.12f, 0.34f + pulse * 0.16f) : new Color(1f, 0.34f, 0.22f, 0.34f + pulse * 0.16f))
                    : new Color(0.28f, 0.92f, 1f, 0.34f + pulse * 0.16f);
                Color outerRing = sealedByGuards
                    ? (ColorblindMode ? new Color(1f, 0.66f, 0.14f, 0.88f) : new Color(1f, 0.36f, 0.24f, 0.84f))
                    : new Color(0.32f, 0.95f, 1f, 0.80f);
                Color innerRing = sealedByGuards
                    ? (ColorblindMode ? new Color(1f, 0.88f, 0.32f, 0.92f) : new Color(1f, 0.68f, 0.22f, 0.90f))
                    : new Color(1f, 0.88f, 0.32f, 0.90f);
                VisualCraft.DrawSoftGlow(ci, rp, 52f + pulse * 10f, glowCol);
                Vector2 relicBeaconTop = rp + new Vector2(0, -54f - pulse * 12f);
                ci.DrawLine(rp + new Vector2(0, -6f), relicBeaconTop, new Color(outerRing.R, outerRing.G, outerRing.B, 0.22f + pulse * 0.14f), 9.0f);
                ci.DrawLine(rp + new Vector2(0, -6f), relicBeaconTop, new Color(innerRing.R, innerRing.G, innerRing.B, 0.62f + pulse * 0.24f), 2.2f);
                float rtSpan = 24f + pulse * 4f;
                ci.DrawLine(rp + new Vector2(-rtSpan, -rtSpan), rp + new Vector2(-rtSpan + 8f, -rtSpan), outerRing, 2.2f);
                ci.DrawLine(rp + new Vector2(-rtSpan, -rtSpan), rp + new Vector2(-rtSpan, -rtSpan + 8f), outerRing, 2.2f);
                ci.DrawLine(rp + new Vector2(rtSpan, -rtSpan), rp + new Vector2(rtSpan - 8f, -rtSpan), outerRing, 2.2f);
                ci.DrawLine(rp + new Vector2(rtSpan, -rtSpan), rp + new Vector2(rtSpan, -rtSpan + 8f), outerRing, 2.2f);
                ci.DrawLine(rp + new Vector2(-rtSpan, rtSpan), rp + new Vector2(-rtSpan + 8f, rtSpan), outerRing, 2.2f);
                ci.DrawLine(rp + new Vector2(-rtSpan, rtSpan), rp + new Vector2(-rtSpan, rtSpan - 8f), outerRing, 2.2f);
                ci.DrawLine(rp + new Vector2(rtSpan, rtSpan), rp + new Vector2(rtSpan - 8f, rtSpan), outerRing, 2.2f);
                ci.DrawLine(rp + new Vector2(rtSpan, rtSpan), rp + new Vector2(rtSpan, rtSpan - 8f), outerRing, 2.2f);
                if (_fontBold != null)
                {
                    string rLbl = sealedByGuards ? (sealGuards >= 0 && sealGuards < _sealedRelicLabels.Length ? _sealedRelicLabels[sealGuards] : $"SEALED ({sealGuards})") : "RELIC";
                    DrawWorldLabelPill(ci, rp + new Vector2(0f, -38f - pulse * 4f), rLbl,
                        sealedByGuards ? (ColorblindMode ? new Color(1f, 0.78f, 0.26f) : new Color(1f, 0.58f, 0.40f)) : new Color(0.56f, 0.99f, 1f));
                }
            }
            if (_world.SideQuestActive && !_world.SideQuestCompleted)
            {
                Int2 qt = _world.Map.WorldToTile(_world.SideQuestTargetPos);
                if (_world.Map.GetFog(qt.X, qt.Y) == FogState.Unexplored)
                {
                    Vector2 qp = new(_world.SideQuestTargetPos.X, _world.SideQuestTargetPos.Y);
                    float qpPulse = 0.5f + 0.5f * MathF.Sin(_animTime * 4.5f);
                    float ds = 16f + qpPulse * 4f;
                    VisualCraft.DrawSoftGlow(ci, qp, 62f + qpPulse * 14f, new Color(1f, 0.84f, 0.24f, 0.30f + qpPulse * 0.14f));
                    Vector2 bonusQuestShaft = qp + new Vector2(0, -64f - qpPulse * 10f);
                    ci.DrawLine(qp + new Vector2(0, -4f), bonusQuestShaft, new Color(1f, 0.84f, 0.26f, 0.22f + qpPulse * 0.14f), 10f);
                    ci.DrawLine(qp + new Vector2(0, -4f), bonusQuestShaft, new Color(1f, 0.96f, 0.70f, 0.56f + qpPulse * 0.22f), 2.4f);
                    float qBob = MathF.Sin(_animTime * 4.0f) * 3.5f;
                    Vector2 qc = qp + new Vector2(0, -18f + qBob);
                    DrawQuad(ci, qc + new Vector2(0, -ds), qc + new Vector2(ds * 0.78f, 0), qc + new Vector2(0, ds), qc + new Vector2(-ds * 0.78f, 0), new Color(1f, 0.86f, 0.24f, 0.92f));
                    DrawQuad(ci, qc + new Vector2(0, -ds * 0.48f), qc + new Vector2(ds * 0.36f, 0), qc + new Vector2(0, ds * 0.48f), qc + new Vector2(-ds * 0.36f, 0), new Color(1f, 0.98f, 0.82f, 0.95f));
                    for (int qm = 0; qm < 2; qm++)
                    {
                        float qmt = (_animTime * 0.65f + qm * 0.5f) % 1.0f;
                        Vector2 bonusQuestMote = qp + new Vector2(MathF.Sin(_animTime * 3.0f + qm * 3.14f) * 12f, -8f - qmt * 48f);
                        ci.DrawCircle(bonusQuestMote, 2.2f * (1f - qmt * 0.35f), new Color(1f, 0.94f, 0.56f, MathF.Sin(qmt * MathF.PI) * 0.86f));
                    }
                    if (_fontBold != null)
                        DrawWorldLabelPill(ci, qp + new Vector2(0f, -ds - 28f), "BONUS QUEST", new Color(1f, 0.92f, 0.44f, 0.95f));
                }
            }
            if (_world.ActiveMissionId > 0 && _world.ActiveMissionGoalKind == MissionGoalKind.DestroyStructures)
            {
                for (int i = 0; i < _world.Buildings.Count; i++)
                {
                    var bd = _world.Buildings[i];
                    if (!bd.IsAlive || bd.Faction != FactionId.Enemy || bd.Type != _world.MissionGoalTargetBuilding) continue;
                    Int2 bt = _world.Map.WorldToTile(bd.Center);
                    if (_world.Map.GetFog(bt.X, bt.Y) != FogState.Unexplored) continue;
                    Vector2 bp = new(bd.Center.X, bd.Center.Y);
                    float pulse = 0.5f + 0.5f * MathF.Sin(_animTime * 4.2f + bd.Id);
                    Color tgtGlow = ColorblindMode ? new Color(1f, 0.62f, 0.12f, 0.30f + pulse * 0.14f) : new Color(1f, 0.36f, 0.24f, 0.28f + pulse * 0.14f);
                    Color tgtRing = ColorblindMode ? new Color(1f, 0.70f, 0.14f, 0.86f) : new Color(1f, 0.42f, 0.28f, 0.78f);
                    Color tgtTxt = ColorblindMode ? new Color(1f, 0.82f, 0.28f) : new Color(1f, 0.64f, 0.44f);
                    VisualCraft.DrawSoftGlow(ci, bp, 58f + pulse * 10f, tgtGlow);
                    float missionTgtBracket = 30f + pulse * 6f;
                    float tArm = 11f;
                    ci.DrawLine(bp + new Vector2(-missionTgtBracket, -missionTgtBracket), bp + new Vector2(-missionTgtBracket + tArm, -missionTgtBracket), tgtRing, 2.8f);
                    ci.DrawLine(bp + new Vector2(-missionTgtBracket, -missionTgtBracket), bp + new Vector2(-missionTgtBracket, -missionTgtBracket + tArm), tgtRing, 2.8f);
                    ci.DrawLine(bp + new Vector2(missionTgtBracket, -missionTgtBracket), bp + new Vector2(missionTgtBracket - tArm, -missionTgtBracket), tgtRing, 2.8f);
                    ci.DrawLine(bp + new Vector2(missionTgtBracket, -missionTgtBracket), bp + new Vector2(missionTgtBracket, -missionTgtBracket + tArm), tgtRing, 2.8f);
                    ci.DrawLine(bp + new Vector2(-missionTgtBracket, missionTgtBracket), bp + new Vector2(-missionTgtBracket + tArm, missionTgtBracket), tgtRing, 2.8f);
                    ci.DrawLine(bp + new Vector2(-missionTgtBracket, missionTgtBracket), bp + new Vector2(-missionTgtBracket, missionTgtBracket - tArm), tgtRing, 2.8f);
                    ci.DrawLine(bp + new Vector2(missionTgtBracket, missionTgtBracket), bp + new Vector2(missionTgtBracket - tArm, missionTgtBracket), tgtRing, 2.8f);
                    ci.DrawLine(bp + new Vector2(missionTgtBracket, missionTgtBracket), bp + new Vector2(missionTgtBracket, missionTgtBracket - tArm), tgtRing, 2.8f);
                    if (_fontBold != null)
                        DrawWorldLabelPill(ci, bp + new Vector2(0f, -46f - pulse * 4f), "TARGET", tgtTxt);
                }
            }

            // Dynamic atmospheric weather overlay drawn ABOVE fog so rain/snow/embers never vanish over unexplored terrain
            DrawWeatherOverlay(ci);

            // Pending order reticles & live rally preview drawn ABOVE fog so player cursor stays crisp when targeting unexplored terrain
            DrawPendingOrderReticles(ci);
        }

        private void DrawWorldLabelPill(CanvasItem ci, Vector2 center, string text, Color col, int fontSize = 11)
        {
            if (_fontBold == null || string.IsNullOrEmpty(text)) return;
            float textW = _fontBold.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize).X;
            float pw = MathF.Max(46f, textW + 14f);
            float ph = fontSize + 6f;
            Rect2 pr = new(center.X - pw * 0.5f, center.Y - ph * 0.5f, pw, ph);
            ci.DrawRect(new Rect2(pr.Position + new Vector2(1f, 1.5f), pr.Size), new Color(0f, 0f, 0f, 0.45f));
            ci.DrawRect(pr, new Color(0.04f, 0.05f, 0.09f, 0.88f));
            ci.DrawLine(new Vector2(pr.Position.X + 2f, pr.Position.Y + 1f), new Vector2(pr.End.X - 2f, pr.Position.Y + 1f), new Color(col.R, col.G, col.B, 0.30f), 1.0f);
            ci.DrawRect(pr, new Color(col.R, col.G, col.B, 0.76f), false, 1.15f);
            ci.DrawString(_fontBold, new Vector2(center.X - textW * 0.5f, center.Y + fontSize * 0.34f), text, HorizontalAlignment.Left, -1, fontSize, col);
        }

        private void DrawPendingOrderReticles(CanvasItem ci)
        {
            if (SuppressPendingReticle) return;
            void DrawReticlePill(Vector2 pos, string text, Color col)
            {
                if (_fontBold == null) return;
                float textW = _fontBold.GetStringSize(text, HorizontalAlignment.Left, -1, 11).X;
                float pw = MathF.Max(52f, textW + 14f);
                Rect2 pr = new(pos.X - 5f, pos.Y - 12f, pw, 16f);
                ci.DrawRect(new Rect2(pr.Position + new Vector2(1f, 1.5f), pr.Size), new Color(0f, 0f, 0f, 0.45f));
                ci.DrawRect(pr, new Color(0.04f, 0.05f, 0.09f, 0.88f));
                ci.DrawLine(new Vector2(pr.Position.X + 2f, pr.Position.Y + 1f), new Vector2(pr.End.X - 2f, pr.Position.Y + 1f), new Color(col.R, col.G, col.B, 0.30f), 1.0f);
                ci.DrawRect(pr, new Color(col.R, col.G, col.B, 0.76f), false, 1.15f);
                ci.DrawString(_fontBold, new Vector2(pos.X + 2f, pos.Y), text, HorizontalAlignment.Left, -1, 11, col);
            }
            if (PendingZoneOrder.HasValue)
            {
                Color c = PendingZoneOrder.Value switch
                {
                    SquadOrderType.HoldZone => new Color(0.32f, 0.85f, 1f, 0.85f),
                    SquadOrderType.HuntArea => new Color(1f, 0.72f, 0.25f, 0.85f),
                    SquadOrderType.AttackTarget => ColorblindMode ? new Color(1f, 0.68f, 0.14f, 0.88f) : new Color(1f, 0.34f, 0.32f, 0.85f),
                    _ => new Color(0.95f, 0.85f, 0.38f, 0.85f)
                };
                float p = 1f + MathF.Sin(_animTime * 6f) * 0.03f;
                float zRad = 220f * p;
                ci.DrawArc(CursorWorldPos, zRad, 0, Mathf.Tau, 48, new Color(c.R, c.G, c.B, 0.50f), 2.8f);
                for (int zt = 0; zt < 4; zt++)
                {
                    float ang = zt * MathF.PI * 0.5f;
                    Vector2 zDir = new(MathF.Cos(ang), MathF.Sin(ang));
                    Vector2 zoneCompassTick = CursorWorldPos + zDir * zRad;
                    ci.DrawLine(zoneCompassTick - zDir * 14f, zoneCompassTick + zDir * 6f, new Color(c.R, c.G, c.B, 0.86f), 2.4f);
                }
                DrawQuad(ci, CursorWorldPos + new Vector2(0, -10.5f), CursorWorldPos + new Vector2(10.5f, 0),
                    CursorWorldPos + new Vector2(0, 10.5f), CursorWorldPos + new Vector2(-10.5f, 0), new Color(0.04f, 0.05f, 0.09f, 0.82f));
                DrawQuad(ci, CursorWorldPos + new Vector2(0, -8f), CursorWorldPos + new Vector2(8f, 0),
                    CursorWorldPos + new Vector2(0, 8f), CursorWorldPos + new Vector2(-8f, 0), c);
                string zTag = PendingZoneOrder.Value switch
                {
                    SquadOrderType.HoldZone => "HOLD ZONE",
                    SquadOrderType.HuntArea => "HUNT AREA",
                    SquadOrderType.AttackTarget => "ATTACK ZONE",
                    _ => "ZONE"
                };
                DrawReticlePill(CursorWorldPos + new Vector2(14f, -14f), zTag, c);
            }

            if (PendingMoveMode)
            {
                var curKind = PendingOrderCursor ?? PendingOrderCursorKind.Move;
                float p = 1f + MathF.Sin(_animTime * 7f) * 0.14f;
                if (curKind == PendingOrderCursorKind.AttackMove)
                {
                    Color amCol = ColorblindMode ? new Color(1f, 0.72f, 0.14f, 0.94f) : new Color(1f, 0.32f, 0.26f, 0.94f);
                    float r = 20f * p;
                    ci.DrawArc(CursorWorldPos, r, 0, Mathf.Tau, 28, amCol, 2.8f);
                    ci.DrawLine(CursorWorldPos + new Vector2(-r - 8f, 0), CursorWorldPos + new Vector2(-6f, 0), amCol, 2.4f);
                    ci.DrawLine(CursorWorldPos + new Vector2(6f, 0), CursorWorldPos + new Vector2(r + 8f, 0), amCol, 2.4f);
                    ci.DrawLine(CursorWorldPos + new Vector2(0, -r - 8f), CursorWorldPos + new Vector2(0, -6f), amCol, 2.4f);
                    ci.DrawLine(CursorWorldPos + new Vector2(0, 6f), CursorWorldPos + new Vector2(0, r + 8f), amCol, 2.4f);
                    DrawReticlePill(CursorWorldPos + new Vector2(-40f, -r - 12f), "ATTACK-MOVE", amCol);
                }
                else if (curKind == PendingOrderCursorKind.Patrol)
                {
                    Color ptCol = new(0.36f, 0.84f, 1f, 0.94f);
                    float d = 18f * p;
                    ci.DrawLine(CursorWorldPos + new Vector2(0, -d), CursorWorldPos + new Vector2(d, 0), ptCol, 2.6f);
                    ci.DrawLine(CursorWorldPos + new Vector2(d, 0), CursorWorldPos + new Vector2(0, d), ptCol, 2.6f);
                    ci.DrawLine(CursorWorldPos + new Vector2(0, d), CursorWorldPos + new Vector2(-d, 0), ptCol, 2.6f);
                    ci.DrawLine(CursorWorldPos + new Vector2(-d, 0), CursorWorldPos + new Vector2(0, -d), ptCol, 2.6f);
                    Vector2 patrolCoreDot = CursorWorldPos;
                    ci.DrawCircle(patrolCoreDot, 3.8f, new Color(0.84f, 0.98f, 1f, 0.95f));
                    DrawReticlePill(CursorWorldPos + new Vector2(-24f, -d - 10f), "PATROL", ptCol);
                }
                else if (curKind == PendingOrderCursorKind.Bombard)
                {
                    Color bmCol = new(1f, 0.56f, 0.16f, 0.92f);
                    ci.DrawCircle(CursorWorldPos, 68f, new Color(bmCol.R, bmCol.G, bmCol.B, 0.14f));
                    ci.DrawArc(CursorWorldPos, 68f * (0.96f + 0.04f * p), 0, Mathf.Tau, 36, bmCol, 2.6f);
                    ci.DrawArc(CursorWorldPos, 14f * p, 0, Mathf.Tau, 20, new Color(1f, 0.88f, 0.36f, 0.90f), 2.2f);
                    float bombardTick = 68f * (0.96f + 0.04f * p);
                    ci.DrawLine(CursorWorldPos + new Vector2(0, -bombardTick - 10f), CursorWorldPos + new Vector2(0, -bombardTick + 8f), bmCol, 2.6f);
                    ci.DrawLine(CursorWorldPos + new Vector2(0, bombardTick - 8f), CursorWorldPos + new Vector2(0, bombardTick + 10f), bmCol, 2.6f);
                    ci.DrawLine(CursorWorldPos + new Vector2(-bombardTick - 10f, 0), CursorWorldPos + new Vector2(-bombardTick + 8f, 0), bmCol, 2.6f);
                    ci.DrawLine(CursorWorldPos + new Vector2(bombardTick - 8f, 0), CursorWorldPos + new Vector2(bombardTick + 10f, 0), bmCol, 2.6f);
                    float diagB = bombardTick * 0.7071f;
                    Color bmSub = new(1f, 0.76f, 0.30f, 0.66f);
                    ci.DrawLine(CursorWorldPos + new Vector2(-diagB, -diagB), CursorWorldPos + new Vector2(-diagB * 0.80f, -diagB * 0.80f), bmSub, 2.0f);
                    ci.DrawLine(CursorWorldPos + new Vector2(diagB, -diagB), CursorWorldPos + new Vector2(diagB * 0.80f, -diagB * 0.80f), bmSub, 2.0f);
                    ci.DrawLine(CursorWorldPos + new Vector2(-diagB, diagB), CursorWorldPos + new Vector2(-diagB * 0.80f, diagB * 0.80f), bmSub, 2.0f);
                    ci.DrawLine(CursorWorldPos + new Vector2(diagB, diagB), CursorWorldPos + new Vector2(diagB * 0.80f, diagB * 0.80f), bmSub, 2.0f);
                    DrawReticlePill(CursorWorldPos + new Vector2(-30f, -74f), "BOMBARD", bmCol);
                }
                else
                {
                    ci.DrawArc(CursorWorldPos, 22f * p, 0, Mathf.Tau, 28, new Color(0.28f, 0.96f, 0.78f, 0.90f), 2.6f);
                    ci.DrawArc(CursorWorldPos, 10f, 0, Mathf.Tau, 20, new Color(1f, 0.92f, 0.42f, 0.85f), 2.0f);
                    ci.DrawCircle(CursorWorldPos, 4f, new Color(0.62f, 1f, 0.90f));
                    float moveCursorTick = 22f * p;
                    Color mvTickCol = new(0.34f, 0.98f, 0.82f, 0.94f);
                    ci.DrawLine(CursorWorldPos + new Vector2(0, -moveCursorTick - 5f), CursorWorldPos + new Vector2(0, -moveCursorTick + 4f), mvTickCol, 2.0f);
                    ci.DrawLine(CursorWorldPos + new Vector2(0, moveCursorTick - 4f), CursorWorldPos + new Vector2(0, moveCursorTick + 5f), mvTickCol, 2.0f);
                    ci.DrawLine(CursorWorldPos + new Vector2(-moveCursorTick - 5f, 0), CursorWorldPos + new Vector2(-moveCursorTick + 4f, 0), mvTickCol, 2.0f);
                    ci.DrawLine(CursorWorldPos + new Vector2(moveCursorTick - 4f, 0), CursorWorldPos + new Vector2(moveCursorTick + 5f, 0), mvTickCol, 2.0f);
                    DrawReticlePill(CursorWorldPos + new Vector2(-20f, -28f), "MOVE", mvTickCol);
                }
            }

            if (!IsTitleDiorama && HoveredAbilityHeroId >= 0 && _world != null)
            {
                var abH = _world.GetUnit(HoveredAbilityHeroId);
                if (abH != null && abH.IsAlive && !abH.IsHiddenInside && abH.IsHero && abH.Faction == LocalFaction)
                {
                    var (abRad, seekFoe, isAllyBuff, isSummon) = GameCatalog.GetHeroSkillPreviewSpec(abH.HeroLineage, HoveredAbilityIsUlt);
                    bool abXeno = abH.Spec.IsXeno;
                    Vector2 heroPos = new(abH.Position.X, abH.Position.Y);
                    Vector2 previewCenter = heroPos;
                    Color abCol = isAllyBuff || isSummon
                        ? (abXeno ? new Color(0.56f, 1.0f, 0.42f) : new Color(0.42f, 0.96f, 0.62f))
                        : (abXeno
                            ? (HoveredAbilityIsUlt ? new Color(0.84f, 0.42f, 1.0f) : new Color(0.54f, 0.98f, 0.34f))
                            : (HoveredAbilityIsUlt ? new Color(1.0f, 0.66f, 0.22f) : (abRad >= 200f || seekFoe ? new Color(0.38f, 0.86f, 1.0f) : new Color(1.0f, 0.48f, 0.28f))));
                    if (seekFoe)
                    {
                        const float castRng = 210f;
                        const int castSegs = 28;
                        float cRot = _animTime * 0.25f;
                        for (int cs = 0; cs < castSegs; cs += 2)
                            ci.DrawArc(heroPos, castRng, cRot + cs * (Mathf.Tau / castSegs), cRot + (cs + 1) * (Mathf.Tau / castSegs), 4, new Color(abCol.R, abCol.G, abCol.B, 0.30f), 1.4f);
                        float bestFoeDist = castRng;
                        UnitEntity? bestFoe = null;
                        for (int fi = 0; fi < _world.Units.Count; fi++)
                        {
                            var cand = _world.Units[fi];
                            if (!cand.IsAlive || cand.IsHiddenInside || !SimulationWorld.AreHostile(abH.Faction, cand.Faction)) continue;
                            if (!_world.IsUnitDetected(cand, LocalFaction)) continue;
                            float d = Vec2.Distance(abH.Position, cand.Position);
                            if (d <= bestFoeDist) { bestFoeDist = d; bestFoe = cand; }
                        }
                        if (bestFoe != null)
                        {
                            previewCenter = new Vector2(bestFoe.Position.X, bestFoe.Position.Y);
                            ci.DrawLine(heroPos, previewCenter, new Color(abCol.R, abCol.G, abCol.B, 0.48f), 1.8f);
                        }
                    }
                    float abPulse = 0.5f + 0.5f * MathF.Sin(_animTime * 5.2f);
                    ci.DrawCircle(previewCenter, abRad, new Color(abCol.R, abCol.G, abCol.B, 0.08f));
                    ci.DrawArc(previewCenter, abRad, 0f, Mathf.Tau, 56, new Color(abCol.R, abCol.G, abCol.B, 0.58f + abPulse * 0.22f), 2.2f);
                    for (int tt = 0; tt < 4; tt++)
                    {
                        float tang = tt * MathF.PI * 0.5f;
                        Vector2 tDir = new(MathF.Cos(tang), MathF.Sin(tang));
                        Vector2 tickPt = previewCenter + tDir * abRad;
                        ci.DrawLine(tickPt - tDir * 9f, tickPt + tDir * 5f, new Color(abCol.R, abCol.G, abCol.B, 0.90f), 2.0f);
                    }
                    if (!isSummon)
                    {
                        for (int ui = 0; ui < _world.Units.Count; ui++)
                        {
                            var tu = _world.Units[ui];
                            if (!tu.IsAlive || tu.IsHiddenInside) continue;
                            bool matchTeam = isAllyBuff ? (tu.Faction == LocalFaction) : (SimulationWorld.AreHostile(abH.Faction, tu.Faction) && _world.IsUnitDetected(tu, LocalFaction));
                            if (!matchTeam) continue;
                            Vector2 tp = new(tu.Position.X, tu.Position.Y);
                            if (tp.DistanceTo(previewCenter) <= abRad)
                                ci.DrawArc(tp, MathF.Max(10f, tu.Spec.Radius + 5f + abPulse * 2.5f), 0f, Mathf.Tau, 18, new Color(abCol.R, abCol.G, abCol.B, 0.78f), 1.8f);
                        }
                    }
                    if (_fontBold != null)
                    {
                        string abName = HoveredAbilityIsUlt ? GameCatalog.GetHeroUltShortLabel(abH.HeroLineage) : GameCatalog.GetHeroSkillShortLabel(abH.HeroLineage);
                        string abTag = isAllyBuff ? "AURA" : (abRad >= 230f && !seekFoe ? "RNG" : "AoE");
                        DrawWorldLabelPill(ci, previewCenter + new Vector2(0f, -abRad - 12f), $"{abName} • {(int)abRad} {abTag}", new Color(abCol.R, abCol.G, abCol.B, 0.98f), 10);
                    }
                }
            }

            if (PendingRallyBuildingId >= 0 && _world != null)
            {
                var rb = _world.GetBuilding(PendingRallyBuildingId);
                if (rb != null && rb.IsAlive)
                {
                    UnitEntity? hovLeader = null;
                    if (rb.Type is not (BuildingType.Keep or BuildingType.Overhive))
                    {
                        Vec2 cw = new(CursorWorldPos.X, CursorWorldPos.Y);
                        float bestLd = 44f;
                        for (int ui = 0; ui < _world.Units.Count; ui++)
                        {
                            var cand = _world.Units[ui];
                            if (!cand.IsAlive || cand.IsHiddenInside || cand.Faction != LocalFaction || cand.IsWorker) continue;
                            if (!cand.IsHero && !cand.IsLieutenant) continue;
                            float d = Vec2.Distance(cw, cand.Position);
                            if (d < bestLd) { bestLd = d; hovLeader = cand; }
                        }
                    }
                    Int2 hovTile = _world.Map.WorldToTile(new Vec2(CursorWorldPos.X, CursorWorldPos.Y));
                    TileKind hovKind = _world.Map.InBounds(hovTile.X, hovTile.Y) ? _world.Map.GetTile(hovTile.X, hovTile.Y) : TileKind.Grass;
                    bool hovOre = hovLeader == null && hovKind == TileKind.OreVein;
                    bool hovWood = hovLeader == null && hovKind == TileKind.Forest;
                    Color rpLineCol = hovLeader != null ? new Color(0.36f, 0.92f, 1f, 0.92f) : (hovOre ? new Color(1f, 0.86f, 0.24f, 0.90f) : (hovWood ? new Color(0.32f, 0.96f, 0.48f, 0.90f) : new Color(0.46f, 0.84f, 1f, 0.85f)));
                    Color rpFlagCol = hovLeader != null ? new Color(0.28f, 0.88f, 1f, 0.96f) : (hovOre ? new Color(1f, 0.78f, 0.16f, 0.96f) : (hovWood ? new Color(0.24f, 0.88f, 0.40f, 0.96f) : new Color(0.28f, 0.76f, 1f, 0.95f)));
                    Vector2 destPt = hovLeader != null ? new Vector2(hovLeader.Position.X, hovLeader.Position.Y) : CursorWorldPos;
                    Vector2 bc = new(rb.Center.X, rb.Center.Y);
                    Vector2 delta = destPt - bc;
                    float total = delta.Length();
                    if (total > 16f)
                    {
                        Vector2 dir = delta / total;
                        Vector2 perp = new(-dir.Y, dir.X);
                        float rallyPreviewFlow = (_animTime * 46f) % 18f;
                        for (float d = 16f + rallyPreviewFlow; d < total - 10f; d += 18f)
                            ci.DrawLine(bc + dir * d, bc + dir * MathF.Min(d + 9f, total - 10f), rpLineCol, 2.5f);
                        if (total > 44f)
                        {
                            float chevD = 24f + ((_animTime * 76f) % MathF.Max(34f, total - 34f));
                            if (chevD < total - 12f)
                            {
                                Vector2 rallyPreviewChev = bc + dir * chevD;
                                ci.DrawLine(rallyPreviewChev - dir * 8f + perp * 6f, rallyPreviewChev, rpLineCol, 2.4f);
                                ci.DrawLine(rallyPreviewChev - dir * 8f - perp * 6f, rallyPreviewChev, rpLineCol, 2.4f);
                            }
                        }
                    }
                    if (hovLeader != null)
                        ci.DrawArc(destPt, 24f + MathF.Sin(_animTime * 7f) * 3f, 0, Mathf.Tau, 24, rpFlagCol, 2.6f);
                    else
                        ci.DrawCircle(destPt, 4.8f, new Color(rpFlagCol.R, rpFlagCol.G, rpFlagCol.B, 0.72f));
                    ci.DrawLine(destPt + new Vector2(-1f, 0), destPt + new Vector2(-1f, -31f), new Color(0.24f, 0.17f, 0.08f, 0.85f), 2.0f);
                    ci.DrawLine(destPt, destPt + new Vector2(0, -31f), new Color(1f, 0.88f, 0.44f), 2.5f);
                    Vector2 rallyFinialTip = destPt + new Vector2(0, -36.5f);
                    DrawTri(ci, rallyFinialTip, destPt + new Vector2(-3.0f, -31f), destPt + new Vector2(3.0f, -31f), new Color(1f, 0.90f, 0.50f));
                    float fl1 = MathF.Sin(_animTime * 7.2f) * 2.0f;
                    float fl2 = MathF.Sin(_animTime * 7.2f - 1.3f) * 3.6f;
                    DrawQuad(ci, destPt + new Vector2(0.5f, -30f), destPt + new Vector2(11.5f, -28.5f + fl1),
                        destPt + new Vector2(11.5f, -16.5f + fl1), destPt + new Vector2(0.5f, -16f), rpFlagCol);
                    DrawTri(ci, destPt + new Vector2(11.5f, -28.5f + fl1), destPt + new Vector2(21f, -22.5f + fl2),
                        destPt + new Vector2(11.5f, -16.5f + fl1), new Color(rpFlagCol.R * 0.84f, rpFlagCol.G * 0.84f, rpFlagCol.B * 0.84f, 0.95f));
                    if (_fontBold != null)
                        DrawReticlePill(destPt + new Vector2(-34f, -44f), hovLeader != null ? $"FOLLOW {hovLeader.DisplayName}" : (hovOre ? "MINE ORE" : (hovWood ? "CHOP TIMBER" : "SET RALLY")), rpFlagCol);
                }
            }
        }

        private void SyncFogTexture(bool force = false)
        {
            if (_world == null || _fogImage == null || _fogTex == null) return;
            var map = _world.Map;
            map.FogDirty = false;
            int total = map.Width * map.Height;
            bool forceUpload = force || _fogBytes.Length != total;
            if (forceUpload) _fogBytes = new byte[total];
            bool changed = forceUpload;
            int idx = 0;
            for (int ty = 0; ty < map.Height; ty++)
                for (int tx = 0; tx < map.Width; tx++)
                {
                    byte b = map.GetFog(tx, ty) switch
                    {
                        FogState.Visible => (byte)255,
                        FogState.Explored => (byte)115,
                        _ => (byte)0
                    };
                    if (_fogBytes[idx] != b) { _fogBytes[idx] = b; changed = true; }
                    idx++;
                }
            if (changed)
            {
                _fogImage.SetData(map.Width, map.Height, false, Image.Format.R8, _fogBytes);
                _fogTex.Update(_fogImage);
            }
            _fogSyncCooldown = 0.08f;
        }

        private static void DrawOrganicCreepPerimeter(CanvasItem ci, Vector2 center, float radius, float phase, Color lineCol, float width)
        {
            for (int i = 0; i < 32; i++)
            {
                float a = (i / 32f) * Mathf.Tau;
                float lobe = 1.0f + 0.055f * MathF.Sin(a * 6f + phase) + 0.030f * MathF.Cos(a * 11f - phase * 1.4f);
                _creepRingBuf[i] = center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (radius * lobe);
            }
            _creepRingBuf[32] = _creepRingBuf[0];
            ci.DrawPolyline(_creepRingBuf, lineCol, width, true);
        }

        public override void _Draw()
        {
            if (_world == null) return;
            _selectedUnitSet.Clear();
            for (int si = 0; si < SelectedUnitIds.Count; si++) _selectedUnitSet.Add(SelectedUnitIds[si]);
            var map = _world.Map;
            if (_terrainSprite == null || !_terrainSprite.Visible)
                if (_terrainTex != null) DrawTextureRect(_terrainTex, new Rect2(0, 0, map.WorldWidth, map.WorldHeight), false);
            DrawTerrainProps(map);

            // Drifting volumetric cloud shadows across sunlit meadows
            float cloudAlpha = (_world.CurrentWeather == WeatherKind.Rain || _world.CurrentWeather == WeatherKind.Storm ? 0.22f
                : (_world.CurrentWeather == WeatherKind.Misty ? 0.17f : 0.13f)) * (1f - _world.NightFactor * 0.65f);
            if (cloudAlpha > 0.01f)
            {
                for (int c = 0; c < 7; c++)
                {
                    float cx = ((c * 530f + _animTime * (16f + (c % 3) * 6f)) % (map.WorldWidth + 640f)) - 320f;
                    float cy = ((c * 310f + _animTime * 4f) % (map.WorldHeight + 360f)) - 180f;
                    VisualCraft.DrawDropShadow(this, new Vector2(cx, cy), 240f + (c % 2) * 80f, 115f + (c % 3) * 30f, cloudAlpha);
                }
            }

            // Persistent scorched-earth battle scars that visibly cool from smoldering craters into scarred terrain
            for (int i = 0; i < _scorchPatches.Count; i++)
            {
                var spf = _scorchPatches[i];
                float elapsed = spf.MaxLife - spf.Life;
                float scarAlpha = Math.Clamp(spf.Life / MathF.Max(0.1f, spf.MaxLife * 0.35f), 0f, 1f);
                float heat = Math.Clamp(1f - elapsed / 4.5f, 0f, 1f);
                if (SpriteVault.DecalCrater != null)
                {
                    float cs = spf.Radius * 2.1f;
                    Color decalTint = spf.IsAcid ? new Color(0.62f, 1f, 0.44f, scarAlpha * 0.86f) : new Color(1f, 1f, 1f, scarAlpha * 0.86f);
                    DrawTextureRect(SpriteVault.DecalCrater, new Rect2(spf.Pos.X - cs * 0.5f, spf.Pos.Y - cs * 0.44f, cs, cs * 0.88f), false, decalTint);
                }
                else
                {
                    VisualCraft.DrawDropShadow(this, spf.Pos, spf.Radius * 1.20f, spf.Radius * 0.70f, scarAlpha * 0.74f);
                }
                if (heat <= 0.02f) continue;
                float pulse = 0.65f + 0.35f * MathF.Sin(_animTime * 6.5f + i);
                Color glowC = spf.IsAcid
                    ? new Color(0.42f, 0.96f, 0.24f, heat * 0.28f * pulse)
                    : new Color(1f, 0.38f, 0.06f, heat * 0.26f * pulse);
                VisualCraft.DrawSoftGlow(this, spf.Pos, spf.Radius * 0.92f, glowC);
                // Zero-alloc smoldering crater aftermath fumes & rising embers / toxic vapors
                for (int cf = 0; cf < 2; cf++)
                {
                    float craterFumeT = (_animTime * (spf.IsAcid ? 0.56f : 0.44f) + cf * 0.5f + i * 0.23f) % 1.0f;
                    Vector2 fp = spf.Pos + new Vector2(
                        (cf == 0 ? -1f : 1f) * spf.Radius * 0.24f + craterFumeT * (8f + _currentWindGust * 12f),
                        -4f - craterFumeT * (spf.IsAcid ? 24f : 28f));
                    if (spf.IsAcid)
                    {
                        DrawCircle(fp, 2.8f + craterFumeT * 2.6f, new Color(0.50f, 1f, 0.26f, heat * MathF.Sin(craterFumeT * MathF.PI) * 0.44f));
                    }
                    else if (cf == 0)
                    {
                        DrawCircle(fp, 4.0f + craterFumeT * 4.5f, new Color(0.32f, 0.28f, 0.26f, heat * MathF.Sin(craterFumeT * MathF.PI) * 0.32f));
                    }
                    else
                    {
                        DrawCircle(fp, 1.9f * (1f - craterFumeT * 0.4f), new Color(1f, 0.66f - craterFumeT * 0.28f, 0.14f, heat * MathF.Sin(craterFumeT * MathF.PI) * 0.88f));
                    }
                }
            }

            // Ground aftermath stains beneath fallen units (crimson-earth, Xeno bio-ichor, Hero/Boss golden ash)
            for (int i = 0; i < _deathStains.Count; i++)
            {
                var ds = _deathStains[i];
                float a = Math.Clamp(ds.Life / ds.MaxLife, 0f, 1f);
                if (ds.Kind == 1)
                {
                    VisualCraft.DrawSoftGlow(this, ds.Pos, ds.Radius * 1.35f, new Color(0.34f, 0.88f, 0.20f, a * 0.30f));
                    DrawTextureRect(VisualCraft.SoftGlowTex, new Rect2(ds.Pos - new Vector2(ds.Radius * 1.08f, ds.Radius * 0.62f), new Vector2(ds.Radius * 2.16f, ds.Radius * 1.24f)), false, new Color(0.14f, 0.36f, 0.10f, a * 0.44f));
                }
                else if (ds.Kind == 2)
                {
                    VisualCraft.DrawSoftGlow(this, ds.Pos, ds.Radius * 1.40f, new Color(0.96f, 0.66f, 0.22f, a * 0.26f));
                    DrawTextureRect(VisualCraft.SoftGlowTex, new Rect2(ds.Pos - new Vector2(ds.Radius * 1.12f, ds.Radius * 0.66f), new Vector2(ds.Radius * 2.24f, ds.Radius * 1.32f)), false, new Color(0.18f, 0.14f, 0.12f, a * 0.44f));
                }
                else
                {
                    DrawTextureRect(VisualCraft.SoftGlowTex, new Rect2(ds.Pos - new Vector2(ds.Radius * 1.05f, ds.Radius * 0.58f), new Vector2(ds.Radius * 2.10f, ds.Radius * 1.16f)), false, new Color(0.32f, 0.06f, 0.06f, a * 0.42f));
                    DrawTextureRect(VisualCraft.SoftGlowTex, new Rect2(ds.Pos + new Vector2(3f, 1f) - new Vector2(ds.Radius * 0.68f, ds.Radius * 0.42f), new Vector2(ds.Radius * 1.36f, ds.Radius * 0.84f)), false, new Color(0.46f, 0.08f, 0.08f, a * 0.30f));
                }
            }

            // Ground-layer carpets, aura rings & drop shadows for Bio-Creep Nodes, Starwarden Relays & Shrines (Z=0 beneath units!)
            for (int i = 0; i < _world.CreepNodes.Count; i++)
            {
                var cn = _world.CreepNodes[i];
                if (!cn.IsAlive) continue;
                Int2 cnt = map.WorldToTile(cn.Position);
                if (cn.Faction != LocalFaction && map.GetFog(cnt.X, cnt.Y) != FogState.Visible) continue;
                Vector2 cp = new(cn.Position.X, cn.Position.Y);
                float pulse = 0.94f + 0.06f * MathF.Sin(_animTime * 2.8f + cn.PulsePhase);
                bool hostileCreep = cn.Faction != LocalFaction;
                Color creepGlow = ColorblindMode
                    ? (hostileCreep ? new Color(0.84f, 0.44f, 0.10f, 0.44f) : new Color(0.14f, 0.56f, 0.78f, 0.44f))
                    : (hostileCreep ? new Color(0.48f, 0.08f, 0.24f, 0.46f) : new Color(0.28f, 0.06f, 0.36f, 0.46f));
                Color creepLine = ColorblindMode
                    ? (hostileCreep ? new Color(1.0f, 0.64f, 0.16f, 0.56f) : new Color(0.24f, 0.86f, 1.0f, 0.50f))
                    : (hostileCreep ? new Color(0.96f, 0.28f, 0.42f, 0.50f) : new Color(0.66f, 0.22f, 0.78f, 0.48f));
                Color creepVein = ColorblindMode
                    ? (hostileCreep ? new Color(1.0f, 0.76f, 0.28f, 0.52f) : new Color(0.40f, 0.94f, 1.0f, 0.48f))
                    : (hostileCreep ? new Color(0.96f, 0.36f, 0.54f, 0.48f) : new Color(0.56f, 0.98f, 0.38f, 0.42f));
                // Layered alien Bio-Creep mat with organic lobed rim & pulsing radial fungal veins
                VisualCraft.DrawSoftGlow(this, cp, cn.CreepRadius * 0.96f * pulse, new Color(creepGlow.R * 0.45f, creepGlow.G * 0.35f, creepGlow.B * 0.55f, 0.46f));
                VisualCraft.DrawSoftGlow(this, cp, cn.CreepRadius * 0.68f * pulse, new Color(creepGlow.R, creepGlow.G, creepGlow.B, 0.38f));
                DrawOrganicCreepPerimeter(this, cp, cn.CreepRadius * 0.82f * pulse, cn.PulsePhase + _animTime * 0.45f, new Color(creepLine.R, creepLine.G, creepLine.B, 0.36f), 2.0f);
                for (int cv = 0; cv < 6; cv++)
                {
                    float vang = cn.PulsePhase + cv * (MathF.Tau / 6f);
                    float vLen = cn.CreepRadius * (0.60f + 0.14f * MathF.Sin(cn.PulsePhase * 2f + cv * 1.7f));
                    Vector2 mid = cp + new Vector2(MathF.Cos(vang + 0.14f), MathF.Sin(vang + 0.14f)) * (vLen * 0.54f);
                    Vector2 tip = cp + new Vector2(MathF.Cos(vang), MathF.Sin(vang)) * vLen;
                    DrawLine(cp, mid, new Color(creepLine.R, creepLine.G, creepLine.B, 0.34f), 2.2f);
                    DrawLine(mid, tip, new Color(creepLine.R, creepLine.G, creepLine.B, 0.22f), 1.3f);
                    float vp = 0.55f + 0.45f * MathF.Sin(_animTime * 3.1f + cv * 1.3f + cn.PulsePhase);
                    DrawCircle(mid, 2.2f * vp, new Color(creepVein.R, creepVein.G, creepVein.B, 0.44f * vp));
                }
                // Breathing bioluminescent Bio-Creep spores (colorblind-safe via creepLine, zero mystery ground rings!)
                for (int cs = 0; cs < 3; cs++)
                {
                    float creepSporeT = (_animTime * 0.44f + cs * 0.33f + cn.PulsePhase * 0.17f) % 1.0f;
                    float ang = cn.PulsePhase + cs * (MathF.Tau / 3f) + _animTime * 0.6f;
                    Vector2 sp = cp + new Vector2(MathF.Cos(ang) * (12f + creepSporeT * 18f), -4f - creepSporeT * 28f);
                    DrawCircle(sp, 2.0f * (1f - creepSporeT * 0.35f), new Color(creepLine.R, creepLine.G, creepLine.B, MathF.Sin(creepSporeT * MathF.PI) * 0.68f));
                }
            }
            for (int i = 0; i < _world.ControlBeacons.Count; i++)
            {
                var cb = _world.ControlBeacons[i];
                Int2 bt = map.WorldToTile(cb.Position);
                if (cb.Owner != LocalFaction && map.GetFog(bt.X, bt.Y) == FogState.Unexplored) continue;
                Vector2 bp = new(cb.Position.X, cb.Position.Y);
                Color baseCol = cb.Owner == LocalFaction
                    ? (ColorblindMode ? new Color(0.18f, 0.92f, 1f) : new Color(0.28f, 0.72f, 1f))
                    : (cb.Owner != FactionId.Neutral ? (ColorblindMode ? new Color(1f, 0.68f, 0.14f) : new Color(1f, 0.30f, 0.26f)) : new Color(0.56f, 0.90f, 0.96f));
                float pulse = 0.72f + 0.28f * MathF.Sin(_animTime * 2.6f + cb.PulsePhase);
                bool isCapturingOrHover = cb.CaptureProgress > 0.01f || (CursorWorldPos.DistanceTo(bp) < cb.Radius + 24f);
                if (isCapturingOrHover)
                    DrawArc(bp, cb.Radius, 0, Mathf.Tau, 48, new Color(baseCol.R, baseCol.G, baseCol.B, 0.36f * pulse), 2.2f);
                else
                {
                    // Subtle inlaid stone corner ticks instead of permanent mystery hoop
                    for (int ci = 0; ci < 4; ci++)
                    {
                        float a0 = ci * MathF.PI * 0.5f + 0.58f;
                        DrawArc(bp, cb.Radius, a0, a0 + 0.40f, 5, new Color(baseCol.R, baseCol.G, baseCol.B, 0.28f * pulse), 2.0f);
                    }
                }
                VisualCraft.DrawDropShadow(this, bp + new Vector2(2f, 12f), 34f, 16f, 0.44f);
            }
            for (int i = 0; i < _world.Shrines.Count; i++)
            {
                var sh = _world.Shrines[i];
                Int2 st = map.WorldToTile(sh.Position);
                if (map.GetFog(st.X, st.Y) == FogState.Unexplored) continue;
                Vector2 sp = new(sh.Position.X, sh.Position.Y);
                if (CursorWorldPos.DistanceTo(sp) < sh.Radius + 28f)
                {
                    Color ringCol = sh.Kind == ShrineKind.HealingFountain ? new Color(0.32f, 0.88f, 1f, 0.32f)
                        : (sh.Kind == ShrineKind.ShrineOfFury ? new Color(1f, 0.38f, 0.14f, 0.32f) : new Color(1f, 0.84f, 0.30f, 0.28f));
                    DrawArc(sp, sh.Radius, 0, Mathf.Tau, 40, ringCol, 1.8f);
                }
                VisualCraft.DrawDropShadow(this, sp + new Vector2(2f, 20f), sh.Kind == ShrineKind.MerchantCamp ? 44f : 40f, 18f, 0.46f);
                // Ambient daylight POI motes (healing aqua wisps, fury embers, merchant gold dust)
                Color shMoteCol = sh.Kind == ShrineKind.HealingFountain ? new Color(0.46f, 0.96f, 1f)
                    : (sh.Kind == ShrineKind.ShrineOfFury ? new Color(1f, 0.52f, 0.16f) : new Color(1f, 0.88f, 0.42f));
                for (int sm = 0; sm < 2; sm++)
                {
                    float smt = (_animTime * 0.48f + sm * 0.5f + sh.Id * 0.29f) % 1.0f;
                    float smx = MathF.Sin(_animTime * 2.2f + sm * 3.1f + sh.Id) * 14f;
                    Vector2 smp = sp + new Vector2(smx, -6f - smt * 36f);
                    DrawCircle(smp, 2.1f * (1f - smt * 0.3f), new Color(shMoteCol.R, shMoteCol.G, shMoteCol.B, MathF.Sin(smt * MathF.PI) * 0.68f));
                }
            }

            RebuildLocalSquadLookup();
            DrawSquadZones();

            Rect2 cullRect = GetWorldCullRect(240f);
            int selUnitSquadId = SelectedUnitId >= 0 ? (_world.GetUnit(SelectedUnitId)?.SquadId ?? -1) : -1;

            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                if (b.Id != SelectedBuildingId && !cullRect.HasPoint(new Vector2(b.Center.X, b.Center.Y))) continue;
                if (b.Faction != LocalFaction && !IsBuildingFootprintExplored(b)) continue;
                DrawBuildingBase(b, drawFallbackArt: SpriteVault.ForBuilding(b.Type) == null);
            }

            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside) continue;
                if (u.BossTelegraphTimer <= 0f && u.Id != SelectedUnitId && !_selectedUnitSet.Contains(u.Id) && !cullRect.HasPoint(new Vector2(u.Position.X, u.Position.Y))) continue;
                Int2 t = map.WorldToTile(u.Position);
                if (!RevealAllUnits && u.Faction != LocalFaction && (map.GetFog(t.X, t.Y) != FogState.Visible || !_world.IsUnitDetected(u, LocalFaction))) continue;
                DrawUnitBase(u, selUnitSquadId);
            }
        }

        private void DrawTopFxOverlay(CanvasItem ci)
        {
            if (_world == null) return;
            _frameAltShowBars = !IsTitleDiorama && Godot.Input.IsKeyPressed(Key.Alt);
            Rect2 cullRect = GetWorldCullRect(240f);

            // 1. Building overlays (living animated attachments, scaffolding, progress, HP, rally)
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                if (b.Id != SelectedBuildingId && !cullRect.HasPoint(new Vector2(b.Center.X, b.Center.Y))) continue;
                if (b.Faction != LocalFaction && !IsBuildingFootprintExplored(b)) continue;
                DrawBuildingOverlay(ci, b);
            }

            // 1b. Living Bio-Creep Nodes (planted by Brood Queen — sprite Y-sorted in _spriteLayer; overlay draws fallback & HP)
            for (int i = 0; i < _world.CreepNodes.Count; i++)
            {
                var cn = _world.CreepNodes[i];
                if (!cn.IsAlive) continue;
                Int2 cnt = _world.Map.WorldToTile(cn.Position);
                if (cn.Faction != LocalFaction && _world.Map.GetFog(cnt.X, cnt.Y) != FogState.Visible) continue;
                Vector2 cp = new(cn.Position.X, cn.Position.Y);
                float pulse = 0.92f + 0.08f * MathF.Sin(_animTime * 3.0f + cn.PulsePhase);
                if (SpriteVault.PropBioCreepNode == null)
                {
                    ci.DrawCircle(cp, 17f * pulse, new Color(0.26f, 0.08f, 0.30f, 0.92f));
                    ci.DrawCircle(cp + new Vector2(0, -2), 11f * pulse, new Color(0.56f, 0.22f, 0.68f, 0.96f));
                    ci.DrawCircle(cp + new Vector2(-2, -4), 4.6f * pulse, new Color(0.62f, 1f, 0.38f, 0.90f));
                    for (int ti = 0; ti < 5; ti++)
                    {
                        float ta = cn.PulsePhase + ti * (MathF.Tau / 5f) + 0.14f * MathF.Sin(_animTime * 2.1f + ti);
                        Vector2 tip = cp + new Vector2(MathF.Cos(ta), MathF.Sin(ta)) * (26f + 6f * MathF.Sin(_animTime * 2.6f + ti));
                        ci.DrawLine(cp, tip, new Color(0.58f, 0.18f, 0.64f, 0.85f), 2.6f);
                    }
                }
                if (cn.HpRatio < 0.999f)
                {
                    Rect2 bg = new(cp.X - 18, cp.Y - 26, 36, 5);
                    ci.DrawRect(bg, new Color(0.08f, 0.04f, 0.08f, 0.88f));
                    ci.DrawRect(new Rect2(bg.Position.X + 1, bg.Position.Y + 1, 34f * cn.HpRatio, 3), new Color(0.72f, 0.28f, 0.94f));
                }
            }

            // 1c. Contested Mid-Map Starwarden Relays (sprite Y-sorted in _spriteLayer; overlay draws capture arc, glow & label)
            for (int i = 0; i < _world.ControlBeacons.Count; i++)
            {
                var cb = _world.ControlBeacons[i];
                Int2 bt = _world.Map.WorldToTile(cb.Position);
                if (cb.Owner != LocalFaction && _world.Map.GetFog(bt.X, bt.Y) == FogState.Unexplored) continue;
                Vector2 bp = new(cb.Position.X, cb.Position.Y);
                Color baseCol = cb.Owner == LocalFaction
                    ? (ColorblindMode ? new Color(0.18f, 0.92f, 1f) : new Color(0.28f, 0.72f, 1f))
                    : (cb.Owner != FactionId.Neutral ? (ColorblindMode ? new Color(1f, 0.68f, 0.14f) : new Color(1f, 0.30f, 0.26f)) : new Color(0.56f, 0.90f, 0.96f));
                float pulse = 0.72f + 0.28f * MathF.Sin(_animTime * 2.6f + cb.PulsePhase);
                if (cb.CaptureProgress > 0.01f && cb.CapturingFaction != FactionId.Neutral
                    && (cb.CapturingFaction == LocalFaction || _world.Map.GetFog(bt.X, bt.Y) == FogState.Visible))
                {
                    Color capCol = cb.CapturingFaction == LocalFaction
                        ? (ColorblindMode ? new Color(0.18f, 0.92f, 1f) : new Color(0.32f, 0.84f, 1f))
                        : (ColorblindMode ? new Color(1f, 0.68f, 0.14f) : new Color(1f, 0.36f, 0.28f));
                    ci.DrawArc(bp, cb.Radius - 6f, -MathF.PI * 0.5f, -MathF.PI * 0.5f + cb.CaptureProgress * Mathf.Tau, 40, new Color(capCol.R, capCol.G, capCol.B, 0.90f), 4.2f);
                }
                float rlNf = _world.NightFactor;
                float rlBoost = 1f + rlNf * 0.55f;
                VisualCraft.DrawSoftGlow(ci, bp + new Vector2(0, -14f), 44f * pulse * (1f + rlNf * 0.25f), new Color(baseCol.R, baseCol.G, baseCol.B, Math.Clamp(0.26f * rlBoost, 0f, 0.72f)));
                bool beaconActive = cb.Owner != FactionId.Neutral || cb.CaptureProgress > 0.01f;
                if (beaconActive)
                {
                    float beamH = 44f + pulse * 14f;
                    ci.DrawLine(bp + new Vector2(0, -18f), bp + new Vector2(0, -18f - beamH), new Color(baseCol.R, baseCol.G, baseCol.B, Math.Clamp(0.24f * pulse * rlBoost, 0f, 0.72f)), 7.5f);
                    ci.DrawLine(bp + new Vector2(0, -18f), bp + new Vector2(0, -18f - beamH * 0.85f), new Color(1f, 0.98f, 0.92f, Math.Clamp(0.42f * pulse * rlBoost, 0f, 0.92f)), 2.2f);
                }
                int rMotes = beaconActive ? 3 : 2;
                for (int rm = 0; rm < rMotes; rm++)
                {
                    float rt = (_animTime * (beaconActive ? 0.72f : 0.42f) + rm / (float)rMotes + cb.PulsePhase * 0.17f) % 1f;
                    Vector2 mp = bp + new Vector2(MathF.Sin(_animTime * 2.4f + rm * 2.1f + cb.PulsePhase) * 11f, -12f - rt * 44f);
                    ci.DrawCircle(mp, 2.2f + (1f - rt) * 1.0f, new Color(baseCol.R, baseCol.G, baseCol.B, MathF.Sin(rt * MathF.PI) * 0.82f));
                }
                if (cb.Owner != FactionId.Neutral)
                {
                    Vector2 rPoleBase = bp + new Vector2(20f, 6f);
                    Vector2 rPoleTop = rPoleBase + new Vector2(0f, -26f);
                    ci.DrawLine(rPoleBase, rPoleTop, new Color(0.86f, 0.78f, 0.56f, 0.92f), 2.0f);
                    float rf1 = MathF.Sin(_animTime * (5.4f + _currentWindGust * 4.0f) + cb.PulsePhase) * (1.8f + _currentWindGust * 1.6f);
                    float rf2 = MathF.Sin(_animTime * (5.4f + _currentWindGust * 4.0f) + cb.PulsePhase - 1.2f) * (3.0f + _currentWindGust * 2.4f);
                    DrawQuad(ci, rPoleTop, rPoleTop + new Vector2(10f, 1.2f + rf1), rPoleTop + new Vector2(10f, 10.5f + rf1), rPoleTop + new Vector2(0f, 11.5f), new Color(baseCol.R, baseCol.G, baseCol.B, 0.94f));
                    DrawTri(ci, rPoleTop + new Vector2(10f, 1.2f + rf1), rPoleTop + new Vector2(19f + _currentWindGust * 2f, 5.5f + rf2), rPoleTop + new Vector2(10f, 10.5f + rf1), new Color(baseCol.R * 0.80f, baseCol.G * 0.80f, baseCol.B * 0.80f, 0.92f));
                    ci.DrawCircle(rPoleTop + new Vector2(0f, -2f), 2.2f, new Color(1f, 0.90f, 0.42f, 0.95f));
                }
                if (SpriteVault.PropStarwardenRelay == null)
                {
                    ci.DrawCircle(bp, 18f, new Color(0.14f, 0.16f, 0.22f, 0.92f));
                    ci.DrawArc(bp, 18f, 0, Mathf.Tau, 20, new Color(0.66f, 0.72f, 0.82f, 0.78f), 2.0f);
                    float bob = MathF.Sin(_animTime * 3.2f + cb.PulsePhase) * 3.5f;
                    Vector2 top = bp + new Vector2(0, -18f + bob);
                    DrawQuad(ci, top + new Vector2(0, -11), top + new Vector2(8, 0), top + new Vector2(0, 11), top + new Vector2(-8, 0), new Color(baseCol.R, baseCol.G, baseCol.B, 0.96f));
                }
                if (_fontBold != null)
                {
                    string lbl = cb.Owner == LocalFaction ? "RELAY [+8 Ore / +5 Timb]" : (cb.Owner != FactionId.Neutral ? "HOSTILE RELAY" : GetCachedUpperLabel(cb.Label));
                    DrawWorldLabelPill(ci, bp + new Vector2(0f, 34f), lbl, new Color(baseCol.R, baseCol.G, baseCol.B, 0.96f), 11);
                }
            }

            // 2. Unit overlays (slash arcs, bow glints, cast sigils, banners, crowns, HP)
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside) continue;
                bool hasTelegraph = u.BossTelegraphTimer > 0f;
                if (!hasTelegraph && u.Id != SelectedUnitId && !_selectedUnitSet.Contains(u.Id) && !cullRect.HasPoint(new Vector2(u.Position.X, u.Position.Y))) continue;
                Int2 t = _world.Map.WorldToTile(u.Position);
                bool unitVisible = RevealAllUnits || u.Faction == LocalFaction || (_world.Map.GetFog(t.X, t.Y) == FogState.Visible && _world.IsUnitDetected(u, LocalFaction));
                if (!unitVisible)
                {
                    if (hasTelegraph)
                    {
                        Int2 bpt = _world.Map.WorldToTile(u.BossTelegraphPos);
                        if (_world.Map.GetFog(bpt.X, bpt.Y) == FogState.Visible)
                            DrawBossTelegraphRing(ci, u);
                    }
                    continue;
                }
                DrawUnitOverlay(ci, u);
            }

            // 3. Projectiles with parabolic tangent pitch & volumetric trails (fog-safe for hostile/neutral shots)
            for (int i = 0; i < _world.Projectiles.Count; i++)
            {
                var pr = _world.Projectiles[i];
                if (pr.Faction != LocalFaction)
                {
                    Int2 prt = _world.Map.WorldToTile(pr.Position);
                    if (_world.Map.GetFog(prt.X, prt.Y) != FogState.Visible) continue;
                }
                DrawProjectile(ci, pr, _animTime, _world);
            }

            // 3b. Volumetric Dragon Fire-Breath Streams! (fog-safe for hostile dragons)
            for (int i = 0; i < _dragonBreaths.Count; i++)
            {
                var db = _dragonBreaths[i];
                float a = Math.Clamp(db.Life / Math.Max(0.05f, db.MaxLife), 0f, 1f);
                Vector2 origin = db.Origin;
                UnitEntity? dr = db.ShooterId >= 0 ? _world.GetUnit(db.ShooterId) : null;
                if (dr != null && dr.IsAlive)
                {
                    float lift = _unitAnimStates.TryGetValue(dr.Id, out var ds) ? (30f + MathF.Sin(ds.WingPhase - 1.1f) * 8.5f) : 30f;
                    origin = new Vector2(dr.Position.X + MathF.Cos(dr.FacingAngle) * 28f, dr.Position.Y - lift - 10f);
                }
                if (dr == null || dr.Faction != LocalFaction)
                {
                    Int2 ot = _world.Map.WorldToTile(new Vec2(origin.X, origin.Y));
                    Int2 tt = _world.Map.WorldToTile(new Vec2(db.Target.X, db.Target.Y));
                    if (_world.Map.GetFog(ot.X, ot.Y) != FogState.Visible && _world.Map.GetFog(tt.X, tt.Y) != FogState.Visible)
                        continue;
                }
                DrawDragonBreathStream(ci, origin, db.Target, a, _animTime + i * 2.1f);
            }

            // 4. Relic drops (unexplored Objective Relics render on _overFogBeaconLayer Z=25 above fog!)
            Texture2D? chestTex = SpriteVault.PropRelicChest;
            for (int i = 0; i < _world.RelicDrops.Count; i++)
            {
                var rd = _world.RelicDrops[i];
                if (rd.Collected) continue;
                Int2 rt = _world.Map.WorldToTile(rd.Position);
                if (_world.Map.GetFog(rt.X, rt.Y) == FogState.Unexplored) continue;
                Vector2 rp = new(rd.Position.X, rd.Position.Y + MathF.Sin(_animTime * 4f + rd.Id) * 4f);
                if (rd.IsObjectiveRelic)
                {
                    bool sealedByGuards = _world.IsObjectiveRelicSealed(rd, out int sealGuards);
                    float pulse = 0.5f + 0.5f * MathF.Sin(_animTime * (sealedByGuards ? 5.8f : 4.5f) + rd.Id);
                    Color glowCol = sealedByGuards
                        ? (ColorblindMode ? new Color(1f, 0.62f, 0.12f, 0.34f + pulse * 0.16f) : new Color(1f, 0.34f, 0.22f, 0.32f + pulse * 0.16f))
                        : new Color(0.28f, 0.92f, 1f, 0.30f + pulse * 0.16f);
                    Color outerRing = sealedByGuards
                        ? (ColorblindMode ? new Color(1f, 0.66f, 0.14f, 0.86f) : new Color(1f, 0.36f, 0.24f, 0.80f))
                        : new Color(0.32f, 0.95f, 1f, 0.72f);
                    Color innerRing = sealedByGuards
                        ? (ColorblindMode ? new Color(1f, 0.88f, 0.32f, 0.92f) : new Color(1f, 0.68f, 0.22f, 0.88f))
                        : new Color(1f, 0.88f, 0.32f, 0.85f);
                    VisualCraft.DrawSoftGlow(ci, rp, 52f + pulse * 10f, glowCol);
                    Vector2 relicBeaconTop = rp + new Vector2(0, -54f - pulse * 12f);
                    ci.DrawLine(rp + new Vector2(0, -6f), relicBeaconTop, new Color(outerRing.R, outerRing.G, outerRing.B, 0.22f + pulse * 0.14f), 9.0f);
                    ci.DrawLine(rp + new Vector2(0, -6f), relicBeaconTop, new Color(innerRing.R, innerRing.G, innerRing.B, 0.62f + pulse * 0.24f), 2.2f);
                    float rtSpan = 24f + pulse * 4f;
                    ci.DrawLine(rp + new Vector2(-rtSpan, -rtSpan), rp + new Vector2(-rtSpan + 8f, -rtSpan), outerRing, 2.2f);
                    ci.DrawLine(rp + new Vector2(-rtSpan, -rtSpan), rp + new Vector2(-rtSpan, -rtSpan + 8f), outerRing, 2.2f);
                    ci.DrawLine(rp + new Vector2(rtSpan, -rtSpan), rp + new Vector2(rtSpan - 8f, -rtSpan), outerRing, 2.2f);
                    ci.DrawLine(rp + new Vector2(rtSpan, -rtSpan), rp + new Vector2(rtSpan, -rtSpan + 8f), outerRing, 2.2f);
                    ci.DrawLine(rp + new Vector2(-rtSpan, rtSpan), rp + new Vector2(-rtSpan + 8f, rtSpan), outerRing, 2.2f);
                    ci.DrawLine(rp + new Vector2(-rtSpan, rtSpan), rp + new Vector2(-rtSpan, rtSpan - 8f), outerRing, 2.2f);
                    ci.DrawLine(rp + new Vector2(rtSpan, rtSpan), rp + new Vector2(rtSpan - 8f, rtSpan), outerRing, 2.2f);
                    ci.DrawLine(rp + new Vector2(rtSpan, rtSpan), rp + new Vector2(rtSpan, rtSpan - 8f), outerRing, 2.2f);
                    if (chestTex != null) ci.DrawTextureRect(chestTex, new Rect2(rp - new Vector2(19f, 19f), new Vector2(38f, 38f)), false, sealedByGuards ? new Color(1f, 0.72f, 0.66f) : Colors.White);
                    else { ci.DrawRect(new Rect2(rp - new Vector2(11, 8), new Vector2(22, 16)), new Color(0.56f, 0.34f, 0.14f)); ci.DrawRect(new Rect2(rp - new Vector2(11, 8), new Vector2(22, 16)), innerRing, false, 2.5f); }
                    if (_fontBold != null)
                    {
                        string rLbl = sealedByGuards ? (sealGuards >= 0 && sealGuards < _sealedRelicLabels.Length ? _sealedRelicLabels[sealGuards] : $"SEALED ({sealGuards})") : "RELIC";
                        DrawWorldLabelPill(ci, rp + new Vector2(0f, -38f - pulse * 4f), rLbl,
                            sealedByGuards ? (ColorblindMode ? new Color(1f, 0.78f, 0.26f) : new Color(1f, 0.56f, 0.38f)) : new Color(0.52f, 0.98f, 1f));
                    }
                }
                else
                {
                    float rdBoost = 1f + _world.NightFactor * 0.50f;
                    VisualCraft.DrawSoftGlow(ci, rp, 34f * (1f + _world.NightFactor * 0.20f), new Color(1f, 0.84f, 0.28f, Math.Clamp((0.48f + 0.10f * MathF.Sin(_animTime * 4.5f + rd.Id)) * rdBoost, 0f, 0.86f)));
                    if (chestTex != null) ci.DrawTextureRect(chestTex, new Rect2(rp - new Vector2(19f, 19f), new Vector2(38f, 38f)), false);
                    else { ci.DrawRect(new Rect2(rp - new Vector2(11, 8), new Vector2(22, 16)), new Color(0.56f, 0.34f, 0.14f)); ci.DrawRect(new Rect2(rp - new Vector2(11, 8), new Vector2(22, 16)), new Color(1f, 0.84f, 0.30f), false, 2.5f); }
                }
                for (int sp = 0; sp < 2; sp++)
                {
                    float st = (_animTime * 0.65f + sp * 0.5f + rd.Id * 0.27f) % 1f;
                    float sa = MathF.Sin(st * MathF.PI);
                    Vector2 spPos = rp + new Vector2((sp == 0 ? -9f : 9f) + MathF.Sin(_animTime * 2.8f + sp * 2f) * 3f, -4f - st * 22f);
                    Color spCol = rd.IsObjectiveRelic ? new Color(0.72f, 0.98f, 1f, sa * 0.90f) : new Color(1f, 0.94f, 0.58f, sa * 0.88f);
                    float sl = 3.2f * sa + 0.8f;
                    ci.DrawLine(spPos - new Vector2(sl, 0f), spPos + new Vector2(sl, 0f), spCol, 1.3f);
                    ci.DrawLine(spPos - new Vector2(0f, sl), spPos + new Vector2(0f, sl), spCol, 1.3f);
                }
            }

            // 4b. Neutral Map Shrines (Healing Fountain, Merchant Camp & Shrine of Fury)
            // Also preview stamped CustomObjectives in Map Editor (when not yet materialized as live Shrines/Beacons)
            for (int oi = 0; oi < _world.Map.CustomObjectives.Count; oi++)
            {
                var (ot, okind) = _world.Map.CustomObjectives[oi];
                Vec2 ow = _world.Map.TileToWorldCenter(ot.X, ot.Y);
                bool alreadyLive = false;
                for (int si = 0; si < _world.Shrines.Count; si++)
                    if (Vec2.DistanceSquared(_world.Shrines[si].Position, ow) <= 48f * 48f) { alreadyLive = true; break; }
                for (int bi = 0; !alreadyLive && bi < _world.ControlBeacons.Count; bi++)
                    if (Vec2.DistanceSquared(_world.ControlBeacons[bi].Position, ow) <= 48f * 48f) { alreadyLive = true; break; }
                if (alreadyLive) continue;
                Vector2 op = new(ow.X, ow.Y);
                float opPulse = 0.5f + 0.5f * MathF.Sin(_animTime * 3.6f + oi);
                Color oCol = okind == 0 ? new Color(0.32f, 0.90f, 1f) : (okind == 1 ? new Color(1f, 0.84f, 0.30f) : new Color(0.76f, 0.44f, 1f));
                VisualCraft.DrawSoftGlow(ci, op, 54f + opPulse * 10f, new Color(oCol.R, oCol.G, oCol.B, 0.28f));
                float br = 24f + opPulse * 3f;
                float arm = 8f;
                ci.DrawLine(op + new Vector2(-br, -br), op + new Vector2(-br + arm, -br), oCol, 2.2f);
                ci.DrawLine(op + new Vector2(-br, -br), op + new Vector2(-br, -br + arm), oCol, 2.2f);
                ci.DrawLine(op + new Vector2(br, -br), op + new Vector2(br - arm, -br), oCol, 2.2f);
                ci.DrawLine(op + new Vector2(br, -br), op + new Vector2(br, -br + arm), oCol, 2.2f);
                ci.DrawLine(op + new Vector2(-br, br), op + new Vector2(-br + arm, br), oCol, 2.2f);
                ci.DrawLine(op + new Vector2(-br, br), op + new Vector2(-br, br - arm), oCol, 2.2f);
                ci.DrawLine(op + new Vector2(br, br), op + new Vector2(br - arm, br), oCol, 2.2f);
                ci.DrawLine(op + new Vector2(br, br), op + new Vector2(br, br - arm), oCol, 2.2f);
                float od = 11f + opPulse * 2.2f;
                Vector2 customObjDiamond = op;
                DrawQuad(ci, customObjDiamond + new Vector2(0, -(od + 1.8f)), customObjDiamond + new Vector2(od + 1.8f, 0),
                    customObjDiamond + new Vector2(0, od + 1.8f), customObjDiamond + new Vector2(-(od + 1.8f), 0), new Color(0.04f, 0.05f, 0.09f, 0.84f));
                DrawQuad(ci, customObjDiamond + new Vector2(0, -od), customObjDiamond + new Vector2(od, 0),
                    customObjDiamond + new Vector2(0, od), customObjDiamond + new Vector2(-od, 0), oCol);
                if (_fontBold != null)
                {
                    string oLbl = okind == 0 ? "+FOUNTAIN" : (okind == 1 ? "+MERCHANT" : "+RELAY");
                    DrawWorldLabelPill(ci, op + new Vector2(0f, -42f), oLbl, oCol);
                }
            }
            if (_world.SideQuestActive && !_world.SideQuestCompleted)
            {
                Int2 qt = _world.Map.WorldToTile(_world.SideQuestTargetPos);
                if (_world.Map.GetFog(qt.X, qt.Y) != FogState.Unexplored)
                {
                    Vector2 qp = new(_world.SideQuestTargetPos.X, _world.SideQuestTargetPos.Y);
                    float qpPulse = 0.5f + 0.5f * MathF.Sin(_animTime * 4.5f);
                    float ds = 16f + qpPulse * 4f;
                    VisualCraft.DrawSoftGlow(ci, qp, 62f + qpPulse * 14f, new Color(1f, 0.84f, 0.24f, 0.28f + qpPulse * 0.14f));
                    Vector2 bonusQuestShaft = qp + new Vector2(0, -64f - qpPulse * 10f);
                    ci.DrawLine(qp + new Vector2(0, -4f), bonusQuestShaft, new Color(1f, 0.84f, 0.26f, 0.22f + qpPulse * 0.14f), 10f);
                    ci.DrawLine(qp + new Vector2(0, -4f), bonusQuestShaft, new Color(1f, 0.96f, 0.70f, 0.56f + qpPulse * 0.22f), 2.4f);
                    float qBob = MathF.Sin(_animTime * 4.0f) * 3.5f;
                    Vector2 qc = qp + new Vector2(0, -18f + qBob);
                    DrawQuad(ci, qc + new Vector2(0, -ds), qc + new Vector2(ds * 0.78f, 0), qc + new Vector2(0, ds), qc + new Vector2(-ds * 0.78f, 0), new Color(1f, 0.86f, 0.24f, 0.92f));
                    DrawQuad(ci, qc + new Vector2(0, -ds * 0.48f), qc + new Vector2(ds * 0.36f, 0), qc + new Vector2(0, ds * 0.48f), qc + new Vector2(-ds * 0.36f, 0), new Color(1f, 0.98f, 0.82f, 0.95f));
                    for (int qm = 0; qm < 2; qm++)
                    {
                        float qmt = (_animTime * 0.65f + qm * 0.5f) % 1.0f;
                        Vector2 bonusQuestMote = qp + new Vector2(MathF.Sin(_animTime * 3.0f + qm * 3.14f) * 12f, -8f - qmt * 48f);
                        ci.DrawCircle(bonusQuestMote, 2.2f * (1f - qmt * 0.35f), new Color(1f, 0.94f, 0.56f, MathF.Sin(qmt * MathF.PI) * 0.86f));
                    }
                    if (_fontBold != null)
                        DrawWorldLabelPill(ci, qp + new Vector2(0f, -ds - 28f), "BONUS QUEST", new Color(1f, 0.92f, 0.44f));
                }
            }
            for (int i = 0; i < _world.Shrines.Count; i++)
            {
                var sh = _world.Shrines[i];
                Int2 st = _world.Map.WorldToTile(sh.Position);
                if (_world.Map.GetFog(st.X, st.Y) == FogState.Unexplored) continue;
                Vector2 sp = new(sh.Position.X, sh.Position.Y);
                float pulse = 0.5f + 0.5f * MathF.Sin(_animTime * 2.8f + sh.Id);
                float shNf = _world.NightFactor;
                float shBoost = 1f + shNf * 0.45f;
                if (sh.Kind == ShrineKind.HealingFountain)
                {
                    VisualCraft.DrawSoftGlow(ci, sp + new Vector2(0, -6f), 58f + pulse * 12f, new Color(0.28f, 0.86f, 1f, Math.Clamp((0.22f + pulse * 0.08f) * shBoost, 0f, 0.68f)));
                    if (SpriteVault.PropShrineFountain == null)
                    {
                        ci.DrawCircle(sp, 34f, new Color(0.46f, 0.50f, 0.56f));
                        ci.DrawCircle(sp, 27f, new Color(0.14f, 0.58f, 0.88f));
                        ci.DrawCircle(sp, 6f, new Color(0.84f, 0.98f, 1f));
                    }
                    // Crisp aqua water-cross sparkle glint on basin (permanent pulsing hoop removed!)
                    float fountainGlint = MathF.Max(0f, MathF.Sin(_animTime * 3.4f + sh.Id * 1.7f));
                    if (fountainGlint > 0.25f)
                    {
                        float gs = 5.5f + fountainGlint * 5.5f;
                        Vector2 gp = sp + new Vector2(-4f, -8f);
                        var gc = new Color(0.84f, 0.99f, 1f, fountainGlint * 0.88f);
                        ci.DrawLine(gp - new Vector2(gs, 0f), gp + new Vector2(gs, 0f), gc, 1.8f);
                        ci.DrawLine(gp - new Vector2(0f, gs), gp + new Vector2(0f, gs), gc, 1.8f);
                        ci.DrawCircle(gp, 2.0f, Colors.White);
                    }
                    for (int fm = 0; fm < 3; fm++)
                    {
                        float ft = (_animTime * 0.55f + fm * 0.33f + sh.Id * 0.21f) % 1f;
                        Vector2 fp = sp + new Vector2(MathF.Sin(_animTime * 2.3f + fm * 2.1f + sh.Id) * 14f, -4f - ft * 34f);
                        ci.DrawCircle(fp, 2.2f + ft * 1.2f, new Color(0.56f, 0.96f, 1f, MathF.Sin(ft * MathF.PI) * 0.72f));
                    }
                    if (_fontBold != null)
                        DrawWorldLabelPill(ci, sp + new Vector2(0f, -58f), "FOUNTAIN • HEAL", new Color(0.68f, 0.94f, 1f));
                }
                else if (sh.Kind == ShrineKind.ShrineOfFury)
                {
                    VisualCraft.DrawSoftGlow(ci, sp + new Vector2(0, -6f), 60f + pulse * 12f, new Color(1f, 0.32f, 0.12f, Math.Clamp((0.26f + pulse * 0.10f) * shBoost, 0f, 0.72f)));
                    if (SpriteVault.PropShrineFury == null)
                    {
                        ci.DrawCircle(sp, 32f, new Color(0.32f, 0.12f, 0.10f));
                        ci.DrawCircle(sp, 24f, new Color(0.86f, 0.22f, 0.10f));
                        DrawTri(ci, sp + new Vector2(-10, 6), sp + new Vector2(0, -28f - pulse * 6f), sp + new Vector2(10, 6), new Color(1f, 0.84f, 0.26f, 0.92f));
                    }
                    // Flickering layered crimson-gold brazier flame tongue (permanent pulsing hoop removed!)
                    float furyFlameH = 18f + MathF.Sin(_animTime * 11.2f + sh.Id) * 4.5f;
                    float fSway = MathF.Sin(_animTime * 7.8f + sh.Id * 2.1f) * 3.6f;
                    Vector2 fb = sp + new Vector2(0f, -2f);
                    DrawTri(ci, fb + new Vector2(-7.5f, 0f), fb + new Vector2(fSway, -furyFlameH), fb + new Vector2(7.5f, 0f), new Color(1f, 0.34f, 0.08f, 0.86f));
                    DrawTri(ci, fb + new Vector2(-3.8f, 0f), fb + new Vector2(fSway * 0.55f, -furyFlameH * 0.64f), fb + new Vector2(3.8f, 0f), new Color(1f, 0.90f, 0.40f, 0.94f));
                    for (int fe = 0; fe < 3; fe++)
                    {
                        float ft = (_animTime * 0.72f + fe * 0.33f + sh.Id * 0.19f) % 1f;
                        Vector2 fp = sp + new Vector2(MathF.Sin(_animTime * 3.1f + fe * 2.2f + sh.Id) * 13f, -6f - ft * 36f);
                        ci.DrawCircle(fp, 2.3f * (1f - ft * 0.45f), new Color(1f, 0.62f - ft * 0.26f, 0.16f, MathF.Sin(ft * MathF.PI) * 0.88f));
                    }
                    if (_fontBold != null)
                        DrawWorldLabelPill(ci, sp + new Vector2(0f, -58f), "FURY • +DMG", new Color(1f, 0.74f, 0.32f));
                }
                else
                {
                    VisualCraft.DrawSoftGlow(ci, sp + new Vector2(0, -6f), 54f + pulse * 8f, new Color(1f, 0.78f, 0.26f, Math.Clamp(0.22f * shBoost, 0f, 0.65f)));
                    if (SpriteVault.PropMerchantCamp == null)
                    {
                        Rect2 tent = new(sp - new Vector2(28f, 22f), new Vector2(56f, 44f));
                        ci.DrawRect(tent, new Color(0.48f, 0.18f, 0.14f));
                        ci.DrawRect(tent, new Color(0.95f, 0.78f, 0.28f), false, 2.5f);
                        DrawTri(ci, sp + new Vector2(-32, -16), sp + new Vector2(0, -40), sp + new Vector2(32, -16), new Color(0.78f, 0.24f, 0.18f));
                        ci.DrawCircle(sp + new Vector2(20, 14), 5f, new Color(1f, 0.90f, 0.36f));
                    }
                    Vector2 lamp = sp + new Vector2(18f, 10f);
                    VisualCraft.DrawSoftGlow(ci, lamp, (14f + pulse * 5f) * (1f + shNf * 0.35f), new Color(1f, 0.76f, 0.24f, Math.Clamp(0.44f * (1f + shNf * 0.65f), 0f, 0.85f)));
                    ci.DrawCircle(lamp, 2.6f + pulse * 0.8f, new Color(1f, 0.94f, 0.60f, 0.92f));
                    for (int ms = 0; ms < 2; ms++)
                    {
                        float mt = (_animTime * 0.42f + ms * 0.5f + sh.Id * 0.17f) % 1f;
                        Vector2 mp = lamp + new Vector2(mt * (8f + _currentWindGust * 10f), -6f - mt * 22f);
                        ci.DrawCircle(mp, 3.0f + mt * 3.5f, new Color(0.72f, 0.66f, 0.58f, MathF.Sin(mt * MathF.PI) * 0.22f));
                    }
                    if (_fontBold != null)
                        DrawWorldLabelPill(ci, sp + new Vector2(0f, -60f), "MERCHANT • SHOP", new Color(1f, 0.88f, 0.42f));
                }
            }

            // 5. Building collapse rubble animations (hand-painted Crown stone rubble / Xeno husk!)
            for (int i = 0; i < _ruins.Count; i++)
            {
                var rn = _ruins[i];
                float a = Math.Clamp(rn.Life / rn.MaxLife, 0f, 1f);
                Texture2D? rTex = rn.IsXeno ? SpriteVault.PropRubbleXeno : SpriteVault.PropRubbleCrown;
                if (rTex != null)
                {
                    ci.DrawTextureRect(rTex, new Rect2(rn.Pos - rn.Size * 0.54f, rn.Size * 1.08f), false, new Color(1f, 1f, 1f, a * 0.92f));
                }
                else
                {
                    ci.DrawRect(new Rect2(rn.Pos - rn.Size * 0.42f, rn.Size * 0.84f), new Color(0.22f, 0.20f, 0.18f, a * 0.72f));
                }
                ci.DrawArc(rn.Pos, rn.Size.X * (0.4f + (1f - a) * 0.5f), 0, Mathf.Tau, 28, new Color(rn.IsXeno ? 0.54f : 1f, rn.IsXeno ? 0.96f : 0.56f, rn.IsXeno ? 0.28f : 0.18f, a * 0.52f), 3.2f * a);
                // Rising post-collapse aftermath smoke plumes (Crown ash/ember or Xeno bio-lime/violet mist)
                for (int rp = 0; rp < 3; rp++)
                {
                    float ruinPlumeT = (_animTime * 0.42f + rp * 0.33f + i * 0.19f) % 1.0f;
                    Vector2 mp = rn.Pos + new Vector2(
                        (rp - 1) * rn.Size.X * 0.20f + ruinPlumeT * (10f + _currentWindGust * 14f),
                        -6f - ruinPlumeT * 38f);
                    float ma = a * MathF.Sin(ruinPlumeT * MathF.PI);
                    if (rn.IsXeno)
                    {
                        Color mc = rp == 1 ? new Color(0.68f, 0.28f, 0.92f, ma * 0.34f) : new Color(0.46f, 0.98f, 0.28f, ma * 0.32f);
                        ci.DrawCircle(mp, 4.4f + ruinPlumeT * 5.0f, mc);
                    }
                    else if (rp == 2)
                    {
                        ci.DrawCircle(mp, 2.0f * (1f - ruinPlumeT * 0.35f), new Color(1f, 0.68f, 0.18f, ma * 0.88f));
                    }
                    else
                    {
                        ci.DrawCircle(mp, 4.8f + ruinPlumeT * 5.6f, new Color(0.28f, 0.26f, 0.25f, ma * 0.34f));
                    }
                }
            }

            // 5b. Soaring Ambient Ravens (drawn on TopFx Z=10 above trees, buildings & ground units, gated by Fog!)
            if (_crittersReady && _world != null)
            {
                for (int ri = 0; ri < _critters.Length; ri++)
                {
                    var cr = _critters[ri];
                    if (cr.Kind != 2 || cr.Home == Vector2.Zero || !cullRect.HasPoint(cr.Pos)) continue;
                    if (!IsTitleDiorama && !RevealAllUnits)
                    {
                        Int2 ct = _world.Map.WorldToTile(new Vec2(cr.Pos.X, cr.Pos.Y));
                        if (_world.Map.GetFog(ct.X, ct.Y) != FogState.Visible) continue;
                    }
                    bool movingC = cr.Vel.LengthSquared() > 4f;
                    float facing = cr.FacingSign == 0f ? 1f : cr.FacingSign;
                    float flap = MathF.Sin(cr.HopPhase) * 4.5f;
                    float bank = movingC ? Math.Clamp(cr.Vel.Y / 60f, -0.22f, 0.22f) * facing : 0f;
                    Vector2 bp = cr.Pos + new Vector2(0, -34f + flap * 0.45f);
                    VisualCraft.DrawDropShadow(ci, cr.Pos + new Vector2(6, 12), 7f, 3.5f, 0.22f);
                    if (SpriteVault.CritterRaven != null)
                    {
                        Texture2D ravTex = (flap > 0f && SpriteVault.CritterRavenFlap != null) ? SpriteVault.CritterRavenFlap : SpriteVault.CritterRaven;
                        ci.DrawSetTransform(bp, bank, new Vector2(-facing, 1f));
                        ci.DrawTextureRect(ravTex, new Rect2(-12f, -12f, 24f, 24f), false, Colors.White, false);
                        ci.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
                    }
                    else
                    {
                        ci.DrawLine(bp + new Vector2(-8f, flap), bp, new Color(0.10f, 0.11f, 0.15f), 2.4f);
                        ci.DrawLine(bp, bp + new Vector2(8f, flap), new Color(0.10f, 0.11f, 0.15f), 2.4f);
                        ci.DrawCircle(bp, 2.2f, new Color(0.08f, 0.09f, 0.12f));
                    }
                }
            }

            // 6. Sacred tapered soft light pillars (Ascension / LevelUp / Ult / Relic)
            for (int i = 0; i < _pillars.Count; i++)
            {
                var lp = _pillars[i];
                float a = Math.Clamp(lp.Life / lp.MaxLife, 0f, 1f);
                float tProg = 1f - a;
                VisualCraft.DrawSoftGlow(ci, lp.Pos + new Vector2(0, -4f), lp.Width * 1.9f, new Color(lp.Color.R, lp.Color.G, lp.Color.B, a * 0.52f));
                for (int s = 0; s < 5; s++)
                {
                    float frac = s / 4f;
                    float w = lp.Width * (0.35f + frac * 0.55f);
                    float yTop = lp.Pos.Y - 220f * (1f - frac * 0.35f);
                    DrawQuad(ci,
                        new Vector2(lp.Pos.X - w * 0.25f, yTop),
                        new Vector2(lp.Pos.X + w * 0.25f, yTop),
                        new Vector2(lp.Pos.X + w * 0.65f, lp.Pos.Y + 6f),
                        new Vector2(lp.Pos.X - w * 0.65f, lp.Pos.Y + 6f),
                        new Color(lp.Color.R, lp.Color.G, lp.Color.B, a * 0.14f));
                }
                // Crisp tapered bright inner beam core
                float cw = lp.Width * 0.18f;
                DrawQuad(ci,
                    new Vector2(lp.Pos.X - cw * 0.45f, lp.Pos.Y - 210f),
                    new Vector2(lp.Pos.X + cw * 0.45f, lp.Pos.Y - 210f),
                    new Vector2(lp.Pos.X + cw, lp.Pos.Y + 4f),
                    new Vector2(lp.Pos.X - cw, lp.Pos.Y + 4f),
                    new Color(1f, 0.99f, 0.94f, a * 0.42f));
                // 4 rising helical light motes spiraling upward along the column
                for (int m = 0; m < 4; m++)
                {
                    float mt = (tProg * 1.35f + m * 0.25f) % 1.0f;
                    float ang = _animTime * 6.5f + m * (MathF.Tau / 4f) + i * 0.9f;
                    Vector2 pillarMote = new(lp.Pos.X + MathF.Cos(ang) * lp.Width * (0.48f - mt * 0.18f), lp.Pos.Y - mt * 175f);
                    ci.DrawCircle(pillarMote, 2.8f * (1f - mt * 0.35f), new Color(1f, 0.98f, 0.88f, a * MathF.Sin(mt * MathF.PI) * 0.92f));
                }
            }

            // 7. Expanding Spell AoE rings
            for (int i = 0; i < _spellRings.Count; i++)
            {
                var sr = _spellRings[i];
                float t = 1f - Math.Clamp(sr.Life / Math.Max(0.05f, sr.MaxLife), 0f, 1f);
                float r = sr.MaxRadius * (0.25f + 0.75f * t);
                ci.DrawArc(sr.Pos, r, 0, Mathf.Tau, 40, new Color(sr.Color.R, sr.Color.G, sr.Color.B, (1f - t) * 0.85f), 4.5f * (1f - t) + 1f);
            }

            // 7b. Bespoke Hero Skill / Ultimate FX (tapered Starfall meteors, Blade Hurricanes, Arrow Fans)
            for (int i = 0; i < _skyBeams.Count; i++)
            {
                var sb = _skyBeams[i];
                if (sb.Delay > 0f) continue;
                float a = Math.Clamp(sb.Life / sb.MaxLife, 0f, 1f);
                float fall = 1f - a;
                Vector2 head = new(sb.Pos.X - (1f - fall) * 48f, sb.Pos.Y - (1f - fall) * 195f);
                Vector2 tail = head + new Vector2(-42f, -150f);
                VisualCraft.DrawSoftGlow(ci, sb.Pos, 54f * (0.6f + fall * 0.5f), new Color(sb.Color.R, sb.Color.G, sb.Color.B, a * 0.52f));
                ci.DrawLine(tail, head, new Color(sb.Color.R, sb.Color.G, sb.Color.B, a * 0.28f), 16f * a + 3f);
                ci.DrawLine(tail.Lerp(head, 0.32f), head, new Color(0.88f, 0.96f, 1f, a * 0.78f), 6f * a + 1.5f);
                VisualCraft.DrawSoftGlow(ci, head, 28f * a + 10f, new Color(0.68f, 0.94f, 1f, a * 0.85f));
                VisualCraft.DrawSoftGlow(ci, head, 14f * a + 6f, new Color(1f, 0.99f, 0.90f, a * 0.95f));
                for (int sp = 1; sp <= 3; sp++)
                {
                    Vector2 sparkPos = head.Lerp(tail, sp * 0.16f) + new Vector2(MathF.Sin(_animTime * 28f + i + sp) * 5f, 0f);
                    ci.DrawCircle(sparkPos, (3.2f - sp * 0.6f) * a + 0.8f, new Color(0.85f, 0.98f, 1f, a * (0.85f - sp * 0.18f)));
                }
            }
            for (int i = 0; i < _hurricanes.Count; i++)
            {
                var h = _hurricanes[i];
                float a = Math.Clamp(h.Life / h.MaxLife, 0f, 1f);
                float rSpin = h.Radius * (0.7f + 0.3f * (1f - a));
                float spin = _animTime * 14f;
                VisualCraft.DrawSoftGlow(ci, h.Pos, rSpin * 1.05f, new Color(h.Color.R, h.Color.G, h.Color.B, a * 0.22f));
                for (int b = 0; b < 3; b++)
                {
                    float sa = spin + b * Mathf.Tau / 3f;
                    ci.DrawArc(h.Pos, rSpin, sa, sa + 1.45f, 14, new Color(h.Color.R, h.Color.G, h.Color.B, a * 0.9f), 7f * a + 2f);
                    // Inner bright white-gold steel blade-edge slash ribbon
                    ci.DrawArc(h.Pos, rSpin * 0.86f, sa + 0.22f, sa + 1.32f, 12, new Color(1f, 0.97f, 0.84f, a * 0.82f), 2.4f * a + 0.9f);
                }
                for (int sk = 0; sk < 4; sk++)
                {
                    float sa = spin * 1.25f + sk * (MathF.Tau / 4f) + i;
                    Vector2 hurrSpark = h.Pos + new Vector2(MathF.Cos(sa) * rSpin * 0.94f, MathF.Sin(sa) * rSpin * 0.94f);
                    ci.DrawCircle(hurrSpark, 2.5f * a + 0.8f, new Color(1f, 0.96f, 0.78f, a * 0.92f));
                }
            }
            for (int i = 0; i < _arrowFans.Count; i++)
            {
                var af = _arrowFans[i];
                float t = 1f - Math.Clamp(af.Life / af.MaxLife, 0f, 1f);
                float aF = (1f - t) * 0.94f;
                for (int k = -3; k <= 3; k++)
                {
                    float ang = af.BaseAngle + k * 0.16f;
                    Vector2 d = new(MathF.Cos(ang), MathF.Sin(ang));
                    Vector2 perp = new(-d.Y, d.X);
                    Vector2 start = af.Pos + d * (t * 60f);
                    Vector2 end = af.Pos + d * (40f + t * 185f);
                    ci.DrawLine(start, end, new Color(af.Color.R, af.Color.G, af.Color.B, aF), 3.0f);
                    // Bright feathered tail glint
                    ci.DrawLine(start, start + d * 10f, new Color(1f, 0.98f, 0.88f, aF * 0.72f), 1.6f);
                    // Metallic triangular arrowhead
                    Vector2 arrowHeadTip = end + d * 8.5f;
                    DrawTri(ci, arrowHeadTip, end - d * 2.5f + perp * 4.2f, end - d * 2.5f - perp * 4.2f, new Color(0.96f, 0.98f, 1f, aF));
                }
            }

            // 7c. Jagged Chain Lightning Arcs (Skyclaw Griffin)
            for (int i = 0; i < _lightningArcs.Count; i++)
            {
                var la = _lightningArcs[i];
                float a = Math.Clamp(la.Life / Math.Max(0.05f, la.MaxLife), 0f, 1f);
                Vector2 diff = la.B - la.A;
                Vector2 perp = diff.LengthSquared() > 1f ? new Vector2(-diff.Y, diff.X).Normalized() : Vector2.Up;
                Vector2 prevPt = la.A;
                const int segs = 5;
                for (int s = 1; s <= segs; s++)
                {
                    float frac = s / (float)segs;
                    float jitter = s == segs ? 0f : MathF.Sin(_animTime * 68f + i * 7.3f + s * 2.9f) * 14f;
                    Vector2 nextPt = la.A.Lerp(la.B, frac) + perp * jitter;
                    Color glC = la.GlowColor.A > 0.01f ? la.GlowColor : new Color(0.32f, 0.80f, 1f);
                    Color coC = la.CoreColor.A > 0.01f ? la.CoreColor : new Color(0.88f, 0.98f, 1f);
                    ci.DrawLine(prevPt, nextPt, new Color(glC.R, glC.G, glC.B, a * 0.58f), 6.5f * a + 1.5f);
                    ci.DrawLine(prevPt, nextPt, new Color(coC.R, coC.G, coC.B, a * 0.96f), 2.4f * a + 0.8f);
                    prevPt = nextPt;
                }
            }

            // 8. Tap Command Ground Pings (distinct Move / AttackMove / AttackTarget / Gather glyphs)
            for (int i = 0; i < _commandPings.Count; i++)
            {
                var cp = _commandPings[i];
                float t = 1f - Math.Clamp(cp.Life / cp.MaxLife, 0f, 1f);
                float a = (1f - t) * 0.92f;
                Color col = new(cp.Color.R, cp.Color.G, cp.Color.B, a);
                Color hi = new(1f, 1f, 1f, (1f - t) * 0.72f);
                if (cp.Kind == CommandPingKind.AttackTarget)
                {
                    float br = 28f * (1f - t * 0.45f);
                    float arm = 9f;
                    ci.DrawLine(cp.Pos + new Vector2(-br, -br), cp.Pos + new Vector2(-br + arm, -br), col, 2.8f);
                    ci.DrawLine(cp.Pos + new Vector2(-br, -br), cp.Pos + new Vector2(-br, -br + arm), col, 2.8f);
                    ci.DrawLine(cp.Pos + new Vector2(br, -br), cp.Pos + new Vector2(br - arm, -br), col, 2.8f);
                    ci.DrawLine(cp.Pos + new Vector2(br, -br), cp.Pos + new Vector2(br, -br + arm), col, 2.8f);
                    ci.DrawLine(cp.Pos + new Vector2(-br, br), cp.Pos + new Vector2(-br + arm, br), col, 2.8f);
                    ci.DrawLine(cp.Pos + new Vector2(-br, br), cp.Pos + new Vector2(-br, br - arm), col, 2.8f);
                    ci.DrawLine(cp.Pos + new Vector2(br, br), cp.Pos + new Vector2(br - arm, br), col, 2.8f);
                    ci.DrawLine(cp.Pos + new Vector2(br, br), cp.Pos + new Vector2(br, br - arm), col, 2.8f);
                    ci.DrawArc(cp.Pos, 10f + t * 18f, 0, Mathf.Tau, 20, hi, 1.8f);
                }
                else if (cp.Kind == CommandPingKind.AttackMove)
                {
                    float rOuter = 38f * (1f - t * 0.50f);
                    ci.DrawArc(cp.Pos, rOuter, 0, Mathf.Tau, 24, col, 2.8f);
                    float cr = rOuter + 7f;
                    ci.DrawLine(cp.Pos + new Vector2(-cr, 0), cp.Pos + new Vector2(-6f, 0), col, 2.4f);
                    ci.DrawLine(cp.Pos + new Vector2(6f, 0), cp.Pos + new Vector2(cr, 0), col, 2.4f);
                    ci.DrawLine(cp.Pos + new Vector2(0, -cr), cp.Pos + new Vector2(0, -6f), col, 2.4f);
                    ci.DrawLine(cp.Pos + new Vector2(0, 6f), cp.Pos + new Vector2(0, cr), col, 2.4f);
                    ci.DrawCircle(cp.Pos, 3.2f, hi);
                }
                else if (cp.Kind == CommandPingKind.Gather)
                {
                    float rG = 32f * (1f - t * 0.55f);
                    ci.DrawArc(cp.Pos, rG, 0, Mathf.Tau, 20, col, 2.8f);
                    float dm = 8f + (1f - t) * 5f;
                    ci.DrawLine(cp.Pos + new Vector2(0, -dm), cp.Pos + new Vector2(dm, 0), hi, 2.2f);
                    ci.DrawLine(cp.Pos + new Vector2(dm, 0), cp.Pos + new Vector2(0, dm), hi, 2.2f);
                    ci.DrawLine(cp.Pos + new Vector2(0, dm), cp.Pos + new Vector2(-dm, 0), hi, 2.2f);
                    ci.DrawLine(cp.Pos + new Vector2(-dm, 0), cp.Pos + new Vector2(0, -dm), hi, 2.2f);
                }
                else
                {
                    float rOuter = 44f * (1f - t * 0.65f);
                    float rInner = 8f + t * 28f;
                    ci.DrawArc(cp.Pos, rOuter, 0, Mathf.Tau, 24, col, 3.0f);
                    ci.DrawArc(cp.Pos, rInner, 0, Mathf.Tau, 20, hi, 2.0f);
                    // Converging emerald chevrons
                    float ch = 12f + (1f - t) * 14f;
                    for (int dir = 0; dir < 4; dir++)
                    {
                        float ang = dir * Mathf.Pi * 0.5f + Mathf.Pi * 0.25f;
                        Vector2 v = new(MathF.Cos(ang), MathF.Sin(ang));
                        Vector2 tip = cp.Pos + v * (ch * 0.55f);
                        Vector2 wing = new(-v.Y, v.X);
                        ci.DrawLine(tip, tip + v * 6f + wing * 4.5f, hi, 1.8f);
                        ci.DrawLine(tip, tip + v * 6f - wing * 4.5f, hi, 1.8f);
                    }
                }
            }

            // 9. Particles (culled to visible viewport!)
            for (int i = 0; i < _particles.Count; i++)
            {
                var pt = _particles[i];
                if (!cullRect.HasPoint(pt.Pos)) continue;
                float a = Math.Clamp(pt.Life / Math.Max(0.05f, pt.MaxLife), 0f, 1f);
                ci.DrawCircle(pt.Pos, pt.Size * (pt.Rise ? (1f + (1f - a) * 0.75f) : (0.4f + 0.6f * a)),
                    new Color(pt.Color.R, pt.Color.G, pt.Color.B, a * pt.Color.A));
            }

            // 10. Animated Building placement ghost (skip when cursor is over HUD chrome so it never peeks under menus!)
            if (PlacingBuildingType.HasValue && !SuppressBuildingGhost) DrawBuildingGhost(ci, PlacingBuildingType.Value);

            // 11. World hover affordance (pending order reticles & weather now draw on _overFogBeaconLayer Z=25 above fog)
            if (!PendingMoveMode && !IsTitleDiorama && !SuppressWorldHover && !PlacingBuildingType.HasValue && !PendingZoneOrder.HasValue && PendingRallyBuildingId < 0)
            {
                DrawWorldHoverAffordance(ci);
            }

            // 12a. Dedicated top-layer building progress pills (drawn ABOVE unit Company Crests!)
            if (!IsTitleDiorama && _world != null && _fontBold != null)
                DrawBuildingProgressPills(ci);

            // 12b. Squad zone labels drawn above all decor grass/props (for ZONE overlay, pending zone order, or active selected/assigning Company)
            int lblSelUnitSq = (SelectedUnitId >= 0 && _world != null) ? (_world.GetUnit(SelectedUnitId)?.SquadId ?? -1) : -1;
            if (!IsTitleDiorama && _fontBold != null && _world != null && (ShowAllZones || PendingZoneOrder.HasValue || SelectedSquadId >= 0 || PendingAssignSquadId >= 0))
            {
                _placedLabels.Clear();
                var placedLabels = _placedLabels;
                var sqCam = GetViewport().GetCamera2D();
                float sqZoomY = sqCam != null ? MathF.Max(0.25f, sqCam.Zoom.Y) : 1f;
                float sqZoomX = sqCam != null ? MathF.Max(0.25f, sqCam.Zoom.X) : 1f;
                Vector2 sqVp = GetViewportRect().Size;
                float topClearPx = sqVp.Y < 520f ? MathF.Max(88f, TopHudSafePx) : MathF.Max(76f, TopHudSafePx);
                float visTopY = sqCam != null
                    ? sqCam.Position.Y - (sqVp.Y * 0.5f) / sqZoomY + topClearPx / sqZoomY
                    : float.MinValue;
                float visLeftX = sqCam != null ? sqCam.Position.X - (sqVp.X * 0.5f) / sqZoomX + 14f / sqZoomX : float.MinValue;
                float visRightX = sqCam != null ? sqCam.Position.X + (sqVp.X * 0.5f) / sqZoomX - 14f / sqZoomX : float.MaxValue;
                for (int i = 0; i < _world.Squads.Count; i++)
                {
                    var sq = _world.Squads[i];
                    if (sq.Faction != LocalFaction) continue;
                    bool isSel = sq.Id == SelectedSquadId || sq.Id == PendingAssignSquadId;
                    if (!ShowAllZones && !isSel) continue;
                    Color col = GetSquadPaletteColor(sq.ColorIndex);
                    Vector2 zc = new(sq.ZoneCenter.X, sq.ZoneCenter.Y);
                    var sqLblKey = (sq.Id, sq.Order, sq.Name);
                    if (!_squadZoneLabelCache.TryGetValue(sqLblKey, out string? glyph))
                    {
                        glyph = sq.Order switch
                        {
                            SquadOrderType.GuardCamp => $"{sq.Name} [GUARD]",
                            SquadOrderType.HoldZone => $"{sq.Name} [HOLD]",
                            SquadOrderType.HuntArea => $"{sq.Name} [HUNT]",
                            SquadOrderType.AttackTarget => $"{sq.Name} [ATTACK]",
                            _ => sq.Name
                        };
                        if (_squadZoneLabelCache.Count > 64) _squadZoneLabelCache.Clear();
                        _squadZoneLabelCache[sqLblKey] = glyph;
                    }
                    float pillW = MathF.Max(110f, glyph.Length * 7.6f + 14f);
                    Vector2 lp = zc + new Vector2(-60f, -sq.ZoneRadius + 20f);
                    // Keep squad pill clear of the top HUD bar whenever its zone circle is visible
                    if (sqCam != null && zc.Y + sq.ZoneRadius > visTopY && lp.Y - 14f < visTopY)
                        lp.Y = MathF.Min(visTopY + 14f, zc.Y + sq.ZoneRadius - 12f);
                    if (sqCam != null && zc.X + sq.ZoneRadius > visLeftX && zc.X - sq.ZoneRadius < visRightX)
                        lp.X = Math.Clamp(lp.X, visLeftX + 6f, MathF.Max(visLeftX + 6f, visRightX - pillW + 6f));
                    for (int guard = 0; guard < 6; guard++)
                    {
                        bool collide = false;
                        for (int pi = 0; pi < placedLabels.Count; pi++)
                        {
                            if (MathF.Abs(lp.X - placedLabels[pi].X) < 165f && MathF.Abs(lp.Y - placedLabels[pi].Y) < 20f)
                            { collide = true; break; }
                        }
                        if (!collide) break;
                        lp.Y += (lp.Y - 34f < visTopY) ? 20f : -20f;
                    }
                    placedLabels.Add(lp);
                    Rect2 sqHeaderRect = new(lp.X - 8f, lp.Y - 14f, pillW + 4f, 19f);
                    ci.DrawRect(sqHeaderRect, new Color(0.05f, 0.06f, 0.09f, isSel ? 0.86f : 0.70f));
                    ci.DrawRect(sqHeaderRect, new Color(col.R, col.G, col.B, isSel ? 0.88f : 0.48f), false, 1.1f);
                    Rect2 sqHeaderAccent = new(sqHeaderRect.Position.X, sqHeaderRect.Position.Y, 3.0f, sqHeaderRect.Size.Y);
                    ci.DrawRect(sqHeaderAccent, new Color(col.R, col.G, col.B, isSel ? 0.98f : 0.72f));
                    ci.DrawString(_fontBold, lp + new Vector2(1f, 1f), glyph, HorizontalAlignment.Left, -1, 13, new Color(0f, 0f, 0f, 0.80f));
                    ci.DrawString(_fontBold, lp, glyph, HorizontalAlignment.Left, -1, 13, new Color(col.R, col.G, col.B, isSel ? 1f : 0.88f));
                }
            }

            // 13. Floating combat/resource texts (horizontally centered on origin!)
            if (_fontBold != null)
            {
                for (int i = 0; i < _floats.Count; i++)
                {
                    var ft = _floats[i];
                    float maxL = Math.Max(0.1f, ft.MaxLife);
                    float a = Math.Clamp(ft.Life / maxL, 0f, 1f);
                    float age = maxL - ft.Life;
                    int floatPopSize = ft.FontSize + (age < 0.14f ? (int)MathF.Round((1f - age / 0.14f) * 3f) : 0);
                    float halfW = _fontBold.GetStringSize(ft.Text, HorizontalAlignment.Left, -1, floatPopSize).X * 0.5f;
                    Color floatShadowCol = new(0.03f, 0.03f, 0.05f, a * 0.90f);
                    ci.DrawString(_fontBold, ft.Position + new Vector2(-halfW - 1f, 0f), ft.Text, HorizontalAlignment.Left, -1, floatPopSize, floatShadowCol);
                    ci.DrawString(_fontBold, ft.Position + new Vector2(-halfW + 1f, 1f), ft.Text, HorizontalAlignment.Left, -1, floatPopSize, floatShadowCol);
                    ci.DrawString(_fontBold, ft.Position + new Vector2(-halfW, 1.5f), ft.Text, HorizontalAlignment.Left, -1, floatPopSize, floatShadowCol);
                    ci.DrawString(_fontBold, ft.Position + new Vector2(-halfW, 0f), ft.Text, HorizontalAlignment.Left, -1, floatPopSize, new Color(ft.Color.R, ft.Color.G, ft.Color.B, a));
                }
            }
        }

        private static string? FormatFloatingAbilityText(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            if (raw.StartsWith("BLESSING:", StringComparison.Ordinal) || raw == "TOWN_PORTAL_DEPART")
                return null;
            return raw.Replace('_', ' ');
        }

        private void DrawWeatherOverlay(CanvasItem ci)
        {
            if (_world == null) return;
            var cam = GetViewport().GetCamera2D();
            Vector2 camPos = cam?.Position ?? new Vector2(_world.Map.WorldWidth * 0.5f, _world.Map.WorldHeight * 0.5f);
            Vector2 visSpan = cam != null ? (GetViewportRect().Size / new Vector2(MathF.Max(0.25f, cam.Zoom.X), MathF.Max(0.25f, cam.Zoom.Y))) : new Vector2(1280f, 720f);
            float boxW = MathF.Max(1280f, visSpan.X * 1.12f);
            float boxH = MathF.Max(720f, visSpan.Y * 1.12f);
            float halfBoxW = boxW * 0.5f;
            float halfBoxH = boxH * 0.5f;
            var w = _world.CurrentWeather;
            float wi = _world.WeatherIntensity;
            float nf = _world.NightFactor;

            if (_world.Preset is MapPreset.ObsidianCaldera or MapPreset.CalderaRing)
            {
                for (int i = 0; i < 28; i++)
                {
                    var wp = _weatherPool[i % _weatherPool.Length];
                    float ex = ((wp.Offset.X + _animTime * 22f + i * 73f) % boxW + boxW) % boxW - halfBoxW;
                    float ey = ((wp.Offset.Y - _animTime * 18f - i * 41f) % boxH + boxH) % boxH - halfBoxH;
                    Vector2 ep = camPos + new Vector2(ex, ey);
                    if (i % 3 == 0)
                    {
                        ci.DrawCircle(ep, 2.2f, new Color(0.16f, 0.14f, 0.16f, 0.55f));
                    }
                    else
                    {
                        float epulse = 0.55f + 0.45f * MathF.Sin(_animTime * 5.2f + i * 1.9f);
                        VisualCraft.DrawSoftGlow(ci, ep, 7f * epulse + 3f, new Color(1f, 0.44f, 0.10f, 0.40f * epulse));
                        ci.DrawCircle(ep, 1.5f, new Color(1f, 0.84f, 0.32f, 0.90f * epulse));
                    }
                    WeatherParticlesRendered++;
                }
            }
            else if (_world.Preset == MapPreset.ShatteredHighland)
            {
                for (int i = 0; i < 22; i++)
                {
                    var wp = _weatherPool[(i + 30) % _weatherPool.Length];
                    float sx = ((wp.Offset.X + _animTime * 28f + i * 67f) % boxW + boxW) % boxW - halfBoxW;
                    float sy = ((wp.Offset.Y + _animTime * 20f + i * 53f) % boxH + boxH) % boxH - halfBoxH;
                    ci.DrawCircle(camPos + new Vector2(sx, sy), 1.8f + (i % 2) * 0.9f, new Color(0.92f, 0.96f, 1f, 0.45f));
                    WeatherParticlesRendered++;
                }
                for (int mi = 0; mi < 3; mi++)
                {
                    var mpw = _weatherPool[(mi + 70) % _weatherPool.Length];
                    float mx = ((mpw.Offset.X + _animTime * (14f + mi * 3f) + mi * 250f) % boxW + boxW) % boxW - halfBoxW;
                    float my = ((mpw.Offset.Y + MathF.Sin(_animTime * 0.55f + mi) * 26f + mi * 180f) % boxH + boxH) % boxH - halfBoxH;
                    ci.DrawTextureRect(VisualCraft.SoftGlowTex,
                        new Rect2(camPos + new Vector2(mx - 150f, my - 48f), new Vector2(300f, 96f)),
                        false, new Color(0.88f, 0.94f, 1.0f, 0.065f));
                    WeatherParticlesRendered++;
                }
            }
            else if (_world.Preset is MapPreset.SunkenCitadel or MapPreset.SunkenRuinsCrossroads)
            {
                bool isCrossroads = _world.Preset == MapPreset.SunkenRuinsCrossroads;
                for (int i = 0; i < 18; i++)
                {
                    var wp = _weatherPool[(i + 40) % _weatherPool.Length];
                    float sx = ((wp.Offset.X + _animTime * 16f + i * 83f) % boxW + boxW) % boxW - halfBoxW;
                    float sy = ((wp.Offset.Y + MathF.Sin(_animTime * 1.6f + i) * 14f + i * 59f) % boxH + boxH) % boxH - halfBoxH;
                    Color wispCol = (isCrossroads && (i & 1) == 0)
                        ? new Color(1.0f, 0.84f, 0.42f, 0.42f)
                        : new Color(0.62f, 0.92f, 1f, 0.40f);
                    ci.DrawCircle(camPos + new Vector2(sx, sy), 2.0f + (i % 2) * 0.8f, wispCol);
                    WeatherParticlesRendered++;
                }
                for (int mi = 0; mi < 3; mi++)
                {
                    var mpw = _weatherPool[(mi + 73) % _weatherPool.Length];
                    float mx = ((mpw.Offset.X + _animTime * (11f + mi * 2.5f) + mi * 230f) % boxW + boxW) % boxW - halfBoxW;
                    float my = ((mpw.Offset.Y + MathF.Sin(_animTime * 0.50f + mi) * 24f + mi * 165f) % boxH + boxH) % boxH - halfBoxH;
                    Color mistCol = isCrossroads ? new Color(0.96f, 0.86f, 0.62f, 0.062f) : new Color(0.64f, 0.94f, 0.96f, 0.065f);
                    ci.DrawTextureRect(VisualCraft.SoftGlowTex,
                        new Rect2(camPos + new Vector2(mx - 145f, my - 46f), new Vector2(290f, 92f)),
                        false, mistCol);
                    WeatherParticlesRendered++;
                }
            }
            else if (_world.Preset is MapPreset.ShatteredArchipelago or MapPreset.TwinContinents or MapPreset.EmeraldDelta && w == WeatherKind.Clear)
            {
                // Sparkling coastal sea-spray motes & gentle drifting ocean breeze wisps
                for (int i = 0; i < 14; i++)
                {
                    var wp = _weatherPool[(i + 60) % _weatherPool.Length];
                    float sx = ((wp.Offset.X + _animTime * 22f + i * 79f) % boxW + boxW) % boxW - halfBoxW;
                    float sy = ((wp.Offset.Y + _animTime * 7f + MathF.Sin(_animTime * 2.0f + i) * 10f + i * 61f) % boxH + boxH) % boxH - halfBoxH;
                    float sp = 0.55f + 0.45f * MathF.Sin(_animTime * 3.4f + wp.Phase);
                    Color sc = (i & 1) == 0 ? new Color(0.76f, 0.96f, 1.0f, 0.42f * sp) : new Color(0.95f, 0.98f, 1.0f, 0.36f * sp);
                    ci.DrawCircle(camPos + new Vector2(sx, sy), 1.6f + (i % 2) * 0.6f, sc);
                    WeatherParticlesRendered++;
                }
                for (int mi = 0; mi < 3; mi++)
                {
                    var mpw = _weatherPool[(mi + 76) % _weatherPool.Length];
                    float mx = ((mpw.Offset.X + _animTime * (12f + mi * 3f) + mi * 240f) % boxW + boxW) % boxW - halfBoxW;
                    float my = ((mpw.Offset.Y + MathF.Sin(_animTime * 0.6f + mi) * 28f + mi * 170f) % boxH + boxH) % boxH - halfBoxH;
                    ci.DrawTextureRect(VisualCraft.SoftGlowTex,
                        new Rect2(camPos + new Vector2(mx - 140f, my - 46f), new Vector2(280f, 92f)),
                        false, new Color(0.84f, 0.96f, 1.0f, 0.06f));
                    WeatherParticlesRendered++;
                }
            }
            else if (_world.Preset == MapPreset.BastionHighlands && w == WeatherKind.Clear)
            {
                // Wind-swept golden highland breeze seeds across the fortified plateau
                for (int i = 0; i < 16; i++)
                {
                    var wp = _weatherPool[(i + 80) % _weatherPool.Length];
                    float gx = ((wp.Offset.X + _animTime * 30f + i * 71f) % boxW + boxW) % boxW - halfBoxW;
                    float gy = ((wp.Offset.Y + _animTime * 10f + MathF.Sin(_animTime * 2.8f + i) * 9f + i * 43f) % boxH + boxH) % boxH - halfBoxH;
                    ci.DrawCircle(camPos + new Vector2(gx, gy), 1.8f + (i % 2) * 0.5f, new Color(0.96f, 0.90f, 0.62f, 0.46f));
                    WeatherParticlesRendered++;
                }
                for (int mi = 0; mi < 3; mi++)
                {
                    var mpw = _weatherPool[(mi + 82) % _weatherPool.Length];
                    float mx = ((mpw.Offset.X + _animTime * (13f + mi * 2.8f) + mi * 260f) % boxW + boxW) % boxW - halfBoxW;
                    float my = ((mpw.Offset.Y + MathF.Sin(_animTime * 0.52f + mi) * 24f + mi * 175f) % boxH + boxH) % boxH - halfBoxH;
                    ci.DrawTextureRect(VisualCraft.SoftGlowTex,
                        new Rect2(camPos + new Vector2(mx - 140f, my - 44f), new Vector2(280f, 88f)),
                        false, new Color(0.98f, 0.92f, 0.72f, 0.055f));
                    WeatherParticlesRendered++;
                }
            }
            else if (_world.Preset == MapPreset.TwinFords && w == WeatherKind.Clear)
            {
                for (int i = 0; i < 12; i++)
                {
                    var wp = _weatherPool[(i + 50) % _weatherPool.Length];
                    float lx = ((wp.Offset.X + _animTime * 19f + i * 91f) % boxW + boxW) % boxW - halfBoxW;
                    float ly = ((wp.Offset.Y + _animTime * 11f + MathF.Sin(_animTime * 2.2f + i) * 10f + i * 47f) % boxH + boxH) % boxH - halfBoxH;
                    ci.DrawCircle(camPos + new Vector2(lx, ly), 2.1f, i % 2 == 0 ? new Color(0.56f, 0.72f, 0.30f, 0.52f) : new Color(0.76f, 0.62f, 0.24f, 0.48f));
                    WeatherParticlesRendered++;
                }
            }
            else if (_world.Preset is MapPreset.CrownBasin or MapPreset.TwinFords or MapPreset.EmeraldDelta or MapPreset.ShatteredArchipelago && w == WeatherKind.Clear)
            {
                // Subtle warm sunlight horizon wash along top edge during clear meadow daylight & golden dusk/dawn
                if (_world.NightFactor < 0.35f)
                {
                    float sunWash = (1f - _world.NightFactor / 0.35f) * 0.042f;
                    ci.DrawRect(new Rect2(camPos.X - halfBoxW, camPos.Y - halfBoxH, boxW, 130f), new Color(1.0f, 0.94f, 0.72f, sunWash));
                }
                else if (_world.NightFactor < 0.72f)
                {
                    float duskT = 1f - MathF.Abs((_world.NightFactor - 0.535f) / 0.185f);
                    float duskAlpha = Math.Clamp(duskT, 0f, 1f) * 0.052f;
                    ci.DrawRect(new Rect2(camPos.X - halfBoxW, camPos.Y - halfBoxH, boxW, 140f), new Color(1.0f, 0.58f, 0.28f, duskAlpha));
                }
                // Warm drifting golden meadow pollen & sunlit breeze motes across bright open meadows
                for (int i = 0; i < 14; i++)
                {
                    var wp = _weatherPool[(i + 54) % _weatherPool.Length];
                    float cx = ((wp.Offset.X + _animTime * 17f + i * 87f) % boxW + boxW) % boxW - halfBoxW;
                    float cy = ((wp.Offset.Y + _animTime * 8f + MathF.Sin(_animTime * 2.1f + i) * 9f + i * 53f) % boxH + boxH) % boxH - halfBoxH;
                    Vector2 crownPollenPos = camPos + new Vector2(cx, cy);
                    ci.DrawCircle(crownPollenPos, 1.8f + (i % 2) * 0.5f, new Color(1.0f, 0.93f, 0.62f, 0.44f));
                    WeatherParticlesRendered++;
                }
            }
            if ((w == WeatherKind.Rain || w == WeatherKind.Storm) && wi > 0.05f)
            {
                int count = w == WeatherKind.Storm ? 115 : 88;
                float slantX = -(10f + _currentWindGust * 10f);
                Color rainCol = w == WeatherKind.Storm
                    ? new Color(0.76f, 0.86f, 1.0f, 0.42f * wi)
                    : new Color(0.72f, 0.86f, 1.0f, 0.34f * wi);
                for (int i = 0; i < count; i++)
                {
                    var wp = _weatherPool[i];
                    Vector2 p0 = camPos + wp.Offset;
                    Vector2 p1 = p0 + new Vector2(slantX, wp.Len);
                    ci.DrawLine(p0, p1, rainCol, w == WeatherKind.Storm ? 1.8f : 1.4f);
                    WeatherParticlesRendered++;
                }
                // Expanding double concentric elliptical rain puddle splash ripples
                for (int i = 0; i < _rainRipples.Count; i++)
                {
                    var rr = _rainRipples[i];
                    float t = 1f - Math.Clamp(rr.Life / rr.MaxLife, 0f, 1f);
                    float r = 4f + t * 18f;
                    ci.DrawArc(rr.Pos, r, 0, Mathf.Tau, 14, new Color(0.78f, 0.90f, 1.0f, (1f - t) * 0.38f * wi), 1.3f);
                    if (t > 0.22f)
                        ci.DrawArc(rr.Pos, (t - 0.22f) * 16f + 2f, 0, Mathf.Tau, 12, new Color(0.84f, 0.95f, 1.0f, (1f - t) * 0.26f * wi), 1.0f);
                }
                if (_lightningAlpha > 0.01f)
                {
                    ci.DrawRect(new Rect2(camPos - new Vector2(halfBoxW, halfBoxH), new Vector2(boxW, boxH)),
                        new Color(0.88f, 0.95f, 1.0f, _lightningAlpha * 0.14f));
                    if (_lightningAlpha > 0.25f)
                    {
                        float bx = (((int)(_animTime * 3.7f) * 197) % 640) - 320f;
                        Vector2 boltTop = camPos + new Vector2(bx, -halfBoxH + 8f);
                        Vector2 stormBoltMid = boltTop + new Vector2(28f * MathF.Sin(_animTime * 19f), 74f);
                        Vector2 stormBoltLow = stormBoltMid + new Vector2(-24f, 68f);
                        Vector2 boltEnd = stormBoltLow + new Vector2(18f, 58f);
                        Vector2 forkEnd = stormBoltMid + new Vector2(46f, 52f);
                        Color bGlow = new(0.68f, 0.88f, 1.0f, _lightningAlpha * 0.42f);
                        Color bCore = new(0.95f, 0.98f, 1.0f, _lightningAlpha * 0.88f);
                        ci.DrawLine(boltTop, stormBoltMid, bGlow, 6.5f);
                        ci.DrawLine(stormBoltMid, stormBoltLow, bGlow, 5.2f);
                        ci.DrawLine(stormBoltLow, boltEnd, bGlow, 3.8f);
                        ci.DrawLine(stormBoltMid, forkEnd, bGlow, 3.4f);
                        ci.DrawLine(boltTop, stormBoltMid, bCore, 2.2f);
                        ci.DrawLine(stormBoltMid, stormBoltLow, bCore, 1.8f);
                        ci.DrawLine(stormBoltLow, boltEnd, bCore, 1.4f);
                        ci.DrawLine(stormBoltMid, forkEnd, bCore, 1.2f);
                    }
                }
            }
            else if (w == WeatherKind.Misty && wi > 0.05f)
            {
                for (int i = 0; i < 14; i++)
                {
                    var wp = _weatherPool[i];
                    Vector2 mp = camPos + wp.Offset;
                    ci.DrawTextureRect(VisualCraft.SoftGlowTex,
                        new Rect2(mp - new Vector2(210f, 70f), new Vector2(420f, 140f)),
                        false, new Color(0.78f, 0.88f, 0.92f, 0.14f * wi));
                    WeatherParticlesRendered++;
                }
            }
            else if (nf > 0.35f)
            {
                // Glowing emerald-gold Night fireflies drifting over meadows & forests
                for (int i = 0; i < 34; i++)
                {
                    var wp = _weatherPool[i];
                    float pulse = 0.45f + 0.55f * MathF.Sin(_animTime * 4.2f + wp.Phase);
                    Vector2 fp = camPos + wp.Offset;
                    Color fc = (i % 3 == 0) ? new Color(0.56f, 1.0f, 0.68f) : new Color(1.0f, 0.90f, 0.42f);
                    VisualCraft.DrawSoftGlow(ci, fp, 11f * pulse + 4f, new Color(fc.R, fc.G, fc.B, 0.42f * pulse * nf));
                    ci.DrawCircle(fp, 1.8f, new Color(1f, 0.98f, 0.80f, 0.88f * pulse * nf));
                    WeatherParticlesRendered++;
                }
            }
            else if (_world != null && _world.Preset is MapPreset.ObsidianCaldera or MapPreset.CalderaRing)
            {
                // Rising glowing volcanic embers & drifting ash flecks across caldera wastes
                for (int i = 0; i < 32; i++)
                {
                    var wp = _weatherPool[i];
                    float pulse = 0.45f + 0.55f * MathF.Sin(_animTime * 3.8f + wp.Phase);
                    Vector2 ep = camPos + wp.Offset - new Vector2(0f, (_animTime * (16f + (i % 5) * 3f) + i * 17f) % 120f);
                    if (i % 3 == 0)
                    {
                        ci.DrawCircle(ep, 1.6f, new Color(0.24f, 0.22f, 0.22f, 0.42f * pulse));
                    }
                    else
                    {
                        VisualCraft.DrawSoftGlow(ci, ep, 9f * pulse + 3f, new Color(1.0f, 0.48f, 0.14f, 0.34f * pulse));
                        ci.DrawCircle(ep, 1.5f, new Color(1.0f, 0.84f, 0.38f, 0.80f * pulse));
                    }
                    WeatherParticlesRendered++;
                }
            }
            else
            {
                // Warm sunlit pollen motes & fluttering meadow butterflies on clear days
                for (int i = 0; i < 24; i++)
                {
                    var wp = _weatherPool[i];
                    float pulse = 0.5f + 0.5f * MathF.Sin(_animTime * 2.5f + wp.Phase);
                    Vector2 mp = camPos + wp.Offset;
                    if (i < 6)
                    {
                        float flutter = MathF.Sin(_animTime * 11.5f + wp.Phase * 2f);
                        float wingW = 1.6f + MathF.Abs(flutter) * 2.4f;
                        Color bc = (i % 2 == 0) ? new Color(1.0f, 0.90f, 0.45f, 0.78f) : new Color(0.76f, 0.92f, 1.0f, 0.74f);
                        ci.DrawLine(mp + new Vector2(-wingW, -1f), mp + new Vector2(wingW, -1f), bc, 2.0f);
                        ci.DrawCircle(mp, 1.1f, new Color(0.22f, 0.18f, 0.14f, 0.65f));
                    }
                    else
                    {
                        VisualCraft.DrawSoftGlow(ci, mp, 6.5f, new Color(1f, 0.95f, 0.68f, 0.22f * pulse));
                    }
                    WeatherParticlesRendered++;
                }
            }

            // Ambient high-altitude V-formation sky flocks (zero-GC deterministic glides in calm/clear daylight)
            if (_world != null && w != WeatherKind.Storm && nf < 0.72f)
            {
                float dayFade = Math.Clamp((0.72f - nf) / 0.45f, 0.25f, 1f);
                Color birdCol = _world.Preset switch
                {
                    MapPreset.ShatteredArchipelago or MapPreset.TwinContinents or MapPreset.EmeraldDelta
                        => new Color(0.94f, 0.96f, 0.98f, 0.62f * dayFade),
                    MapPreset.ObsidianCaldera or MapPreset.CalderaRing
                        => new Color(0.18f, 0.14f, 0.14f, 0.60f * dayFade),
                    MapPreset.SunkenCitadel or MapPreset.SunkenRuinsCrossroads
                        => new Color(0.24f, 0.28f, 0.34f, 0.56f * dayFade),
                    _ => new Color(0.20f, 0.18f, 0.16f, 0.58f * dayFade)
                };
                Color shadowCol = new(0f, 0f, 0f, 0.11f * dayFade);
                float flockX = ((_animTime * 34f + 180f) % (boxW + 260f)) - halfBoxW - 130f;
                float flockY = MathF.Sin(_animTime * 0.22f) * (halfBoxH * 0.38f) - halfBoxH * 0.18f;
                for (int bi = 0; bi < 4; bi++)
                {
                    float rowOff = bi == 0 ? 0f : (bi <= 2 ? -22f : -42f);
                    float colOff = bi switch { 0 => 0f, 1 => -14f, 2 => 14f, _ => 28f };
                    Vector2 bp = camPos + new Vector2(flockX + rowOff, flockY + colOff + MathF.Sin(_animTime * 1.4f + bi * 0.8f) * 3.5f);
                    float flap = MathF.Sin(_animTime * 6.4f + bi * 1.15f) * 4.5f;
                    Vector2 wingL = bp + new Vector2(-5.5f, flap - 1.5f);
                    Vector2 wingR = bp + new Vector2(-5.5f, -flap + 1.5f);
                    Vector2 sp = bp + new Vector2(46f, 78f);
                    ci.DrawLine(sp, sp + new Vector2(-5.0f, flap * 0.7f - 1.2f), shadowCol, 2.0f);
                    ci.DrawLine(sp, sp + new Vector2(-5.0f, -flap * 0.7f + 1.2f), shadowCol, 2.0f);
                    ci.DrawLine(bp, wingL, birdCol, 1.8f);
                    ci.DrawLine(bp, wingR, birdCol, 1.8f);
                    WeatherParticlesRendered++;
                }
            }

            // Ambient dusk/night golden-emerald fireflies (zero-GC deterministic drift in non-volcanic biomes)
            if (_world != null && nf > 0.25f && w != WeatherKind.Storm && _world.Preset is not (MapPreset.ObsidianCaldera or MapPreset.CalderaRing))
            {
                float ffFade = Math.Clamp((nf - 0.25f) / 0.45f, 0.25f, 1f);
                for (int fi = 0; fi < 8; fi++)
                {
                    float fx = (((fi * 227f) + MathF.Sin(_animTime * 0.45f + fi * 1.7f) * 44f + _animTime * (12f + (fi & 3) * 4f)) % boxW) - halfBoxW;
                    float fy = (((fi * 149f) + MathF.Cos(_animTime * 0.62f + fi * 2.3f) * 32f) % boxH) - halfBoxH;
                    float blink = 0.5f + 0.5f * MathF.Sin(_animTime * (2.6f + (fi % 3) * 0.7f) + fi * 1.9f);
                    float fa = blink * blink * ffFade;
                    if (fa < 0.08f) continue;
                    Vector2 fp = camPos + new Vector2(fx, fy);
                    Color ffCol = (fi & 1) == 0 ? new Color(0.84f, 1.0f, 0.42f, 0.34f * fa) : new Color(1.0f, 0.90f, 0.36f, 0.34f * fa);
                    VisualCraft.DrawSoftGlow(ci, fp, 7.5f + fa * 3.5f, ffCol);
                    ci.DrawCircle(fp, 1.5f + fa * 0.6f, new Color(1.0f, 1.0f, 0.76f, 0.92f * fa));
                    WeatherParticlesRendered++;
                }
            }

            // Rising glowing volcanic ember sparks over Obsidian Caldera & Caldera Ring biomes (zero-GC)
            if (_world != null && _world.Preset is (MapPreset.ObsidianCaldera or MapPreset.CalderaRing))
            {
                float emGlow = 0.58f + nf * 0.42f;
                for (int ei = 0; ei < 10; ei++)
                {
                    float eLife = (_animTime * (0.24f + (ei % 3) * 0.06f) + ei * 0.137f) % 1.0f;
                    float ex = (((ei * 179f) + _currentWindGust * 95f * eLife + MathF.Sin(_animTime * 1.9f + ei * 2.1f) * 26f) % boxW) - halfBoxW;
                    float ey = halfBoxH - eLife * (boxH + 40f) + 20f;
                    float ea = MathF.Sin(eLife * MathF.PI) * emGlow;
                    if (ea < 0.06f) continue;
                    Vector2 ep = camPos + new Vector2(ex, ey);
                    VisualCraft.DrawSoftGlow(ci, ep, 6.0f + ea * 3.2f, new Color(1.0f, 0.36f, 0.08f, 0.34f * ea));
                    ci.DrawCircle(ep, 1.4f + ea * 0.9f, new Color(1.0f, 0.84f, 0.36f, 0.94f * ea));
                    WeatherParticlesRendered++;
                }
            }
        }

        private bool IsTileExplored(int tx, int ty) => _world != null && _world.Map.GetFog(tx, ty) != FogState.Unexplored;

        private void DrawTerrainProps(WorldMap map)
        {
            float ts = WorldMap.TileSize;
            bool hasPineTex = SpriteVault.PropPineCluster != null;
            bool hasOreTex = SpriteVault.PropOreVein != null;
            Texture2D? lavaTex = SpriteVault.TileLava;

            // Frustum culling with 3-tile margin keeps 88x60 & 96x64 living worlds locked at 100+ FPS
            Rect2 vpRect = GetViewportRect();
            Transform2D inv = GetCanvasTransform().AffineInverse();
            Vector2 w0 = inv * vpRect.Position;
            Vector2 w1 = inv * vpRect.End;
            int minTx = Math.Clamp((int)MathF.Floor(MathF.Min(w0.X, w1.X) / ts) - 3, 0, map.Width - 1);
            int maxTx = Math.Clamp((int)MathF.Ceiling(MathF.Max(w0.X, w1.X) / ts) + 3, 0, map.Width - 1);
            int minTy = Math.Clamp((int)MathF.Floor(MathF.Min(w0.Y, w1.Y) / ts) - 3, 0, map.Height - 1);
            int maxTy = Math.Clamp((int)MathF.Ceiling(MathF.Max(w0.Y, w1.Y) / ts) + 3, 0, map.Height - 1);

            for (int ty = minTy; ty <= maxTy; ty++)
                for (int tx = minTx; tx <= maxTx; tx++)
                {
                    TileKind kind = map.GetTile(tx, ty);
                    // Organic sculpted highland plateau shading & rounded mossy/limestone ledge pebbles (no wireframe box lines!)
                    if (map.GetElevation(tx, ty) >= 2 && (kind is TileKind.Grass or TileKind.Dirt))
                    {
                        float rx0 = tx * ts, ry0 = ty * ts, rx1 = (tx + 1) * ts, ry1 = (ty + 1) * ts;
                        int eh = ((tx * 31 + ty * 17) & 0x7FFFFFFF);
                        if (map.GetElevation(tx, ty - 1) < 2)
                        {
                            // Soft organic sunlit ridge tufts (no rigid 48px grid bars!)
                            for (int ri = 0; ri < 3; ri++)
                            {
                                float hx = rx0 + 7f + ((eh + ri * 15) % (int)(ts - 14f));
                                float hy = ry0 + 3.5f + (((eh >> ri) & 3) * 1.1f);
                                DrawCircle(new Vector2(hx, hy), 5.5f + (ri & 1) * 1.5f, new Color(0.92f, 0.88f, 0.68f, 0.075f));
                            }
                        }
                        if (map.GetElevation(tx, ty + 1) < 2)
                        {
                            // Soft layered earthen cliff drop shadow & organic rounded ledge stones
                            DrawRect(new Rect2(rx0 + 2f, ry1 - 4f, ts - 4f, 8f), new Color(0.11f, 0.10f, 0.08f, 0.28f));
                            DrawRect(new Rect2(rx0 + 4f, ry1 + 4f, ts - 8f, 4f), new Color(0.06f, 0.05f, 0.04f, 0.13f));
                            int stoneN = 2 + (eh & 1);
                            for (int si = 0; si < stoneN; si++)
                            {
                                float sx = rx0 + 8f + ((eh + si * 19) % (int)(ts - 16f));
                                float sy = ry1 - 2f + (((eh >> (si + 1)) % 5) - 2f);
                                float sr = 2.6f + ((eh + si * 7) % 3) * 0.8f;
                                Color sCol = ((eh + si) & 1) == 0 ? new Color(0.46f, 0.44f, 0.38f, 0.46f) : new Color(0.32f, 0.38f, 0.26f, 0.42f);
                                DrawCircle(new Vector2(sx, sy), sr, sCol);
                            }
                        }
                        if (map.GetElevation(tx - 1, ty) < 2)
                        {
                            for (int ri = 0; ri < 2; ri++)
                            {
                                float hy = ry0 + 10f + ((eh + ri * 17) % (int)(ts - 20f));
                                DrawCircle(new Vector2(rx0 + 4.5f, hy), 5.0f, new Color(0.92f, 0.88f, 0.68f, 0.065f));
                            }
                        }
                        if (map.GetElevation(tx + 1, ty) < 2)
                        {
                            for (int ri = 0; ri < 2; ri++)
                            {
                                float hy = ry0 + 10f + ((eh + ri * 19) % (int)(ts - 20f));
                                DrawCircle(new Vector2(rx1 - 4.5f, hy), 5.0f, new Color(0.09f, 0.08f, 0.06f, 0.12f));
                            }
                        }
                    }
                    if (kind == TileKind.Grass || kind == TileKind.Dirt || kind == TileKind.Stone) continue;
                    Vector2 c = new((tx + 0.5f) * ts, (ty + 0.5f) * ts);
                    if (kind == TileKind.Forest && hasPineTex)
                    {
                        VisualCraft.DrawDropShadow(this, c + new Vector2(4, 10), 34f, 16f, 0.48f);
                        // Sparse deterministic canopy life: dusk/night fireflies & sunlit daytime pollen motes
                        if (((tx * 23 + ty * 41) & 31) == 5)
                        {
                            float forestMoteT = (_animTime * 0.35f + tx * 0.37f + ty * 0.29f) % 1.0f;
                            if ((_world?.NightFactor ?? 0f) > 0.35f)
                            {
                                float ffPulse = 0.5f + 0.5f * MathF.Sin(_animTime * 4.2f + tx * 1.7f + ty * 2.3f);
                                Vector2 fp = c + new Vector2(MathF.Sin(_animTime * 1.5f + tx) * 14f, -12f + MathF.Cos(_animTime * 1.9f + ty) * 9f);
                                VisualCraft.DrawSoftGlow(this, fp, 9f, new Color(0.86f, 1f, 0.34f, 0.34f * ffPulse));
                                DrawCircle(fp, 1.8f, new Color(0.96f, 1f, 0.68f, 0.82f * ffPulse));
                            }
                            else
                            {
                                bool isVolc = map.Preset is MapPreset.ObsidianCaldera or MapPreset.CalderaRing;
                                if (isVolc)
                                {
                                    Vector2 ap = c + new Vector2(-10f + forestMoteT * (20f + _currentWindGust * 14f), 6f - forestMoteT * 28f);
                                    DrawCircle(ap, 1.8f, new Color(1f, 0.54f, 0.16f, MathF.Sin(forestMoteT * MathF.PI) * 0.72f));
                                }
                                else
                                {
                                    Vector2 pp = c + new Vector2(-12f + forestMoteT * (22f + _currentWindGust * 12f), -10f - MathF.Sin(forestMoteT * MathF.PI) * 14f);
                                    DrawCircle(pp, 1.6f, new Color(1f, 0.96f, 0.72f, MathF.Sin(forestMoteT * MathF.PI) * 0.56f));
                                }
                            }
                        }
                        else if (((tx * 19 + ty * 37) & 63) == 11 && (_world?.NightFactor ?? 0f) < 0.55f)
                        {
                            float lt = (_animTime * 0.28f + tx * 0.19f + ty * 0.31f) % 1.0f;
                            Vector2 leafP = c + new Vector2(MathF.Sin(_animTime * 2.1f + tx + ty) * 9f + lt * (10f + _currentWindGust * 16f), -18f + lt * 34f);
                            Color leafC = ((tx + ty) & 1) == 0 ? new Color(0.76f, 0.58f, 0.22f, MathF.Sin(lt * MathF.PI) * 0.62f) : new Color(0.38f, 0.68f, 0.28f, MathF.Sin(lt * MathF.PI) * 0.56f);
                            DrawLine(leafP, leafP + new Vector2(3.2f, 1.4f), leafC, 1.6f);
                        }
                    }
                    else if (kind == TileKind.OreVein && hasOreTex)
                    {
                        VisualCraft.DrawDropShadow(this, c + new Vector2(3, 10), 30f, 14f, 0.52f);
                        float oreNf = _world != null ? _world.NightFactor : 0f;
                        float oreNightBoost = 1f + oreNf * 0.55f;
                        float shimmer = MathF.Min(0.56f, (0.20f + 0.12f * MathF.Sin(_animTime * 2.8f + tx * 1.9f + ty)) * oreNightBoost);
                        VisualCraft.DrawSoftGlow(this, c + new Vector2(0, -4), 34f + oreNf * 8f, new Color(1f, 0.84f, 0.30f, shimmer));
                        float glint = MathF.Sin(_animTime * 3.7f + tx * 4.3f + ty * 2.9f);
                        if (glint > 0.72f)
                        {
                            float ga = (glint - 0.72f) / 0.28f;
                            int hOre = (tx * 73 + ty * 37) & 7;
                            Vector2 gp = c + new Vector2(-8f + hOre * 2.2f, -10f + (hOre & 3) * 3.0f);
                            float gs = (map.GetResource(tx, ty) >= 240 ? 5.2f : 3.8f) * ga;
                            Color gc = new(1f, 0.96f, 0.68f, ga * 0.92f);
                            DrawLine(gp - new Vector2(gs, 0f), gp + new Vector2(gs, 0f), gc, 1.4f);
                            DrawLine(gp - new Vector2(0f, gs), gp + new Vector2(0f, gs), gc, 1.4f);
                            if (map.GetResource(tx, ty) >= 240 && ga > 0.12f)
                            {
                                Vector2 oreCrystalSpark = gp;
                                float d = MathF.Max(0.8f, 1.9f * ga);
                                DrawQuad(this, oreCrystalSpark + new Vector2(0, -d), oreCrystalSpark + new Vector2(d, 0),
                                    oreCrystalSpark + new Vector2(0, d), oreCrystalSpark + new Vector2(-d, 0), new Color(1f, 0.99f, 0.88f, ga * 0.96f));
                            }
                        }
                    }
                    else if (kind == TileKind.Water)
                    {
                        float shimmer = 0.5f + 0.5f * MathF.Sin(_animTime * 2.4f + tx * 1.1f + ty * 0.8f);
                        float drift = ((_animTime * 14f + tx * 9f + ty * 13f) % 28f) - 14f;
                        if (shimmer > 0.52f)
                        {
                            DrawLine(c + new Vector2(-10 + drift * 0.5f, -3), c + new Vector2(8 + drift * 0.5f, -3),
                                new Color(0.62f, 0.88f, 1.0f, 0.38f * (shimmer - 0.45f) * 1.8f), 2.0f);
                        }
                        if (shimmer > 0.80f)
                        {
                            float wAlpha = (shimmer - 0.80f) * 1.4f;
                            DrawLine(c + new Vector2(-12f + drift * 0.4f, 5f), c + new Vector2(10f + drift * 0.4f, 5f),
                                new Color(0.76f, 0.94f, 1.0f, 0.22f * wAlpha), 1.3f);
                        }
                        if (((tx * 13 + ty * 29) & 3) == 1)
                        {
                            float curPhase = (_animTime * 0.65f + tx * 0.41f + ty * 0.27f) % 1.0f;
                            float curAlpha = MathF.Sin(curPhase * MathF.PI) * 0.16f;
                            float curX = -14f + curPhase * 28f;
                            DrawLine(c + new Vector2(curX - 6f, -3f), c + new Vector2(curX + 6f, -1f),
                                new Color(0.72f, 0.92f, 1.0f, curAlpha), 1.1f);
                        }
                        // Occasional silver leaping fish splash ripple on deterministic open water tiles
                        if (((tx * 31 + ty * 17) & 31) == 7)
                        {
                            float fishT = (_animTime * 0.55f + (tx * 0.37f + ty * 0.23f)) % 5.5f;
                            if (fishT < 0.75f)
                            {
                                float ft = fishT / 0.75f;
                                float arcY = -MathF.Sin(ft * MathF.PI) * 7f;
                                DrawArc(c + new Vector2(0f, 2f), 3f + ft * 12f, 0, Mathf.Tau, 12, new Color(0.86f, 0.96f, 1.0f, (1f - ft) * 0.45f), 1.2f);
                                if (ft < 0.85f)
                                    DrawCircle(c + new Vector2((ft - 0.5f) * 10f, arcY), 1.9f, new Color(0.86f, 0.93f, 0.98f, (1f - ft) * 0.88f));
                            }
                        }
                        // Wet stepping stones & shallow foam where Dirt fords meet Water
                        if (map.GetTile(tx - 1, ty) == TileKind.Dirt || map.GetTile(tx + 1, ty) == TileKind.Dirt
                            || map.GetTile(tx, ty - 1) == TileKind.Dirt || map.GetTile(tx, ty + 1) == TileKind.Dirt)
                        {
                            DrawCircle(c + new Vector2(-8f, -4f), 3.6f, new Color(0.54f, 0.52f, 0.46f, 0.55f));
                            DrawCircle(c + new Vector2(7f, 5f), 3.0f, new Color(0.50f, 0.48f, 0.42f, 0.52f));
                        }
                        // Animated shoreline lapping wave foam along North/South land edges
                        bool landN = map.GetTile(tx, ty - 1) is TileKind.Grass or TileKind.Dirt or TileKind.Forest;
                        bool landS = map.GetTile(tx, ty + 1) is TileKind.Grass or TileKind.Dirt or TileKind.Forest;
                        bool landW = map.GetTile(tx - 1, ty) is TileKind.Grass or TileKind.Dirt or TileKind.Forest;
                        bool landE = map.GetTile(tx + 1, ty) is TileKind.Grass or TileKind.Dirt or TileKind.Forest;
                        if (landN || landS || landW || landE)
                        {
                            float shoreWave = MathF.Sin(_animTime * 2.2f + tx * 0.9f + ty * 0.7f);
                            float foamAlpha = 0.16f + 0.12f * (0.5f + 0.5f * shoreWave);
                            var foamCol = new Color(0.84f, 0.96f, 1.0f, foamAlpha);
                            var foamSoft = new Color(0.76f, 0.93f, 1.0f, foamAlpha * 0.52f);
                            int sh = ((tx * 29 + ty * 13) & 0x7FFFFFFF);
                            if (landN)
                            {
                                float fy = c.Y - ts * 0.20f + shoreWave * 1.8f;
                                DrawCircle(new Vector2(c.X - 9f + (sh % 5), fy), 2.5f, foamSoft);
                                DrawCircle(new Vector2(c.X + 2f - ((sh >> 2) % 4), fy - 1.2f), 1.8f, foamCol);
                                DrawCircle(new Vector2(c.X + 10f - (sh % 4), fy + 0.8f), 2.1f, foamSoft);
                            }
                            if (landS)
                            {
                                float fy = c.Y + ts * 0.20f - shoreWave * 1.8f;
                                DrawCircle(new Vector2(c.X - 10f + (sh % 4), fy), 2.3f, foamSoft);
                                DrawCircle(new Vector2(c.X + 1f + ((sh >> 1) % 4), fy + 1.0f), 1.7f, foamCol);
                                DrawCircle(new Vector2(c.X + 9f - ((sh >> 2) % 4), fy - 0.6f), 2.1f, foamSoft);
                            }
                            if (landW)
                            {
                                float shoreWaveWE = c.X - ts * 0.20f + shoreWave * 1.8f;
                                DrawCircle(new Vector2(shoreWaveWE, c.Y - 9f + (sh % 5)), 2.4f, foamSoft);
                                DrawCircle(new Vector2(shoreWaveWE - 1.0f, c.Y + 1f - ((sh >> 2) % 4)), 1.7f, foamCol);
                                DrawCircle(new Vector2(shoreWaveWE + 0.8f, c.Y + 9f - (sh % 4)), 2.0f, foamSoft);
                            }
                            if (landE)
                            {
                                float shoreWaveE = c.X + ts * 0.20f - shoreWave * 1.8f;
                                DrawCircle(new Vector2(shoreWaveE, c.Y - 8f + ((sh >> 1) % 5)), 2.3f, foamSoft);
                                DrawCircle(new Vector2(shoreWaveE + 1.0f, c.Y + 2f - (sh % 4)), 1.7f, foamCol);
                                DrawCircle(new Vector2(shoreWaveE - 0.6f, c.Y + 10f - ((sh >> 2) % 4)), 2.0f, foamSoft);
                            }
                            if (map.Preset is not (MapPreset.ObsidianCaldera or MapPreset.CalderaRing) && (sh % 5) == 0)
                            {
                                float reedSway = MathF.Sin(_animTime * (2.6f + _currentWindGust * 1.8f) + tx * 1.3f + ty * 0.9f) * (2.4f + _currentWindGust * 2.2f);
                                Vector2 rBase = c + new Vector2(landW ? -ts * 0.34f : (landE ? ts * 0.34f : ((sh % 13) - 6f)),
                                    landN ? -ts * 0.32f : (landS ? ts * 0.32f : (((sh >> 2) % 13) - 6f)));
                                Color reedCol = new(0.24f, 0.46f, 0.22f, 0.82f);
                                Color cattailCol = new(0.36f, 0.22f, 0.12f, 0.88f);
                                DrawLine(rBase + new Vector2(-3f, 2f), rBase + new Vector2(-4.5f + reedSway, -9f), reedCol, 1.4f);
                                DrawLine(rBase, rBase + new Vector2(reedSway * 1.15f, -12f), reedCol, 1.5f);
                                DrawLine(rBase + new Vector2(3.2f, 2f), rBase + new Vector2(4.5f + reedSway * 0.9f, -8.5f), reedCol, 1.3f);
                                DrawLine(rBase + new Vector2(reedSway * 0.85f, -8.5f), rBase + new Vector2(reedSway * 1.10f, -11.8f), cattailCol, 3.0f);
                            }
                        }
                    }
                    else if (kind == TileKind.Bridge)
                    {
                        bool stoneCauseway = map.Preset is MapPreset.ShatteredArchipelago or MapPreset.TwinContinents or MapPreset.CalderaRing or MapPreset.SunkenCitadel;
                        bool wN = map.GetTile(tx, ty - 1) is TileKind.Water or TileKind.Lava;
                        bool wS = map.GetTile(tx, ty + 1) is TileKind.Water or TileKind.Lava;
                        bool wW = map.GetTile(tx - 1, ty) is TileKind.Water or TileKind.Lava;
                        bool wE = map.GetTile(tx + 1, ty) is TileKind.Water or TileKind.Lava;
                        if (stoneCauseway)
                        {
                            // Monumental carved stone causeway masonry with 4-tone weathered ashlar, moss flecks & balustrade posts
                            bool volcanicStone = map.Preset == MapPreset.CalderaRing;
                            int ch = ((tx * 19 + ty * 37) & 0x7FFFFFFF);
                            Color[] stonePalette = volcanicStone ? _volcanicStonePalette : _ashlarStonePalette;
                            Color mortarCol = new Color(0.11f, 0.10f, 0.09f, 0.54f);
                            Color bevelHi = volcanicStone ? new Color(0.62f, 0.50f, 0.42f, 0.22f) : new Color(0.95f, 0.92f, 0.82f, 0.20f);
                            Color railTop = volcanicStone ? new Color(0.48f, 0.39f, 0.33f) : new Color(0.54f, 0.52f, 0.47f);
                            Color postTop = volcanicStone ? new Color(0.56f, 0.46f, 0.39f) : new Color(0.63f, 0.61f, 0.55f);
                            if (wS) VisualCraft.DrawDropShadow(this, c + new Vector2(0, ts * 0.56f), ts * 0.60f, 9f, 0.48f);
                            Rect2 br = new(tx * ts - 1f, ty * ts - 1f, ts + 2f, ts + 2f);
                            DrawRect(br, stonePalette[ch & 3]);
                            // Staggered inner flagstone shade variations for richer hand-painted masonry texture
                            float midY = ty * ts + ts * 0.5f;
                            float midX = tx * ts + ts * 0.5f;
                            DrawRect(new Rect2(tx * ts + 1f, ty * ts + 1f, ts * 0.5f - 2f, ts * 0.5f - 2f), stonePalette[(ch + 1) & 3]);
                            DrawRect(new Rect2(tx * ts + ts * 0.25f + 1f, midY + 1f, ts * 0.5f - 2f, ts * 0.5f - 2f), stonePalette[(ch + 2) & 3]);
                            // Ashlar flagstone mortar grid seams
                            DrawLine(new Vector2(tx * ts, midY), new Vector2((tx + 1) * ts, midY), mortarCol, 1.5f);
                            DrawLine(new Vector2(midX, ty * ts), new Vector2(midX, midY), mortarCol, 1.5f);
                            DrawLine(new Vector2(tx * ts + ts * 0.25f, midY), new Vector2(tx * ts + ts * 0.25f, (ty + 1) * ts), mortarCol, 1.4f);
                            DrawLine(new Vector2(tx * ts + ts * 0.75f, midY), new Vector2(tx * ts + ts * 0.75f, (ty + 1) * ts), mortarCol, 1.4f);
                            // Crisp bevel highlights on upper course edges + subtle inner shadow along lower course
                            DrawLine(new Vector2(tx * ts + 2f, ty * ts + 2f), new Vector2((tx + 1) * ts - 2f, ty * ts + 2f), bevelHi, 1.3f);
                            DrawLine(new Vector2(tx * ts + 2f, midY + 2f), new Vector2((tx + 1) * ts - 2f, midY + 2f), bevelHi, 1.1f);
                            DrawLine(new Vector2(tx * ts + 2f, (ty + 1) * ts - 2f), new Vector2((tx + 1) * ts - 2f, (ty + 1) * ts - 2f), new Color(0.10f, 0.09f, 0.08f, 0.28f), 1.3f);
                            // Deterministic weathered cracks & coastal moss flecks so flagstones look hand-painted
                            if (ch % 4 == 0)
                                DrawLine(new Vector2(tx * ts + 8f + (ch % 10), ty * ts + 6f), new Vector2(tx * ts + 19f + (ch % 8), ty * ts + 24f), new Color(0.14f, 0.13f, 0.11f, 0.42f), 1.2f);
                            if (ch % 7 == 2)
                                DrawLine(new Vector2(tx * ts + 28f, midY + 4f), new Vector2(tx * ts + 39f, (ty + 1) * ts - 6f), new Color(0.14f, 0.13f, 0.11f, 0.36f), 1.0f);
                            if (!volcanicStone && (ch % 3 == 1))
                                DrawCircle(new Vector2(tx * ts + 6f + (ch % 30), ty * ts + 8f + ((ch >> 3) % 28)), 3.6f, new Color(0.22f, 0.38f, 0.21f, 0.32f));
                            if (!volcanicStone && (ch % 5 == 3))
                                DrawCircle(new Vector2(tx * ts + 12f + ((ch >> 2) % 22), midY + 5f + (ch % 12)), 2.5f, new Color(0.26f, 0.44f, 0.24f, 0.26f));
                            // Raised stone parapets & carved balustrade posts every 2nd tile along Water/Lava edges
                            if (wN)
                            {
                                DrawRect(new Rect2(tx * ts, ty * ts, ts, 5f), railTop);
                                DrawLine(new Vector2(tx * ts, ty * ts + 5f), new Vector2((tx + 1) * ts, ty * ts + 5f), mortarCol, 1.5f);
                                if (((tx + ty) & 1) == 0)
                                {
                                    DrawRect(new Rect2(midX - 4f, ty * ts - 2f, 8f, 8f), mortarCol);
                                    DrawRect(new Rect2(midX - 3f, ty * ts - 1f, 6f, 6f), postTop);
                                }
                            }
                            if (wS)
                            {
                                DrawRect(new Rect2(tx * ts, (ty + 1) * ts - 5f, ts, 5f), railTop);
                                DrawLine(new Vector2(tx * ts, (ty + 1) * ts - 5f), new Vector2((tx + 1) * ts, (ty + 1) * ts - 5f), mortarCol, 1.5f);
                                if (((tx + ty) & 1) == 0)
                                {
                                    DrawRect(new Rect2(midX - 4f, (ty + 1) * ts - 6f, 8f, 8f), mortarCol);
                                    DrawRect(new Rect2(midX - 3f, (ty + 1) * ts - 5f, 6f, 6f), postTop);
                                }
                            }
                            if (wW)
                            {
                                DrawRect(new Rect2(tx * ts - 4f, ty * ts, 4f, ts), new Color(0.05f, 0.09f, 0.14f, 0.28f));
                                DrawRect(new Rect2(tx * ts, ty * ts, 5f, ts), railTop);
                                DrawLine(new Vector2(tx * ts + 5f, ty * ts), new Vector2(tx * ts + 5f, (ty + 1) * ts), mortarCol, 1.5f);
                                if (((tx + ty) & 1) == 0)
                                {
                                    DrawRect(new Rect2(tx * ts - 2f, midY - 4f, 8f, 8f), mortarCol);
                                    DrawRect(new Rect2(tx * ts - 1f, midY - 3f, 6f, 6f), postTop);
                                }
                            }
                            if (wE)
                            {
                                DrawRect(new Rect2((tx + 1) * ts, ty * ts, 4f, ts), new Color(0.05f, 0.09f, 0.14f, 0.28f));
                                DrawRect(new Rect2((tx + 1) * ts - 5f, ty * ts, 5f, ts), railTop);
                                DrawLine(new Vector2((tx + 1) * ts - 5f, ty * ts), new Vector2((tx + 1) * ts - 5f, (ty + 1) * ts), mortarCol, 1.5f);
                                if (((tx + ty) & 1) == 0)
                                {
                                    DrawRect(new Rect2((tx + 1) * ts - 6f, midY - 4f, 8f, 8f), mortarCol);
                                    DrawRect(new Rect2((tx + 1) * ts - 5f, midY - 3f, 6f, 6f), postTop);
                                }
                            }
                            if (_world != null && _world.NightFactor > 0.15f && ((tx + ty) & 3) == 0 && (wN || wS || wW || wE))
                            {
                                float bNf = _world.NightFactor;
                                float bFlick = 0.78f + 0.22f * MathF.Sin(_animTime * 8.5f + tx * 2.1f + ty * 1.7f);
                                Vector2 lpPost = wN ? new Vector2(midX, ty * ts + 2f)
                                    : (wS ? new Vector2(midX, (ty + 1) * ts - 2f)
                                    : (wW ? new Vector2(tx * ts + 2f, midY) : new Vector2((tx + 1) * ts - 2f, midY)));
                                Color brazierGlow = volcanicStone ? new Color(1f, 0.42f, 0.12f, 0.34f * bNf * bFlick) : new Color(1f, 0.72f, 0.24f, 0.36f * bNf * bFlick);
                                VisualCraft.DrawSoftGlow(this, lpPost, 20f * bFlick, brazierGlow);
                                DrawCircle(lpPost, 2.2f, new Color(1f, 0.94f, 0.62f, 0.90f * bNf * bFlick));
                            }
                            // Gentle animated shoreline lap foam hugging water-facing stone causeway edges
                            if (!volcanicStone && (wN || wS || wW || wE))
                            {
                                float lap = 0.5f + 0.5f * MathF.Sin(_animTime * 2.4f + tx * 0.9f + ty * 0.7f);
                                Color lapCol = new(0.80f, 0.92f, 0.98f, 0.14f + lap * 0.16f);
                                float lapOff = 1.5f + lap * 2.4f;
                                if (wN && map.GetTile(tx, ty - 1) == TileKind.Water)
                                    DrawLine(new Vector2(tx * ts + 4f, ty * ts - lapOff), new Vector2((tx + 1) * ts - 4f, ty * ts - lapOff), lapCol, 1.6f);
                                if (wS && map.GetTile(tx, ty + 1) == TileKind.Water)
                                    DrawLine(new Vector2(tx * ts + 4f, (ty + 1) * ts + lapOff), new Vector2((tx + 1) * ts - 4f, (ty + 1) * ts + lapOff), lapCol, 1.6f);
                                if (wW && map.GetTile(tx - 1, ty) == TileKind.Water)
                                    DrawLine(new Vector2(tx * ts - lapOff, ty * ts + 4f), new Vector2(tx * ts - lapOff, (ty + 1) * ts - 4f), lapCol, 1.6f);
                                if (wE && map.GetTile(tx + 1, ty) == TileKind.Water)
                                    DrawLine(new Vector2((tx + 1) * ts + lapOff, ty * ts + 4f), new Vector2((tx + 1) * ts + lapOff, (ty + 1) * ts - 4f), lapCol, 1.6f);
                            }
                            // Organic weathered abutment tufts where stone causeway meets dirt/grass roads
                            bool landAbutN = !wN && map.GetTile(tx, ty - 1) != TileKind.Bridge;
                            bool landAbutS = !wS && map.GetTile(tx, ty + 1) != TileKind.Bridge;
                            bool landAbutW = !wW && map.GetTile(tx - 1, ty) != TileKind.Bridge;
                            bool landAbutE = !wE && map.GetTile(tx + 1, ty) != TileKind.Bridge;
                            Color abutEarth = volcanicStone ? new Color(0.24f, 0.20f, 0.19f, 0.54f) : new Color(0.30f, 0.28f, 0.21f, 0.50f);
                            Color abutMoss = volcanicStone ? new Color(0.34f, 0.26f, 0.22f, 0.44f) : new Color(0.24f, 0.36f, 0.20f, 0.42f);
                            if (landAbutN)
                            {
                                DrawRect(new Rect2(tx * ts, ty * ts - 1f, ts, 4f), abutEarth);
                                for (int ai = 0; ai < 3; ai++)
                                    DrawCircle(new Vector2(tx * ts + 8f + ai * 15f + ((ch + ai) % 5), ty * ts + 1.5f), 4.2f + (ai & 1) * 1.4f, (ai & 1) == 0 ? abutEarth : abutMoss);
                            }
                            if (landAbutS)
                            {
                                DrawRect(new Rect2(tx * ts, (ty + 1) * ts - 3f, ts, 4f), abutEarth);
                                for (int ai = 0; ai < 3; ai++)
                                    DrawCircle(new Vector2(tx * ts + 7f + ai * 15f + ((ch + ai * 3) % 5), (ty + 1) * ts - 1.5f), 4.2f + (ai & 1) * 1.4f, (ai & 1) == 0 ? abutEarth : abutMoss);
                            }
                            if (landAbutW)
                            {
                                DrawRect(new Rect2(tx * ts - 1f, ty * ts, 4f, ts), abutEarth);
                                for (int ai = 0; ai < 3; ai++)
                                    DrawCircle(new Vector2(tx * ts + 1.5f, ty * ts + 8f + ai * 15f + ((ch + ai) % 5)), 4.0f + (ai & 1) * 1.3f, (ai & 1) == 0 ? abutEarth : abutMoss);
                            }
                            if (landAbutE)
                            {
                                DrawRect(new Rect2((tx + 1) * ts - 3f, ty * ts, 4f, ts), abutEarth);
                                for (int ai = 0; ai < 3; ai++)
                                    DrawCircle(new Vector2((tx + 1) * ts - 1.5f, ty * ts + 7f + ai * 15f + ((ch + ai * 3) % 5)), 4.0f + (ai & 1) * 1.3f, (ai & 1) == 0 ? abutEarth : abutMoss);
                            }
                        }
                        else
                        {
                        VisualCraft.DrawDropShadow(this, c + new Vector2(0, 10f), ts * 0.62f, ts * 0.45f, 0.40f);
                        Rect2 br = new(tx * ts - 1f, ty * ts - 1f, ts + 2f, ts + 2f);
                        DrawRect(br, new Color(0.32f, 0.22f, 0.13f));
                        bool hazardNS = wN || wS;
                        bool hazardEW = wW || wE;
                        bool ewBridge = hazardNS && !hazardEW;
                        if (ewBridge)
                        {
                            for (int p = 0; p < 5; p++)
                            {
                                float px = tx * ts + p * (ts * 0.20f) + 2f;
                                Color plankCol = (p % 2 == 0) ? new Color(0.56f, 0.41f, 0.24f) : new Color(0.49f, 0.35f, 0.20f);
                                DrawRect(new Rect2(px, ty * ts + 3f, ts * 0.14f, ts - 6f), plankCol);
                                DrawLine(new Vector2(px + ts * 0.14f, ty * ts + 3f), new Vector2(px + ts * 0.14f, (ty + 1) * ts - 3f), new Color(0.18f, 0.11f, 0.06f, 0.72f), 1.2f);
                            }
                            if (map.GetTile(tx, ty - 1) != TileKind.Bridge)
                            {
                                DrawRect(new Rect2(tx * ts, ty * ts, ts, 5f), new Color(0.48f, 0.44f, 0.38f));
                                DrawLine(new Vector2(tx * ts, ty * ts + 3f), new Vector2((tx + 1) * ts, ty * ts + 3f), new Color(0.76f, 0.60f, 0.36f), 2.8f);
                                DrawCircle(new Vector2(tx * ts + 6f, ty * ts + 3f), 3.6f, new Color(0.62f, 0.56f, 0.46f));
                                DrawCircle(new Vector2((tx + 1) * ts - 6f, ty * ts + 3f), 3.6f, new Color(0.62f, 0.56f, 0.46f));
                            }
                            if (map.GetTile(tx, ty + 1) != TileKind.Bridge)
                            {
                                DrawRect(new Rect2(tx * ts, (ty + 1) * ts - 5f, ts, 5f), new Color(0.48f, 0.44f, 0.38f));
                                DrawLine(new Vector2(tx * ts, (ty + 1) * ts - 3f), new Vector2((tx + 1) * ts, (ty + 1) * ts - 3f), new Color(0.76f, 0.60f, 0.36f), 2.8f);
                                DrawCircle(new Vector2(tx * ts + 6f, (ty + 1) * ts - 3f), 3.6f, new Color(0.62f, 0.56f, 0.46f));
                                DrawCircle(new Vector2((tx + 1) * ts - 6f, (ty + 1) * ts - 3f), 3.6f, new Color(0.62f, 0.56f, 0.46f));
                            }
                        }
                        else
                        {
                            for (int p = 0; p < 5; p++)
                            {
                                float py = ty * ts + p * (ts * 0.20f) + 2f;
                                Color plankCol = (p % 2 == 0) ? new Color(0.56f, 0.41f, 0.24f) : new Color(0.49f, 0.35f, 0.20f);
                                DrawRect(new Rect2(tx * ts + 3f, py, ts - 6f, ts * 0.14f), plankCol);
                                DrawLine(new Vector2(tx * ts + 3f, py + ts * 0.14f), new Vector2((tx + 1) * ts - 3f, py + ts * 0.14f), new Color(0.18f, 0.11f, 0.06f, 0.72f), 1.2f);
                            }
                            if (map.GetTile(tx - 1, ty) != TileKind.Bridge)
                            {
                                DrawRect(new Rect2(tx * ts, ty * ts, 5f, ts), new Color(0.48f, 0.44f, 0.38f));
                                DrawLine(new Vector2(tx * ts + 3f, ty * ts), new Vector2(tx * ts + 3f, (ty + 1) * ts), new Color(0.76f, 0.60f, 0.36f), 2.8f);
                                DrawCircle(new Vector2(tx * ts + 3f, ty * ts + 6f), 3.6f, new Color(0.62f, 0.56f, 0.46f));
                                DrawCircle(new Vector2(tx * ts + 3f, (ty + 1) * ts - 6f), 3.6f, new Color(0.62f, 0.56f, 0.46f));
                            }
                            if (map.GetTile(tx + 1, ty) != TileKind.Bridge)
                            {
                                DrawRect(new Rect2((tx + 1) * ts - 5f, ty * ts, 5f, ts), new Color(0.48f, 0.44f, 0.38f));
                                DrawLine(new Vector2((tx + 1) * ts - 3f, ty * ts), new Vector2((tx + 1) * ts - 3f, (ty + 1) * ts), new Color(0.76f, 0.60f, 0.36f), 2.8f);
                                DrawCircle(new Vector2((tx + 1) * ts - 3f, ty * ts + 6f), 3.6f, new Color(0.62f, 0.56f, 0.46f));
                                DrawCircle(new Vector2((tx + 1) * ts - 3f, (ty + 1) * ts - 6f), 3.6f, new Color(0.62f, 0.56f, 0.46f));
                            }
                        }
                        // Earthen bank-abutment ramps where wooden bridges meet land roads
                        bool wLandAbutN = !wN && map.GetTile(tx, ty - 1) != TileKind.Bridge;
                        bool wLandAbutS = !wS && map.GetTile(tx, ty + 1) != TileKind.Bridge;
                        bool wLandAbutW = !wW && map.GetTile(tx - 1, ty) != TileKind.Bridge;
                        bool wLandAbutE = !wE && map.GetTile(tx + 1, ty) != TileKind.Bridge;
                        Color wAbutCol = new(0.28f, 0.22f, 0.14f, 0.56f);
                        Color wStakeCol = new(0.46f, 0.34f, 0.20f, 0.82f);
                        if (wLandAbutN)
                        {
                            DrawRect(new Rect2(tx * ts + 2f, ty * ts - 1f, ts - 4f, 4f), wAbutCol);
                            DrawCircle(new Vector2(tx * ts + 7f, ty * ts + 1f), 2.8f, wStakeCol);
                            DrawCircle(new Vector2((tx + 1) * ts - 7f, ty * ts + 1f), 2.8f, wStakeCol);
                        }
                        if (wLandAbutS)
                        {
                            DrawRect(new Rect2(tx * ts + 2f, (ty + 1) * ts - 3f, ts - 4f, 4f), wAbutCol);
                            DrawCircle(new Vector2(tx * ts + 7f, (ty + 1) * ts - 1f), 2.8f, wStakeCol);
                            DrawCircle(new Vector2((tx + 1) * ts - 7f, (ty + 1) * ts - 1f), 2.8f, wStakeCol);
                        }
                        if (wLandAbutW)
                        {
                            DrawRect(new Rect2(tx * ts - 1f, ty * ts + 2f, 4f, ts - 4f), wAbutCol);
                            DrawCircle(new Vector2(tx * ts + 1f, ty * ts + 7f), 2.8f, wStakeCol);
                            DrawCircle(new Vector2(tx * ts + 1f, (ty + 1) * ts - 7f), 2.8f, wStakeCol);
                        }
                        if (wLandAbutE)
                        {
                            DrawRect(new Rect2((tx + 1) * ts - 3f, ty * ts + 2f, 4f, ts - 4f), wAbutCol);
                            DrawCircle(new Vector2((tx + 1) * ts - 1f, ty * ts + 7f), 2.8f, wStakeCol);
                            DrawCircle(new Vector2((tx + 1) * ts - 1f, (ty + 1) * ts - 7f), 2.8f, wStakeCol);
                        }
                        }
                    }
                    else if (kind == TileKind.Cliff)
                    {
                        // Soft grounded ambient shadow beneath the sculpted cliff crags (no hard rectangles!)
                        bool edgeSouth = map.GetTile(tx, ty + 1) != TileKind.Cliff;
                        VisualCraft.DrawDropShadow(this, c + new Vector2(2f, edgeSouth ? 16f : 6f), edgeSouth ? 34f : 28f, edgeSouth ? 16f : 14f, edgeSouth ? 0.54f : 0.30f);
                    }
                    else if (kind == TileKind.Lava)
                    {
                        if (_terrainSprite == null || !_terrainSprite.Visible)
                        {
                            Rect2 lr = new(tx * ts - 1f, ty * ts - 1f, ts + 2f, ts + 2f);
                            if (lavaTex != null)
                                DrawTextureRectRegion(lavaTex, lr, new Rect2((tx * 64) % Math.Max(64, lavaTex.GetWidth() - 64), (ty * 64) % Math.Max(64, lavaTex.GetHeight() - 64), 64, 64));
                            else
                                DrawRect(lr, new Color(0.84f, 0.24f, 0.05f));
                        }
                        if ((tx & 1) == 0 && (ty & 1) == 0)
                        {
                            float lpulse = 0.22f + 0.14f * MathF.Sin(_animTime * 2.8f + tx * 1.3f + ty * 0.9f);
                            VisualCraft.DrawSoftGlow(this, c, 54f, new Color(1f, 0.46f, 0.10f, lpulse));
                        }
                        // Swelling & popping molten magma bubbles on deterministic open Lava tiles
                        if (((tx * 19 + ty * 29) & 15) == 3)
                        {
                            float lavaBubT = (_animTime * 0.65f + (tx * 0.43f + ty * 0.31f)) % 2.4f;
                            if (lavaBubT < 1.1f)
                            {
                                float bt = lavaBubT / 1.1f;
                                if (bt < 0.72f)
                                {
                                    float st = bt / 0.72f;
                                    float br = 2.0f + st * 4.5f;
                                    DrawCircle(c + new Vector2(2f, 1f), br, new Color(1f, 0.54f + st * 0.32f, 0.14f, 0.85f));
                                    DrawCircle(c + new Vector2(0.8f, -0.4f), br * 0.42f, new Color(1f, 0.94f, 0.52f, 0.90f));
                                }
                                else
                                {
                                    float pt = (bt - 0.72f) / 0.28f;
                                    DrawArc(c + new Vector2(2f, 1f), 4.5f + pt * 8.5f, 0, Mathf.Tau, 12, new Color(1f, 0.72f, 0.22f, (1f - pt) * 0.78f), 1.6f);
                                    DrawCircle(c + new Vector2(2f + (pt - 0.3f) * 6f, -2f - pt * 12f), 2.0f * (1f - pt * 0.4f), new Color(1f, 0.88f, 0.34f, 1f - pt));
                                }
                            }
                        }
                        bool shoreN = map.GetTile(tx, ty - 1) is TileKind.Grass or TileKind.Dirt or TileKind.Stone or TileKind.Cliff;
                        bool shoreS = map.GetTile(tx, ty + 1) is TileKind.Grass or TileKind.Dirt or TileKind.Stone or TileKind.Cliff;
                        bool shoreW = map.GetTile(tx - 1, ty) is TileKind.Grass or TileKind.Dirt or TileKind.Stone or TileKind.Cliff;
                        bool shoreE = map.GetTile(tx + 1, ty) is TileKind.Grass or TileKind.Dirt or TileKind.Stone or TileKind.Cliff;
                        if (shoreN || shoreS || shoreW || shoreE)
                        {
                            float crustPulse = 0.55f + 0.45f * MathF.Sin(_animTime * 3.1f + tx * 0.8f + ty * 1.1f);
                            Color lavaCrustEdge = new(1.0f, 0.56f, 0.14f, 0.24f + crustPulse * 0.20f);
                            Color lavaCrustSoft = new(0.96f, 0.36f, 0.08f, (0.24f + crustPulse * 0.20f) * 0.55f);
                            int lh = ((tx * 23 + ty * 19) & 0x7FFFFFFF);
                            if (shoreN)
                            {
                                float ly = c.Y - ts * 0.22f;
                                DrawCircle(new Vector2(c.X - 10f + (lh % 5), ly), 2.8f, lavaCrustSoft);
                                DrawCircle(new Vector2(c.X + 1f - ((lh >> 2) % 4), ly - 1.0f), 2.0f, lavaCrustEdge);
                                DrawCircle(new Vector2(c.X + 10f - (lh % 4), ly + 0.6f), 2.4f, lavaCrustSoft);
                            }
                            if (shoreS)
                            {
                                float ly = c.Y + ts * 0.22f;
                                DrawCircle(new Vector2(c.X - 9f + (lh % 4), ly), 2.6f, lavaCrustSoft);
                                DrawCircle(new Vector2(c.X + 2f + ((lh >> 1) % 4), ly + 1.0f), 2.0f, lavaCrustEdge);
                                DrawCircle(new Vector2(c.X + 9f - ((lh >> 2) % 4), ly - 0.8f), 2.3f, lavaCrustSoft);
                            }
                            if (shoreW)
                            {
                                float lx = c.X - ts * 0.22f;
                                DrawCircle(new Vector2(lx, c.Y - 9f + (lh % 5)), 2.6f, lavaCrustSoft);
                                DrawCircle(new Vector2(lx - 1.0f, c.Y + 1f - ((lh >> 2) % 4)), 2.0f, lavaCrustEdge);
                                DrawCircle(new Vector2(lx + 0.8f, c.Y + 9f - (lh % 4)), 2.3f, lavaCrustSoft);
                            }
                            if (shoreE)
                            {
                                float lx = c.X + ts * 0.22f;
                                DrawCircle(new Vector2(lx, c.Y - 8f + ((lh >> 1) % 5)), 2.6f, lavaCrustSoft);
                                DrawCircle(new Vector2(lx + 1.0f, c.Y + 2f - (lh % 4)), 2.0f, lavaCrustEdge);
                                DrawCircle(new Vector2(lx - 0.6f, c.Y + 10f - ((lh >> 2) % 4)), 2.3f, lavaCrustSoft);
                            }
                        }
                        if (((tx * 37 + ty * 13) & 15) == 9)
                        {
                            float et = (_animTime * 0.52f + tx * 0.27f + ty * 0.41f) % 1.0f;
                            Vector2 lavaEmberPos = c + new Vector2(MathF.Sin(_animTime * 2.8f + tx + ty) * 7f + et * (_currentWindGust * 14f), 6f - et * 30f);
                            DrawCircle(lavaEmberPos, 1.9f * (1f - et * 0.45f), new Color(1f, 0.78f - et * 0.30f, 0.18f, MathF.Sin(et * MathF.PI) * 0.88f));
                        }
                    }
                }

            // Ground contact shadows for iconic background landmarks + pulsing beacon on Starwarden Obelisk
            for (int li = 0; li < map.Landmarks.Count; li++)
            {
                var lm = map.Landmarks[li];
                Vector2 lp = new(lm.Position.X, lm.Position.Y);
                if (lp.X < minTx * ts - 140f || lp.X > maxTx * ts + 140f || lp.Y < minTy * ts - 140f || lp.Y > maxTy * ts + 140f) continue;
                VisualCraft.DrawDropShadow(this, lp + new Vector2(4, 18), lm.Kind == LandmarkKind.RuinedCastle ? 68f : 50f, 26f, 0.50f);
                if (lm.Kind == LandmarkKind.StarwardenObelisk)
                {
                    float op = 0.5f + 0.5f * MathF.Sin(_animTime * 3.1f + li);
                    // Subtle ambient crystal shimmer only (no ground ring so decorative obelisk never impersonates a Relay!)
                    VisualCraft.DrawSoftGlow(this, lp + new Vector2(0, -18), 42f + op * 10f, new Color(0.28f, 0.90f, 1.0f, 0.18f + op * 0.10f));
                    Vector2 obeliskSpireTop = lp + new Vector2(0f, -52f - op * 6f);
                    DrawLine(lp + new Vector2(0f, -22f), obeliskSpireTop, new Color(0.32f, 0.92f, 1.0f, 0.14f + op * 0.12f), 6.0f);
                    float og = 3.2f + op * 2.4f;
                    Color ogCol = new(0.84f, 0.99f, 1.0f, 0.55f + op * 0.35f);
                    DrawLine(obeliskSpireTop - new Vector2(og, 0f), obeliskSpireTop + new Vector2(og, 0f), ogCol, 1.3f);
                    DrawLine(obeliskSpireTop - new Vector2(0f, og), obeliskSpireTop + new Vector2(0f, og), ogCol, 1.3f);
                    // Orbiting celestial cyan rune motes spiraling gently upward around the crystal
                    for (int om = 0; om < 2; om++)
                    {
                        float ot = (_animTime * 0.36f + om * 0.5f + li * 0.21f) % 1.0f;
                        float ang = _animTime * 1.9f + om * MathF.PI + li;
                        Vector2 mp = lp + new Vector2(MathF.Cos(ang) * 16f, -12f - ot * 42f + MathF.Sin(ang) * 5f);
                        DrawCircle(mp, 2.2f, new Color(0.56f, 0.96f, 1.0f, MathF.Sin(ot * MathF.PI) * 0.72f));
                    }
                }
                else if (lm.Kind == LandmarkKind.Watermill)
                {
                    // Gentle spinning wheel spokes & churning stream foam beneath the watermill
                    Vector2 wheelPos = lp + new Vector2(22f, 2f);
                    float ang = _animTime * 1.45f + li;
                    for (int s = 0; s < 4; s++)
                    {
                        float a = ang + s * (MathF.PI * 0.25f);
                        Vector2 d = new Vector2(MathF.Cos(a), MathF.Sin(a)) * 13f;
                        DrawLine(wheelPos - d, wheelPos + d, new Color(0.36f, 0.24f, 0.14f, 0.72f), 2.2f);
                    }
                    float splash = 0.5f + 0.5f * MathF.Sin(_animTime * 6.0f + li);
                    DrawLine(wheelPos + new Vector2(-10f, 14f), wheelPos + new Vector2(12f, 14f), new Color(0.84f, 0.95f, 1.0f, 0.34f + splash * 0.24f), 2.6f);
                    // Foaming white-aqua splash droplets arcing off the bottom of the waterwheel
                    for (int sd = 0; sd < 3; sd++)
                    {
                        float st = (_animTime * 1.25f + sd * 0.33f + li * 0.17f) % 1.0f;
                        Vector2 dp = wheelPos + new Vector2((sd - 1) * 7f + st * (sd == 0 ? -8f : 10f), 12f - MathF.Sin(st * MathF.PI) * 9f + st * 4f);
                        DrawCircle(dp, 1.9f * (1f - st * 0.35f), new Color(0.86f, 0.97f, 1.0f, MathF.Sin(st * MathF.PI) * 0.76f));
                    }
                    float millNf = _world?.NightFactor ?? 0f;
                    if (millNf > 0.15f)
                    {
                        Vector2 watermillLantern = lp + new Vector2(-12f, -6f);
                        float lf = 0.82f + 0.18f * MathF.Sin(_animTime * 6.5f + li);
                        VisualCraft.DrawSoftGlow(this, watermillLantern, 26f * lf, new Color(1.0f, 0.72f, 0.24f, millNf * 0.42f * lf));
                        DrawCircle(watermillLantern, 2.2f, new Color(1.0f, 0.92f, 0.56f, millNf * 0.90f));
                    }
                }
                else if (lm.Kind == LandmarkKind.RuinedCastle)
                {
                    // Fluttering tattered banner pennant atop the ruined keep turret
                    Vector2 poleBase = lp + new Vector2(-18f, -54f);
                    Vector2 poleTop = poleBase + new Vector2(0f, -15f);
                    float bw1 = MathF.Sin(_animTime * (4.2f + _currentWindGust * 3.5f) + li) * (2.0f + _currentWindGust * 2.0f);
                    float bw2 = MathF.Sin(_animTime * (4.2f + _currentWindGust * 3.5f) + li - 1.3f) * (3.8f + _currentWindGust * 2.6f);
                    DrawLine(poleBase, poleTop, new Color(0.28f, 0.24f, 0.20f, 0.88f), 2.0f);
                    Vector2 ruinedBannerTip = poleTop + new Vector2(16f + _currentWindGust * 3.5f, 4.5f + bw2);
                    DrawQuad(this, poleTop, poleTop + new Vector2(8.5f, 1.5f + bw1), poleTop + new Vector2(8.5f, 7.5f + bw1), poleTop + new Vector2(0f, 8.5f), new Color(0.76f, 0.22f, 0.20f, 0.88f));
                    DrawTri(this, poleTop + new Vector2(8.5f, 1.5f + bw1), ruinedBannerTip, poleTop + new Vector2(8.5f, 7.5f + bw1), new Color(0.92f, 0.78f, 0.32f, 0.84f));
                    float rcNf = _world != null ? _world.NightFactor : 0f;
                    if (rcNf > 0.15f)
                    {
                        float rcf = 0.80f + 0.20f * MathF.Sin(_animTime * 9.2f + li);
                        Vector2 rcTorch = lp + new Vector2(18f, -14f);
                        VisualCraft.DrawSoftGlow(this, rcTorch, 34f * rcf, new Color(1.0f, 0.56f, 0.16f, rcNf * 0.44f * rcf));
                        DrawCircle(rcTorch, 2.6f, new Color(1.0f, 0.90f, 0.46f, rcNf * 0.92f));
                    }
                }
                else if (lm.Kind == LandmarkKind.VarionStatue)
                {
                    float vsNf = _world != null ? _world.NightFactor : 0f;
                    if (vsNf > 0.15f)
                        VisualCraft.DrawSoftGlow(this, lp + new Vector2(0f, -24f), 46f, new Color(1.0f, 0.84f, 0.32f, vsNf * 0.38f));
                    // Soft rising golden sun-motes around the ancient guardian statue
                    for (int m = 0; m < 3; m++)
                    {
                        float mt = (_animTime * 0.42f + m * 0.33f + li * 0.2f) % 1.0f;
                        Vector2 mp = lp + new Vector2(MathF.Sin(_animTime * 1.8f + m * 2.1f) * 16f, -10f - mt * 46f);
                        VisualCraft.DrawSoftGlow(this, mp, 6.5f + vsNf * 3f, new Color(1.0f, 0.88f, 0.42f, MathF.Sin(mt * MathF.PI) * (0.42f + vsNf * 0.30f)));
                    }
                }
                else if (lm.Kind == LandmarkKind.CrashedPod)
                {
                    float cpNf = _world != null ? _world.NightFactor : 0f;
                    if (cpNf > 0.15f)
                    {
                        float cpf = 0.72f + 0.28f * MathF.Sin(_animTime * 5.2f + li);
                        VisualCraft.DrawSoftGlow(this, lp + new Vector2(-4f, -12f), 42f * cpf, new Color(0.32f, 0.90f, 1.0f, cpNf * 0.42f * cpf));
                    }
                    // Continuous rising wind-drifted hull smoke wisps
                    for (int sm = 0; sm < 2; sm++)
                    {
                        float st = (_animTime * 0.38f + sm * 0.5f + li * 0.29f) % 1.0f;
                        Vector2 wp = lp + new Vector2(-12f + st * (11f + _currentWindGust * 14f), -16f - st * 32f);
                        DrawCircle(wp, 3.8f + st * 4.4f, new Color(0.28f, 0.30f, 0.34f, MathF.Sin(st * MathF.PI) * 0.28f));
                    }
                    // Crackling alien-hull 2-segment jagged cyan plasma arc
                    float sp = (_animTime * 2.7f + li) % 2.4f;
                    if (sp < 0.22f)
                    {
                        Vector2 p0 = lp + new Vector2(-10f, -14f);
                        Vector2 pm = p0 + new Vector2(6f, -6f + MathF.Sin(_animTime * 53f + li) * 4.5f);
                        Vector2 p1 = p0 + new Vector2(13f, -8f + MathF.Sin(_animTime * 41f) * 4f);
                        DrawLine(p0, pm, new Color(0.56f, 0.96f, 1.0f, 0.92f), 2.1f);
                        DrawLine(pm, p1, new Color(0.46f, 0.90f, 1.0f, 0.85f), 1.8f);
                        VisualCraft.DrawSoftGlow(this, p1, 16f, new Color(0.32f, 0.82f, 1.0f, 0.38f));
                    }
                }
            }

            // Zero-GC ambient passive critters (sheep, deer, soaring ravens, glowing bio-beetles)
            if (_crittersReady)
            {
                float cMinX = minTx * ts, cMaxX = (maxTx + 1) * ts, cMinY = minTy * ts, cMaxY = (maxTy + 1) * ts;
                for (int ci = 0; ci < _critters.Length; ci++)
                {
                    var cr = _critters[ci];
                    if (cr.Kind == 2 || cr.Home == Vector2.Zero || cr.Pos.X < cMinX || cr.Pos.X > cMaxX || cr.Pos.Y < cMinY || cr.Pos.Y > cMaxY) continue;
                    if (!IsTitleDiorama && !RevealAllUnits && _world != null)
                    {
                        Int2 ct = _world.Map.WorldToTile(new Vec2(cr.Pos.X, cr.Pos.Y));
                        if (_world.Map.GetFog(ct.X, ct.Y) != FogState.Visible) continue;
                    }
                    bool movingC = cr.Vel.LengthSquared() > 4f;
                    float facing = cr.FacingSign == 0f ? 1f : cr.FacingSign;
                    if (cr.Kind == 0) // Sheep (sprite faces RIGHT, pivoted at hooves!)
                    {
                        float gait = movingC ? MathF.Abs(MathF.Sin(cr.HopPhase)) * (cr.Fleeing ? 2.8f : 0.9f) : 0f;
                        float tilt = movingC ? MathF.Sin(cr.HopPhase) * (cr.Fleeing ? 0.08f : 0.03f) : 0f;
                        float sq = movingC ? MathF.Sin(cr.HopPhase * 2f) * 0.035f : MathF.Sin(_animTime * 1.8f + cr.Phase) * 0.015f;
                        Vector2 cp = cr.Pos + new Vector2(0, 2f - gait);
                        VisualCraft.DrawDropShadow(this, cr.Pos + new Vector2(1, 3), 9.5f, 4.5f, 0.36f);
                        if (cr.Fleeing && movingC)
                        {
                            for (int dp = 0; dp < 2; dp++)
                            {
                                float dt = (_animTime * 2.2f + dp * 0.5f + cr.Phase) % 1.0f;
                                Vector2 critterDustPos = cr.Pos + new Vector2(-facing * (5f + dt * 11f), 2f - dt * 5f);
                                DrawCircle(critterDustPos, 2.2f + dt * 1.8f, new Color(0.70f, 0.62f, 0.48f, MathF.Sin(dt * MathF.PI) * 0.42f));
                            }
                        }
                        if (SpriteVault.CritterSheep != null)
                        {
                            DrawSetTransform(cp, tilt * facing, new Vector2(facing * (1f + sq * 0.4f), 1f - sq));
                            DrawTextureRect(SpriteVault.CritterSheep, new Rect2(-12f, -21f, 24f, 24f), false, Colors.White, false);
                            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
                        }
                        else
                        {
                            DrawCircle(cr.Pos - new Vector2(0, 6f + gait), 5.2f, new Color(0.92f, 0.90f, 0.84f));
                            DrawCircle(cr.Pos - new Vector2(0, 6f + gait) + new Vector2(facing * 4.5f, -1f), 2.8f, new Color(0.22f, 0.20f, 0.18f));
                        }
                    }
                    else if (cr.Kind == 1) // Forest Deer (pivoted at hooves; dwell idle before grazing!)
                    {
                        float gait = movingC ? MathF.Abs(MathF.Sin(cr.HopPhase)) * (cr.Fleeing ? 3.2f : 1.1f) : 0f;
                        float tilt = movingC ? MathF.Sin(cr.HopPhase) * (cr.Fleeing ? 0.07f : 0.03f) : 0f;
                        Vector2 cp = cr.Pos + new Vector2(0, 2f - gait);
                        VisualCraft.DrawDropShadow(this, cr.Pos + new Vector2(1, 4), 10f, 5f, 0.38f);
                        if (cr.Fleeing && movingC)
                        {
                            for (int dp = 0; dp < 2; dp++)
                            {
                                float dt = (_animTime * 2.4f + dp * 0.5f + cr.Phase) % 1.0f;
                                Vector2 critterDustPos = cr.Pos + new Vector2(-facing * (6f + dt * 13f), 3f - dt * 6f);
                                DrawCircle(critterDustPos, 2.4f + dt * 2.0f, new Color(0.68f, 0.58f, 0.44f, MathF.Sin(dt * MathF.PI) * 0.42f));
                            }
                        }
                        if (SpriteVault.CritterDeer != null)
                        {
                            bool grazing = !movingC && cr.Timer <= 2.4f && SpriteVault.CritterDeerGraze != null;
                            Texture2D deerTex = grazing ? SpriteVault.CritterDeerGraze! : SpriteVault.CritterDeer;
                            // Graze sprite faces LEFT natively, so invert flip to keep head on the exact same side!
                            float flipX = grazing ? -facing : facing;
                            DrawSetTransform(cp, tilt * facing, new Vector2(flipX, 1f));
                            DrawTextureRect(deerTex, new Rect2(-14f, -25f, 28f, 28f), false, Colors.White, false);
                            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
                        }
                        else
                        {
                            Vector2 dcp = cr.Pos - new Vector2(0, 9f + gait);
                            DrawRect(new Rect2(dcp - new Vector2(6f, 3.5f), new Vector2(12f, 6.5f)), new Color(0.62f, 0.40f, 0.22f));
                            DrawCircle(dcp + new Vector2(facing * 6.5f, -4.5f), 3.2f, new Color(0.70f, 0.46f, 0.26f));
                            DrawLine(dcp + new Vector2(facing * 6.5f, -7f), dcp + new Vector2(facing * 9.5f, -11.5f), new Color(0.84f, 0.78f, 0.64f), 1.4f);
                        }
                    }
                    else if (cr.Kind == 2) // Soaring Raven (sprite faces LEFT natively)
                    {
                        float flap = MathF.Sin(cr.HopPhase) * 4.5f;
                        float bank = movingC ? Math.Clamp(cr.Vel.Y / 60f, -0.22f, 0.22f) * facing : 0f;
                        Vector2 bp = cr.Pos + new Vector2(0, -34f + flap * 0.45f);
                        VisualCraft.DrawDropShadow(this, cr.Pos + new Vector2(6, 12), 7f, 3.5f, 0.22f);
                        if (SpriteVault.CritterRaven != null)
                        {
                            Texture2D ravTex = (flap > 0f && SpriteVault.CritterRavenFlap != null) ? SpriteVault.CritterRavenFlap : SpriteVault.CritterRaven;
                            DrawSetTransform(bp, bank, new Vector2(-facing, 1f));
                            DrawTextureRect(ravTex, new Rect2(-12f, -12f, 24f, 24f), false, Colors.White, false);
                            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
                        }
                        else
                        {
                            DrawLine(bp + new Vector2(-8f, flap), bp, new Color(0.10f, 0.11f, 0.15f), 2.4f);
                            DrawLine(bp, bp + new Vector2(8f, flap), new Color(0.10f, 0.11f, 0.15f), 2.4f);
                            DrawCircle(bp, 2.2f, new Color(0.08f, 0.09f, 0.12f));
                        }
                    }
                    else // Glowing Bio-Beetle / Spore Wisp (sprite faces LEFT natively)
                    {
                        float bpulse = 0.55f + 0.45f * MathF.Sin(_animTime * 5.0f + cr.Phase);
                        float scur = movingC ? MathF.Sin(cr.HopPhase * 1.4f) * 0.08f : 0f;
                        Vector2 cp = cr.Pos - new Vector2(0, 3f);
                        VisualCraft.DrawSoftGlow(this, cp, 12f, new Color(0.46f, 1.0f, 0.44f, 0.32f * bpulse));
                        for (int bs = 0; bs < 2; bs++)
                        {
                            float st = (_animTime * 0.85f + bs * 0.5f + cr.Phase * 0.3f) % 1.0f;
                            Vector2 beetleSporePos = cp + new Vector2(-facing * (3f + st * 8f) + MathF.Sin(_animTime * 4.2f + bs * 2.4f + cr.Phase) * 2.2f, -2f - st * 11f);
                            DrawCircle(beetleSporePos, 1.5f * (1f - st * 0.35f), new Color(0.56f, 1.0f, 0.62f, MathF.Sin(st * MathF.PI) * 0.70f));
                        }
                        if (SpriteVault.CritterBioBeetle != null)
                        {
                            DrawSetTransform(cp, scur, new Vector2(-facing, 1f));
                            DrawTextureRect(SpriteVault.CritterBioBeetle, new Rect2(-9f, -9f, 18f, 18f), false, Colors.White, false);
                            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
                        }
                        else
                            DrawCircle(cp, 2.6f, new Color(0.72f, 1.0f, 0.52f, 0.92f));
                    }
                }
            }
        }

        private void DrawSquadZones()
        {
            SquadZoneCirclesDrawnLastFrame = 0;
            if (_world == null || IsTitleDiorama || IsCutsceneActive) return;
            // Opt-in only: clicking a single unit must NOT pop a giant 220px zone circle!
            if (!ShowAllZones && !PendingZoneOrder.HasValue && SelectedSquadId < 0 && PendingAssignSquadId < 0) return;
            for (int i = 0; i < _world.Squads.Count; i++)
            {
                var sq = _world.Squads[i];
                if (sq.Faction != LocalFaction) continue;
                bool isSel = sq.Id == SelectedSquadId || sq.Id == PendingAssignSquadId;
                if (!ShowAllZones && !isSel) continue;

                SquadZoneCirclesDrawnLastFrame++;
                Color col = GetSquadPaletteColor(sq.ColorIndex);
                float alpha = isSel ? 0.62f : 0.22f;
                Vector2 zc = new(sq.ZoneCenter.X, sq.ZoneCenter.Y);
                Color ringCol = new(col.R, col.G, col.B, alpha);
                float lw = isSel ? 2.4f : 1.4f;
                if (isSel && !PendingZoneOrder.HasValue)
                {
                    // Sleek 16-dash tactical zone perimeter (less visual clutter than a solid bright ring!)
                    const int segs = 16;
                    float segStep = Mathf.Tau / segs;
                    for (int sg = 0; sg < segs; sg++)
                        DrawArc(zc, sq.ZoneRadius, sg * segStep + 0.05f, sg * segStep + segStep * 0.68f, 4, ringCol, lw);
                }
                else
                {
                    DrawArc(zc, sq.ZoneRadius, 0, Mathf.Tau, 44, ringCol, lw);
                }
                for (int st = 0; st < 4; st++)
                {
                    float ang = st * MathF.PI * 0.5f;
                    Vector2 sDir = new(MathF.Cos(ang), MathF.Sin(ang));
                    Vector2 squadCompassTick = zc + sDir * sq.ZoneRadius;
                    DrawLine(squadCompassTick - sDir * (isSel ? 12f : 8f), squadCompassTick + sDir * 4f, new Color(col.R, col.G, col.B, alpha), isSel ? 2.4f : 1.5f);
                }

                if (isSel)
                {
                    Vector2 squadZoneAnchor = zc;
                    DrawQuad(this, squadZoneAnchor + new Vector2(0, -9.5f), squadZoneAnchor + new Vector2(9.5f, 0),
                        squadZoneAnchor + new Vector2(0, 9.5f), squadZoneAnchor + new Vector2(-9.5f, 0), new Color(0.04f, 0.05f, 0.09f, 0.84f));
                    DrawQuad(this, squadZoneAnchor + new Vector2(0, -7.2f), squadZoneAnchor + new Vector2(7.2f, 0),
                        squadZoneAnchor + new Vector2(0, 7.2f), squadZoneAnchor + new Vector2(-7.2f, 0), new Color(col.R, col.G, col.B, 0.92f));
                    if (_fontBold != null)
                    {
                        string sqOrderLbl = sq.Order switch
                        {
                            SquadOrderType.HoldZone => "HOLD ZONE",
                            SquadOrderType.HuntArea => "HUNT AREA",
                            SquadOrderType.AttackTarget => "ATTACK",
                            _ => "GUARD CAMP"
                        };
                        float pw = MathF.Max(56f, sqOrderLbl.Length * 6.8f + 12f);
                        Vector2 olp = squadZoneAnchor + new Vector2(-pw * 0.5f, -24f);
                        DrawRect(new Rect2(olp.X, olp.Y - 11f, pw, 15f), new Color(0.04f, 0.05f, 0.09f, 0.74f));
                        DrawRect(new Rect2(olp.X, olp.Y - 11f, pw, 15f), new Color(col.R, col.G, col.B, 0.62f), false, 1.0f);
                        DrawString(_fontBold, olp + new Vector2(6f, 0.5f), sqOrderLbl, HorizontalAlignment.Left, -1, 10, new Color(col.R, col.G, col.B, 0.90f));
                    }
                    var lt = _world.GetUnit(sq.LieutenantUnitId);
                    if (lt != null && lt.IsAlive)
                    {
                        Vector2 lp = new(lt.Position.X, lt.Position.Y);
                        Vector2 ld = zc - lp;
                        float ll = ld.Length();
                        if (ll > 28f)
                        {
                            Vector2 ldir = ld / ll;
                            Vector2 lperp = new(-ldir.Y, ldir.X);
                            float squadTetherFlow = (_animTime * 34f) % 16f;
                            for (float d = 10f + squadTetherFlow; d < ll - 10f; d += 16f)
                                DrawLine(lp + ldir * d, lp + ldir * MathF.Min(d + 8f, ll - 10f), new Color(col.R, col.G, col.B, 0.65f), 2.0f);
                            float cf = (_animTime * 0.75f) % 1f;
                            Vector2 tip = lp + ldir * (12f + (ll - 24f) * cf);
                            DrawLine(tip - ldir * 6f + lperp * 4.5f, tip, new Color(col.R, col.G, col.B, 0.86f), 1.9f);
                            DrawLine(tip - ldir * 6f - lperp * 4.5f, tip, new Color(col.R, col.G, col.B, 0.86f), 1.9f);
                        }
                        else
                            DrawLine(lp, zc, new Color(col.R, col.G, col.B, 0.45f), 2f);
                        for (int m = 0; m < sq.MemberIds.Count; m++)
                        {
                            var mem = _world.GetUnit(sq.MemberIds[m]);
                            if (mem != null && mem.IsAlive && !mem.IsHiddenInside)
                            {
                                Vector2 mp = new(mem.Position.X, mem.Position.Y);
                                DrawLine(lp, mp, new Color(col.R, col.G, col.B, 0.50f), 1.8f);
                                Vector2 md = lp - mp;
                                float ml = md.Length();
                                if (ml > 48f)
                                {
                                    Vector2 mdir = md / ml;
                                    Vector2 mperp = new(-mdir.Y, mdir.X);
                                    float mf = (_animTime * 0.65f + m * 0.17f) % 1f;
                                    Vector2 tip = mp + mdir * (ml * mf);
                                    DrawLine(tip - mdir * 6f + mperp * 4.5f, tip, new Color(col.R, col.G, col.B, 0.72f), 1.6f);
                                    DrawLine(tip - mdir * 6f - mperp * 4.5f, tip, new Color(col.R, col.G, col.B, 0.72f), 1.6f);
                                }
                            }
                        }
                    }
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

            if (b.Spec.IsOrganic)
            {
                // Rich pulsing living Bio-Creep fungal mat synced to EXACT simulation buff radius (225px Overhive / 145px organic)!
                float simCreepR = b.Type == BuildingType.Overhive ? 225f : 145f;
                float visualMatR = b.Type == BuildingType.Overhive ? 164f : (b.Type == BuildingType.BroodPit ? 104f : 122f);
                float creepPulse = 0.97f + 0.03f * MathF.Sin(_animTime * 2.2f + b.Id);
                Vector2 creepC = new(b.Center.X, b.Center.Y + h * 0.10f);
                bool hostileBCreep = b.Faction != LocalFaction;
                Color bcGlow = ColorblindMode
                    ? (hostileBCreep ? new Color(0.84f, 0.44f, 0.10f, 0.46f) : new Color(0.14f, 0.54f, 0.78f, 0.46f))
                    : (hostileBCreep ? new Color(0.48f, 0.08f, 0.24f, 0.48f) : new Color(0.28f, 0.05f, 0.34f, 0.48f));
                Color bcRing = ColorblindMode
                    ? (hostileBCreep ? new Color(1.0f, 0.64f, 0.16f, 0.50f) : new Color(0.24f, 0.86f, 1.0f, 0.46f))
                    : (hostileBCreep ? new Color(0.92f, 0.26f, 0.40f, 0.44f) : new Color(0.64f, 0.22f, 0.76f, 0.44f));
                Color bcNode = ColorblindMode
                    ? (hostileBCreep ? new Color(1.0f, 0.82f, 0.34f, 0.52f) : new Color(0.42f, 0.96f, 1.0f, 0.48f))
                    : (hostileBCreep ? new Color(0.98f, 0.38f, 0.56f, 0.48f) : new Color(0.56f, 0.98f, 0.36f, 0.44f));
                // Deep dark-violet inner mat + softer aura halo so Xeno creep pops unmistakably against sunlit emerald meadows!
                VisualCraft.DrawSoftGlow(this, creepC, simCreepR * 0.88f * creepPulse, new Color(bcGlow.R * 0.55f, bcGlow.G * 0.45f, bcGlow.B * 0.62f, 0.34f));
                VisualCraft.DrawSoftGlow(this, creepC, visualMatR * 1.05f * creepPulse, new Color(bcGlow.R, bcGlow.G, bcGlow.B, 0.48f));
                if (b.IsConstructed)
                {
                    DrawOrganicCreepPerimeter(this, creepC, visualMatR * 0.82f * creepPulse, b.Id * 0.73f + _animTime * 0.38f, new Color(bcRing.R, bcRing.G, bcRing.B, 0.30f), 2.0f);
                    int veinCount = b.Type == BuildingType.Overhive ? 8 : 6;
                    for (int vi = 0; vi < veinCount; vi++)
                    {
                        float va = b.Id * 0.51f + vi * (MathF.Tau / veinCount);
                        float vLen = visualMatR * (0.76f + 0.14f * MathF.Sin(b.Id * 1.3f + vi * 2.1f));
                        Vector2 vMid = creepC + new Vector2(MathF.Cos(va + 0.12f), MathF.Sin(va + 0.12f)) * (vLen * 0.56f);
                        Vector2 vTip = creepC + new Vector2(MathF.Cos(va), MathF.Sin(va)) * vLen;
                        DrawLine(creepC, vMid, new Color(bcRing.R, bcRing.G, bcRing.B, 0.32f), 2.4f);
                        DrawLine(vMid, vTip, new Color(bcRing.R, bcRing.G, bcRing.B, 0.18f), 1.4f);
                        float vp = 0.55f + 0.45f * MathF.Sin(_animTime * 2.6f + vi * 1.1f + b.Id);
                        DrawCircle(vMid, 2.3f * vp, new Color(bcNode.R, bcNode.G, bcNode.B, 0.42f * vp));
                    }
                }
            }
            VisualCraft.DrawDropShadow(this, new Vector2(b.Center.X + 4, b.Center.Y + h * 0.28f), w * 0.62f, h * 0.40f, 0.54f);
            Vector2 c = new(b.Center.X, b.Center.Y);
            float dayGlowScale = 0.22f + nf * 0.78f; // Keep daytime clean; rich warm glow puddles emerge at dusk/night!
            if (b.Type == BuildingType.AltarOfLords)
                VisualCraft.DrawSoftGlow(this, c + new Vector2(0, -4), 106f, new Color(1f, 0.78f, 0.26f, Math.Clamp((0.36f + 0.12f * MathF.Sin(_animTime * 4.2f + b.Id)) * dayGlowScale * nightBoost, 0f, 0.85f)));
            else if (b.Type == BuildingType.Blacksmith)
                VisualCraft.DrawSoftGlow(this, c + new Vector2(0, 2), 92f, new Color(1f, 0.46f, 0.14f, Math.Clamp((0.36f + 0.12f * MathF.Sin(_animTime * (b.WorkPulseTimer > 0f ? 14f : 7.5f) + b.Id)) * dayGlowScale * nightBoost, 0f, 0.85f)));
            else if (b.Type == BuildingType.ArcaneSanctum)
                VisualCraft.DrawSoftGlow(this, c + new Vector2(0, -6), 98f, new Color(0.38f, 0.82f, 1f, Math.Clamp((0.32f + 0.10f * MathF.Sin(_animTime * (b.ActiveTraineeIds.Count > 0 ? 7f : 3.5f))) * dayGlowScale * nightBoost, 0f, 0.85f)));
            else if (b.Type == BuildingType.Watchtower)
            {
                Color wtGlow = b.TowerMode == TowerUpgradeMode.ArcaneFrost
                    ? new Color(0.42f, 0.90f, 1f, Math.Clamp((0.32f + 0.10f * MathF.Sin(_animTime * 6f + b.Id)) * dayGlowScale * nightBoost, 0f, 0.85f))
                    : new Color(1f, 0.58f, 0.18f, Math.Clamp((0.32f + 0.10f * MathF.Sin(_animTime * 9f + b.Id)) * dayGlowScale * nightBoost, 0f, 0.85f));
                VisualCraft.DrawSoftGlow(this, c + new Vector2(0, -14), 84f, wtGlow);
                if (nf > 0.25f)
                {
                    float sw = _animTime * 0.7f + b.Id;
                    Vector2 bDir = new(MathF.Cos(sw), MathF.Sin(sw));
                    Vector2 bPerp = new(-bDir.Y, bDir.X);
                    Vector2 src = c + new Vector2(0, -18);
                    Vector2 towerBeamTip = c + bDir * 140f;
                    Color beamCol = b.TowerMode == TowerUpgradeMode.ArcaneFrost
                        ? new Color(0.46f, 0.92f, 1f, nf * 0.22f)
                        : new Color(1f, 0.88f, 0.56f, nf * 0.22f);
                    Color beamCore = new(beamCol.R, beamCol.G, beamCol.B, nf * 0.14f);
                    DrawTri(this, src, towerBeamTip + bPerp * 30f, towerBeamTip - bPerp * 30f, beamCol);
                    DrawTri(this, src, towerBeamTip + bPerp * 12f, towerBeamTip - bPerp * 12f, beamCore);
                    VisualCraft.DrawSoftGlow(this, towerBeamTip, 38f, new Color(beamCol.R, beamCol.G, beamCol.B, nf * 0.28f));
                }
            }
            else if (b.Type is BuildingType.Keep or BuildingType.Overhive && b.IsConstructed)
            {
                int banIdx = b.Faction == LocalFaction ? CosmeticKeepBanner : 0;
                Color banCol = banIdx switch
                {
                    1 => new Color(1.0f, 0.80f, 0.22f), // Gilded Sun
                    2 => new Color(0.88f, 0.18f, 0.28f), // Obsidian & Crimson
                    3 => new Color(0.24f, 0.92f, 0.96f), // Starwarden Cyan
                    _ => b.Type == BuildingType.Overhive ? new Color(0.58f, 0.24f, 0.96f) : new Color(0.24f, 0.58f, 1.0f) // Royal Blue / Hive Violet
                };
                if (nf > 0.10f)
                    VisualCraft.DrawSoftGlow(this, c + new Vector2(0, 20), 108f, new Color(banCol.R, banCol.G, banCol.B, Math.Clamp(0.28f * nf, 0f, 0.65f)));
            }
            else if (b.Type == BuildingType.Hovel && b.IsConstructed && nf > 0.12f)
                VisualCraft.DrawSoftGlow(this, c + new Vector2(0, 12), 78f, new Color(1f, 0.74f, 0.24f, Math.Clamp(0.32f * nf, 0f, 0.72f)));
            else if (nf > 0.12f && b.IsConstructed && b.Type is BuildingType.Barracks or BuildingType.ArcheryRange or BuildingType.Stables or BuildingType.SiegeWorkshop)
                VisualCraft.DrawSoftGlow(this, c + new Vector2(0, 16), 138f, new Color(1f, 0.64f, 0.20f, Math.Clamp((0.28f + 0.08f * MathF.Sin(_animTime * 8.5f + b.Id)) * nf, 0f, 0.72f)));

            if (b.Id == SelectedBuildingId)
            {
                float pulse = 0.74f + 0.26f * MathF.Sin(_animTime * 5.0f);
                float pad = 5f + MathF.Sin(_animTime * 5.0f) * 2f;
                Vector2 b0 = rect.Position - new Vector2(pad, pad);
                Vector2 b1 = rect.End + new Vector2(pad, pad);
                float len = MathF.Min(22f, MathF.Min(rect.Size.X, rect.Size.Y) * 0.28f);
                Color shadow = new(0.06f, 0.04f, 0.02f, pulse * 0.85f);
                Color bAccent = b.Faction == FactionId.Ally
                    ? new Color(0.28f, 0.94f, 0.72f, pulse)
                    : (b.Faction != LocalFaction && b.Faction != FactionId.Neutral
                        ? (ColorblindMode ? new Color(1f, 0.70f, 0.16f, pulse) : new Color(1f, 0.28f, 0.24f, pulse))
                        : (b.Spec.IsOrganic ? new Color(0.54f, 0.98f, 0.34f, pulse) : new Color(1f, 0.88f, 0.34f, pulse)));
                Color bCornerGem = b.Spec.IsOrganic && b.Faction == LocalFaction
                    ? new Color(0.80f, 0.38f, 1.0f, pulse)
                    : bAccent;
                // Four ornate faction-colored corner L-brackets (zero per-frame array allocations!)
                void DrawBracket(Vector2 cr, float ox, float oy)
                {
                    DrawLine(cr, cr + new Vector2(ox, 0), shadow, 5.4f);
                    DrawLine(cr, cr + new Vector2(0, oy), shadow, 5.4f);
                    DrawLine(cr, cr + new Vector2(ox, 0), bAccent, 3.0f);
                    DrawLine(cr, cr + new Vector2(0, oy), bAccent, 3.0f);
                    DrawCircle(cr, 3.0f, bCornerGem);
                }
                DrawBracket(b0, len, len);
                DrawBracket(new Vector2(b1.X, b0.Y), -len, len);
                DrawBracket(b1, -len, -len);
                DrawBracket(new Vector2(b0.X, b1.Y), len, -len);
            }

            if (drawFallbackArt)
            {
                DrawRect(rect, b.IsConstructed ? new Color(0.32f, 0.34f, 0.40f) : new Color(0.20f, 0.22f, 0.26f));
                DrawRect(rect, new Color(0.10f, 0.10f, 0.13f), false, 2.5f);
            }
        }

        private bool IsBuildingFootprintExplored(BuildingEntity b)
        {
            if (_world == null || b.Faction == LocalFaction) return true;
            for (int y = b.TileOrigin.Y; y < b.TileOrigin.Y + b.HeightTiles; y++)
                for (int x = b.TileOrigin.X; x < b.TileOrigin.X + b.WidthTiles; x++)
                    if (_world.Map.GetFog(x, y) != FogState.Unexplored) return true;
            return false;
        }

        private bool IsBuildingFootprintVisible(BuildingEntity b)
        {
            if (_world == null || b.Faction == LocalFaction) return true;
            for (int y = b.TileOrigin.Y; y < b.TileOrigin.Y + b.HeightTiles; y++)
                for (int x = b.TileOrigin.X; x < b.TileOrigin.X + b.WidthTiles; x++)
                    if (_world.Map.GetFog(x, y) == FogState.Visible) return true;
            return false;
        }

        private void DrawBuildingOverlay(CanvasItem ci, BuildingEntity b)
        {
            float w = b.WidthTiles * WorldMap.TileSize;
            float h = b.HeightTiles * WorldMap.TileSize;
            Vector2 tl = new(b.TileOrigin.X * WorldMap.TileSize + 3, b.TileOrigin.Y * WorldMap.TileSize + 3);
            Rect2 rect = new(tl, new Vector2(w - 6, h - 6));
            Vector2 c = new(b.Center.X, b.Center.Y);
            bool bLive = IsTitleDiorama || b.Faction == LocalFaction || IsBuildingFootprintVisible(b);
            bool hasCachedB = _buildingDynShaderCache.TryGetValue(b.Id, out var cachedB);
            bool shownConstructed = (bLive || !hasCachedB) ? b.IsConstructed : cachedB.SeenConstructed;
            float shownBuildRatio = (bLive || !hasCachedB) ? b.BuildRatio : cachedB.BuildPct;

            // Hand-painted construction scaffolding (Iron Crown stone crane) or organic pulsing Bio-Cocoon (Xeno Hive!)
            if (!shownConstructed)
            {
                if (_world != null && _world.GetFaction(b.Faction).Race == RaceId.XenoHive)
                {
                    float pulse = 0.94f + 0.06f * MathF.Sin(_animTime * 4.2f + b.Id);
                    float cocoonFade = (!b.IsMorphing && shownBuildRatio <= 0.01f)
                        ? 0.42f
                        : (shownBuildRatio > 0.75f ? Math.Clamp(1f - (shownBuildRatio - 0.75f) / 0.25f, 0f, 1f) : 1f);
                    VisualCraft.DrawSoftGlow(ci, c, rect.Size.X * 0.62f * pulse, new Color(0.56f, 0.14f, 0.72f, 0.36f * cocoonFade));
                    if (SpriteVault.BldXenoCocoon != null)
                    {
                        Vector2 sz = rect.Size * (0.94f * pulse);
                        ci.DrawTextureRect(SpriteVault.BldXenoCocoon, new Rect2(c - sz * 0.5f, sz), false, new Color(1f, 1f, 1f, cocoonFade));
                    }
                    else
                    {
                        ci.DrawCircle(c, rect.Size.X * 0.38f * pulse, new Color(0.32f, 0.10f, 0.38f, 0.92f * cocoonFade));
                    }
                    if ((b.IsMorphing || shownBuildRatio > 0.01f) && cocoonFade > 0.1f)
                    {
                        for (int ms = 0; ms < 3; ms++)
                        {
                            float mt = (_animTime * 0.62f + ms * 0.33f + b.Id * 0.19f) % 1f;
                            Vector2 mp = c + new Vector2(MathF.Sin(_animTime * 2.6f + ms * 2.1f + b.Id) * (rect.Size.X * 0.28f), 4f - mt * 32f);
                            Color mc = (ms & 1) == 0 ? new Color(0.52f, 1f, 0.30f, MathF.Sin(mt * MathF.PI) * 0.68f * cocoonFade)
                                                     : new Color(0.84f, 0.42f, 1f, MathF.Sin(mt * MathF.PI) * 0.62f * cocoonFade);
                            ci.DrawCircle(mp, 2.2f + mt * 1.3f, mc);
                        }
                    }
                }
                else
                {
                    float scaffoldFade = shownBuildRatio <= 0.01f
                        ? 0.62f
                        : (shownBuildRatio > 0.78f ? Math.Clamp(1f - (shownBuildRatio - 0.78f) / 0.22f, 0f, 1f) : 1f);
                    if (SpriteVault.BldScaffoldCrown != null)
                    {
                        ci.DrawTextureRect(SpriteVault.BldScaffoldCrown, new Rect2(rect.Position - new Vector2(6, 12), rect.Size + new Vector2(12, 16)), false, new Color(1f, 1f, 1f, 0.92f * scaffoldFade));
                    }
                    else
                    {
                        Color timberDark = new(0.32f, 0.20f, 0.10f, 0.90f * scaffoldFade);
                        Color timberLight = new(0.76f, 0.54f, 0.26f, 0.96f * scaffoldFade);
                        ci.DrawRect(rect, timberDark, false, 3.8f);
                        ci.DrawRect(rect, timberLight, false, 1.6f);
                    }
                    Vector2 lanternPos = new(rect.End.X - 4f, tl.Y - 4f + MathF.Sin(_animTime * 4.5f + b.Id) * 1.6f);
                    VisualCraft.DrawSoftGlow(ci, lanternPos, 24f + (_world?.NightFactor ?? 0f) * 18f, new Color(1f, 0.72f, 0.24f, 0.50f * scaffoldFade));
                    ci.DrawCircle(lanternPos, 2.6f, new Color(1f, 0.92f, 0.56f, scaffoldFade));
                    if (shownBuildRatio > 0.01f)
                    {
                        for (int cd = 0; cd < 2; cd++)
                        {
                            float dt = (_animTime * 0.50f + cd * 0.5f + b.Id * 0.23f) % 1f;
                            Vector2 dp = c + new Vector2((cd == 0 ? -14f : 12f) + dt * (6f + _currentWindGust * 8f), 10f - dt * 22f);
                            ci.DrawCircle(dp, 3.2f + dt * 3.8f, new Color(0.82f, 0.76f, 0.64f, MathF.Sin(dt * MathF.PI) * 0.26f));
                        }
                    }
                }
            }
            else
            {
                // Per-building living overlay animations
                switch (b.Type)
                {
                    case BuildingType.Keep:
                        {
                            int kTier = (bLive || !hasCachedB) ? (_world?.GetFaction(b.Faction).KeepTier ?? 1) : Math.Max(1, cachedB.SeenKeepTier);
                            float fl = MathF.Sin(_animTime * (5.8f + _currentWindGust * 4.5f) + b.Id) * (3.2f + _currentWindGust * 3.0f);
                            Vector2 flag = c + new Vector2(0, -76);
                            int banIdx = b.Faction == LocalFaction ? CosmeticKeepBanner : 0;
                            Color fc = b.Faction != LocalFaction
                                ? (ColorblindMode ? new Color(1.0f, 0.64f, 0.14f) : new Color(0.92f, 0.26f, 0.24f))
                                : banIdx switch
                                {
                                    1 => new Color(1.0f, 0.82f, 0.22f), // Gilded Sun
                                    2 => new Color(0.18f, 0.14f, 0.20f), // Obsidian cloth
                                    3 => new Color(0.24f, 0.92f, 0.96f), // Starwarden
                                    _ => new Color(0.24f, 0.62f, 1.0f)   // Royal Blue
                                };
                            Color trimCol = banIdx switch
                            {
                                1 => new Color(1.0f, 0.96f, 0.62f),
                                2 => new Color(0.94f, 0.22f, 0.30f),
                                3 => new Color(1.0f, 0.88f, 0.36f),
                                _ => new Color(0.95f, 0.82f, 0.34f)
                            };
                            ci.DrawLine(flag + new Vector2(0, 18), flag, trimCol, 2.2f);
                            DrawTri(ci, flag, flag + new Vector2(22 + _currentWindGust * 4f, 4 + fl), flag + new Vector2(0, 13), fc);
                            if (b.Faction == LocalFaction && banIdx > 0)
                                ci.DrawLine(flag + new Vector2(0, 2), flag + new Vector2(18 + _currentWindGust * 3.5f, 4.5f + fl * 0.8f), trimCol, 2.0f);
                            if (kTier >= 2 || (b.Faction == LocalFaction && banIdx > 0))
                            {
                                // Stronghold / Citadel / Armory flank banners & parapet braziers
                                float fl2 = MathF.Sin(_animTime * 6.4f + b.Id + 1.1f) * 2.8f;
                                Vector2 bfL = c + new Vector2(-46f, -54f);
                                Vector2 bfR = c + new Vector2(46f, -54f);
                                Color flankCol = (b.Faction == LocalFaction && banIdx > 0) ? fc : new Color(1f, 0.84f, 0.28f);
                                ci.DrawLine(bfL + new Vector2(0, 18), bfL, trimCol, 2.2f);
                                DrawTri(ci, bfL, bfL + new Vector2(15, 3 + fl2), bfL + new Vector2(0, 11), flankCol);
                                ci.DrawLine(bfR + new Vector2(0, 18), bfR, trimCol, 2.2f);
                                DrawTri(ci, bfR, bfR + new Vector2(15, 3 - fl2), bfR + new Vector2(0, 11), flankCol);
                                if (kTier >= 2)
                                {
                                    float pulse = 0.78f + 0.22f * MathF.Sin(_animTime * 8.5f + b.Id);
                                    VisualCraft.DrawSoftGlow(ci, c + new Vector2(-34f, -34f), 20f * pulse, new Color(1f, 0.68f, 0.18f, 0.52f * pulse));
                                    VisualCraft.DrawSoftGlow(ci, c + new Vector2(34f, -34f), 20f * pulse, new Color(1f, 0.68f, 0.18f, 0.52f * pulse));
                                }
                            }
                            if (kTier >= 3)
                            {
                                // Grand Citadel royal crown sigil (no permanent ground ring impersonating an aura!)
                                DrawCrown(ci, flag + new Vector2(0, -10f), 9f, 5f, -4f, -6f, new Color(1f, 0.90f, 0.30f));
                            }
                            break;
                        }
                    case BuildingType.Blacksmith:
                        for (int sm = 0; sm < 2; sm++)
                        {
                            float st = (_animTime * 0.45f + sm * 0.5f + b.Id * 0.17f) % 1f;
                            Vector2 sp = c + new Vector2(-18f + st * (10f + _currentWindGust * 14f) + MathF.Sin(_animTime * 2.2f + sm) * 2.5f, -34f - st * 26f);
                            ci.DrawCircle(sp, 4.0f + st * 4.5f, new Color(0.62f, 0.58f, 0.54f, MathF.Sin(st * MathF.PI) * 0.24f));
                        }
                        float bsNf = _world?.NightFactor ?? 0f;
                        if (bsNf > 0.15f)
                        {
                            float hf = 0.76f + 0.24f * MathF.Sin(_animTime * 8.4f + b.Id * 1.3f);
                            VisualCraft.DrawSoftGlow(ci, c + new Vector2(10f, 4f), 26f * hf, new Color(1f, 0.54f, 0.14f, 0.44f * bsNf * hf));
                        }
                        if ((IsTitleDiorama || b.Faction == LocalFaction || IsBuildingFootprintVisible(b)) && b.WorkPulseTimer > 0f)
                        {
                            float flash = 0.5f + 0.5f * MathF.Sin(_animTime * 11f + b.Id);
                            Vector2 anvil = c + new Vector2(10f, 2f);
                            VisualCraft.DrawSoftGlow(ci, anvil, 28f * flash + 10f, new Color(1f, 0.82f, 0.30f, flash * 0.72f));
                            ci.DrawLine(anvil - new Vector2(9f * flash, 0), anvil + new Vector2(9f * flash, 0), new Color(1f, 0.96f, 0.70f, flash), 2.2f);
                            ci.DrawLine(anvil - new Vector2(0, 9f * flash), anvil + new Vector2(0, 9f * flash), new Color(1f, 0.96f, 0.70f, flash), 2.2f);
                        }
                        break;
                    case BuildingType.Stables:
                        {
                            float fl = MathF.Sin(_animTime * (6.0f + _currentWindGust * 4.5f) + b.Id) * (2.6f + _currentWindGust * 2.5f);
                            Vector2 pnt = c + new Vector2(-34f, -44f);
                            Color fc = b.Faction == LocalFaction
                                ? (ColorblindMode ? new Color(0.18f, 0.88f, 1f) : new Color(0.24f, 0.64f, 1f))
                                : (ColorblindMode ? new Color(1.0f, 0.64f, 0.14f) : new Color(0.92f, 0.26f, 0.24f));
                            ci.DrawLine(pnt + new Vector2(0, 14), pnt, new Color(0.92f, 0.78f, 0.40f), 2f);
                            DrawTri(ci, pnt, pnt + new Vector2(15 + _currentWindGust * 3f, 3 + fl), pnt + new Vector2(0, 9), fc);
                            Vector2 lantern = c + new Vector2(36f, -8f + MathF.Sin(_animTime * 4.2f + b.Id) * 1.4f);
                            VisualCraft.DrawSoftGlow(ci, lantern, 24f + (_world?.NightFactor ?? 0f) * 16f, new Color(1f, 0.74f, 0.24f, 0.46f));
                            ci.DrawCircle(lantern, 2.2f, new Color(1f, 0.94f, 0.60f));
                            break;
                        }
                    case BuildingType.DragonRoost:
                        {
                            bool ownTr = b.Faction == LocalFaction && b.TrainQueue.Count > 0;
                            float flick = 0.70f + 0.30f * MathF.Sin(_animTime * (ownTr ? 11f : 5.5f) + b.Id);
                            float drNf = _world?.NightFactor ?? 0f;
                            float drBoost = 1f + drNf * 0.55f;
                            Vector2 caldera = c + new Vector2(0, -34f);
                            VisualCraft.DrawSoftGlow(ci, caldera, (42f * flick + (ownTr ? 14f : 0f)) * (1f + drNf * 0.22f), new Color(1f, 0.42f, 0.08f, Math.Clamp(0.44f * flick * drBoost, 0f, 0.88f)));
                            for (int em = 0; em < 3; em++)
                            {
                                float et = (_animTime * (ownTr ? 0.95f : 0.55f) + em * 0.33f + b.Id * 0.19f) % 1f;
                                Vector2 ep = caldera + new Vector2(MathF.Sin(_animTime * 3.1f + em * 2.1f + b.Id) * 12f + et * _currentWindGust * 8f, -et * 34f);
                                ci.DrawCircle(ep, 2.2f * (1f - et * 0.5f), new Color(1f, 0.64f - et * 0.24f, 0.14f, MathF.Sin(et * MathF.PI) * 0.85f));
                            }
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
                            for (int sc = 0; sc < 2; sc++)
                            {
                                float ct = (_animTime * 1.15f + sc * 0.5f + b.Id * 0.29f) % 1f;
                                Vector2 cp = saw + new Vector2(-4f - ct * 14f, -ct * 12f + ct * ct * 16f);
                                ci.DrawCircle(cp, 1.7f * (1f - ct * 0.35f), new Color(0.92f, 0.74f, 0.40f, MathF.Sin(ct * MathF.PI) * 0.80f));
                            }
                            float lmNf = _world?.NightFactor ?? 0f;
                            if (lmNf > 0.15f)
                            {
                                float lmf = 0.76f + 0.24f * MathF.Sin(_animTime * 8.4f + b.Id * 1.3f);
                                VisualCraft.DrawSoftGlow(ci, c + new Vector2(-18f, 6f), 22f * lmf, new Color(1f, 0.70f, 0.24f, 0.42f * lmNf * lmf));
                            }
                            break;
                        }
                    case BuildingType.ArcaneSanctum:
                        {
                            float ap = 0.72f + 0.28f * MathF.Sin(_animTime * (b.ActiveTraineeIds.Count > 0 ? 7f : 3.2f) + b.Id);
                            VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -24f), 26f * ap, new Color(0.42f, 0.92f, 1f, 0.42f * ap));
                            for (int am = 0; am < 2; am++)
                            {
                                float at = (_animTime * 0.48f + am * 0.5f + b.Id * 0.23f) % 1f;
                                Vector2 mp = c + new Vector2(MathF.Cos(_animTime * 2.1f + am * MathF.PI + b.Id) * 15f, -14f - at * 32f);
                                ci.DrawCircle(mp, 2.2f, new Color(0.56f, 0.96f, 1f, MathF.Sin(at * MathF.PI) * 0.78f));
                            }
                            break;
                        }
                    case BuildingType.ArcheryRange:
                        {
                            float arNf = _world?.NightFactor ?? 0f;
                            if (arNf > 0.15f)
                            {
                                float arf = 0.75f + 0.25f * MathF.Sin(_animTime * 8.9f + b.Id * 1.4f);
                                VisualCraft.DrawSoftGlow(ci, c + new Vector2(-24f, 4f), 22f * arf, new Color(1f, 0.68f, 0.22f, 0.42f * arNf * arf));
                            }
                            if (b.ActiveTraineeIds.Count > 0 && b.Faction == LocalFaction)
                            {
                                float u = (_animTime * 1.4f + b.Id) % 1f;
                                Vector2 s = c + new Vector2(-42, 10);
                                Vector2 e = c + new Vector2(32, -8);
                                Vector2 pos = s.Lerp(e, u) + new Vector2(0, -MathF.Sin(u * MathF.PI) * 24f);
                                ci.DrawLine(pos - new Vector2(8, -2), pos + new Vector2(8, 2), new Color(1f, 0.92f, 0.62f, 0.9f), 2.2f);
                            }
                            break;
                        }
                    case BuildingType.Overhive:
                        {
                            int kTier = (bLive || !hasCachedB) ? (_world?.GetFaction(b.Faction).KeepTier ?? 1) : Math.Max(1, cachedB.SeenKeepTier);
                            bool showLiveLarva = IsTitleDiorama || b.Faction == LocalFaction || IsBuildingFootprintVisible(b);
                            float ovNf = _world?.NightFactor ?? 0f;
                            if (ovNf > 0.15f)
                            {
                                float ovPulse = 0.74f + 0.26f * MathF.Sin(_animTime * 3.1f + b.Id);
                                VisualCraft.DrawSoftGlow(ci, c + new Vector2(0f, -6f), 46f * ovPulse, new Color(0.46f, 0.96f, 0.56f, 0.28f * ovNf * ovPulse));
                            }
                            // Orbiting living Larva eggs around the Overhive (1..4; visible fog only for enemy!)
                            if (showLiveLarva)
                            {
                                for (int li = 0; li < b.LarvaCharges; li++)
                                {
                                    float ang = _animTime * 0.9f + li * (MathF.Tau / Math.Max(1, b.LarvaCharges));
                                    Vector2 lp = c + new Vector2(MathF.Cos(ang) * 58f, MathF.Sin(ang) * 28f + 16f);
                                    VisualCraft.DrawSoftGlow(ci, lp, 14f, new Color(0.56f, 1f, 0.28f, 0.45f));
                                    ci.DrawCircle(lp, 4.8f, new Color(0.46f, 0.98f, 0.26f, 0.96f));
                                    ci.DrawCircle(lp + new Vector2(-1.4f, -1.4f), 2.0f, new Color(0.88f, 1f, 0.72f));
                                }
                            }
                            if (kTier >= 2)
                            {
                                // Lair tier: twin pulsing violet psychic spire glows & rising bio-plasma wisps (preserves painted sprite)
                                float p = 0.7f + 0.3f * MathF.Sin(_animTime * 4.5f + b.Id);
                                VisualCraft.DrawSoftGlow(ci, c + new Vector2(-46f, -38f), 22f * p, new Color(0.76f, 0.28f, 1f, 0.50f));
                                VisualCraft.DrawSoftGlow(ci, c + new Vector2(46f, -38f), 22f * p, new Color(0.76f, 0.28f, 1f, 0.50f));
                                for (int sp = 0; sp < 2; sp++)
                                {
                                    float st = (_animTime * 0.58f + sp * 0.5f + b.Id * 0.23f) % 1f;
                                    float sa = MathF.Sin(st * MathF.PI) * 0.82f;
                                    float sx = MathF.Sin(_animTime * 3.0f + sp * 2.4f + b.Id) * 4.5f;
                                    ci.DrawCircle(c + new Vector2(-46f + sx, -38f - st * 22f), 2.5f * (1f - st * 0.4f), new Color(0.84f, 0.46f, 1f, sa));
                                    ci.DrawCircle(c + new Vector2(46f - sx, -38f - st * 22f), 2.5f * (1f - st * 0.4f), new Color(0.84f, 0.46f, 1f, sa));
                                }
                            }
                            if (kTier >= 3)
                            {
                                // Apex Overhive: translucent pulsing emerald-cyan crown halo & orbiting psychic motes (preserves painted art)
                                float p = 0.72f + 0.28f * MathF.Sin(_animTime * 3.8f + b.Id);
                                Vector2 eye = c + new Vector2(0, -64f);
                                VisualCraft.DrawSoftGlow(ci, eye, 30f * p, new Color(0.46f, 1f, 0.34f, 0.52f * p));
                                VisualCraft.DrawSoftGlow(ci, eye, 14f * p, new Color(0.76f, 1f, 0.62f, 0.44f * p));
                                for (int em = 0; em < 3; em++)
                                {
                                    float ang = _animTime * 2.1f + em * (MathF.Tau / 3f) + b.Id;
                                    Vector2 ep = eye + new Vector2(MathF.Cos(ang) * 16f, MathF.Sin(ang) * 7f);
                                    ci.DrawCircle(ep, 2.2f, new Color(0.62f, 1f, 0.44f, 0.86f));
                                    ci.DrawCircle(ep, 1.0f, new Color(0.92f, 1f, 0.84f, 0.92f));
                                }
                            }
                            if (b.Faction == LocalFaction && CosmeticKeepBanner > 0)
                            {
                                // Xeno Hive Armory Banner: twin glowing bio-crest sigil pennants matching unlocked Keep Banner!
                                Color xBan = CosmeticKeepBanner switch
                                {
                                    1 => new Color(1.0f, 0.82f, 0.24f), // Gilded Sun
                                    2 => new Color(0.92f, 0.20f, 0.30f), // Obsidian Crimson
                                    _ => new Color(0.24f, 0.94f, 0.98f)  // Starwarden
                                };
                                float xFl = MathF.Sin(_animTime * 5.6f + b.Id) * 3.0f;
                                Vector2 crestL = c + new Vector2(-42f, -58f);
                                Vector2 crestR = c + new Vector2(42f, -58f);
                                ci.DrawLine(crestL + new Vector2(0, 20), crestL, xBan, 2.2f);
                                DrawTri(ci, crestL, crestL + new Vector2(-15, 5 + xFl), crestL + new Vector2(0, 12), xBan);
                                ci.DrawLine(crestR + new Vector2(0, 20), crestR, xBan, 2.2f);
                                DrawTri(ci, crestR, crestR + new Vector2(15, 5 - xFl), crestR + new Vector2(0, 12), xBan);
                                Vector2 sigil = c + new Vector2(0, -82f);
                                DrawQuad(ci, sigil + new Vector2(0, -8), sigil + new Vector2(6, 0), sigil + new Vector2(0, 8), sigil + new Vector2(-6, 0), xBan);
                            }
                            break;
                        }
                    case BuildingType.Watchtower:
                        {
                            var shownTowerMode = (bLive || !hasCachedB) ? b.TowerMode : cachedB.SeenTowerMode;
                            if (shownTowerMode == TowerUpgradeMode.ArcaneFrost)
                            {
                                float p = 0.75f + 0.25f * MathF.Sin(_animTime * 5.2f + b.Id);
                                Vector2 apex = c + new Vector2(0, -48f);
                                VisualCraft.DrawSoftGlow(ci, apex, 30f * p, new Color(0.38f, 0.88f, 1f, 0.68f));
                                if (SpriteVault.BldWatchtowerFrost == null)
                                    DrawQuad(ci, apex + new Vector2(0, -14), apex + new Vector2(8, 0), apex + new Vector2(0, 12), apex + new Vector2(-8, 0), new Color(0.56f, 0.94f, 1f));
                                // Orbiting icy frost-crystal motes around the Frost spire apex
                                for (int fm = 0; fm < 2; fm++)
                                {
                                    float ang = _animTime * 2.8f + fm * MathF.PI + b.Id;
                                    Vector2 fp = apex + new Vector2(MathF.Cos(ang) * 18f, MathF.Sin(ang) * 7f - 4f);
                                    ci.DrawCircle(fp, 2.3f, new Color(0.76f, 0.98f, 1f, 0.88f));
                                    ci.DrawCircle(fp, 1.1f, Colors.White);
                                }
                                // Zoom-readable Arcane Frost crest badge
                                Vector2 fb = c + new Vector2(20f, -44f);
                                ci.DrawCircle(fb, 9.5f, new Color(0.06f, 0.14f, 0.22f, 0.92f));
                                ci.DrawArc(fb, 9.5f, 0, Mathf.Tau, 14, new Color(0.42f, 0.94f, 1f, 0.95f), 1.8f);
                                DrawQuad(ci, fb + new Vector2(0, -6), fb + new Vector2(4.5f, 0), fb + new Vector2(0, 6), fb + new Vector2(-4.5f, 0), new Color(0.68f, 0.98f, 1f));
                            }
                            else if (shownTowerMode == TowerUpgradeMode.HeavyCannon)
                            {
                                if (SpriteVault.BldWatchtowerCannon == null)
                                {
                                    Vector2 deck = c + new Vector2(0, -28f);
                                    ci.DrawRect(new Rect2(deck - new Vector2(18, 6), new Vector2(36, 12)), new Color(0.24f, 0.26f, 0.30f, 0.95f));
                                    ci.DrawRect(new Rect2(deck - new Vector2(18, 6), new Vector2(36, 12)), new Color(0.95f, 0.76f, 0.28f, 0.90f), false, 1.5f);
                                    ci.DrawRect(new Rect2(deck + new Vector2(4, -3), new Vector2(22, 6)), new Color(0.46f, 0.42f, 0.36f));
                                    ci.DrawCircle(deck + new Vector2(26, 0), 3.6f, new Color(1f, 0.78f, 0.24f));
                                }
                                // Brass fuse ember & rising wind-drifted gunpowder smoke wisps
                                Vector2 fuse = c + new Vector2(8f, -34f);
                                float fFlick = 0.65f + 0.35f * MathF.Sin(_animTime * 11f + b.Id);
                                VisualCraft.DrawSoftGlow(ci, fuse, 10f * fFlick, new Color(1f, 0.64f, 0.16f, 0.50f * fFlick));
                                ci.DrawCircle(fuse, 1.8f, new Color(1f, 0.94f, 0.56f, 0.92f));
                                for (int gs = 0; gs < 2; gs++)
                                {
                                    float gt = (_animTime * 0.46f + gs * 0.5f + b.Id * 0.19f) % 1f;
                                    Vector2 gp = fuse + new Vector2(gt * (7f + _currentWindGust * 10f), -4f - gt * 18f);
                                    ci.DrawCircle(gp, 2.8f + gt * 2.8f, new Color(0.56f, 0.54f, 0.52f, MathF.Sin(gt * MathF.PI) * 0.28f));
                                }
                                // Zoom-readable Heavy Cannon crest badge
                                Vector2 cb = c + new Vector2(20f, -44f);
                                ci.DrawCircle(cb, 9.5f, new Color(0.20f, 0.10f, 0.05f, 0.92f));
                                ci.DrawArc(cb, 9.5f, 0, Mathf.Tau, 14, new Color(1f, 0.74f, 0.24f, 0.95f), 1.8f);
                                ci.DrawCircle(cb, 4.4f, new Color(1f, 0.52f, 0.18f));
                                ci.DrawCircle(cb + new Vector2(2.6f, -2.6f), 2.0f, new Color(1f, 0.92f, 0.44f));
                            }
                            else if ((_world?.NightFactor ?? 0f) > 0.15f)
                            {
                                float tNf = _world!.NightFactor;
                                float bFlick = 0.76f + 0.24f * MathF.Sin(_animTime * 9.8f + b.Id * 1.7f);
                                VisualCraft.DrawSoftGlow(ci, c + new Vector2(0f, -44f), 26f * bFlick, new Color(1f, 0.68f, 0.22f, 0.42f * tNf * bFlick));
                            }
                            if (bLive && b.FireAnimTimer > 0f)
                            {
                                float mt = b.FireAnimTimer / 0.35f;
                                Color mc = shownTowerMode == TowerUpgradeMode.ArcaneFrost ? new Color(0.44f, 0.92f, 1f, mt * 0.85f) : new Color(1f, 0.74f, 0.24f, mt * 0.88f);
                                VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -36), (shownTowerMode == TowerUpgradeMode.HeavyCannon ? 48f : 36f) * mt + 10f, mc);
                            }
                            break;
                        }
                    case BuildingType.SpineCrawler:
                        {
                            var shownSpineMode = (bLive || !hasCachedB) ? b.TowerMode : cachedB.SeenTowerMode;
                            float scNf = _world?.NightFactor ?? 0f;
                            if (scNf > 0.15f)
                            {
                                float scp = 0.74f + 0.26f * MathF.Sin(_animTime * 4.2f + b.Id);
                                VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -14f), 26f * scp, new Color(0.54f, 0.96f, 0.34f, 0.32f * scNf * scp));
                            }
                            if (shownSpineMode == TowerUpgradeMode.VenomAcid)
                            {
                                float p = 0.72f + 0.28f * MathF.Sin(_animTime * 5.0f + b.Id);
                                VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -32f), 26f * p, new Color(0.46f, 1f, 0.22f, 0.52f));
                                // Shimmering rising/dripping toxic acid droplets above barb crest
                                for (int ad = 0; ad < 2; ad++)
                                {
                                    float dtAcid = (_animTime * 0.72f + ad * 0.5f + b.Id * 0.29f) % 1f;
                                    Vector2 dp = c + new Vector2((ad == 0 ? -9f : 9f) + MathF.Sin(_animTime * 3.1f + ad) * 3f, -28f - MathF.Sin(dtAcid * MathF.PI) * 14f + dtAcid * 10f);
                                    ci.DrawCircle(dp, 2.3f * (1f - dtAcid * 0.35f), new Color(0.56f, 1f, 0.22f, MathF.Sin(dtAcid * MathF.PI) * 0.88f));
                                }
                                // Zoom-readable Venom Acid crest badge
                                Vector2 vb = c + new Vector2(20f, -42f);
                                ci.DrawCircle(vb, 9.5f, new Color(0.08f, 0.18f, 0.06f, 0.92f));
                                ci.DrawArc(vb, 9.5f, 0, Mathf.Tau, 14, new Color(0.56f, 1f, 0.24f, 0.95f), 1.8f);
                                DrawTri(ci, vb + new Vector2(0, -5.5f), vb + new Vector2(4.5f, 3.5f), vb + new Vector2(-4.5f, 3.5f), new Color(0.62f, 1f, 0.28f));
                            }
                            if (bLive && b.FireAnimTimer > 0f)
                                VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -32f), 28f * (b.FireAnimTimer / 0.35f) + 8f, new Color(0.46f, 1f, 0.28f, 0.70f));
                            break;
                        }
                    case BuildingType.SporeCannon:
                        {
                            var shownSporeMode = (bLive || !hasCachedB) ? b.TowerMode : cachedB.SeenTowerMode;
                            float spcNf = _world?.NightFactor ?? 0f;
                            float spcBoost = 1f + spcNf * 0.45f;
                            int orbs = shownSporeMode == TowerUpgradeMode.BioPlasma ? 3 : 1;
                            for (int oi = 0; oi < orbs; oi++)
                            {
                                float ang = _animTime * 2.4f + oi * (MathF.Tau / orbs) + b.Id;
                                Vector2 op = c + new Vector2(MathF.Cos(ang) * 28f, -24f + MathF.Sin(ang) * 14f);
                                VisualCraft.DrawSoftGlow(ci, op, 16f * (1f + spcNf * 0.22f), new Color(0.36f, 1f, 0.56f, Math.Clamp(0.58f * spcBoost, 0f, 0.92f)));
                                ci.DrawCircle(op, 4.2f, new Color(0.54f, 1f, 0.44f));
                            }
                            if (shownSporeMode == TowerUpgradeMode.BioPlasma)
                            {
                                // Zoom-readable Bio-Plasma crest badge
                                Vector2 pb = c + new Vector2(20f, -42f);
                                ci.DrawCircle(pb, 9.5f, new Color(0.10f, 0.06f, 0.20f, 0.92f));
                                ci.DrawArc(pb, 9.5f, 0, Mathf.Tau, 14, new Color(0.44f, 1f, 0.72f, 0.95f), 1.8f);
                                ci.DrawCircle(pb + new Vector2(0, -3.2f), 2.2f, new Color(0.54f, 1f, 0.68f));
                                ci.DrawCircle(pb + new Vector2(-3.0f, 2.2f), 2.2f, new Color(0.54f, 1f, 0.68f));
                                ci.DrawCircle(pb + new Vector2(3.0f, 2.2f), 2.2f, new Color(0.54f, 1f, 0.68f));
                            }
                            if (bLive && b.FireAnimTimer > 0f)
                                VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -34f), 36f * (b.FireAnimTimer / 0.35f) + 10f, new Color(0.42f, 1f, 0.62f, 0.85f));
                            break;
                        }
                    case BuildingType.AbyssalDen:
                        {
                            bool ownTr = b.Faction == LocalFaction && b.TrainQueue.Count > 0;
                            float p = 0.68f + 0.32f * MathF.Sin(_animTime * (ownTr ? 7.5f : 3.8f) + b.Id);
                            float anNf = _world?.NightFactor ?? 0f;
                            float anBoost = 1f + anNf * 0.55f;
                            VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, 6f), (ownTr ? 44f : 38f) * p * (1f + anNf * 0.22f), new Color(1f, 0.52f, 0.14f, (ownTr ? 0.42f : 0.30f) * p * anBoost));
                            VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -14f), (ownTr ? 32f : 24f) * p * (1f + anNf * 0.22f), new Color(0.68f, 0.22f, 0.88f, (ownTr ? 0.40f : 0.24f) * anBoost));
                            for (int ab = 0; ab < 2; ab++)
                            {
                                float at = (_animTime * (ownTr ? 0.88f : 0.46f) + ab * 0.5f + b.Id * 0.17f) % 1f;
                                Vector2 sp = c + new Vector2(MathF.Sin(_animTime * 2.7f + ab * 2.9f + b.Id) * 14f, -4f - at * 34f);
                                ci.DrawCircle(sp, (ownTr ? 2.8f : 2.2f) * (1f - at * 0.4f), new Color(0.86f, 0.26f, 0.64f, MathF.Sin(at * MathF.PI) * (ownTr ? 0.84f : 0.58f)));
                            }
                            break;
                        }
                    case BuildingType.Hovel:
                        if (_world != null && _world.NightFactor > 0.15f)
                        {
                            float wg = Math.Clamp(_world.NightFactor, 0f, 1f);
                            VisualCraft.DrawSoftGlow(ci, c + new Vector2(-10f, 4f), 16f, new Color(1f, 0.76f, 0.28f, 0.36f * wg));
                            VisualCraft.DrawSoftGlow(ci, c + new Vector2(12f, 4f), 14f, new Color(1f, 0.72f, 0.24f, 0.32f * wg));
                        }
                        for (int hs = 0; hs < 2; hs++)
                        {
                            float ht = (_animTime * 0.36f + hs * 0.5f + b.Id * 0.27f) % 1f;
                            Vector2 hovelSmokePos = c + new Vector2(12f + ht * (9f + _currentWindGust * 13f) + MathF.Sin(_animTime * 2.0f + hs + b.Id) * 2f, -26f - ht * 22f);
                            ci.DrawCircle(hovelSmokePos, 2.8f + ht * 3.4f, new Color(0.72f, 0.70f, 0.68f, MathF.Sin(ht * MathF.PI) * 0.22f));
                        }
                        break;
                    case BuildingType.Barracks:
                        {
                            float fl = MathF.Sin(_animTime * (5.9f + _currentWindGust * 4.5f) + b.Id) * (2.6f + _currentWindGust * 2.4f);
                            Vector2 barracksFlagPos = c + new Vector2(-28f, -44f);
                            Color fc = b.Faction == LocalFaction
                                ? (ColorblindMode ? new Color(0.18f, 0.88f, 1f) : new Color(0.24f, 0.64f, 1f))
                                : (ColorblindMode ? new Color(1.0f, 0.64f, 0.14f) : new Color(0.92f, 0.26f, 0.24f));
                            ci.DrawLine(barracksFlagPos + new Vector2(0, 15), barracksFlagPos, new Color(0.92f, 0.78f, 0.40f), 2f);
                            DrawTri(ci, barracksFlagPos, barracksFlagPos + new Vector2(16 + _currentWindGust * 3f, 3 + fl), barracksFlagPos + new Vector2(0, 10), fc);
                            if ((bLive && b.ActiveTraineeIds.Count > 0) || (_world?.NightFactor ?? 0f) > 0.18f)
                            {
                                float tf = 0.72f + 0.28f * MathF.Sin(_animTime * 9.5f + b.Id);
                                VisualCraft.DrawSoftGlow(ci, c + new Vector2(22f, 6f), 20f * tf, new Color(1f, 0.66f, 0.20f, 0.44f * tf));
                            }
                            break;
                        }
                    case BuildingType.BroodPit:
                        {
                            float bpulse = 0.68f + 0.32f * MathF.Sin(_animTime * 3.6f + b.Id);
                            float xnNf = _world?.NightFactor ?? 0f;
                            float xnBoost = 1f + xnNf * 0.65f;
                            VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, 2f), 22f * bpulse * (1f + xnNf * 0.25f), new Color(0.46f, 0.94f, 0.36f, 0.24f * bpulse * xnBoost));
                            for (int bm = 0; bm < 2; bm++)
                            {
                                float bt = (_animTime * 0.44f + bm * 0.5f + b.Id * 0.31f) % 1f;
                                Vector2 broodPitMote = c + new Vector2(MathF.Sin(_animTime * 2.2f + bm * 2.7f + b.Id) * 11f, 2f - bt * 24f);
                                ci.DrawCircle(broodPitMote, 2.1f * (1f - bt * 0.35f), new Color(0.58f, 1f, 0.44f, MathF.Sin(bt * MathF.PI) * 0.62f));
                            }
                            break;
                        }
                    case BuildingType.SporeNest:
                        {
                            bool ownTr = b.Faction == LocalFaction && b.TrainQueue.Count > 0;
                            float sp = 0.68f + 0.32f * MathF.Sin(_animTime * (ownTr ? 7.2f : 3.9f) + b.Id);
                            float xnNf = _world?.NightFactor ?? 0f;
                            float xnBoost = 1f + xnNf * 0.65f;
                            VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -14f), (ownTr ? 32f : 24f) * sp * (1f + xnNf * 0.25f), new Color(0.48f, 1f, 0.26f, (ownTr ? 0.38f : 0.24f) * sp * xnBoost));
                            for (int sn = 0; sn < 2; sn++)
                            {
                                float st = (_animTime * (ownTr ? 0.78f : 0.46f) + sn * 0.5f + b.Id * 0.23f) % 1f;
                                Vector2 sporeNestVent = c + new Vector2(MathF.Sin(_animTime * 2.8f + sn * 3.0f + b.Id) * 13f, -12f - st * 28f);
                                ci.DrawCircle(sporeNestVent, (ownTr ? 2.6f : 2.1f) * (1f - st * 0.35f), new Color(0.56f, 1f, 0.32f, MathF.Sin(st * MathF.PI) * (ownTr ? 0.82f : 0.60f)));
                            }
                            break;
                        }
                    case BuildingType.SiegeWorkshop:
                        {
                            bool ownTr = b.Faction == LocalFaction && b.TrainQueue.Count > 0;
                            float p = 0.68f + 0.32f * MathF.Sin(_animTime * (ownTr ? 9f : 4.2f) + b.Id);
                            float swNf = _world?.NightFactor ?? 0f;
                            float swBoost = 1f + swNf * 0.55f;
                            VisualCraft.DrawSoftGlow(ci, c + new Vector2(10f, -2f), 28f * p * (1f + swNf * 0.20f), new Color(1f, 0.50f, 0.14f, 0.36f * p * swBoost));
                            for (int sm = 0; sm < 2; sm++)
                            {
                                float st = (_animTime * (ownTr ? 0.72f : 0.42f) + sm * 0.5f + b.Id * 0.21f) % 1f;
                                Vector2 sp = c + new Vector2(-16f + st * (9f + _currentWindGust * 14f), -32f - st * 24f);
                                ci.DrawCircle(sp, 3.8f + st * 4.2f, new Color(0.50f, 0.46f, 0.44f, MathF.Sin(st * MathF.PI) * 0.26f));
                            }
                            break;
                        }
                    case BuildingType.SpawningPool:
                        {
                            float p = 0.65f + 0.35f * MathF.Sin(_animTime * 3.8f + b.Id);
                            float xnNf = _world?.NightFactor ?? 0f;
                            float xnBoost = 1f + xnNf * 0.65f;
                            VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, 4f), 28f * p * (1f + xnNf * 0.25f), new Color(0.42f, 0.96f, 0.24f, 0.26f * xnBoost));
                            for (int sb = 0; sb < 2; sb++)
                            {
                                float bt = (_animTime * 0.52f + sb * 0.5f + b.Id * 0.29f) % 1f;
                                Vector2 bp = c + new Vector2((sb == 0 ? -11f : 10f) + MathF.Sin(_animTime * 2.5f + sb) * 3f, 6f - bt * 22f);
                                ci.DrawCircle(bp, 2.4f + bt * 1.4f, new Color(0.50f, 1f, 0.28f, MathF.Sin(bt * MathF.PI) * 0.58f));
                            }
                            break;
                        }
                    case BuildingType.EvoChamber:
                        {
                            bool upg = b.ActiveUpgrade != UpgradeKind.None;
                            float p = 0.70f + 0.30f * MathF.Sin(_animTime * (upg ? 6.2f : 3.2f) + b.Id);
                            float ecNf = _world?.NightFactor ?? 0f;
                            float ecBoost = 1f + ecNf * 0.55f;
                            VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -8f), (upg ? 30f : 24f) * p * (1f + ecNf * 0.22f), new Color(0.32f, 0.94f, 0.70f, (upg ? 0.36f : 0.24f) * ecBoost));
                            for (int em = 0; em < 2; em++)
                            {
                                float wt = (_animTime * (upg ? 0.85f : 0.45f) + em * 0.5f + b.Id * 0.27f) % 1f;
                                float ang = _animTime * (upg ? 3.8f : 2.2f) + em * MathF.PI + b.Id;
                                Vector2 wp = c + new Vector2(MathF.Cos(ang) * (12f + wt * 6f), 2f - wt * 32f);
                                ci.DrawCircle(wp, 2.3f * (1f - wt * 0.35f), new Color(0.38f, 1f, 0.78f, MathF.Sin(wt * MathF.PI) * (upg ? 0.86f : 0.62f)));
                            }
                            break;
                        }
                    case BuildingType.BioSpire:
                        {
                            float p = 0.72f + 0.28f * MathF.Sin(_animTime * 4.6f + b.Id);
                            float bsNf2 = _world?.NightFactor ?? 0f;
                            float bsBoost = 1f + bsNf2 * 0.55f;
                            VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -40f), 24f * p * (1f + bsNf2 * 0.22f), new Color(0.76f, 0.34f, 1f, 0.48f * p * bsBoost));
                            for (int bs = 0; bs < 2; bs++)
                            {
                                float bt = (_animTime * 0.46f + bs * 0.5f + b.Id * 0.31f) % 1f;
                                Vector2 bp = c + new Vector2(MathF.Sin(_animTime * 2.4f + bs * 3.1f + b.Id) * 14f, -34f - bt * 28f);
                                ci.DrawCircle(bp, 2.3f, new Color(0.84f, 0.44f, 1f, MathF.Sin(bt * MathF.PI) * 0.72f));
                            }
                            break;
                        }
                    case BuildingType.AltarOfLords:
                        {
                            bool upg = b.ActiveUpgrade != UpgradeKind.None;
                            float p = 0.7f + 0.3f * MathF.Sin(_animTime * (upg ? 7.0f : 4.5f) + b.Id);
                            float anNf = _world?.NightFactor ?? 0f;
                            float anBoost = 1f + anNf * 0.55f;
                            VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -8f), (upg ? 38f : 30f) * p * (1f + anNf * 0.22f), new Color(1f, 0.86f, 0.32f, (upg ? 0.42f : 0.28f) * p * anBoost));
                            for (int sm = 0; sm < 3; sm++)
                            {
                                float mt = (_animTime * (upg ? 0.78f : 0.42f) + sm * 0.33f + b.Id * 0.23f) % 1f;
                                float ang = _animTime * 2.0f + sm * (MathF.Tau / 3f) + b.Id;
                                Vector2 mp = c + new Vector2(MathF.Cos(ang) * 16f, -6f - mt * (upg ? 44f : 34f));
                                ci.DrawCircle(mp, (upg ? 2.6f : 2.1f) * (1f - mt * 0.3f), new Color(1f, 0.94f, 0.62f, MathF.Sin(mt * MathF.PI) * (upg ? 0.88f : 0.68f)));
                            }
                            break;
                        }
                }
                // Upgraded Blacksmith / Sanctum / Mill / Stables / Roost visual mastery pips & glow
                if (b.Faction == LocalFaction && _world != null)
                {
                    var bFs = _world.GetFaction(b.Faction);
                    int bUpLv = b.Type switch
                    {
                        BuildingType.Blacksmith => Math.Max(bFs.WeaponUpgradeLevel, Math.Max(bFs.ArmorUpgradeLevel, bFs.SiegeEngineeringLevel)),
                        BuildingType.Barracks => bFs.BattleTacticsLevel,
                        BuildingType.ArcaneSanctum => bFs.ArcaneUpgradeLevel,
                        BuildingType.LumberMill => Math.Max(bFs.MasonryUpgradeLevel, bFs.TimberAxesLevel),
                        BuildingType.Stables => bFs.WarBardingLevel,
                        BuildingType.DragonRoost or BuildingType.BioSpire => bFs.DragonScaleLevel,
                        BuildingType.SiegeWorkshop => bFs.SiegeEngineeringLevel,
                        BuildingType.AltarOfLords => bFs.SanctuaryUpgradeLevel,
                        BuildingType.SpawningPool => bFs.BattleTacticsLevel,
                        BuildingType.EvoChamber => Math.Max(bFs.WeaponUpgradeLevel, Math.Max(bFs.ArmorUpgradeLevel, Math.Max(bFs.ArcaneUpgradeLevel,
                            Math.Max(bFs.SanctuaryUpgradeLevel, Math.Max(bFs.MasonryUpgradeLevel, Math.Max(bFs.TimberAxesLevel, Math.Max(bFs.WarBardingLevel, Math.Max(bFs.DragonScaleLevel, bFs.SiegeEngineeringLevel)))))))),
                        _ => 0
                    };
                    if (bUpLv > 0)
                    {
                        Color uCol = b.Spec.IsOrganic ? new Color(0.54f, 1f, 0.34f) : new Color(1f, 0.86f, 0.32f);
                        float p = 0.65f + 0.35f * MathF.Sin(_animTime * 3.5f + b.Id);
                        VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -14f), 28f + bUpLv * 8f, new Color(uCol.R, uCol.G, uCol.B, 0.14f * bUpLv * p));
                        for (int pi = 0; pi < bUpLv; pi++)
                        {
                            Vector2 masteryGemPip = new(rect.End.X - 10f - pi * 12f, tl.Y + 10f);
                            DrawQuad(ci, masteryGemPip + new Vector2(0, -5.6f), masteryGemPip + new Vector2(4.6f, 0),
                                masteryGemPip + new Vector2(0, 5.6f), masteryGemPip + new Vector2(-4.6f, 0),
                                new Color(0.06f, 0.06f, 0.09f, 0.92f));
                            DrawQuad(ci, masteryGemPip + new Vector2(0, -3.9f), masteryGemPip + new Vector2(3.1f, 0),
                                masteryGemPip + new Vector2(0, 3.9f), masteryGemPip + new Vector2(-3.1f, 0), uCol);
                            ci.DrawCircle(masteryGemPip + new Vector2(-0.8f, -1.2f), 1.1f, new Color(1f, 1f, 1f, 0.88f));
                        }
                    }
                }
            }

            // Damaged building structural flames & bleeding Xeno carapace fissures (escalates across 3 HP tiers)
            if (!IsTitleDiorama && b.IsConstructed && b.HpRatio < 0.58f && (b.Faction == LocalFaction || IsBuildingFootprintVisible(b)))
            {
                int dmgTier = b.HpRatio < 0.24f ? 3 : (b.HpRatio < 0.40f ? 2 : 1);
                float bwHalf = rect.Size.X * 0.28f;
                if (b.Spec.IsOrganic)
                {
                    for (int fi = 0; fi < dmgTier; fi++)
                    {
                        float fxOff = fi == 0 ? 0f : (fi == 1 ? -bwHalf : bwHalf);
                        float fyOff = fi == 1 ? -6f : (fi == 2 ? 4f : -12f);
                        Vector2 fp = c + new Vector2(fxOff, fyOff);
                        float fPulse = 0.65f + 0.35f * MathF.Sin(_animTime * (5.2f + fi * 1.4f) + b.Id * 1.3f + fi);
                        VisualCraft.DrawSoftGlow(ci, fp, 16f + dmgTier * 3f, new Color(0.72f, 0.14f, 0.54f, 0.28f * fPulse));
                        ci.DrawLine(fp + new Vector2(-6f, -4f), fp + new Vector2(2f, 1f), new Color(0.88f, 0.20f, 0.62f, 0.88f), 2.1f);
                        ci.DrawLine(fp + new Vector2(2f, 1f), fp + new Vector2(7f, 6f), new Color(0.56f, 0.98f, 0.26f, 0.82f), 1.6f);
                        float dripT = (_animTime * (0.95f + fi * 0.22f) + b.Id * 0.19f + fi * 0.37f) % 1.0f;
                        Vector2 dp = fp + new Vector2(2f, 2f + dripT * 18f);
                        ci.DrawCircle(dp, 2.3f * (1f - dripT * 0.35f), new Color(0.52f, 0.98f, 0.28f, MathF.Sin(dripT * MathF.PI) * 0.90f));
                    }
                }
                else
                {
                    for (int fi = 0; fi < dmgTier; fi++)
                    {
                        float fxOff = fi == 0 ? 0f : (fi == 1 ? -bwHalf : bwHalf);
                        float fyOff = fi == 1 ? -10f : (fi == 2 ? -4f : -18f);
                        Vector2 fp = c + new Vector2(fxOff, fyOff);
                        float flick = 0.72f + 0.28f * MathF.Sin(_animTime * (10.5f + fi * 2.3f) + b.Id + fi * 1.9f);
                        float sway = MathF.Sin(_animTime * 8.4f + b.Id + fi * 2.1f) * 3.5f;
                        float fh = (12f + dmgTier * 3.5f) * flick;
                        VisualCraft.DrawSoftGlow(ci, fp + new Vector2(0f, -fh * 0.35f), 18f + dmgTier * 4f, new Color(1f, 0.44f, 0.10f, 0.28f * flick));
                        DrawTri(ci, fp + new Vector2(-6.5f, 3f), fp + new Vector2(6.5f, 3f), fp + new Vector2(sway, -fh), new Color(0.98f, 0.38f, 0.08f, 0.88f));
                        DrawTri(ci, fp + new Vector2(-3.6f, 2.5f), fp + new Vector2(3.6f, 2.5f), fp + new Vector2(sway * 0.7f, -fh * 0.68f), new Color(1f, 0.86f, 0.26f, 0.92f));
                    }
                }
            }

            // Active Dojo training uses DrawHouseProgressPill (no redundant rotating ground circle!)

            // Elemental aura glow for ANY building currently researching an upgrade (own faction only)
            if (b.ActiveUpgrade != UpgradeKind.None && b.Faction == LocalFaction && b.IsConstructed)
            {
                Color glowCol = b.ActiveUpgrade switch
                {
                    UpgradeKind.Weapons => new Color(1f, 0.46f, 0.22f),
                    UpgradeKind.Armor => new Color(0.46f, 0.78f, 1f),
                    UpgradeKind.ArcaneMastery => new Color(0.76f, 0.46f, 1f),
                    UpgradeKind.SacredVigor => new Color(1f, 0.84f, 0.30f),
                    UpgradeKind.FortifiedMasonry => new Color(0.92f, 0.70f, 0.38f),
                    UpgradeKind.TimberAxes => new Color(0.46f, 0.88f, 0.46f),
                    UpgradeKind.WarBarding => new Color(0.42f, 0.78f, 0.98f),
                    UpgradeKind.DragonfireScale => new Color(1f, 0.42f, 0.14f),
                    UpgradeKind.SiegeEngineering => new Color(0.95f, 0.66f, 0.28f),
                    UpgradeKind.BattleTactics => new Color(1f, 0.74f, 0.26f),
                    UpgradeKind.KeepTierUpgrade => new Color(1f, 0.90f, 0.36f),
                    _ => new Color(1f, 0.80f, 0.30f)
                };
                VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -10), 48f + MathF.Sin(_animTime * 8f) * 6f, new Color(glowCol.R, glowCol.G, glowCol.B, 0.32f));
            }
            else if (b.PendingTowerUpgrade != TowerUpgradeMode.None && b.Faction == LocalFaction && b.IsConstructed)
            {
                Color tGlow = b.PendingTowerUpgrade switch
                {
                    TowerUpgradeMode.ArcaneFrost => new Color(0.34f, 0.86f, 1f),
                    TowerUpgradeMode.HeavyCannon => new Color(1f, 0.56f, 0.22f),
                    TowerUpgradeMode.VenomAcid => new Color(0.56f, 0.96f, 0.26f),
                    TowerUpgradeMode.BioPlasma => new Color(0.32f, 0.96f, 0.68f),
                    _ => new Color(1f, 0.80f, 0.30f)
                };
                VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -10), 42f + MathF.Sin(_animTime * 7.5f) * 5f, new Color(tGlow.R, tGlow.G, tGlow.B, 0.30f));
                for (int tm = 0; tm < 2; tm++)
                {
                    float mt = (_animTime * 0.85f + tm * 0.5f + b.Id * 0.19f) % 1f;
                    float ang = _animTime * 4.2f + tm * MathF.PI + b.Id;
                    Vector2 mp = c + new Vector2(MathF.Cos(ang) * 16f, -6f - mt * 34f);
                    ci.DrawCircle(mp, 2.5f * (1f - mt * 0.3f), new Color(tGlow.R, tGlow.G, tGlow.B, MathF.Sin(mt * MathF.PI) * 0.90f));
                }
            }

            // Always-visible compact Building HP & Construction status bar with crisp frame
            // For enemy buildings, only show live HP/build overlays while footprint is currently Visible (zero fog leak!)
            if (!IsTitleDiorama && (b.Faction == LocalFaction || IsBuildingFootprintVisible(b)))
            {
                bool isSel = b.Id == SelectedBuildingId;
                bool isDamaged = b.IsConstructed && b.HpRatio < 0.99f;
                float ratio = b.IsConstructed ? b.HpRatio : b.BuildRatio;
                Color fill = !b.IsConstructed
                    ? (b.Spec.IsOrganic ? new Color(0.50f, 0.96f, 0.32f) : new Color(0.95f, 0.74f, 0.26f))
                    : (ColorblindMode
                        ? (b.HpRatio > 0.55f ? new Color(0.18f, 0.88f, 1f) : (b.HpRatio > 0.28f ? new Color(1f, 0.76f, 0.16f) : new Color(0.96f, 0.46f, 0.08f)))
                        : (b.HpRatio > 0.55f ? new Color(0.32f, 0.88f, 0.38f) : (b.HpRatio > 0.28f ? new Color(0.96f, 0.74f, 0.22f) : new Color(0.96f, 0.28f, 0.24f))));
                float barW = rect.Size.X;
                float barH = isSel || isDamaged ? 7f : 5f;
                Rect2 bar = new(tl.X, rect.End.Y + 4, barW, barH);
                ci.DrawRect(bar, new Color(0.05f, 0.06f, 0.10f, 0.90f));
                float fillW = MathF.Max(0f, (barW - 2f) * ratio);
                ci.DrawRect(new Rect2(bar.Position.X + 1f, bar.Position.Y + 1f, fillW, barH - 2f), fill);
                if (fillW > 2f)
                {
                    Color bldgHpShine = new(MathF.Min(1f, fill.R + 0.30f), MathF.Min(1f, fill.G + 0.30f), MathF.Min(1f, fill.B + 0.30f), 0.60f);
                    ci.DrawRect(new Rect2(bar.Position.X + 1f, bar.Position.Y + 1f, fillW, 1.5f), bldgHpShine);
                }
                if (b.IsConstructed && b.MaxHp >= 500f)
                {
                    int bSegs = Math.Min(6, (int)(b.MaxHp / 250f));
                    Color bTickCol = new(0.05f, 0.05f, 0.08f, 0.68f);
                    for (int bi = 1; bi <= bSegs; bi++)
                    {
                        float bx = bar.Position.X + 1f + (barW - 2f) * (bi * 250f / b.MaxHp);
                        if (bx >= bar.End.X - 3f) break;
                        ci.DrawLine(new Vector2(bx, bar.Position.Y + 1f), new Vector2(bx, bar.End.Y - 1f), bTickCol, 1.0f);
                    }
                }
                Color borderCol = b.Faction == FactionId.Ally
                    ? new Color(0.24f, 0.92f, 0.68f, 0.92f)
                    : (b.Faction == FactionId.Rogue
                        ? new Color(0.98f, 0.58f, 0.16f, 0.92f)
                        : (b.Faction != LocalFaction && b.Faction != FactionId.Neutral
                            ? (ColorblindMode ? new Color(1f, 0.68f, 0.14f, 0.92f) : new Color(0.92f, 0.32f, 0.28f, 0.85f))
                            : (isSel ? new Color(1f, 0.88f, 0.36f, 0.95f) : new Color(0.55f, 0.52f, 0.44f, 0.65f))));
                ci.DrawRect(bar, borderCol, false, 1f);
                if ((isSel || isDamaged) && _fontBold != null)
                {
                    int hpKey = b.IsConstructed ? ((((int)b.Hp) << 16) ^ ((int)b.MaxHp) ^ 0x40000000) : (((int)(b.BuildRatio * 100)) | (b.Spec.IsOrganic ? 0x1000 : 0));
                    if (!_bldgHpTextCache.TryGetValue(b.Id, out var hpEnt) || hpEnt.Key != hpKey)
                    {
                        string hpTxt = b.IsConstructed ? $"{(int)b.Hp}/{(int)b.MaxHp}" : $"{(b.Spec.IsOrganic ? "MORPH" : "BUILD")} {(int)(b.BuildRatio * 100)}%";
                        hpEnt = (hpKey, hpTxt);
                        _bldgHpTextCache[b.Id] = hpEnt;
                    }
                    float hpW = MathF.Max(48f, _fontBold.GetStringSize(hpEnt.Text, HorizontalAlignment.Left, -1, 11).X + 12f);
                    Rect2 bldgHpPill = new(bar.Position.X, bar.End.Y + 2f, hpW, 15f);
                    ci.DrawRect(new Rect2(bldgHpPill.Position + new Vector2(1f, 1.5f), bldgHpPill.Size), new Color(0f, 0f, 0f, 0.45f));
                    ci.DrawRect(bldgHpPill, new Color(0.04f, 0.05f, 0.09f, 0.88f));
                    ci.DrawLine(new Vector2(bldgHpPill.Position.X + 2f, bldgHpPill.Position.Y + 1f), new Vector2(bldgHpPill.End.X - 2f, bldgHpPill.Position.Y + 1f), new Color(borderCol.R, borderCol.G, borderCol.B, 0.28f), 1.0f);
                    ci.DrawRect(bldgHpPill, new Color(borderCol.R, borderCol.G, borderCol.B, 0.78f), false, 1.05f);
                    ci.DrawString(_fontBold, new Vector2(bldgHpPill.Position.X + 6f, bldgHpPill.Position.Y + 11.5f), hpEnt.Text, HorizontalAlignment.Left, -1, 11,
                        new Color(0.98f, 0.96f, 0.88f, 0.96f));
                }
            }

            // Mission-critical Arcane Ward Dome & Ward Pylon Beacons (visible even in explored shroud so scouted objectives read clearly!)
            if (!IsTitleDiorama && _world != null && (b.Faction == LocalFaction || IsBuildingFootprintExplored(b)))
            {
                if (b.IsConstructed && b.ShieldNodeGroupId > 0 && _world.HasAliveWardPylon(b.ShieldNodeGroupId))
                {
                    float wp = 0.5f + 0.5f * MathF.Sin(_animTime * 4.2f + b.Id);
                    float wRad = MathF.Max(rect.Size.X, rect.Size.Y) * 0.64f;
                    Vector2 bc = new(b.Center.X, b.Center.Y);
                    // Glowing cyan energy tether beams linking each alive Ward Pylon to this shielded Citadel
                    for (int pi = 0; pi < _world.Buildings.Count; pi++)
                    {
                        var pb = _world.Buildings[pi];
                        if (!pb.IsAlive || !pb.IsConstructed || !pb.IsWardPylon || pb.WardGroupId != b.ShieldNodeGroupId) continue;
                        Vector2 pc = new(pb.Center.X, pb.Center.Y);
                        ci.DrawLine(pc, bc, new Color(0.28f, 0.74f, 1.0f, 0.24f), 5.5f);
                        ci.DrawLine(pc, bc, new Color(0.72f, 0.94f, 1.0f, 0.78f), 2.0f);
                        Vector2 pBeamVec = bc - pc;
                        float pBeamLen = pBeamVec.Length();
                        Vector2 pBeamDir = pBeamLen > 1f ? pBeamVec / pBeamLen : Vector2.Right;
                        Vector2 pBeamPerp = new(-pBeamDir.Y, pBeamDir.X);
                        for (int m = 0; m < 2; m++)
                        {
                            float t = (_animTime * 0.65f + m * 0.5f + pb.Id * 0.17f) % 1f;
                            Vector2 mp = pc.Lerp(bc, t);
                            VisualCraft.DrawSoftGlow(ci, mp, 9f, new Color(0.45f, 0.86f, 1.0f, 0.55f));
                            ci.DrawCircle(mp, 3.0f, new Color(0.88f, 0.98f, 1.0f, 0.95f));
                            if (pBeamLen > 24f)
                            {
                                ci.DrawLine(mp - pBeamDir * 7f + pBeamPerp * 5f, mp + pBeamDir * 2f, new Color(0.88f, 0.98f, 1.0f, 0.95f), 2.0f);
                                ci.DrawLine(mp - pBeamDir * 7f - pBeamPerp * 5f, mp + pBeamDir * 2f, new Color(0.88f, 0.98f, 1.0f, 0.95f), 2.0f);
                            }
                        }
                    }
                    ci.DrawCircle(bc, wRad, new Color(0.36f, 0.72f, 1.0f, 0.08f + wp * 0.04f));
                    VisualCraft.DrawSoftGlow(ci, bc, wRad * 1.18f, new Color(0.42f, 0.74f, 1.0f, 0.18f + wp * 0.12f));
                    ci.DrawArc(bc, wRad, 0, Mathf.Tau, 40, new Color(0.54f, 0.86f, 1.0f, 0.62f + wp * 0.30f), 3.0f);
                    ci.DrawArc(bc, wRad * 0.88f, 0, Mathf.Tau, 32, new Color(0.76f, 0.94f, 1.0f, 0.30f + wp * 0.20f), 1.6f);
                    for (int ri = 0; ri < 6; ri++)
                    {
                        float rAng = _animTime * 0.55f + ri * (MathF.Tau / 6f) + b.Id * 0.3f;
                        Vector2 wardRunePt = bc + new Vector2(MathF.Cos(rAng) * wRad, MathF.Sin(rAng) * wRad);
                        DrawQuad(ci, wardRunePt + new Vector2(0, -4.5f), wardRunePt + new Vector2(3.5f, 0),
                            wardRunePt + new Vector2(0, 4.5f), wardRunePt + new Vector2(-3.5f, 0),
                            new Color(0.76f, 0.96f, 1.0f, 0.78f + wp * 0.20f));
                    }
                    if (_fontBold != null)
                        DrawWorldLabelPill(ci, new Vector2(b.Center.X, rect.Position.Y - 16f), "WARDED", new Color(0.72f, 0.94f, 1.0f, 0.98f));
                }
                else if (b.IsConstructed && b.IsWardPylon)
                {
                    float pp = 0.5f + 0.5f * MathF.Sin(_animTime * 5.2f + b.Id);
                    Vector2 pc = new(b.Center.X, b.Center.Y);
                    VisualCraft.DrawSoftGlow(ci, pc, rect.Size.X * 0.72f, new Color(1.0f, 0.82f, 0.24f, 0.22f + pp * 0.14f));
                    ci.DrawArc(pc, rect.Size.X * 0.60f + pp * 4f, 0, Mathf.Tau, 28, new Color(1.0f, 0.86f, 0.28f, 0.72f + pp * 0.24f), 2.6f);
                    Vector2 pylonSpireTop = pc + new Vector2(0, -64f - pp * 12f);
                    ci.DrawLine(pc + new Vector2(0, -14f), pylonSpireTop, new Color(1.0f, 0.86f, 0.32f, 0.22f + pp * 0.14f), 9.0f);
                    ci.DrawLine(pc + new Vector2(0, -14f), pylonSpireTop, new Color(0.84f, 0.98f, 1.0f, 0.58f + pp * 0.22f), 2.4f);
                    for (int ps = 0; ps < 2; ps++)
                    {
                        float pst = (_animTime * 0.72f + ps * 0.5f + b.Id * 0.19f) % 1.0f;
                        Vector2 psp = pc + new Vector2(MathF.Sin(_animTime * 3.1f + ps * 3.14f + b.Id) * 9f, -12f - pst * 56f);
                        ci.DrawCircle(psp, 2.3f * (1f - pst * 0.35f), new Color(1.0f, 0.94f, 0.54f, MathF.Sin(pst * MathF.PI) * 0.86f));
                    }
                    if (_fontBold != null)
                        DrawWorldLabelPill(ci, new Vector2(b.Center.X, rect.Position.Y - 16f), "PYLON", new Color(1.0f, 0.92f, 0.44f, 0.98f));
                }
            }

            // Zero-GC battle-damage smoke/flames (Iron Crown) & rising bio-ichor/spores (Xeno Hive) below 60% HP
            if (b.IsConstructed && b.HpRatio < 0.60f && !IsTitleDiorama && (b.Faction == LocalFaction || IsBuildingFootprintVisible(b)))
            {
                float dmgSev = Math.Clamp((0.60f - b.HpRatio) / 0.45f, 0.25f, 1.0f);
                if (b.Spec.IsOrganic)
                {
                    for (int si = 0; si < 3; si++)
                    {
                        float st = (_animTime * 0.58f + si * 0.333f + b.Id * 0.19f) % 1.0f;
                        float sa = MathF.Sin(st * MathF.PI) * 0.56f * dmgSev;
                        Vector2 sp = c + new Vector2((si - 1) * (w * 0.20f) + MathF.Sin(_animTime * 2.4f + si * 1.9f + b.Id) * 6f, -h * 0.18f - st * 34f);
                        Color icCol = (si & 1) == 0 ? new Color(0.46f, 0.96f, 0.26f, sa) : new Color(0.76f, 0.34f, 0.98f, sa);
                        ci.DrawCircle(sp, 3.0f + st * 2.8f, icCol);
                    }
                }
                else
                {
                    for (int si = 0; si < 3; si++)
                    {
                        float st = (_animTime * 0.46f + si * 0.333f + b.Id * 0.17f) % 1.0f;
                        float sa = MathF.Sin(st * MathF.PI) * 0.42f * dmgSev;
                        Vector2 sp = c + new Vector2((si - 1) * (w * 0.22f) + st * (14f + _currentWindGust * 16f), -h * 0.20f - st * 42f);
                        ci.DrawCircle(sp, 5.2f + st * 6.5f, new Color(0.14f, 0.13f, 0.14f, sa));
                    }
                    if (b.HpRatio < 0.35f)
                    {
                        for (int fi = 0; fi < 2; fi++)
                        {
                            float ft = (_animTime * 1.15f + fi * 0.5f + b.Id * 0.23f) % 1.0f;
                            float fa = MathF.Sin(ft * MathF.PI) * 0.88f;
                            Vector2 fp = c + new Vector2((fi == 0 ? -1f : 1f) * (w * 0.16f) + MathF.Sin(_animTime * 7.5f + fi * 2.3f) * 3.5f, -h * 0.10f - ft * 24f);
                            ci.DrawCircle(fp, 2.4f + (1f - ft) * 1.8f, new Color(1.0f, 0.56f + ft * 0.28f, 0.14f, fa));
                        }
                    }
                }
            }

            // Critical Keep/Overhive distress pulse when below 40% HP
            if (b.Faction == LocalFaction && b.Type is BuildingType.Keep or BuildingType.Overhive && b.IsConstructed && b.HpRatio < 0.40f)
            {
                float dp = 0.5f + 0.5f * MathF.Sin(_animTime * 7.5f);
                Color dCol = ColorblindMode ? new Color(1f, 0.62f, 0.10f, 0.45f + dp * 0.42f) : new Color(1f, 0.22f, 0.18f, 0.45f + dp * 0.42f);
                float dRad = MathF.Max(w, h) * 0.64f + dp * 12f;
                ci.DrawArc(c, dRad, 0f, Mathf.Tau, 36, dCol, 3.2f);
                VisualCraft.DrawSoftGlow(ci, c, dRad * 1.12f, new Color(dCol.R, dCol.G, dCol.B, 0.18f * dp));
                if (_fontBold != null)
                {
                    Vector2 keepCritPillPos = new(b.Center.X, rect.Position.Y - 18f - dp * 4f);
                    string critLbl = b.Spec.IsOrganic ? "HIVE CRITICAL" : "KEEP CRITICAL";
                    DrawWorldLabelPill(ci, keepCritPillPos, critLbl, new Color(dCol.R, dCol.G, dCol.B, 0.98f), 11);
                }
            }

            // Selected defensive tower attack-range ring (matches SimulationWorld.GetEffectiveTowerRange!)
            if (b.Id == SelectedBuildingId && b.Faction == LocalFaction && b.IsConstructed && b.Spec.AttackRange > 0f && _world != null)
            {
                float tRange = _world.GetEffectiveTowerRange(b);
                Color ringCol = b.TowerMode switch
                {
                    TowerUpgradeMode.ArcaneFrost => new Color(0.38f, 0.84f, 1.0f),
                    TowerUpgradeMode.HeavyCannon => new Color(1.0f, 0.62f, 0.24f),
                    TowerUpgradeMode.VenomAcid => new Color(0.46f, 0.94f, 0.34f),
                    TowerUpgradeMode.BioPlasma => new Color(0.54f, 0.96f, 0.72f),
                    _ => b.Type == BuildingType.SpineCrawler ? new Color(0.46f, 0.94f, 0.34f)
                        : (b.Type == BuildingType.SporeCannon ? new Color(0.54f, 0.96f, 0.72f) : new Color(1.0f, 0.86f, 0.36f))
                };
                ci.DrawCircle(c, tRange, new Color(ringCol.R, ringCol.G, ringCol.B, 0.06f));
                ci.DrawArc(c, tRange, 0f, Mathf.Tau, 56, new Color(ringCol.R, ringCol.G, ringCol.B, 0.56f), 2.0f);
                for (int tt = 0; tt < 4; tt++)
                {
                    float tang = tt * MathF.PI * 0.5f;
                    Vector2 tDir = new(MathF.Cos(tang), MathF.Sin(tang));
                    Vector2 towerRangeTick = c + tDir * tRange;
                    ci.DrawLine(towerRangeTick - tDir * 9f, towerRangeTick + tDir * 4f, new Color(ringCol.R, ringCol.G, ringCol.B, 0.88f), 2.0f);
                }
                if (_fontBold != null)
                    DrawWorldLabelPill(ci, c + new Vector2(0f, -tRange - 11f), $"RNG {(int)tRange}", new Color(ringCol.R, ringCol.G, ringCol.B, 0.96f), 10);
            }

            // Animated rally point banner (tracks moving Hero/Officer target live; turns gold/emerald on Ore/Timber!)
            if ((b.Id == SelectedBuildingId || b.Id == PendingRallyBuildingId) && b.Faction == LocalFaction && b.SupportsRallyPoint && b.IsConstructed)
            {
                UnitEntity? followU = (b.RallyTargetUnitId >= 0 && _world != null) ? _world.GetUnit(b.RallyTargetUnitId) : null;
                if (followU != null && (!followU.IsAlive || followU.IsHiddenInside || followU.Faction != LocalFaction)) followU = null;
                Vector2 rp = followU != null ? new Vector2(followU.Position.X, followU.Position.Y) : new Vector2(b.RallyPoint.X, b.RallyPoint.Y);
                TileKind rallyTileKind = (followU == null && b.RallyResourceTile.HasValue && _world != null)
                    ? _world.Map.GetTile(b.RallyResourceTile.Value.X, b.RallyResourceTile.Value.Y)
                    : TileKind.Grass;
                bool isResRally = followU == null && b.RallyResourceTile.HasValue && _world != null
                    && (rallyTileKind == TileKind.OreVein || rallyTileKind == TileKind.Forest)
                    && _world.Map.GetResource(b.RallyResourceTile.Value.X, b.RallyResourceTile.Value.Y) > 0;
                bool isOre = isResRally && rallyTileKind == TileKind.OreVein;
                bool isXenoRally = b.Spec.IsOrganic;
                Color lineCol = followU != null ? new Color(0.38f, 0.92f, 1f, 0.86f)
                    : (isResRally ? (isOre ? new Color(1f, 0.84f, 0.24f, 0.88f) : new Color(0.38f, 0.92f, 0.44f, 0.88f))
                        : (isXenoRally ? new Color(0.76f, 0.36f, 0.98f, 0.84f) : new Color(1f, 0.86f, 0.34f, 0.70f)));
                Color flagCol = followU != null ? new Color(0.32f, 0.88f, 1f, 0.96f)
                    : (isResRally ? (isOre ? new Color(1f, 0.78f, 0.16f, 0.96f) : new Color(0.28f, 0.86f, 0.38f, 0.96f))
                        : (isXenoRally ? new Color(0.68f, 0.30f, 0.96f, 0.96f) : new Color(0.32f, 0.72f, 1f, 0.95f)));
                Vector2 delta = rp - c;
                float total = delta.Length();
                if (total > 16f)
                {
                    Vector2 dir = delta / total;
                    Vector2 perp = new(-dir.Y, dir.X);
                    float scroll = (_animTime * 42f) % 18f;
                    for (float d = 16f + scroll; d < total - 10f; d += 18f)
                        ci.DrawLine(c + dir * d, c + dir * MathF.Min(d + 9f, total - 10f), lineCol, (isResRally || followU != null) ? 3.0f : 2.5f);
                    // Animated directional chevron showing flow even when rally flag is off-screen
                    float chevD = 24f + ((_animTime * 72f) % MathF.Max(36f, total - 32f));
                    if (chevD < total - 12f)
                    {
                        Vector2 tip = c + dir * chevD;
                        ci.DrawLine(tip - dir * 8f + perp * 6f, tip, lineCol, 2.4f);
                        ci.DrawLine(tip - dir * 8f - perp * 6f, tip, lineCol, 2.4f);
                    }
                }
                float rpPulse = 0.72f + 0.28f * MathF.Sin(_animTime * 5.2f);
                ci.DrawArc(rp, (followU != null ? 20f : 10f) + rpPulse * 4f, 0, Mathf.Tau, 20, new Color(flagCol.R, flagCol.G, flagCol.B, (followU != null ? 0.82f : 0.42f) * rpPulse), followU != null ? 2.4f : 1.8f);
                if (followU == null)
                {
                    if (isXenoRally)
                    {
                        float sway = MathF.Sin(_animTime * 4.4f) * 2.8f;
                        Vector2 mid = rp + new Vector2(sway * 0.45f, -15f);
                        Vector2 tipBulb = rp + new Vector2(sway, -30f);
                        ci.DrawCircle(rp + new Vector2(1.5f, 2f), 9.0f, new Color(0f, 0f, 0f, 0.38f));
                        ci.DrawCircle(rp, 8.2f, new Color(0.24f, 0.08f, 0.30f, 0.92f));
                        ci.DrawCircle(rp, 4.6f, new Color(flagCol.R, flagCol.G, flagCol.B, 0.78f * rpPulse));
                        ci.DrawLine(rp + new Vector2(-1f, 0f), mid + new Vector2(-1f, 0f), new Color(0.16f, 0.06f, 0.22f, 0.90f), 4.0f);
                        ci.DrawLine(mid + new Vector2(-1f, 0f), tipBulb + new Vector2(-0.8f, 0f), new Color(0.16f, 0.06f, 0.22f, 0.90f), 3.0f);
                        ci.DrawLine(rp, mid, new Color(0.50f, 0.20f, 0.68f, 0.95f), 2.8f);
                        ci.DrawLine(mid, tipBulb, new Color(flagCol.R, flagCol.G, flagCol.B, 0.95f), 2.1f);
                        VisualCraft.DrawSoftGlow(ci, tipBulb, 13f + rpPulse * 4f, new Color(flagCol.R, flagCol.G, flagCol.B, 0.46f));
                        ci.DrawCircle(tipBulb, 5.2f + rpPulse * 1.1f, flagCol);
                        ci.DrawCircle(tipBulb + new Vector2(-1f, -1f), 2.3f, new Color(0.86f, 1f, 0.62f, 0.94f));
                        for (int sm = 0; sm < 3; sm++)
                        {
                            float mt = (_animTime * 0.68f + sm * 0.33f) % 1f;
                            Vector2 motePos = tipBulb + new Vector2(MathF.Sin(_animTime * 3.1f + sm * 2.1f) * 9f, -4f - mt * 24f);
                            ci.DrawCircle(motePos, 1.9f * (1f - mt * 0.35f), new Color(0.74f, 1f, 0.44f, MathF.Sin(mt * MathF.PI) * 0.85f));
                        }
                    }
                    else
                    {
                        float glowR = isResRally ? 11.5f : 9.5f;
                        ci.DrawCircle(rp, glowR, new Color(flagCol.R, flagCol.G, flagCol.B, 0.22f * rpPulse));
                        ci.DrawCircle(rp + new Vector2(1.5f, 1.5f), 4.5f, new Color(0f, 0f, 0f, 0.35f));
                        ci.DrawCircle(rp, isResRally ? 6.2f : 4.8f, new Color(flagCol.R, flagCol.G, flagCol.B, 0.68f));
                        // Brass-and-gold flagpole with subtle shadow shaft and spearhead finial
                        ci.DrawLine(rp + new Vector2(-1f, 0), rp + new Vector2(-1f, -32f), new Color(0.28f, 0.20f, 0.10f, 0.85f), 2.2f);
                        ci.DrawLine(rp, rp + new Vector2(0, -32f), new Color(0.95f, 0.83f, 0.45f), 2.4f);
                        Vector2 finialTip = rp + new Vector2(0, -38f);
                        DrawTri(ci, finialTip, rp + new Vector2(-3.2f, -32.2f), rp + new Vector2(3.2f, -32.2f), new Color(0.98f, 0.88f, 0.48f));
                        // Wind-coupled 2-segment fluttering banner with lagging tail wave
                        float fl1 = MathF.Sin(_animTime * 6.8f) * 2.1f;
                        float fl2 = MathF.Sin(_animTime * 6.8f - 1.35f) * 3.9f;
                        Vector2 t0 = rp + new Vector2(0.5f, -31f);
                        Vector2 b0 = rp + new Vector2(0.5f, -16.5f);
                        Vector2 t1 = rp + new Vector2(13f, -29.5f + fl1);
                        Vector2 b1 = rp + new Vector2(13f, -18.2f + fl1 * 0.9f);
                        Vector2 tip = rp + new Vector2(26f, -24.2f + fl2);
                        DrawTri(ci, t0, t1, b0, flagCol);
                        DrawTri(ci, t1, b1, b0, flagCol.Lightened(0.08f));
                        DrawTri(ci, t1, tip, b1, flagCol.Darkened(0.14f));
                        // Gold top-edge hem and subtle lower trim for AAA pennant readability
                        var topHemCol = new Color(0.98f, 0.87f, 0.46f, 0.94f);
                        var botHemCol = new Color(0.86f, 0.72f, 0.34f, 0.68f);
                        ci.DrawLine(t0, t1, topHemCol, 1.7f);
                        ci.DrawLine(t1, tip, topHemCol, 1.5f);
                        ci.DrawLine(b0, b1, botHemCol, 1.1f);
                        ci.DrawLine(b1, tip, botHemCol, 1.0f);
                    }
                }
                if (_fontBold != null)
                {
                    string rpTag;
                    if (followU != null)
                    {
                        string fn = followU.DisplayName;
                        if (_lastFollowUnitId != followU.Id || _lastFollowUnitName != fn)
                        {
                            _lastFollowUnitId = followU.Id;
                            _lastFollowUnitName = fn;
                            _lastFollowTag = $"FOLLOW {fn}";
                        }
                        rpTag = _lastFollowTag;
                        float tw = _fontBold.GetStringSize(rpTag, HorizontalAlignment.Left, -1, 11).X + 12f;
                        Vector2 pillPos = rp + new Vector2(-tw * 0.5f, followU.Spec.Radius + 10f);
                        Rect2 fRect = new(pillPos, new Vector2(tw, 16f));
                        ci.DrawRect(new Rect2(fRect.Position + new Vector2(1f, 1.5f), fRect.Size), new Color(0f, 0f, 0f, 0.45f));
                        ci.DrawRect(fRect, new Color(0.04f, 0.08f, 0.14f, 0.92f));
                        ci.DrawLine(new Vector2(fRect.Position.X + 2f, fRect.Position.Y + 1f), new Vector2(fRect.End.X - 2f, fRect.Position.Y + 1f), new Color(flagCol.R, flagCol.G, flagCol.B, 0.30f), 1.0f);
                        ci.DrawRect(fRect, new Color(flagCol.R, flagCol.G, flagCol.B, 0.85f), false, 1.05f);
                        ci.DrawString(_fontBold, pillPos + new Vector2(6f, 12f), rpTag, HorizontalAlignment.Left, -1, 11, flagCol.Lightened(0.28f));
                    }
                    else
                    {
                        rpTag = isResRally ? (isOre ? "ORE" : "TIMBER") : "RALLY";
                        DrawWorldLabelPill(ci, rp + new Vector2(0f, -44f), rpTag, flagCol.Lightened(0.24f), 10);
                    }
                }
            }
        }

        private void DrawBuildingProgressPills(CanvasItem ci)
        {
            if (_world == null || _fontBold == null) return;
            var cam = GetViewport().GetCamera2D();
            Vector2 camPos = cam?.Position ?? new Vector2(_world.Map.WorldWidth * 0.5f, _world.Map.WorldHeight * 0.5f);
            Vector2 zoom = cam?.Zoom ?? Vector2.One;
            float halfW = GetViewport().GetVisibleRect().Size.X * 0.5f / Math.Max(0.25f, zoom.X);
            float camLeft = camPos.X - halfW + 52f;
            float camRight = camPos.X + halfW - 52f;

            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                if (b.Faction != LocalFaction && !IsBuildingFootprintVisible(b)) continue;
                Vector2 c = new(b.Center.X, b.Center.Y);
                if (c.X < camLeft || c.X > camRight) continue; // Skip half-clipped edge pills

                float w = b.WidthTiles * WorldMap.TileSize;
                float h = b.HeightTiles * WorldMap.TileSize;
                Vector2 tl = new(b.TileOrigin.X * WorldMap.TileSize + 3, b.TileOrigin.Y * WorldMap.TileSize + 3);
                Rect2 rect = new(tl, new Vector2(w - 6, h - 6));

                if (b.Spec.IsOrganic && b.IsConstructed && b.Type is BuildingType.SpawningPool or BuildingType.Overhive)
                {
                    // Ambient toxic lime bubbles rising from living Spawning Pools & Overhives
                    float bp = MathF.Sin(_animTime * 3.1f + b.Id);
                    Vector2 slimePt = c + new Vector2(MathF.Cos(_animTime * 1.4f + b.Id) * 18f, -4f - MathF.Abs(bp) * 16f);
                    ci.DrawCircle(slimePt, 2.8f + MathF.Abs(bp) * 1.4f, new Color(0.46f, 1f, 0.28f, 0.72f * (1f - MathF.Abs(bp) * 0.4f)));
                }
                if (b.Spec.IsOrganic && b.IsConstructed && b.HpRatio < 0.88f)
                {
                    // Ambient bleeding ichor shimmer when wounded
                    float bp = 0.5f + 0.5f * MathF.Sin(_animTime * 5.0f + b.Id);
                    ci.DrawCircle(c + new Vector2(-14f, 12f + bp * 8f), 3.6f, new Color(0.62f, 0.14f, 0.42f, 0.78f * (1f - bp * 0.4f)));
                    ci.DrawCircle(c + new Vector2(18f, 10f + (1f - bp) * 7f), 2.8f, new Color(0.32f, 0.92f, 0.30f, 0.72f));
                    if (b.HpRatio < 0.45f)
                    {
                        float rp = 0.6f + 0.4f * MathF.Sin(_animTime * 8.2f + b.Id);
                        VisualCraft.DrawSoftGlow(ci, c + new Vector2(0, -4f), 26f * rp, new Color(0.76f, 0.14f, 0.46f, 0.32f * rp));
                        float spT = (_animTime * 1.3f + b.Id * 0.37f) % 1f;
                        Vector2 drop = c + new Vector2(MathF.Sin(b.Id * 2.1f) * 16f * spT, -8f - MathF.Sin(spT * MathF.PI) * 14f + spT * 12f);
                        ci.DrawCircle(drop, 2.6f * (1f - spT * 0.4f), new Color(0.56f, 1f, 0.24f, MathF.Sin(spT * MathF.PI) * 0.88f));
                    }
                }
                if (!b.Spec.IsOrganic && b.IsConstructed && b.HpRatio < 0.45f)
                {
                    int flameCount = b.HpRatio < 0.25f ? 3 : 2;
                    for (int fl = 0; fl < flameCount; fl++)
                    {
                        float sway = MathF.Sin(_animTime * (9.5f + fl * 1.7f) + b.Id + fl * 2.1f) * 3.5f;
                        float fh = 12f + (b.HpRatio < 0.25f ? 6f : 0f) + MathF.Sin(_animTime * 13f + fl * 1.9f) * 3.2f;
                        Vector2 fb = c + new Vector2((fl - 1) * 18f + (fl == 2 ? -6f : 4f), -6f + (fl & 1) * 10f);
                        VisualCraft.DrawSoftGlow(ci, fb + new Vector2(0, -fh * 0.45f), 18f, new Color(1f, 0.48f, 0.10f, 0.34f));
                        DrawTri(ci, fb + new Vector2(-5.5f, 0f), fb + new Vector2(sway, -fh), fb + new Vector2(5.5f, 0f), new Color(1f, 0.42f, 0.08f, 0.90f));
                        DrawTri(ci, fb + new Vector2(-2.8f, 0f), fb + new Vector2(sway * 0.6f, -fh * 0.64f), fb + new Vector2(2.8f, 0f), new Color(1f, 0.92f, 0.44f, 0.95f));
                    }
                }
                if (!b.IsConstructed)
                {
                    bool awaiting = b.BuildProgress <= 0.01f && !b.IsMorphing;
                    int bPct = (int)(b.BuildRatio * 100);
                    int pKey = (bPct << 2) | (b.Spec.IsOrganic ? 2 : 0) | (awaiting ? 1 : 0);
                    if (!_bldgPillTextCache.TryGetValue(b.Id * 8, out var bEnt) || bEnt.Key != pKey)
                    {
                        string txt = awaiting
                            ? (b.Spec.IsOrganic ? "AWAITING DRONE" : "AWAITING BUILDER")
                            : (b.Spec.IsOrganic ? $"MORPHING {bPct}%" : $"BUILDING {bPct}%");
                        bEnt = (pKey, txt);
                        _bldgPillTextCache[b.Id * 8] = bEnt;
                    }
                    Color col = awaiting
                        ? (b.Spec.IsOrganic
                            ? new Color(0.86f, 0.36f, 1.0f).Lerp(new Color(0.46f, 0.94f, 0.34f), 0.5f + 0.5f * MathF.Sin(_animTime * 6.0f + b.Id))
                            : new Color(1.0f, 0.56f, 0.16f).Lerp(new Color(1.0f, 0.88f, 0.30f), 0.5f + 0.5f * MathF.Sin(_animTime * 6.0f + b.Id)))
                        : (b.Spec.IsOrganic ? new Color(0.46f, 0.94f, 0.34f) : new Color(0.95f, 0.74f, 0.26f));
                    if (!awaiting && _world.NightFactor > 0.15f)
                    {
                        float cnNf = _world.NightFactor;
                        float cnp = 0.74f + 0.26f * MathF.Sin(_animTime * (b.Spec.IsOrganic ? 4.4f : 8.6f) + b.Id);
                        Color cnCol = b.Spec.IsOrganic
                            ? new Color(0.48f, 0.96f, 0.36f, 0.34f * cnNf * cnp)
                            : new Color(1f, 0.70f, 0.24f, 0.36f * cnNf * cnp);
                        VisualCraft.DrawSoftGlow(ci, c + new Vector2(0f, -4f), 32f * cnp, cnCol);
                    }
                    DrawHouseProgressPill(ci, c.X, tl.Y - 26f, MathF.Max(104f, rect.Size.X * 0.76f), b.BuildRatio, bEnt.Text, col, col);
                    continue;
                }

                // Living breathing bio-spore motes rising from constructed Xeno hive structures
                if (b.Spec.IsOrganic && b.Type is BuildingType.Overhive or BuildingType.BroodPit or BuildingType.SpawningPool or BuildingType.SporeNest or BuildingType.BioSpire or BuildingType.AbyssalDen or BuildingType.ChitinFoundry or BuildingType.SynapseSpire or BuildingType.MyceliumExtractor && !IsTitleDiorama && (b.Faction == LocalFaction || IsBuildingFootprintVisible(b)))
                {
                    int sporeCnt = b.Type is BuildingType.Overhive or BuildingType.SynapseSpire ? 3 : 2;
                    Color sporeCol = b.Type switch
                    {
                        BuildingType.BioSpire or BuildingType.SynapseSpire => new Color(0.76f, 0.42f, 1.0f),
                        BuildingType.AbyssalDen => new Color(0.96f, 0.36f, 0.62f),
                        BuildingType.ChitinFoundry => new Color(1.0f, 0.54f, 0.24f),
                        BuildingType.MyceliumExtractor => new Color(0.96f, 0.84f, 0.32f),
                        BuildingType.SpawningPool => new Color(0.42f, 0.98f, 0.56f),
                        _ => new Color(0.56f, 1.0f, 0.38f)
                    };
                    for (int sp = 0; sp < sporeCnt; sp++)
                    {
                        float st = (_animTime * 0.42f + sp * (1f / sporeCnt) + b.Id * 0.23f) % 1.0f;
                        float sx = c.X + MathF.Sin(_animTime * 1.9f + sp * 2.3f + b.Id) * (rect.Size.X * 0.28f);
                        float sy = c.Y - 6f - st * 44f;
                        float sa = MathF.Sin(st * MathF.PI) * (_world.NightFactor > 0.2f ? 0.78f : 0.48f);
                        ci.DrawCircle(new Vector2(sx, sy), 2.1f * (1f - st * 0.35f), new Color(sporeCol.R, sporeCol.G, sporeCol.B, sa));
                    }
                }

                float pillTopY = tl.Y - 28f;
                if (b.Type is BuildingType.Keep or BuildingType.Barracks or BuildingType.Blacksmith or BuildingType.SiegeWorkshop or BuildingType.Stables or BuildingType.DragonRoost or BuildingType.Overhive or BuildingType.SpawningPool or BuildingType.SporeNest or BuildingType.ChitinFoundry or BuildingType.BioSpire or BuildingType.AbyssalDen && b.Faction == LocalFaction && b.TrainQueue.Count > 0)
                {
                    float kpct = b.KeepTrainRatio;
                    UnitType qType = b.TrainQueue[0];
                    string qName = GetCachedUpperUnitName(qType);
                    Color qCol = qType == UnitType.Dragon ? new Color(1f, 0.50f, 0.18f) : (qType is UnitType.Ballista or UnitType.Catapult or UnitType.RoyalGuard ? new Color(0.95f, 0.76f, 0.34f) : (qType == UnitType.GryphonRider ? new Color(0.42f, 0.86f, 1f) : new Color(0.32f, 0.92f, 0.50f)));
                    int qPct = (int)(kpct * 100);
                    int tTenths = (int)(b.CurrentTrainTimer * 10f);
                    int qKey = HashCode.Combine((int)qType, qPct, tTenths, b.TrainQueue.Count, b.LarvaCharges);
                    if (!_bldgPillTextCache.TryGetValue(b.Id * 8 + 1, out var qEnt) || qEnt.Key != qKey)
                    {
                        string klbl = b.Type == BuildingType.Overhive
                            ? $"{qName} {qPct}% • {b.CurrentTrainTimer,4:F1}s [Q:{b.TrainQueue.Count}] [L:{b.LarvaCharges}/{(b.LarvaCharges > 3 ? 4 : 3)}]"
                            : $"{qName} {qPct}% • {b.CurrentTrainTimer,4:F1}s  [Q:{b.TrainQueue.Count}]";
                        qEnt = (qKey, klbl);
                        _bldgPillTextCache[b.Id * 8 + 1] = qEnt;
                    }
                    Color trBorder = b.Spec.IsOrganic ? new Color(0.72f, 0.38f, 0.98f) : new Color(0.95f, 0.80f, 0.34f);
                    DrawHouseProgressPill(ci, c.X, pillTopY, MathF.Max(128f, rect.Size.X), kpct, qEnt.Text, qCol, trBorder);
                    for (int q = 0; q < b.TrainQueue.Count; q++)
                    {
                        Vector2 trainQueuePip = new(c.X - (b.TrainQueue.Count - 1) * 7.5f + q * 15f, pillTopY - 11f);
                        float qR = q == 0 ? 5.6f : 4.4f;
                        DrawQuad(ci, trainQueuePip + new Vector2(0, -(qR + 1.4f)), trainQueuePip + new Vector2(qR + 1.4f, 0),
                            trainQueuePip + new Vector2(0, qR + 1.4f), trainQueuePip + new Vector2(-(qR + 1.4f), 0), new Color(0.05f, 0.06f, 0.09f, 0.92f));
                        Color pipCol = q == 0
                            ? (b.Spec.IsOrganic ? new Color(0.52f, 1f, 0.32f, 0.98f) : new Color(1f, 0.88f, 0.30f, 0.98f))
                            : (b.Spec.IsOrganic ? new Color(0.72f, 0.44f, 0.96f, 0.92f) : new Color(0.64f, 0.72f, 0.84f, 0.92f));
                        DrawQuad(ci, trainQueuePip + new Vector2(0, -qR), trainQueuePip + new Vector2(qR, 0),
                            trainQueuePip + new Vector2(0, qR), trainQueuePip + new Vector2(-qR, 0), pipCol);
                    }
                    pillTopY -= 30f;
                }

                if (b.PendingTowerUpgrade != TowerUpgradeMode.None && b.Faction == LocalFaction && b.IsConstructed)
                {
                    int twPct = (int)(b.TowerUpgradeRatio * 100);
                    int twKey = (((int)b.PendingTowerUpgrade) << 9) | ((b.Spec.IsOrganic ? 1 : 0) << 8) | twPct;
                    if (!_bldgPillTextCache.TryGetValue(b.Id * 8 + 2, out var twEnt) || twEnt.Key != twKey)
                    {
                        string tName = GetCachedUpperLabel(GameCatalog.GetTowerUpgradeName(b.PendingTowerUpgrade));
                        string tVerb = b.Spec.IsOrganic ? "MUTATE" : "UPGRADE";
                        twEnt = (twKey, $"{tVerb} {tName} {twPct}%");
                        _bldgPillTextCache[b.Id * 8 + 2] = twEnt;
                    }
                    DrawHouseProgressPill(ci, c.X, pillTopY, MathF.Max(126f, rect.Size.X + 16f), b.TowerUpgradeRatio, twEnt.Text, new Color(0.42f, 0.92f, 1f), b.Spec.IsOrganic ? new Color(0.66f, 0.98f, 0.34f) : new Color(1f, 0.84f, 0.34f));
                    pillTopY -= 28f;
                }

                if (b.ActiveUpgrade != UpgradeKind.None && b.Faction == LocalFaction && b.IsConstructed)
                {
                    float fp = b.UpgradeRatio;
                    Color barCol = b.ActiveUpgrade switch
                    {
                        UpgradeKind.Weapons => new Color(1f, 0.46f, 0.22f),
                        UpgradeKind.Armor => new Color(0.46f, 0.78f, 1f),
                        UpgradeKind.ArcaneMastery => new Color(0.76f, 0.46f, 1f),
                        UpgradeKind.SacredVigor => new Color(0.86f, 0.86f, 0.30f),
                        UpgradeKind.FortifiedMasonry => new Color(0.92f, 0.70f, 0.38f),
                        UpgradeKind.TimberAxes => new Color(0.46f, 0.88f, 0.46f),
                        UpgradeKind.WarBarding => new Color(0.42f, 0.78f, 0.98f),
                        UpgradeKind.DragonfireScale => new Color(1f, 0.42f, 0.14f),
                        UpgradeKind.SiegeEngineering => new Color(0.95f, 0.66f, 0.28f),
                        UpgradeKind.BattleTactics => new Color(1f, 0.74f, 0.26f),
                        UpgradeKind.KeepTierUpgrade => new Color(1f, 0.90f, 0.36f),
                        _ => new Color(1f, 0.80f, 0.30f)
                    };
                    int uPct = (int)(fp * 100);
                    int uTenths = (int)(b.UpgradeTimer * 10f);
                    int uKey = HashCode.Combine((int)b.ActiveUpgrade, uPct, uTenths, b.Spec.IsOrganic);
                    if (!_bldgPillTextCache.TryGetValue(b.Id * 8 + 3, out var uEnt) || uEnt.Key != uKey)
                    {
                        string uname = GetCachedUpperLabel(GameCatalog.GetUpgradeShortName(b.ActiveUpgrade, b.Spec.IsOrganic ? RaceId.XenoHive : RaceId.IronCrown));
                        string prefix = b.Spec.IsOrganic ? "MUTATING" : ((b.ActiveUpgrade == UpgradeKind.Weapons || b.ActiveUpgrade == UpgradeKind.Armor) ? "FORGING" : "TECH");
                        uEnt = (uKey, $"{prefix} {uname} {uPct}% • {b.UpgradeTimer,4:F1}s");
                        _bldgPillTextCache[b.Id * 8 + 3] = uEnt;
                    }
                    DrawHouseProgressPill(ci, c.X, pillTopY, MathF.Max(124f, rect.Size.X + 12f), fp, uEnt.Text, barCol, b.Spec.IsOrganic ? new Color(0.66f, 0.98f, 0.34f) : new Color(1f, 0.82f, 0.34f));
                    pillTopY -= 28f;
                }

                if (b.ActiveTraineeIds.Count > 0 && b.Faction == LocalFaction)
                {
                    var tr = _world.GetActiveDojoTrainee(b);
                    if (tr != null && tr.TrainingTargetType.HasValue)
                    {
                        if (tr.State == UnitState.TrainingInside && tr.TrainingTotalTime > 0f)
                        {
                            float pct = 1f - Math.Clamp(tr.TrainingTimer / tr.TrainingTotalTime, 0f, 1f);
                            int dPct = (int)(pct * 100);
                            int dTenths = (int)(tr.TrainingTimer * 10f);
                            int dKey = HashCode.Combine((int)tr.TrainingTargetType.Value, dPct, dTenths, b.ActiveTraineeIds.Count, 1);
                            if (!_bldgPillTextCache.TryGetValue(b.Id * 8 + 4, out var dEnt) || dEnt.Key != dKey)
                            {
                                string tName = GetCachedUpperUnitName(tr.TrainingTargetType.Value, truncate13: true);
                                string qTag = b.ActiveTraineeIds.Count > 1 ? $" [Q:{b.ActiveTraineeIds.Count}]" : "";
                                dEnt = (dKey, $"{tName} {dPct}% • {tr.TrainingTimer,4:F1}s{qTag}");
                                _bldgPillTextCache[b.Id * 8 + 4] = dEnt;
                            }
                            DrawHouseProgressPill(ci, c.X, pillTopY, MathF.Max(116f, rect.Size.X), pct, dEnt.Text, new Color(0.36f, 0.78f, 1.0f), new Color(1f, 0.84f, 0.32f));
                        }
                        else if (tr.State == UnitState.EnteringTraining)
                        {
                            int dKey = HashCode.Combine((int)tr.TrainingTargetType.Value, b.ActiveTraineeIds.Count, 2);
                            if (!_bldgPillTextCache.TryGetValue(b.Id * 8 + 4, out var dEnt) || dEnt.Key != dKey)
                            {
                                string tName = GetCachedUpperUnitName(tr.TrainingTargetType.Value, truncate13: true);
                                string qTag = b.ActiveTraineeIds.Count > 1 ? $" [Q:{b.ActiveTraineeIds.Count}]" : "";
                                dEnt = (dKey, $"-> {tName}{qTag}");
                                _bldgPillTextCache[b.Id * 8 + 4] = dEnt;
                            }
                            // Lift incoming badge clear of melee heads & HP bars in crowded brawls!
                            DrawHouseProgressPill(ci, c.X, pillTopY - 22f, 118f, 0f, dEnt.Text, new Color(0.95f, 0.78f, 0.30f), new Color(0.86f, 0.72f, 0.34f));
                        }
                    }
                }
            }
        }

        private void DrawHouseProgressPill(CanvasItem ci, float centerX, float topY, float width, float ratio, string text, Color fillCol, Color borderCol)
        {
            if (_fontBold == null) return;
            float tw = _fontBold.GetStringSize(text, HorizontalAlignment.Left, -1, 11).X;
            float w = MathF.Max(width, tw + 18f);
            float x = centerX - w * 0.5f;
            Rect2 pill = new(x, topY, w, 24f);
            ci.DrawRect(new Rect2(pill.Position + new Vector2(1f, 1.5f), pill.Size), new Color(0f, 0f, 0f, 0.45f));
            ci.DrawRect(pill, new Color(0.05f, 0.06f, 0.10f, 0.92f));
            ci.DrawLine(new Vector2(pill.Position.X + 2f, pill.Position.Y + 1f), new Vector2(pill.End.X - 2f, pill.Position.Y + 1f), new Color(borderCol.R, borderCol.G, borderCol.B, 0.30f), 1.0f);
            ci.DrawRect(pill, new Color(borderCol.R, borderCol.G, borderCol.B, 0.90f), false, 1.3f);
            ci.DrawString(_fontBold, new Vector2(x + 6f, topY + 12f), text, HorizontalAlignment.Center, w - 12f, 11, new Color(0.98f, 0.94f, 0.82f));
            Rect2 barBg = new(x + 5f, topY + 16f, w - 10f, 5.5f);
            ci.DrawRect(barBg, new Color(0.12f, 0.14f, 0.18f, 0.95f));
            if (ratio > 0.01f)
            {
                float fillW = barBg.Size.X * Math.Clamp(ratio, 0f, 1f);
                ci.DrawRect(new Rect2(barBg.Position, new Vector2(fillW, 5.5f)), fillCol);
                Color pillFillGlow = new(MathF.Min(1f, fillCol.R + 0.32f), MathF.Min(1f, fillCol.G + 0.32f), MathF.Min(1f, fillCol.B + 0.32f), 0.70f);
                ci.DrawRect(new Rect2(barBg.Position, new Vector2(fillW, 1.6f)), pillFillGlow);
            }
        }

        private void DrawUnitBase(UnitEntity u, int selUnitSquadId = -1)
        {
            Vector2 p = new(u.Position.X, u.Position.Y);
            float r = u.Spec.Radius;

            // Tactical attack-range ring for a single selected ranged / siege / burrowed friendly unit (dashed + labeled!)
            if (!IsTitleDiorama && _world != null && u.IsAlive && !u.IsHiddenInside && u.Id == SelectedUnitId && SelectedUnitIds.Count <= 1 && u.Faction == LocalFaction)
            {
                float uRange = _world.GetEffectiveUnitRange(u);
                if (uRange >= 150f)
                {
                    Color urCol = u.IsBurrowed ? new Color(0.76f, 0.42f, 0.96f)
                        : (u.Spec.IsSiege ? new Color(1.0f, 0.64f, 0.24f) : new Color(0.46f, 0.88f, 0.96f));
                    float rngRot = _animTime * 0.22f;
                    const int rSegs = 28;
                    for (int ri = 0; ri < rSegs; ri += 2)
                        DrawArc(p, uRange, rngRot + ri * (Mathf.Tau / rSegs), rngRot + (ri + 1) * (Mathf.Tau / rSegs), 4, new Color(urCol.R, urCol.G, urCol.B, 0.36f), 1.4f);
                    if (_fontBold != null)
                        DrawWorldLabelPill(this, p + new Vector2(0f, -uRange - 11f), $"RNG {(int)uRange}", new Color(urCol.R, urCol.G, urCol.B, 0.94f), 10);
                }
            }

            // Crisp minimal RTS faction rings: avoid concentric ring soup!
            Color coCol = SquadColors[0];
            int coNum = u.Faction == LocalFaction ? GetPlayerCompanyNumber(u.SquadId, out coCol) : 0;
            bool isSelected = u.Id == SelectedUnitId || _selectedUnitSet.Contains(u.Id) || (u.SquadId >= 0 && u.SquadId == SelectedSquadId);
            bool sameCoSelected = coNum > 0 && (u.SquadId == SelectedSquadId || u.SquadId == selUnitSquadId);
            if (u.Type == UnitType.Acolyte) VisualCraft.DrawSoftGlow(this, p + new Vector2(0, -6), 20f, new Color(0.42f, 0.92f, 1f, u.Faction != LocalFaction ? 0.12f : 0.18f));
            if (u.Type == UnitType.BileBomber && (u.State == UnitState.Combat || u.AttackAnimTimer > 0f || u.HpRatio < 0.60f))
            {
                float freq = u.HpRatio < 0.55f ? 12.0f : 6.5f;
                float pulse = 0.5f + 0.5f * MathF.Sin(_animTime * freq + u.Id);
                VisualCraft.DrawSoftGlow(this, p + new Vector2(0, 4f), 26f + pulse * 8f, new Color(0.54f, 1.0f, 0.22f, 0.22f + pulse * 0.20f));
            }
            else if (u.Type == UnitType.Sapper && (u.State == UnitState.Combat || u.AttackAnimTimer > 0f || u.HpRatio < 0.60f))
            {
                float freq = u.HpRatio < 0.55f ? 12.0f : 6.5f;
                float pulse = 0.5f + 0.5f * MathF.Sin(_animTime * freq + u.Id);
                VisualCraft.DrawSoftGlow(this, p + new Vector2(0, -4f), 22f + pulse * 6f, new Color(1.0f, 0.58f, 0.16f, 0.18f + pulse * 0.16f));
            }
            if (u.Type is UnitType.MagmaBehemoth or UnitType.CrystalBasilisk or UnitType.VoidStalker or UnitType.BoneColossus or UnitType.ForestGolem)
            {
                float bNf = _world?.NightFactor ?? 0f;
                float bPulse = 0.5f + 0.5f * MathF.Sin(_animTime * 3.0f + u.Id);
                (float bRad, Color bCol) = u.Type switch
                {
                    UnitType.MagmaBehemoth => (34f, new Color(1.0f, 0.44f, 0.10f, 0.19f + bPulse * 0.08f + bNf * 0.07f)),
                    UnitType.CrystalBasilisk => (28f, new Color(0.36f, 0.92f, 1.0f, 0.16f + bPulse * 0.07f + bNf * 0.06f)),
                    UnitType.VoidStalker => (30f, new Color(0.74f, 0.30f, 1.0f, 0.18f + bPulse * 0.07f + bNf * 0.06f)),
                    UnitType.BoneColossus => (32f, new Color(0.50f, 0.88f, 0.80f, 0.16f + bPulse * 0.06f + bNf * 0.06f)),
                    _ => (28f, new Color(0.46f, 0.88f, 0.34f, 0.16f + bPulse * 0.06f + bNf * 0.05f))
                };
                VisualCraft.DrawSoftGlow(this, p + new Vector2(0, 4f), bRad + bPulse * 4f, bCol);
                for (int bm = 0; bm < 2; bm++)
                {
                    float mt = (_animTime * 0.62f + bm * 0.5f + u.Id * 0.23f) % 1f;
                    float mx = MathF.Sin(_animTime * 2.6f + bm * 2.9f + u.Id) * (bRad * 0.48f);
                    Vector2 mp = p + new Vector2(mx, 2f - mt * (bRad * 1.15f));
                    DrawCircle(mp, 2.2f * (1f - mt * 0.35f), new Color(bCol.R, bCol.G, bCol.B, MathF.Sin(mt * MathF.PI) * 0.84f));
                }
            }
            if (u.Type is UnitType.Dragon or UnitType.GryphonRider or UnitType.Broodlord or UnitType.Mutalisk or UnitType.WraithScreecher)
            {
                float dirX = -MathF.Cos(u.FacingAngle);
                Color wakeCol = u.Type switch
                {
                    UnitType.Dragon => new Color(1.0f, 0.56f, 0.14f),
                    UnitType.GryphonRider => new Color(0.76f, 0.94f, 1.0f),
                    UnitType.Broodlord => new Color(0.56f, 1.0f, 0.30f),
                    UnitType.WraithScreecher => new Color(0.38f, 0.92f, 1.0f),
                    _ => new Color(0.78f, 0.44f, 1.0f)
                };
                for (int fw = 0; fw < 2; fw++)
                {
                    float wt = (_animTime * 0.85f + fw * 0.5f + u.Id * 0.19f) % 1f;
                    float wa = MathF.Sin(wt * MathF.PI) * 0.72f;
                    Vector2 wp = p + new Vector2(dirX * (8f + wt * 22f), -10f + MathF.Sin(_animTime * 4.2f + fw * 2.5f + u.Id) * 4f + wt * 7f);
                    DrawCircle(wp, (u.Type is UnitType.Dragon or UnitType.Broodlord ? 2.4f : 1.9f) * (1f - wt * 0.4f), new Color(wakeCol.R, wakeCol.G, wakeCol.B, wa));
                }
            }
            if (u.Type is UnitType.Champion or UnitType.HiveLeviathan or UnitType.Cerebrate)
            {
                Color pCol = u.Type switch
                {
                    UnitType.Champion => new Color(1.0f, 0.90f, 0.44f),
                    UnitType.HiveLeviathan => new Color(0.96f, 0.36f, 0.48f),
                    _ => new Color(0.76f, 0.42f, 1.0f)
                };
                float pRad = u.Type == UnitType.HiveLeviathan ? 24f : 15f;
                for (int pm = 0; pm < 2; pm++)
                {
                    float ang = _animTime * 2.2f + pm * MathF.PI + u.Id * 0.37f;
                    Vector2 pp = p + new Vector2(MathF.Cos(ang) * pRad, -12f + MathF.Sin(ang) * (pRad * 0.42f));
                    DrawCircle(pp, 2.0f, new Color(pCol.R, pCol.G, pCol.B, 0.78f));
                    DrawCircle(pp, 0.9f, new Color(1f, 0.98f, 0.92f, 0.88f));
                }
            }
            if (u.IsHero && u.HeroLevel >= 10)
            {
                float mPulse = 0.72f + 0.28f * MathF.Sin(_animTime * 3.4f + u.Id);
                int heroSkin = u.Faction == LocalFaction ? CosmeticHeroSkin : 0;
                Color mCol = heroSkin > 0
                    ? new Color(PlayerProfileData.GetHeroSkinEmissive(heroSkin).R, PlayerProfileData.GetHeroSkinEmissive(heroSkin).G, PlayerProfileData.GetHeroSkinEmissive(heroSkin).B)
                    : (u.Spec.IsXeno ? new Color(0.76f, 0.44f, 1.0f) : new Color(1.0f, 0.88f, 0.36f));
                VisualCraft.DrawSoftGlow(this, p + new Vector2(0f, -6f), 26f * mPulse, new Color(mCol.R, mCol.G, mCol.B, 0.24f * mPulse));
            }
            if (u.Faction == FactionId.Ally)
            {
                float ar = u.IsHero ? r + 13.5f : r + 10.5f;
                Vector2 ac = p + new Vector2(0, 3);
                Color allyCol = u.IsRescuable ? new Color(0.32f, 1.0f, 0.72f, 0.88f) : new Color(0.24f, 0.88f, 0.66f, 0.72f);
                DrawArc(ac, ar, 0, Mathf.Tau, 22, allyCol, u.IsRescuable ? 2.4f : 1.7f);
                if (isSelected)
                    VisualCraft.DrawSoftRing(this, ac, ar + 4.0f, new Color(1f, 0.90f, 0.30f, 0.92f));
            }
            else if (u.Faction != LocalFaction && u.Faction != FactionId.Neutral)
            {
                float er = u.IsHero ? r + 14.5f : r + 12.0f;
                Vector2 ec = p + new Vector2(0, 3);
                Color enemyArc = u.Faction == FactionId.Rogue
                    ? new Color(1.0f, 0.56f, 0.14f, 0.82f)
                    : (ColorblindMode ? new Color(1.0f, 0.72f, 0.18f, 0.80f) : new Color(1.0f, 0.22f, 0.20f, 0.72f));
                if (u.IsHero || isSelected)
                    VisualCraft.DrawSoftRing(this, ec, er, ColorblindMode ? new Color(1.0f, 0.66f, 0.12f, 0.85f) : new Color(1.0f, 0.16f, 0.16f, 0.80f));
                DrawArc(ec, er, 0, Mathf.Tau, 24, enemyArc, u.IsHero ? 2.4f : 1.7f);
                // 4 hostile outer notches distinguish enemies from friendly rings cleanly
                float nIn = er + 0.5f, nOut = er + 4.5f;
                DrawLine(ec + new Vector2(0f, -nIn), ec + new Vector2(0f, -nOut), enemyArc, 1.8f);
                DrawLine(ec + new Vector2(0f, nIn), ec + new Vector2(0f, nOut), enemyArc, 1.8f);
                DrawLine(ec + new Vector2(-nIn, 0f), ec + new Vector2(-nOut, 0f), enemyArc, 1.8f);
                DrawLine(ec + new Vector2(nIn, 0f), ec + new Vector2(nOut, 0f), enemyArc, 1.8f);
                if (isSelected)
                    VisualCraft.DrawSoftRing(this, ec, er + 4.5f, new Color(1f, 0.90f, 0.30f, 0.92f));
            }
            else if (u.Faction == FactionId.Neutral && u.IsCombatUnit && !IsTitleDiorama)
            {
                float nr = u.IsBoss ? r + 15.5f : r + 11f;
                if (u.IsBoss)
                {
                    VisualCraft.DrawSoftRing(this, p + new Vector2(0, 3), nr, new Color(0.86f, 0.34f, 1.0f, 0.86f));
                    DrawArc(p + new Vector2(0, 3), nr + 1.5f, 0, Mathf.Tau, 28, new Color(1.0f, 0.44f, 0.92f, 0.72f), 2.2f);
                    for (int bp = 0; bp < 4; bp++)
                    {
                        float ba = _animTime * 0.95f + bp * MathF.PI * 0.5f;
                        Vector2 bossRingPip = p + new Vector2(0, 3) + new Vector2(MathF.Cos(ba), MathF.Sin(ba)) * (nr + 2.5f);
                        DrawQuad(this, bossRingPip + new Vector2(0, -3.8f), bossRingPip + new Vector2(3.8f, 0),
                            bossRingPip + new Vector2(0, 3.8f), bossRingPip + new Vector2(-3.8f, 0), new Color(1.0f, 0.62f, 0.98f, 0.92f));
                    }
                }
                else
                {
                    DrawArc(p + new Vector2(0, 3), nr, 0, Mathf.Tau, 18, new Color(0.76f, 0.64f, 0.44f, 0.30f), 1.3f);
                }
                if (isSelected)
                    VisualCraft.DrawSoftRing(this, p + new Vector2(0, 3), nr + 4.0f, new Color(1f, 0.90f, 0.30f, 0.92f));
            }
            else if (!IsTitleDiorama && u.Faction == LocalFaction && PendingAssignSquadId >= 0 && u.IsCombatUnit && !u.IsLieutenant)
            {
                float pulseA = 0.65f + 0.35f * MathF.Sin(_animTime * 8f + u.Id);
                bool alreadyIn = u.SquadId == PendingAssignSquadId;
                Color aCol = alreadyIn ? new Color(0.96f, 0.86f, 0.32f, 0.92f) : new Color(0.28f, 1.0f, 0.72f, pulseA);
                DrawArc(p + new Vector2(0, 3), r + 14f, 0, Mathf.Tau, 24, aCol, 2.6f);
            }
            else if (isSelected && !IsTitleDiorama && !IsCutsceneActive)
            {
                // Single crisp selection ring (Company badge chip shows squad membership — no stacked double hoop!)
                float selPulse = 1f + MathF.Sin(_animTime * 5.2f) * 0.06f;
                Color selRingCol = ColorblindMode ? new Color(0.84f, 0.98f, 1.0f, 0.94f) : new Color(1f, 0.90f, 0.30f, 0.92f);
                VisualCraft.DrawSoftRing(this, p + new Vector2(0, 3), (r + 12.5f) * selPulse, selRingCol);
            }
            else if (u.Faction == LocalFaction && !IsTitleDiorama && !IsCutsceneActive && u.IsCombatUnit && coNum > 0)
            {
                // Only show subtle Company ring when assigned (unassigned soldiers & working peasants stay ring-free!)
                DrawArc(p + new Vector2(0, 3), r + 10.5f, 0, Mathf.Tau, 22, new Color(coCol.R, coCol.G, coCol.B, sameCoSelected ? 0.80f : 0.38f), sameCoSelected ? 2.2f : 1.5f);
            }

            // Tactical aura radius ring ONLY on single-unit selection, clearly labeled!
            if (isSelected && SelectedUnitIds.Count <= 1 && u.Faction == LocalFaction && !IsTitleDiorama && !IsCutsceneActive
                && (u.IsLieutenant || (u.IsHero && (u.TalentTier2 == HeroTalent.WarcallerAura || u.HasRelic(RelicKind.HornOfTheAncients)))))
            {
                float tacR = u.IsHero ? 210f : 190f;
                Color tacCol = u.Spec.IsXeno ? new Color(0.56f, 0.96f, 0.36f, 0.32f) : new Color(1f, 0.86f, 0.36f, 0.32f);
                float auraRot = _animTime * 0.28f;
                const int dSegs = 24;
                for (int si = 0; si < dSegs; si += 2)
                    DrawArc(p, tacR, auraRot + si * (Mathf.Tau / dSegs), auraRot + (si + 1) * (Mathf.Tau / dSegs), 4, tacCol, 1.6f);
                if (_fontBold != null)
                {
                    string auraTxt = u.IsHero ? (u.TalentTier2 == HeroTalent.WarcallerAura ? "WARCALLER AURA" : "RELIC AURA") : "AURA +DMG/+ARM";
                    float tw = _fontBold.GetStringSize(auraTxt, HorizontalAlignment.Left, -1, 10).X;
                    float pw = tw + 14f;
                    Rect2 auraPill = new(p.X - pw * 0.5f, p.Y + tacR + 2f, pw, 16f);
                    DrawRect(new Rect2(auraPill.Position + new Vector2(1f, 1.5f), auraPill.Size), new Color(0f, 0f, 0f, 0.48f));
                    DrawRect(auraPill, new Color(0.05f, 0.06f, 0.10f, 0.90f));
                    DrawLine(new Vector2(auraPill.Position.X + 2f, auraPill.Position.Y + 1f), new Vector2(auraPill.End.X - 2f, auraPill.Position.Y + 1f), new Color(tacCol.R, tacCol.G, tacCol.B, 0.34f), 1.0f);
                    DrawRect(auraPill, new Color(tacCol.R, tacCol.G, tacCol.B, 0.78f), false, 1.1f);
                    DrawString(_fontBold, new Vector2(auraPill.Position.X + (pw - tw) * 0.5f, auraPill.Position.Y + 11.5f), auraTxt, HorizontalAlignment.Left, -1, 10, new Color(tacCol.R, tacCol.G, tacCol.B, 0.96f));
                }
            }

            // Critical low-HP Hero distress brackets (<35% HP)
            if (u.Faction == LocalFaction && u.IsHero && u.HpRatio < 0.35f && !IsTitleDiorama)
            {
                float hpPulse = 0.5f + 0.5f * MathF.Sin(_animTime * 8.5f);
                Color hDistress = ColorblindMode ? new Color(1f, 0.62f, 0.10f, 0.55f + hpPulse * 0.42f) : new Color(1f, 0.20f, 0.18f, 0.55f + hpPulse * 0.42f);
                float br = r + 18f + hpPulse * 4f;
                for (int qi = 0; qi < 4; qi++)
                {
                    float a0 = qi * MathF.PI * 0.5f + 0.35f;
                    DrawArc(p + new Vector2(0, 3), br, a0, a0 + 0.85f, 5, hDistress, 2.8f);
                }
            }

            // Hero Battlefield Aura: subtle grounded glint for Tier 0; distinct cosmetic flair ONLY for unlocked Armory tiers (never stacked on enemy rings!)
            if (u.IsHero && !IsTitleDiorama && (u.Faction == LocalFaction || isSelected))
            {
                int auraTier = u.Faction == LocalFaction ? CosmeticHeroAura : 0;
                bool xenoHeroAura = u.Spec.IsXeno || u.CampaignHeroId == CampaignHeroId.Kraxthul;
                float hPulse = 1f + MathF.Sin(_animTime * 3.2f + u.Id) * 0.05f;
                float hRad = (r + (auraTier > 0 ? 20f : 16f)) * hPulse;
                float baseAlpha = auraTier > 0 ? (isSelected ? 0.80f : 0.42f) : (isSelected ? 0.48f : 0.16f);
                Vector2 ac = p + new Vector2(0, 3);

                if (auraTier == 1)
                {
                    Color sCol = new(1f, 0.86f, 0.24f, baseAlpha);
                    DrawArc(ac, hRad, 0, Mathf.Tau, 32, sCol, isSelected ? 2.4f : 1.7f);
                    for (int ri = 0; ri < 6; ri++)
                    {
                        float a = _animTime * 1.5f + ri * (Mathf.Tau / 6f);
                        Vector2 dir = new(MathF.Cos(a), MathF.Sin(a) * 0.82f);
                        Vector2 pOut = ac + dir * (hRad * 1.12f);
                        DrawLine(ac + dir * (hRad * 0.86f), pOut, new Color(1f, 0.92f, 0.38f, 0.84f), 2.0f);
                        VisualCraft.DrawSoftGlow(this, pOut, 8f, new Color(1f, 0.84f, 0.22f, 0.46f));
                    }
                }
                else if (auraTier == 2)
                {
                    Color fCol = new(0.42f, 0.88f, 1f, baseAlpha);
                    DrawArc(ac, hRad, 0, Mathf.Tau, 6, fCol, isSelected ? 2.4f : 1.8f);
                    for (int ri = 0; ri < 6; ri++)
                    {
                        float a = -_animTime * 1.6f + ri * (Mathf.Tau / 6f);
                        Vector2 rp = ac + new Vector2(MathF.Cos(a) * hRad, MathF.Sin(a) * (hRad * 0.82f));
                        DrawQuad(this, rp + new Vector2(0, -4.0f), rp + new Vector2(3.0f, 0), rp + new Vector2(0, 4.0f), rp + new Vector2(-3.0f, 0), new Color(0.76f, 0.98f, 1f, 0.90f));
                    }
                }
                else if (auraTier == 3)
                {
                    Color vCol = new(0.86f, 0.28f, 1f, baseAlpha);
                    for (int arc = 0; arc < 3; arc++)
                    {
                        float a0 = _animTime * 2.1f + arc * (Mathf.Tau / 3f);
                        DrawArc(ac, hRad, a0, a0 + 1.15f, 9, vCol, 2.2f);
                    }
                    for (int ri = 0; ri < 6; ri++)
                    {
                        float a = _animTime * 2.0f + ri * (Mathf.Tau / 6f);
                        Vector2 rp = ac + new Vector2(MathF.Cos(a) * hRad, MathF.Sin(a) * (hRad * 0.82f));
                        DrawCircle(rp, 2.6f, new Color(1f, 0.62f, 0.96f, 0.92f));
                    }
                }
                else if (isSelected)
                {
                    Color hDotCol = ColorblindMode ? new Color(0.28f, 0.94f, 1.0f, 0.78f) : (xenoHeroAura ? new Color(0.76f, 0.36f, 1f, 0.78f) : new Color(1f, 0.94f, 0.56f, 0.78f));
                    for (int ri = 0; ri < 4; ri++)
                    {
                        float a = _animTime * 1.4f + ri * (Mathf.Tau / 4f);
                        DrawCircle(ac + new Vector2(MathF.Cos(a) * hRad, MathF.Sin(a) * (hRad * 0.82f)), 2.2f, hDotCol);
                    }
                }
            }

            // Tri-Master Grand Champion: 3 orbiting elemental mastery pips (no solid hoop clutter!)
            if ((u.Type == UnitType.Champion || u.LtArchetype == LieutenantArchetype.GrandChampionOfficer) && !IsTitleDiorama)
            {
                Vector2 hc = p + new Vector2(0, -18f);
                float hr = 24f;
                float pipA = isSelected ? 0.95f : 0.45f;
                for (int di = 0; di < 3; di++)
                {
                    float a = _animTime * 2.6f + u.Id + di * (Mathf.Tau / 3f);
                    Vector2 mp = hc + new Vector2(MathF.Cos(a) * hr, MathF.Sin(a) * (hr * 0.48f));
                    VisualCraft.DrawSoftGlow(this, mp, 10f, new Color(_champDiscCols[di].R, _champDiscCols[di].G, _champDiscCols[di].B, 0.50f * pipA));
                    DrawCircle(mp, 3.4f, new Color(_champDiscCols[di].R, _champDiscCols[di].G, _champDiscCols[di].B, pipA));
                }
            }

            // Manual Move, Attack-Move, Patrol & Waypoint Paths (only when selected or Shift held — eliminates unselected DrawLine overhead!)
            bool showOrderPaths = u.Faction == LocalFaction && !IsTitleDiorama && (isSelected || Godot.Input.IsKeyPressed(Key.Shift));
            if (showOrderPaths && u.ManualMoveTarget.HasValue)
            {
                Vector2 targetPt = new(u.ManualMoveTarget.Value.X, u.ManualMoveTarget.Value.Y);
                Vector2 delta = targetPt - p;
                float total = delta.Length();
                Color mc = new(0.32f, 0.94f, 0.82f, isSelected ? 0.82f : 0.44f);
                if (total > 12f)
                {
                    Vector2 dir = delta / total;
                    Vector2 perp = new(-dir.Y, dir.X);
                    float step = MathF.Max(16f, (total - 20f) / 48f);
                    float moveFlowPhase = (_animTime * 34f) % step;
                    for (float d = 10f + moveFlowPhase; d < total - 10f; d += step)
                        DrawLine(p + dir * d, p + dir * MathF.Min(d + step * 0.5f, total - 10f), mc, isSelected ? 2.4f : 1.6f);
                    if (total > 42f)
                    {
                        float cf = (_animTime * 0.9f) % 1.0f;
                        Vector2 orderFlowChev = p + dir * (14f + (total - 28f) * cf);
                        DrawLine(orderFlowChev - dir * 6f + perp * 4.5f, orderFlowChev, mc, 2.2f);
                        DrawLine(orderFlowChev - dir * 6f - perp * 4.5f, orderFlowChev, mc, 2.2f);
                    }
                }
                DrawArc(targetPt, isSelected ? 10f : 7f, 0, Mathf.Tau, 18, mc, 2.0f);
            }
            if (showOrderPaths && u.AttackMoveTarget.HasValue)
            {
                Vector2 targetPt = new(u.AttackMoveTarget.Value.X, u.AttackMoveTarget.Value.Y);
                Vector2 delta = targetPt - p;
                float total = delta.Length();
                Color ac = ColorblindMode ? new Color(1f, 0.68f, 0.14f, isSelected ? 0.88f : 0.48f) : new Color(1f, 0.30f, 0.26f, isSelected ? 0.86f : 0.46f);
                if (total > 12f)
                {
                    Vector2 dir = delta / total;
                    Vector2 perp = new(-dir.Y, dir.X);
                    float step = MathF.Max(16f, (total - 20f) / 48f);
                    float atkFlowPhase = (_animTime * 42f) % step;
                    for (float d = 10f + atkFlowPhase; d < total - 10f; d += step)
                        DrawLine(p + dir * d, p + dir * MathF.Min(d + step * 0.5f, total - 10f), ac, isSelected ? 2.6f : 1.7f);
                    if (total > 42f)
                    {
                        float cf = (_animTime * 1.15f) % 1.0f;
                        Vector2 atkFlowChev = p + dir * (14f + (total - 28f) * cf);
                        DrawLine(atkFlowChev - dir * 6.5f + perp * 5.0f, atkFlowChev, ac, 2.4f);
                        DrawLine(atkFlowChev - dir * 6.5f - perp * 5.0f, atkFlowChev, ac, 2.4f);
                    }
                }
                float cr = isSelected ? 11f : 7.5f;
                DrawArc(targetPt, cr, 0, Mathf.Tau, 18, ac, 2.2f);
                DrawLine(targetPt + new Vector2(-cr * 0.65f, 0f), targetPt + new Vector2(cr * 0.65f, 0f), ac, 1.8f);
                DrawLine(targetPt + new Vector2(0f, -cr * 0.65f), targetPt + new Vector2(0f, cr * 0.65f), ac, 1.8f);
            }
            if (showOrderPaths && u.IsPatrolling && u.PatrolAnchorA.HasValue && u.PatrolAnchorB.HasValue)
            {
                Vector2 pa = new(u.PatrolAnchorA.Value.X, u.PatrolAnchorA.Value.Y);
                Vector2 pb = new(u.PatrolAnchorB.Value.X, u.PatrolAnchorB.Value.Y);
                Color pc = new(0.38f, 0.80f, 1.0f, isSelected ? 0.84f : 0.42f);
                Vector2 delta = pb - pa;
                float total = delta.Length();
                if (total > 12f)
                {
                    Vector2 dir = delta / total;
                    float step = MathF.Max(18f, total / 44f);
                    for (float d = 0f; d < total; d += step)
                        DrawLine(pa + dir * d, pa + dir * MathF.Min(d + step * 0.5f, total), pc, isSelected ? 2.2f : 1.4f);
                    float pf = 0.5f + 0.5f * MathF.Sin(_animTime * 1.8f + u.Id);
                    Vector2 patrolFlowPt = pa.Lerp(pb, pf);
                    DrawQuad(this, patrolFlowPt + new Vector2(0, -4.5f), patrolFlowPt + new Vector2(3.8f, 0),
                        patrolFlowPt + new Vector2(0, 4.5f), patrolFlowPt + new Vector2(-3.8f, 0), pc);
                }
                float ds = isSelected ? 6.5f : 4.5f;
                DrawQuad(this, pa + new Vector2(0, -ds), pa + new Vector2(ds, 0), pa + new Vector2(0, ds), pa + new Vector2(-ds, 0), pc);
                DrawQuad(this, pb + new Vector2(0, -ds), pb + new Vector2(ds, 0), pb + new Vector2(0, ds), pb + new Vector2(-ds, 0), pc);
            }
            if (showOrderPaths && u.WaypointQueue.Count > 0)
            {
                Vector2 prev = u.ManualMoveTarget.HasValue
                    ? new Vector2(u.ManualMoveTarget.Value.X, u.ManualMoveTarget.Value.Y)
                    : (u.AttackMoveTarget.HasValue ? new Vector2(u.AttackMoveTarget.Value.X, u.AttackMoveTarget.Value.Y) : p);
                for (int wi = 0; wi < u.WaypointQueue.Count; wi++)
                {
                    var wp = u.WaypointQueue[wi];
                    Vector2 next = new(wp.Pos.X, wp.Pos.Y);
                    Color wc = wp.AttackMove
                        ? (ColorblindMode ? new Color(1f, 0.68f, 0.14f, isSelected ? 0.84f : 0.42f) : new Color(1f, 0.36f, 0.28f, isSelected ? 0.82f : 0.40f))
                        : (ColorblindMode ? new Color(0.22f, 0.92f, 1f, isSelected ? 0.84f : 0.42f) : new Color(0.36f, 0.96f, 0.62f, isSelected ? 0.82f : 0.40f));
                    Vector2 delta = next - prev;
                    float total = delta.Length();
                    if (total > 10f)
                    {
                        Vector2 dir = delta / total;
                        float step = MathF.Max(14f, total / 36f);
                        float wpFlowPhase = (_animTime * 34f) % step;
                        for (float d = wpFlowPhase; d < total; d += step)
                            DrawLine(prev + dir * d, prev + dir * MathF.Min(d + step * 0.5f, total), wc, isSelected ? 2.1f : 1.3f);
                    }
                    Vector2 wpNodePos = next;
                    float wnd = isSelected ? 6.2f : 4.2f;
                    DrawQuad(this, wpNodePos + new Vector2(0, -(wnd + 1.5f)), wpNodePos + new Vector2(wnd + 1.5f, 0),
                        wpNodePos + new Vector2(0, wnd + 1.5f), wpNodePos + new Vector2(-(wnd + 1.5f), 0), new Color(0.04f, 0.05f, 0.08f, isSelected ? 0.85f : 0.45f));
                    DrawQuad(this, wpNodePos + new Vector2(0, -wnd), wpNodePos + new Vector2(wnd, 0),
                        wpNodePos + new Vector2(0, wnd), wpNodePos + new Vector2(-wnd, 0), wc);
                    if (isSelected && wi < 9)
                    {
                        string wpNum = (wi + 1).ToString();
                        Vector2 badgePos = wpNodePos + new Vector2(-7f, -22f);
                        DrawRect(new Rect2(badgePos, new Vector2(14f, 13f)), new Color(0.06f, 0.07f, 0.11f, 0.88f));
                        DrawRect(new Rect2(badgePos, new Vector2(14f, 13f)), wc, false, 1.1f);
                        DrawString(_fontBold, badgePos + new Vector2(3.5f, 10.5f), wpNum, HorizontalAlignment.Left, -1, 10, new Color(0.98f, 0.98f, 1f, 0.96f));
                    }
                    prev = next;
                }
            }

            if (u.State == UnitState.EnteringTraining && u.TrainingBuildingId >= 0 && _world != null && !IsTitleDiorama)
            {
                var dojo = _world.GetBuilding(u.TrainingBuildingId);
                if (dojo != null && dojo.IsAlive)
                {
                    Vector2 targetPt = new(dojo.Center.X, dojo.Center.Y);
                    Vector2 delta = targetPt - p;
                    float total = delta.Length();
                    if (total > 12f)
                    {
                        Vector2 dir = delta / total;
                        float dojoFlowPhase = (_animTime * 36f) % 18f;
                        for (float d = 12f + dojoFlowPhase; d < total - 18f; d += 18f)
                        {
                            float d2 = MathF.Min(d + 9f, total - 18f);
                            DrawLine(p + dir * d, p + dir * d2, new Color(1f, 0.86f, 0.32f, 0.78f), 2.4f);
                        }
                    }
                }
            }

            if (u.CastAnimTimer > 0f)
            {
                float cp = MathF.Sin(Math.Clamp(u.CastAnimTimer / 0.50f, 0f, 1f) * MathF.PI);
                VisualCraft.DrawSoftRing(this, p + new Vector2(0, 3), r + 10f + cp * 6f,
                    u.IsHero ? new Color(1f, 0.84f, 0.28f, cp * 0.85f) : (u.Faction != LocalFaction ? new Color(0.95f, 0.38f, 0.82f, cp * 0.65f) : new Color(0.38f, 0.95f, 0.90f, cp * 0.78f)));
            }

            if (u.HealFlashTimer > 0f) VisualCraft.DrawSoftGlow(this, p, r + 18f, new Color(0.32f, 1f, 0.68f, Math.Clamp(u.HealFlashTimer * 1.1f, 0f, 0.58f)));
            Vector2 visOff = _unitAnimStates.TryGetValue(u.Id, out var dsOff) ? dsOff.VisualOffset : Vector2.Zero;
            Vector2 pSh = p + visOff;
            if (u.Spec.IsFlying)
            {
                // Dynamic soaring wing-shadow; air-footprint ring & tether ONLY when selected or targeted!
                float wingSin = _unitAnimStates.TryGetValue(u.Id, out var ds) ? MathF.Sin(ds.WingPhase) : 0f;
                float liftNorm = ds != null ? MathF.Sin(ds.WingPhase - 1.1f) : 0f;
                float flyLiftB = ds != null ? ds.FlyLift : 30f;
                float wingW = r * (2.95f - liftNorm * 0.38f + wingSin * 0.22f);
                float shAlpha = 0.38f - liftNorm * 0.08f;
                VisualCraft.DrawDropShadow(this, pSh + new Vector2(10 + liftNorm * 3f, 16), wingW, r * (0.94f - liftNorm * 0.12f), shAlpha);
                if (isSelected || u.State == UnitState.Combat)
                {
                    Color airCol = u.Faction == LocalFaction
                        ? (ColorblindMode ? new Color(0.22f, 0.92f, 1f, isSelected ? 0.80f : 0.32f) : new Color(0.40f, 0.84f, 1f, isSelected ? 0.80f : 0.30f))
                        : (u.Faction == FactionId.Neutral
                            ? new Color(0.95f, 0.68f, 0.24f, isSelected ? 0.76f : 0.28f)
                            : (ColorblindMode ? new Color(1f, 0.68f, 0.14f, isSelected ? 0.80f : 0.32f) : new Color(1f, 0.36f, 0.30f, isSelected ? 0.80f : 0.32f)));
                    if (isSelected)
                        DrawArc(pSh + new Vector2(0, 3), r + 11f, 0, Mathf.Tau, 24, airCol, 1.8f);
                    DrawLine(pSh + new Vector2(0, 3), pSh - new Vector2(0, flyLiftB - 10f), new Color(airCol.R, airCol.G, airCol.B, isSelected ? 0.42f : 0.20f), 1.2f);
                }
            }
            else if (!u.IsBurrowed)
            {
                float walkShadowScale = (dsOff != null && dsOff.UsingWalkSheet)
                    ? ((dsOff.WalkFrameCol == 0 || dsOff.WalkFrameCol == 2) ? 1.07f : 0.91f)
                    : 1.0f;
                VisualCraft.DrawDropShadow(this, pSh + new Vector2(1, 8), r * 1.45f * walkShadowScale, r * 0.72f, 0.50f);
            }
        }

        private void DrawUnitOverlay(CanvasItem ci, UnitEntity u)
        {
            Vector2 p = new(u.Position.X, u.Position.Y);
            float r = u.Spec.Radius;
            float flyLift = 0f;
            float visFacing = u.FacingAngle;
            Vector2 visOffOv = Vector2.Zero;
            if (_unitAnimStates.TryGetValue(u.Id, out var uAnim))
            {
                flyLift = uAnim.FlyLift;
                visOffOv = uAnim.VisualOffset;
                if (uAnim.HasVisualFacing) visFacing = uAnim.VisualFacing;
            }
            Vector2 pAir = p + visOffOv - new Vector2(0f, flyLift);

            if (u.IsSleeping && _fontBold != null)
            {
                float zOff = (_animTime * 12f + u.Id * 7f) % 18f;
                float za = 0.88f - (zOff / 18f) * 0.55f;
                Vector2 sleepShadowPos = p + new Vector2(r * 0.5f, -r - 12f - zOff);
                ci.DrawString(_fontBold, sleepShadowPos + new Vector2(1f, 1f), "Zzz", HorizontalAlignment.Left, -1, 11, new Color(0.03f, 0.04f, 0.08f, za * 0.90f));
                ci.DrawString(_fontBold, sleepShadowPos, "Zzz", HorizontalAlignment.Left, -1, 11, new Color(0.76f, 0.90f, 1f, za));
            }
            if (u.IsMilitia)
            {
                Vector2 sh = pAir + new Vector2(r * 0.65f, -r * 0.15f);
                Vector2 militiaShieldTip = sh + new Vector2(0f, 7.2f);
                DrawQuad(ci, sh + new Vector2(-5.4f, -4.8f), sh + new Vector2(5.4f, -4.8f), sh + new Vector2(4.4f, 1.5f), sh + new Vector2(-4.4f, 1.5f), new Color(0.94f, 0.74f, 0.22f, 0.96f));
                DrawTri(ci, sh + new Vector2(-4.4f, 1.5f), sh + new Vector2(4.4f, 1.5f), militiaShieldTip, new Color(0.94f, 0.74f, 0.22f, 0.96f));
                DrawQuad(ci, sh + new Vector2(-3.8f, -3.4f), sh + new Vector2(3.8f, -3.4f), sh + new Vector2(3.0f, 1.0f), sh + new Vector2(-3.0f, 1.0f), new Color(0.20f, 0.54f, 0.96f, 0.98f));
                DrawTri(ci, sh + new Vector2(-3.0f, 1.0f), sh + new Vector2(3.0f, 1.0f), new Vector2(sh.X, sh.Y + 5.4f), new Color(0.20f, 0.54f, 0.96f, 0.98f));
                ci.DrawLine(sh + new Vector2(0f, -2.4f), sh + new Vector2(0f, 3.2f), new Color(1f, 0.96f, 0.80f, 0.92f), 1.2f);
                ci.DrawLine(sh + new Vector2(-2.2f, -0.4f), sh + new Vector2(2.2f, -0.4f), new Color(1f, 0.96f, 0.80f, 0.92f), 1.2f);
            }
            // Telegraphed Neutral Boss ground danger ring (dodgeable! Exact hit radius + Colorblind high-contrast hazard ring)
            if (u.BossTelegraphTimer > 0f)
                DrawBossTelegraphRing(ci, u);

            // Campaign Hero Battlefield Regalia crown/crest badge above named story heroes
            if (u.CampaignHeroId != CampaignHeroId.None && !IsTitleDiorama)
            {
                Color crestCol = u.CampaignHeroId switch
                {
                    CampaignHeroId.Aldric => new Color(1f, 0.88f, 0.28f),
                    CampaignHeroId.Lyra => new Color(0.46f, 0.88f, 1f),
                    CampaignHeroId.Bram => new Color(1f, 0.56f, 0.24f),
                    CampaignHeroId.Kael => new Color(0.96f, 0.26f, 0.30f),
                    CampaignHeroId.Kraxthul => new Color(0.78f, 0.32f, 1f),
                    CampaignHeroId.Vexara => new Color(0.56f, 1f, 0.32f),
                    _ => new Color(1f, 0.88f, 0.32f)
                };
                Vector2 cpTop = pAir + new Vector2(0, -u.Spec.Radius - 30f - (u.IsShielded ? 4f : 0f) - (u.IsLieutenant ? 6f : 0f));
                float heroRegaliaGlow = 0.68f + 0.32f * MathF.Sin(_animTime * 4.2f + u.Id);
                VisualCraft.DrawSoftGlow(ci, cpTop + new Vector2(0f, -2f), 14f + heroRegaliaGlow * 4f, new Color(crestCol.R, crestCol.G, crestCol.B, 0.24f * heroRegaliaGlow));
                DrawCrown(ci, cpTop, 8f, 6f, -2f, -5f, crestCol, outlineCol: new Color(0.12f, 0.08f, 0.04f, 0.90f));
                ci.DrawCircle(cpTop + new Vector2(0f, -5.2f), 1.3f, new Color(1f, 1f, 1f, 0.86f * heroRegaliaGlow));
            }

            // Burrowed Spore Lurker ambush mound: subterranean spore wisps + selected-only ring + BURROW / EXPOSED / DETECTED badge
            if (u.IsBurrowed)
            {
                bool isSelLurk = u.Id == SelectedUnitId || _selectedUnitSet.Contains(u.Id);
                float bp = 0.5f + 0.5f * MathF.Sin(_animTime * 3.8f + u.Id);
                if (isSelLurk)
                    ci.DrawArc(p + new Vector2(0, 2), r + 14f, 0, Mathf.Tau, 24, new Color(0.76f, 0.32f, 0.98f, 0.38f + 0.16f * bp), 1.8f);
                // Pulsing subterranean violet spore wisps (zero mystery unselected ground ring!)
                for (int bs = 0; bs < 3; bs++)
                {
                    float burrowSporeT = (_animTime * 0.62f + bs * 0.33f + u.Id * 0.21f) % 1.0f;
                    float ang = _animTime * 1.4f + bs * (MathF.Tau / 3f) + u.Id;
                    Vector2 sp = p + new Vector2(MathF.Cos(ang) * (r * 0.45f + burrowSporeT * 8f), 2f - burrowSporeT * 20f);
                    ci.DrawCircle(sp, 2.0f * (1f - burrowSporeT * 0.35f), new Color(0.84f, 0.42f, 1f, MathF.Sin(burrowSporeT * MathF.PI) * 0.72f));
                }
                if (u.AttackAnimTimer > 0f)
                {
                    float tr = Math.Clamp(u.AttackAnimTimer / 0.25f, 0f, 1f);
                    ci.DrawCircle(p + new Vector2(-r * 0.35f, 4f - tr * 6f), 2.4f, new Color(0.58f, 0.46f, 0.36f, tr * 0.85f));
                    ci.DrawCircle(p + new Vector2(r * 0.38f, 3f - tr * 5f), 2.0f, new Color(0.54f, 0.42f, 0.32f, tr * 0.82f));
                }
                if (SpriteVault.UnitXenoSporeLurkerBurrowed == null)
                {
                    ci.DrawCircle(p + new Vector2(0, 2), r + 4f, new Color(0.14f, 0.09f, 0.13f, 0.85f));
                    for (int si = -2; si <= 2; si++)
                    {
                        Vector2 sb = p + new Vector2(si * 5.8f, 3f + MathF.Abs(si) * 1.4f);
                        Vector2 st = sb + new Vector2(si * 1.6f, -(14f - MathF.Abs(si) * 2.5f) - bp * 2.2f);
                        ci.DrawLine(sb, st, new Color(0.84f, 0.38f, 0.98f, 0.94f), 2.8f);
                        ci.DrawCircle(st, 1.8f, new Color(0.56f, 1f, 0.34f, 0.90f));
                    }
                }
                if (_fontBold != null && (isSelLurk || u.Faction == LocalFaction))
                {
                    FactionId foeFac = LocalFaction == FactionId.Player ? FactionId.Enemy : FactionId.Player;
                    bool exposed = _world != null && u.Faction == LocalFaction && _world.IsUnitDetected(u, foeFac);
                    string bTxt = exposed ? "EXPOSED" : "BURROW";
                    float bw = MathF.Max(56f, _fontBold.GetStringSize(bTxt, HorizontalAlignment.Left, -1, 11).X + 12f);
                    Vector2 pillPos = p + new Vector2(-bw * 0.5f, r + 9f);
                    Rect2 bRect = new(pillPos, new Vector2(bw, 16f));
                    Color bBorder = exposed ? new Color(1f, 0.72f, 0.18f, 0.95f) : new Color(0.76f, 0.36f, 0.98f, isSelLurk ? 0.92f : 0.62f);
                    Color bTextCol = exposed ? new Color(1f, 0.84f, 0.34f) : new Color(0.88f, 0.68f, 1f, isSelLurk ? 1f : 0.86f);
                    ci.DrawRect(new Rect2(bRect.Position + new Vector2(1f, 1.5f), bRect.Size), new Color(0f, 0f, 0f, 0.45f));
                    ci.DrawRect(bRect, exposed ? new Color(0.22f, 0.10f, 0.02f, 0.94f) : new Color(0.10f, 0.05f, 0.16f, isSelLurk ? 0.92f : 0.76f));
                    ci.DrawLine(new Vector2(bRect.Position.X + 2f, bRect.Position.Y + 1f), new Vector2(bRect.End.X - 2f, bRect.Position.Y + 1f), new Color(bBorder.R, bBorder.G, bBorder.B, 0.30f), 1.0f);
                    ci.DrawRect(bRect, bBorder, false, 1.1f);
                    ci.DrawString(_fontBold, pillPos + new Vector2(6f, 12.5f), bTxt, HorizontalAlignment.Left, -1, 11, bTextCol);
                }
                else if (_fontBold != null && u.Faction != LocalFaction)
                {
                    Vector2 pillPos = p + new Vector2(-38f, r + 9f);
                    Color detCol = ColorblindMode ? new Color(1f, 0.70f, 0.16f) : new Color(1f, 0.34f, 0.28f);
                    ci.DrawRect(new Rect2(pillPos, new Vector2(76f, 16f)), new Color(0.18f, 0.04f, 0.04f, 0.92f));
                    ci.DrawRect(new Rect2(pillPos, new Vector2(76f, 16f)), new Color(detCol.R, detCol.G, detCol.B, 0.95f), false, 1.1f);
                    ci.DrawString(_fontBold, pillPos + new Vector2(5f, 12.5f), "DETECTED", HorizontalAlignment.Left, -1, 11, detCol.Lightened(0.16f));
                }
            }

            // Animated spinning wheel-spoke overlays aligned flush inside the Ironbolt Ballista & Trebuchet painted rims
            if ((u.Type == UnitType.Ballista || u.Type == UnitType.Catapult) && !u.IsHero)
            {
                bool moving = u.Velocity.Length() > 5f;
                float wheelAngle = uAnim != null ? uAnim.WheelAngle : 0f;
                float facingSign = (uAnim != null && uAnim.FacingFlipH) ? -1f : 1f;
                float wheelAlpha = moving ? 0.82f : 0.42f;
                Vector2 wp = p + (uAnim != null ? uAnim.VisualOffset : Vector2.Zero);
                bool showBack = uAnim != null && uAnim.ShowingBackSprite;
                if (u.Type == UnitType.Ballista)
                {
                    if (!showBack)
                    {
                        DrawSpokedWheel(ci, wp + new Vector2(-22f * facingSign, 0f), 7.0f, wheelAngle, wheelAlpha);
                        DrawSpokedWheel(ci, wp + new Vector2(-3f * facingSign, 10f), 7.4f, wheelAngle, wheelAlpha);
                    }
                    if (u.AttackAnimTimer > 0.04f)
                    {
                        float bt = Math.Clamp((u.AttackAnimTimer - 0.04f) / 0.24f, 0f, 1f);
                        Vector2 fwd = new(MathF.Cos(visFacing), MathF.Sin(visFacing));
                        Vector2 side = new(-fwd.Y, fwd.X);
                        Vector2 muzzle = wp + fwd * 26f + new Vector2(0, -10f);
                        ci.DrawLine(muzzle - fwd * 10f + side * 22f, muzzle + fwd * 4f, new Color(1f, 0.96f, 0.80f, bt * 0.92f), 2.8f * bt + 0.8f);
                        ci.DrawLine(muzzle - fwd * 10f - side * 22f, muzzle + fwd * 4f, new Color(1f, 0.96f, 0.80f, bt * 0.92f), 2.8f * bt + 0.8f);
                        VisualCraft.DrawSoftGlow(ci, muzzle, 26f * bt + 6f, new Color(1f, 0.72f, 0.24f, bt * 0.72f));
                    }
                }
                else
                {
                    // Trebuchet carriage wheels + upward throwing-arm & sling release arc flash (mirrored cleanly for left/right)!
                    if (!showBack)
                    {
                        DrawSpokedWheel(ci, wp + new Vector2(-18f * facingSign, 8f), 7.8f, wheelAngle, wheelAlpha);
                        DrawSpokedWheel(ci, wp + new Vector2(14f * facingSign, 10f), 7.8f, wheelAngle, wheelAlpha);
                    }
                    if (u.AttackAnimTimer > 0.04f)
                    {
                        float ct = Math.Clamp((u.AttackAnimTimer - 0.04f) / 0.26f, 0f, 1f);
                        Vector2 pivot = wp + new Vector2(0f, -12f);
                        float startA = facingSign >= 0f ? -MathF.PI * 0.85f : -MathF.PI * 0.15f;
                        float sweepA = startA + (1f - ct) * 1.65f * facingSign;
                        Vector2 tip = pivot + new Vector2(MathF.Cos(sweepA) * 28f, MathF.Sin(sweepA) * 28f);
                        Vector2 slingTail = tip + new Vector2(MathF.Cos(sweepA - 1.35f * facingSign) * 14f, MathF.Sin(sweepA - 1.35f * facingSign) * 14f);
                        ci.DrawLine(pivot, tip, new Color(0.96f, 0.82f, 0.46f, ct * 0.92f), 3.2f);
                        ci.DrawLine(tip, slingTail, new Color(0.76f, 0.56f, 0.30f, ct * 0.84f), 2.0f);
                        ci.DrawArc(tip, 6f + (1f - ct) * 14f, 0, Mathf.Tau, 14, new Color(1f, 0.78f, 0.34f, ct * 0.62f), 1.8f);
                        VisualCraft.DrawSoftGlow(ci, tip, 22f * ct + 6f, new Color(1f, 0.64f, 0.20f, ct * 0.76f));
                    }
                }
            }

            // Directional class-specific combat, gather & build action FX
            bool workerCarrying = u.IsWorker && !u.IsMilitia && u.CarriedAmount > 0 && u.State != UnitState.Combat;
            if (u.AttackAnimTimer > 0.04f && !workerCarrying && u.Type != UnitType.Ballista && u.Type != UnitType.Catapult && u.Type != UnitType.Dragon && u.Type != UnitType.EmberDrake)
            {
                float t = Math.Clamp((u.AttackAnimTimer - 0.04f) / 0.24f, 0f, 1f);
                float sweepSign = u.AttackSwingParity == 0 ? 1f : -1f;
                if (u.IsWorker)
                {
                    Vector2 fwd = new(MathF.Cos(visFacing), MathF.Sin(visFacing));
                    Vector2 imp = p + fwd * (r + 16f);
                    if (u.Type == UnitType.Drone)
                    {
                        Color bioCol = u.State == UnitState.Building ? new Color(0.76f, 0.42f, 1f, t * 0.88f) : new Color(0.42f, 0.96f, 0.56f, t * 0.86f);
                        ci.DrawArc(imp, 10f + (1f - t) * 12f, 0, Mathf.Tau, 12, bioCol, 2.5f * t + 0.8f);
                        DrawTaperedSlashRibbon(ci, p, r + 13f, visFacing - 0.85f, visFacing + 0.85f, 6.2f * t + 1.2f, bioCol, new Color(0.86f, 1f, 0.72f, t * 0.90f));
                    }
                    else if (u.State == UnitState.Building)
                    {
                        ci.DrawArc(imp, 12f + (1f - t) * 14f, 0, Mathf.Tau, 14, new Color(1f, 0.84f, 0.30f, t * 0.88f), 2.8f * t + 0.8f);
                        ci.DrawCircle(imp, 4.2f * t + 1f, new Color(1f, 0.96f, 0.72f, t));
                        float hTravel = (1f - t) * 10f;
                        for (int hs = -1; hs <= 1; hs++)
                        {
                            float ha = visFacing + hs * 0.78f + MathF.PI;
                            Vector2 hammerSparkDir = new(MathF.Cos(ha), MathF.Sin(ha));
                            ci.DrawLine(imp + hammerSparkDir * (2f + hTravel), imp + hammerSparkDir * (9f + hTravel), new Color(1f, 0.92f, 0.56f, t * 0.94f), 2.0f * t + 0.6f);
                        }
                    }
                    else if (u.TargetTile.HasValue && _world != null && _world.Map.GetTile(u.TargetTile.Value.X, u.TargetTile.Value.Y) == TileKind.OreVein)
                    {
                        ci.DrawArc(p, r + 14f, visFacing - 0.95f, visFacing + 0.95f, 10, new Color(1f, 0.88f, 0.32f, t * 0.72f), 3.6f * t + 1f);
                        float spTravel = (1f - t) * 9f;
                        for (int spk = -1; spk <= 1; spk++)
                        {
                            float sa = visFacing + spk * 0.68f + MathF.PI;
                            Vector2 sDir = new(MathF.Cos(sa), MathF.Sin(sa));
                            ci.DrawLine(imp + sDir * (2f + spTravel), imp + sDir * (10f + spTravel), new Color(1f, 0.95f, 0.54f, t * 0.96f), 2.2f * t + 0.7f);
                        }
                    }
                    else
                    {
                        DrawTaperedSlashRibbon(ci, p, r + 15f, visFacing - 1.15f, visFacing + 0.90f, 8.5f * t + 1.5f, new Color(0.84f, 0.92f, 1.0f, t * 0.82f), new Color(1f, 1f, 1f, t * 0.92f));
                        float wTravel = (1f - t) * 11f;
                        for (int wc = -1; wc <= 1; wc++)
                        {
                            float wa = visFacing + wc * 0.72f + MathF.PI;
                            Vector2 woodChipDir = new(MathF.Cos(wa), MathF.Sin(wa));
                            Vector2 chipP = imp + woodChipDir * (3f + wTravel);
                            ci.DrawLine(chipP, chipP + woodChipDir * 5.5f, new Color(0.76f, 0.54f, 0.28f, t * 0.92f), 2.4f * t + 0.8f);
                        }
                    }
                }
                else if (u.Spec.IsMounted && !u.Spec.IsRanged && (!u.IsHero || (SpriteVault.PreservesOwnHeroSilhouette(u.Type) && u.CampaignHeroId != CampaignHeroId.Kael)))
                {
                    // Dramatic couched lance piercing energy cone & speed lines for Cavalry!
                    SlashArcsRendered++;
                    Vector2 fwd = new(MathF.Cos(visFacing), MathF.Sin(visFacing));
                    Vector2 side = new(-fwd.Y, fwd.X);
                    Vector2 baseP = p + fwd * (r * 0.5f) + new Vector2(0, -10f);
                    Vector2 tipP = baseP + fwd * (44f + (1f - t) * 14f);
                    Color coneCol = u.Type == UnitType.PaladinRider ? new Color(1f, 0.90f, 0.38f, t * 0.68f) : new Color(0.55f, 0.86f, 1f, t * 0.62f);
                    DrawTri(ci, baseP + side * (11f * t), tipP, baseP - side * (11f * t), coneCol);
                    ci.DrawLine(baseP, tipP, new Color(1f, 0.99f, 0.90f, t * 0.95f), 3.6f * t + 1f);
                    float lanceTipBurst = 9.5f * t + 2.5f;
                    Color tipCol = new(1f, 0.98f, 0.84f, t * 0.95f);
                    ci.DrawLine(tipP - side * lanceTipBurst, tipP + side * lanceTipBurst, tipCol, 2.2f * t + 0.8f);
                    ci.DrawLine(tipP - fwd * (lanceTipBurst * 0.75f), tipP + fwd * (lanceTipBurst * 0.75f), tipCol, 2.2f * t + 0.8f);
                    ci.DrawLine(baseP + side * 12f, baseP + fwd * 28f + side * 12f, new Color(1f, 1f, 1f, t * 0.45f), 1.8f);
                    ci.DrawLine(baseP - side * 12f, baseP + fwd * 28f - side * 12f, new Color(1f, 1f, 1f, t * 0.45f), 1.8f);
                }
                else if (!u.Spec.IsRanged || (u.Spec.Style == CombatStyle.Hybrid && u.LastAttackWasMelee))
                {
                    SlashArcsRendered++;
                    float a0 = visFacing - 1.22f * sweepSign;
                    float a1 = visFacing + 1.22f * sweepSign;
                    float angMin = Math.Min(a0, a1);
                    float angMax = Math.Max(a0, a1);

                    if (u.Type == UnitType.Warden)
                    {
                        // Double crossed emerald-steel slashes
                        DrawTaperedSlashRibbon(ci, p, r + 18f, angMin, angMax, 11f * t + 2f, new Color(0.30f, 0.96f, 0.56f, t * 0.58f), new Color(0.92f, 1f, 0.94f, t * 0.95f));
                        DrawTaperedSlashRibbon(ci, p, r + 11f, angMin + 0.18f, angMax - 0.18f, 7f * t + 1f, new Color(0.55f, 0.92f, 1f, t * 0.48f), Colors.White);
                    }
                    else if (u.Type == UnitType.Champion || u.IsHero)
                    {
                        // Massive tri-elemental / hero tapered cleave ribbon + ground shockwave!
                        Color outer = u.IsHero ? new Color(1f, 0.76f, 0.20f, t * 0.68f) : new Color(1f, 0.46f, 0.26f, t * 0.60f);
                        DrawTaperedSlashRibbon(ci, p, r + 24f, angMin - 0.15f, angMax + 0.15f, 16f * t + 3f, outer, new Color(1f, 0.98f, 0.84f, t * 0.96f));
                        if (u.Type == UnitType.Champion)
                        {
                            Vector2 imp = p + new Vector2(MathF.Cos(visFacing), MathF.Sin(visFacing)) * (r + 22f);
                            ci.DrawArc(imp, 26f * (1.2f - t * 0.5f), 0, Mathf.Tau, 18, new Color(0.45f, 0.88f, 1f, t * 0.82f), 3.2f * t + 1f);
                        }
                    }
                    else if (u.Type == UnitType.Templar)
                    {
                        DrawTaperedSlashRibbon(ci, p, r + 20f, angMin, angMax, 13f * t + 2f, new Color(1f, 0.90f, 0.36f, t * 0.66f), new Color(1f, 0.99f, 0.88f, t * 0.96f));
                        Vector2 hit = p + new Vector2(MathF.Cos(visFacing), MathF.Sin(visFacing)) * (r + 18f);
                        float ray = 15f * t + 3f;
                        float diag = 9.5f * t + 2f;
                        ci.DrawCircle(hit, 12f * t + 3f, new Color(1f, 0.92f, 0.42f, t * 0.28f));
                        ci.DrawLine(hit - new Vector2(ray, 0), hit + new Vector2(ray, 0), new Color(1f, 0.96f, 0.52f, t * 0.95f), 3.4f * t + 0.8f);
                        ci.DrawLine(hit - new Vector2(0, ray), hit + new Vector2(0, ray), new Color(1f, 0.96f, 0.52f, t * 0.95f), 3.4f * t + 0.8f);
                        ci.DrawLine(hit - new Vector2(diag, diag), hit + new Vector2(diag, diag), new Color(1f, 0.98f, 0.72f, t * 0.78f), 2.1f * t + 0.6f);
                        ci.DrawLine(hit - new Vector2(diag, -diag), hit + new Vector2(diag, -diag), new Color(1f, 0.98f, 0.72f, t * 0.78f), 2.1f * t + 0.6f);
                        ci.DrawCircle(hit, 4.2f * t + 1f, new Color(1f, 0.99f, 0.90f, t * 0.96f));
                    }
                    else if (u.Type == UnitType.Ravager)
                    {
                        // Fiery orange-amber tusk cleave + ground-slam shockwave matching Ravager bio-vents
                        DrawTaperedSlashRibbon(ci, p, r + 21f, angMin - 0.12f, angMax + 0.12f, 15f * t + 2.5f, new Color(0.95f, 0.34f, 0.08f, t * 0.68f), new Color(1f, 0.86f, 0.48f, t * 0.96f));
                        Vector2 slam = p + new Vector2(MathF.Cos(visFacing), MathF.Sin(visFacing)) * (r + 16f);
                        float slamR = 18f * (1.25f - t * 0.55f);
                        ci.DrawArc(slam, slamR, 0f, Mathf.Tau, 18, new Color(1f, 0.46f, 0.12f, t * 0.80f), 3.0f * t + 0.8f);
                        ci.DrawArc(slam, slamR * 0.58f, 0f, Mathf.Tau, 14, new Color(1f, 0.84f, 0.36f, t * 0.72f), 2.0f * t + 0.6f);
                        for (int emb = 0; emb < 3; emb++)
                        {
                            float ea = visFacing + (emb - 1) * 0.75f + (1f - t) * 0.4f;
                            Vector2 ep = slam + new Vector2(MathF.Cos(ea), MathF.Sin(ea)) * (slamR + 4f * (1f - t));
                            ci.DrawCircle(ep, 2.2f * t + 0.8f, new Color(1f, 0.62f, 0.18f, t * 0.90f));
                        }
                    }
                    else if (u.Type == UnitType.VoidStinger)
                    {
                        // Twin stealth void-cyan chaos assassin slashes
                        DrawTaperedSlashRibbon(ci, p, r + 18f, angMin, angMax, 10f * t + 2f, new Color(0.76f, 0.24f, 1f, t * 0.68f), new Color(0.36f, 0.94f, 1f, t * 0.95f));
                        DrawTaperedSlashRibbon(ci, p, r + 12f, angMin + 0.20f, angMax - 0.20f, 6.5f * t + 1f, new Color(0.34f, 0.90f, 1f, t * 0.56f), Colors.White);
                    }
                    else if (u.Type == UnitType.RoyalGuard)
                    {
                        // Radiant golden Sunshield Bulwark arc
                        DrawTaperedSlashRibbon(ci, p, r + 20f, angMin - 0.08f, angMax + 0.08f, 13.5f * t + 2f, new Color(1f, 0.82f, 0.26f, t * 0.64f), new Color(1f, 0.98f, 0.84f, t * 0.96f));
                    }
                    else if (u.Type == UnitType.Berserker)
                    {
                        // Heavy molten-iron Ironbreaker battleaxe cleave
                        DrawTaperedSlashRibbon(ci, p, r + 21f, angMin - 0.10f, angMax + 0.10f, 14.5f * t + 2.5f, new Color(0.96f, 0.42f, 0.16f, t * 0.66f), new Color(1f, 0.92f, 0.72f, t * 0.95f));
                    }
                    else if (u.Spec.IsXeno)
                    {
                        // Organic Xeno claw/scythe rending ribbons (toxic lime & dark violet!)
                        DrawTaperedSlashRibbon(ci, p, r + 19f, angMin, angMax, 12f * t + 2f, new Color(0.62f, 0.20f, 0.90f, t * 0.62f), new Color(0.62f, 1f, 0.36f, t * 0.96f));
                        DrawTaperedSlashRibbon(ci, p, r + 12f, angMin + 0.14f, angMax - 0.14f, 7f * t + 1f, new Color(0.40f, 0.94f, 0.24f, t * 0.54f), new Color(0.90f, 1f, 0.78f, t * 0.92f));
                    }
                    else
                    {
                        DrawTaperedSlashRibbon(ci, p, r + 18f, angMin, angMax, 11f * t + 2f, new Color(0.48f, 0.84f, 1f, t * 0.52f), new Color(1f, 0.99f, 0.92f, t * 0.95f));
                    }

                    float tipA = visFacing + (1f - t * 2f) * 1.05f * sweepSign;
                    ci.DrawCircle(p + new Vector2(MathF.Cos(tipA), MathF.Sin(tipA)) * (r + 18f), 4.6f * t + 1.2f, Colors.White);
                }
                else if (u.Spec.IsRanged)
                {
                    Vector2 fwd = new(MathF.Cos(visFacing), MathF.Sin(visFacing));
                    Vector2 tip = pAir + fwd * (r + 14f);
                    Color glint = u.Spec.IsXeno
                        ? (u.Type is UnitType.Cerebrate or UnitType.BroodQueen ? new Color(0.84f, 0.42f, 1f, t * 0.95f) : new Color(0.54f, 1f, 0.32f, t * 0.95f))
                        : (u.Type is UnitType.Warlock or UnitType.Sapper ? new Color(1f, 0.56f, 0.18f, t * 0.95f)
                        : (u.Type is UnitType.Spellbow or UnitType.Champion or UnitType.GryphonRider or UnitType.CrystalBasilisk ? new Color(0.45f, 0.92f, 1f, t * 0.95f)
                        : (u.IsHero ? new Color(0.42f, 1f, 0.62f, t * 0.95f) : new Color(1f, 0.95f, 0.72f, t * 0.92f))));
                    ci.DrawArc(pAir + fwd * 6f, r + 6f, visFacing - 0.7f, visFacing + 0.7f, 10, glint, 2.5f * t + 0.8f);
                    ci.DrawCircle(tip, 4.8f * t + 1f, glint);
                    if (u.Type is UnitType.Warlock or UnitType.Sapper or UnitType.Cerebrate or UnitType.BroodQueen or UnitType.Spellbow or UnitType.Champion or UnitType.GryphonRider or UnitType.Crossbowman or UnitType.CrystalBasilisk)
                    {
                        float sparkLen = 8.5f * t + 2.0f;
                        Vector2 perp = new(-fwd.Y, fwd.X);
                        Color sparkCore = new(1f, 0.98f, 0.92f, t * 0.92f);
                        ci.DrawLine(tip - fwd * sparkLen, tip + fwd * (sparkLen * 1.25f), glint, 2.0f * t + 0.6f);
                        ci.DrawLine(tip - perp * (sparkLen * 0.85f), tip + perp * (sparkLen * 0.85f), sparkCore, 1.8f * t + 0.5f);
                    }
                }
            }

            // Rotating arcane rune circle + curved Bézier emerald heal beam with flowing light beads
            if (u.CastAnimTimer > 0.04f && u.Type is not (UnitType.Dragon or UnitType.EmberDrake))
            {
                float ct = Math.Clamp(u.CastAnimTimer / 0.45f, 0f, 1f);
                if (u.Spec.IsXeno)
                {
                    Color xCast = u.Type == UnitType.Cerebrate
                        ? new Color(0.84f, 0.36f, 1f, ct * 0.88f)
                        : new Color(0.46f, 1f, 0.30f, ct * 0.86f);
                    float swirlR = r + 13f + MathF.Sin(_animTime * 9f + u.Id) * 2.5f;
                    for (int vx = 0; vx < 3; vx++)
                    {
                        float va = -_animTime * 4.6f + vx * (Mathf.Tau / 3f);
                        ci.DrawArc(pAir + new Vector2(0, 4), swirlR, va, va + 1.15f, 10, xCast, 2.6f * ct + 0.7f);
                        Vector2 mote = pAir + new Vector2(0, 4) + new Vector2(MathF.Cos(va + 1.15f), MathF.Sin(va + 1.15f)) * swirlR;
                        ci.DrawCircle(mote, 2.8f * ct + 0.9f, new Color(1f, 0.96f, 1f, ct * 0.94f));
                    }
                }
                else
                {
                    Color rc = u.CanHeal ? new Color(0.36f, 1f, 0.72f, ct * 0.82f) : (u.IsHero ? new Color(1f, 0.86f, 0.30f, ct * 0.85f) : new Color(0.42f, 0.90f, 1f, ct * 0.82f));
                    float arcR = r + 14f;
                    float arcA = _animTime * 4f;
                    ci.DrawArc(pAir + new Vector2(0, 4), arcR, arcA, arcA + 1.8f, 12, rc, 2.4f);
                    ci.DrawArc(pAir + new Vector2(0, 4), arcR, arcA + MathF.PI, arcA + MathF.PI + 1.8f, 12, rc, 2.4f);
                    for (int cm = 0; cm < 2; cm++)
                    {
                        float ma = arcA + 1.8f + cm * MathF.PI;
                        Vector2 crownCastMote = pAir + new Vector2(0, 4) + new Vector2(MathF.Cos(ma), MathF.Sin(ma)) * arcR;
                        ci.DrawCircle(crownCastMote, 2.7f * ct + 0.8f, new Color(1f, 0.99f, 0.90f, ct * 0.94f));
                    }
                }
                if (u.CanHeal && u.LastHealTargetId >= 0 && _world != null)
                {
                    var ht = _world.GetUnit(u.LastHealTargetId);
                    if (ht != null && ht.IsAlive && !ht.IsHiddenInside)
                    if (Vec2.DistanceSquared(u.Position, ht.Position) <= 320f * 320f)
                    {
                        CastBeamsRendered++;
                        float htLift = _unitAnimStates.TryGetValue(ht.Id, out var htAnim) ? htAnim.FlyLift : (ht.Spec.IsFlying ? 30f : 0f);
                        Vector2 startP = pAir + new Vector2(0, -14f);
                        Vector2 targetP = new(ht.Position.X, ht.Position.Y - htLift - 6f);
                        Vector2 ctrlP = (startP + targetP) * 0.5f + new Vector2(0, -34f);
                        const int segs = 10;
                        Vector2 prevPt = startP;
                        for (int s = 1; s <= segs; s++)
                        {
                            float tt = s / (float)segs;
                            float omt = 1f - tt;
                            Vector2 curPt = omt * omt * startP + 2f * omt * tt * ctrlP + tt * tt * targetP;
                            ci.DrawLine(prevPt, curPt, new Color(0.34f, 1f, 0.70f, ct * 0.68f), 6.2f * ct + 1.5f);
                            ci.DrawLine(prevPt, curPt, new Color(0.88f, 1f, 0.95f, ct * 0.95f), 2.2f * ct + 0.8f);
                            prevPt = curPt;
                        }
                        for (int bead = 0; bead < 4; bead++)
                        {
                            float bt = (_animTime * 2.2f + bead * 0.25f) % 1f;
                            float omt = 1f - bt;
                            Vector2 bp = omt * omt * startP + 2f * omt * bt * ctrlP + bt * bt * targetP;
                            VisualCraft.DrawSoftGlow(ci, bp, 10f * ct + 3f, new Color(0.45f, 1f, 0.78f, ct * 0.78f));
                            ci.DrawCircle(bp, 2.8f * ct + 0.8f, Colors.White);
                        }
                        // Sacred emerald-gold healing target cross-glint starburst
                        VisualCraft.DrawSoftGlow(ci, targetP, 18f * ct + 6f, new Color(0.44f, 1f, 0.76f, ct * 0.44f));
                        float hSz = 5.5f * ct + 2.0f;
                        Vector2 healTargetCross = targetP + new Vector2(0f, -6f - (1f - ct) * 10f);
                        var hc = new Color(0.92f, 1f, 0.84f, ct * 0.92f);
                        ci.DrawLine(healTargetCross - new Vector2(hSz, 0f), healTargetCross + new Vector2(hSz, 0f), hc, 2.2f);
                        ci.DrawLine(healTargetCross - new Vector2(0f, hSz), healTargetCross + new Vector2(0f, hSz), hc, 2.2f);
                    }
                }
            }

            if (u.IsShielded)
            {
                // Luminous gold-white Aegis Ward energy dome (distinct from Frost ice-blue & Acid lime!)
                float pulse = 0.85f + 0.15f * MathF.Sin(_animTime * 6.5f + u.Id);
                float sr = r + 15f;
                VisualCraft.DrawSoftGlow(ci, pAir + new Vector2(0, -10f), sr * 1.35f, new Color(1f, 0.94f, 0.68f, 0.22f * pulse));
                ci.DrawArc(pAir + new Vector2(0, -10f), sr, 0, Mathf.Tau, 6, new Color(0.94f, 0.96f, 1f, 0.70f * pulse), 2.2f);
                ci.DrawArc(pAir + new Vector2(0, -10f), sr * 0.82f, _animTime * 1.6f, _animTime * 1.6f + Mathf.Tau * 0.72f, 16, new Color(1f, 0.88f, 0.38f, 0.62f * pulse), 1.6f);
            }

            // World-space Acid/Frost Slow downward chevron & Active Warhorn/Fury rising chevrons (no ring soup!)
            if (u.SlowTimer > 0f && !IsTitleDiorama)
            {
                float spSlow = 0.72f + 0.28f * MathF.Sin(_animTime * 7f + u.Id);
                Color slowCol = u.SlowIsAcid ? new Color(0.56f, 1f, 0.28f, 0.94f * spSlow) : new Color(0.48f, 0.92f, 1f, 0.92f * spSlow);
                Vector2 dc = pAir + new Vector2(r + 7f, -r - 12f + MathF.Sin(_animTime * 5f + u.Id) * 2.0f);
                Color dOut = new(0.05f, 0.06f, 0.10f, 0.88f);
                ci.DrawLine(dc + new Vector2(-4f, -3.5f), dc, dOut, 3.2f);
                ci.DrawLine(dc, dc + new Vector2(4f, -3.5f), dOut, 3.2f);
                ci.DrawLine(dc + new Vector2(-3.5f, -3f), dc, slowCol, 1.8f);
                ci.DrawLine(dc, dc + new Vector2(3.5f, -3f), slowCol, 1.8f);
                if (u.SlowIsAcid)
                {
                    for (int ad = 0; ad < 2; ad++)
                    {
                        float acidDripT = (_animTime * 1.1f + ad * 0.5f + u.Id * 0.23f) % 1.0f;
                        Vector2 ap = pAir + new Vector2((ad == 0 ? -r * 0.55f : r * 0.55f), -r * 0.2f + acidDripT * (r * 0.9f + 8f));
                        ci.DrawCircle(ap, 2.2f * (1f - acidDripT * 0.35f), new Color(0.56f, 1f, 0.24f, MathF.Sin(acidDripT * MathF.PI) * 0.88f));
                    }
                }
                else
                {
                    for (int fs = 0; fs < 2; fs++)
                    {
                        float frostShardT = (_animTime * 0.72f + fs * 0.5f + u.Id * 0.31f) % 1.0f;
                        float ang = _animTime * 2.4f + fs * MathF.PI + u.Id;
                        Vector2 fp = pAir + new Vector2(MathF.Cos(ang) * (r * 0.68f + 4f), -r * 0.35f - MathF.Sin(frostShardT * MathF.PI) * 8f);
                        float dSz = 3.2f * (0.7f + 0.3f * MathF.Sin(_animTime * 8f + fs));
                        DrawQuad(ci, fp + new Vector2(0, -dSz), fp + new Vector2(dSz * 0.62f, 0), fp + new Vector2(0, dSz), fp + new Vector2(-dSz * 0.62f, 0),
                            new Color(0.76f, 0.98f, 1f, 0.84f * spSlow));
                    }
                }
            }
            if (!IsTitleDiorama && u.OnCreep && u.Spec.IsXeno && u.HpRatio < 0.99f && !u.IsBurrowed)
            {
                for (int rg = 0; rg < 2; rg++)
                {
                    float rgt = (_animTime * 0.92f + rg * 0.5f + u.Id * 0.17f) % 1.0f;
                    Vector2 rgp = pAir + new Vector2((rg == 0 ? -r * 0.55f : r * 0.55f), 2f - rgt * (r + 16f));
                    ci.DrawCircle(rgp, 1.9f * (1f - rgt * 0.3f), new Color(0.46f, 1f, 0.36f, MathF.Sin(rgt * MathF.PI) * 0.84f));
                }
            }
            if (!IsTitleDiorama && !u.IsHero && u.VeterancyRank >= 3 && !u.IsBurrowed)
            {
                float vt = (_animTime * 0.82f + u.Id * 0.23f) % 1.0f;
                Vector2 vp = pAir + new Vector2(MathF.Sin(_animTime * 3.1f + u.Id) * (r * 0.55f), -r * 0.4f - vt * 20f);
                Color vc = u.Spec.IsXeno ? new Color(0.68f, 1f, 0.44f, MathF.Sin(vt * MathF.PI) * 0.90f) : new Color(1f, 0.90f, 0.38f, MathF.Sin(vt * MathF.PI) * 0.90f);
                ci.DrawCircle(vp, 2.0f * (1f - vt * 0.25f), vc);
            }
            if ((u.BuffTimer > 0f || u.WarcallerAuraTimer > 0f) && !IsTitleDiorama)
            {
                bool activeFury = u.BuffTimer > 0f;
                float bp = MathF.Sin(_animTime * 6f + u.Id) * 2.2f;
                Color buffCol = u.Spec.IsXeno
                    ? (activeFury ? new Color(0.62f, 1f, 0.26f, 0.96f) : new Color(0.76f, 0.44f, 0.98f, 0.88f))
                    : (activeFury ? new Color(1f, 0.62f, 0.18f, 0.96f) : new Color(1f, 0.86f, 0.34f, 0.88f));
                Vector2 chev = pAir + new Vector2(-r - 8f, -r - 12f + bp);
                Color bgOutline = new(0.05f, 0.06f, 0.10f, 0.90f);
                ci.DrawLine(chev + new Vector2(-4f, 3.5f), chev, bgOutline, 3.4f);
                ci.DrawLine(chev, chev + new Vector2(4f, 3.5f), bgOutline, 3.4f);
                ci.DrawLine(chev + new Vector2(-3.5f, 3f), chev, buffCol, 1.8f);
                ci.DrawLine(chev, chev + new Vector2(3.5f, 3f), buffCol, 1.8f);
                if (activeFury)
                {
                    Vector2 chev2 = chev + new Vector2(0f, -4.5f);
                    ci.DrawLine(chev2 + new Vector2(-3.5f, 3f), chev2, bgOutline, 3.0f);
                    ci.DrawLine(chev2, chev2 + new Vector2(3.5f, 3f), bgOutline, 3.0f);
                    ci.DrawLine(chev2 + new Vector2(-3f, 2.5f), chev2, buffCol, 1.6f);
                    ci.DrawLine(chev2, chev2 + new Vector2(3f, 2.5f), buffCol, 1.6f);
                    for (int fe = 0; fe < 2; fe++)
                    {
                        float furyEmberT = (_animTime * 1.15f + fe * 0.5f + u.Id * 0.19f) % 1.0f;
                        Vector2 ep = pAir + new Vector2((fe == 0 ? -r * 0.6f : r * 0.6f) + MathF.Sin(_animTime * 5f + fe) * 3f, 2f - furyEmberT * (r + 18f));
                        ci.DrawCircle(ep, 2.2f * (1f - furyEmberT * 0.35f), new Color(buffCol.R, buffCol.G, buffCol.B, MathF.Sin(furyEmberT * MathF.PI) * 0.90f));
                    }
                }
            }
            else if (u.HasLieutenantAura && !u.IsLieutenant && !u.IsHero && !IsTitleDiorama)
            {
                Vector2 dotP = pAir + new Vector2(-r - 6f, -r - 10f);
                ci.DrawCircle(dotP, 3.3f, new Color(0.05f, 0.06f, 0.10f, 0.86f));
                ci.DrawCircle(dotP, 2.2f, new Color(0.98f, 0.84f, 0.36f, 0.88f));
            }
            if (u.ShieldHp > 0.5f && u.ShieldTimer > 0f && !IsTitleDiorama)
            {
                float sPulse = 0.62f + 0.38f * MathF.Sin(_animTime * 5.2f + u.Id);
                float sAlpha = 0.78f * sPulse;
                Color shCol = ColorblindMode
                    ? new Color(0.92f, 0.98f, 1f, sAlpha)
                    : (u.Spec.IsXeno ? new Color(0.54f, 0.98f, 0.72f, sAlpha) : new Color(0.56f, 0.92f, 1f, sAlpha));
                float sr = r + 5.5f;
                ci.DrawArc(pAir, sr, -0.58f, 0.58f, 10, shCol, 2.1f);
                ci.DrawArc(pAir, sr, MathF.PI - 0.58f, MathF.PI + 0.58f, 10, shCol, 2.1f);
            }

            if (u.IsWorker && !u.IsMilitia && u.CarriedAmount > 0)
            {
                bool hasBespokeCarryArt = (u.Type == UnitType.Peasant
                        && (u.CarriedResourceKind == TileKind.OreVein ? SpriteVault.UnitPeasantCarryOre != null : SpriteVault.UnitPeasantCarry != null))
                    || (u.Type == UnitType.Drone
                        && (u.CarriedResourceKind == TileKind.Forest ? SpriteVault.UnitXenoDroneCarryTimber != null : SpriteVault.UnitXenoDroneCarry != null));
                if (!hasBespokeCarryArt)
                {
                    Color resCol = u.CarriedResourceKind == TileKind.Forest ? new Color(0.58f, 0.36f, 0.16f) : new Color(1f, 0.84f, 0.24f);
                    ci.DrawCircle(p + new Vector2(r * 0.85f, -6), 5.5f, new Color(0.08f, 0.08f, 0.1f));
                    ci.DrawCircle(p + new Vector2(r * 0.85f, -6), 4.2f, resCol);
                }
            }

            if (u.IsHero)
            {
                if (u.CampaignHeroId == CampaignHeroId.None)
                    DrawCrown(ci, pAir + new Vector2(0, -r - 36f), 10f, 6f, -4f, -7f, new Color(1f, 0.86f, 0.28f));
                if (_fontBold != null)
                {
                    bool hasTalent = u.Faction == LocalFaction && ((u.HeroLevel >= 3 && u.TalentTier1 == HeroTalent.None) || (u.HeroLevel >= 6 && u.TalentTier2 == HeroTalent.None));
                    string lvText = _heroLvLabels[Math.Clamp(u.HeroLevel, 0, _heroLvLabels.Length - 1)];
                    float pillW = hasTalent ? 86f : 38f;
                    Rect2 lvPill = new(pAir.X - pillW * 0.5f, pAir.Y - r - 64f, pillW, 16f);
                    ci.DrawRect(lvPill, new Color(0.05f, 0.06f, 0.10f, 0.84f));
                    ci.DrawRect(lvPill, hasTalent ? new Color(1f, 0.84f, 0.24f, 0.92f) : new Color(0.95f, 0.80f, 0.34f, 0.65f), false, 1.1f);
                    ci.DrawString(_fontBold, new Vector2(lvPill.Position.X + 4f, lvPill.Position.Y + 12f), lvText, HorizontalAlignment.Left, -1, 11, new Color(1f, 0.94f, 0.48f));
                    if (hasTalent)
                    {
                        float tPulse = 0.72f + 0.28f * MathF.Sin(_animTime * 7f);
                        ci.DrawString(_fontBold, new Vector2(lvPill.Position.X + 36f, lvPill.Position.Y + 12f), "+TALENT", HorizontalAlignment.Left, -1, 10, new Color(1f, 0.86f, 0.22f, tPulse));
                    }
                }
            }
            else if (u.IsLieutenant)
            {
                int ltCoNum = GetPlayerCompanyNumber(u.SquadId, out Color sqCol);
                if (ltCoNum <= 0) sqCol = GetSquadPaletteColor(Math.Max(0, _world?.GetSquad(u.SquadId)?.ColorIndex ?? 0));
                Vector2 poleBase = pAir + new Vector2(8, -8);
                Vector2 poleTop = poleBase + new Vector2(0, -28);
                ci.DrawLine(poleBase + new Vector2(-1f, 0f), poleTop + new Vector2(-1f, 0f), new Color(0.20f, 0.14f, 0.07f, 0.85f), 2.0f);
                ci.DrawLine(poleBase, poleTop, new Color(0.92f, 0.80f, 0.48f), 2.4f);
                float flutter1 = MathF.Sin(_animTime * (5.8f + _currentWindGust * 4.5f) + u.Id) * (1.8f + _currentWindGust * 1.8f);
                float flutter2 = MathF.Sin(_animTime * (5.8f + _currentWindGust * 4.5f) + u.Id - 1.3f) * (3.2f + _currentWindGust * 2.8f);
                float bLen = 11.5f + _currentWindGust * 2.0f;
                DrawQuad(ci, poleTop, poleTop + new Vector2(bLen, 1.5f + flutter1),
                    poleTop + new Vector2(bLen, 12.5f + flutter1), poleTop + new Vector2(0, 14f), sqCol);
                DrawTri(ci, poleTop + new Vector2(bLen, 1.5f + flutter1),
                    poleTop + new Vector2(bLen + 10.5f + _currentWindGust * 2.5f, 6.5f + flutter2),
                    poleTop + new Vector2(bLen, 12.5f + flutter1), new Color(sqCol.R * 0.84f, sqCol.G * 0.84f, sqCol.B * 0.84f, 0.96f));
                if (u.IsCommander)
                {
                    // Gleaming golden Commander crown crest atop the banner pole
                    Vector2 cr = poleTop + new Vector2(0, -4f);
                    DrawTri(ci, cr + new Vector2(-6f, 2f), cr + new Vector2(-4f, -6f), cr + new Vector2(-1f, 2f), new Color(1f, 0.86f, 0.24f));
                    DrawTri(ci, cr + new Vector2(-2f, 2f), cr + new Vector2(0f, -8f), cr + new Vector2(2f, 2f), new Color(1f, 0.94f, 0.42f));
                    DrawTri(ci, cr + new Vector2(1f, 2f), cr + new Vector2(4f, -6f), cr + new Vector2(6f, 2f), new Color(1f, 0.86f, 0.24f));
                }
                else
                {
                    Vector2 officerFinialTip = poleTop + new Vector2(0, -5.2f);
                    DrawTri(ci, officerFinialTip, poleTop + new Vector2(-2.6f, 0.2f), poleTop + new Vector2(2.6f, 0.2f), new Color(0.98f, 0.88f, 0.48f));
                }
                if (ltCoNum > 0 && ltCoNum < _coDigits.Length && _fontBold != null)
                    ci.DrawString(_fontBold, poleTop + new Vector2(3, 10.5f), _coDigits[ltCoNum], HorizontalAlignment.Left, -1, 10, new Color(0.05f, 0.05f, 0.08f, 0.95f));
            }

            if (!IsTitleDiorama && _fontBold != null && (u.IsRescuable || u.IsEscortVip || u.IsBossObjective))
            {
                string objTxt = u.IsRescuable ? "RESCUE" : (u.IsEscortVip ? "VIP" : "TARGET");
                Color objCol = u.IsRescuable
                    ? (ColorblindMode ? new Color(0.42f, 0.98f, 0.88f) : new Color(0.40f, 1.0f, 0.72f))
                    : (u.IsEscortVip
                        ? new Color(1.0f, 0.92f, 0.36f)
                        : (ColorblindMode ? new Color(1.0f, 0.68f, 0.16f) : new Color(1.0f, 0.38f, 0.32f)));
                float objBob = MathF.Sin(_animTime * 4.6f + u.Id) * 3.0f;
                float pillW = u.IsEscortVip ? 34f : 56f;
                float topOffset = u.IsHero ? 86f : 54f;
                Rect2 campaignObjPill = new(pAir.X - pillW * 0.5f, pAir.Y - r - topOffset + objBob, pillW, 16f);
                ci.DrawRect(campaignObjPill, new Color(0.05f, 0.06f, 0.10f, 0.90f));
                ci.DrawRect(campaignObjPill, new Color(objCol.R, objCol.G, objCol.B, 0.94f), false, 1.3f);
                ci.DrawString(_fontBold, new Vector2(campaignObjPill.Position.X + (u.IsEscortVip ? 6f : 5f), campaignObjPill.Position.Y + 12f), objTxt, HorizontalAlignment.Left, -1, 10, objCol);
                Vector2 objChevTip = new(pAir.X, campaignObjPill.End.Y + 6.0f);
                DrawTri(ci, objChevTip + new Vector2(-4.5f, -5.0f), objChevTip + new Vector2(4.5f, -5.0f), objChevTip, objCol);
            }

            // Crisp high-contrast Company Number Crest beside every assigned player combat soldier (legible even at mobile zoom)
            if (!IsTitleDiorama && !IsCutsceneActive && u.Faction == LocalFaction && u.SquadId >= 0 && u.IsCombatUnit)
            {
                int coNum = GetPlayerCompanyNumber(u.SquadId, out Color coCol);
                if (coNum > 0 && coNum < _coDigits.Length && _fontBold != null)
                {
                    Vector2 bp = pAir + new Vector2(r + 6f, -5f);
                    ci.DrawCircle(bp, 8.8f, new Color(coCol.R * 0.72f, coCol.G * 0.72f, coCol.B * 0.72f, 0.94f));
                    ci.DrawArc(bp, 8.8f, 0, Mathf.Tau, 16, new Color(0.05f, 0.06f, 0.10f, 0.95f), 2.0f);
                    ci.DrawArc(bp, 7.6f, 0, Mathf.Tau, 16, coCol, 1.3f);
                    ci.DrawString(_fontBold, bp + new Vector2(-3.8f, 4.4f), _coDigits[coNum], HorizontalAlignment.Left, -1, 12, new Color(0.99f, 0.97f, 0.92f, 0.98f));
                }
            }

            bool isSelected = u.Id == SelectedUnitId || _selectedUnitSet.Contains(u.Id) || (u.SquadId >= 0 && u.SquadId == SelectedSquadId);
            bool altShowBars = _frameAltShowBars;
            bool hasShield = u.ShieldHp > 0.5f && u.ShieldTimer > 0f;
            // Tactical High-Ground advantage badge (+15% attack damage on Elevation >= 2)
            if (!IsTitleDiorama && !IsCutsceneActive && isSelected && u.Faction == LocalFaction && !u.Spec.IsFlying && u.IsCombatUnit
                && _world != null && _world.Map.GetElevationAt(u.Position) >= 2)
            {
                Vector2 hg = pAir + new Vector2(-r - 7f, -r - 12f);
                Color hgCol = new(1f, 0.90f, 0.36f, 0.96f);
                DrawTri(ci, hg + new Vector2(0f, -5.5f), hg + new Vector2(-4.5f, 2.5f), hg + new Vector2(4.5f, 2.5f), new Color(0.05f, 0.06f, 0.10f, 0.92f));
                DrawTri(ci, hg + new Vector2(0f, -4.0f), hg + new Vector2(-3.2f, 1.8f), hg + new Vector2(3.2f, 1.8f), hgCol);
                if (SelectedUnitIds.Count <= 1 && _fontBold != null)
                {
                    Rect2 hgPill = new(hg.X - 18f, hg.Y - 21f, 36f, 14f);
                    ci.DrawRect(hgPill, new Color(0.05f, 0.06f, 0.10f, 0.88f));
                    ci.DrawRect(hgPill, new Color(1f, 0.86f, 0.32f, 0.82f), false, 1.0f);
                    ci.DrawString(_fontBold, new Vector2(hgPill.Position.X + 4f, hgPill.Position.Y + 10.5f), "+15%", HorizontalAlignment.Left, -1, 10, hgCol);
                }
            }
            // Dashed attack-target / Bombardment tether for selected friendly units
            if (!IsTitleDiorama && isSelected && u.Faction == LocalFaction && _world != null)
            {
                if (u.AttackGroundTarget.HasValue)
                {
                    Vector2 bombPt = new(u.AttackGroundTarget.Value.X, u.AttackGroundTarget.Value.Y);
                    Vector2 dB = bombPt - p;
                    float distB = dB.Length();
                    if (distB > 20f && distB < 920f)
                    {
                        Vector2 dirB = dB / distB;
                        Color bCol = new(1f, 0.62f, 0.18f, 0.72f);
                        float bPhase = (_animTime * 40f) % 18f;
                        for (float d = 14f + bPhase; d < distB - 14f; d += 18f)
                            ci.DrawLine(p + dirB * d, p + dirB * MathF.Min(d + 9f, distB - 14f), bCol, 1.8f);
                        float dragonSplashScale = u.Type == UnitType.Dragon ? 1f + _world.GetFaction(u.Faction).DragonScaleLevel * 0.25f : 1f;
                        float splashR = MathF.Max(22f, u.Spec.SplashRadius * dragonSplashScale);
                        ci.DrawArc(bombPt, splashR, 0, Mathf.Tau, 24, new Color(1f, 0.56f, 0.16f, 0.68f), 1.8f);
                        for (int bt = 0; bt < 4; bt++)
                        {
                            float bang = bt * MathF.PI * 0.5f;
                            Vector2 bDir = new(MathF.Cos(bang), MathF.Sin(bang));
                            Vector2 bombardZoneTick = bombPt + bDir * splashR;
                            ci.DrawLine(bombardZoneTick - bDir * 6f, bombardZoneTick + bDir * 4f, bCol, 1.8f);
                        }
                        DrawQuad(ci, bombPt + new Vector2(0, -4.5f), bombPt + new Vector2(4.5f, 0),
                            bombPt + new Vector2(0, 4.5f), bombPt + new Vector2(-4.5f, 0), new Color(0.05f, 0.06f, 0.09f, 0.85f));
                        ci.DrawLine(bombPt + new Vector2(-7f, 0), bombPt + new Vector2(7f, 0), bCol, 1.8f);
                        ci.DrawLine(bombPt + new Vector2(0, -7f), bombPt + new Vector2(0, 7f), bCol, 1.8f);
                    }
                }
                Vector2? atkTargetPos = null;
                if (u.TargetUnitId >= 0)
                {
                    var tu = _world.GetUnit(u.TargetUnitId);
                    if (tu != null && tu.IsAlive && !tu.IsHiddenInside && SimulationWorld.AreHostile(u.Faction, tu.Faction))
                        atkTargetPos = new Vector2(tu.Position.X, tu.Position.Y);
                }
                else if (u.TargetBuildingId >= 0)
                {
                    var tb = _world.GetBuilding(u.TargetBuildingId);
                    if (tb != null && tb.IsAlive && SimulationWorld.AreHostile(u.Faction, tb.Faction))
                        atkTargetPos = new Vector2(tb.Center.X, tb.Center.Y);
                }
                if (atkTargetPos.HasValue)
                {
                    Vector2 deltaT = atkTargetPos.Value - p;
                    float distT = deltaT.Length();
                    if (distT > 26f && distT < 760f)
                    {
                        Vector2 dirT = deltaT / distT;
                        Color tetherCol = ColorblindMode ? new Color(1f, 0.68f, 0.14f, 0.72f) : new Color(1f, 0.30f, 0.24f, 0.62f);
                        Vector2 perpT = new(-dirT.Y, dirT.X);
                        float phase = (_animTime * 44f) % 16f;
                        for (float d = 14f + phase; d < distT - 14f; d += 16f)
                            ci.DrawLine(p + dirT * d, p + dirT * MathF.Min(d + 8f, distT - 14f), tetherCol, 1.8f);
                        if (distT > 46f)
                        {
                            float tf = (_animTime * 1.1f) % 1f;
                            Vector2 atkTetherChev = p + dirT * (14f + (distT - 28f) * tf);
                            ci.DrawLine(atkTetherChev - dirT * 5.5f + perpT * 4.2f, atkTetherChev, tetherCol, 2.0f);
                            ci.DrawLine(atkTetherChev - dirT * 5.5f - perpT * 4.2f, atkTetherChev, tetherCol, 2.0f);
                        }
                        float lockR = 16f + MathF.Sin(_animTime * 8f) * 2f;
                        Color lockCol = new(tetherCol.R, tetherCol.G, tetherCol.B, 0.82f);
                        ci.DrawArc(atkTargetPos.Value, lockR, 0, Mathf.Tau, 16, lockCol, 1.8f);
                        for (int lt = 0; lt < 4; lt++)
                        {
                            float lang = lt * MathF.PI * 0.5f + MathF.PI * 0.25f;
                            Vector2 lDir = new(MathF.Cos(lang), MathF.Sin(lang));
                            Vector2 atkLockTick = atkTargetPos.Value + lDir * lockR;
                            ci.DrawLine(atkLockTick - lDir * 4.5f, atkLockTick + lDir * 3.5f, lockCol, 1.8f);
                        }
                    }
                }
            }
            if (!IsTitleDiorama && (u.HpRatio < 0.98f || isSelected || u.IsLieutenant || u.IsHero || hasShield || altShowBars || u.IsSummoned))
            {
                float bw = Math.Clamp(22f + MathF.Sqrt(Math.Max(50f, u.MaxHp)) * 0.85f, 24f, u.IsHero ? 44f : (u.IsLieutenant ? 36f : 38f));
                float bh = u.IsHero ? 5.5f : 4.5f;
                float topY = pAir.Y - (u.IsLieutenant ? r + 24f : r + 18f);
                Rect2 bar = new(pAir.X - bw * 0.5f, topY, bw, bh);
                ci.DrawRect(bar.Grow(0.6f), new Color(0.04f, 0.05f, 0.08f, 0.92f));
                Color hpCol = ColorblindMode
                    ? (u.HpRatio > 0.55f ? new Color(0.18f, 0.88f, 1f) : (u.HpRatio > 0.28f ? new Color(1f, 0.76f, 0.16f) : new Color(0.96f, 0.46f, 0.08f)))
                    : (u.HpRatio > 0.55f ? new Color(0.32f, 0.90f, 0.38f) : u.HpRatio > 0.28f ? new Color(0.96f, 0.78f, 0.22f) : new Color(0.95f, 0.28f, 0.26f));
                float hpFillW = bw * u.HpRatio;
                ci.DrawRect(new Rect2(bar.Position, new Vector2(hpFillW, bh)), hpCol);
                if (hpFillW > 2f)
                {
                    Color unitHpShine = new(MathF.Min(1f, hpCol.R + 0.30f), MathF.Min(1f, hpCol.G + 0.30f), MathF.Min(1f, hpCol.B + 0.30f), 0.62f);
                    ci.DrawRect(new Rect2(bar.Position, new Vector2(hpFillW, 1.3f)), unitHpShine);
                }
                // 100-HP visual segment ticks for instant unit bulk readability
                if (u.MaxHp >= 180f)
                {
                    int segs = Math.Min(6, (int)(u.MaxHp / 100f));
                    Color tickCol = new(0.06f, 0.06f, 0.09f, 0.72f);
                    for (int si = 1; si <= segs; si++)
                    {
                        float tx = bar.Position.X + bw * (si * 100f / u.MaxHp);
                        if (tx >= bar.End.X - 2f) break;
                        ci.DrawLine(new Vector2(tx, bar.Position.Y), new Vector2(tx, bar.End.Y), tickCol, 1.0f);
                    }
                }
                // ShieldHp overlay strip atop HP bar (crisp white-silver in ColorblindMode so it contrasts sharply vs cyan HP)
                if (hasShield)
                {
                    float sRatio = Math.Clamp(u.ShieldHp / Math.Max(40f, u.MaxHp * 0.55f), 0.08f, 1f);
                    Rect2 sBar = new(bar.Position.X, bar.Position.Y - 3.2f, bw * sRatio, 2.6f);
                    ci.DrawRect(new Rect2(bar.Position.X, bar.Position.Y - 3.2f, bw, 2.6f), new Color(0.05f, 0.10f, 0.16f, 0.78f));
                    ci.DrawRect(sBar, ColorblindMode ? new Color(0.94f, 0.96f, 1f, 0.98f) : new Color(0.34f, 0.92f, 1f, 0.96f));
                }
                // Timed-life expiration bar beneath HP bar for summoned units
                if (u.IsSummoned && u.SummonLifeRemaining > 0f)
                {
                    float sumRatio = Math.Clamp(u.SummonLifeRemaining / 30f, 0.04f, 1f);
                    ci.DrawRect(new Rect2(bar.Position.X, bar.End.Y + 1.2f, bw, 2.2f), new Color(0.06f, 0.05f, 0.12f, 0.80f));
                    ci.DrawRect(new Rect2(bar.Position.X, bar.End.Y + 1.2f, bw * sumRatio, 2.2f), new Color(0.76f, 0.48f, 1f, 0.94f));
                }
            }

            // Golden Battle Veterancy Stars (1..3 kills thresholds: 2 / 5 / 10 kills) with shield clearance & shadow
            if (!IsTitleDiorama && !u.IsHero && u.VeterancyRank > 0)
            {
                int vRank = Math.Clamp(u.VeterancyRank, 1, 3);
                float vetY = pAir.Y - r - (u.IsLieutenant ? 33f : 26f) - (hasShield ? 4f : 0f);
                float spacing = 7.2f;
                float startX = pAir.X - (vRank - 1) * spacing * 0.5f;
                for (int vi = 0; vi < vRank; vi++)
                {
                    bool centerCrown = vRank == 3 && vi == 1;
                    float sz = centerCrown ? 3.8f : 3.0f;
                    Vector2 vetRankPip = new(startX + vi * spacing, vetY - (centerCrown ? 1.5f : 0f));
                    DrawQuad(ci, vetRankPip + new Vector2(0, -sz - 1.2f), vetRankPip + new Vector2(sz + 0.9f, 0),
                        vetRankPip + new Vector2(0, sz + 1.2f), vetRankPip + new Vector2(-sz - 0.9f, 0),
                        new Color(0.05f, 0.05f, 0.08f, 0.92f));
                    DrawQuad(ci, vetRankPip + new Vector2(0, -sz), vetRankPip + new Vector2(sz * 0.85f, 0),
                        vetRankPip + new Vector2(0, sz), vetRankPip + new Vector2(-sz * 0.85f, 0),
                        centerCrown ? new Color(1f, 0.95f, 0.44f) : new Color(1f, 0.84f, 0.24f));
                    ci.DrawCircle(vetRankPip + new Vector2(-0.5f, -0.9f), 0.8f, new Color(1f, 1f, 1f, 0.90f));
                }
            }

            // Crisp dark-slate gold dojo march badge drawn above ALL sprites & scaffolding!
            if (u.State == UnitState.EnteringTraining && u.TrainingBuildingId >= 0 && _world != null && _fontBold != null && !IsTitleDiorama)
            {
                var dojo = _world.GetBuilding(u.TrainingBuildingId);
                if (dojo != null && dojo.IsAlive)
                {
                    if (!_dojoBadgeCache.TryGetValue(dojo.Type, out string? badge))
                    {
                        badge = $"-> {dojo.Spec.ShortName}";
                        _dojoBadgeCache[dojo.Type] = badge;
                    }
                    float pw = MathF.Max(70f, badge.Length * 7.2f + 12f);
                    Rect2 pill = new(p.X - pw * 0.5f, p.Y - r - 48f, pw, 18f);
                    ci.DrawRect(pill, new Color(0.06f, 0.07f, 0.11f, 0.92f));
                    ci.DrawRect(pill, new Color(0.95f, 0.78f, 0.30f, 0.90f), false, 1.3f);
                    ci.DrawString(_fontBold, new Vector2(pill.Position.X + 6f, pill.Position.Y + 13.5f), badge, HorizontalAlignment.Left, -1, 12, new Color(1f, 0.92f, 0.48f, 0.98f));
                }
            }

            // Unmistakable pulsing golden-amber "LAZY / IDLE" marker on idle Peasants & Drones!
            if (!IsTitleDiorama && !IsCutsceneActive && u.Faction == LocalFaction && u.IsWorker && u.State == UnitState.Idle && !u.IsHiddenInside)
            {
                IdleMarkersRendered++;
                float pulse = 0.5f + 0.5f * MathF.Sin(_animTime * 4.8f + u.Id * 1.1f);
                float bob = MathF.Sin(_animTime * 3.4f + u.Id) * 2.8f;
                Color accent = u.Spec.IsXeno ? new Color(0.74f, 0.98f, 0.28f) : new Color(1f, 0.84f, 0.22f);

                // Single expanding pulsing ground halo under idle "Zzz" worker badge (no duplicate inner ring!)
                float ringR = r + 7f + pulse * 6f;
                ci.DrawArc(p + new Vector2(0, 4), ringR, 0, Mathf.Tau, 24, new Color(accent.R, accent.G, accent.B, 0.38f + 0.36f * pulse), 2.0f);

                if (_fontBold != null)
                {
                    // Gently bobbing floating "Zzz" pill badge above the lazy worker
                    string txt = "Zzz";
                    float tw = _fontBold.GetStringSize(txt, HorizontalAlignment.Left, -1, 12).X;
                    float pw = MathF.Max(46f, tw + 14f);
                    Rect2 pill = new(p.X - pw * 0.5f, p.Y - r - 40f + bob, pw, 18f);
                    ci.DrawRect(new Rect2(pill.Position + new Vector2(1f, 1.5f), pill.Size), new Color(0f, 0f, 0f, 0.48f));
                    ci.DrawRect(pill, new Color(0.07f, 0.06f, 0.10f, 0.94f));
                    ci.DrawLine(new Vector2(pill.Position.X + 2f, pill.Position.Y + 1f), new Vector2(pill.End.X - 2f, pill.Position.Y + 1f), new Color(accent.R, accent.G, accent.B, 0.34f), 1.0f);
                    ci.DrawRect(pill, new Color(accent.R, accent.G, accent.B, 0.86f + 0.14f * pulse), false, 1.5f);
                    ci.DrawString(_fontBold, new Vector2(pill.Position.X + (pw - tw) * 0.5f, pill.Position.Y + 13.5f), txt, HorizontalAlignment.Left, -1, 12, accent.Lightened(0.18f));

                    // Two small rising animated "z" glyphs drifting softly upward
                    for (int zi = 0; zi < 2; zi++)
                    {
                        float phase = ((_animTime * 0.85f + zi * 0.5f + u.Id * 0.17f) % 1f);
                        float zx = pill.Position.X + pw + 3f + phase * 10f;
                        float zy = pill.Position.Y + 6f - phase * 16f;
                        float za = (1f - phase) * 0.88f;
                        string zChar = zi == 0 ? "z" : "Z";
                        int zSz = 10 + zi * 2;
                        ci.DrawString(_fontBold, new Vector2(zx + 1f, zy + 1f), zChar, HorizontalAlignment.Left, -1, zSz, new Color(0.03f, 0.04f, 0.08f, za * 0.90f));
                        ci.DrawString(_fontBold, new Vector2(zx, zy), zChar, HorizontalAlignment.Left, -1, zSz, new Color(accent.R, accent.G, accent.B, za));
                    }
                }
            }
        }

        private static void DrawSpokedWheel(CanvasItem ci, Vector2 hub, float radius, float angle, float alpha = 0.80f)
        {
            // Slightly elliptical isometric spoke overlay tucked cleanly inside the painted wheel rims
            for (int k = 0; k < 6; k++)
            {
                float a = angle + k * (Mathf.Tau / 6f);
                Vector2 spoke = new(MathF.Cos(a) * radius * 0.78f, MathF.Sin(a) * radius);
                ci.DrawLine(hub, hub + spoke, new Color(0.74f, 0.54f, 0.28f, alpha * 0.72f), 1.5f);
            }
            ci.DrawCircle(hub, 2.0f, new Color(0.95f, 0.78f, 0.34f, alpha * 0.88f));
        }

        private static readonly Vector2[] _slashOuter26 = new Vector2[26];
        private static readonly Vector2[] _slashInner13 = new Vector2[13];
        private static readonly Vector2[] _tri3 = new Vector2[3];
        private static readonly Vector2[] _quad4 = new Vector2[4];
        private static readonly Vector2[] _crown7 = new Vector2[7];
        private static readonly Vector2[] _crown8 = new Vector2[8];

        private static void DrawTri(CanvasItem ci, Vector2 a, Vector2 b, Vector2 c, Color col)
        {
            float triArea2 = MathF.Abs((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X));
            if (triArea2 < 0.02f) return;
            _tri3[0] = a; _tri3[1] = b; _tri3[2] = c;
            ci.DrawColoredPolygon(_tri3, col);
        }

        private static void DrawQuad(CanvasItem ci, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
        {
            float quadArea2 = MathF.Abs((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X))
                + MathF.Abs((c.X - a.X) * (d.Y - a.Y) - (c.Y - a.Y) * (d.X - a.X));
            if (quadArea2 < 0.04f) return;
            _quad4[0] = a; _quad4[1] = b; _quad4[2] = c; _quad4[3] = d;
            ci.DrawColoredPolygon(_quad4, col);
        }

        private static void DrawCrown(CanvasItem ci, Vector2 cp, float halfW, float baseY, float sideY, float tipY, Color fillCol, Color? outlineCol = null)
        {
            float inX = halfW * 0.30f;
            float sideX = halfW * 0.78f;
            float dipY = baseY * 0.25f;
            _crown7[0] = cp + new Vector2(-halfW, baseY);
            _crown7[1] = cp + new Vector2(-sideX, sideY);
            _crown7[2] = cp + new Vector2(-inX, dipY);
            _crown7[3] = cp + new Vector2(0f, tipY);
            _crown7[4] = cp + new Vector2(inX, dipY);
            _crown7[5] = cp + new Vector2(sideX, sideY);
            _crown7[6] = cp + new Vector2(halfW, baseY);
            ci.DrawColoredPolygon(_crown7, fillCol);
            if (outlineCol.HasValue)
            {
                for (int i = 0; i < 7; i++) _crown8[i] = _crown7[i];
                _crown8[7] = _crown7[0];
                ci.DrawPolyline(_crown8, outlineCol.Value, 1.3f);
            }
        }

        private static void DrawTaperedSlashRibbon(CanvasItem ci, Vector2 center, float radius, float a0, float a1, float maxThickness, Color outerCol, Color coreCol)
        {
            const int segs = 12;
            for (int i = 0; i <= segs; i++)
            {
                float f = i / (float)segs;
                float a = a0 + (a1 - a0) * f;
                float w = MathF.Sin(f * MathF.PI) * maxThickness;
                Vector2 dir = new(MathF.Cos(a), MathF.Sin(a));
                _slashOuter26[i] = center + dir * (radius + w * 0.55f);
                _slashOuter26[25 - i] = center + dir * Math.Max(4f, radius - w * 0.55f);
                _slashInner13[i] = center + dir * radius;
            }
            ci.DrawColoredPolygon(_slashOuter26, outerCol);
            for (int i = 0; i < segs; i++)
            {
                float f = (i + 0.5f) / segs;
                ci.DrawLine(_slashInner13[i], _slashInner13[i + 1], coreCol, Math.Max(1.0f, MathF.Sin(f * MathF.PI) * (maxThickness * 0.36f)));
            }
        }

        private static void DrawDragonBreathStream(CanvasItem ci, Vector2 origin, Vector2 target, float alpha, float time)
        {
            Vector2 delta = target - origin;
            float len = delta.Length();
            if (len < 12f) return;
            Vector2 dir = delta / len;
            Vector2 side = new(-dir.Y, dir.X);
            float reach = len * Math.Clamp(1.06f - alpha * 0.22f, 0.58f, 1.04f);
            Vector2 tipPos = origin + dir * reach;

            // 1. Dynamic warm ground illumination pool along the fire path
            VisualCraft.DrawSoftGlow(ci, Vector2.Zero == origin ? tipPos : origin.Lerp(tipPos, 0.55f) + new Vector2(0, 26f), reach * 0.52f + 22f, new Color(1f, 0.42f, 0.08f, alpha * 0.22f));
            VisualCraft.DrawSoftGlow(ci, origin, 38f * alpha + 12f, new Color(1f, 0.78f, 0.26f, alpha * 0.90f));

            // 2. Outer rolling dark charcoal soot & smoke billows rising behind the flame jet
            for (int i = 0; i < 10; i++)
            {
                float phase = ((time * 2.1f + i * 0.10f) % 1f);
                float puffFrac = 0.20f + phase * 0.84f;
                float curl = MathF.Sin(time * 9f + i * 1.9f + puffFrac * 6f) * (16f * puffFrac);
                float riseY = -phase * 26f;
                Vector2 sp = origin + dir * (reach * puffFrac) + side * curl + new Vector2(0, riseY);
                float rad = (10f + puffFrac * 26f) * (0.75f + alpha * 0.40f);
                ci.DrawCircle(sp, rad, new Color(0.16f, 0.12f, 0.10f, alpha * (1f - phase * 0.55f) * 0.34f));
            }

            // 3. 22 overlapping advecting fluid-like fire puffs (blackbody thermal gradient: white-hot -> gold -> orange -> crimson)
            const int puffs = 22;
            for (int i = 0; i < puffs; i++)
            {
                float flow = ((time * 3.6f + i / (float)puffs) % 1f);
                float turbA = MathF.Sin(time * 18f + i * 2.3f + flow * 9f) * (15f * flow);
                float turbB = MathF.Cos(time * 13f + i * 1.7f - flow * 7f) * (9f * flow);
                Vector2 pp = origin + dir * (reach * flow) + side * (turbA + turbB * 0.5f) + new Vector2(0, -flow * 7f);
                float radius = (6.5f + flow * 24f) * (0.68f + alpha * 0.48f);

                Color c = flow < 0.18f
                    ? new Color(1f, 0.98f, 0.82f, alpha * 0.92f)            // White-hot jaw ignition
                    : flow < 0.42f
                    ? new Color(1f, 0.78f, 0.18f, alpha * 0.82f)            // Golden plasma core
                    : flow < 0.72f
                    ? new Color(1f, 0.44f, 0.08f, alpha * 0.68f)            // Turbulent orange flame tongues
                    : new Color(0.86f, 0.18f, 0.04f, alpha * 0.48f);        // Cooling crimson outer licks

                VisualCraft.DrawSoftGlow(ci, pp, radius * 1.65f, new Color(c.R, c.G, c.B, c.A * 0.42f));
                ci.DrawCircle(pp, radius * 0.68f, c);
            }

            // 4. Blazing white-hot ignition spine & roaring rounded impact fireball plume
            ci.DrawLine(origin, origin + dir * (reach * 0.36f), new Color(1f, 0.98f, 0.76f, alpha * 0.88f), 7f * alpha + 2f);
            VisualCraft.DrawSoftGlow(ci, tipPos, 58f * alpha + 18f, new Color(1f, 0.38f, 0.06f, alpha * 0.78f));
            VisualCraft.DrawSoftGlow(ci, tipPos, 30f * alpha + 10f, new Color(1f, 0.84f, 0.24f, alpha * 0.88f));
            ci.DrawCircle(tipPos, 13f * alpha + 4f, new Color(1f, 0.97f, 0.72f, alpha * 0.76f));

            // 5. 14 wind-drifted incandescent ember sparks racing down & swirling outward
            for (int k = 0; k < 14; k++)
            {
                float sf = ((time * (3.2f + (k % 3) * 0.6f) + k * 0.071f) % 1f);
                float off = MathF.Sin(time * 20f + k * 2.1f) * (24f * sf + 3f);
                float lift = -sf * (10f + (k % 4) * 5f);
                Vector2 spPos = origin + dir * (reach * sf) + side * off + new Vector2(0, lift);
                ci.DrawCircle(spPos, (2.8f - sf * 1.2f) * alpha + 0.8f, new Color(1f, 0.94f - sf * 0.35f, 0.56f - sf * 0.38f, alpha * (1f - sf * 0.45f)));
            }
        }

        private static Vec2 ResolveLiveTarget(ProjectileEntity p, SimulationWorld world)
        {
            if (p.TargetUnitId >= 0)
            {
                var tu = world.GetUnit(p.TargetUnitId);
                if (tu != null && tu.IsAlive) return tu.Position;
            }
            if (p.TargetBuildingId >= 0)
            {
                var tb = world.GetBuilding(p.TargetBuildingId);
                if (tb != null && tb.IsAlive) return tb.Center;
            }
            return p.FallbackTarget;
        }

        private void DrawBossTelegraphRing(CanvasItem ci, UnitEntity u)
        {
            Vector2 bp = new(u.BossTelegraphPos.X, u.BossTelegraphPos.Y);
            float br = Math.Max(72f, u.BossTelegraphRadius) + (u.Type == UnitType.MagmaBehemoth ? 14f : 0f);
            float prog = Math.Clamp(1f - u.BossTelegraphTimer / 1.15f, 0f, 1f);
            float pulse = 0.65f + 0.35f * MathF.Sin(_animTime * 18f);
            Color fillC = ColorblindMode ? new Color(0.95f, 0.24f, 0.84f, 0.26f + prog * 0.24f) : new Color(1f, 0.22f, 0.12f, 0.24f + prog * 0.22f);
            Color ringC = ColorblindMode ? new Color(1f, 0.92f, 0.42f, 0.95f * pulse) : new Color(1f, 0.36f, 0.14f, 0.88f * pulse);
            ci.DrawCircle(bp, br * prog, fillC);
            ci.DrawArc(bp, br, 0, Mathf.Tau, 40, ringC, 3.2f);
            if (ColorblindMode)
                ci.DrawArc(bp, br - 4.5f, 0, Mathf.Tau, 40, new Color(0.98f, 0.28f, 0.88f, 0.92f), 2.2f);
            // 4 converging cardinal hazard chevrons sliding inward as impact approaches
            float chDist = br + 10f - prog * (br * 0.35f + 10f);
            for (int cv = 0; cv < 4; cv++)
            {
                float ca = cv * (MathF.PI * 0.5f);
                Vector2 dir = new(MathF.Cos(ca), MathF.Sin(ca));
                Vector2 perp = new(-dir.Y, dir.X);
                Vector2 telegraphChev = bp + dir * chDist;
                ci.DrawLine(telegraphChev + dir * 7f + perp * 6f, telegraphChev, ringC, 2.8f);
                ci.DrawLine(telegraphChev + dir * 7f - perp * 6f, telegraphChev, ringC, 2.8f);
            }
            // Radial 2-segment ground-fissure crack lines telegraphing imminent slam impact
            if (prog > 0.35f)
            {
                float crackA = Math.Clamp((prog - 0.35f) / 0.65f, 0f, 1f);
                Color crackCol = new(ringC.R, ringC.G, ringC.B, crackA * 0.82f);
                float cLen = br * prog * 0.92f;
                for (int cr = 0; cr < 6; cr++)
                {
                    float ca = cr * (MathF.Tau / 6f) + u.Id * 0.4f;
                    Vector2 dir = new(MathF.Cos(ca), MathF.Sin(ca));
                    Vector2 perp = new(-dir.Y, dir.X);
                    Vector2 p0 = bp + dir * 16f;
                    Vector2 pMid = bp + dir * (16f + cLen * 0.52f) + perp * (cr % 2 == 0 ? 7f : -7f);
                    Vector2 telegraphCrack = bp + dir * MathF.Max(18f, cLen);
                    ci.DrawLine(p0, pMid, crackCol, 2.0f);
                    ci.DrawLine(pMid, telegraphCrack, crackCol, 1.5f);
                }
            }
            if (_fontBold != null)
            {
                ci.DrawCircle(bp, 14f, new Color(0.08f, 0.03f, 0.04f, 0.86f));
                ci.DrawArc(bp, 14f, 0f, Mathf.Tau, 16, ringC, 1.8f);
                ci.DrawString(_fontBold, bp + new Vector2(-4f, 7f), "!", HorizontalAlignment.Left, -1, 20, new Color(1f, 0.96f, 0.56f, 0.98f));
            }
        }

        private void DrawProjectile(CanvasItem ci, ProjectileEntity p, float animTime, SimulationWorld world)
        {
            Vector2 groundPos = new(p.Position.X, p.Position.Y);
            Vec2 liveTarget = ResolveLiveTarget(p, world);
            float startLift = 0f;
            if (p.ShooterUnitId >= 0)
            {
                var su = world.GetUnit(p.ShooterUnitId);
                if (su != null && su.Spec.IsFlying)
                {
                    float rawLift = _unitAnimStates.TryGetValue(su.Id, out var sas) ? sas.FlyLift : 30f;
                    // Subtract baked world-Y spawn offset (-14..-18px) on flying projectiles so they don't double-lift above wings!
                    float bakedY = p.Kind is ProjectileKind.DragonFire or ProjectileKind.AcidGlob or ProjectileKind.ChainLightning or ProjectileKind.BioGlaive ? 16f : 0f;
                    startLift = MathF.Max(0f, rawLift - bakedY);
                }
            }
            float endLift = 0f;
            if (p.TargetUnitId >= 0)
            {
                var tu = world.GetUnit(p.TargetUnitId);
                if (tu != null && tu.Spec.IsFlying)
                    endLift = _unitAnimStates.TryGetValue(tu.Id, out var tas) ? tas.FlyLift : 30f;
            }
            float totalDistAll = Math.Max(30f, Vec2.Distance(p.StartPos, liveTarget));
            float doneDistAll = Vec2.Distance(p.StartPos, p.Position);
            float fracAll = Math.Clamp(doneDistAll / totalDistAll, 0f, 1f);
            float liftY = Mathf.Lerp(startLift, endLift, fracAll);
            float liftSlope = (endLift - startLift) / totalDistAll;
            Vector2 pos = new(groundPos.X, groundPos.Y - liftY);
            Vector2 d = new Vector2(p.Velocity.X, p.Velocity.Y).Normalized();
            if (d.LengthSquared() < 0.01f)
            {
                Vector2 toTarget = new Vector2(liveTarget.X - p.Position.X, liveTarget.Y - p.Position.Y);
                d = toTarget.LengthSquared() > 1f ? toTarget.Normalized() : Vector2.Right;
            }
            switch (p.Kind)
            {
                case ProjectileKind.Arrow:
                case ProjectileKind.TowerBolt:
                    {
                        bool isTower = p.Kind == ProjectileKind.TowerBolt;
                        float totalDist = totalDistAll;
                        float frac = fracAll;
                        float peak = MathF.Min(isTower ? 40f : 36f, totalDist * 0.16f);
                        float arcH = MathF.Sin(frac * MathF.PI) * peak;
                        float arcSlope = MathF.Cos(frac * MathF.PI) * MathF.PI * (peak / totalDist) + liftSlope;
                        Vector2 airPos = pos + new Vector2(0, -arcH);
                        Vector2 tang = new Vector2(d.X, d.Y - arcSlope).Normalized();
                        Vector2 perp = new(-tang.Y, tang.X);
                        VisualCraft.DrawDropShadow(ci, groundPos + new Vector2(0, 4f), isTower ? 7.5f : 5.2f, 3f, 0.34f);
                        ci.DrawLine(airPos - tang * 18f, airPos, new Color(isTower ? 1f : 0.95f, isTower ? 0.70f : 0.90f, isTower ? 0.28f : 0.72f, 0.42f), isTower ? 4.2f : 3f);
                        ci.DrawLine(airPos - tang * 11f, airPos + tang * 7f, isTower ? new Color(1f, 0.84f, 0.36f) : new Color(0.96f, 0.92f, 0.80f), 2.5f);
                        // Crisp fletching feathers + metallic triangular arrowhead
                        ci.DrawLine(airPos - tang * 11f, airPos - tang * 14f + perp * 3.2f, new Color(0.86f, 0.84f, 0.78f, 0.92f), 1.4f);
                        ci.DrawLine(airPos - tang * 11f, airPos - tang * 14f - perp * 3.2f, new Color(0.86f, 0.84f, 0.78f, 0.92f), 1.4f);
                        Vector2 arrowTipPt = airPos + tang * (isTower ? 11.5f : 9.8f);
                        float hHalf = isTower ? 3.8f : 2.9f;
                        DrawTri(ci, arrowTipPt, airPos + tang * 4.2f + perp * hHalf, airPos + tang * 4.2f - perp * hHalf,
                            isTower ? new Color(1f, 0.90f, 0.46f) : new Color(0.95f, 0.97f, 1f));
                        ci.DrawCircle(airPos + tang * 7.5f, 1.4f, new Color(1f, 0.99f, 0.90f, 0.88f));
                        break;
                    }
                case ProjectileKind.ArcaneBolt:
                    {
                        Vector2 perpA = new(-d.Y, d.X);
                        ci.DrawLine(pos - d * 20f, pos, new Color(0.42f, 0.72f, 1f, 0.42f), 5.6f);
                        for (int wm = 0; wm < 2; wm++)
                        {
                            float wOff = (wm + 1) * 10f;
                            float wig = MathF.Sin(animTime * 22f + p.Id + wm * 2.4f) * (3.5f + wm * 1.5f);
                            Vector2 arcaneWakeMote = pos - d * wOff + perpA * wig;
                            ci.DrawCircle(arcaneWakeMote, 2.3f - wm * 0.5f, new Color(0.70f, 0.90f, 1f, 0.78f - wm * 0.24f));
                        }
                        VisualCraft.DrawSoftGlow(ci, pos, 18f, new Color(0.42f, 0.78f, 1f, 0.65f));
                        float ra = animTime * 8.5f;
                        ci.DrawLine(pos + new Vector2(MathF.Cos(ra), MathF.Sin(ra)) * -7f, pos + new Vector2(MathF.Cos(ra), MathF.Sin(ra)) * 7f, new Color(0.85f, 0.96f, 1f, 0.85f), 1.8f);
                        ci.DrawLine(pos + new Vector2(-MathF.Sin(ra), MathF.Cos(ra)) * -7f, pos + new Vector2(-MathF.Sin(ra), MathF.Cos(ra)) * 7f, new Color(0.85f, 0.96f, 1f, 0.85f), 1.8f);
                        ci.DrawCircle(pos, 3.8f, Colors.White);
                        break;
                    }
                case ProjectileKind.FrostBolt:
                    {
                        Vector2 perpF = new(-d.Y, d.X);
                        ci.DrawLine(pos - d * 22f, pos, new Color(0.45f, 0.88f, 1f, 0.48f), 6f);
                        for (int wm = 0; wm < 2; wm++)
                        {
                            float wOff = (wm + 1) * 11f;
                            float wig = MathF.Cos(animTime * 20f + p.Id + wm * 2.6f) * (3.8f + wm * 1.4f);
                            Vector2 frostWakeMote = pos - d * wOff + perpF * wig;
                            ci.DrawCircle(frostWakeMote, 2.4f - wm * 0.5f, new Color(0.78f, 0.98f, 1f, 0.82f - wm * 0.25f));
                        }
                        VisualCraft.DrawSoftGlow(ci, pos, 20f, new Color(0.55f, 0.94f, 1f, 0.70f));
                        float rf = animTime * 6.5f;
                        for (int k = 0; k < 3; k++)
                        {
                            float a = rf + k * (MathF.PI / 3f);
                            ci.DrawLine(pos - new Vector2(MathF.Cos(a), MathF.Sin(a)) * 8f, pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 8f, new Color(0.88f, 0.98f, 1f, 0.9f), 1.8f);
                        }
                        ci.DrawCircle(pos, 3.8f, Colors.White);
                        break;
                    }
                case ProjectileKind.HealOrb:
                    {
                        float ps = 0.85f + 0.15f * MathF.Sin(animTime * 10f);
                        ci.DrawLine(pos - d * 16f, pos, new Color(0.32f, 1f, 0.68f, 0.38f), 5.2f);
                        VisualCraft.DrawSoftGlow(ci, pos, 18f * ps, new Color(0.35f, 1f, 0.68f, 0.68f));
                        ci.DrawCircle(pos, 4.4f * ps, new Color(0.82f, 1f, 0.92f));
                        float cSz = 3.6f * ps;
                        Vector2 healOrbCross = pos;
                        ci.DrawLine(healOrbCross - new Vector2(cSz, 0f), healOrbCross + new Vector2(cSz, 0f), Colors.White, 1.8f);
                        ci.DrawLine(healOrbCross - new Vector2(0f, cSz), healOrbCross + new Vector2(0f, cSz), Colors.White, 1.8f);
                        break;
                    }
                case ProjectileKind.SiegeBolt:
                    {
                        float totalDist = Math.Max(40f, Vec2.Distance(p.StartPos, liveTarget));
                        float doneDist = Vec2.Distance(p.StartPos, p.Position);
                        float frac = Math.Clamp(doneDist / totalDist, 0f, 1f);
                        float peak = MathF.Min(48f, totalDist * 0.18f);
                        float arcH = MathF.Sin(frac * MathF.PI) * peak;
                        float arcSlope = MathF.Cos(frac * MathF.PI) * MathF.PI * (peak / totalDist);
                        Vector2 airPos = pos + new Vector2(0, -arcH);
                        Vector2 tang = new Vector2(d.X, d.Y - arcSlope).Normalized();
                        Vector2 perp = new(-tang.Y, tang.X);
                        VisualCraft.DrawDropShadow(ci, groundPos + new Vector2(0, 6f), 16f, 6f, 0.40f);
                        // Smoke wake + sonic air-wake chevrons
                        ci.DrawLine(airPos - tang * 38f, airPos - tang * 10f, new Color(0.76f, 0.72f, 0.66f, 0.38f), 8.5f);
                        ci.DrawLine(airPos - tang * 10f, airPos - tang * 20f + perp * 9f, new Color(1f, 0.96f, 0.86f, 0.45f), 1.8f);
                        ci.DrawLine(airPos - tang * 10f, airPos - tang * 20f - perp * 9f, new Color(1f, 0.96f, 0.86f, 0.45f), 1.8f);
                        // Heavy timber & iron bolt + molten warhead glow
                        ci.DrawLine(airPos - tang * 28f, airPos + tang * 10f, new Color(0.28f, 0.18f, 0.10f, 0.98f), 5.6f);
                        ci.DrawLine(airPos - tang * 24f, airPos + tang * 4f, new Color(1f, 0.80f, 0.32f, 0.62f), 2.8f);
                        VisualCraft.DrawSoftGlow(ci, airPos + tang * 10f, 18f, new Color(1f, 0.48f, 0.12f, 0.78f));
                        Vector2 ballistaHeadTip = airPos + tang * 18f;
                        DrawTri(ci, ballistaHeadTip, airPos + tang * 4.5f + perp * 6.4f, airPos + tang * 4.5f - perp * 6.4f, new Color(0.96f, 0.80f, 0.34f));
                        ci.DrawCircle(airPos + tang * 10f, 3.4f, new Color(1f, 0.95f, 0.66f));
                        break;
                    }
                case ProjectileKind.DragonFire:
                    {
                        Vector2 perp = new(-d.Y, d.X);
                        VisualCraft.DrawSoftGlow(ci, pos + new Vector2(0, 14f), 38f, new Color(1f, 0.42f, 0.08f, 0.36f));
                        // Multi-puff soot smoke + blazing ember comet tail
                        for (int k = 4; k >= 1; k--)
                        {
                            float tf = k * 0.25f;
                            float wig = MathF.Sin(animTime * 24f + p.Id + k * 1.4f) * (4.5f * tf);
                            Vector2 tp = pos - d * (k * 12f) + perp * wig + new Vector2(0, -k * 1.8f);
                            ci.DrawCircle(tp, 10f + k * 2.6f, new Color(0.18f, 0.13f, 0.10f, 0.30f * (1f - tf * 0.45f)));
                            Color fc = k <= 2 ? new Color(1f, 0.68f, 0.14f, 0.76f) : new Color(0.95f, 0.30f, 0.06f, 0.55f);
                            VisualCraft.DrawSoftGlow(ci, tp, 18f + k * 3f, fc);
                        }
                        VisualCraft.DrawSoftGlow(ci, pos, 32f, new Color(1f, 0.50f, 0.10f, 0.92f));
                        ci.DrawCircle(pos, 9.6f, new Color(1f, 0.78f, 0.22f));
                        ci.DrawCircle(pos, 5.2f, new Color(1f, 0.98f, 0.86f));
                        break;
                    }
                case ProjectileKind.SunfireOrb:
                    {
                        float ps = 0.90f + 0.14f * MathF.Sin(animTime * 12f + p.Id);
                        ci.DrawLine(pos - d * 24f, pos, new Color(1f, 0.66f, 0.16f, 0.46f), 7f);
                        VisualCraft.DrawSoftGlow(ci, pos, 28f * ps, new Color(1f, 0.58f, 0.10f, 0.78f));
                        // Rotating solar corona flare rays
                        for (int k = 0; k < 4; k++)
                        {
                            float a = animTime * 6.5f + k * (MathF.PI * 0.25f);
                            Vector2 ray = new Vector2(MathF.Cos(a), MathF.Sin(a)) * (13f * ps);
                            ci.DrawLine(pos - ray, pos + ray, new Color(1f, 0.92f, 0.42f, 0.88f), 2.2f);
                        }
                        ci.DrawCircle(pos, 6.4f * ps, new Color(1f, 0.98f, 0.80f));
                        break;
                    }
                case ProjectileKind.Boulder:
                    {
                        float totalDist = Math.Max(40f, Vec2.Distance(p.StartPos, liveTarget));
                        float doneDist = Vec2.Distance(p.StartPos, p.Position);
                        float frac = Math.Clamp(doneDist / totalDist, 0f, 1f);
                        float peak = MathF.Min(92f, totalDist * 0.32f);
                        float arcH = MathF.Sin(frac * MathF.PI) * peak;
                        float arcSlope = MathF.Cos(frac * MathF.PI) * MathF.PI * peak / totalDist;
                        Vector2 tang = new Vector2(d.X, d.Y - arcSlope).Normalized();
                        Vector2 airPos = pos + new Vector2(0, -arcH);
                        float tumble = animTime * 9.5f + p.Id;
                        VisualCraft.DrawDropShadow(ci, groundPos + new Vector2(0, 6f), 14f, 6.5f, 0.42f);
                        // Trailing soot puffs & drifting magma embers
                        for (int em = 1; em <= 3; em++)
                        {
                            float ef = em * 0.33f;
                            Vector2 ep = airPos - tang * (em * 12f + 4f) + new Vector2(MathF.Sin(tumble + em * 2.1f) * 3.5f, -em * 1.4f);
                            ci.DrawCircle(ep, 7.6f - em * 1.1f, new Color(0.22f, 0.16f, 0.14f, 0.38f * (1f - ef * 0.35f)));
                            ci.DrawCircle(ep + new Vector2(1.5f, -1f), 2.1f, new Color(1f, 0.72f, 0.22f, 0.78f * (1f - ef * 0.4f)));
                        }
                        VisualCraft.DrawSoftGlow(ci, airPos, 30f, new Color(1f, 0.44f, 0.08f, 0.74f));
                        ci.DrawCircle(airPos, 9.2f, new Color(0.28f, 0.22f, 0.18f));
                        // Orbiting dark-basalt crag nubs to convey heavy tumbling rock mass
                        for (int kn = 0; kn < 3; kn++)
                        {
                            float ka = tumble + kn * (MathF.Tau / 3f);
                            ci.DrawCircle(airPos + new Vector2(MathF.Cos(ka), MathF.Sin(ka)) * 5.8f, 4.2f, new Color(0.24f, 0.19f, 0.16f));
                        }
                        // Glowing molten lava fissure cross-crack
                        Vector2 crack = new Vector2(MathF.Cos(tumble * 0.8f), MathF.Sin(tumble * 0.8f)) * 6.4f;
                        ci.DrawLine(airPos - crack, airPos + crack, new Color(1f, 0.64f, 0.18f, 0.94f), 2.8f);
                        ci.DrawLine(airPos + new Vector2(-crack.Y, crack.X) * 0.75f, airPos - new Vector2(-crack.Y, crack.X) * 0.75f, new Color(1f, 0.88f, 0.42f, 0.86f), 1.8f);
                        ci.DrawCircle(airPos, 3.0f, new Color(1f, 0.96f, 0.72f));
                        break;
                    }
                case ProjectileKind.ChainLightning:
                    {
                        float ps = 0.85f + 0.22f * MathF.Sin(animTime * 24f + p.Id);
                        Vector2 perpL = new(-d.Y, d.X);
                        Vector2 chainTailMid = pos - d * 13f + perpL * (MathF.Sin(animTime * 52f + p.Id) * 5.2f);
                        Vector2 chainTailEnd = pos - d * 28f + perpL * (MathF.Cos(animTime * 44f + p.Id) * 4.5f);
                        ci.DrawLine(chainTailEnd, chainTailMid, new Color(0.38f, 0.84f, 1f, 0.54f), 4.6f);
                        ci.DrawLine(chainTailMid, pos, new Color(0.56f, 0.94f, 1f, 0.78f), 5.2f);
                        ci.DrawLine(chainTailEnd, chainTailMid, new Color(0.92f, 0.99f, 1f, 0.82f), 1.6f);
                        ci.DrawLine(chainTailMid, pos, Colors.White, 2.0f);
                        VisualCraft.DrawSoftGlow(ci, pos, 24f * ps, new Color(0.45f, 0.88f, 1f, 0.86f));
                        for (int k = 0; k < 3; k++)
                        {
                            float ang = animTime * 14f + k * (MathF.Tau / 3f);
                            ci.DrawLine(pos, pos + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * (11f * ps), new Color(0.92f, 0.99f, 1f, 0.95f), 2.0f);
                        }
                        ci.DrawCircle(pos, 5.2f * ps, Colors.White);
                        break;
                    }
                case ProjectileKind.AcidGlob:
                    {
                        float totalDist = Math.Max(40f, Vec2.Distance(p.StartPos, liveTarget));
                        float doneDist = Vec2.Distance(p.StartPos, p.Position);
                        float frac = Math.Clamp(doneDist / totalDist, 0f, 1f);
                        float peak = totalDist > 120f ? MathF.Min(42f, totalDist * 0.14f) : 0f;
                        float arcH = MathF.Sin(frac * MathF.PI) * peak;
                        Vector2 airPos = pos + new Vector2(0, -arcH);
                        Vector2 perp = new(-d.Y, d.X);
                        if (peak > 4f) VisualCraft.DrawDropShadow(ci, groundPos + new Vector2(0, 5f), 7f, 3.5f, 0.34f);
                        float ps = 0.88f + 0.16f * MathF.Sin(animTime * 16f + p.Id);
                        ci.DrawLine(airPos - d * 20f, airPos, new Color(0.32f, 0.90f, 0.20f, 0.48f), 6.2f);
                        // Bubbling trailing acid droplets oscillating along the wake
                        for (int ad = 1; ad <= 2; ad++)
                        {
                            float wOff = MathF.Sin(animTime * 19f + p.Id + ad * 2.4f) * (3.8f + ad);
                            Vector2 dp = airPos - d * (ad * 10f + 5f) + perp * wOff;
                            ci.DrawCircle(dp, 3.0f - ad * 0.7f, new Color(0.42f, 0.98f, 0.24f, 0.78f - ad * 0.18f));
                        }
                        VisualCraft.DrawSoftGlow(ci, airPos, 22f * ps, new Color(0.38f, 0.96f, 0.24f, 0.78f));
                        ci.DrawCircle(airPos, 6.0f * ps, new Color(0.46f, 1f, 0.28f));
                        ci.DrawCircle(airPos + new Vector2(-1.6f, -1.6f), 2.8f * ps, new Color(0.86f, 1f, 0.68f));
                        break;
                    }
                case ProjectileKind.BioGlaive:
                    {
                        float spin = animTime * 16f + p.Id;
                        ci.DrawLine(pos - d * 26f, pos, new Color(0.46f, 0.98f, 0.32f, 0.44f), 5.2f);
                        VisualCraft.DrawSoftGlow(ci, pos, 22f, new Color(0.68f, 0.28f, 0.96f, 0.74f));
                        // Twin opposing spinning curved crescent bio-blades
                        ci.DrawArc(pos, 10.5f, spin, spin + 2.1f, 8, new Color(0.46f, 1f, 0.34f, 0.96f), 3.2f);
                        ci.DrawArc(pos, 10.5f, spin + MathF.PI, spin + MathF.PI + 2.1f, 8, new Color(0.84f, 0.34f, 1f, 0.92f), 2.8f);
                        ci.DrawArc(pos, 7.2f, spin + 0.4f, spin + 2.2f, 6, new Color(0.86f, 1f, 0.72f, 0.85f), 1.8f);
                        for (int gs = 1; gs <= 2; gs++)
                        {
                            float swayG = MathF.Sin(animTime * 22f + p.Id + gs * 2.3f) * 3.8f;
                            Vector2 perpG = new(-d.Y, d.X);
                            ci.DrawCircle(pos - d * (gs * 11f + 4f) + perpG * swayG, 2.3f - gs * 0.5f, gs == 1 ? new Color(0.52f, 1f, 0.34f, 0.78f) : new Color(0.82f, 0.38f, 1f, 0.68f));
                        }
                        ci.DrawCircle(pos, 3.2f, Colors.White);
                        break;
                    }
                case ProjectileKind.CannonBall:
                    {
                        float totalDist = Math.Max(40f, Vec2.Distance(p.StartPos, liveTarget));
                        float doneDist = Vec2.Distance(p.StartPos, p.Position);
                        float frac = Math.Clamp(doneDist / totalDist, 0f, 1f);
                        float peak = MathF.Min(28f, totalDist * 0.12f);
                        float arcH = MathF.Sin(frac * MathF.PI) * peak;
                        Vector2 airPos = pos + new Vector2(0, -arcH);
                        VisualCraft.DrawDropShadow(ci, groundPos + new Vector2(0, 5f), 8f, 3.8f, 0.36f);
                        // Expanding billowy gunpowder smoke puffs behind fiery wake
                        for (int sm = 1; sm <= 3; sm++)
                        {
                            float sf = sm * 0.33f;
                            Vector2 sp = airPos - d * (12f + sm * 10f) + new Vector2(0f, -sm * 1.6f);
                            ci.DrawCircle(sp, 5.2f + sm * 2.2f, new Color(0.32f, 0.30f, 0.28f, 0.34f * (1f - sf * 0.45f)));
                        }
                        ci.DrawLine(airPos - d * 20f, airPos, new Color(1f, 0.58f, 0.16f, 0.58f), 5.6f);
                        VisualCraft.DrawSoftGlow(ci, airPos, 20f, new Color(1f, 0.48f, 0.10f, 0.65f));
                        ci.DrawCircle(airPos, 6.4f, new Color(0.18f, 0.18f, 0.22f));
                        ci.DrawCircle(airPos + new Vector2(-1.8f, -1.8f), 2.6f, new Color(1f, 0.80f, 0.30f));
                        break;
                    }
                case ProjectileKind.BioPlasma:
                    {
                        float ps = 0.88f + 0.16f * MathF.Sin(animTime * 22f + p.Id);
                        ci.DrawLine(pos - d * 24f, pos, new Color(0.32f, 1f, 0.62f, 0.60f), 5.5f);
                        VisualCraft.DrawSoftGlow(ci, pos, 24f * ps, new Color(0.36f, 1f, 0.56f, 0.82f));
                        for (int bp = 0; bp < 2; bp++)
                        {
                            float ang = animTime * 13f + bp * MathF.PI + p.Id;
                            Vector2 bioPlasmaOrb = pos + new Vector2(MathF.Cos(ang) * 9.5f, MathF.Sin(ang) * 7.5f);
                            ci.DrawCircle(bioPlasmaOrb, 2.6f * ps, bp == 0 ? new Color(0.54f, 1f, 0.42f, 0.92f) : new Color(0.84f, 0.36f, 1f, 0.88f));
                        }
                        ci.DrawCircle(pos, 5.4f * ps, new Color(0.76f, 1f, 0.58f));
                        ci.DrawCircle(pos, 2.6f * ps, Colors.White);
                        break;
                    }
            }
        }

        private void DrawWorldHoverAffordance(CanvasItem ci)
        {
            if (_world == null || _fontBold == null) return;
            Vec2 cw = new(CursorWorldPos.X, CursorWorldPos.Y);
            if (cw.X < 8f || cw.Y < 8f || cw.X > _world.Map.WorldWidth - 8f || cw.Y > _world.Map.WorldHeight - 8f) return;

            bool hasSelectedCombat = SelectedSquadId >= 0;
            bool hasSelectedWorker = false;
            if (SelectedUnitId >= 0)
            {
                var su = _world.GetUnit(SelectedUnitId);
                if (su != null && su.IsAlive && su.Faction == LocalFaction) { if (su.IsWorker) hasSelectedWorker = true; else hasSelectedCombat = true; }
            }
            for (int i = 0; i < SelectedUnitIds.Count && (!hasSelectedCombat || !hasSelectedWorker); i++)
            {
                var su = _world.GetUnit(SelectedUnitIds[i]);
                if (su != null && su.IsAlive && su.Faction == LocalFaction) { if (su.IsWorker) hasSelectedWorker = true; else hasSelectedCombat = true; }
            }

            // 1. Hovered visible Unit
            UnitEntity? hovU = null;
            float bestUd = 30f;
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside) continue;
                if (!RevealAllUnits && u.Faction != LocalFaction)
                {
                    Int2 ut = _world.Map.WorldToTile(u.Position);
                    if (_world.Map.GetFog(ut.X, ut.Y) != FogState.Visible || !_world.IsUnitDetected(u, LocalFaction)) continue;
                }
                float d = Vec2.Distance(cw, u.Position);
                if (d < bestUd) { bestUd = d; hovU = u; }
            }
            if (hovU != null)
            {
                bool hostile = SimulationWorld.AreHostile(LocalFaction, hovU.Faction);
                Color col = hovU.Faction == FactionId.Ally
                    ? new Color(0.28f, 0.94f, 0.68f, 0.88f)
                    : (hovU.Faction == FactionId.Rogue
                        ? new Color(1f, 0.60f, 0.16f, 0.90f)
                        : (hostile
                            ? (ColorblindMode ? new Color(1f, 0.68f, 0.14f, 0.88f) : new Color(1f, 0.36f, 0.30f, 0.88f))
                            : new Color(0.38f, 0.94f, 1f, 0.82f)));
                Vector2 up = new(hovU.Position.X, hovU.Position.Y);
                float hovLift = _unitAnimStates.TryGetValue(hovU.Id, out var huAnim) ? huAnim.FlyLift : (hovU.Spec.IsFlying ? 30f : 0f);
                ci.DrawArc(up, hovU.Spec.Radius + 7f + MathF.Sin(_animTime * 6f) * 1.5f, 0, Mathf.Tau, 24, col, 2.0f);
                string shldTag = (hovU.ShieldHp > 0.5f && hovU.ShieldTimer > 0f) ? $" (+{(int)hovU.ShieldHp} Shld)" : "";
                string tag = hostile && hasSelectedCombat
                    ? $"ATTACK {hovU.DisplayName} ({(int)hovU.Hp}/{(int)hovU.MaxHp}){shldTag}"
                    : $"{hovU.DisplayName} • {(int)hovU.Hp}/{(int)hovU.MaxHp} HP{shldTag}";
                DrawHoverPill(ci, up + new Vector2(0f, -hovLift - hovU.Spec.Radius - 30f), tag, col);
                return;
            }

            // 2. Hovered RelicDrop
            for (int i = 0; i < _world.RelicDrops.Count; i++)
            {
                var rd = _world.RelicDrops[i];
                if (rd.Collected) continue;
                Int2 rt = _world.Map.WorldToTile(rd.Position);
                if (_world.Map.GetFog(rt.X, rt.Y) == FogState.Unexplored && !rd.IsObjectiveRelic) continue;
                if (Vec2.Distance(cw, rd.Position) <= 32f)
                {
                    Vector2 rp = new(rd.Position.X, rd.Position.Y);
                    int sealGuards = 0;
                    bool sealedByGuards = rd.IsObjectiveRelic && _world.IsObjectiveRelicSealed(rd, out sealGuards);
                    Color gc = sealedByGuards
                        ? (ColorblindMode ? new Color(1f, 0.66f, 0.14f, 0.92f) : new Color(1f, 0.38f, 0.26f, 0.92f))
                        : new Color(1f, 0.88f, 0.32f, 0.92f);
                    ci.DrawArc(rp, 22f, 0, Mathf.Tau, 20, gc, 2.2f);
                    string rTag = sealedByGuards
                        ? $"{GameCatalog.GetRelicName(rd.Kind)} • SEALED ({sealGuards} GUARDS)"
                        : $"{GameCatalog.GetRelicName(rd.Kind)} • {GameCatalog.GetRelicBonusSummary(rd.Kind)}";
                    DrawHoverPill(ci, rp + new Vector2(0f, -34f), rTag, gc);
                    return;
                }
            }

            // 3. Hovered Building
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                if (b.Faction != LocalFaction && !IsBuildingFootprintExplored(b)) continue;
                var br = new Rect2(b.TileOrigin.X * WorldMap.TileSize, b.TileOrigin.Y * WorldMap.TileSize, b.WidthTiles * WorldMap.TileSize, b.HeightTiles * WorldMap.TileSize);
                if (br.HasPoint(CursorWorldPos))
                {
                    bool hostile = SimulationWorld.AreHostile(LocalFaction, b.Faction);
                    bool wardShielded = b.ShieldNodeGroupId > 0 && _world.HasAliveWardPylon(b.ShieldNodeGroupId);
                    Color col = wardShielded
                        ? new Color(0.68f, 0.48f, 1f, 0.92f)
                        : (b.IsWardPylon
                            ? new Color(0.36f, 0.94f, 1f, 0.92f)
                            : (b.Faction == FactionId.Ally
                                ? new Color(0.28f, 0.94f, 0.68f, 0.86f)
                                : (hostile
                                    ? (ColorblindMode ? new Color(1f, 0.68f, 0.14f, 0.88f) : new Color(1f, 0.38f, 0.30f, 0.85f))
                                    : new Color(0.42f, 0.92f, 1f, 0.78f))));
                    ci.DrawRect(br.Grow(3f), col, false, 2.0f);
                    string hint = hostile && hasSelectedCombat ? "SIEGE " : (!hostile && hasSelectedWorker && (!b.IsConstructed || b.Hp < b.MaxHp) ? (b.IsConstructed ? "REPAIR " : "BUILD ") : "");
                    if (b.IsWardPylon) hint += "WARD PYLON: ";
                    bool showLiveHp = b.Faction == LocalFaction || IsBuildingFootprintVisible(b);
                    string hpSuffix = showLiveHp ? $" • {(int)b.Hp}/{(int)b.MaxHp}" : "";
                    if (!b.IsConstructed && showLiveHp) hpSuffix += $" • {Mathf.RoundToInt(b.BuildRatio * 100f)}%";
                    else if (b.Faction == LocalFaction && b.IsConstructed)
                    {
                        if (b.ActiveUpgrade != UpgradeKind.None)
                            hpSuffix += $" • {GameCatalog.GetUpgradeShortName(b.ActiveUpgrade, _world.GetFaction(b.Faction).Race)} {Mathf.RoundToInt(b.UpgradeRatio * 100f)}%";
                        else if (b.TrainQueue.Count > 0)
                            hpSuffix += $" • {GameCatalog.GetUnit(b.TrainQueue[0]).Name} {Mathf.RoundToInt(b.KeepTrainRatio * 100f)}% [Q:{b.TrainQueue.Count}]";
                        else if (b.PendingTowerUpgrade != TowerUpgradeMode.None)
                            hpSuffix += $" • {(b.Spec.IsOrganic ? "Mutating" : "Upgrading")} {Mathf.RoundToInt(b.TowerUpgradeRatio * 100f)}%";
                    }
                    if (wardShielded) hpSuffix += " • WARD SHIELDED (Break Pylons)";
                    DrawHoverPill(ci, new Vector2(b.Center.X, br.Position.Y - 14f), $"{hint}{b.Spec.ShortName}{hpSuffix}", col);
                    return;
                }
            }

            // 3b. Hovered ControlBeaconEntity
            for (int i = 0; i < _world.ControlBeacons.Count; i++)
            {
                var cb = _world.ControlBeacons[i];
                Int2 bt = _world.Map.WorldToTile(cb.Position);
                if (_world.Map.GetFog(bt.X, bt.Y) == FogState.Unexplored) continue;
                if (Vec2.Distance(cw, cb.Position) <= 38f)
                {
                    Vector2 bp = new(cb.Position.X, cb.Position.Y);
                    bool hostileOwner = cb.Owner != FactionId.Neutral && SimulationWorld.AreHostile(LocalFaction, cb.Owner);
                    Color bc = cb.Owner == LocalFaction
                        ? new Color(0.32f, 0.94f, 1f, 0.92f)
                        : (hostileOwner
                            ? (ColorblindMode ? new Color(1f, 0.68f, 0.14f, 0.92f) : new Color(1f, 0.36f, 0.30f, 0.92f))
                            : new Color(1f, 0.86f, 0.34f, 0.90f));
                    ci.DrawArc(bp, 28f + MathF.Sin(_animTime * 5f) * 2f, 0, Mathf.Tau, 28, bc, 2.2f);
                    string status = (cb.CaptureProgress > 0.02f && cb.CaptureProgress < 0.99f)
                        ? $"{cb.Label} • CAPTURING {Mathf.RoundToInt(cb.CaptureProgress * 100f)}%"
                        : (cb.Owner == LocalFaction
                            ? $"{cb.Label} • HELD (+8 Ore / +5 Timb / 10s)"
                            : (hostileOwner ? $"{cb.Label} • ENEMY HELD" : $"{cb.Label} • NEUTRAL (Capture for Income)"));
                    DrawHoverPill(ci, bp + new Vector2(0f, -42f), status, bc);
                    return;
                }
            }

            // 3c. Hovered MapShrineEntity
            for (int i = 0; i < _world.Shrines.Count; i++)
            {
                var sh = _world.Shrines[i];
                Int2 st = _world.Map.WorldToTile(sh.Position);
                if (_world.Map.GetFog(st.X, st.Y) == FogState.Unexplored) continue;
                if (Vec2.Distance(cw, sh.Position) <= 40f)
                {
                    Vector2 sp = new(sh.Position.X, sh.Position.Y);
                    (Color sc, string sLabel) = sh.Kind switch
                    {
                        ShrineKind.HealingFountain => (new Color(0.30f, 0.98f, 0.72f, 0.92f), "Healing Fountain • +9 HP/s to Nearby Units"),
                        ShrineKind.MerchantCamp => (new Color(1f, 0.86f, 0.32f, 0.92f), "Wayfarer Merchant • Wares & Mercenaries (Click)"),
                        ShrineKind.ShrineOfFury => (new Color(1f, 0.56f, 0.18f, 0.92f), "Shrine of Fury • +35% DMG, +20% ASpd, +18% Spd, +3 Armor"),
                        _ => (new Color(0.92f, 0.86f, 0.56f, 0.90f), "Ancient Shrine")
                    };
                    ci.DrawArc(sp, 28f + MathF.Sin(_animTime * 4.5f) * 2f, 0, Mathf.Tau, 28, sc, 2.2f);
                    DrawHoverPill(ci, sp + new Vector2(0f, -42f), sLabel, sc);
                    return;
                }
            }

            // 3d. Hovered CreepNodeEntity
            for (int i = 0; i < _world.CreepNodes.Count; i++)
            {
                var cn = _world.CreepNodes[i];
                if (!cn.IsAlive) continue;
                Int2 ct = _world.Map.WorldToTile(cn.Position);
                if (_world.Map.GetFog(ct.X, ct.Y) == FogState.Unexplored) continue;
                if (Vec2.Distance(cw, cn.Position) <= 30f)
                {
                    Vector2 cp = new(cn.Position.X, cn.Position.Y);
                    bool hostile = SimulationWorld.AreHostile(LocalFaction, cn.Faction);
                    Color cc = hostile
                        ? (ColorblindMode ? new Color(1f, 0.68f, 0.14f, 0.90f) : new Color(1f, 0.36f, 0.30f, 0.90f))
                        : new Color(0.72f, 0.38f, 1f, 0.90f);
                    ci.DrawArc(cp, 22f, 0, Mathf.Tau, 24, cc, 2.0f);
                    string cLabel = hostile && hasSelectedCombat
                        ? $"PURGE Bio-Creep Node • {(int)cn.Hp}/{(int)cn.MaxHp}"
                        : $"Bio-Creep Node • {(int)cn.Hp}/{(int)cn.MaxHp}";
                    DrawHoverPill(ci, cp + new Vector2(0f, -32f), cLabel, cc);
                    return;
                }
            }

            // 4. Hovered Resource Tile (Ore / Forest)
            Int2 ht = _world.Map.WorldToTile(cw);
            if (_world.Map.InBounds(ht.X, ht.Y) && _world.Map.GetFog(ht.X, ht.Y) != FogState.Unexplored)
            {
                TileKind tk = _world.Map.GetTile(ht.X, ht.Y);
                int amt = _world.Map.GetResource(ht.X, ht.Y);
                if ((tk == TileKind.OreVein || tk == TileKind.Forest) && amt > 0)
                {
                    bool isOre = tk == TileKind.OreVein;
                    Color rc = isOre ? new Color(1f, 0.84f, 0.26f, 0.86f) : new Color(0.38f, 0.94f, 0.48f, 0.84f);
                    var tr = new Rect2(ht.X * WorldMap.TileSize + 2f, ht.Y * WorldMap.TileSize + 2f, WorldMap.TileSize - 4f, WorldMap.TileSize - 4f);
                    ci.DrawRect(tr, rc, false, 2.0f);
                    string verb = hasSelectedWorker ? (isOre ? "MINE ORE" : "CHOP TIMBER") : (isOre ? "Ore Vein" : "Forest");
                    DrawHoverPill(ci, new Vector2(tr.GetCenter().X, tr.Position.Y - 12f), $"{verb} • {amt}", rc);
                }
            }
        }

        private void DrawHoverPill(CanvasItem ci, Vector2 center, string text, Color accent)
        {
            if (_fontBold == null) return;
            float tw = _fontBold.GetStringSize(text, HorizontalAlignment.Left, -1, 11).X;
            float pw = MathF.Max(82f, tw + 18f);
            Rect2 pill = new(center.X - pw * 0.5f, center.Y - 14f, pw, 19f);
            ci.DrawRect(pill, new Color(0.05f, 0.06f, 0.10f, 0.90f));
            ci.DrawLine(new Vector2(pill.Position.X + 2f, pill.Position.Y + 1f), new Vector2(pill.End.X - 2f, pill.Position.Y + 1f), new Color(accent.R, accent.G, accent.B, 0.32f), 1.0f);
            ci.DrawRect(pill, new Color(accent.R, accent.G, accent.B, 0.78f), false, 1.2f);
            ci.DrawString(_fontBold, new Vector2(pill.Position.X + 9f, pill.Position.Y + 13.5f), text, HorizontalAlignment.Left, -1, 11, new Color(0.98f, 0.96f, 0.90f));
        }

        private void DrawBuildingGhost(CanvasItem ci, BuildingType type)
        {
            if (_world == null) return;
            BuildingSpec spec = GameCatalog.GetBuilding(type);
            Int2 origin = _world.Map.WorldToTile(new Vec2(CursorWorldPos.X, CursorWorldPos.Y));
            origin = new Int2(origin.X - spec.WidthTiles / 2, origin.Y - spec.HeightTiles / 2);
            bool valid = _world.CheckPlaceBuilding(LocalFaction, type, origin, out string invalidReason);

            Rect2 rect = new(
                origin.X * WorldMap.TileSize,
                origin.Y * WorldMap.TileSize,
                spec.WidthTiles * WorldMap.TileSize,
                spec.HeightTiles * WorldMap.TileSize
            );
            float pulse = 0.55f + 0.16f * MathF.Sin(_animTime * 6f);
            Color tint = ColorblindMode
                ? (valid ? new Color(0.18f, 0.92f, 1.0f, pulse) : new Color(1.0f, 0.56f, 0.12f, pulse))
                : (valid ? new Color(0.48f, 1f, 0.62f, pulse) : new Color(1f, 0.38f, 0.34f, pulse));
            ci.DrawRect(rect, new Color(tint.R, tint.G, tint.B, 0.24f));
            ci.DrawRect(rect, tint, false, 3f);
            if (!valid && ColorblindMode)
            {
                ci.DrawLine(rect.Position, rect.End, tint, 2.5f);
                ci.DrawLine(new Vector2(rect.End.X, rect.Position.Y), new Vector2(rect.Position.X, rect.End.Y), tint, 2.5f);
            }

            // Per-tile buildability cells (green/cyan = clear, amber = 1-tile Ore buffer, crimson = blocked)
            Color okCell = ColorblindMode ? new Color(0.18f, 0.90f, 1.0f, 0.24f) : new Color(0.36f, 0.96f, 0.52f, 0.24f);
            Color oreBufCell = new(1.0f, 0.76f, 0.18f, 0.38f);
            Color badCell = ColorblindMode ? new Color(1.0f, 0.52f, 0.12f, 0.44f) : new Color(1.0f, 0.26f, 0.24f, 0.44f);
            bool anyTileFailure = false;
            for (int ty = 0; ty < spec.HeightTiles && !anyTileFailure; ty++)
                for (int tx = 0; tx < spec.WidthTiles; tx++)
                {
                    int wx = origin.X + tx, wy = origin.Y + ty;
                    bool tOk = _world.Map.InBounds(wx, wy)
                        && _world.Map.BuildingOccupancy[_world.Map.Index(wx, wy)] < 0
                        && _world.Map.GetTile(wx, wy) is TileKind.Grass or TileKind.Dirt;
                    if (!tOk) { anyTileFailure = true; break; }
                    for (int oy = -1; oy <= 1 && !anyTileFailure; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                            if (_world.Map.InBounds(wx + ox, wy + oy) && _world.Map.GetTile(wx + ox, wy + oy) == TileKind.OreVein)
                            { anyTileFailure = true; break; }
                }
            bool globalFail = !valid && !anyTileFailure;
            for (int ty = 0; ty < spec.HeightTiles; ty++)
            {
                for (int tx = 0; tx < spec.WidthTiles; tx++)
                {
                    int wx = origin.X + tx, wy = origin.Y + ty;
                    bool tileOk = _world.Map.InBounds(wx, wy)
                        && _world.Map.BuildingOccupancy[_world.Map.Index(wx, wy)] < 0
                        && _world.Map.GetTile(wx, wy) is TileKind.Grass or TileKind.Dirt;
                    bool nearOre = false;
                    if (tileOk)
                    {
                        for (int oy = -1; oy <= 1 && !nearOre; oy++)
                            for (int ox = -1; ox <= 1; ox++)
                                if (_world.Map.InBounds(wx + ox, wy + oy) && _world.Map.GetTile(wx + ox, wy + oy) == TileKind.OreVein)
                                { nearOre = true; break; }
                    }
                    var cellR = new Rect2(wx * WorldMap.TileSize + 1f, wy * WorldMap.TileSize + 1f, WorldMap.TileSize - 2f, WorldMap.TileSize - 2f);
                    ci.DrawRect(cellR, !tileOk ? badCell : (nearOre ? oreBufCell : (globalFail ? badCell : okCell)));
                }
            }
            if (!valid && !string.IsNullOrEmpty(invalidReason))
                DrawHoverPill(ci, new Vector2(rect.GetCenter().X, rect.End.Y + 18f), invalidReason, ColorblindMode ? new Color(1f, 0.64f, 0.14f) : new Color(1f, 0.44f, 0.34f));
            // Tile footprint grid lines
            for (int x = 1; x < spec.WidthTiles; x++)
                ci.DrawLine(new Vector2(rect.Position.X + x * WorldMap.TileSize, rect.Position.Y), new Vector2(rect.Position.X + x * WorldMap.TileSize, rect.End.Y), new Color(tint.R, tint.G, tint.B, 0.40f), 1.5f);
            for (int y = 1; y < spec.HeightTiles; y++)
                ci.DrawLine(new Vector2(rect.Position.X, rect.Position.Y + y * WorldMap.TileSize), new Vector2(rect.End.X, rect.Position.Y + y * WorldMap.TileSize), new Color(tint.R, tint.G, tint.B, 0.40f), 1.5f);
            float ghostCornerArm = 13f + MathF.Sin(_animTime * 6.0f) * 2.0f;
            Color brkCol = valid
                ? (ColorblindMode ? new Color(0.28f, 0.94f, 1.0f, 0.92f) : new Color(0.46f, 1.0f, 0.56f, 0.92f))
                : (ColorblindMode ? new Color(1.0f, 0.68f, 0.14f, 0.95f) : new Color(1.0f, 0.34f, 0.28f, 0.95f));
            ci.DrawLine(rect.Position, rect.Position + new Vector2(ghostCornerArm, 0), brkCol, 3.0f);
            ci.DrawLine(rect.Position, rect.Position + new Vector2(0, ghostCornerArm), brkCol, 3.0f);
            ci.DrawLine(new Vector2(rect.End.X, rect.Position.Y), new Vector2(rect.End.X - ghostCornerArm, rect.Position.Y), brkCol, 3.0f);
            ci.DrawLine(new Vector2(rect.End.X, rect.Position.Y), new Vector2(rect.End.X, rect.Position.Y + ghostCornerArm), brkCol, 3.0f);
            ci.DrawLine(new Vector2(rect.Position.X, rect.End.Y), new Vector2(rect.Position.X + ghostCornerArm, rect.End.Y), brkCol, 3.0f);
            ci.DrawLine(new Vector2(rect.Position.X, rect.End.Y), new Vector2(rect.Position.X, rect.End.Y - ghostCornerArm), brkCol, 3.0f);
            ci.DrawLine(rect.End, rect.End - new Vector2(ghostCornerArm, 0), brkCol, 3.0f);
            ci.DrawLine(rect.End, rect.End - new Vector2(0, ghostCornerArm), brkCol, 3.0f);
            // Xeno organic Bio-Creep radius preview (matches exact sim radius: 225px Overhive / 145px organic)
            if (spec.IsOrganic)
            {
                float creepR = type == BuildingType.Overhive ? 225f : 145f;
                DrawOrganicCreepPerimeter(ci, rect.GetCenter(), creepR, _animTime * 1.4f, new Color(0.66f, 0.28f, 0.96f, 0.46f), 2.2f);
            }

            // Actual hand-painted building sprite ghost preview
            Texture2D? tex = SpriteVault.ForBuilding(type);
            if (tex != null)
            {
                float targetW = type switch { BuildingType.Keep or BuildingType.Overhive => 200f, BuildingType.AltarOfLords => 194f, BuildingType.DragonRoost or BuildingType.AbyssalDen => 196f, BuildingType.ChitinFoundry => 182f, BuildingType.SynapseSpire => 162f, BuildingType.MyceliumExtractor => 136f, BuildingType.SiegeWorkshop => 186f, BuildingType.Barracks or BuildingType.SpawningPool or BuildingType.SporeNest => 180f, BuildingType.Stables => 180f, BuildingType.ArcheryRange => 176f, BuildingType.ArcaneSanctum => 176f, BuildingType.Blacksmith or BuildingType.EvoChamber or BuildingType.SporeCannon => 142f, BuildingType.BioSpire => 170f, _ => 132f };
                float bob = MathF.Sin(_animTime * 4.5f) * 3f;
                Vector2 center = rect.GetCenter() + new Vector2(0, -10f + bob);
                float h = targetW * (tex.GetHeight() / (float)Math.Max(1, tex.GetWidth()));
                ci.DrawTextureRect(tex, new Rect2(center - new Vector2(targetW * 0.5f, h * 0.5f), new Vector2(targetW, h)), false, tint);
            }

            // Faction-accurate defensive tower attack range preview with cardinal ticks & pill
            if (spec.AttackRange > 0f)
            {
                Vector2 gCenter = rect.GetCenter();
                Color tRingCol = type == BuildingType.SpineCrawler ? new Color(0.46f, 0.94f, 0.34f)
                    : (type == BuildingType.SporeCannon ? new Color(0.54f, 0.96f, 0.72f) : new Color(1.0f, 0.86f, 0.36f));
                ci.DrawCircle(gCenter, spec.AttackRange, new Color(tRingCol.R, tRingCol.G, tRingCol.B, 0.06f));
                ci.DrawArc(gCenter, spec.AttackRange, 0f, Mathf.Tau, 56, new Color(tRingCol.R, tRingCol.G, tRingCol.B, 0.56f), 2.2f);
                for (int tt = 0; tt < 4; tt++)
                {
                    float tang = tt * MathF.PI * 0.5f;
                    Vector2 tDir = new(MathF.Cos(tang), MathF.Sin(tang));
                    Vector2 tickPt = gCenter + tDir * spec.AttackRange;
                    ci.DrawLine(tickPt - tDir * 9f, tickPt + tDir * 4f, new Color(tRingCol.R, tRingCol.G, tRingCol.B, 0.88f), 2.0f);
                }
                if (_fontBold != null)
                    DrawWorldLabelPill(ci, gCenter + new Vector2(0f, -spec.AttackRange - 12f), $"RNG {(int)spec.AttackRange}", new Color(tRingCol.R, tRingCol.G, tRingCol.B, 0.96f), 10);
            }

            // Resource DROP-OFF proximity link guide for Keep / Overhive / LumberMill
            if (valid && type is BuildingType.Keep or BuildingType.Overhive or BuildingType.LumberMill)
            {
                bool seeksOre = type is BuildingType.Keep or BuildingType.Overhive;
                Int2? nearOreTile = null;
                Int2? nearWoodTile = null;
                float bestOreD = 999f, bestWoodD = 999f;
                int midX = origin.X + spec.WidthTiles / 2;
                int midY = origin.Y + spec.HeightTiles / 2;
                for (int dy = -5; dy <= spec.HeightTiles + 4; dy++)
                {
                    for (int dx = -5; dx <= spec.WidthTiles + 4; dx++)
                    {
                        int tx = origin.X + dx, ty = origin.Y + dy;
                        if (!_world.Map.InBounds(tx, ty) || _world.Map.GetResource(tx, ty) <= 0) continue;
                        TileKind tk = _world.Map.GetTile(tx, ty);
                        float d = MathF.Sqrt((tx - midX) * (tx - midX) + (ty - midY) * (ty - midY));
                        if (d > 5.5f) continue;
                        if (seeksOre && tk == TileKind.OreVein && d < bestOreD) { bestOreD = d; nearOreTile = new Int2(tx, ty); }
                        else if (tk == TileKind.Forest && d < bestWoodD) { bestWoodD = d; nearWoodTile = new Int2(tx, ty); }
                    }
                }
                Vector2 gCenter = rect.GetCenter();
                if (nearOreTile.HasValue)
                {
                    Vector2 orePt = new((nearOreTile.Value.X + 0.5f) * WorldMap.TileSize, (nearOreTile.Value.Y + 0.5f) * WorldMap.TileSize);
                    Vector2 dVec = orePt - gCenter;
                    float len = dVec.Length();
                    if (len > 14f)
                    {
                        Vector2 dir = dVec / len;
                        Color dc = new(1.0f, 0.84f, 0.24f, 0.86f);
                        for (float sd = 12f; sd < len - 6f; sd += 14f)
                            ci.DrawLine(gCenter + dir * sd, gCenter + dir * MathF.Min(sd + 7f, len - 6f), dc, 2.0f);
                        if (_fontBold != null)
                            DrawWorldLabelPill(ci, orePt + new Vector2(0f, -14f), "DROP-OFF", dc, 9);
                    }
                }
                if (nearWoodTile.HasValue)
                {
                    Vector2 woodPt = new((nearWoodTile.Value.X + 0.5f) * WorldMap.TileSize, (nearWoodTile.Value.Y + 0.5f) * WorldMap.TileSize);
                    Vector2 dVec = woodPt - gCenter;
                    float len = dVec.Length();
                    if (len > 14f)
                    {
                        Vector2 dir = dVec / len;
                        Color dc = new(0.38f, 0.94f, 0.48f, 0.86f);
                        for (float sd = 12f; sd < len - 6f; sd += 14f)
                            ci.DrawLine(gCenter + dir * sd, gCenter + dir * MathF.Min(sd + 7f, len - 6f), dc, 2.0f);
                        if (_fontBold != null && !nearOreTile.HasValue)
                            DrawWorldLabelPill(ci, woodPt + new Vector2(0f, -14f), "DROP-OFF", dc, 9);
                    }
                }
            }
        }
    }
}
