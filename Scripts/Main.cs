using System;
using ForsakenLords.Audio;
using ForsakenLords.Core;
using ForsakenLords.Input;
using ForsakenLords.Rendering;
using ForsakenLords.UI;
using Godot;

namespace ForsakenLords
{
    public partial class Main : Node2D
    {
        private SimulationWorld? _world;
        private CameraTouchController _camera = null!;
        private WorldRenderer _renderer = null!;
        private RtsAudioEngine _audio = null!;
        private RtsHud _hud = null!;
        private StudioSplashOverlay _splash = null!;

        private bool _inMatch;
        private bool _pauseMenuOpen;
        private float _prePauseSpeed = 1.0f;
        private bool _endModalShown;
        private float _accum;
        private const float FixedDt = 1f / 30f;

        private int _selectedUnitId = -1;
        private int _selectedBuildingId = -1;
        private int _selectedSquadId = -1;
        private BuildingType? _placingBuilding;
        private int _pendingOrderSquadId = -1;
        private SquadOrderType? _pendingOrderType;

        public override void _Ready()
        {
            _camera = new CameraTouchController { Name = "Camera" };
            AddChild(_camera);
            _camera.OnWorldTap += HandleWorldTap;
            _camera.OnWorldRightClick += HandleWorldRightClick;

            _renderer = new WorldRenderer { Name = "WorldRenderer" };
            AddChild(_renderer);

            _audio = new RtsAudioEngine { Name = "AudioEngine" };
            AddChild(_audio);

            _hud = new RtsHud { Name = "RtsHud" };
            AddChild(_hud);
            WireHudEvents();

            var splashLayer = new CanvasLayer { Layer = 50 };
            AddChild(splashLayer);
            _splash = new StudioSplashOverlay();
            _splash.OnHowlCue += () => _audio.PlayHowl();
            _splash.OnNosePlopCue += () => _audio.PlayNosePlop();
            _splash.OnFinished += () =>
            {
                _camera.InputEnabled = _inMatch && !_pauseMenuOpen;
                if (!_inMatch) _hud.ShowTitleScreen();
                else _hud.ShowGameplayHud();
            };
            splashLayer.AddChild(_splash);
            GetViewport().SizeChanged += SyncSplashSize;
            SyncSplashSize();

            bool skipSplash = false;
            bool autoStart = false;
#if DEBUG
            foreach (var arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--skip-splash") skipSplash = true;
                if (arg == "--auto-start") autoStart = true;
            }
#endif
            if (autoStart)
            {
                StartNewMatch();
            }
            else if (skipSplash)
            {
                _camera.InputEnabled = false;
                _hud.ShowTitleScreen();
            }
            else
            {
                _camera.InputEnabled = false;
                _hud.HideAll();
                SyncSplashSize();
                _splash.StartSplash();
            }
        }

        private void SyncSplashSize()
        {
            if (_splash == null) return;
            _splash.Position = Vector2.Zero;
            _splash.Size = GetViewport().GetVisibleRect().Size;
        }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (_splash.IsPlaying) return;
            if (@event is InputEventKey key && key.Pressed && !key.Echo && key.Keycode == Key.Escape)
            {
                HandleBackOrMenuAction();
                GetViewport().SetInputAsHandled();
            }
        }

        public override void _Notification(int what)
        {
            if (what == NotificationApplicationPaused || what == NotificationWMWindowFocusOut)
            {
                _audio?.SetMuted(true);
                if (_inMatch && _world != null && _world.Status == MatchStatus.Playing && !_pauseMenuOpen)
                    SetPauseMenuOpen(true);
            }
            else if (what == NotificationApplicationResumed || what == NotificationWMWindowFocusIn)
            {
                _audio?.SetMuted(false);
            }
            else if (what == NotificationWMGoBackRequest)
            {
                if (!_splash.IsPlaying)
                    HandleBackOrMenuAction();
            }
        }

