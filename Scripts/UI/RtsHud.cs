using System;
using System.Collections.Generic;
using ForsakenLords.Core;
using Godot;

namespace ForsakenLords.UI
{
    /// <summary>
    /// Interactive touch + mouse minimap control showing terrain, fog, buildings, units, and camera box.
    /// Handles both InputEventScreenTouch/Drag and InputEventMouseButton/Motion because
    /// pointing/emulate_mouse_from_touch is disabled for crisp multi-touch separation.
    /// </summary>
    public partial class MinimapControl : Control
    {
        public event Action<Vector2>? OnJumpWorld;

        private SimulationWorld? _world;
        private Camera2D? _camera;
        private bool _dragging;

        public void Bind(SimulationWorld world, Camera2D camera)
        {
            _world = world;
            _camera = camera;
        }

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            CustomMinimumSize = new Vector2(192, 132);
        }

        public override void _Process(double delta) => QueueRedraw();

        public override void _GuiInput(InputEvent @event)
        {
            if (_world == null) return;
            if (@event is InputEventScreenTouch st)
            {
                _dragging = st.Pressed;
                if (st.Pressed) EmitJump(st.Position);
                AcceptEvent();
            }
            else if (@event is InputEventScreenDrag sd && _dragging)
            {
                EmitJump(sd.Position);
                AcceptEvent();
            }
            else if (@event is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
            {
                _dragging = mb.Pressed;
                if (mb.Pressed) EmitJump(mb.Position);
                AcceptEvent();
            }
            else if (@event is InputEventMouseMotion mm && _dragging)
            {
                EmitJump(mm.Position);
                AcceptEvent();
            }
        }

        private void EmitJump(Vector2 localPos)
        {
            if (_world == null || Size.X <= 1f || Size.Y <= 1f) return;
            float nx = Math.Clamp(localPos.X / Size.X, 0f, 1f);
            float ny = Math.Clamp(localPos.Y / Size.Y, 0f, 1f);
            OnJumpWorld?.Invoke(new Vector2(nx * _world.Map.WorldWidth, ny * _world.Map.WorldHeight));
        }

        public override void _Draw()
        {
            DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.05f, 0.06f, 0.09f, 0.94f));
            if (_world == null) return;

            var map = _world.Map;
            float sx = Size.X / map.Width;
            float sy = Size.Y / map.Height;

            for (int ty = 0; ty < map.Height; ty++)
            {
                for (int tx = 0; tx < map.Width; tx++)
                {
                    FogState fog = map.GetFog(tx, ty);
                    if (fog == FogState.Unexplored) continue;

                    TileKind k = map.GetTile(tx, ty);
                    Color col = k switch
                    {
                        TileKind.Grass => new Color(0.18f, 0.30f, 0.16f),
                        TileKind.Dirt => new Color(0.36f, 0.28f, 0.19f),
                        TileKind.Forest => new Color(0.10f, 0.22f, 0.10f),
                        TileKind.OreVein => new Color(0.86f, 0.68f, 0.24f),
                        TileKind.Water => new Color(0.14f, 0.34f, 0.56f),
                        TileKind.Stone => new Color(0.20f, 0.21f, 0.25f),
                        _ => new Color(0.18f, 0.30f, 0.16f)
                    };
                    if (fog == FogState.Explored) col = col.Darkened(0.45f);
                    DrawRect(new Rect2(tx * sx, ty * sy, sx + 0.5f, sy + 0.5f), col);
                }
            }