        private void HandleBackOrMenuAction()
        {
            if (!_inMatch || _world == null || _world.Status != MatchStatus.Playing) return;
            if (_placingBuilding.HasValue || _pendingOrderType.HasValue)
            {
                CancelPendingModes();
                return;
            }
            SetPauseMenuOpen(!_pauseMenuOpen);
        }

        private void SetPauseMenuOpen(bool open)
        {
            if (_world == null) return;
            if (open == _pauseMenuOpen) return;
            _pauseMenuOpen = open;
            if (open)
            {
                _prePauseSpeed = _world.SimSpeed > 0.01f ? _world.SimSpeed : 1.0f;
                _world.SimSpeed = 0f;
                _camera.InputEnabled = false;
            }
            else
            {
                _world.SimSpeed = _prePauseSpeed;
                _camera.InputEnabled = _inMatch;
            }
            _hud.SetPauseMenuVisible(open);
        }

        private void WireHudEvents()
        {
            _hud.OnStartMatch += StartNewMatch;
            _hud.OnReturnToTitle += () =>
            {
                _inMatch = false;
                _pauseMenuOpen = false;
                _camera.InputEnabled = false;
                CancelPendingModes();
                _hud.ShowTitleScreen();
            };
            _hud.OnReplayIntro += () =>
            {
                _inMatch = false;
                _pauseMenuOpen = false;
                _camera.InputEnabled = false;
                CancelPendingModes();
                _hud.HideAll();
                SyncSplashSize();
                _splash.StartSplash();
            };
            _hud.OnExitGame += () => GetTree().Quit();
            _hud.OnTogglePauseMenu += () => SetPauseMenuOpen(!_pauseMenuOpen);
            _hud.OnResumeMatch += () => SetPauseMenuOpen(false);
            _hud.OnSetSimSpeed += spd =>
            {
                if (_world != null)
                {
                    _world.SimSpeed = spd;
                    if (spd > 0.01f) _prePauseSpeed = spd;
                }
            };
            _hud.OnSnapCamp += () =>
            {
                var keep = _world?.GetKeep(FactionId.Player);
                if (keep != null) _camera.FocusWorldPosition(new Vector2(keep.Center.X, keep.Center.Y));
            };
            _hud.OnSnapSquad += idx =>
            {
                if (_world == null) return;
                var squads = _world.GetFactionSquads(FactionId.Player);
                if (idx >= 0 && idx < squads.Count)
                {
                    var sq = squads[idx];
                    var lt = _world.GetUnit(sq.LieutenantUnitId);
                    Vector2 pos = lt != null ? new Vector2(lt.Position.X, lt.Position.Y) : new Vector2(sq.ZoneCenter.X, sq.ZoneCenter.Y);
                    _camera.FocusWorldPosition(pos);
                    SelectSquad(sq.Id);
                }
            };
            _hud.OnSnapAlert += () =>
            {
                if (_world != null)
                    _camera.FocusWorldPosition(new Vector2(_world.LastAlertPosition.X, _world.LastAlertPosition.Y));
            };
            _hud.OnToggleZones += () => _renderer.ShowAllZones = !_renderer.ShowAllZones;
            _hud.OnSelectPlaceBuilding += bt =>
            {
                CancelPendingModes();
                _placingBuilding = bt;
                _renderer.PlacingBuildingType = bt;
                if (bt.HasValue)
                {
                    var spec = GameCatalog.GetBuilding(bt.Value);
                    _hud.SetModeBanner($"Tap map to place {spec.Name} ({spec.CostTimber}T / {spec.CostOre}O)");
                }
            };
            _hud.OnQueuePeasant += () =>
            {
                if (_world != null && _world.QueuePeasantAtAnyKeep(FactionId.Player))
                    _audio.PlayBuildClick();
            };
            _hud.OnToggleAutoTrain += () =>
            {
                var keep = _world?.GetKeep(FactionId.Player);
                if (keep != null) _world!.ToggleAutoTrain(keep.Id);
            };
            _hud.OnEvolveByBuildingType += bt =>
            {
                if (_world != null && _world.OrderEvolveByBuildingType(FactionId.Player, bt))
                    _audio.PlayOrderHorn();
            };
            _hud.OnAdjustDuty += (duty, delta) => _world?.AdjustDutyTarget(FactionId.Player, duty, delta);
            _hud.OnBeginSquadOrder += (squadId, order) =>
            {
                if (_world == null) return;
                if (order == SquadOrderType.GuardCamp)
                {
                    var keep = _world.GetKeep(FactionId.Player);
                    _world.IssueSquadOrder(squadId, order, keep?.Center ?? Vec2.Zero);
                    _audio.PlayOrderHorn();
                    CancelPendingModes();
                }
                else
                {
                    CancelPendingModes();
                    _pendingOrderSquadId = squadId;
                    _pendingOrderType = order;
                    _renderer.PendingZoneOrder = order;
                    _hud.SetModeBanner($"Tap map to set {order} zone");
                }
            };
            _hud.OnRecruitSquad += sqId =>
            {
                if (_world != null && _world.RecruitNearestToSquad(sqId) > 0)
                    _audio.PlayOrderHorn();
            };
            _hud.OnToggleAutoRecruit += sqId => _world?.ToggleSquadAutoRecruit(sqId);
            _hud.OnPromoteUnit += unitId =>
            {
                if (_world != null && _world.PromoteToLieutenant(unitId, out var sq) && sq != null)
                {
                    SelectSquad(sq.Id);
                    _audio.PlayOrderHorn();
                }
            };
            _hud.OnJoinNearestSquad += unitId =>
            {
                if (_world != null && _world.JoinNearestSquad(unitId))
                    _audio.PlayOrderHorn();
            };
            _hud.OnMinimapJump += pos => _camera.FocusWorldPosition(pos);
            _hud.OnCancelModes += CancelPendingModes;
        }

        private void StartNewMatch()
        {
            _world = new SimulationWorld(seed: 1337);
            _inMatch = true;
            _pauseMenuOpen = false;
            _prePauseSpeed = 1.0f;
            _endModalShown = false;
            _accum = 0f;
            CancelPendingModes();

            _camera.WorldBounds = new Vector2(_world.Map.WorldWidth, _world.Map.WorldHeight);
            _camera.InputEnabled = true;

            _renderer.BindWorld(_world);
            _hud.BindWorld(_world, _camera);
            _hud.ShowGameplayHud();

            var keep = _world.GetKeep(FactionId.Player);
            if (keep != null)
                _camera.FocusWorldPosition(new Vector2(keep.Center.X + 90f, keep.Center.Y - 40f));

            var squads = _world.GetFactionSquads(FactionId.Player);
            if (squads.Count > 0) SelectSquad(squads[0].Id);
            else ClearSelection();
        }

        public override void _Process(double delta)
        {
            if (!_inMatch || _world == null) return;

            _renderer.CursorWorldPos = _camera.ScreenToWorld(GetViewport().GetMousePosition());

            if (!_pauseMenuOpen)
            {
                _accum += (float)delta;
                int steps = 0;
                while (_accum >= FixedDt && steps < 4)
                {
                    _world.Step(FixedDt);
                    _accum -= FixedDt;
                    steps++;
                }

                var events = _world.DrainEvents();
                if (events.Count > 0)
                {
                    _renderer.ConsumeSimEvents(events);
                    _audio.ConsumeSimEvents(events);
                }
            }

            _hud.Refresh(_world.SimSpeed, _renderer.ShowAllZones);

            if (_world.Status != MatchStatus.Playing && !_endModalShown)
            {
                _endModalShown = true;
                _pauseMenuOpen = false;
                _camera.InputEnabled = false;
                _hud.ShowEndModal(_world.Status, _world.ElapsedTime);
            }
        }