            // Buildings
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                if (b.Faction != FactionId.Player && map.GetFog(b.TileOrigin.X + 1, b.TileOrigin.Y + 1) == FogState.Unexplored)
                    continue;
                Color c = b.Faction == FactionId.Player ? new Color(0.32f, 0.72f, 1f) : new Color(0.95f, 0.30f, 0.28f);
                DrawRect(new Rect2(b.TileOrigin.X * sx, b.TileOrigin.Y * sy, Math.Max(3f, b.WidthTiles * sx), Math.Max(3f, b.HeightTiles * sy)), c);
            }

            // Units
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside) continue;
                Int2 t = map.WorldToTile(u.Position);
                if (u.Faction != FactionId.Player && map.GetFog(t.X, t.Y) != FogState.Visible) continue;
                Color c = u.Faction == FactionId.Player
                    ? (u.IsLieutenant ? new Color(1f, 0.88f, 0.32f) : new Color(0.55f, 0.88f, 1f))
                    : (u.Faction == FactionId.Enemy ? new Color(1f, 0.34f, 0.30f) : new Color(0.90f, 0.66f, 0.30f));
                DrawCircle(new Vector2(t.X * sx, t.Y * sy), u.IsLieutenant ? 3.2f : 1.9f, c);
            }

            // Camera viewport rectangle
            if (_camera != null)
            {
                Vector2 vpWorld = GetViewport().GetVisibleRect().Size / _camera.Zoom;
                Vector2 topLeft = _camera.Position - vpWorld * 0.5f;
                float rx = topLeft.X / map.WorldWidth * Size.X;
                float ry = topLeft.Y / map.WorldHeight * Size.Y;
                float rw = vpWorld.X / map.WorldWidth * Size.X;
                float rh = vpWorld.Y / map.WorldHeight * Size.Y;
                DrawRect(new Rect2(rx, ry, rw, rh), new Color(1f, 0.92f, 0.55f, 0.92f), false, 1.5f);
            }

            DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.76f, 0.62f, 0.32f, 0.9f), false, 2f);
        }
    }

    public partial class RtsHud : CanvasLayer
    {
        private static bool IsWeb => OperatingSystem.IsBrowser() || OS.HasFeature("web");

        public event Action? OnStartMatch;
        public event Action? OnReturnToTitle;
        public event Action? OnReplayIntro;
        public event Action? OnExitGame;
        public event Action? OnTogglePauseMenu;
        public event Action? OnResumeMatch;
        public event Action<float>? OnSetSimSpeed;
        public event Action? OnSnapCamp;
        public event Action<int>? OnSnapSquad;
        public event Action? OnSnapAlert;
        public event Action? OnToggleZones;
        public event Action<BuildingType?>? OnSelectPlaceBuilding;
        public event Action? OnQueuePeasant;
        public event Action? OnToggleAutoTrain;
        public event Action<BuildingType>? OnEvolveByBuildingType;
        public event Action<WorkerDuty, int>? OnAdjustDuty;
        public event Action<int, SquadOrderType>? OnBeginSquadOrder;
        public event Action<int>? OnRecruitSquad;
        public event Action<int>? OnToggleAutoRecruit;
        public event Action<int>? OnPromoteUnit;
        public event Action<int>? OnJoinNearestSquad;
        public event Action<Vector2>? OnMinimapJump;
        public event Action? OnCancelModes;

        private Font? _fontTitle;
        private Font? _fontBold;
        private Font? _fontSemi;
        private Texture2D? _studioLogo;

        private Control _root = null!;
        private Control _hudLayer = null!;
        private Control _titleOverlay = null!;
        private Control _pauseModal = null!;
        private Control _endModal = null!;
        private Label _endTitle = null!;
        private Label _endStats = null!;

        private Label _resTimber = null!;
        private Label _resOre = null!;
        private Label _resPop = null!;
        private Label _timerLabel = null!;
        private Button _alertBtn = null!;
        private Button _zonesBtn = null!;
        private Button _lt1Btn = null!;
        private Button _lt2Btn = null!;
        private MinimapControl _minimap = null!;

        private Label _modeBanner = null!;
        private Button _modeCancelBtn = null!;

        // Command drawer tabs
        private int _drawerTab; // 0 = Build, 1 = Train, 2 = Duties
        private Control _tabBuild = null!;
        private Control _tabTrain = null!;
        private Control _tabDuties = null!;
        private Button _tabBuildBtn = null!;
        private Button _tabTrainBtn = null!;
        private Button _tabDutiesBtn = null!;

        private Button _autoTrainBtn = null!;
        private Label _queueLabel = null!;
        private Label _timberDutyLbl = null!;
        private Label _oreDutyLbl = null!;
        private Label _buildDutyLbl = null!;

        // Context selection dock
        private PanelContainer _contextPanel = null!;
        private Label _contextTitle = null!;
        private Label _contextSub = null!;
        private HBoxContainer _contextActions = null!;

        private readonly Dictionary<float, Button> _speedBtns = new();

        private SimulationWorld? _world;
        private int _selectedUnitId = -1;
        private int _selectedBuildingId = -1;
        private int _selectedSquadId = -1;
        private string _lastContextKey = "";

        public override void _Ready()
        {
            Layer = 10;
            _fontTitle = GD.Load<Font>("res://Assets/Fonts/Cinzel-Variable.ttf") ?? ThemeDB.FallbackFont;
            _fontBold = GD.Load<Font>("res://Assets/Fonts/Rajdhani-Bold.ttf") ?? ThemeDB.FallbackFont;
            _fontSemi = GD.Load<Font>("res://Assets/Fonts/Rajdhani-SemiBold.ttf") ?? ThemeDB.FallbackFont;
            _studioLogo = ResourceLoader.Exists("res://Assets/Sprites/ui/wonky_wolf_logo.png")
                ? GD.Load<Texture2D>("res://Assets/Sprites/ui/wonky_wolf_logo.png")
                : null;

            _root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
            _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            AddChild(_root);

            BuildHudLayer();
            BuildTitleOverlay();
            BuildPauseModal();
            BuildEndModal();

            HideAll();
        }

        public void BindWorld(SimulationWorld world, Camera2D camera)
        {
            _world = world;
            _minimap.Bind(world, camera);
            _lastContextKey = "";
        }

        public void HideAll()
        {
            _titleOverlay.Visible = false;
            _hudLayer.Visible = false;
            _pauseModal.Visible = false;
            _endModal.Visible = false;
        }

        public void ShowTitleScreen()
        {
            _titleOverlay.Visible = true;
            _hudLayer.Visible = false;
            _pauseModal.Visible = false;
            _endModal.Visible = false;
        }

        public void ShowGameplayHud()
        {
            _titleOverlay.Visible = false;
            _hudLayer.Visible = true;
            _pauseModal.Visible = false;
            _endModal.Visible = false;
        }

        public void SetPauseMenuVisible(bool visible)
        {
            _pauseModal.Visible = visible;
        }

        public void ShowEndModal(MatchStatus status, float elapsedSeconds)
        {
            _pauseModal.Visible = false;
            _endModal.Visible = true;
            bool won = status == MatchStatus.Victory;
            _endTitle.Text = won ? "VICTORY" : "DEFEAT";
            _endTitle.AddThemeColorOverride("font_color", won ? new Color(1f, 0.86f, 0.36f) : new Color(0.95f, 0.34f, 0.30f));
            int mins = (int)(elapsedSeconds / 60f);
            int secs = (int)(elapsedSeconds % 60f);
            _endStats.Text = won
                ? $"The enemy Keep has fallen in {mins:00}:{secs:00}."
                : $"Your Keep fell after {mins:00}:{secs:00}.";
        }

        public void SetModeBanner(string? text)
        {
            bool show = !string.IsNullOrEmpty(text);
            _modeBanner.GetParent<Control>().GetParent<Control>().Visible = show;
            if (show) _modeBanner.Text = text!;
        }

        public void UpdateSelection(int unitId, int buildingId, int squadId)
        {
            _selectedUnitId = unitId;
            _selectedBuildingId = buildingId;
            _selectedSquadId = squadId;
            RefreshContextDock(force: true);
        }

        public void Refresh(float simSpeed, bool showZones)
        {
            if (_world == null) return;
            var p = _world.Player;

            _resTimber.Text = $"T {p.Timber}";
            _resOre.Text = $"O {p.Ore}";
            _resPop.Text = $"POP {p.PopUsed}/{p.PopCap}";

            int mins = (int)(_world.ElapsedTime / 60f);
            int secs = (int)(_world.ElapsedTime % 60f);
            _timerLabel.Text = $"{mins:00}:{secs:00}";

            _alertBtn.Visible = _world.AlertTimer > 0.1f;
            _zonesBtn.Text = showZones ? "ZONES ON" : "ZONES OFF";

            foreach (var kv in _speedBtns)
                kv.Value.Modulate = Math.Abs(kv.Key - simSpeed) < 0.05f ? new Color(1f, 0.90f, 0.45f) : Colors.White;

            var squads = _world.GetFactionSquads(FactionId.Player);
            _lt1Btn.Visible = squads.Count >= 1;
            _lt2Btn.Visible = squads.Count >= 2;
            if (squads.Count >= 1) _lt1Btn.Text = "LT 1";
            if (squads.Count >= 2) _lt2Btn.Text = "LT 2";

            // Train tab status
            var keep = _world.GetKeep(FactionId.Player);
            if (keep != null)
            {
                _autoTrainBtn.Text = keep.AutoTrainPeasants ? "AUTO: ON" : "AUTO: OFF";
                _autoTrainBtn.Modulate = keep.AutoTrainPeasants ? new Color(0.55f, 1f, 0.62f) : Colors.White;
                _queueLabel.Text = keep.TrainQueue.Count > 0
                    ? $"Queue: {keep.TrainQueue.Count}/{GameCatalog.MaxKeepQueue} ({keep.CurrentTrainTimer:F1}s)"
                    : "Queue: Empty";
            }

            // Duties tab counts
            _timberDutyLbl.Text = $"{_world.CountWorkersByDuty(FactionId.Player, WorkerDuty.GatherTimber)}/{p.DesiredTimberWorkers}";
            _oreDutyLbl.Text = $"{_world.CountWorkersByDuty(FactionId.Player, WorkerDuty.MineOre)}/{p.DesiredOreWorkers}";
            _buildDutyLbl.Text = $"{_world.CountWorkersByDuty(FactionId.Player, WorkerDuty.BuildAndRepair)}/{p.DesiredBuilderWorkers}";

            RefreshContextDock(force: false);
        }

        private void RefreshContextDock(bool force)
        {
            if (_world == null) return;

            string key = $"u{_selectedUnitId}_b{_selectedBuildingId}_s{_selectedSquadId}";
            if (_selectedSquadId >= 0)
            {
                var sq = _world.GetSquad(_selectedSquadId);
                if (sq == null) { _selectedSquadId = -1; }
                else
                {
                    key += $"_{sq.Order}_{sq.MemberIds.Count}_{sq.AutoRecruit}_{sq.IsRetreating}";
                    if (!force && key == _lastContextKey) return;
                    _lastContextKey = key;

                    _contextPanel.Visible = true;
                    _contextTitle.Text = sq.Name.ToUpperInvariant();
                    string status = sq.IsRetreating ? "RETREATING" : sq.Order.ToString().ToUpperInvariant();
                    _contextSub.Text = $"{sq.MemberIds.Count + 1}/{GameCatalog.MaxSquadMembers + 1} troops  •  {status}";
                    ClearActions();
                    AddActionBtn("GUARD", new Color(0.32f, 0.64f, 0.92f), () => OnBeginSquadOrder?.Invoke(sq.Id, SquadOrderType.GuardCamp));
                    AddActionBtn("HOLD", new Color(0.26f, 0.72f, 0.88f), () => OnBeginSquadOrder?.Invoke(sq.Id, SquadOrderType.HoldZone));
                    AddActionBtn("HUNT", new Color(0.92f, 0.64f, 0.22f), () => OnBeginSquadOrder?.Invoke(sq.Id, SquadOrderType.HuntArea));
                    AddActionBtn("ATTACK", new Color(0.88f, 0.30f, 0.26f), () => OnBeginSquadOrder?.Invoke(sq.Id, SquadOrderType.AttackTarget));
                    AddActionBtn("+RECRUIT", new Color(0.38f, 0.68f, 0.38f), () => OnRecruitSquad?.Invoke(sq.Id));
                    AddActionBtn(sq.AutoRecruit ? "AUTO ✓" : "AUTO ✕", sq.AutoRecruit ? new Color(0.34f, 0.74f, 0.48f) : new Color(0.42f, 0.42f, 0.48f),
                        () => OnToggleAutoRecruit?.Invoke(sq.Id));
                    return;
                }
            }

            if (_selectedUnitId >= 0)
            {
                var u = _world.GetUnit(_selectedUnitId);
                if (u != null && u.IsAlive)
                {
                    key += $"_{u.Type}_{u.Rank}_{(int)u.Hp}";
                    if (!force && key == _lastContextKey) return;
                    _lastContextKey = key;

                    _contextPanel.Visible = true;
                    _contextTitle.Text = u.DisplayName.ToUpperInvariant();
                    _contextSub.Text = $"HP {(int)u.Hp}/{(int)u.MaxHp}  •  DMG {(int)u.AttackDamage}  •  {u.State}";
                    ClearActions();
                    if (u.Faction == FactionId.Player && u.IsCombatUnit && !u.IsLieutenant)
                    {
                        AddActionBtn($"PROMOTE LT ({GameCatalog.LieutenantPromoteCostOre}O)", new Color(0.88f, 0.72f, 0.26f),
                            () => OnPromoteUnit?.Invoke(u.Id));
                        AddActionBtn("JOIN SQUAD", new Color(0.32f, 0.64f, 0.92f),
                            () => OnJoinNearestSquad?.Invoke(u.Id));
                    }
                    return;
                }
            }

            if (_selectedBuildingId >= 0)
            {
                var b = _world.GetBuilding(_selectedBuildingId);
                if (b != null && b.IsAlive)
                {
                    key += $"_{b.IsConstructed}_{b.TrainQueue.Count}_{b.AutoTrainPeasants}_{b.ActiveTraineeIds.Count}";
                    if (!force && key == _lastContextKey) return;
                    _lastContextKey = key;

                    _contextPanel.Visible = true;
                    _contextTitle.Text = b.Spec.Name.ToUpperInvariant();
                    _contextSub.Text = b.IsConstructed
                        ? $"HP {(int)b.Hp}/{(int)b.MaxHp}"
                        : $"Building {(int)(b.BuildRatio * 100)}%";
                    ClearActions();

                    if (b.Faction == FactionId.Player && b.IsConstructed)
                    {
                        if (b.Type == BuildingType.Keep)
                        {
                            AddActionBtn($"TRAIN PEASANT ({GameCatalog.Peasant.TrainCostOre}O)", new Color(0.36f, 0.68f, 0.38f),
                                () => OnQueuePeasant?.Invoke());
                            AddActionBtn(b.AutoTrainPeasants ? "AUTO-TRAIN: ON" : "AUTO-TRAIN: OFF",
                                b.AutoTrainPeasants ? new Color(0.30f, 0.76f, 0.48f) : new Color(0.45f, 0.46f, 0.52f),
                                () => OnToggleAutoTrain?.Invoke());
                        }
                        else if (b.Spec.EvolvesTo.HasValue)
                        {
                            var target = GameCatalog.GetUnit(b.Spec.EvolvesTo.Value);
                            AddActionBtn($"EVOLVE → {target.Name.ToUpperInvariant()} ({target.TrainCostTimber}T/{target.TrainCostOre}O)",
                                new Color(0.84f, 0.64f, 0.24f), () => OnEvolveByBuildingType?.Invoke(b.Type));
                        }
                    }
                    return;
                }
            }

            _lastContextKey = key;
            _contextPanel.Visible = false;
        }

        private void ClearActions()
        {
            foreach (Node child in _contextActions.GetChildren())
                child.QueueFree();
        }

        private void AddActionBtn(string text, Color tint, Action onPress)
        {
            var btn = MakeButton(text, tint, 50, 14);
            btn.Pressed += onPress;
            _contextActions.AddChild(btn);
        }

        private void BuildHudLayer()
        {
            _hudLayer = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
            _hudLayer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _root.AddChild(_hudLayer);

            // Top Resource & Command Time Bar
            var topBar = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop };
            topBar.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.07f, 0.08f, 0.11f, 0.90f), new Color(0.68f, 0.55f, 0.28f)));
            topBar.AnchorLeft = 0; topBar.AnchorRight = 1; topBar.AnchorTop = 0; topBar.AnchorBottom = 0;
            topBar.OffsetLeft = 10; topBar.OffsetRight = -214; topBar.OffsetTop = 8; topBar.OffsetBottom = 58;
            _hudLayer.AddChild(topBar);

            var topRow = new HBoxContainer();
            topRow.AddThemeConstantOverride("separation", 8);
            topBar.AddChild(topRow);

            _resTimber = MakeStatLabel("T 180", new Color(0.55f, 0.92f, 0.48f));
            _resOre = MakeStatLabel("O 200", new Color(1f, 0.84f, 0.34f));
            _resPop = MakeStatLabel("POP 8/11", new Color(0.84f, 0.90f, 1f));
            _timerLabel = MakeStatLabel("00:00", new Color(0.78f, 0.78f, 0.84f));
            topRow.AddChild(_resTimber);
            topRow.AddChild(_resOre);
            topRow.AddChild(_resPop);
            topRow.AddChild(_timerLabel);

            topRow.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });

            // Speed controls (Command Time)
            AddSpeedBtn(topRow, "||", 0f);
            AddSpeedBtn(topRow, "0.35×", 0.35f);
            AddSpeedBtn(topRow, "1×", 1f);
            AddSpeedBtn(topRow, "1.5×", 1.5f);

            // Quick-Snap pills
            var campBtn = MakeButton("CAMP", new Color(0.26f, 0.46f, 0.72f), 40, 13);
            campBtn.Pressed += () => OnSnapCamp?.Invoke();
            topRow.AddChild(campBtn);

            _lt1Btn = MakeButton("LT 1", new Color(0.72f, 0.56f, 0.22f), 40, 13);
            _lt1Btn.Pressed += () => OnSnapSquad?.Invoke(0);
            topRow.AddChild(_lt1Btn);

            _lt2Btn = MakeButton("LT 2", new Color(0.24f, 0.62f, 0.78f), 40, 13);
            _lt2Btn.Pressed += () => OnSnapSquad?.Invoke(1);
            topRow.AddChild(_lt2Btn);

            _zonesBtn = MakeButton("ZONES ON", new Color(0.32f, 0.34f, 0.40f), 40, 12);
            _zonesBtn.Pressed += () => OnToggleZones?.Invoke();
            topRow.AddChild(_zonesBtn);

            _alertBtn = MakeButton("! ALERT", new Color(0.88f, 0.22f, 0.20f), 40, 13);
            _alertBtn.Visible = false;
            _alertBtn.Pressed += () => OnSnapAlert?.Invoke();
            topRow.AddChild(_alertBtn);

            var menuBtn = MakeButton("MENU", new Color(0.42f, 0.28f, 0.28f), 40, 13);
            menuBtn.Pressed += () => OnTogglePauseMenu?.Invoke();
            topRow.AddChild(menuBtn);

            // Top-right Minimap
            _minimap = new MinimapControl();
            _minimap.AnchorLeft = 1; _minimap.AnchorRight = 1; _minimap.AnchorTop = 0; _minimap.AnchorBottom = 0;
            _minimap.OffsetLeft = -202; _minimap.OffsetRight = -10; _minimap.OffsetTop = 8; _minimap.OffsetBottom = 140;
            _minimap.OnJumpWorld += pos => OnMinimapJump?.Invoke(pos);
            _hudLayer.AddChild(_minimap);

            // Placement / Order Mode Prompt Banner
            var bannerPanel = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            bannerPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.14f, 0.11f, 0.05f, 0.94f), new Color(1f, 0.80f, 0.28f)));
            bannerPanel.AnchorLeft = 0.5f; bannerPanel.AnchorRight = 0.5f; bannerPanel.AnchorTop = 0; bannerPanel.AnchorBottom = 0;
            bannerPanel.OffsetLeft = -220; bannerPanel.OffsetRight = 220; bannerPanel.OffsetTop = 68; bannerPanel.OffsetBottom = 114;
            _hudLayer.AddChild(bannerPanel);

            var bannerRow = new HBoxContainer();
            bannerRow.AddThemeConstantOverride("separation", 12);
            bannerPanel.AddChild(bannerRow);
            _modeBanner = MakeStatLabel("Tap map...", new Color(1f, 0.90f, 0.45f));
            _modeBanner.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            bannerRow.AddChild(_modeBanner);
            _modeCancelBtn = MakeButton("CANCEL", new Color(0.75f, 0.24f, 0.24f), 38, 13);
            _modeCancelBtn.Pressed += () => OnCancelModes?.Invoke();
            bannerRow.AddChild(_modeCancelBtn);

            // Bottom-Left Command Drawer (BUILD / TRAIN / DUTIES)
            var drawer = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop };
            drawer.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.07f, 0.08f, 0.11f, 0.92f), new Color(0.68f, 0.55f, 0.28f)));
            drawer.AnchorLeft = 0; drawer.AnchorRight = 0; drawer.AnchorTop = 1; drawer.AnchorBottom = 1;
            drawer.OffsetLeft = 10; drawer.OffsetRight = 456; drawer.OffsetTop = -172; drawer.OffsetBottom = -10;
            _hudLayer.AddChild(drawer);

            var drawerVBox = new VBoxContainer();
            drawerVBox.AddThemeConstantOverride("separation", 6);
            drawer.AddChild(drawerVBox);

            var tabRow = new HBoxContainer();
            tabRow.AddThemeConstantOverride("separation", 6);
            drawerVBox.AddChild(tabRow);
            _tabBuildBtn = MakeButton("BUILD", new Color(0.32f, 0.40f, 0.52f), 40, 14);
            _tabTrainBtn = MakeButton("TRAIN", new Color(0.32f, 0.40f, 0.52f), 40, 14);
            _tabDutiesBtn = MakeButton("DUTIES", new Color(0.32f, 0.40f, 0.52f), 40, 14);
            _tabBuildBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _tabTrainBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _tabDutiesBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _tabBuildBtn.Pressed += () => SwitchDrawerTab(0);
            _tabTrainBtn.Pressed += () => SwitchDrawerTab(1);
            _tabDutiesBtn.Pressed += () => SwitchDrawerTab(2);
            tabRow.AddChild(_tabBuildBtn);
            tabRow.AddChild(_tabTrainBtn);
            tabRow.AddChild(_tabDutiesBtn);

            // Build Tab
            var buildGrid = new GridContainer { Columns = 3 };
            buildGrid.AddThemeConstantOverride("h_separation", 6);
            buildGrid.AddThemeConstantOverride("v_separation", 6);
            foreach (var bt in GameCatalog.BuildableList)
            {
                var spec = GameCatalog.GetBuilding(bt);
                var b = MakeButton($"{spec.ShortName}\n{spec.CostTimber}T {spec.CostOre}O", new Color(0.24f, 0.30f, 0.38f), 50, 13);
                b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                BuildingType captured = bt;
                b.Pressed += () => OnSelectPlaceBuilding?.Invoke(captured);
                buildGrid.AddChild(b);
            }
            _tabBuild = buildGrid;
            drawerVBox.AddChild(_tabBuild);

            // Train Tab (Queued Keep Peasant + Auto-Train + Battle Realms Evolutions)
            var trainVBox = new VBoxContainer();
            trainVBox.AddThemeConstantOverride("separation", 6);
            var keepRow = new HBoxContainer();
            keepRow.AddThemeConstantOverride("separation", 6);
            var peasantBtn = MakeButton($"Peasant ({GameCatalog.Peasant.TrainCostOre}O)", new Color(0.28f, 0.56f, 0.32f), 48, 14);
            peasantBtn.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            peasantBtn.Pressed += () => OnQueuePeasant?.Invoke();
            _autoTrainBtn = MakeButton("AUTO: OFF", new Color(0.36f, 0.38f, 0.44f), 48, 13);
            _autoTrainBtn.Pressed += () => OnToggleAutoTrain?.Invoke();
            _queueLabel = MakeStatLabel("Queue: Empty", new Color(0.9f, 0.88f, 0.80f));
            keepRow.AddChild(peasantBtn);
            keepRow.AddChild(_autoTrainBtn);
            keepRow.AddChild(_queueLabel);
            trainVBox.AddChild(keepRow);

            var evolveRow = new HBoxContainer();
            evolveRow.AddThemeConstantOverride("separation", 6);
            AddEvolveBtn(evolveRow, "→ Footman\n15T 35O", BuildingType.Barracks, new Color(0.32f, 0.46f, 0.68f));
            AddEvolveBtn(evolveRow, "→ Archer\n30T 40O", BuildingType.ArcheryRange, new Color(0.26f, 0.54f, 0.34f));
            AddEvolveBtn(evolveRow, "→ Acolyte\n25T 45O", BuildingType.ArcaneSanctum, new Color(0.46f, 0.32f, 0.68f));
            trainVBox.AddChild(evolveRow);
            _tabTrain = trainVBox;
            drawerVBox.AddChild(_tabTrain);

            // Duties Tab
            var dutyVBox = new VBoxContainer();
            dutyVBox.AddThemeConstantOverride("separation", 5);
            _timberDutyLbl = AddDutyRow(dutyVBox, "Timber", WorkerDuty.GatherTimber, new Color(0.50f, 0.88f, 0.46f));
            _oreDutyLbl = AddDutyRow(dutyVBox, "Ore", WorkerDuty.MineOre, new Color(1f, 0.82f, 0.32f));
            _buildDutyLbl = AddDutyRow(dutyVBox, "Build / Repair", WorkerDuty.BuildAndRepair, new Color(0.68f, 0.78f, 0.94f));
            _tabDuties = dutyVBox;
            drawerVBox.AddChild(_tabDuties);

            SwitchDrawerTab(1);

            // Bottom-Right Context Selection & Squad Order Dock
            _contextPanel = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _contextPanel.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.08f, 0.08f, 0.12f, 0.93f), new Color(0.88f, 0.70f, 0.30f)));
            _contextPanel.AnchorLeft = 0; _contextPanel.AnchorRight = 1; _contextPanel.AnchorTop = 1; _contextPanel.AnchorBottom = 1;
            _contextPanel.OffsetLeft = 468; _contextPanel.OffsetRight = -10; _contextPanel.OffsetTop = -132; _contextPanel.OffsetBottom = -10;
            _hudLayer.AddChild(_contextPanel);

            var ctxVBox = new VBoxContainer();
            ctxVBox.AddThemeConstantOverride("separation", 6);
            _contextPanel.AddChild(ctxVBox);

            var ctxHeader = new HBoxContainer();
            ctxHeader.AddThemeConstantOverride("separation", 12);
            _contextTitle = new Label();
            _contextTitle.AddThemeFontOverride("font", _fontTitle);
            _contextTitle.AddThemeFontSizeOverride("font_size", 18);
            _contextTitle.AddThemeColorOverride("font_color", new Color(1f, 0.88f, 0.44f));
            _contextSub = MakeStatLabel("", new Color(0.82f, 0.84f, 0.88f));
            ctxHeader.AddChild(_contextTitle);
            ctxHeader.AddChild(_contextSub);
            ctxVBox.AddChild(ctxHeader);

            _contextActions = new HBoxContainer();
            _contextActions.AddThemeConstantOverride("separation", 6);
            ctxVBox.AddChild(_contextActions);
        }

        private void AddSpeedBtn(HBoxContainer row, string label, float speed)
        {
            var b = MakeButton(label, new Color(0.22f, 0.24f, 0.30f), 40, 13);
            b.Pressed += () => OnSetSimSpeed?.Invoke(speed);
            _speedBtns[speed] = b;
            row.AddChild(b);
        }

        private void AddEvolveBtn(HBoxContainer row, string label, BuildingType bt, Color col)
        {
            var b = MakeButton(label, col, 48, 13);
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            b.Pressed += () => OnEvolveByBuildingType?.Invoke(bt);
            row.AddChild(b);
        }

        private Label AddDutyRow(VBoxContainer box, string title, WorkerDuty duty, Color tint)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 8);
            var lbl = MakeStatLabel(title, tint);
            lbl.CustomMinimumSize = new Vector2(130, 0);
            var minus = MakeButton("−", new Color(0.38f, 0.26f, 0.26f), 32, 18);
            minus.CustomMinimumSize = new Vector2(54, 32);
            minus.Pressed += () => OnAdjustDuty?.Invoke(duty, -1);
            var val = MakeStatLabel("0/0", Colors.White);
            val.CustomMinimumSize = new Vector2(60, 0);
            val.HorizontalAlignment = HorizontalAlignment.Center;
            var plus = MakeButton("+", new Color(0.26f, 0.44f, 0.30f), 32, 18);
            plus.CustomMinimumSize = new Vector2(54, 32);
            plus.Pressed += () => OnAdjustDuty?.Invoke(duty, 1);

            row.AddChild(lbl);
            row.AddChild(minus);
            row.AddChild(val);
            row.AddChild(plus);
            box.AddChild(row);
            return val;
        }

        private void SwitchDrawerTab(int tab)
        {
            _drawerTab = tab;
            _tabBuild.Visible = tab == 0;
            _tabTrain.Visible = tab == 1;
            _tabDuties.Visible = tab == 2;
            _tabBuildBtn.Modulate = tab == 0 ? new Color(1f, 0.88f, 0.44f) : Colors.White;
            _tabTrainBtn.Modulate = tab == 1 ? new Color(1f, 0.88f, 0.44f) : Colors.White;
            _tabDutiesBtn.Modulate = tab == 2 ? new Color(1f, 0.88f, 0.44f) : Colors.White;
        }

        private void BuildTitleOverlay()
        {
            _titleOverlay = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop };
            _titleOverlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _titleOverlay.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.04f, 0.045f, 0.068f, 0.96f), new Color(0.55f, 0.42f, 0.18f), 0));
            _root.AddChild(_titleOverlay);

            var center = new CenterContainer();
            _titleOverlay.AddChild(center);

            var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            box.AddThemeConstantOverride("separation", 14);
            center.AddChild(box);

            if (_studioLogo != null)
            {
                var logo = new TextureRect
                {
                    Texture = _studioLogo,
                    CustomMinimumSize = new Vector2(78, 78),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter
                };
                box.AddChild(logo);
            }

            var studioTag = new Label
            {
                Text = "WONKY WOLF GAMES PRESENTS",
                HorizontalAlignment = HorizontalAlignment.Center
            };
            studioTag.AddThemeFontOverride("font", _fontBold);
            studioTag.AddThemeFontSizeOverride("font_size", 15);
            studioTag.AddThemeColorOverride("font_color", new Color(0.52f, 0.88f, 1.0f));
            box.AddChild(studioTag);

            var title = new Label
            {
                Text = "FORSAKEN LORDS",
                HorizontalAlignment = HorizontalAlignment.Center
            };
            title.AddThemeFontOverride("font", _fontTitle);
            title.AddThemeFontSizeOverride("font_size", 58);
            title.AddThemeColorOverride("font_color", new Color(0.96f, 0.82f, 0.40f));
            box.AddChild(title);

            var sub = new Label
            {
                Text = "Command by Intent  •  Autonomous Squads  •  Touch-First RTS",
                HorizontalAlignment = HorizontalAlignment.Center
            };
            sub.AddThemeFontOverride("font", _fontSemi);
            sub.AddThemeFontSizeOverride("font_size", 21);
            sub.AddThemeColorOverride("font_color", new Color(0.76f, 0.82f, 0.90f));
            box.AddChild(sub);

            var playBtn = MakeButton("PLAY SKIRMISH", new Color(0.68f, 0.22f, 0.20f), 64, 24);
            playBtn.CustomMinimumSize = new Vector2(300, 64);
            playBtn.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            playBtn.Pressed += () => OnStartMatch?.Invoke();
            box.AddChild(playBtn);

            var footerRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            footerRow.AddThemeConstantOverride("separation", 14);
            var replayBtn = MakeButton("REPLAY INTRO", new Color(0.24f, 0.34f, 0.48f), 46, 16);
            replayBtn.CustomMinimumSize = new Vector2(168, 46);
            replayBtn.Pressed += () => OnReplayIntro?.Invoke();
            footerRow.AddChild(replayBtn);

            if (!IsWeb)
            {
                var exitBtn = MakeButton("EXIT GAME", new Color(0.38f, 0.18f, 0.18f), 46, 16);
                exitBtn.CustomMinimumSize = new Vector2(168, 46);
                exitBtn.Pressed += () => OnExitGame?.Invoke();
                footerRow.AddChild(exitBtn);
            }
            box.AddChild(footerRow);

            var hints = new Label
            {
                Text = "1-Finger Drag: Pan   •   2-Finger Pinch: Zoom   •   Tap Minimap: Jump\nTap LT 1 / Squad: Guard / Hold / Hunt / Attack   •   Train Tab: Queue Peasants & Evolve Warriors",
                HorizontalAlignment = HorizontalAlignment.Center
            };
            hints.AddThemeFontOverride("font", _fontSemi);
            hints.AddThemeFontSizeOverride("font_size", 15);
            hints.AddThemeColorOverride("font_color", new Color(0.66f, 0.70f, 0.78f));
            box.AddChild(hints);
        }

        private void BuildPauseModal()
        {
            _pauseModal = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _pauseModal.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _pauseModal.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.03f, 0.03f, 0.05f, 0.72f), Colors.Transparent, 0));
            _root.AddChild(_pauseModal);

            var center = new CenterContainer();
            _pauseModal.AddChild(center);

            var card = new PanelContainer();
            card.CustomMinimumSize = new Vector2(360, 310);
            card.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.08f, 0.09f, 0.13f, 0.97f), new Color(0.88f, 0.70f, 0.30f)));
            center.AddChild(card);

            var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            box.AddThemeConstantOverride("separation", 12);
            card.AddChild(box);

            var title = new Label { Text = "PAUSED", HorizontalAlignment = HorizontalAlignment.Center };
            title.AddThemeFontOverride("font", _fontTitle);
            title.AddThemeFontSizeOverride("font_size", 34);
            title.AddThemeColorOverride("font_color", new Color(0.96f, 0.84f, 0.42f));
            box.AddChild(title);

            var resume = MakeButton("RESUME", new Color(0.28f, 0.56f, 0.32f), 50, 18);
            resume.Pressed += () => OnResumeMatch?.Invoke();
            box.AddChild(resume);

            var restart = MakeButton("RESTART SKIRMISH", new Color(0.32f, 0.44f, 0.64f), 48, 16);
            restart.Pressed += () => OnStartMatch?.Invoke();
            box.AddChild(restart);

            var menu = MakeButton("MAIN MENU", new Color(0.32f, 0.34f, 0.40f), 48, 16);
            menu.Pressed += () => OnReturnToTitle?.Invoke();
            box.AddChild(menu);

            if (!IsWeb)
            {
                var exit = MakeButton("EXIT GAME", new Color(0.56f, 0.20f, 0.20f), 48, 16);
                exit.Pressed += () => OnExitGame?.Invoke();
                box.AddChild(exit);
            }
        }

        private void BuildEndModal()
        {
            _endModal = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
            _endModal.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _endModal.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.03f, 0.03f, 0.05f, 0.78f), Colors.Transparent, 0));
            _root.AddChild(_endModal);

            var center = new CenterContainer();
            _endModal.AddChild(center);

            var card = new PanelContainer();
            card.CustomMinimumSize = new Vector2(460, 290);
            card.AddThemeStyleboxOverride("panel", MakePanelStyle(new Color(0.09f, 0.09f, 0.13f, 0.97f), new Color(0.88f, 0.70f, 0.30f)));
            center.AddChild(card);

            var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            box.AddThemeConstantOverride("separation", 18);
            card.AddChild(box);

            _endTitle = new Label { Text = "VICTORY", HorizontalAlignment = HorizontalAlignment.Center };
            _endTitle.AddThemeFontOverride("font", _fontTitle);
            _endTitle.AddThemeFontSizeOverride("font_size", 44);
            box.AddChild(_endTitle);

            _endStats = new Label { Text = "", HorizontalAlignment = HorizontalAlignment.Center };
            _endStats.AddThemeFontOverride("font", _fontSemi);
            _endStats.AddThemeFontSizeOverride("font_size", 19);
            box.AddChild(_endStats);

            var btnRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            btnRow.AddThemeConstantOverride("separation", 12);
            var replay = MakeButton("PLAY AGAIN", new Color(0.28f, 0.56f, 0.32f), 52, 17);
            replay.CustomMinimumSize = new Vector2(140, 52);
            replay.Pressed += () => OnStartMatch?.Invoke();
            var menu = MakeButton("MAIN MENU", new Color(0.32f, 0.34f, 0.40f), 52, 17);
            menu.CustomMinimumSize = new Vector2(140, 52);
            menu.Pressed += () => OnReturnToTitle?.Invoke();
            btnRow.AddChild(replay);
            btnRow.AddChild(menu);

            if (!IsWeb)
            {
                var exit = MakeButton("EXIT", new Color(0.56f, 0.20f, 0.20f), 52, 17);
                exit.CustomMinimumSize = new Vector2(110, 52);
                exit.Pressed += () => OnExitGame?.Invoke();
                btnRow.AddChild(exit);
            }
            box.AddChild(btnRow);
        }

        private Label MakeStatLabel(string text, Color color)
        {
            var lbl = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center };
            lbl.AddThemeFontOverride("font", _fontBold);
            lbl.AddThemeFontSizeOverride("font_size", 17);
            lbl.AddThemeColorOverride("font_color", color);
            return lbl;
        }

        private Button MakeButton(string text, Color bg, int minHeight, int fontSize)
        {
            var btn = new Button
            {
                Text = text,
                CustomMinimumSize = new Vector2(0, minHeight),
                FocusMode = Control.FocusModeEnum.None
            };
            btn.AddThemeFontOverride("font", _fontBold);
            btn.AddThemeFontSizeOverride("font_size", fontSize);
            btn.AddThemeColorOverride("font_color", new Color(0.96f, 0.94f, 0.88f));
            btn.AddThemeStyleboxOverride("normal", MakePanelStyle(bg, new Color(0.76f, 0.62f, 0.34f, 0.72f), 1));
            btn.AddThemeStyleboxOverride("hover", MakePanelStyle(bg.Lightened(0.14f), new Color(1f, 0.86f, 0.42f), 2));
            btn.AddThemeStyleboxOverride("pressed", MakePanelStyle(bg.Darkened(0.16f), new Color(1f, 0.86f, 0.42f), 2));
            return btn;
        }

        private static StyleBoxFlat MakePanelStyle(Color bg, Color border, int borderWidth = 2)
        {
            return new StyleBoxFlat
            {
                BgColor = bg,
                BorderColor = border,
                BorderWidthLeft = borderWidth,
                BorderWidthRight = borderWidth,
                BorderWidthTop = borderWidth,
                BorderWidthBottom = borderWidth,
                CornerRadiusTopLeft = 6,
                CornerRadiusTopRight = 6,
                CornerRadiusBottomLeft = 6,
                CornerRadiusBottomRight = 6,
                ContentMarginLeft = 10,
                ContentMarginRight = 10,
                ContentMarginTop = 6,
                ContentMarginBottom = 6
            };
        }
    }
}