        private void HandleWorldTap(Vector2 worldPos)
        {
            if (!_inMatch || _pauseMenuOpen || _world == null) return;
            _renderer.CursorWorldPos = worldPos;

            if (_placingBuilding.HasValue)
            {
                BuildingType bt = _placingBuilding.Value;
                BuildingSpec spec = GameCatalog.GetBuilding(bt);
                Int2 tile = _world.Map.WorldToTile(new Vec2(worldPos.X, worldPos.Y));
                Int2 origin = new(tile.X - spec.WidthTiles / 2, tile.Y - spec.HeightTiles / 2);
                if (_world.PlaceBuilding(FactionId.Player, bt, origin, out _))
                {
                    _audio.PlayBuildClick();
                    CancelPendingModes();
                }
                else
                {
                    _renderer.SpawnFloatingText(worldPos, "Cannot place here", new Color(1f, 0.42f, 0.36f), 0.9f);
                }
                return;
            }

            if (_pendingOrderType.HasValue && _pendingOrderSquadId >= 0)
            {
                _world.IssueSquadOrder(_pendingOrderSquadId, _pendingOrderType.Value, new Vec2(worldPos.X, worldPos.Y));
                _audio.PlayOrderHorn();
                CancelPendingModes();
                return;
            }

            Vec2 tap = new(worldPos.X, worldPos.Y);
            UnitEntity? bestUnit = null;
            float bestDist = 36f;
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.Faction != FactionId.Player) continue;
                float d = Vec2.Distance(tap, u.Position);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestUnit = u;
                }
            }

            if (bestUnit != null)
            {
                if (bestUnit.IsLieutenant && bestUnit.SquadId >= 0)
                    SelectSquad(bestUnit.SquadId);
                else
                    SelectUnit(bestUnit.Id);
                return;
            }

            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                Rect2 r = new(
                    b.TileOrigin.X * WorldMap.TileSize,
                    b.TileOrigin.Y * WorldMap.TileSize,
                    b.WidthTiles * WorldMap.TileSize,
                    b.HeightTiles * WorldMap.TileSize
                );
                if (r.HasPoint(worldPos))
                {
                    SelectBuilding(b.Id);
                    return;
                }
            }

            ClearSelection();
        }

        private void HandleWorldRightClick(Vector2 worldPos)
        {
            if (!_inMatch || _pauseMenuOpen || _world == null) return;
            if (_placingBuilding.HasValue || _pendingOrderType.HasValue)
            {
                CancelPendingModes();
                return;
            }

            if (_selectedSquadId >= 0)
            {
                _world.IssueSquadOrder(_selectedSquadId, SquadOrderType.HuntArea, new Vec2(worldPos.X, worldPos.Y));
                _audio.PlayOrderHorn();
                return;
            }

            Int2 tile = _world.Map.WorldToTile(new Vec2(worldPos.X, worldPos.Y));
            _world.AssignWorkersToResourceTile(FactionId.Player, tile);
        }

        private void SelectUnit(int unitId)
        {
            _selectedUnitId = unitId;
            _selectedBuildingId = -1;
            _selectedSquadId = -1;
            SyncSelectionToViews();
        }

        private void SelectBuilding(int buildingId)
        {
            _selectedUnitId = -1;
            _selectedBuildingId = buildingId;
            _selectedSquadId = -1;
            SyncSelectionToViews();
        }

        private void SelectSquad(int squadId)
        {
            _selectedUnitId = -1;
            _selectedBuildingId = -1;
            _selectedSquadId = squadId;
            SyncSelectionToViews();
        }

        private void ClearSelection()
        {
            _selectedUnitId = -1;
            _selectedBuildingId = -1;
            _selectedSquadId = -1;
            SyncSelectionToViews();
        }

        private void SyncSelectionToViews()
        {
            _renderer.SelectedUnitId = _selectedUnitId;
            _renderer.SelectedBuildingId = _selectedBuildingId;
            _renderer.SelectedSquadId = _selectedSquadId;
            _hud.UpdateSelection(_selectedUnitId, _selectedBuildingId, _selectedSquadId);
        }

        private void CancelPendingModes()
        {
            _placingBuilding = null;
            _pendingOrderSquadId = -1;
            _pendingOrderType = null;
            _renderer.PlacingBuildingType = null;
            _renderer.PendingZoneOrder = null;
            _hud.SetModeBanner(null);
        }
    }
}
