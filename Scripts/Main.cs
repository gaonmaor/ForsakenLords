using System;
using System.Collections.Generic;
using System.Text.Json;
using ForsakenLords.Audio;
using ForsakenLords.Core;
using ForsakenLords.Input;
using ForsakenLords.Judge;
using ForsakenLords.Net;
using ForsakenLords.Persistence;
using ForsakenLords.Rendering;
using ForsakenLords.UI;
using Godot;

namespace ForsakenLords
{
    public partial class Main : Node2D
    {
        private SimulationWorld? _world;
        private PlayerProfileStore _profile = null!;
        private CameraTouchController _camera = null!;
        private WorldRenderer _renderer = null!;
        private RtsAudioEngine _audio = null!;
        private RtsHud _hud = null!;
        private LanMultiplayerController _lan = null!;
        private float _netSnapTimer;
        private bool _needsInitialNetSnap;
        private float _autoSaveTimer = 120f;
        private StudioSplashOverlay _splash = null!;
#pragma warning disable CS0169, CS0649
        private RtsAiJudge? _judge;
        private TrailerDirector? _trailer;
#pragma warning restore CS0169, CS0649

        private bool _inMatch;
        private bool _inReplayMode;
        private bool _inMapEditor;
        private TileKind _editorBrush = TileKind.Forest;
        private int _editorBrushRadius = 1;
        private int _editorStampKind = -1; // -1 = terrain brush, 0=Heal, 1=Shop, 2=Relay
        private bool _editorDragging;
        private double _lastEditorPaintClickSec = -10.0;
        private int _editorTouchId = -1;
        private bool _editorTouchDown;
        private Vector2 _editorTouchPos;
        private int _replayFogMode; // 0 = ALL, 1 = P1, 2 = P2
        private readonly ReplayRecorder _replayRecorder = new();
        private ReplayPlayer? _replayPlayer;
        private MatchReplayData? _lastReplayData;
        private bool _pauseMenuOpen;
        private bool _applyingUiScale;
        private bool _isTouchDevice;
        private int _persistedSlain;
        private int _persistedBosses;
        private int _persistedRelics;
        private float _profileSaveDebounce;
        private float _pinSyncTimer;
        private float _prePauseSpeed = 1.0f;
        private bool _endModalShown;
        private float _accum;
        private float _bossMusicHoldTimer;
        private const float FixedDt = 1f / 30f;

        private int _selectedUnitId = -1;
        private bool IsLanClient => _lan != null && _lan.IsClient && _lan.IsConnectedMatch;
        private int _selectedBuildingId = -1;
        private int _selectedSquadId = -1;
        private bool _replayAutoFollow = true;
        private int _idleCycleIdx = -1; // stores last visited idle worker ID for stable cycling
        private FactionId _localFaction = FactionId.Player;
        private BattleMutator _selectedMutators = BattleMutator.None;
        private BuildingType? _placingBuilding;
        private int _pendingOrderSquadId = -1;
        private SquadOrderType? _pendingOrderType;
        private int _pendingMoveUnitId = -1;
        private int _pendingAttackMoveUnitId = -1;
        private int _pendingPatrolUnitId = -1;
        private int _pendingBombardUnitId = -1;
        private bool _lassoModeEnabled;
        private readonly System.Collections.Generic.List<int> _selectedUnitIds = new();
        private UnitType? _activeSubgroupType;
        private FormationKind _groupFormation = FormationKind.Line;
        private int _pendingMoveSquadId = -1;
        private int _pendingRallyBuildingId = -1;
        private int _pendingAssignSquadId = -1;

        // Short selection-recall snapshot so touch double-tap on empty/resource/enemy remembers the unit deselected on tap 1
        private int _prevSelUnitId = -1;
        private readonly List<int> _prevSelUnitIds = new();
        private int _prevSelBuildingId = -1;
        private int _prevSelSquadId = -1;
        private double _prevSelTimeSec = -10.0;
        private int _lastSquadKeyIdx = -1;
        private double _lastSquadKeyTimeSec = -10.0;
        private sealed class ControlGroupSlot
        {
            public readonly List<int> UnitIds = new();
            public int BuildingId = -1;
            public int SquadId = -1;
            public void Clear() { UnitIds.Clear(); BuildingId = -1; SquadId = -1; }
            public bool IsEmpty => UnitIds.Count == 0 && BuildingId < 0 && SquadId < 0;
        }
        private readonly ControlGroupSlot[] _controlGroups = { new(), new(), new(), new() };
        private readonly List<(Vec2 Pos, string Label)> _alertHistory = new(5);
        private int _alertHistoryCursor;
        private double _lastAlertHistorySec = -10.0;
        private int _peasantCycleIdx;
        private int _lastVoiceUnitId = -1;
        private int _sameUnitClickCount;
        private double _lastUnitClickTimeSec = -10.0;

        public override void _Ready()
        {
            _profile = new PlayerProfileStore();
            _profile.Load();
            _selectedMutators = (BattleMutator)(_profile.Data.LastMutators & 0x7F);

            _camera = new CameraTouchController { Name = "Camera" };
            AddChild(_camera);
            _camera.OnWorldTap += HandleWorldTap;
            _camera.OnWorldLongPress += HandleWorldLongPress;
            _camera.OnHoldDragStart += () =>
            {
                _hud.HideRadialWheel(restoreContext: true);
                _audio.PlayUiClick();
            };
            _camera.OnPinchCancelMenu += () =>
            {
                _hud.HideRadialWheel(restoreContext: true);
            };
            _camera.OnLassoUpdate += HandleLassoUpdate;
            _camera.OnLassoCommit += HandleLassoCommit;
            _camera.OnWorldDoubleTap += pos => HandleSmartCommand(pos, fromTouchDoubleTap: true);
            _camera.OnWorldDoubleClick += HandleWorldDoubleClick;
            _camera.OnWorldRightClick += pos => HandleSmartCommand(pos, fromTouchDoubleTap: false);

            _renderer = new WorldRenderer { Name = "WorldRenderer" };
            AddChild(_renderer);

            _audio = new RtsAudioEngine { Name = "AudioEngine" };
            AddChild(_audio);
            _audio.MusicMuted = _profile.Data.MusicMuted;
            _audio.SfxMuted = _profile.Data.SfxMuted;
            _audio.MusicVolume = _profile.Data.MusicVolume;
            _audio.SfxVolume = _profile.Data.SfxVolume;
            _audio.AmbienceVolume = _profile.Data.AmbienceVolume;
            _audio.VoiceVolume = _profile.Data.VoiceVolume;

            _hud = new RtsHud { Name = "RtsHud" };
            AddChild(_hud);
            _hud.SetSelectedMutators(_selectedMutators);
            _lan = new LanMultiplayerController { Name = "LanMultiplayer" };
            AddChild(_lan);
            _lan.OnStatusChanged += status => _hud.SetLanStatus(status);
            _lan.OnMatchStarted += (seed, presetInt, hostRaceInt, clientRaceInt) =>
            {
                _hud.CloseLanModal();
                _hud.SetLanLobbyControls(false, false, false, false);
                _localFaction = _lan.IsSpectator ? FactionId.Player : (_lan.IsClient ? FactionId.Enemy : FactionId.Player);
                _world = new SimulationWorld(seed, (MapPreset)presetInt, SkirmishDifficulty.Lord, (RaceId)hostRaceInt, (RaceId)clientRaceInt, disableEnemyAi: true);
                _needsInitialNetSnap = _lan.IsClient || _lan.IsSpectator;
                ActivateMatchWorld();
                if (_lan.IsSpectator)
                {
                    ClearSelection();
                    _world.Map.RevealAll();
                    _hud.SetSpectatorMode(true);
                    SyncRevealAllUnits();
                    _hud.ShowToast("Spectating LAN Match Live!", new Color(0.84f, 0.68f, 1f));
                }
                else
                {
                    if (_localFaction != FactionId.Player) _world.Map.ResetFog();
                    _world.UpdateFogOfWar(_localFaction);
                    _hud.SetSpectatorMode(false);
                    SyncRevealAllUnits();
                    _hud.ShowToast(_lan.IsHost ? "LAN Match Live — Host!" : "LAN Match Live — Client!", new Color(0.56f, 0.90f, 1f));
                }
            };
            _lan.OnChatMessageReceived += (sender, text) =>
            {
                _hud.AppendLanChat(sender, text);
                if (_inMatch) _hud.ShowToast($"[{sender}] {text}", sender == "Spectator" ? new Color(0.84f, 0.68f, 1f) : new Color(0.56f, 0.90f, 1f));
            };
            _lan.OnLobbyStateChanged += _ =>
            {
                _hud.SetLanLobbyControls(_lan.IsInLobby && !_lan.IsSpectator, _lan.IsHost, _lan.LocalReady, _lan.IsHost && _lan.ConnectedPeerId > 0);
            };
            _lan.OnClientCommandReceived += cmd =>
            {
                if (_world != null && _lan.IsHost) NetProtocol.ApplyCommandToWorld(_world, FactionId.Enemy, cmd);
            };
            _lan.OnSnapshotReceived += snap =>
            {
                if (_world != null && _inMatch && !_inReplayMode && !_inMapEditor && (_lan.IsClient || _lan.IsSpectator))
                {
                    bool wasInitial = _needsInitialNetSnap;
                    _needsInitialNetSnap = false;
                    NetProtocol.ApplySnapshot(_world, snap, snapPositions: wasInitial);
                    if (wasInitial) _world.DrainEvents();
                    if (!_lan.IsSpectator) _world.UpdateFogOfWar(_localFaction);
                }
            };
            _lan.OnSpectatorJoinedMidMatch += _ =>
            {
                if (_world != null && _inMatch && _lan.IsHost) _lan.BroadcastSnapshot(_world);
            };
            _lan.OnDiscoveredHostsChanged += hosts => _hud.SetDiscoveredLanHosts(hosts);
            _lan.OnChatPingReceived += (px, py, msg) =>
            {
                _renderer.SpawnCommandPing(new Vector2(px, py), new Color(0.28f, 0.94f, 1f));
                _hud.AddMinimapPing(new Vec2(px, py));
                _hud.ShowToast($"PING: {msg}", new Color(0.36f, 0.92f, 1f));
                _audio.PlayTacticalPing();
            };
            _lan.OnPeerDisconnected += () =>
            {
                _hud.SetLanLobbyControls(false, false, false, false);
                if (_inMatch)
                {
                    _inMatch = false; _inReplayMode = false; _inMapEditor = false; _pauseMenuOpen = false; _camera.InputEnabled = false;
                    _hud.SetReplayMode(false); _hud.SetMapEditorMode(false); _hud.SetSpectatorMode(false);
                    CancelPendingModes();
                    _localFaction = FactionId.Player;
                    _renderer.LocalFaction = _localFaction;
                    _hud.LocalFaction = _localFaction;
                    _audio.LocalFaction = _localFaction;
                    _renderer.CosmeticHeroAura = _profile.Data.SelectedHeroAura;
            _renderer.CosmeticHeroSkin = _profile.Data.SelectedHeroSkin;
                    _renderer.CosmeticKeepBanner = _profile.Data.SelectedKeepBanner;
                    _renderer.ColorblindMode = _profile.Data.ColorblindMode;
                    _camera.ShakeScale = _profile.Data.ShakeScalePct / 100f;
                    _camera.TouchPanSensitivity = _profile.Data.TouchPanSensitivityPct / 100f;
                    _audio.ResetMatchAudio(); _hud.ClearSubtitle();
                    _hud.SyncTitleConfig(_profile.Data); _hud.ShowTitleScreen();
                    _hud.ShowToast("Rival disconnected from LAN match.", new Color(1f, 0.56f, 0.42f));
                }
                else
                {
                    _hud.SetSpectatorMode(false);
                    _hud.ShowToast("Disconnected from LAN host.", new Color(1f, 0.56f, 0.42f));
                }
            };
            _hud.SyncTitleConfig(_profile.Data);
            _hud.SyncMasteryArmory(_profile.Data);
            SyncProfileCosmeticsAndVisuals();
            WireHudEvents();
            ApplyResponsiveUiScale();

            var splashLayer = new CanvasLayer { Layer = 50 };
            AddChild(splashLayer);
            _splash = new StudioSplashOverlay();
            _splash.OnHowlCue += () => _audio.PlayHowl();
            _splash.OnNosePlopCue += () => _audio.PlayNosePlop();
            _splash.OnFinished += () =>
            {
                _camera.InputEnabled = _inMatch && !_pauseMenuOpen;
                if (!_inMatch) { _hud.SyncTitleConfig(_profile.Data); _hud.ShowTitleScreen(); }
                else _hud.ShowGameplayHud();
            };
            splashLayer.AddChild(_splash);
            GetViewport().SizeChanged += OnRootViewportResized;
            SyncSplashSize();

#pragma warning disable CS0219
            bool skipSplash = false, autoStart = false, runJudge = false, runTrailer = false;
#pragma warning restore CS0219
#if DEBUG
            ulong readyStartUsec = Time.GetTicksUsec();
            foreach (var arg in OS.GetCmdlineUserArgs())
            {
                if (arg == "--skip-splash") skipSplash = true;
                if (arg == "--auto-start") autoStart = true;
                if (arg == "--judge") { runJudge = true; skipSplash = true; }
                if (arg == "--store-trailer") { runTrailer = true; skipSplash = true; }
            }
            if (runTrailer)
            {
                _trailer = new TrailerDirector();
                _trailer.Activate(this);
            }
            else if (runJudge)
            {
                _judge = new RtsAiJudge();
                _judge.Activate((Time.GetTicksUsec() - readyStartUsec) / 1000f);
            }
#endif
            if (runTrailer) { InitTitleDiorama(); _camera.InputEnabled = false; _hud.HideAll(); }
            else if (autoStart) StartNewMatch();
            else if (skipSplash) { InitTitleDiorama(); _camera.InputEnabled = false; _hud.ShowTitleScreen(); }
            else { InitTitleDiorama(); _camera.InputEnabled = false; _hud.HideAll(); SyncSplashSize(); _splash.StartSplash(); }
        }

        private void InitTitleDiorama()
        {
            var preset = (MapPreset)Math.Clamp(_profile.Data.LastMapPreset, 0, WorldMap.PresetCount - 1);
            _world = new SimulationWorld(seed: 1337, preset: preset, difficulty: SkirmishDifficulty.Lord);
            _world.SimSpeed = 0.6f;
            _camera.WorldBounds = new Vector2(_world.Map.WorldWidth, _world.Map.WorldHeight);
            _camera.MinZoom = (_world.Map.Width >= 112 || _world.Map.Height >= 76) ? 0.38f : 0.52f;
            _renderer.IsTitleDiorama = true;
            _renderer.BindWorld(_world);
            var keep = _world.GetKeep(FactionId.Player);
            if (keep != null)
            {
                // Reveal a wide panoramic swath so the entire 16:9 Title Screen feels like sunlit painted key art
                _world.Map.RevealCircle(keep.Center + new Vec2(320f, -60f), 26f);
                _world.Map.RevealCircle(keep.Center + new Vec2(-80f, -110f), 16f);
                _world.Map.FogDirty = true;
                _camera.Zoom = new Vector2(0.96f, 0.96f);
                _camera.FocusWorldPosition(new Vector2(keep.Center.X + 240f, keep.Center.Y - 60f));
            }
        }

        private void OnRootViewportResized()
        {
            ApplyResponsiveUiScale();
            SyncSplashSize();
        }

        private void ApplyResponsiveUiScale()
        {
            if (_applyingUiScale || _hud == null || _profile == null) return;
            _applyingUiScale = true;
            try
            {
                bool isWeb = OperatingSystem.IsBrowser() || OS.HasFeature("web");
                bool isMobileOs = !isWeb && (OS.HasFeature("mobile") || OS.HasFeature("android") || OS.HasFeature("ios"));
                bool isWebTouch = false;

                Vector2I winSize = DisplayServer.WindowGetSize();
                float w = winSize.X > 0 ? winSize.X : 1280f;
                float h = winSize.Y > 0 ? winSize.Y : 720f;
                float dpi = DisplayServer.ScreenGetDpi();

                if (isWeb)
                {
                    try
                    {
                        string raw = JavaScriptBridge.Eval("window.__flViewportInfo?window.__flViewportInfo():''").AsString();
                        if (!string.IsNullOrWhiteSpace(raw))
                        {
                            using var doc = JsonDocument.Parse(raw);
                            var root = doc.RootElement;
                            if (root.TryGetProperty("w", out var wp)) w = MathF.Max(320f, (float)wp.GetDouble());
                            if (root.TryGetProperty("h", out var hp)) h = MathF.Max(240f, (float)hp.GetDouble());
                            if (root.TryGetProperty("touch", out var tp)) isWebTouch = tp.GetBoolean();
                        }
                    }
                    catch { /* fallback to DisplayServer size */ }
                }

                var decision = UiScalePolicy.Compute(
                    w, h, dpi, isMobileOs, isWebTouch,
                    _profile.Data.HudScalePct,
                    _profile.Data.UiLayoutOverride);
                _isTouchDevice = isMobileOs || isWebTouch;
                _hud.IsTouchDevice = _isTouchDevice;

                var rootWin = GetTree().Root;
                if (rootWin != null && MathF.Abs(rootWin.ContentScaleFactor - decision.ContentScale) > 0.01f)
                    rootWin.ContentScaleFactor = decision.ContentScale;

                _hud.ApplyLayoutProfile(decision, _profile.Data.UiLayoutOverride);
            }
            finally
            {
                _applyingUiScale = false;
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
            if (@event is InputEventScreenTouch) _isTouchDevice = true;
            if (_inMapEditor && _world != null && _editorStampKind < 0)
            {
                if (@event is InputEventScreenTouch est)
                {
                    if (est.Pressed && _editorTouchId < 0)
                    {
                        _editorTouchId = est.Index;
                        _editorTouchDown = true;
                        _editorTouchPos = est.Position;
                    }
                    else if (!est.Pressed && est.Index == _editorTouchId)
                    {
                        _editorTouchId = -1;
                        _editorTouchDown = false;
                    }
                    else if (est.Pressed && est.Index != _editorTouchId)
                    {
                        // 2nd finger down -> release paint stroke so pinch/pan takes over cleanly
                        _editorTouchId = -1;
                        _editorTouchDown = false;
                    }
                }
                else if (@event is InputEventScreenDrag esd && _editorTouchDown && esd.Index == _editorTouchId)
                {
                    _editorTouchPos = esd.Position;
                    GetViewport().SetInputAsHandled();
                }
            }
            if (@event is not InputEventKey key || !key.Pressed || key.Echo) return;

            if (key.Keycode == Key.Escape)
            {
                if (_hud.TryCloseInMatchChat()) { GetViewport().SetInputAsHandled(); return; }
                if (GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit)
                {
                    GetViewport().GuiGetFocusOwner()?.ReleaseFocus();
                    GetViewport().SetInputAsHandled();
                    return;
                }
                if (_hud.IsCutsceneVisible) { _hud.HideCutscene(); _audio.StopVoice(); GetViewport().SetInputAsHandled(); return; }
                if (_hud.IsRadialOrQuickMenuOpen) { _hud.HideRadialWheel(); GetViewport().SetInputAsHandled(); return; }
                if (_hud.TryCloseTopModal()) { GetViewport().SetInputAsHandled(); return; }
                if (_inMapEditor) { ExitMapEditorToTitle(); GetViewport().SetInputAsHandled(); return; }
                if (_inReplayMode) { ExitReplayToTitle(); GetViewport().SetInputAsHandled(); return; }
                HandleBackOrMenuAction();
                GetViewport().SetInputAsHandled();
                return;
            }
            if (GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit || _hud.IsChatInputFocused) return;
            if (_inMapEditor && key.CtrlPressed && _world != null && (key.Keycode == Key.Y || (key.Keycode == Key.Z && key.ShiftPressed)))
            {
                if (_world.Map.RedoEditorStroke()) { _hud.SetMapEditorCode(_world.Map.EncodeCustomMapCode()); SyncMapEditorUndoRedoUi(); _hud.ShowToast("Redid map edit", new Color(0.68f, 0.96f, 0.56f)); _audio.PlayUiClick(); }
                else { _audio.PlayError(); _hud.ShowToast("Nothing to redo", new Color(0.76f, 0.78f, 0.84f)); }
                GetViewport().SetInputAsHandled();
                return;
            }
            if (_inMapEditor && key.Keycode == Key.Z && key.CtrlPressed && _world != null)
            {
                if (_world.Map.UndoEditorStroke()) { _hud.SetMapEditorCode(_world.Map.EncodeCustomMapCode()); SyncMapEditorUndoRedoUi(); _hud.ShowToast("Undid last edit", new Color(0.96f, 0.86f, 0.44f)); _audio.PlayUiClick(); }
                else { _audio.PlayError(); _hud.ShowToast("Nothing to undo", new Color(0.76f, 0.78f, 0.84f)); }
                GetViewport().SetInputAsHandled();
                return;
            }
            if ((key.Keycode == Key.Enter || key.Keycode == Key.KpEnter) && _inMatch && !_pauseMenuOpen && !_hud.HasOpenSubModal && !_hud.IsEndModalVisible && !_hud.IsBlockingCutsceneVisible && (_lan.IsHost || _lan.IsClient || _lan.IsSpectator))
            {
                _hud.ToggleInMatchChatBar();
                GetViewport().SetInputAsHandled();
                return;
            }
            // Global audio mute shortcut (works on Title, Pause, Replay, Editor & Match!)
            if (key.AltPressed && key.Keycode == Key.M)
            {
                _profile.Data.MusicMuted = !_profile.Data.MusicMuted;
                _profile.Data.SfxMuted = _profile.Data.MusicMuted;
                _profile.Save();
                _audio.MusicMuted = _profile.Data.MusicMuted;
                _audio.SfxMuted = _profile.Data.SfxMuted;
                _hud.SyncTitleConfig(_profile.Data);
                _hud.ShowToast(_profile.Data.MusicMuted ? "Audio Muted [Alt+M]" : "Audio Restored [Alt+M]", new Color(0.92f, 0.86f, 0.56f));
                GetViewport().SetInputAsHandled();
                return;
            }
            if (key.Keycode == Key.Space && _hud.IsCutsceneVisible && !_pauseMenuOpen && !_hud.HasOpenSubModal)
            {
                _hud.HideCutscene();
                _audio.StopVoice();
                GetViewport().SetInputAsHandled();
                return;
            }
            if (_inReplayMode && _replayPlayer != null && !_pauseMenuOpen && !_hud.HasOpenSubModal)
            {
                if (key.Keycode == Key.Space)
                {
                    _replayPlayer.Playing = !_replayPlayer.Playing;
                    _audio.PlayUiClick();
                    GetViewport().SetInputAsHandled();
                    return;
                }
                if (key.Keycode is Key.Bracketleft or Key.Bracketright)
                {
                    float[] spds = { 0.5f, 1f, 2f, 4f };
                    int ci = 1;
                    for (int si = 0; si < spds.Length; si++) if (MathF.Abs(_replayPlayer.Speed - spds[si]) < 0.1f) { ci = si; break; }
                    ci = key.Keycode == Key.Bracketright ? Math.Min(spds.Length - 1, ci + 1) : Math.Max(0, ci - 1);
                    _replayPlayer.Speed = spds[ci];
                    _audio.PlayUiClick();
                    GetViewport().SetInputAsHandled();
                    return;
                }
            }
            if ((_inMatch || _inReplayMode || _inMapEditor) && !_pauseMenuOpen && !_hud.HasOpenSubModal && !_hud.IsBlockingCutsceneVisible)
            {
                if (key.Keycode is Key.Equal or Key.KpAdd)
                {
                    _camera.AdjustZoom(1.15f);
                    GetViewport().SetInputAsHandled();
                    return;
                }
                if (key.Keycode is Key.Minus or Key.KpSubtract)
                {
                    _camera.AdjustZoom(0.87f);
                    GetViewport().SetInputAsHandled();
                    return;
                }
            }
            if (!_inMatch || _inReplayMode || _inMapEditor || _lan.IsSpectator || _world == null || _world.Status != MatchStatus.Playing
                || _pauseMenuOpen || _hud.HasOpenSubModal || _hud.IsBlockingCutsceneVisible) return;
            if (_hud.IsRadialOrQuickMenuOpen) _hud.HideRadialWheel();

            // Alt hotkeys for quick tactical actions (never collide with W/A/S/D or plain unit keys)
            if (key.AltPressed)
            {
                if (key.Keycode == Key.B)
                {
                    ExecuteLocalCallToArms();
                    GetViewport().SetInputAsHandled();
                    return;
                }
                if (key.Keycode == Key.R)
                {
                    ExecuteLocalRepairAll();
                    GetViewport().SetInputAsHandled();
                    return;
                }
                if (key.Keycode == Key.C)
                {
                    UnitEntity? queen = null;
                    var qIds = CollectActiveSelectionUnitIds();
                    for (int qi = 0; qi < qIds.Count; qi++)
                    {
                        var qu = _world.GetUnit(qIds[qi]);
                        if (qu != null && qu.IsAlive && !qu.IsHiddenInside && qu.Faction == _localFaction && qu.Type == UnitType.BroodQueen)
                        {
                            if (queen == null || qu.CreepNodeCooldown < queen.CreepNodeCooldown) queen = qu;
                        }
                    }
                    if (queen != null)
                    {
                        if (IsLanClient) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.PlantCreepNode, EntityId = queen.Id });
                        else if (_world.OrderPlantCreepNode(queen.Id)) _hud.ShowToast("Bio-Creep Node planted!", new Color(0.76f, 0.34f, 0.98f));
                        else
                        {
                            _audio.PlayError();
                            _hud.ShowToast(queen.CreepNodeCooldown > 0.1f
                                ? $"Creep Node recharging ({(int)MathF.Ceiling(queen.CreepNodeCooldown)}s)!"
                                : "Cannot plant Bio-Creep Node here!", new Color(1f, 0.50f, 0.40f));
                        }
                        GetViewport().SetInputAsHandled();
                        return;
                    }
                }
            }

            // Never bind W/A/S/D — reserved for camera panning!
            double now = Time.GetTicksMsec() * 0.001;
            switch (key.Keycode)
            {
                case Key.V:
                    if (_selectedUnitId >= 0 || _selectedUnitIds.Count > 0 || _selectedSquadId >= 0)
                    {
                        CancelPendingModes();
                        if (_selectedSquadId >= 0)
                        {
                            _pendingOrderSquadId = _selectedSquadId;
                            _pendingOrderType = SquadOrderType.AttackTarget;
                            _renderer.PendingZoneOrder = SquadOrderType.AttackTarget;
                            _hud.SetModeBanner("Tap map for Company Attack-Move [V]");
                        }
                        else
                        {
                            _pendingAttackMoveUnitId = _selectedUnitId >= 0 ? _selectedUnitId : _selectedUnitIds[0];
                            _renderer.PendingMoveMode = true;
                            _renderer.PendingOrderCursor = PendingOrderCursorKind.AttackMove;
                            _hud.SetModeBanner("Tap map to Attack-Move [V]");
                        }
                        _audio.PlayUiClick();
                        GetViewport().SetInputAsHandled();
                    }
                    break;
                case Key.I:
                    {
                        var wounded = _world.GetDamagedCombatUnits(_localFaction, 0.40f);
                        if (wounded.Count > 0)
                        {
                            _selectedUnitIds.Clear();
                            for (int i = 0; i < wounded.Count; i++) _selectedUnitIds.Add(wounded[i].Id);
                            _selectedUnitId = wounded[0].Id;
                            _selectedBuildingId = -1;
                            _selectedSquadId = -1;
                            _activeSubgroupType = null;
                            _hud.SetActiveSubgroup(null);
                            SyncSelectionToViews();
                            _camera.FocusWorldPosition(new Vector2(wounded[0].Position.X, wounded[0].Position.Y));
                            _audio.PlaySelectUnit();
                            _hud.ShowToast($"Selected {wounded.Count} wounded unit{(wounded.Count == 1 ? "" : "s")} (<40% HP) [I]", new Color(0.98f, 0.62f, 0.34f));
                        }
                        else
                        {
                            _hud.ShowToast("No wounded combat units (<40% HP)", new Color(0.76f, 0.88f, 0.78f));
                        }
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                case Key.L:
                    if (_selectedUnitId >= 0 || _selectedUnitIds.Count > 0 || _selectedSquadId >= 0)
                    {
                        CancelPendingModes();
                        if (_selectedSquadId >= 0)
                        {
                            _pendingOrderSquadId = _selectedSquadId;
                            _pendingOrderType = SquadOrderType.HuntArea;
                            _renderer.PendingZoneOrder = SquadOrderType.HuntArea;
                            _hud.SetModeBanner("Tap map for Company Patrol / Hunt [L]");
                        }
                        else
                        {
                            _pendingPatrolUnitId = _selectedUnitId >= 0 ? _selectedUnitId : _selectedUnitIds[0];
                            _renderer.PendingMoveMode = true;
                            _renderer.PendingOrderCursor = PendingOrderCursorKind.Patrol;
                            _hud.SetModeBanner("Tap map to set Patrol route [L]");
                        }
                        _audio.PlayUiClick();
                        GetViewport().SetInputAsHandled();
                    }
                    break;
                case Key.Key1:
                case Key.Key2:
                case Key.Key3:
                case Key.Key4:
                    {
                        int idx = (int)key.Keycode - (int)Key.Key1;
                        if (key.CtrlPressed)
                        {
                            BindControlGroup(idx);
                            GetViewport().SetInputAsHandled();
                            break;
                        }
                        if (key.ShiftPressed)
                        {
                            AppendToControlGroup(idx);
                            GetViewport().SetInputAsHandled();
                            break;
                        }
                        bool snap = _lastSquadKeyIdx == idx && (now - _lastSquadKeyTimeSec) <= 0.45;
                        _lastSquadKeyIdx = idx;
                        _lastSquadKeyTimeSec = now;
                        if (!RecallControlGroup(idx, snap, allowSquadFallback: true))
                        {
                            var sqs = _world.GetFactionSquads(_localFaction);
                            var sq = ResolveSlotSquad(idx, sqs);
                            if (sq != null)
                            {
                                SelectSquad(sq.Id);
                                _audio.PlaySelectUnit();
                                if (snap)
                                {
                                    var lt = _world.GetUnit(sq.LieutenantUnitId);
                                    var pos = lt != null && lt.IsAlive ? lt.Position : sq.ZoneCenter;
                                    _camera.FocusWorldPosition(new Vector2(pos.X, pos.Y));
                                }
                            }
                        }
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                case Key.O:
                    if (_selectedUnitIds.Count > 1)
                    {
                        _groupFormation = _groupFormation switch { FormationKind.Line => FormationKind.Wedge, FormationKind.Wedge => FormationKind.Box, _ => FormationKind.Line };
                        _audio.PlayUiClick();
                        _hud.ShowToast($"Formation: {GameCatalog.GetFormationName(_groupFormation)}", new Color(0.56f, 0.92f, 1f));
                    }
                    else if (_selectedSquadId >= 0)
                    {
                        if (IsLanClient)
                        {
                            _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CycleFormation, EntityId = _selectedSquadId });
                            _audio.PlayUiClick();
                        }
                        else if (_world.CycleSquadFormation(_selectedSquadId))
                        {
                            var fsq = _world.GetSquad(_selectedSquadId);
                            _audio.PlayUiClick();
                            _hud.ShowToast($"Formation: {GameCatalog.GetFormationName(fsq?.Formation ?? FormationKind.Line)}", new Color(0.56f, 0.92f, 1f));
                        }
                    }
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.F6:
                    SelectAllCombatArmy();
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.Key5:
                case Key.Key0:
                    {
                        var cmdr = _world.GetCommander(_localFaction);
                        var cu = cmdr != null ? _world.GetUnit(cmdr.CommanderUnitId) : null;
                        if (cu != null && cu.IsAlive)
                        {
                            _camera.FocusWorldPosition(new Vector2(cu.Position.X, cu.Position.Y));
                            if (cu.SquadId >= 0) SelectSquad(cu.SquadId);
                            else SelectUnit(cu.Id);
                            _audio.PlaySelectUnit();
                        }
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                case Key.F1:
                case Key.F2:
                case Key.F3:
                    {
                        int hIdx = (int)key.Keycode - (int)Key.F1;
                        var heroes = _world.GetActiveHeroes(_localFaction);
                        if (hIdx >= 0 && hIdx < heroes.Count)
                        {
                            var h = heroes[hIdx];
                            _camera.FocusWorldPosition(new Vector2(h.Position.X, h.Position.Y));
                            SelectUnit(h.Id);
                            _audio.PlaySelectUnit();
                        }
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                case Key.F4:
                    if (_lan != null && _lan.IsConnectedMatch)
                    {
                        var cp = _camera.Position;
                        _lan.SendChatPing(new Vec2(cp.X, cp.Y), "Rally here!");
                        GetViewport().SetInputAsHandled();
                    }
                    break;
                case Key.F5:
                    if (_inMatch && !_inReplayMode && !_inMapEditor && !_lan.IsConnectedMatch)
                    {
                        SaveGameToSlot(1, silent: false);
                        GetViewport().SetInputAsHandled();
                    }
                    break;
                case Key.F9:
                    if (!_inReplayMode && !_inMapEditor && !_lan.IsConnectedMatch)
                    {
                        int qSlot = !string.IsNullOrWhiteSpace(_profile.LoadMatchSlot(1)) ? 1 : 0;
                        LoadGameFromSlot(qSlot);
                        GetViewport().SetInputAsHandled();
                    }
                    break;
                case Key.H:
                    {
                        var k = _world.GetKeep(_localFaction);
                        if (k != null && k.IsAlive)
                        {
                            _camera.FocusWorldPosition(new Vector2(k.Center.X, k.Center.Y));
                            SelectBuilding(k.Id);
                            _audio.PlaySelectBuilding(k.Type);
                        }
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                case Key.Space:
                    {
                        if (_hud.IsCutsceneVisible) { _hud.HideCutscene(); _audio.StopVoice(); GetViewport().SetInputAsHandled(); break; }
                        CycleAlertHistoryOrKeep();
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                case Key.Period:
                    CycleIdleWorkerWithFeedback();
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.Comma:
                case Key.F7:
                    CycleIdleCombatUnitWithFeedback();
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.Slash:
                    CycleProductionBuildingWithFeedback();
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.Tab:
                    {
                        // Classic RTS Subgroup Cycling inside multi-unit Warbands or mixed Companies (Shift+Tab reverses)
                        var activeIds = CollectActiveSelectionUnitIds();
                        var distinctTypes = new List<UnitType>();
                        var typeCounts = new Dictionary<UnitType, int>();
                        for (int ti = 0; ti < activeIds.Count; ti++)
                        {
                            var tu = _world.GetUnit(activeIds[ti]);
                            if (tu == null || !tu.IsAlive || tu.IsHiddenInside || tu.Faction != _localFaction) continue;
                            if (!typeCounts.ContainsKey(tu.Type)) distinctTypes.Add(tu.Type);
                            typeCounts[tu.Type] = typeCounts.TryGetValue(tu.Type, out int c) ? c + 1 : 1;
                        }
                        if (distinctTypes.Count >= 2)
                        {
                            int curIdx = _activeSubgroupType.HasValue ? distinctTypes.IndexOf(_activeSubgroupType.Value) : 0;
                            if (curIdx < 0) curIdx = 0;
                            int nextIdx = key.ShiftPressed ? (curIdx - 1 + distinctTypes.Count) % distinctTypes.Count : (curIdx + 1) % distinctTypes.Count;
                            _activeSubgroupType = distinctTypes[nextIdx];
                            _hud.SetActiveSubgroup(_activeSubgroupType);
                            _audio.PlayUiClick();
                            string sName = GameCatalog.GetUnit(_activeSubgroupType.Value).Name;
                            _hud.ShowToast($"Subgroup: {sName} (×{typeCounts[_activeSubgroupType.Value]}) [Tab]", new Color(0.56f, 0.88f, 1f));
                            GetViewport().SetInputAsHandled();
                            break;
                        }
                        var workers = new System.Collections.Generic.List<UnitEntity>();
                        for (int i = 0; i < _world.Units.Count; i++)
                        {
                            var u = _world.Units[i];
                            if (u.IsAlive && !u.IsHiddenInside && u.Faction == _localFaction && u.IsWorker)
                                workers.Add(u);
                        }
                        if (workers.Count > 0)
                        {
                            // Strictly prefer Idle workers first, then Auto, then busy
                            workers.Sort((a, b) =>
                            {
                                int sa = a.State == UnitState.Idle ? 0 : (a.AssignedDuty == WorkerDuty.Auto ? 1 : 2);
                                int sb = b.State == UnitState.Idle ? 0 : (b.AssignedDuty == WorkerDuty.Auto ? 1 : 2);
                                return sa != sb ? sa.CompareTo(sb) : a.Id.CompareTo(b.Id);
                            });
                            var pick = workers[_peasantCycleIdx % workers.Count];
                            _peasantCycleIdx = (_peasantCycleIdx + 1) % workers.Count;
                            _camera.FocusWorldPosition(new Vector2(pick.Position.X, pick.Position.Y));
                            SelectUnit(pick.Id);
                            _audio.PlayUnitSelectVoice(pick, 1);
                            if (pick.State == UnitState.Idle)
                                _hud.ShowToast($"Lazy {pick.Spec.Name} — Ready for work!", new Color(1f, 0.84f, 0.28f));
                        }
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                case Key.Z:
                    _renderer.ShowAllZones = !_renderer.ShowAllZones;
                    _audio.PlayUiClick();
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.M:
                    if (_selectedUnitIds.Count > 1 && _selectedSquadId < 0)
                    {
                        CancelPendingModes();
                        _pendingMoveUnitId = _selectedUnitIds[0];
                        _renderer.PendingMoveMode = true;
                        _audio.PlayUiClick();
                        _hud.SetModeBanner($"Tap map to move {_selectedUnitIds.Count} units");
                    }
                    else if (_selectedUnitId >= 0)
                    {
                        var u = _world.GetUnit(_selectedUnitId);
                        if (u != null && u.IsAlive)
                        {
                            CancelPendingModes();
                            _pendingMoveUnitId = u.Id;
                            _renderer.PendingMoveMode = true;
                            _audio.PlayUiClick();
                            _hud.SetModeBanner($"Tap map to move {u.DisplayName}");
                        }
                    }
                    else if (_selectedSquadId >= 0)
                    {
                        var sq = _world.GetSquad(_selectedSquadId);
                        if (sq != null)
                        {
                            CancelPendingModes();
                            _pendingMoveSquadId = sq.Id;
                            _renderer.PendingMoveMode = true;
                            _audio.PlayUiClick();
                            _hud.SetModeBanner($"Tap map to move {sq.Name}");
                        }
                    }
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.G:
                    if (_selectedSquadId >= 0)
                    {
                        var keepPos = _world.GetKeep(_localFaction)?.Center ?? Vec2.Zero;
                        if (IsLanClient) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SquadOrder, EntityId = _selectedSquadId, IntArg = (int)SquadOrderType.GuardCamp, X = keepPos.X, Y = keepPos.Y });
                        else _world.IssueSquadOrder(_selectedSquadId, SquadOrderType.GuardCamp, keepPos);
                        _audio.PlayOrderMove();
                        PlaySquadVoice(_selectedSquadId, "hold");
                        CancelPendingModes();
                    }
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.X:
                    if (_selectedSquadId >= 0)
                    {
                        CancelPendingModes();
                        _pendingOrderSquadId = _selectedSquadId;
                        _pendingOrderType = SquadOrderType.HoldZone;
                        _renderer.PendingZoneOrder = SquadOrderType.HoldZone;
                        _audio.PlayUiClick();
                        _hud.SetModeBanner("Tap map to set HoldZone");
                    }
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.F:
                    if (_selectedSquadId >= 0)
                    {
                        CancelPendingModes();
                        _pendingOrderSquadId = _selectedSquadId;
                        _pendingOrderType = SquadOrderType.HuntArea;
                        _renderer.PendingZoneOrder = SquadOrderType.HuntArea;
                        _audio.PlayUiClick();
                        _hud.SetModeBanner("Tap map to set HuntArea");
                    }
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.R:
                    if (_selectedBuildingId >= 0)
                    {
                        var b = _world.GetBuilding(_selectedBuildingId);
                        if (b != null && b.IsAlive && b.Faction == _localFaction && b.SupportsRallyPoint && b.IsConstructed)
                        {
                            CancelPendingModes();
                            _pendingRallyBuildingId = b.Id;
                            _renderer.PendingRallyBuildingId = b.Id;
                            _audio.PlayUiClick();
                            _hud.SetModeBanner($"Tap map to set {b.Spec.Name} Rally Point");
                        }
                    }
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.Q:
                    {
                        UnitEntity? readyCaster = null;
                        UnitEntity? cdCaster = null;
                        UnitEntity? readyHero = null;
                        UnitEntity? cdHero = null;
                        void InspectQ(UnitEntity? cu, bool onlySubgroup)
                        {
                            if (cu == null || !cu.IsAlive || cu.IsHiddenInside || cu.Faction != _localFaction) return;
                            if (onlySubgroup && _activeSubgroupType.HasValue && cu.Type != _activeSubgroupType.Value) return;
                            if (cu.IsHero) { if (cu.HeroSkillCooldown <= 0.05f) readyHero ??= cu; else cdHero ??= cu; }
                            else if (GameCatalog.HasSpecialSkill1(cu)) { if (cu.SpecialSkill1Cooldown <= 0.05f) readyCaster ??= cu; else cdCaster ??= cu; }
                        }
                        void ScanQ(bool onlySubgroup)
                        {
                            if (_selectedUnitIds.Count > 0) { for (int qi = 0; qi < _selectedUnitIds.Count; qi++) InspectQ(_world.GetUnit(_selectedUnitIds[qi]), onlySubgroup); }
                            else if (_selectedUnitId >= 0) InspectQ(_world.GetUnit(_selectedUnitId), onlySubgroup);
                            else if (_selectedSquadId >= 0)
                            {
                                var sq = _world.GetSquad(_selectedSquadId);
                                if (sq != null) { InspectQ(_world.GetUnit(sq.LieutenantUnitId), onlySubgroup); for (int qi = 0; qi < sq.MemberIds.Count; qi++) InspectQ(_world.GetUnit(sq.MemberIds[qi]), onlySubgroup); }
                            }
                        }
                        if (_activeSubgroupType.HasValue) ScanQ(onlySubgroup: true);
                        if (readyHero == null && readyCaster == null && cdHero == null && cdCaster == null) ScanQ(onlySubgroup: false);
                        if (readyHero != null || (readyCaster == null && cdHero != null))
                        {
                            var hero = readyHero ?? cdHero!;
                            if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CastSkill, EntityId = hero.Id, IntArg = 2 }); if (hero.HeroSkillCooldown <= 0.05f) _audio.PlayOrderAttack(); }
                            else if (_world.CastHeroSkill(hero.Id)) _audio.PlayOrderAttack();
                            else _hud.ShowToast(hero.HeroSkillCooldown > 0.05f ? $"{GameCatalog.GetHeroSkillName(hero.HeroLineage)} ready in {MathF.Ceiling(hero.HeroSkillCooldown)}s" : "No valid target in range", new Color(1f, 0.72f, 0.36f));
                        }
                        else if (readyCaster != null || cdCaster != null)
                        {
                            var selU = readyCaster ?? cdCaster!;
                            if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CastSkill, EntityId = selU.Id, IntArg = 0 }); PlaySpecialVoice(selU, 1); }
                            else if (_world.CastUnitSpecial1(selU.Id)) PlaySpecialVoice(selU, 1);
                            else _hud.ShowToast(selU.SpecialSkill1Cooldown > 0.05f ? $"{GameCatalog.GetSpecialSkill1Name(selU)} ready in {MathF.Ceiling(selU.SpecialSkill1Cooldown)}s" : "No valid target in range", new Color(1f, 0.72f, 0.36f));
                        }
                        else
                        {
                            var hero = GetActiveHotkeyHero();
                            if (hero != null)
                            {
                                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CastSkill, EntityId = hero.Id, IntArg = 2 }); if (hero.HeroSkillCooldown <= 0.05f) _audio.PlayOrderAttack(); }
                                else if (_world.CastHeroSkill(hero.Id)) _audio.PlayOrderAttack();
                                else _hud.ShowToast(hero.HeroSkillCooldown > 0.05f ? $"{GameCatalog.GetHeroSkillName(hero.HeroLineage)} ready in {MathF.Ceiling(hero.HeroSkillCooldown)}s" : "No valid target in range", new Color(1f, 0.72f, 0.36f));
                            }
                        }
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                case Key.E:
                    {
                        UnitEntity? readyCaster = null;
                        UnitEntity? cdCaster = null;
                        UnitEntity? readyHero = null;
                        UnitEntity? cdHero = null;
                        void InspectE(UnitEntity? cu, bool onlySubgroup)
                        {
                            if (cu == null || !cu.IsAlive || cu.IsHiddenInside || cu.Faction != _localFaction) return;
                            if (onlySubgroup && _activeSubgroupType.HasValue && cu.Type != _activeSubgroupType.Value) return;
                            if (cu.IsHero) { if (cu.HeroLevel >= 6 && cu.HeroUltCooldown <= 0.05f) readyHero ??= cu; else cdHero ??= cu; }
                            else if (GameCatalog.HasSpecialSkill2(cu)) { if (cu.SpecialSkill2Cooldown <= 0.05f) readyCaster ??= cu; else cdCaster ??= cu; }
                        }
                        void ScanE(bool onlySubgroup)
                        {
                            if (_selectedUnitIds.Count > 0) { for (int ei = 0; ei < _selectedUnitIds.Count; ei++) InspectE(_world.GetUnit(_selectedUnitIds[ei]), onlySubgroup); }
                            else if (_selectedUnitId >= 0) InspectE(_world.GetUnit(_selectedUnitId), onlySubgroup);
                            else if (_selectedSquadId >= 0)
                            {
                                var sq = _world.GetSquad(_selectedSquadId);
                                if (sq != null) { InspectE(_world.GetUnit(sq.LieutenantUnitId), onlySubgroup); for (int ei = 0; ei < sq.MemberIds.Count; ei++) InspectE(_world.GetUnit(sq.MemberIds[ei]), onlySubgroup); }
                            }
                        }
                        if (_activeSubgroupType.HasValue) ScanE(onlySubgroup: true);
                        if (readyHero == null && readyCaster == null && cdHero == null && cdCaster == null) ScanE(onlySubgroup: false);
                        if (readyHero != null || (readyCaster == null && cdHero != null))
                        {
                            var hero = readyHero ?? cdHero!;
                            if (hero.HeroLevel < 6) _hud.ShowToast($"Ultimate unlocks at Lv.6 ({hero.DisplayName} is Lv.{hero.HeroLevel})", new Color(1f, 0.72f, 0.36f));
                            else if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CastSkill, EntityId = hero.Id, IntArg = 3 }); if (hero.HeroUltCooldown <= 0.05f) _audio.PlayOrderAttack(); }
                            else if (_world.CastHeroUltimate(hero.Id)) _audio.PlayOrderAttack();
                            else _hud.ShowToast(hero.HeroUltCooldown > 0.05f ? $"{GameCatalog.GetHeroUltName(hero.HeroLineage)} ready in {MathF.Ceiling(hero.HeroUltCooldown)}s" : "No valid target in range", new Color(1f, 0.72f, 0.36f));
                        }
                        else if (readyCaster != null || cdCaster != null)
                        {
                            var selU = readyCaster ?? cdCaster!;
                            if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CastSkill, EntityId = selU.Id, IntArg = 1 }); PlaySpecialVoice(selU, 2); }
                            else if (_world.CastUnitSpecial2(selU.Id)) PlaySpecialVoice(selU, 2);
                            else _hud.ShowToast(selU.SpecialSkill2Cooldown > 0.05f ? $"{GameCatalog.GetSpecialSkill2Name(selU)} ready in {MathF.Ceiling(selU.SpecialSkill2Cooldown)}s" : "No valid target in range", new Color(1f, 0.72f, 0.36f));
                        }
                        else
                        {
                            var hero = GetActiveHotkeyHero();
                            if (hero != null)
                            {
                                if (hero.HeroLevel < 6) _hud.ShowToast($"Ultimate unlocks at Lv.6 ({hero.DisplayName} is Lv.{hero.HeroLevel})", new Color(1f, 0.72f, 0.36f));
                                else if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CastSkill, EntityId = hero.Id, IntArg = 3 }); if (hero.HeroUltCooldown <= 0.05f) _audio.PlayOrderAttack(); }
                                else if (_world.CastHeroUltimate(hero.Id)) _audio.PlayOrderAttack();
                                else _hud.ShowToast(hero.HeroUltCooldown > 0.05f ? $"{GameCatalog.GetHeroUltName(hero.HeroLineage)} ready in {MathF.Ceiling(hero.HeroUltCooldown)}s" : "No valid target in range", new Color(1f, 0.72f, 0.36f));
                            }
                        }
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                case Key.F8:
                    {
                        var ids = GetActiveOrderUnitIds();
                        if (ids.Count > 0)
                        {
                            if (IsLanClient) SendLanGroupCommand(NetCmdKind.HoldPosition, ids, Vec2.Zero);
                            else _world.IssueGroupHold(ids);
                            _audio.PlayUiClick();
                            _hud.ShowToast($"Hold Position ({ids.Count})", new Color(0.56f, 0.88f, 1f));
                        }
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                case Key.Backspace:
                    {
                        var ids = GetActiveOrderUnitIds();
                        if (ids.Count > 0)
                        {
                            if (IsLanClient) SendLanGroupCommand(NetCmdKind.Stop, ids, Vec2.Zero);
                            else _world.IssueGroupStop(ids);
                            _audio.PlayUiClick();
                            _hud.ShowToast($"Stop ({ids.Count})", new Color(0.92f, 0.78f, 0.44f));
                        }
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                case Key.P:
                    {
                        var kp = _world.GetKeep(_localFaction);
                        var pFs = _world.GetFaction(_localFaction);
                        bool isXenoP = pFs.Race == RaceId.XenoHive;
                        if (IsLanClient && kp != null)
                        {
                            var ut = kp.Type == BuildingType.Overhive ? UnitType.Drone : UnitType.Peasant;
                            _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.QueueUnit, IntArg = (int)ut });
                            _audio.PlayUiClick();
                        }
                        else if (_world.QueuePeasantAtAnyKeep(_localFaction))
                        {
                            _audio.PlayUiClick();
                            string msg = isXenoP ? "Drone queued at Overhive" : "Peasant queued at Keep";
                            _hud.ShowToast(msg, new Color(0.55f, 0.94f, 0.48f));
                        }
                        else
                        {
                            _audio.PlayError();
                            if (pFs.PopFree <= 0)
                            {
                                _audio.PlayHeraldVoice("pop_full");
                                _hud.ShowToast(isXenoP ? "Swarm Supply Full — morph a Brood Pit!" : "Population Full — build a Hovel!", new Color(1f, 0.42f, 0.30f));
                            }
                            else
                            {
                                _hud.ShowToast(isXenoP ? $"Need {GameCatalog.Drone.TrainCostOre} Ore (or free queue slot) for Drone!" : $"Need {GameCatalog.Peasant.TrainCostOre} Ore (or free queue slot) for Peasant!", new Color(1f, 0.56f, 0.32f));
                            }
                        }
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                case Key.B:
                    {
                        if (!ToggleSelectedLurkersBurrow(-1))
                        {
                            _hud.SelectTab(0);
                            _audio.PlayUiClick();
                        }
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                case Key.C:
                case Key.N:
                    {
                        int slot = key.Keycode == Key.C ? 0 : 1;
                        var hero = GetActiveHotkeyHero();
                        if (hero != null && slot < hero.Consumables.Count)
                        {
                            var ck = hero.Consumables[slot];
                            if (IsLanClient)
                            {
                                _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.UseConsumable, EntityId = hero.Id, IntArg = slot });
                                _audio.PlayUiClick();
                            }
                            else if (_world.UseHeroConsumable(hero.Id, slot))
                            {
                                _audio.PlayUiClick();
                                _hud.ShowToast($"Used {GameCatalog.GetConsumableName(ck)}!", new Color(0.46f, 0.96f, 0.62f));
                            }
                        }
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                case Key.T: _hud.SelectTab(1); _audio.PlayUiClick(); GetViewport().SetInputAsHandled(); break;
                case Key.Y: _hud.SelectTab(2); _audio.PlayUiClick(); GetViewport().SetInputAsHandled(); break;
                case Key.U: _hud.SelectTab(3); _audio.PlayUiClick(); GetViewport().SetInputAsHandled(); break;
                case Key.J: _hud.SelectTab(4); _audio.PlayUiClick(); GetViewport().SetInputAsHandled(); break;
                case Key.K:
                    if (_inMatch && _world != null)
                    {
                        Vector2 pingPos = _camera.ScreenToWorld(GetViewport().GetMousePosition());
                        if (_lan != null && _lan.IsConnectedMatch)
                        {
                            _lan.SendChatPing(new Vec2(pingPos.X, pingPos.Y), "Attention here!");
                        }
                        else
                        {
                            _renderer.SpawnCommandPing(pingPos, new Color(0.28f, 0.96f, 1f));
                            _hud.AddMinimapPing(new Vec2(pingPos.X, pingPos.Y), AlertCategory.Army);
                            _audio.PlayTacticalPing();
                            _hud.ShowToast("Tactical Ping!", new Color(0.36f, 0.96f, 1f));
                        }
                        GetViewport().SetInputAsHandled();
                    }
                    break;
                case Key.Quoteleft:
                case Key.Pause:
                    if (!_pauseMenuOpen && !_lan.IsConnectedMatch)
                    {
                        if (_world.SimSpeed > 0.01f) { _prePauseSpeed = _world.SimSpeed; _world.SimSpeed = 0f; _hud.ShowToast("Paused", new Color(1f, 0.86f, 0.36f)); }
                        else { _world.SimSpeed = _prePauseSpeed > 0.01f ? _prePauseSpeed : 1.0f; _hud.ShowToast($"Resumed ({_world.SimSpeed:0.#}×)", new Color(0.54f, 0.92f, 0.62f)); }
                        _audio.PlayUiClick();
                    }
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.Bracketleft:
                    if (!_lan.IsConnectedMatch)
                    {
                        float next = _world.SimSpeed >= 1.9f ? 1.5f : 1.0f;
                        _world.SimSpeed = next; _prePauseSpeed = next;
                        _hud.ShowToast($"Speed {next:0.#}×", new Color(0.82f, 0.90f, 1f));
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                    break;
                case Key.Bracketright:
                    if (!_lan.IsConnectedMatch)
                    {
                        float next = _world.SimSpeed < 1.25f ? 1.5f : 2.0f;
                        _world.SimSpeed = next; _prePauseSpeed = next;
                        _hud.ShowToast($"Speed {next:0.#}×", new Color(0.82f, 0.90f, 1f));
                        GetViewport().SetInputAsHandled();
                        break;
                    }
                    break;
                case Key.Equal:
                case Key.KpAdd:
                    _camera.AdjustZoom(1.15f);
                    GetViewport().SetInputAsHandled();
                    break;
                case Key.Minus:
                case Key.KpSubtract:
                    _camera.AdjustZoom(0.87f);
                    GetViewport().SetInputAsHandled();
                    break;
            }
        }

        private UnitEntity? GetActiveHotkeyHero()
        {
            if (_world == null) return null;
            if (_selectedUnitId >= 0)
            {
                var u = _world.GetUnit(_selectedUnitId);
                if (u != null && u.IsAlive && u.IsHero && u.Faction == _localFaction) return u;
            }
            for (int i = 0; i < _selectedUnitIds.Count; i++)
            {
                var u = _world.GetUnit(_selectedUnitIds[i]);
                if (u != null && u.IsAlive && u.IsHero && u.Faction == _localFaction) return u;
            }
            if (_selectedSquadId >= 0)
            {
                var sq = _world.GetSquad(_selectedSquadId);
                if (sq != null && sq.Faction == _localFaction)
                {
                    var lt = _world.GetUnit(sq.LieutenantUnitId);
                    if (lt != null && lt.IsAlive && lt.IsHero) return lt;
                    for (int i = 0; i < sq.MemberIds.Count; i++)
                    {
                        var m = _world.GetUnit(sq.MemberIds[i]);
                        if (m != null && m.IsAlive && m.IsHero) return m;
                    }
                }
            }
            var heroes = _world.GetActiveHeroes(_localFaction);
            return heroes.Count > 0 ? heroes[0] : null;
        }

        private List<int> GetActiveOrderUnitIds()
        {
            var ids = new List<int>();
            if (_world == null) return ids;
            if (_selectedUnitIds.Count > 0)
            {
                for (int i = 0; i < _selectedUnitIds.Count; i++)
                {
                    var u = _world.GetUnit(_selectedUnitIds[i]);
                    if (u != null && u.IsAlive && !u.IsHiddenInside && u.Faction == _localFaction) ids.Add(u.Id);
                }
            }
            else if (_selectedSquadId >= 0)
            {
                var sq = _world.GetSquad(_selectedSquadId);
                if (sq != null)
                {
                    var lt = _world.GetUnit(sq.LieutenantUnitId);
                    if (lt != null && lt.IsAlive && !lt.IsHiddenInside) ids.Add(lt.Id);
                    for (int i = 0; i < sq.MemberIds.Count; i++)
                    {
                        var m = _world.GetUnit(sq.MemberIds[i]);
                        if (m != null && m.IsAlive && !m.IsHiddenInside) ids.Add(m.Id);
                    }
                }
            }
            else if (_selectedUnitId >= 0)
            {
                var u = _world.GetUnit(_selectedUnitId);
                if (u != null && u.IsAlive && !u.IsHiddenInside && u.Faction == _localFaction) ids.Add(u.Id);
            }
            return ids;
        }

        private void SendLanGroupCommand(NetCmdKind kind, System.Collections.Generic.List<int> unitIds, Vec2 dest, int targetId = -1, int intArg = 0)
        {
            if (unitIds.Count == 0) return;
            int subOp = kind switch
            {
                NetCmdKind.MoveUnit => 0,
                NetCmdKind.AttackMove => 1,
                NetCmdKind.Patrol => 2,
                NetCmdKind.HoldPosition => 3,
                NetCmdKind.Stop => 4,
                NetCmdKind.EnqueueWaypoint => 5,
                NetCmdKind.AttackUnit => 6,
                NetCmdKind.AttackBuilding => 7,
                _ => -1
            };
            if (subOp >= 0)
            {
                int packed = subOp | (((int)_groupFormation & 0xF) << 8) | ((intArg & 0xF) << 12);
                _lan.SendCommandToHost(new NetCommandMsg
                {
                    Kind = NetCmdKind.GroupOrder,
                    TargetId = targetId,
                    IntArg = packed,
                    X = dest.X,
                    Y = dest.Y,
                    Text = string.Join(",", unitIds)
                });
                return;
            }
            for (int i = 0; i < unitIds.Count; i++)
                _lan.SendCommandToHost(new NetCommandMsg { Kind = kind, EntityId = unitIds[i], TargetId = targetId, IntArg = intArg, X = dest.X, Y = dest.Y });
        }

        public override void _Notification(int what)
        {
            bool isWeb = OperatingSystem.IsBrowser() || OS.HasFeature("web");
            if (what == NotificationApplicationPaused || (!isWeb && what == NotificationWMWindowFocusOut))
            {
                _hud?.ResetPinHold();
                _audio?.SetMuted(true);
                if (_profile?.Data.PauseOnUnfocus != false && _inMatch && !_inReplayMode && !_inMapEditor
                    && (_judge == null || !_judge.Active)
                    && (_lan == null || !_lan.IsConnectedMatch) && _world != null && _world.Status == MatchStatus.Playing && !_pauseMenuOpen)
                    SetPauseMenuOpen(true);
            }
            else if (what == NotificationApplicationResumed || what == NotificationWMWindowFocusIn)
                _audio?.SetMuted(false);
            else if (what == NotificationWMCloseRequest)
                FlushActiveMatchTelemetry(evaluateAndSave: true);
            else if (what == NotificationWMGoBackRequest && !_splash.IsPlaying)
                HandleBackOrMenuAction();
        }

        private bool HasPendingMode() =>
            _placingBuilding.HasValue
            || _pendingOrderType.HasValue
            || _pendingMoveUnitId >= 0
            || _pendingAttackMoveUnitId >= 0
            || _pendingPatrolUnitId >= 0
            || _pendingBombardUnitId >= 0
            || _pendingMoveSquadId >= 0
            || _pendingRallyBuildingId >= 0
            || _pendingAssignSquadId >= 0
            || _lassoModeEnabled;

        private bool _wasTacticallyPausedBeforeMenu;

        private void HandleBackOrMenuAction()
        {
            if (_hud.TryCloseInMatchChat()) return;
            if (_hud.IsCutsceneVisible) { _hud.HideCutscene(); _audio.StopVoice(); return; }
            if (_hud.IsRadialOrQuickMenuOpen) { _hud.HideRadialWheel(); return; }
            if (_hud.TryCloseTopModal()) return;
            if (_inMapEditor) { ExitMapEditorToTitle(); return; }
            if (_inReplayMode) { ExitReplayToTitle(); return; }
            if (!_inMatch || _world == null || _world.Status != MatchStatus.Playing) return;
            if (HasPendingMode()) { CancelPendingModes(); return; }
            if (_hud.IsHowToPlayVisible) { _hud.SetHowToPlayVisible(false); return; }
            SetPauseMenuOpen(!_pauseMenuOpen);
        }

        private void SetPauseMenuOpen(bool open)
        {
            if (_world == null || open == _pauseMenuOpen) return;
            _pauseMenuOpen = open;
            bool isLanLive = _lan != null && _lan.IsConnectedMatch;
            if (open)
            {
                if (!isLanLive)
                {
                    _wasTacticallyPausedBeforeMenu = _world.SimSpeed <= 0.01f;
                    _prePauseSpeed = _wasTacticallyPausedBeforeMenu ? 0f : _world.SimSpeed;
                    _world.SimSpeed = 0f;
                }
                _camera.InputEnabled = false;
            }
            else
            {
                if (!isLanLive) _world.SimSpeed = _wasTacticallyPausedBeforeMenu ? 0f : (_prePauseSpeed > 0.01f ? _prePauseSpeed : 1.0f);
                _camera.InputEnabled = _inMatch || _inReplayMode || _inMapEditor;
            }
            _hud.SetPauseMenuVisible(open, isLanLive);
        }

        private void ExecuteLocalCallToArms()
        {
            if (_world == null) return;
            if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CallToArms }); _audio.PlayUiClick(); return; }
            var fs = _world.GetFaction(_localFaction);
            if (fs.Race == RaceId.XenoHive)
            {
                _audio.PlayUiClick();
                _hud.ShowToast("Call to Arms is Iron Crown only — Overhive Drones fight automatically!", new Color(0.84f, 0.52f, 0.96f));
                return;
            }
            if (fs.CallToArmsCooldown > 0.05f)
            {
                _audio.PlayUiClick();
                _hud.ShowToast($"Call to Arms ready in {(int)MathF.Ceiling(fs.CallToArmsCooldown)}s", new Color(0.92f, 0.76f, 0.44f));
                return;
            }
            int n = _world.TriggerCallToArms(_localFaction);
            if (n > 0) { _audio.PlayOrderAttack(); _hud.ShowToast($"CALL TO ARMS! {n} Militia armed!", new Color(1f, 0.82f, 0.28f)); }
            else { _audio.PlayUiClick(); _hud.ShowToast("No nearby Peasants around Keep to arm as Militia", new Color(0.86f, 0.72f, 0.50f)); }
        }

        private void ExecuteLocalRepairAll()
        {
            if (_world == null) return;
            if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.RepairAll }); _audio.PlayUiClick(); return; }
            var fs = _world.GetFaction(_localFaction);
            if (fs.Race == RaceId.XenoHive)
            {
                _audio.PlayUiClick();
                _hud.ShowToast("Hive structures self-heal on Bio-Creep (or use Brood Queen Transfuse)", new Color(0.76f, 0.46f, 0.96f));
                return;
            }
            int n = _world.IssueRepairAll(_localFaction);
            if (n > 0) { _audio.PlayOrderMove(); _hud.ShowToast($"Repair crew dispatched ({n})!", new Color(0.48f, 0.82f, 1f)); }
            else
            {
                bool anyDamaged = false;
                for (int i = 0; i < _world.Buildings.Count; i++)
                {
                    var b = _world.Buildings[i];
                    if (b.IsAlive && b.IsConstructed && b.Faction == _localFaction && b.HpRatio < 0.999f)
                    {
                        anyDamaged = true;
                        break;
                    }
                }
                _audio.PlayUiClick();
                _hud.ShowToast(anyDamaged ? "No free Peasants available to repair" : "All structures are at full integrity", new Color(0.76f, 0.82f, 0.88f));
            }
        }

        private void WireHudEvents()
        {
            _hud.OnStartMatch += StartNewMatch;
            _hud.OnSkipCutscene += () => _audio.StopVoice();
            _hud.OnToggleMutator += flag =>
            {
                _selectedMutators ^= flag;
                _profile.Data.LastMutators = (int)_selectedMutators;
                _profile.Save();
                _hud.SetSelectedMutators(_selectedMutators);
                _audio.PlayUiClick();
            };
            _hud.OnPickSurvivalBlessing += kind =>
            {
                if (_world != null && _world.ApplySurvivalBlessing(kind))
                {
                    var m = SimulationWorld.GetBlessingMeta(kind);
                    _hud.ShowToast($"BLESSING: {m.Title}!", new Color(1f, 0.86f, 0.34f));
                }
            };
            _hud.OnRestartCurrentMode += RestartCurrentMode;
            _hud.SetOpenCampaignHandler(() => _hud.ShowCampaignModal(_profile.Data));
            _hud.OnToggleColorblind += () =>
            {
                _profile.Data.ColorblindMode = !_profile.Data.ColorblindMode;
                _profile.Save();
                SyncProfileCosmeticsAndVisuals();
                _hud.SyncMasteryArmory(_profile.Data);
                _audio.PlayUiClick();
                _hud.ShowToast(_profile.Data.ColorblindMode ? "Colorblind Palette: Cyan/Amber" : "Standard Palette: Blue/Red", new Color(0.56f, 0.90f, 1f));
            };
            _hud.OnUiScalePctChanged += pct =>
            {
                _profile.Data.HudScalePct = UiScalePolicy.SnapScalePct(pct);
                _profile.Save();
                ApplyResponsiveUiScale();
                _hud.SyncMasteryArmory(_profile.Data);
                _audio.PlayUiClick();
            };
            _hud.OnCycleUiLayoutOverride += () =>
            {
                _profile.Data.UiLayoutOverride = (_profile.Data.UiLayoutOverride + 1) % 3;
                _profile.Data.CompactHudMode = _profile.Data.UiLayoutOverride == 1;
                _profile.Save();
                ApplyResponsiveUiScale();
                _hud.SyncMasteryArmory(_profile.Data);
                _audio.PlayUiClick();
                string lbl = _profile.Data.UiLayoutOverride switch { 1 => "Compact (Phone)", 2 => "Full (Desktop)", _ => "Auto (Screen Size)" };
                _hud.ShowToast($"UI Layout: {lbl}", new Color(0.68f, 0.92f, 1f));
            };
            _hud.OnToggleSubtitles += () =>
            {
                _profile.Data.SubtitlesEnabled = !_profile.Data.SubtitlesEnabled;
                _profile.Save();
                if (!_profile.Data.SubtitlesEnabled) _hud.ClearSubtitle();
                _hud.SyncMasteryArmory(_profile.Data);
                _hud.ShowToast(_profile.Data.SubtitlesEnabled ? "Voice Subtitles: ON" : "Voice Subtitles: OFF", new Color(0.76f, 0.92f, 1f));
                _audio.PlayUiClick();
            };
            _hud.IsVoiceLoadingCheck = _audio.IsWebVoiceLoading;
            _hud.OnCycleShakeScale += () =>
            {
                _profile.Data.ShakeScalePct = _profile.Data.ShakeScalePct switch { 100 => 50, 50 => 0, _ => 100 };
                _camera.ShakeScale = _profile.Data.ShakeScalePct / 100f;
                _profile.Save();
                _hud.SyncMasteryArmory(_profile.Data);
                _audio.PlayUiClick();
            };
            _hud.OnCycleTouchPanSensitivity += () =>
            {
                _profile.Data.TouchPanSensitivityPct = _profile.Data.TouchPanSensitivityPct switch { 0 => 50, 50 => 65, 65 => 80, 80 => 100, 100 => 125, _ => 0 };
                _camera.TouchPanSensitivity = _profile.Data.TouchPanSensitivityPct / 100f;
                _profile.Save();
                _hud.SyncMasteryArmory(_profile.Data);
                string lbl = _profile.Data.TouchPanSensitivityPct <= 0 ? "Auto (62% PC/ROG, 100% Mobile)" : $"{_profile.Data.TouchPanSensitivityPct}%";
                _hud.ShowToast($"Touch Pan Sensitivity: {lbl}", new Color(0.68f, 0.90f, 1f));
                _audio.PlayUiClick();
            };
            _hud.OnOpenMedals += () =>
            {
                _hud.ShowMedalsSummary(_profile.Data);
                _audio.PlayUiClick();
            };
            _hud.OnReplayToggleFollow += () =>
            {
                _replayAutoFollow = !_replayAutoFollow;
                _hud.SetReplayFollowLabel(_replayAutoFollow);
                _audio.PlayUiClick();
            };
            _hud.OnSelectCampaignDifficulty += diff => { _profile.Data.CampaignDifficulty = (int)diff; _profile.Save(); _audio.PlayUiClick(); };
            _hud.OnCycleHeroAura += () =>
            {
                int prevAura = _profile.Data.SelectedHeroAura;
                for (int step = 1; step <= 4; step++)
                {
                    int next = (_profile.Data.SelectedHeroAura + step) % 4;
                    if (_profile.Data.IsAuraUnlocked(next)) { _profile.Data.SelectedHeroAura = next; break; }
                }
                _profile.Save();
                _renderer.CosmeticHeroAura = _profile.Data.SelectedHeroAura;
            _renderer.CosmeticHeroSkin = _profile.Data.SelectedHeroSkin;
                _hud.SyncMasteryArmory(_profile.Data);
                if (_profile.Data.SelectedHeroAura == prevAura)
                    _hud.ShowToast("Earn 3 Campaign Stars to unlock Solar Halo!", new Color(1f, 0.84f, 0.34f));
                _audio.PlayUiClick();
            };
            _hud.OnCycleKeepBanner += () =>
            {
                int prevBanner = _profile.Data.SelectedKeepBanner;
                for (int step = 1; step <= 4; step++)
                {
                    int next = (_profile.Data.SelectedKeepBanner + step) % 4;
                    if (_profile.Data.IsBannerUnlocked(next)) { _profile.Data.SelectedKeepBanner = next; break; }
                }
                _profile.Save();
                _renderer.CosmeticKeepBanner = _profile.Data.SelectedKeepBanner;
                _hud.SyncMasteryArmory(_profile.Data);
                if (_profile.Data.SelectedKeepBanner == prevBanner)
                    _hud.ShowToast("Win 2 battles to unlock Gilded Sun Banner!", new Color(1f, 0.84f, 0.34f));
                _audio.PlayUiClick();
            };
            _hud.OnCycleHeroSkin += () =>
            {
                int prevSkin = _profile.Data.SelectedHeroSkin;
                for (int step = 1; step <= 5; step++)
                {
                    int next = (_profile.Data.SelectedHeroSkin + step) % 5;
                    if (_profile.Data.IsHeroSkinUnlocked(next)) { _profile.Data.SelectedHeroSkin = next; break; }
                }
                _profile.Save();
                _renderer.CosmeticHeroSkin = _profile.Data.SelectedHeroSkin;
                _hud.SyncMasteryArmory(_profile.Data);
                if (_profile.Data.SelectedHeroSkin == prevSkin)
                    _hud.ShowToast("Earn 3 Campaign Stars or 2 Wins to unlock Royal Sunforged!", new Color(1f, 0.84f, 0.34f));
                _audio.PlayUiClick();
            };
            _hud.OnStartCampaignMission += StartCampaignMission;
            _hud.OnNextMission += () =>
            {
                if (_world == null) return;
                if (_world.IsTutorialMode) { _hud.OpenMissionBriefing(1); return; }
                if (_world.ActiveMissionId <= 0) return;
                if (_world.ActiveMissionId != 8 && _world.ActiveMissionId < CampaignCatalog.Missions.Length)
                    _hud.OpenMissionBriefing(_world.ActiveMissionId + 1);
                else if (_world.ActiveMissionId == 8)
                    _hud.OpenMissionBriefing(9);
                else if (_world.ActiveMissionId == 16)
                    _hud.OpenMissionBriefing(1);
            };
            _hud.OnClickMissionPill += FocusMissionOrSideQuest;
            _hud.OnCallSurvivalWaveEarly += () =>
            {
                if (_world != null && _world.CallNextSurvivalWaveEarly())
                {
                    _audio.PlayOrderHorn();
                    _hud.ShowToast($"Next Wave Incoming ({_world.GetNextSurvivalWaveTheme()}) — +50 Bonus Ore!", new Color(1f, 0.82f, 0.30f));
                }
            };
            _hud.OnHostLanMatch += port =>
            {
                var pRace = (RaceId)Math.Clamp(_profile.Data.LastPlayerRace, 0, 1);
                var preset = (MapPreset)Math.Clamp(_profile.Data.LastMapPreset, 0, WorldMap.PresetCount - 1);
                _lan.HostMatch(port, pRace, preset);
            };
            _hud.OnJoinLanMatch += (ip, port) =>
            {
                var pRace = (RaceId)Math.Clamp(_profile.Data.LastPlayerRace, 0, 1);
                _lan.JoinMatch(ip, port, pRace, asSpectator: false);
            };
            _hud.OnJoinLanSpectate += (ip, port) =>
            {
                var pRace = (RaceId)Math.Clamp(_profile.Data.LastPlayerRace, 0, 1);
                _lan.JoinMatch(ip, port, pRace, asSpectator: true);
            };
            _hud.OnLanToggleReady += () => _lan.ToggleReady();
            _hud.OnLanHostLaunch += () => _lan.HostLaunchMatch();
            _hud.OnLanSendChat += msg => _lan.SendChatMessage(msg);
            _hud.OnCancelLanMatch += () =>
            {
                _lan.Disconnect();
                _hud.SetLanLobbyControls(false, false, false, false);
                _hud.SetSpectatorMode(false);
            };
            _hud.OnOpenReplay += () => OpenReplayTheater(null);
            _hud.OnReplayPlayPause += () =>
            {
                if (_replayPlayer == null) return;
                if (!_replayPlayer.Playing && _replayPlayer.CurrentTime >= _replayPlayer.Duration - 0.05f && _world != null)
                {
                    _replayPlayer.Seek(_replayPlayer.StartTime, _world);
                    _renderer.ClearTransientFx();
                }
                _replayPlayer.Playing = !_replayPlayer.Playing;
            };
            _hud.OnReplayCycleSpeed += () =>
            {
                if (_replayPlayer == null) return;
                _replayPlayer.Speed = _replayPlayer.Speed < 0.75f ? 1.0f : (_replayPlayer.Speed < 1.5f ? 2.0f : (_replayPlayer.Speed < 3.0f ? 4.0f : 0.5f));
                _audio.PlayUiClick();
            };
            _hud.OnReplaySeek += sec => { if (_replayPlayer != null && _world != null) { _replayPlayer.Seek(sec, _world); _renderer.ClearTransientFx(); } };
            _hud.OnReplayNextBookmark += () =>
            {
                if (_replayPlayer == null || _world == null) return;
                var bm = _replayPlayer.NextBookmark();
                if (bm == null) return;
                _replayPlayer.Seek(bm.TimeSec, _world);
                _renderer.ClearTransientFx();
                _camera.FocusWorldPosition(new Vector2(bm.X, bm.Y));
                _hud.ShowToast($"Bookmark: {bm.Label}", new Color(1f, 0.86f, 0.34f));
            };
            _hud.OnExitReplay += ExitReplayToTitle;
            _hud.OnReplayCycleFog += () =>
            {
                _replayFogMode = (_replayFogMode + 1) % 3;
                _hud.SetReplayFogModeLabel(_replayFogMode);
                if (_replayPlayer != null) _replayPlayer.AutoRevealFog = _replayFogMode == 0;
                _audio.PlayUiClick();
                if (_world != null)
                {
                    if (_replayFogMode == 0) { _renderer.LocalFaction = FactionId.Player; _hud.LocalFaction = FactionId.Player; _world.Map.RevealAll(); }
                    else
                    {
                        var rf = _replayFogMode == 1 ? FactionId.Player : FactionId.Enemy;
                        _renderer.LocalFaction = rf;
                        _hud.LocalFaction = rf;
                        _world.Map.ResetFog();
                        _world.UpdateFogOfWar(rf);
                    }
                }
                SyncRevealAllUnits();
                _audio.PlayUiClick();
            };
            _hud.OnMapEditorUndo += () =>
            {
                if (!_inMapEditor || _world == null) return;
                _hud.ClearMapEditorCodeFocus();
                if (_world.Map.UndoEditorStroke()) { _hud.SetMapEditorCode(_world.Map.EncodeCustomMapCode()); SyncMapEditorUndoRedoUi(); _hud.ShowToast("Undid last edit", new Color(0.96f, 0.86f, 0.44f)); _audio.PlayUiClick(); }
                else { _audio.PlayError(); _hud.ShowToast("Nothing to undo", new Color(0.76f, 0.78f, 0.84f)); }
            };
            _hud.OnMapEditorRedo += () =>
            {
                if (!_inMapEditor || _world == null) return;
                _hud.ClearMapEditorCodeFocus();
                if (_world.Map.RedoEditorStroke()) { _hud.SetMapEditorCode(_world.Map.EncodeCustomMapCode()); SyncMapEditorUndoRedoUi(); _hud.ShowToast("Redid edit", new Color(0.54f, 0.92f, 0.74f)); _audio.PlayUiClick(); }
                else { _audio.PlayError(); _hud.ShowToast("Nothing to redo", new Color(0.76f, 0.78f, 0.84f)); }
            };
            _hud.OnMapEditorStampSelect += kind =>
            {
                _editorStampKind = _editorStampKind == kind ? -1 : kind;
                _hud.SetActiveEditorStamp(_editorStampKind);
                string nm = kind == 0 ? "Healing Fountain" : (kind == 1 ? "Merchant Camp" : "Starwarden Relay");
                _hud.ShowToast(_editorStampKind >= 0 ? $"Stamp Mode: {nm} (tap map)" : "Stamp Mode Off (terrain brush)", new Color(0.56f, 0.90f, 1f));
                _audio.PlayUiClick();
            };
            _hud.OnOpenMapEditor += OpenMapEditor;
            _hud.OnStartSurvival += StartSurvivalMatch;
            _hud.OnStartTutorial += StartTutorialMatch;
            _hud.OnPlayLoreVoice += id => { _audio.PlayLoreVoice(id); ShowLoreSubtitleIfEnabled(id); };
            _hud.OnStopLoreVoice += () => { _audio.StopVoice(); _hud.ClearSubtitle(); };
            _hud.OnOpenSaveLoad += allowSave =>
            {
                bool canSave = allowSave && _inMatch && !_inReplayMode && !_inMapEditor && !_lan.IsConnectedMatch && _world != null && _world.Status == MatchStatus.Playing;
                _hud.ShowSaveLoadModal(_profile.ListSaveSlotMetas(), canSave);
            };
            _hud.OnSaveSlot += slot =>
            {
                if (SaveGameToSlot(slot, silent: false))
                    _hud.RefreshSaveLoadSlots(_profile.ListSaveSlotMetas());
            };
            _hud.OnLoadSlot += slot =>
            {
                if (LoadGameFromSlot(slot))
                    _hud.CloseSaveLoadModal();
            };
            _hud.OnDeleteSlot += slot =>
            {
                _profile.DeleteMatchSlot(slot);
                _hud.RefreshSaveLoadSlots(_profile.ListSaveSlotMetas());
                _hud.ShowToast(slot == 0 ? "Auto-Save deleted." : $"Slot {slot} deleted.", new Color(0.86f, 0.72f, 0.56f));
            };
            _hud.OnSelectDoctrine += doc =>
            {
                _profile.Data.LastDoctrine = (int)doc;
                _profile.Save();
                _hud.SyncTitleConfig(_profile.Data);
            };
            _hud.OnToggleLassoMode += _ =>
            {
                _lassoModeEnabled = !_lassoModeEnabled;
                _camera.LassoModeEnabled = _lassoModeEnabled;
                _hud.SetLassoActive(_lassoModeEnabled);
                _hud.ShowToast(_lassoModeEnabled ? "Drag-Box Selection ON" : "Drag-Box Selection OFF", new Color(0.56f, 0.94f, 0.68f));
            };
            _hud.OnBeginAttackMoveUnit += uid =>
            {
                if (_world == null) return;
                CancelPendingModes();
                _pendingAttackMoveUnitId = uid;
                _renderer.PendingMoveMode = true;
                _renderer.PendingOrderCursor = PendingOrderCursorKind.AttackMove;
                _audio.PlayUiClick();
                _hud.SetModeBanner("Tap map to Attack-Move [V]");
            };
            _hud.OnBeginPatrolUnit += uid =>
            {
                if (_world == null) return;
                CancelPendingModes();
                _pendingPatrolUnitId = uid;
                _renderer.PendingMoveMode = true;
                _renderer.PendingOrderCursor = PendingOrderCursorKind.Patrol;
                _audio.PlayUiClick();
                _hud.SetModeBanner("Tap map to set Patrol route [L]");
            };
            _hud.OnBeginBombardUnit += uid =>
            {
                if (_world == null) return;
                CancelPendingModes();
                _pendingBombardUnitId = uid;
                _renderer.PendingMoveMode = true;
                _renderer.PendingOrderCursor = PendingOrderCursorKind.Bombard;
                _audio.PlayUiClick();
                _hud.SetModeBanner("Tap ground to Bombard with splash");
            };
            _hud.OnSelectAllArmy += SelectAllCombatArmy;
            _hud.OnRallyAllForces += () => RallyCombatForces(unassignedOnly: false);
            _hud.OnRallyUnassignedForces += () => RallyCombatForces(unassignedOnly: true);
            _hud.OnCycleIdleArmy += CycleIdleCombatUnitWithFeedback;
            _hud.OnRequestUnitsCommandMenu += SelectDefaultUnitsForCommandMenu;
            _hud.OnGroupAttackMove += () =>
            {
                if (_world == null || _selectedUnitIds.Count == 0) return;
                CancelPendingModes();
                _pendingAttackMoveUnitId = _selectedUnitIds[0];
                _renderer.PendingMoveMode = true;
                _renderer.PendingOrderCursor = PendingOrderCursorKind.AttackMove;
                _audio.PlayUiClick();
                _hud.SetModeBanner($"Tap map to Attack-Move ({_selectedUnitIds.Count} units) [V]");
            };
            _hud.OnGroupCycleFormation += () =>
            {
                _groupFormation = _groupFormation switch { FormationKind.Line => FormationKind.Wedge, FormationKind.Wedge => FormationKind.Box, _ => FormationKind.Line };
                _hud.GroupFormation = _groupFormation;
                if (_selectedUnitIds.Count > 0) _audio.PlayOrderMove(); else _audio.PlayUiClick();
                _hud.ShowToast($"Formation: {GameCatalog.GetFormationName(_groupFormation)}", new Color(0.56f, 0.92f, 1f));
                SyncSelectionToViews();
            };
            _hud.OnGroupHold += () =>
            {
                if (_world == null || _selectedUnitIds.Count == 0) return;
                if (IsLanClient)
                {
                    foreach (var uid in _selectedUnitIds)
                        _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.HoldPosition, EntityId = uid });
                    _audio.PlayOrderMove();
                    _hud.ShowToast($"Holding position ({_selectedUnitIds.Count} units)", new Color(0.56f, 0.88f, 1f));
                    return;
                }
                int n = _world.IssueGroupHold(_selectedUnitIds);
                _audio.PlayOrderMove();
                var leadH = _world.GetUnit(_selectedUnitIds[0]);
                if (leadH != null) _audio.PlayUnitOrderVoice(leadH, "hold");
                _hud.ShowToast($"Holding position ({n} units)", new Color(0.56f, 0.88f, 1f));
            };
            _hud.OnHoldUnit += uid =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.HoldPosition, EntityId = uid });
                    _audio.PlayOrderMove();
                    _hud.ShowToast("Holding position", new Color(0.56f, 0.88f, 1f));
                    return;
                }
                int n = _world.IssueGroupHold(new[] { uid });
                if (n <= 0) return;
                _audio.PlayOrderMove();
                var u = _world.GetUnit(uid);
                if (u != null) _audio.PlayUnitOrderVoice(u, "hold");
                _hud.ShowToast(u != null ? $"{u.DisplayName}: Defending" : "Holding position", new Color(0.56f, 0.88f, 1f));
            };
            _hud.OnStopUnit += uid =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.Stop, EntityId = uid });
                    _audio.PlayUiClick();
                    _hud.ShowToast("Stopped", new Color(0.86f, 0.88f, 0.94f));
                    return;
                }
                int n = _world.IssueGroupStop(new[] { uid });
                if (n <= 0) return;
                _audio.PlayUiClick();
                var u = _world.GetUnit(uid);
                _hud.ShowToast(u != null ? $"{u.DisplayName}: Stopped" : "Stopped", new Color(0.86f, 0.88f, 0.94f));
            };
            _hud.OnGroupStop += () =>
            {
                if (_world == null || _selectedUnitIds.Count == 0) return;
                if (IsLanClient)
                {
                    foreach (var uid in _selectedUnitIds)
                        _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.Stop, EntityId = uid });
                    _audio.PlayUiClick();
                    _hud.ShowToast($"Stopped ({_selectedUnitIds.Count} units)", new Color(0.86f, 0.88f, 0.94f));
                    return;
                }
                int n = _world.IssueGroupStop(_selectedUnitIds);
                _audio.PlayUiClick();
                _hud.ShowToast($"Stopped ({n} units)", new Color(0.86f, 0.88f, 0.94f));
            };
            _hud.OnChooseHeroTalent += (hid, tal) =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.ChooseHeroTalent, EntityId = hid, IntArg = (int)tal });
                    _audio.PlayUiClick();
                    return;
                }
                if (_world.ChooseHeroTalent(hid, tal))
                {
                    _audio.PlayTalentUnlock();
                    var th = _world.GetUnit(hid);
                    if (th != null)
                    {
                        _renderer.SpawnCommandPing(new Vector2(th.Position.X, th.Position.Y), new Color(1f, 0.88f, 0.30f));
                        bool isXenoT = _world.GetFaction(_localFaction).Race == RaceId.XenoHive;
                        _hud.ShowToast($"{th.DisplayName}: {GameCatalog.GetTalentName(tal)} unlocked!", isXenoT ? new Color(0.76f, 0.98f, 0.48f) : new Color(1f, 0.88f, 0.34f));
                    }
                }
            };
            _hud.OnCycleSquadFormation += sqId =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CycleFormation, EntityId = sqId });
                    _audio.PlayUiClick();
                    return;
                }
                if (_world.CycleSquadFormation(sqId))
                {
                    var sq = _world.GetSquad(sqId);
                    _audio.PlayUiClick();
                    _hud.ShowToast($"Formation: {GameCatalog.GetFormationName(sq?.Formation ?? FormationKind.Line)}", new Color(0.56f, 0.92f, 1f));
                }
            };
            _hud.OnTapControlGroupPin += (idx, forceBind) =>
            {
                if (_world == null) return;
                double tnow = Time.GetTicksMsec() * 0.001;
                var squads = _world.GetFactionSquads(_localFaction);
                var cg = _controlGroups[idx];
                // Check if player currently has combat units selected that could form/join a Group (Company)
                var selCombatIds = new List<int>();
                if (_selectedUnitIds.Count > 0)
                {
                    for (int i = 0; i < _selectedUnitIds.Count; i++)
                    {
                        var cu = _world.GetUnit(_selectedUnitIds[i]);
                        if (cu != null && cu.IsAlive && !cu.IsHiddenInside && cu.Faction == _localFaction && cu.IsCombatUnit && !cu.IsWorker)
                            selCombatIds.Add(cu.Id);
                    }
                }
                else if (_selectedUnitId >= 0)
                {
                    var cu = _world.GetUnit(_selectedUnitId);
                    if (cu != null && cu.IsAlive && !cu.IsHiddenInside && cu.Faction == _localFaction && cu.IsCombatUnit && !cu.IsWorker)
                        selCombatIds.Add(cu.Id);
                }

                // 1. Prune stale custom pins first so HUD pins & keyboard [1..4] always stay 100% in sync!
                cg.UnitIds.RemoveAll(id => { var u = _world.GetUnit(id); return u == null || !u.IsAlive; });
                if (cg.BuildingId >= 0) { var bd = _world.GetBuilding(cg.BuildingId); if (bd == null || !bd.IsAlive) cg.BuildingId = -1; }
                if (cg.SquadId >= 0 && _world.GetSquad(cg.SquadId) == null) cg.SquadId = -1;

                // Existing Company in slot idx (assign sequentially into non-custom slots so Ctrl+1..4 never shadows a Company!)
                var targetSq = ResolveSlotSquad(idx, squads);
                if (targetSq != null)
                {
                    // Force-bind (Shift+Tap / Right-click) with combat units selected -> ADD them directly into this Group!
                    if (forceBind && selCombatIds.Count > 0)
                    {
                        if (IsLanClient)
                        {
                            _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 2, TargetId = targetSq.Id, Text = FormatUnitIdsCsv(selCombatIds) });
                            _audio.PlayOrderHorn();
                            return;
                        }
                        int added = _world.AssignUnitsToSquad(_localFaction, selCombatIds, targetSq.Id);
                        if (added > 0)
                        {
                            Color sc = WorldRenderer.GetSquadColor(targetSq.ColorIndex, _profile.Data.ColorblindMode);
                            _audio.PlayOrderHorn();
                            _hud.ShowToast($"Added {added} troop{(added == 1 ? "" : "s")} -> Group {idx + 1} ({targetSq.Name})", sc);
                            SelectSquad(targetSq.Id);
                            SyncControlGroupPinsToHud();
                            return;
                        }
                    }
                    bool snapSq = _lastSquadKeyIdx == idx && (tnow - _lastSquadKeyTimeSec) <= 0.45;
                    _lastSquadKeyIdx = idx;
                    _lastSquadKeyTimeSec = tnow;
                    SelectSquad(targetSq.Id);
                    _audio.PlaySelectUnit();
                    if (snapSq)
                    {
                        var lt = _world.GetUnit(targetSq.LieutenantUnitId);
                        Vec2 focus = lt != null && lt.IsAlive ? lt.Position : targetSq.ZoneCenter;
                        _camera.FocusWorldPosition(new Vector2(focus.X, focus.Y));
                    }
                    return;
                }

                // 2. Empty Company slot + combat units selected -> 1-TAP FORM NEW GROUP (real Company with badges & banner)!
                if (cg.IsEmpty && selCombatIds.Count > 0 && squads.Count < 4)
                {
                    if (IsLanClient)
                    {
                        _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 1, Text = FormatUnitIdsCsv(selCombatIds) });
                        _audio.PlayOrderHorn();
                        return;
                    }
                    var newSq = _world.FormCompanyFromUnits(_localFaction, selCombatIds, out int cnt);
                    if (newSq != null)
                    {
                        Color sc = WorldRenderer.GetSquadColor(newSq.ColorIndex, _profile.Data.ColorblindMode);
                        _audio.PlayOrderHorn();
                        _renderer.SpawnCommandPing(new Vector2(newSq.ZoneCenter.X, newSq.ZoneCenter.Y), sc);
                        int grpNum = _world.GetFactionSquads(_localFaction).Count;
                        _hud.ShowToast($"Group {grpNum} ({newSq.Name}) formed with {cnt} troop{(cnt == 1 ? "" : "s")}! Tap [{grpNum}] anytime.", sc);
                        SelectSquad(newSq.Id);
                        SyncControlGroupPinsToHud();
                        return;
                    }
                }

                // 3. Fallback: classic Control Group pin (Buildings, Workers, or custom Ctrl+1..4 binds)
                if (forceBind && !cg.IsEmpty && (_selectedUnitIds.Count > 0 || _selectedUnitId >= 0))
                {
                    AppendToControlGroup(idx);
                    return;
                }
                if (forceBind || (cg.IsEmpty && (_selectedUnitIds.Count > 0 || _selectedUnitId >= 0 || _selectedBuildingId >= 0 || _selectedSquadId >= 0)))
                {
                    BindControlGroup(idx);
                    return;
                }
                if (cg.IsEmpty)
                {
                    _hud.ShowToast($"Select combat units first, then tap [{idx + 1}+] to form Group {idx + 1}!", new Color(0.96f, 0.84f, 0.42f));
                    return;
                }
                bool snap = _lastSquadKeyIdx == idx && (tnow - _lastSquadKeyTimeSec) <= 0.45;
                _lastSquadKeyIdx = idx;
                _lastSquadKeyTimeSec = tnow;
                RecallControlGroup(idx, snap, allowSquadFallback: false);
            };
            _hud.OnBuyMerchantItem += (hid, item) =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.BuyMerchantItem, EntityId = hid, IntArg = (int)item });
                    _audio.PlayUiClick();
                    return;
                }
                if (_world.BuyMerchantItem(hid, item))
                {
                    _audio.PlayMerchantPurchase();
                    string extra = item == MerchantItemKind.OrbOfVenom ? " (equipped)" : " [C/N to use]";
                    _hud.ShowToast($"Bought {GameCatalog.GetMerchantItemName(item)}{extra}!", new Color(0.46f, 0.94f, 0.56f));
                }
                else
                    _hud.ShowToast("Need Merchant proximity, Ore & free Hero slot!", new Color(1f, 0.44f, 0.36f));
            };
            _hud.OnHireMercenary += (uid, kind) =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.HireMercenary, EntityId = uid, IntArg = (int)kind }); _audio.PlayUiClick(); return; }
                if (_world.HireMercenary(uid, kind, _localFaction))
                {
                    _audio.PlayMerchantPurchase();
                    _hud.ShowToast($"Hired {SimulationWorld.GetMercenarySpec(kind).Name}!", new Color(1f, 0.84f, 0.34f));
                }
                else _hud.ShowToast(_world.GetFaction(_localFaction).Race == RaceId.XenoHive ? "Need more Ore, Supply, or Mercenary stock" : "Need more Ore, Pop, or Mercenary stock", new Color(0.94f, 0.62f, 0.38f));
            };
            _hud.OnUseHeroConsumable += (hid, slot) =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.UseConsumable, EntityId = hid, IntArg = slot });
                    _audio.PlayUiClick();
                    return;
                }
                var h = _world.GetUnit(hid);
                string nm = (h != null && slot >= 0 && slot < h.Consumables.Count) ? GameCatalog.GetConsumableName(h.Consumables[slot]) : "Item";
                if (_world.UseHeroConsumable(hid, slot))
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast($"Used {nm}!", new Color(0.48f, 0.96f, 0.62f));
                }
            };
            _hud.OnDropHeroRelic += (hid, slot) =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.RelicAction, EntityId = hid, TargetId = slot, IntArg = 0 }); _audio.PlayUiClick(); return; }
                if (_world.DropHeroRelic(hid, slot, _localFaction))
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast("Dropped relic on the ground", new Color(0.98f, 0.84f, 0.36f));
                }
            };
            _hud.OnTransferHeroRelic += (fromId, slot, toId) =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.RelicAction, EntityId = fromId, TargetId = toId, IntArg = slot + 1 }); _audio.PlayUiClick(); return; }
                var dst = _world.GetUnit(toId);
                if (_world.TransferHeroRelic(fromId, slot, toId, _localFaction))
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast($"Passed relic -> {dst?.Name ?? "ally Hero"}!", new Color(1f, 0.88f, 0.34f));
                }
            };
            _hud.OnRadialCommand += (cmd, wp) =>
            {
                if (_world == null) return;
                Vec2 dest = new(wp.X, wp.Y);
                if (cmd == "amove")
                {
                    bool allWorkers = false;
                    var su = _selectedUnitId >= 0 ? _world.GetUnit(_selectedUnitId) : null;
                    if (_selectedUnitIds.Count > 1)
                    {
                        allWorkers = true;
                        for (int gi = 0; gi < _selectedUnitIds.Count; gi++)
                        {
                            var gu = _world.GetUnit(_selectedUnitIds[gi]);
                            if (gu != null && gu.IsAlive && !gu.IsWorker) { allWorkers = false; break; }
                        }
                    }
                    else if (su != null && su.IsWorker) allWorkers = true;
                    if (allWorkers)
                    {
                        HandleSmartCommand(wp, fromTouchDoubleTap: false);
                        return;
                    }
                    if (IsLanClient)
                    {
                        if (_selectedUnitIds.Count > 1) SendLanGroupCommand(NetCmdKind.AttackMove, _selectedUnitIds, dest);
                        else if (_selectedSquadId >= 0) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SquadOrder, EntityId = _selectedSquadId, IntArg = (int)SquadOrderType.AttackTarget, X = dest.X, Y = dest.Y });
                        else if (_selectedUnitId >= 0) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.AttackMove, EntityId = _selectedUnitId, X = dest.X, Y = dest.Y });
                    }
                    else
                    {
                        if (_selectedUnitIds.Count > 1) _world.IssueGroupAttackMove(_selectedUnitIds, dest, _groupFormation);
                        else if (_selectedSquadId >= 0) _world.IssueSquadAttackTarget(_selectedSquadId, dest);
                        else if (_selectedUnitId >= 0) _world.IssueUnitAttackMove(_selectedUnitId, dest);
                    }
                    _audio.PlayOrderMove();
                    if (_selectedSquadId >= 0) PlaySquadVoice(_selectedSquadId, "assault");
                    else if (_selectedUnitIds.Count > 1 && _world.GetUnit(_selectedUnitIds[0]) is { } fuA) _audio.PlayUnitOrderVoice(fuA, "attack");
                    else if (su != null) _audio.PlayUnitOrderVoice(su, "attack");
                    _renderer.SpawnCommandPing(wp, new Color(1f, 0.42f, 0.30f), CommandPingKind.AttackMove);
                }
                else if (cmd == "move")
                {
                    if (IsLanClient)
                    {
                        if (_selectedUnitIds.Count > 1) SendLanGroupCommand(NetCmdKind.MoveUnit, _selectedUnitIds, dest);
                        else if (_selectedSquadId >= 0) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SquadMove, EntityId = _selectedSquadId, X = dest.X, Y = dest.Y });
                        else if (_selectedUnitId >= 0) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.MoveUnit, EntityId = _selectedUnitId, X = dest.X, Y = dest.Y });
                    }
                    else
                    {
                        if (_selectedUnitIds.Count > 1) _world.IssueGroupMove(_selectedUnitIds, dest, _groupFormation);
                        else if (_selectedSquadId >= 0) _world.IssueSquadMove(_selectedSquadId, dest);
                        else if (_selectedUnitId >= 0) _world.IssueUnitMove(_selectedUnitId, dest);
                    }
                    _audio.PlayOrderMove();
                    if (_selectedSquadId >= 0) PlaySquadVoice(_selectedSquadId, "move");
                    else if (_selectedUnitIds.Count > 1 && _world.GetUnit(_selectedUnitIds[0]) is { } fuM) _audio.PlayUnitOrderVoice(fuM, "move");
                    else if (_selectedUnitId >= 0 && _world.GetUnit(_selectedUnitId) is { } mU) _audio.PlayUnitOrderVoice(mU, "move");
                    _renderer.SpawnCommandPing(wp, new Color(0.28f, 0.96f, 0.80f));
                }
                else if (cmd == "patrol")
                {
                    var patrolIds = CollectActiveSelectionUnitIds();
                    if (patrolIds.Count == 0) return;
                    if (IsLanClient)
                    {
                        if (_selectedUnitIds.Count > 1) SendLanGroupCommand(NetCmdKind.Patrol, _selectedUnitIds, dest);
                        else if (patrolIds.Count > 1) SendLanGroupCommand(NetCmdKind.Patrol, patrolIds, dest);
                        else _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.Patrol, EntityId = patrolIds[0], X = dest.X, Y = dest.Y });
                    }
                    else
                    {
                        if (patrolIds.Count > 1) _world.IssueGroupPatrol(patrolIds, dest, _groupFormation);
                        else _world.IssueUnitPatrol(patrolIds[0], dest);
                    }
                    _audio.PlayOrderMove();
                    if (_selectedSquadId >= 0) PlaySquadVoice(_selectedSquadId, "move");
                    else if (_world.GetUnit(patrolIds[0]) is { } pU) _audio.PlayUnitOrderVoice(pU, "move");
                    _renderer.SpawnCommandPing(wp, new Color(0.32f, 0.78f, 1f));
                    _hud.ShowToast("Patrol loop set!", new Color(0.46f, 0.86f, 1f));
                }
                else if (cmd == "stop")
                {
                    var stopIds = CollectActiveSelectionUnitIds();
                    if (stopIds.Count == 0) return;
                    if (IsLanClient)
                    {
                        if (_selectedUnitIds.Count > 1) SendLanGroupCommand(NetCmdKind.Stop, _selectedUnitIds, dest);
                        else if (stopIds.Count > 1) SendLanGroupCommand(NetCmdKind.Stop, stopIds, dest);
                        else _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.Stop, EntityId = stopIds[0] });
                    }
                    else
                    {
                        _world.IssueGroupStop(stopIds);
                    }
                    _audio.PlayUiClick();
                    _hud.ShowToast("Orders cleared", new Color(0.84f, 0.82f, 0.78f));
                }
                else if (cmd == "hold")
                {
                    if (_selectedSquadId >= 0)
                    {
                        if (IsLanClient) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SquadOrder, EntityId = _selectedSquadId, IntArg = (int)SquadOrderType.HoldZone, X = dest.X, Y = dest.Y });
                        else _world.IssueSquadOrder(_selectedSquadId, SquadOrderType.HoldZone, dest);
                        _audio.PlayOrderMove();
                        PlaySquadVoice(_selectedSquadId, "hold");
                    }
                    else if (_selectedUnitIds.Count > 1)
                    {
                        if (IsLanClient)
                        {
                            SendLanGroupCommand(NetCmdKind.HoldPosition, _selectedUnitIds, dest);
                            _audio.PlayOrderMove();
                            if (_world.GetUnit(_selectedUnitIds[0]) is { } fuHL) _audio.PlayUnitOrderVoice(fuHL, "hold");
                            _hud.ShowToast($"Holding position ({_selectedUnitIds.Count} units)", new Color(0.56f, 0.88f, 1f));
                        }
                        else
                        {
                            int n = _world.IssueGroupHold(_selectedUnitIds);
                            _audio.PlayOrderMove();
                            if (_world.GetUnit(_selectedUnitIds[0]) is { } fuH) _audio.PlayUnitOrderVoice(fuH, "hold");
                            _hud.ShowToast($"Holding position ({n} units)", new Color(0.56f, 0.88f, 1f));
                        }
                    }
                    else if (_selectedUnitId >= 0)
                    {
                        if (IsLanClient) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.HoldPosition, EntityId = _selectedUnitId });
                        else _world.IssueGroupHold(new[] { _selectedUnitId });
                        _audio.PlayOrderMove();
                        if (_selectedUnitId >= 0 && _world.GetUnit(_selectedUnitId) is { } hU) _audio.PlayUnitOrderVoice(hU, "hold");
                        _hud.ShowToast("Holding position", new Color(0.56f, 0.88f, 1f));
                    }
                    else
                    {
                        // Empty-ground long-press "PING" drops a tactical ping!
                        if (_lan != null && _lan.IsConnectedMatch)
                        {
                            _lan.SendChatPing(dest, "Attention here!");
                        }
                        else
                        {
                            _renderer.SpawnCommandPing(wp, new Color(0.28f, 0.96f, 1f));
                            _hud.AddMinimapPing(dest, AlertCategory.Army);
                            _audio.PlayTacticalPing();
                            _hud.ShowToast("Tactical Ping!", new Color(0.36f, 0.96f, 1f));
                        }
                    }
                }
                else if (cmd == "rally")
                {
                    var kp = _selectedBuildingId >= 0 ? _world.GetBuilding(_selectedBuildingId) : _world.GetKeep(_localFaction);
                    if (kp != null)
                    {
                        if (IsLanClient) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SetBuildingRally, EntityId = kp.Id, X = dest.X, Y = dest.Y });
                        else _world.SetBuildingRallyPoint(kp.Id, dest);
                    }
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(wp, new Color(1f, 0.86f, 0.34f), CommandPingKind.Gather);
                }
                else if (cmd == "gather")
                {
                    if (IsLanClient)
                    {
                        _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.GatherToSquad, IntArg = 1, X = dest.X, Y = dest.Y });
                        _audio.PlayOrderHorn();
                        _renderer.SpawnCommandPing(wp, new Color(0.42f, 0.86f, 0.56f));
                        return;
                    }
                    int g = _world.GatherNearbyCombatUnitsUnderNearestOfficer(_localFaction, dest, out var gSq);
                    if (g > 0 && gSq != null)
                    {
                        Color sc = WorldRenderer.GetSquadColor(gSq.ColorIndex, _profile.Data.ColorblindMode);
                        _audio.PlayOrderHorn();
                        _renderer.SpawnCommandPing(wp, sc);
                        _hud.ShowToast($"Gathered {g} troop{(g == 1 ? "" : "s")} under {gSq.Name}!", sc);
                        SelectSquad(gSq.Id);
                    }
                    else if (gSq == null)
                    {
                        _hud.ShowToast("No open Company — select troops & tap New Co.!", new Color(1f, 0.72f, 0.34f));
                    }
                    else
                    {
                        _hud.ShowToast("No free combat units nearby (workers excluded).", new Color(0.84f, 0.86f, 0.92f));
                    }
                }
                else if (cmd == "skill")
                {
                    UnitEntity? su = null;
                    var activeIds = CollectActiveSelectionUnitIds();
                    if (activeIds.Count > 0)
                    {
                        // Prefer active subgroup (matching Key.Q) across both Warbands and Companies, then any Hero/SporeLurker/skill bearer
                        if (_activeSubgroupType.HasValue)
                        {
                            for (int gi = 0; gi < activeIds.Count && su == null; gi++)
                            {
                                var cand = _world.GetUnit(activeIds[gi]);
                                if (cand != null && cand.IsAlive && cand.Type == _activeSubgroupType.Value
                                    && (cand.IsHero || cand.Type == UnitType.SporeLurker || GameCatalog.HasSpecialSkill1(cand)))
                                    su = cand;
                            }
                        }
                        if (su == null && _selectedSquadId >= 0)
                        {
                            var sqLead = _world.GetSquad(_selectedSquadId);
                            var ltLead = sqLead != null ? _world.GetUnit(sqLead.LieutenantUnitId) : null;
                            if (ltLead != null && ltLead.IsAlive && (ltLead.IsHero || ltLead.Type == UnitType.SporeLurker || GameCatalog.HasSpecialSkill1(ltLead)))
                                su = ltLead;
                        }
                        for (int gi = 0; gi < activeIds.Count && su == null; gi++)
                        {
                            var cand = _world.GetUnit(activeIds[gi]);
                            if (cand != null && cand.IsAlive && (cand.IsHero || cand.Type == UnitType.SporeLurker || GameCatalog.HasSpecialSkill1(cand)))
                                su = cand;
                        }
                    }
                    if (su == null && _selectedUnitId >= 0) su = _world.GetUnit(_selectedUnitId);
                    if (su == null && _selectedSquadId >= 0)
                    {
                        var sq = _world.GetSquad(_selectedSquadId);
                        if (sq != null) su = _world.GetUnit(sq.LieutenantUnitId);
                    }
                    if (su != null)
                    {
                        if (su.Type == UnitType.SporeLurker)
                        {
                            ToggleSelectedLurkersBurrow(su.Id);
                        }
                        else if (IsLanClient)
                        {
                            _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CastSkill, EntityId = su.Id, IntArg = su.IsHero ? 2 : 0 });
                            _audio.PlayUiClick();
                        }
                        else if (su.IsHero) _world.CastHeroSkill(su.Id);
                        else _world.CastUnitSpecial1(su.Id);
                    }
                }
            };
            _hud.OnMapEditorBrushChanged += (kind, rad) => { _editorBrush = kind; _editorBrushRadius = rad; _editorStampKind = -1; _audio.PlayUiClick(); };
            _hud.OnMapEditorPresetCycle += () =>
            {
                if (!_inMapEditor || _world == null) return;
                _hud.ClearMapEditorCodeFocus();
                var next = (MapPreset)(((int)_world.Map.Preset + 1) % WorldMap.PresetCount);
                var pRace = (RaceId)Math.Clamp(_profile.Data.LastPlayerRace, 0, 1);
                var eRace = (RaceId)Math.Clamp(_profile.Data.LastEnemyRace, 0, 1);
                _world = new SimulationWorld(_world.Map.Seed, next, SkirmishDifficulty.Lord, pRace, eRace) { DisableEnemyAi = true };
                _world.Map.RevealAll();
                _renderer.BindWorld(_world);
                _hud.BindWorld(_world, _camera);
                _camera.WorldBounds = new Vector2(_world.Map.WorldWidth, _world.Map.WorldHeight);
            _camera.MinZoom = (_world.Map.Width >= 112 || _world.Map.Height >= 76) ? 0.38f : 0.52f;
                _camera.FocusWorldPosition(new Vector2(_world.Map.WorldWidth * 0.5f, _world.Map.WorldHeight * 0.5f));
                _hud.SetMapEditorCode(_world.Map.EncodeCustomMapCode());
                SyncMapEditorUndoRedoUi();
                _audio.PlayUiClick();
                _hud.ShowToast($"Preset: {next} ({_world.Map.Width}×{_world.Map.Height})", new Color(0.56f, 0.90f, 1f));
            };
            _hud.OnMapEditorNewSeed += () =>
            {
                if (!_inMapEditor || _world == null) return;
                _hud.ClearMapEditorCodeFocus();
                int newSeed = (int)(Time.GetTicksMsec() % 899999UL) + 1000;
                var pRace = (RaceId)Math.Clamp(_profile.Data.LastPlayerRace, 0, 1);
                var eRace = (RaceId)Math.Clamp(_profile.Data.LastEnemyRace, 0, 1);
                _world = new SimulationWorld(newSeed, _world.Map.Preset, SkirmishDifficulty.Lord, pRace, eRace) { DisableEnemyAi = true };
                _world.Map.RevealAll();
                _renderer.BindWorld(_world);
                _hud.BindWorld(_world, _camera);
                _hud.SetMapEditorCode(_world.Map.EncodeCustomMapCode());
                SyncMapEditorUndoRedoUi();
                _audio.PlayUiClick();
                _hud.ShowToast($"Seed: {newSeed}", new Color(0.84f, 0.72f, 1f));
            };
            _hud.OnMapEditorCopyCode += () =>
            {
                if (_world == null) return;
                _hud.ClearMapEditorCodeFocus();
                string code = _world.Map.EncodeCustomMapCode();
                if (OS.HasFeature("web"))
                {
                    string jsCode = code.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\r", "").Replace("\n", "");
                    JavaScriptBridge.Eval($"window.__flCopyText&&window.__flCopyText('{jsCode}');");
                }
                else
                {
                    DisplayServer.ClipboardSet(code);
                }
                _hud.SetMapEditorCode(code);
                _audio.PlayUiClick();
                _hud.ShowToast("Map code copied to clipboard!", new Color(0.54f, 0.94f, 0.62f));
            };
            _hud.OnMapEditorLoadCode += code =>
            {
                if (!_inMapEditor || _world == null) return;
                _hud.ClearMapEditorCodeFocus();
                var targetMp = WorldMap.TryPeekCustomMapPreset(code, out var peekMp) ? peekMp : _world.Map.Preset;
                var (tw, th) = WorldMap.GetPresetDimensions(targetMp);
                var testMap = new WorldMap(tw, th);
                if (!testMap.TryApplyCustomMapCode(code, out int s, out MapPreset mp, targetMp))
                {
                    _audio.PlayError();
                    _hud.ShowToast("Invalid map code or seed.", new Color(1f, 0.44f, 0.38f));
                    return;
                }
                var pRace = (RaceId)Math.Clamp(_profile.Data.LastPlayerRace, 0, 1);
                var eRace = (RaceId)Math.Clamp(_profile.Data.LastEnemyRace, 0, 1);
                _world = new SimulationWorld(s, mp, SkirmishDifficulty.Lord, pRace, eRace, customMapCode: code) { DisableEnemyAi = true };
                StripMaterializedCustomObjectivesForEditor(_world);
                _world.Map.RevealAll();
                _renderer.BindWorld(_world);
                _hud.BindWorld(_world, _camera);
                _camera.WorldBounds = new Vector2(_world.Map.WorldWidth, _world.Map.WorldHeight);
            _camera.MinZoom = (_world.Map.Width >= 112 || _world.Map.Height >= 76) ? 0.38f : 0.52f;
                _camera.FocusWorldPosition(new Vector2(_world.Map.WorldWidth * 0.5f, _world.Map.WorldHeight * 0.5f));
                _hud.SetMapEditorCode(_world.Map.EncodeCustomMapCode());
                SyncMapEditorUndoRedoUi();
                _audio.PlayUiClick();
                _hud.ShowToast($"Loaded {mp} ({_world.Map.Width}×{_world.Map.Height}, seed {s})!", new Color(0.54f, 0.94f, 0.62f));
            };
            _hud.OnMapEditorPlay += code =>
            {
                _hud.ClearMapEditorCodeFocus();
                string currentCode = _world?.Map.EncodeCustomMapCode() ?? "";
                string finalCode = !string.IsNullOrWhiteSpace(code) ? code.Trim() : currentCode;
                if (_world != null && (string.IsNullOrWhiteSpace(code) || finalCode == currentCode))
                {
                    if (!_world.Map.ValidateCustomMap(out string valErr))
                    {
                        _hud.ShowToast(valErr, new Color(1f, 0.42f, 0.36f));
                        _audio.PlayError();
                        return;
                    }
                }
                else if (!string.IsNullOrWhiteSpace(finalCode))
                {
                    var valMp = WorldMap.TryPeekCustomMapPreset(finalCode, out var pm) ? pm : (_world?.Preset ?? MapPreset.TwinFords);
                    var (vw, vh) = WorldMap.GetPresetDimensions(valMp);
                    var tmpMap = new WorldMap(vw, vh);
                    if (!tmpMap.TryApplyCustomMapCode(finalCode, out int parsedSeed, out _, valMp) || !tmpMap.ValidateCustomMap(out string valErr))
                    {
                        _hud.ShowToast("Invalid or unplayable map code!", new Color(1f, 0.42f, 0.36f));
                        _audio.PlayError();
                        return;
                    }
                    if (!finalCode.StartsWith("FLMAP", StringComparison.OrdinalIgnoreCase))
                        finalCode = $"FLMAP2:{(int)valMp}:{parsedSeed}:|";
                }
                _profile.Data.CustomMapCode = finalCode;
                _profile.Save();
                _inMapEditor = false; _editorDragging = false; _editorTouchDown = false; _editorTouchId = -1; _editorStampKind = -1;
                _camera.SuppressSingleFingerDrag = false;
                _hud.SetMapEditorMode(false);
                StartCustomMatch(finalCode);
            };
            _hud.OnMapEditorExit += ExitMapEditorToTitle;
            _hud.OnReturnToTitle += () =>
            {
                PersistLiveSurvivalProgress();
                PersistLiveAccoladeDeltas();
                if (_inMatch && !_inReplayMode && !_inMapEditor && !_lan.IsConnectedMatch && _world != null && !_world.IsTutorialMode && _world.Status == MatchStatus.Playing && _world.ElapsedTime >= 5f)
                    SaveGameToSlot(0, silent: true);
                if (_lan.IsHost || _lan.IsClient || _lan.IsSpectator) _lan.Disconnect();
                SaveCurrentReplayIfMeaningful();
                _inMatch = false; _inReplayMode = false; _inMapEditor = false; _pauseMenuOpen = false; _camera.InputEnabled = false;
                _replayPlayer = null; _replayFogMode = 0; _editorDragging = false; _editorStampKind = -1;
                _localFaction = FactionId.Player; _renderer.LocalFaction = FactionId.Player; _hud.LocalFaction = FactionId.Player; _audio.LocalFaction = FactionId.Player;
                SyncRevealAllUnits();
                _hud.SetReplayFogModeLabel(0);
                _hud.SetReplayMode(false); _hud.SetMapEditorMode(false); _hud.SetSpectatorMode(false);
                CancelPendingModes(); _audio.ResetMatchAudio(); _hud.ClearSubtitle(); _hud.SyncTitleConfig(_profile.Data); _hud.ShowTitleScreen();
            };
            _hud.OnReplayIntro += () =>
            {
                _inMatch = false; _pauseMenuOpen = false; _camera.InputEnabled = false;
                CancelPendingModes(); _audio.ResetMatchAudio(); _hud.ClearSubtitle(); _hud.HideAll(); SyncSplashSize(); _splash.StartSplash();
            };
            _hud.OnExitGame += () =>
            {
                FlushActiveMatchTelemetry(evaluateAndSave: true);
                GetTree().Quit();
            };
            _hud.OnTogglePauseMenu += () =>
            {
                if (_inReplayMode || _inMapEditor)
                {
                    if (_hud.HasOpenSubModal) _hud.TryCloseTopModal();
                    else _hud.ShowSettingsModal();
                    return;
                }
                SetPauseMenuOpen(!_pauseMenuOpen);
            };
            _hud.OnResumeMatch += () => SetPauseMenuOpen(false);
            _hud.OnToggleMusic += () =>
            {
                _profile.Data.MusicMuted = !_profile.Data.MusicMuted;
                _audio.MusicMuted = _profile.Data.MusicMuted;
                _profile.Save();
                _hud.SyncTitleConfig(_profile.Data);
            };
            _hud.OnToggleSfx += () =>
            {
                _profile.Data.SfxMuted = !_profile.Data.SfxMuted;
                _audio.SfxMuted = _profile.Data.SfxMuted;
                _profile.Save();
                _hud.SyncTitleConfig(_profile.Data);
            };
            _hud.OnToggleCompactHud += compact =>
            {
                _profile.Data.CompactHudMode = compact;
                _profile.Data.UiLayoutOverride = compact ? 1 : 2;
                _profile.Save();
                ApplyResponsiveUiScale();
            };
            _hud.OnMusicVolumeChanged += vol =>
            {
                _profile.Data.MusicVolume = Math.Clamp(vol, 0f, 1f);
                _audio.MusicVolume = _profile.Data.MusicVolume;
                _profileSaveDebounce = 0.35f;
            };
            _hud.OnSfxVolumeChanged += vol =>
            {
                _profile.Data.SfxVolume = Math.Clamp(vol, 0f, 1f);
                _audio.SfxVolume = _profile.Data.SfxVolume;
                _profileSaveDebounce = 0.35f;
            };
            _hud.OnAmbienceVolumeChanged += vol =>
            {
                _profile.Data.AmbienceVolume = Math.Clamp(vol, 0f, 1f);
                _audio.AmbienceVolume = _profile.Data.AmbienceVolume;
                _profileSaveDebounce = 0.35f;
            };
            _hud.OnVoiceVolumeChanged += vol =>
            {
                _profile.Data.VoiceVolume = Math.Clamp(vol, 0f, 1f);
                _audio.VoiceVolume = _profile.Data.VoiceVolume;
                _profileSaveDebounce = 0.35f;
            };
            _hud.OnSetWorkerDuty += (uid, duty) =>
            {
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SetWorkerDuty, EntityId = uid, IntArg = (int)duty });
                    _audio.PlayUiClick();
                    return;
                }
                if (_world == null || !_world.SetWorkerDuty(uid, duty)) return;
                var u = _world.GetUnit(uid);
                _audio.PlayUiClick();
                if (u != null) _renderer.SpawnCommandPing(new Vector2(u.Position.X, u.Position.Y), new Color(0.55f, 0.94f, 0.48f));
            };
            _hud.OnSelectMapPreset += mp => { _profile.Data.LastMapPreset = (int)mp; _profile.Save(); _hud.SyncTitleConfig(_profile.Data); };
            _hud.OnSelectDifficulty += d => { _profile.Data.LastDifficulty = (int)d; _profile.Save(); _hud.SyncTitleConfig(_profile.Data); };
            _hud.OnSelectAiStrategy += s => { _profile.Data.LastAiStrategy = Math.Clamp(s, -1, 4); _profile.Save(); _hud.SyncTitleConfig(_profile.Data); };
            _hud.OnSelectPlayerRace += r =>
            {
                _profile.Data.LastPlayerRace = (int)r;
                var validDocs = GameCatalog.GetDoctrinesForRace(r);
                bool docValid = false;
                for (int di = 0; di < validDocs.Length; di++)
                    if ((int)validDocs[di] == _profile.Data.LastDoctrine) { docValid = true; break; }
                if (!docValid) _profile.Data.LastDoctrine = (int)CommanderDoctrine.Default;
                _profile.Save();
                _hud.SyncTitleConfig(_profile.Data);
            };
            _hud.OnSelectEnemyRace += r => { _profile.Data.LastEnemyRace = (int)r; _profile.Save(); _hud.SyncTitleConfig(_profile.Data); };
            _hud.OnQueueXenoUnit += ut =>
            {
                if (_world == null) return;
                if (_lan.IsClient && _lan.IsConnectedMatch)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.QueueUnit, IntArg = (int)ut });
                    _audio.PlayUiClick();
                    _hud.ShowToast($"Spawning {GameCatalog.GetUnit(ut).Name}...", new Color(0.54f, 0.96f, 0.36f));
                    return;
                }
                if (_world.QueueXenoUnit(_localFaction, ut))
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast($"Spawning {GameCatalog.GetUnit(ut).Name}...", new Color(0.54f, 0.96f, 0.36f));
                }
                else
                {
                    if (_world.GetFaction(_localFaction).PopFree <= 0) _audio.PlayHeraldVoice("pop_full");
                    _hud.ShowToast("Need resources, Overhive tier, or Brood Pit!", new Color(1f, 0.46f, 0.64f));
                }
            };
            _hud.OnSetSimSpeed += spd =>
            {
                if (_world == null || (_lan != null && _lan.IsConnectedMatch)) return;
                _world.SimSpeed = spd;
                if (spd > 0.01f) _prePauseSpeed = spd;
            };
            _hud.OnSnapCamp += () => { var k = _world?.GetKeep(_localFaction); if (k != null) _camera.FocusWorldPosition(new Vector2(k.Center.X, k.Center.Y)); };
            _hud.OnSnapCommander += () =>
            {
                var c = _world?.GetCommander(_localFaction);
                var cu = c != null ? _world?.GetUnit(c.CommanderUnitId) : null;
                if (cu != null) { _camera.FocusWorldPosition(new Vector2(cu.Position.X, cu.Position.Y)); if (cu.SquadId >= 0) SelectSquad(cu.SquadId); }
            };
            _hud.OnSnapSquad += idx =>
            {
                if (_world == null) return;
                var sqs = _world.GetFactionSquads(_localFaction);
                if (idx >= 0 && idx < sqs.Count)
                {
                    var lt = _world.GetUnit(sqs[idx].LieutenantUnitId);
                    var pos = lt != null ? lt.Position : sqs[idx].ZoneCenter;
                    _camera.FocusWorldPosition(new Vector2(pos.X, pos.Y));
                    SelectSquad(sqs[idx].Id);
                }
            };
            _hud.OnSnapHero += hid =>
            {
                var h = _world?.GetUnit(hid);
                if (h != null && h.IsAlive) { _camera.FocusWorldPosition(new Vector2(h.Position.X, h.Position.Y)); SelectUnit(h.Id); }
            };
            _hud.OnCastHeroSkill += hid =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CastSkill, EntityId = hid, IntArg = 2 });
                    _audio.PlayUiClick();
                    return;
                }
                _world.CastHeroSkill(hid);
            };
            _hud.OnHoverHeroAbility += (hid, isUlt) =>
            {
                if (IsInstanceValid(_renderer))
                {
                    _renderer.HoveredAbilityHeroId = hid;
                    _renderer.HoveredAbilityIsUlt = isUlt;
                }
            };
            _hud.OnCastHeroUlt += hid =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CastSkill, EntityId = hid, IntArg = 3 });
                    _audio.PlayUiClick();
                    return;
                }
                _world.CastHeroUltimate(hid);
            };
            _hud.OnCastUnitSpecial1 += uid =>
            {
                if (_world == null) return;
                var u = _world.GetUnit(uid);
                if (u != null && IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CastSkill, EntityId = uid, IntArg = 0 });
                    _audio.PlayUiClick();
                    return;
                }
                if (u != null && _world.CastUnitSpecial1(uid)) PlaySpecialVoice(u, 1);
            };
            _hud.OnCastUnitSpecial2 += uid =>
            {
                if (_world == null) return;
                var u = _world.GetUnit(uid);
                if (u != null && IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CastSkill, EntityId = uid, IntArg = 1 });
                    _audio.PlayUiClick();
                    return;
                }
                if (u != null && _world.CastUnitSpecial2(uid)) PlaySpecialVoice(u, 2);
            };
            _renderer.OnThunderStrike += () => _audio.PlayThunderStrike();
            _renderer.OnWingFlap += isDragon => _audio.PlayDragonWingSfx();
            _hud.OnSnapAlert += CycleAlertHistoryOrKeep;
            _hud.OnToggleZones += () => _renderer.ShowAllZones = !_renderer.ShowAllZones;
            _hud.OnSelectPlaceBuilding += bt =>
            {
                if (bt.HasValue && _world != null && !_world.HasBuildingRequirement(_localFaction, bt.Value, out string reqMsg))
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast($"Locked: {reqMsg}", new Color(1f, 0.62f, 0.34f));
                    return;
                }
                CancelPendingModes(); _placingBuilding = bt; _renderer.PlacingBuildingType = bt; _hud.SetActivePlacingBuilding(bt);
                _audio.PlayUiClick();
                if (bt.HasValue)
                {
                    _renderer.CursorWorldPos = _camera.Position;
                    var s = GameCatalog.GetBuilding(bt.Value);
                    _hud.SetModeBanner($"Tap map to place {s.Name} ({s.CostTimber} Timb • {s.CostOre} Ore)");
                }
            };
            _hud.OnQueuePeasant += () =>
            {
                if (_world == null) return;
                if (_lan.IsClient && _lan.IsConnectedMatch)
                {
                    var ut = _world.GetFaction(_localFaction).Race == RaceId.XenoHive ? UnitType.Drone : UnitType.Peasant;
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.QueueUnit, IntArg = (int)ut });
                    _audio.PlayUiClick();
                    return;
                }
                if (_world.QueuePeasantAtAnyKeep(_localFaction)) _audio.PlayUiClick();
                else if (_world.GetFaction(_localFaction).PopFree <= 0)
                {
                    var pf = _world.GetFaction(_localFaction);
                    _audio.PlayHeraldVoice("pop_full");
                    _hud.ShowToast(pf.Race == RaceId.XenoHive
                        ? $"Population Full ({pf.PopUsed}/{pf.PopCap})! Morph a Brood Pit (+6 Pop)."
                        : $"Population Full ({pf.PopUsed}/{pf.PopCap})! Build a Hovel (+5 Pop).", new Color(1f, 0.50f, 0.34f));
                }
            };
            _hud.OnToggleAutoTrain += () =>
            {
                if (_world == null) return;
                BuildingEntity? k = null;
                if (_selectedBuildingId >= 0)
                {
                    var sb = _world.GetBuilding(_selectedBuildingId);
                    if (sb != null && sb.IsAlive && sb.Faction == _localFaction && sb.Type is BuildingType.Keep or BuildingType.Overhive)
                        k = sb;
                }
                k ??= _world.GetKeep(_localFaction);
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.ToggleAutoTrain, EntityId = k?.Id ?? -1 }); _audio.PlayUiClick(); return; }
                if (k != null) { _world.ToggleAutoTrain(k.Id); _audio.PlayUiClick(); }
            };
            _hud.OnCallToArms += ExecuteLocalCallToArms;
            _hud.OnRepairAll += ExecuteLocalRepairAll;
            _hud.OnToggleAutoRepair += () =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.ToggleAutoRepair }); _audio.PlayUiClick(); return; }
                var fs = _world.GetFaction(_localFaction);
                fs.AutoRepairEnabled = !fs.AutoRepairEnabled;
                _audio.PlayUiClick();
                _hud.ShowToast(fs.AutoRepairEnabled ? "Auto-Repair Enabled" : "Auto-Repair Disabled", new Color(0.62f, 0.86f, 0.96f));
            };
            _hud.OnPlantCreepNode += uid =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.PlantCreepNode, EntityId = uid }); _audio.PlayUiClick(); return; }
                if (_world.OrderPlantCreepNode(uid)) { _audio.PlayOrderMove(); _hud.ShowToast("Bio-Creep Node planted!", new Color(0.76f, 0.34f, 0.98f)); }
                else _hud.ShowToast("Creep Node on cooldown", new Color(0.82f, 0.66f, 0.92f));
            };
            _hud.OnEvolveByBuildingType += bt =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.EvolveByBuildingType, IntArg = (int)bt }); _audio.PlayOrderMove(); return; }
                if (_world.OrderEvolveByBuildingType(_localFaction, bt, out var worker, out var dojo) && worker != null && dojo != null)
                {
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(new Vector2(worker.Position.X, worker.Position.Y), new Color(1f, 0.86f, 0.34f));
                    _renderer.SpawnCommandPing(new Vector2(dojo.Center.X, dojo.Center.Y), new Color(1f, 0.86f, 0.34f));
                    _hud.ShowToast($"Peasant -> {dojo.Spec.ShortName} ({GameCatalog.GetUnit(dojo.Spec.EvolvesTo!.Value).Name}) • Evolves 1 Peasant", new Color(1f, 0.86f, 0.38f));
                }
                else if (_world.CountAvailableWorkersForDojo(_localFaction) == 0)
                {
                    int totalW = _world.CountWorkers(_localFaction);
                    _hud.ShowToast(totalW > 0
                        ? "All Peasants are busy on DUTY! Train a Peasant at the Keep or lower DUTY targets."
                        : "No free Peasant! Train one at the Keep (build Hovel if Pop Full).", new Color(1f, 0.56f, 0.34f));
                }
                else
                {
                    _hud.ShowToast("Not enough Timber / Ore or Dojo queue full (6/6).", new Color(1f, 0.56f, 0.34f));
                }
            };
            _hud.OnCrossTrainUnit += ut =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CrossTrainUnit, EntityId = _selectedUnitId, IntArg = (int)ut }); _audio.PlayOrderMove(); return; }
                if (_world.OrderCrossTrain(_localFaction, ut, _selectedUnitId, out var du, out var dj) && du != null && dj != null)
                {
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(new Vector2(du.Position.X, du.Position.Y), new Color(1f, 0.86f, 0.34f));
                    _renderer.SpawnCommandPing(new Vector2(dj.Center.X, dj.Center.Y), new Color(1f, 0.86f, 0.34f));
                    _hud.ShowToast($"{du.Spec.Name} -> {dj.Spec.ShortName} ({GameCatalog.GetUnit(ut).Name})", new Color(1f, 0.86f, 0.38f));
                }
                else
                {
                    var ctSpec = GameCatalog.GetUnit(ut);
                    _hud.ShowToast($"Need eligible warrior & {ctSpec.TrainCostTimber} Timb • {ctSpec.TrainCostOre} Ore for {ctSpec.Name}", new Color(1f, 0.48f, 0.36f));
                }
            };
            _hud.OnOrderMountCavalry += ut =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CrossTrainUnit, EntityId = _selectedUnitId, IntArg = (int)ut }); _audio.PlayOrderMove(); return; }
                if (_world.OrderMountCavalry(_localFaction, ut, _selectedUnitId, out var du, out var st) && du != null && st != null)
                {
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(new Vector2(du.Position.X, du.Position.Y), new Color(0.46f, 0.86f, 1f));
                    _renderer.SpawnCommandPing(new Vector2(st.Center.X, st.Center.Y), new Color(0.46f, 0.86f, 1f));
                    _hud.ShowToast($"{du.Spec.Name} -> Stables ({GameCatalog.GetUnit(ut).Name})", new Color(0.54f, 0.90f, 1f));
                }
                else
                {
                    bool hasStables = _world.GetBuildingOfType(_localFaction, BuildingType.Stables, true) != null;
                    _hud.ShowToast(hasStables ? "Need eligible soldier & resources" : "Build Warhorse Stables first!", new Color(1f, 0.46f, 0.36f));
                }
            };
            _hud.OnOrderForgeSpecialist += ut =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CrossTrainUnit, EntityId = _selectedUnitId, IntArg = (int)ut }); _audio.PlayOrderMove(); return; }
                if (_world.OrderForgeSpecialist(_localFaction, ut, _selectedUnitId, out var du, out var fg) && du != null && fg != null)
                {
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(new Vector2(du.Position.X, du.Position.Y), new Color(1f, 0.62f, 0.26f));
                    _renderer.SpawnCommandPing(new Vector2(fg.Center.X, fg.Center.Y), new Color(1f, 0.62f, 0.26f));
                    _hud.ShowToast($"{du.Spec.Name} -> Blacksmith ({GameCatalog.GetUnit(ut).Name})", new Color(1f, 0.72f, 0.32f));
                }
                else
                {
                    bool hasForge = _world.GetBuildingOfType(_localFaction, BuildingType.Blacksmith, true) != null;
                    _hud.ShowToast(hasForge ? "Need eligible Tier-1 unit & resources" : "Build Blacksmith first!", new Color(1f, 0.46f, 0.36f));
                }
            };
            _hud.OnQueueBallista += () =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.QueueUnit, IntArg = (int)UnitType.Ballista }); _audio.PlayUiClick(); return; }
                if (_world.QueueBallista(_localFaction))
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast("Forging Ironbolt Ballista!", new Color(0.95f, 0.78f, 0.34f));
                }
                else
                {
                    bool hasFoundry = _world.GetBuildingOfType(_localFaction, BuildingType.SiegeWorkshop, true) != null || _world.GetBuildingOfType(_localFaction, BuildingType.Blacksmith, true) != null;
                    if (hasFoundry && _world.GetFaction(_localFaction).PopFree <= 0) _audio.PlayHeraldVoice("pop_full");
                    _hud.ShowToast(hasFoundry ? $"Need {GameCatalog.Ballista.TrainCostTimber} Timb • {GameCatalog.Ballista.TrainCostOre} Ore & free Pop" : "Build Siege Foundry or Blacksmith!", new Color(1f, 0.46f, 0.36f));
                }
            };
            _hud.OnQueueSapper += () =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.QueueUnit, IntArg = (int)UnitType.Sapper }); _audio.PlayUiClick(); return; }
                if (_world.QueueSapper(_localFaction))
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast("Recruiting Alchemist Sapper!", new Color(1f, 0.72f, 0.28f));
                }
                else
                {
                    bool hasFoundry = _world.GetBuildingOfType(_localFaction, BuildingType.SiegeWorkshop, true) != null;
                    if (hasFoundry && _world.GetFaction(_localFaction).PopFree <= 0) _audio.PlayHeraldVoice("pop_full");
                    _hud.ShowToast(hasFoundry ? $"Need {GameCatalog.Sapper.TrainCostTimber} Timb • {GameCatalog.Sapper.TrainCostOre} Ore & free Pop" : "Build a Siege Foundry first!", new Color(1f, 0.46f, 0.36f));
                }
            };
            _hud.OnQueueUnitAtBuilding += (buildingId, unitType) =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.QueueUnit, EntityId = buildingId, IntArg = (int)unitType }); _audio.PlayUiClick(); return; }
                var sp = GameCatalog.GetUnit(unitType);
                if (_world.QueueBuildingUnit(buildingId, unitType))
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast(sp.IsXeno ? $"Hatching {sp.Name}!" : $"Training {sp.Name}!",
                        sp.IsXeno ? new Color(0.62f, 0.96f, 0.34f) : new Color(0.96f, 0.84f, 0.36f));
                }
                else
                {
                    _audio.PlayError();
                    if (_world.GetFaction(_localFaction).PopFree <= 0)
                    {
                        _audio.PlayHeraldVoice("pop_full");
                        _hud.ShowToast(sp.IsXeno ? "Swarm Supply Full — morph a Brood Pit!" : "Population Full — build a Hovel!", new Color(1f, 0.46f, 0.36f));
                    }
                    else
                    {
                        _hud.ShowToast(sp.IsXeno
                            ? $"Need Lair/Apex tier, {sp.TrainCostTimber} Timb • {sp.TrainCostOre} Ore & free Supply"
                            : $"Need Stronghold/Citadel tier, {sp.TrainCostTimber} Timb • {sp.TrainCostOre} Ore & free Pop",
                            new Color(1f, 0.46f, 0.36f));
                    }
                }
            };
            _hud.OnQueueCatapult += () =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.QueueUnit, IntArg = (int)UnitType.Catapult }); _audio.PlayUiClick(); return; }
                if (_world.QueueCatapult(_localFaction))
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast("Constructing Brimstone Trebuchet!", new Color(1f, 0.54f, 0.24f));
                }
                else
                {
                    bool hasFoundry = _world.GetBuildingOfType(_localFaction, BuildingType.SiegeWorkshop, true) != null;
                    if (hasFoundry && _world.GetFaction(_localFaction).PopFree <= 0) _audio.PlayHeraldVoice("pop_full");
                    _hud.ShowToast(hasFoundry ? $"Need {GameCatalog.Catapult.TrainCostTimber} Timb • {GameCatalog.Catapult.TrainCostOre} Ore & free Pop" : "Build Siege Foundry first!", new Color(1f, 0.46f, 0.36f));
                }
            };
            _hud.OnQueueGryphon += () =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.QueueUnit, IntArg = (int)UnitType.GryphonRider }); _audio.PlayOrderHorn(); return; }
                if (_world.QueueGryphon(_localFaction))
                {
                    _audio.PlayOrderHorn();
                    _hud.ShowToast("Summoning Skyclaw Griffin!", new Color(0.46f, 0.88f, 1f));
                }
                else
                {
                    bool hasStables = _world.GetBuildingOfType(_localFaction, BuildingType.Stables, true) != null;
                    if (hasStables && _world.GetFaction(_localFaction).KeepTier >= 2 && _world.GetFaction(_localFaction).PopFree <= 0) _audio.PlayHeraldVoice("pop_full");
                    _hud.ShowToast(!hasStables ? "Build Warhorse Stables first!" : (_world.GetFaction(_localFaction).KeepTier < 2 ? "Upgrade Keep to Stronghold!" : $"Need {GameCatalog.GryphonRider.TrainCostTimber} Timb • {GameCatalog.GryphonRider.TrainCostOre} Ore & free Pop"), new Color(1f, 0.46f, 0.36f));
                }
            };
            _hud.OnQueueDragon += () =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.QueueUnit, IntArg = (int)UnitType.Dragon }); _audio.PlayOrderHorn(); return; }
                if (_world.QueueDragon(_localFaction))
                {
                    _audio.PlayOrderHorn();
                    _hud.ShowToast("Hatching Emberwyrm Dragon!", new Color(1f, 0.50f, 0.20f));
                }
                else
                {
                    bool hasSpire = _world.GetBuildingOfType(_localFaction, BuildingType.DragonRoost, true) != null;
                    if (hasSpire && _world.GetFaction(_localFaction).PopFree <= 0) _audio.PlayHeraldVoice("pop_full");
                    _hud.ShowToast(hasSpire ? $"Need {GameCatalog.Dragon.TrainCostTimber} Timb • {GameCatalog.Dragon.TrainCostOre} Ore & free Pop" : "Build Wyrmspire first!", new Color(1f, 0.46f, 0.36f));
                }
            };
            _hud.OnSendUnitToBuilding += (uid, bt) =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SendUnitToBuilding, EntityId = uid, IntArg = (int)bt });
                    _audio.PlayOrderMove();
                    return;
                }
                var u = _world.GetUnit(uid);
                if (u != null && _world.SendUnitToDisciplineBuilding(uid, bt))
                {
                    _audio.PlayOrderMove();
                    _audio.PlayUnitOrderVoice(u, bt == BuildingType.Stables ? "mount" : "train");
                    _renderer.SpawnCommandPing(new Vector2(u.Position.X, u.Position.Y), new Color(1f, 0.86f, 0.34f));
                    var b = _world.GetBuilding(u.TrainingBuildingId);
                    if (b != null) _renderer.SpawnCommandPing(new Vector2(b.Center.X, b.Center.Y), new Color(1f, 0.86f, 0.34f));
                    _hud.ShowToast($"{u.Spec.Name} -> {GameCatalog.GetBuilding(bt).ShortName}", new Color(1f, 0.86f, 0.38f));
                }
                else if (u != null)
                {
                    _audio.PlayError();
                    _renderer.SpawnFloatingText(new Vector2(u.Position.X, u.Position.Y), "Need dojo / resources", new Color(1f, 0.44f, 0.36f), 0.9f);
                }
            };
            _hud.OnResearchUpgrade += kind =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.ResearchUpgrade, IntArg = (int)kind });
                    _audio.PlayUiClick();
                    return;
                }
                if (_world.ResearchUpgrade(_localFaction, kind))
                {
                    _audio.PlayUiClick();
                    bool isXenoR = _world.GetFaction(_localFaction).Race == RaceId.XenoHive;
                    string uName = GameCatalog.GetUpgradeShortName(kind, _world.GetFaction(_localFaction).Race);
                    _hud.ShowToast(isXenoR ? $"Evolving {uName}..." : $"Researching {uName}...",
                        isXenoR ? new Color(0.60f, 0.96f, 0.36f) : new Color(0.54f, 0.92f, 1f));
                }
                else
                {
                    _audio.PlayError();
                    var fs = _world.GetFaction(_localFaction);
                    int curLv = fs.GetUpgradeLevel(kind);
                    if (curLv >= GameCatalog.GetMaxUpgradeLevel(kind))
                        _hud.ShowToast("Already at Max Level!", new Color(0.96f, 0.86f, 0.42f));
                    else if (_world.HasUpgradeInProgress(_localFaction, kind))
                        _hud.ShowToast("Upgrade already in progress!", new Color(0.96f, 0.86f, 0.42f));
                    else
                    {
                        var (ut, uo) = GameCatalog.GetUpgradeCost(kind, curLv);
                        var reqB = GameCatalog.GetUpgradeRequiredBuilding(kind, fs.Race);
                        bool hasB = _world.GetBuildingOfType(_localFaction, reqB, true) != null;
                        _hud.ShowToast(hasB ? $"Need {ut} Timb • {uo} Ore (or building busy)" : (fs.Race == RaceId.XenoHive ? $"Morph {GameCatalog.GetBuilding(reqB).Name} first!" : $"Build {GameCatalog.GetBuilding(reqB).Name} first!"), new Color(1f, 0.48f, 0.36f));
                    }
                }
            };
            _hud.OnUpgradeTower += (buildingId, mode) =>
            {
                if (_world == null) return;
                if (_lan != null && _lan.IsClient && _lan.IsConnectedMatch)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.UpgradeTower, EntityId = buildingId, IntArg = (int)mode });
                    _audio.PlayUiClick();
                    return;
                }
                if (_world.StartTowerUpgrade(buildingId, mode, _localFaction))
                {
                    _audio.PlayUiClick();
                    bool isXenoT = mode is TowerUpgradeMode.VenomAcid or TowerUpgradeMode.BioPlasma;
                    _hud.ShowToast(isXenoT ? $"Mutating -> {GameCatalog.GetTowerUpgradeName(mode)}" : $"Upgrading -> {GameCatalog.GetTowerUpgradeName(mode)}",
                        isXenoT ? new Color(0.62f, 0.96f, 0.36f) : new Color(0.52f, 0.94f, 1f));
                }
                else
                {
                    _audio.PlayError();
                    var (tt, to) = GameCatalog.GetTowerUpgradeCost(mode);
                    _hud.ShowToast($"Need {tt} Timb • {to} Ore for {GameCatalog.GetTowerUpgradeName(mode)}!", new Color(1f, 0.44f, 0.36f));
                }
            };
            _hud.OnReviveHero += idx =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.ReviveHero, IntArg = idx }); _audio.PlayUiClick(); return; }
                if (_world.ReviveFallenHero(_localFaction, idx))
                {
                    _audio.PlayUiClick();
                    bool isXenoRev = _world.GetFaction(_localFaction).Race == RaceId.XenoHive;
                    _hud.ShowToast(isXenoRev ? "Apex Hero reborn at Overhive!" : "Fallen Hero revived!",
                        isXenoRev ? new Color(0.62f, 0.96f, 0.36f) : new Color(1f, 0.86f, 0.34f));
                }
                else
                {
                    _audio.PlayError();
                    var fs = _world.GetFaction(_localFaction);
                    int cost = (idx >= 0 && idx < fs.FallenHeroes.Count) ? fs.FallenHeroes[idx].ReviveCostOre : 80;
                    _hud.ShowToast($"Need {cost} Ore & constructed {(fs.Race == RaceId.XenoHive ? "Overhive" : "Altar of Lords")} to revive", new Color(1f, 0.48f, 0.36f));
                }
            };
            _hud.OnAdjustDuty += (duty, delta) =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.AdjustWorkerDuty, IntArg = (int)duty, TargetId = delta }); _audio.PlayUiClick(); return; }
                _world.AdjustDutyTarget(_localFaction, duty, delta);
            };
            _hud.OnBeginSquadOrder += (sqId, order) =>
            {
                if (_world == null) return;
                if (order == SquadOrderType.GuardCamp)
                {
                    var kp = _world.GetKeep(_localFaction)?.Center ?? Vec2.Zero;
                    if (IsLanClient) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SquadOrder, EntityId = sqId, IntArg = (int)order, X = kp.X, Y = kp.Y });
                    else _world.IssueSquadOrder(sqId, order, kp);
                    PlaySquadVoice(sqId, "hold");
                    CancelPendingModes();
                }
                else { CancelPendingModes(); _pendingOrderSquadId = sqId; _pendingOrderType = order; _renderer.PendingZoneOrder = order; _hud.SetModeBanner($"Tap map to set {order} zone"); }
            };
            _hud.OnBeginMoveUnit += uid =>
            {
                if (_world == null) return;
                var u = _world.GetUnit(uid);
                if (u == null || !u.IsAlive) return;
                CancelPendingModes();
                _pendingMoveUnitId = uid;
                _renderer.PendingMoveMode = true;
                _audio.PlayUiClick();
                _hud.SetModeBanner($"Tap map to move {u.DisplayName}");
            };
            _hud.OnBeginMoveSquad += sqId =>
            {
                if (_world == null) return;
                var sq = _world.GetSquad(sqId);
                if (sq == null) return;
                CancelPendingModes();
                _pendingMoveSquadId = sqId;
                _renderer.PendingMoveMode = true;
                _audio.PlayUiClick();
                _hud.SetModeBanner($"Tap map to move {sq.Name}");
            };
            _hud.OnToggleAutoCast += uid =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.ToggleAutoCast, EntityId = uid });
                    _audio.PlayUiClick();
                    return;
                }
                bool on = _world.ToggleAutoCast(uid);
                _audio.PlayUiClick();
                _hud.ShowToast(on ? "Auto-Heal Enabled" : "Auto-Heal Disabled", on ? new Color(0.36f, 0.90f, 0.58f) : new Color(0.84f, 0.74f, 0.48f));
                _hud.UpdateSelection(_selectedUnitId, _selectedBuildingId, _selectedSquadId, _selectedUnitIds);
            };
                _hud.OnToggleBurrow += uid =>
                {
                    if (_world == null) return;
                    ToggleSelectedLurkersBurrow(uid);
                    _hud.UpdateSelection(_selectedUnitId, _selectedBuildingId, _selectedSquadId, _selectedUnitIds);
                };
            _hud.OnCancelQueue += bid =>
            {
                if (_world == null) return;
                var qb = _world.GetBuilding(bid);
                if (qb == null || qb.Faction != _localFaction) return;
                if (_lan != null && _lan.IsClient && _lan.IsConnectedMatch)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CancelQueue, EntityId = bid, IntArg = -1 });
                    _audio.PlayUiClick();
                    return;
                }
                if (_world.CancelTrainQueueItem(bid, -1))
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast("Queue canceled (100% refunded)", new Color(0.95f, 0.84f, 0.42f));
                }
            };
            _hud.OnCancelQueueAt += (bid, idx) =>
            {
                if (_world == null) return;
                var qb = _world.GetBuilding(bid);
                if (qb == null || qb.Faction != _localFaction) return;
                if (_lan != null && _lan.IsClient && _lan.IsConnectedMatch)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CancelQueue, EntityId = bid, IntArg = idx });
                    _audio.PlayUiClick();
                    return;
                }
                if (_world.CancelTrainQueueItem(bid, idx))
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast("Queued unit canceled (100% refunded)", new Color(0.95f, 0.84f, 0.42f));
                }
            };
            _hud.OnCancelDojoTrainee += (bid, uid) =>
            {
                if (_world == null) return;
                var qb = _world.GetBuilding(bid);
                if (qb == null || qb.Faction != _localFaction) return;
                if (_lan != null && _lan.IsClient && _lan.IsConnectedMatch)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CancelDojoTrainee, EntityId = bid, IntArg = uid, TargetId = uid });
                    _audio.PlayUiClick();
                    return;
                }
                if (_world.CancelDojoTrainee(bid, uid))
                {
                    _audio.PlayUiClick();
                    bool isXenoC = _world.GetFaction(_localFaction).Race == RaceId.XenoHive;
                    _hud.ShowToast(isXenoC ? "Hatching canceled (100% refunded)" : "Training canceled (100% refunded)", new Color(0.95f, 0.84f, 0.42f));
                }
            };
            _hud.OnBeginSetRally += bid =>
            {
                if (_world == null) return;
                var b = _world.GetBuilding(bid);
                if (b == null || !b.IsAlive || !b.SupportsRallyPoint) return;
                CancelPendingModes();
                _pendingRallyBuildingId = bid;
                _renderer.PendingRallyBuildingId = bid;
                _audio.PlayUiClick();
                _hud.SetModeBanner($"Tap map to set {b.Spec.Name} Rally Point");
            };
            _hud.OnBeginAssignToSquad += sqId =>
            {
                if (_world == null) return;
                var sq = _world.GetSquad(sqId);
                if (sq == null) return;
                CancelPendingModes();
                _pendingAssignSquadId = sqId;
                _renderer.PendingAssignSquadId = sqId;
                _audio.PlayUiClick();
                _hud.SetModeBanner($"Tap soldiers to assign to {sq.Name} ({sq.MemberIds.Count}/{GameCatalog.MaxSquadMembers})");
            };
            _hud.OnAssignUnitToSquad += (uid, sqId) =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 0, EntityId = uid, TargetId = sqId });
                    _audio.PlayOrderHorn();
                    return;
                }
                if (_world.AssignUnitToSquad(uid, sqId))
                {
                    var sq = _world.GetSquad(sqId);
                    var u = _world.GetUnit(uid);
                    _audio.PlayOrderHorn();
                    if (u != null && sq != null)
                    {
                        Color sc = WorldRenderer.GetSquadColor(sq.ColorIndex, _profile.Data.ColorblindMode);
                        _renderer.SpawnCommandPing(new Vector2(u.Position.X, u.Position.Y), sc);
                        _hud.ShowToast($"{u.DisplayName} -> {sq.Name}", sc);
                    }
                }
            };
            _hud.OnFormCompanyFromSelection += () =>
            {
                if (_world == null) return;
                IReadOnlyList<int> srcIds = _selectedUnitIds.Count > 0 ? _selectedUnitIds : (_selectedUnitId >= 0 ? new[] { _selectedUnitId } : Array.Empty<int>());
                if (srcIds.Count == 0) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 1, Text = FormatUnitIdsCsv(srcIds) });
                    _audio.PlayOrderHorn();
                    return;
                }
                var sq = _world.FormCompanyFromUnits(_localFaction, srcIds, out int cnt);
                if (sq != null)
                {
                    Color sc = WorldRenderer.GetSquadColor(sq.ColorIndex, _profile.Data.ColorblindMode);
                    _audio.PlayOrderHorn();
                    _renderer.SpawnCommandPing(new Vector2(sq.ZoneCenter.X, sq.ZoneCenter.Y), sc);
                    _hud.ShowToast($"Formed {sq.Name} ({cnt} troop{(cnt == 1 ? "" : "s")}) — Holding here!", sc);
                    SelectSquad(sq.Id);
                    SyncControlGroupPinsToHud();
                }
                else
                {
                    // Smart fallback: if selection included an existing Group Leader, gather/assign the other selected or nearby units under them!
                    UnitEntity? selLt = null;
                    for (int si = 0; si < srcIds.Count; si++)
                    {
                        var cu = _world.GetUnit(srcIds[si]);
                        if (cu != null && cu.IsAlive && cu.Faction == _localFaction && cu.IsLieutenant && cu.SquadId >= 0) { selLt = cu; break; }
                    }
                    if (selLt != null)
                    {
                        int added = srcIds.Count > 1 ? _world.AssignUnitsToSquad(_localFaction, srcIds, selLt.SquadId) : 0;
                        if (added == 0) added = _world.GatherNearbyToSquad(selLt.SquadId, 380f);
                        var ltSq = _world.GetSquad(selLt.SquadId);
                        if (added > 0 && ltSq != null)
                        {
                            Color sc = WorldRenderer.GetSquadColor(ltSq.ColorIndex, _profile.Data.ColorblindMode);
                            _audio.PlayOrderHorn();
                            _hud.ShowToast($"Added {added} troop{(added == 1 ? "" : "s")} -> {ltSq.Name}!", sc);
                            SelectSquad(ltSq.Id);
                            SyncControlGroupPinsToHud();
                            return;
                        }
                    }
                    _audio.PlayError();
                    bool hasFlyerOrSiegeOnly = srcIds.Count > 0;
                    for (int si = 0; si < srcIds.Count; si++)
                    {
                        var su = _world.GetUnit(srcIds[si]);
                        if (su != null && su.IsAlive && su.IsCombatUnit && !su.IsWorker && !su.Spec.IsFlying && !su.Spec.IsSiege && !su.IsSummoned) { hasFlyerOrSiegeOnly = false; break; }
                    }
                    _hud.ShowToast(_world.GetFactionSquads(_localFaction).Count >= 4
                        ? "Max 4/4 Groups active — tap ->Co.# or Split!"
                        : (hasFlyerOrSiegeOnly
                            ? "Include a ground warrior to lead the Company (flyers/siege can join via ->Co.#)."
                            : "Select combat troops (non-workers) to form a Group."), new Color(1f, 0.66f, 0.34f));
                }
            };
            _hud.OnAssignSelectionToSquad += sqId =>
            {
                if (_world == null || _selectedUnitIds.Count == 0) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 2, TargetId = sqId, Text = FormatUnitIdsCsv(_selectedUnitIds) });
                    _audio.PlayOrderHorn();
                    return;
                }
                int moved = _world.AssignUnitsToSquad(_localFaction, _selectedUnitIds, sqId);
                var sq = _world.GetSquad(sqId);
                if (moved > 0 && sq != null)
                {
                    Color sc = WorldRenderer.GetSquadColor(sq.ColorIndex, _profile.Data.ColorblindMode);
                    _audio.PlayOrderHorn();
                    _hud.ShowToast($"Assigned {moved} troop{(moved == 1 ? "" : "s")} -> {sq.Name}", sc);
                    SelectSquad(sq.Id);
                }
                else
                {
                    _audio.PlayError();
                    _hud.ShowToast(sq != null && sq.MemberIds.Count >= GameCatalog.MaxSquadMembers
                        ? $"{sq.Name} is full ({GameCatalog.MaxSquadMembers + 1}/{GameCatalog.MaxSquadMembers + 1})."
                        : "No eligible troops to assign.", new Color(1f, 0.66f, 0.34f));
                }
            };
            _hud.OnSplitSelectionFromCompanies += () =>
            {
                if (_world == null || _selectedUnitIds.Count == 0) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 3, Text = FormatUnitIdsCsv(_selectedUnitIds) });
                    _audio.PlayUiClick();
                    return;
                }
                int detached = _world.SplitUnitsFromCompanies(_localFaction, _selectedUnitIds);
                if (detached > 0)
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast($"Split {detached} troop{(detached == 1 ? "" : "s")} from company", new Color(0.86f, 0.88f, 0.94f));
                    SyncSelectionToViews();
                }
            };
            _hud.OnGatherToSquad += sqId =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.GatherToSquad, EntityId = sqId, IntArg = 0 });
                    _audio.PlayOrderHorn();
                    return;
                }
                int added = _world.GatherNearbyToSquad(sqId);
                var sq = _world.GetSquad(sqId);
                if (added > 0 && sq != null)
                {
                    Color sc = WorldRenderer.GetSquadColor(sq.ColorIndex, _profile.Data.ColorblindMode);
                    _audio.PlayOrderHorn();
                    _hud.ShowToast($"Gathered {added} troop{(added == 1 ? "" : "s")} under {sq.Name}!", sc);
                    SyncSelectionToViews();
                }
                else
                {
                    _audio.PlayError();
                    _hud.ShowToast(sq != null && sq.MemberIds.Count >= GameCatalog.MaxSquadMembers
                        ? $"{sq.Name} is full!"
                        : "No free combat units nearby (workers excluded).", new Color(0.86f, 0.88f, 0.94f));
                }
            };
            _hud.OnMergeSquad += (srcId, dstId) =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 8, EntityId = srcId, TargetId = dstId });
                    _audio.PlayOrderHorn();
                    return;
                }
                int moved = _world.MergeSquadInto(srcId, dstId);
                var dst = _world.GetSquad(dstId);
                if (moved > 0 && dst != null)
                {
                    Color sc = WorldRenderer.GetSquadColor(dst.ColorIndex, _profile.Data.ColorblindMode);
                    _audio.PlayOrderHorn();
                    _hud.ShowToast($"Merged {moved} troop{(moved == 1 ? "" : "s")} into {dst.Name}!", sc);
                    SelectSquad(dst.Id);
                }
                else
                {
                    _audio.PlayError();
                    _hud.ShowToast(dst != null ? $"{dst.Name} has no room." : "No valid target company.", new Color(0.86f, 0.88f, 0.94f));
                }
            };
            _hud.OnSplitSquadHalf += sqId =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 4, EntityId = sqId });
                    _audio.PlayOrderHorn();
                    return;
                }
                var newSq = _world.SplitSquadHalf(sqId, out int moved);
                if (newSq != null)
                {
                    Color sc = WorldRenderer.GetSquadColor(newSq.ColorIndex, _profile.Data.ColorblindMode);
                    _audio.PlayOrderHorn();
                    _hud.ShowToast($"Split off {newSq.Name} ({moved} troops)!", sc);
                    SelectSquad(newSq.Id);
                }
                else if (moved > 0)
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast($"Detached {moved} troops (4/4 Companies active)", new Color(0.86f, 0.88f, 0.94f));
                    SyncSelectionToViews();
                }
            };
            _hud.OnLeaveSquad += uid =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 5, EntityId = uid });
                    _audio.PlayUiClick();
                    return;
                }
                if (_world.LeaveSquad(uid))
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast("Soldier detached from company", new Color(0.86f, 0.88f, 0.94f));
                }
            };
            _hud.OnSelectSquad += sqId =>
            {
                _audio.PlaySelectUnit();
                var lt = _world?.GetUnit(_world.GetSquad(sqId)?.LieutenantUnitId ?? -1);
                if (lt != null && lt.IsAlive) TriggerUnitSelectVoice(lt);
                SelectSquad(sqId);
            };
            _hud.OnCommanderDirective += dir =>
            {
                if (_world == null) return;
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CommanderAction, IntArg = 0, TargetId = (int)dir });
                    _audio.PlayOrderHorn();
                    return;
                }
                _world.IssueCommanderDirective(_localFaction, dir);
                if (dir == CommanderDirective.GrandAssault)
                {
                    var cu = _world.GetUnit(_world.GetCommander(_localFaction)?.CommanderUnitId ?? -1);
                    if (cu != null && cu.IsAlive) _audio.PlayUnitOrderVoice(cu, "assault");
                }
            };
            _hud.OnRallyAllSquads += () =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CommanderAction, IntArg = 1 }); _audio.PlayOrderHorn(); return; }
                _world.AttachAllSquadsToCommander(_localFaction);
            };
            _hud.OnReattachSquad += sqId =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CommanderAction, IntArg = 2, EntityId = sqId }); _audio.PlayOrderHorn(); return; }
                _world.ReattachSquadToCommander(sqId);
            };
            _hud.OnToggleAutoRecruit += sqId =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 7, EntityId = sqId }); _audio.PlayUiClick(); return; }
                _world.ToggleSquadAutoRecruit(sqId);
            };
            _hud.OnPromoteUnit += uid =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.PromoteOfficer, EntityId = uid, IntArg = 0 }); _audio.PlayOrderHorn(); return; }
                if (_world.PromoteToLieutenant(uid, out var sq) && sq != null) SelectSquad(sq.Id);
                else { _audio.PlayError(); _hud.ShowToast($"Cannot promote Lieutenant (need {GameCatalog.LieutenantPromoteCostOre} Ore & <4 Companies).", new Color(1f, 0.46f, 0.36f)); }
            };
            _hud.OnPromoteCommander += uid =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.PromoteOfficer, EntityId = uid, IntArg = 1 }); _audio.PlayOrderHorn(); return; }
                if (_world.PromoteToCommander(uid, out _) && _world.GetUnit(uid)?.SquadId >= 0) SelectSquad(_world.GetUnit(uid)!.SquadId);
                else { _audio.PlayError(); _hud.ShowToast($"Cannot promote Commander (need {GameCatalog.CommanderPromoteCostOre} Ore & a Lieutenant).", new Color(1f, 0.46f, 0.36f)); }
            };
            _hud.OnAscendHero += uid =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.AscendHero, EntityId = uid }); _audio.PlayOrderHorn(); return; }
                if (_world.AscendToHero(uid))
                {
                    if (!_world.IsTutorialMode && !_lan.IsSpectator)
                    {
                        _profile.Data.TotalHeroesAscended++;
                        CheckAndToastNewMedals();
                    }
                    SelectUnit(uid);
                }
                else
                {
                    _audio.PlayError();
                    bool isXenoAsc = _world.GetFaction(_localFaction).Race == RaceId.XenoHive;
                    _hud.ShowToast(isXenoAsc
                        ? $"Cannot ascend Apex Hero (need {GameCatalog.HeroAscendCostOre} Ore, Lair Overhive & <3 Heroes)."
                        : $"Cannot ascend Hero (need {GameCatalog.HeroAscendCostOre} Ore, Altar of Lords & <3 Heroes).",
                        new Color(1f, 0.46f, 0.36f));
                }
            };
            _hud.OnJoinNearestSquad += uid =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 6, EntityId = uid }); _audio.PlayOrderHorn(); return; }
                if (!_world.JoinNearestSquad(uid)) { _audio.PlayError(); _hud.ShowToast("No open Company nearby — form a New Co. first!", new Color(1f, 0.46f, 0.36f)); }
            };
            _hud.OnSelectSubgroupType += subType =>
            {
                _activeSubgroupType = subType;
                _hud.SetActiveSubgroup(subType);
                _audio.PlayUiClick();
                _hud.ShowToast($"Subgroup: {GameCatalog.GetUnit(subType).Name} [Tab]", new Color(0.56f, 0.88f, 1f));
            };
            _hud.OnMinimapConsumeTacticalOrder = pos =>
            {
                if (!HasPendingTacticalMapOrder()) return false;
                Color pingCol = GetPendingTacticalPingColor();
                HandleWorldTap(pos);
                _hud.AddMinimapPing(new Vec2(pos.X, pos.Y), pingCol);
                return true;
            };
            _hud.WorldToScreenQuery = wp => _renderer != null ? (_renderer.GetCanvasTransform() * new Vector2(wp.X, wp.Y)) : Vector2.Zero;
            _hud.OnMinimapJump += pos =>
            {
                if (HasPendingTacticalMapOrder())
                {
                    Color pingCol = GetPendingTacticalPingColor();
                    HandleWorldTap(pos);
                    _hud.AddMinimapPing(new Vec2(pos.X, pos.Y), pingCol);
                    return;
                }
                _camera.FocusWorldPosition(pos);
            };
            _hud.OnMinimapOrder += pos =>
            {
                if (HasPendingTacticalMapOrder())
                {
                    Color pingCol = GetPendingTacticalPingColor();
                    HandleWorldTap(pos);
                    _hud.AddMinimapPing(new Vec2(pos.X, pos.Y), pingCol);
                    return;
                }
                bool hadSelection = _selectedUnitId >= 0 || _selectedUnitIds.Count > 0 || _selectedSquadId >= 0 || _selectedBuildingId >= 0;
                HandleSmartCommand(pos, fromTouchDoubleTap: false);
                if (hadSelection)
                {
                    Color pingCol = _selectedBuildingId >= 0 ? new Color(1f, 0.86f, 0.34f) : new Color(0.32f, 0.94f, 0.86f);
                    _hud.AddMinimapPing(new Vec2(pos.X, pos.Y), pingCol);
                }
            };
            _hud.OnCycleIdleWorker += CycleIdleWorkerWithFeedback;
            _hud.OnAssignAllIdleToWork += () =>
            {
                if (_world == null) return;
                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.WorkAllIdle }); _audio.PlayOrderMove(); return; }
                int woken = _world.AssignAllIdleWorkersToAuto(_localFaction);
                if (woken > 0)
                {
                    _audio.PlayOrderMove();
                    _hud.ShowToast($"Sent {woken} idle worker{(woken == 1 ? "" : "s")} back to work!", new Color(0.54f, 0.94f, 0.52f));
                }
                else
                {
                    _hud.ShowToast("All workers are busy!", new Color(0.76f, 0.92f, 0.72f));
                }
            };
            _hud.OnCancelModes += CancelPendingModes;
        }

        private void CycleIdleWorkerWithFeedback()
        {
            if (_world == null) return;
            var idles = _world.GetIdleWorkers(_localFaction);
            if (idles.Count == 0)
            {
                _hud.ShowToast("All workers are busy!", new Color(0.76f, 0.92f, 0.72f));
                return;
            }
            // Pick the next idle worker ID after _idleCycleIdx (wrapping cleanly even if workers join/leave idle)
            int idx = 0;
            int bestNextIdx = -1;
            int bestNextId = int.MaxValue;
            int minIdx = 0;
            int minId = int.MaxValue;
            for (int i = 0; i < idles.Count; i++)
            {
                int id = idles[i].Id;
                if (id < minId) { minId = id; minIdx = i; }
                if (id > _idleCycleIdx && id < bestNextId) { bestNextId = id; bestNextIdx = i; }
            }
            idx = bestNextIdx >= 0 ? bestNextIdx : minIdx;
            var w = idles[idx];
            _idleCycleIdx = w.Id;
            SelectUnit(w.Id);
            _camera.FocusWorldPosition(new Vector2(w.Position.X, w.Position.Y));
            _audio.PlayUnitSelectVoice(w, 1);
            _hud.ShowToast($"Lazy {w.Spec.Name} ({idx + 1}/{idles.Count}) — Ready for work!", new Color(1f, 0.84f, 0.28f));
        }

        private int _idleArmyCycleIdx;
        private int _prodBuildingCycleIdx;

        private void CycleIdleCombatUnitWithFeedback()
        {
            if (_world == null || !_inMatch || _inReplayMode || _inMapEditor || _pauseMenuOpen) return;
            var idles = _world.GetIdleCombatUnits(_localFaction);
            if (idles.Count == 0)
            {
                _hud.ShowToast("All combat units are active!", new Color(0.56f, 0.94f, 0.62f));
                return;
            }
            int idx = _idleArmyCycleIdx % idles.Count;
            _idleArmyCycleIdx = (idx + 1) % idles.Count;
            var u = idles[idx];
            SelectUnit(u.Id);
            _camera.FocusWorldPosition(new Vector2(u.Position.X, u.Position.Y));
            _audio.PlayUnitSelectVoice(u, 1);
            _hud.ShowToast($"Idle {u.DisplayName} ({idx + 1}/{idles.Count}) [,]", new Color(0.46f, 0.88f, 1f));
        }

        private void CycleProductionBuildingWithFeedback()
        {
            if (_world == null || !_inMatch || _inReplayMode || _inMapEditor || _pauseMenuOpen) return;
            var prods = new List<BuildingEntity>();
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive || !b.IsConstructed || b.Faction != _localFaction || !b.SupportsRallyPoint) continue;
                prods.Add(b);
            }
            if (prods.Count == 0) return;
            int idx = _prodBuildingCycleIdx % prods.Count;
            _prodBuildingCycleIdx = (idx + 1) % prods.Count;
            var pick = prods[idx];
            SelectBuilding(pick.Id);
            _camera.FocusWorldPosition(new Vector2(pick.Center.X, pick.Center.Y));
            _audio.PlaySelectBuilding(pick.Type);
            _hud.ShowToast($"{pick.Spec.Name} ({idx + 1}/{prods.Count}) [/]", new Color(0.96f, 0.84f, 0.42f));
        }

        private void StartNewMatch()
        {
            FlushActiveMatchTelemetry(evaluateAndSave: true);
            _localFaction = FactionId.Player;
            var preset = (MapPreset)Math.Clamp(_profile.Data.LastMapPreset, 0, WorldMap.PresetCount - 1);
            var diff = (SkirmishDifficulty)Math.Clamp(_profile.Data.LastDifficulty, 0, 2);
            var pRace = (RaceId)Math.Clamp(_profile.Data.LastPlayerRace, 0, 1);
            var eRace = (RaceId)Math.Clamp(_profile.Data.LastEnemyRace, 0, 1);
            var doc = (CommanderDoctrine)Math.Clamp(_profile.Data.LastDoctrine, 0, 4);
            AiStrategyStyle? forcedAi = _profile.Data.LastAiStrategy is >= 0 and <= 4 ? (AiStrategyStyle)_profile.Data.LastAiStrategy : null;
            _world = new SimulationWorld(seed: 1337 + (int)(_profile.Data.MatchesPlayed * 13), preset: preset, difficulty: diff, playerRace: pRace, enemyRace: eRace, playerDoctrine: doc, forcedAiStrategy: forcedAi);
            if (_selectedMutators != BattleMutator.None) _world.ApplyMutators(_selectedMutators);
            ActivateMatchWorld();
        }

        private void StartSurvivalMatch()
        {
            FlushActiveMatchTelemetry(evaluateAndSave: true);
            _localFaction = FactionId.Player;
            var pRace = (RaceId)Math.Clamp(_profile.Data.LastPlayerRace, 0, 1);
            var doc = (CommanderDoctrine)Math.Clamp(_profile.Data.LastDoctrine, 0, 4);
            _world = SimulationWorld.CreateSurvivalWorld(pRace, doc, 5501 + (int)(_profile.Data.MatchesPlayed * 17));
            if (_selectedMutators != BattleMutator.None) _world.ApplyMutators(_selectedMutators);
            ActivateMatchWorld();
            if (pRace == RaceId.XenoHive)
            {
                _audio.PlayHeraldVoice("survival_wave");
                if (_profile.Data.SubtitlesEnabled) _hud.ShowSubtitle("HIVE MIND: Fresh prey approaches the hive. Consume them.", 6.5f);
            }
            else
            {
                _audio.PlayLoreVoice("lore_survival_chronicle");
                ShowLoreSubtitleIfEnabled("lore_survival_chronicle");
            }
            _hud.ShowToast(pRace == RaceId.XenoHive ? "ENDLESS SURVIVAL — Defend the Overhive!" : "ENDLESS SURVIVAL — Hold the Keep!", pRace == RaceId.XenoHive ? new Color(0.76f, 0.40f, 0.98f) : new Color(0.98f, 0.80f, 0.30f));
        }

        private List<int> CollectActiveSelectionUnitIds()
        {
            var list = new List<int>();
            if (_world == null) return list;
            if (_selectedUnitIds.Count > 1)
            {
                for (int i = 0; i < _selectedUnitIds.Count; i++)
                {
                    var u = _world.GetUnit(_selectedUnitIds[i]);
                    if (u != null && u.IsAlive && !u.IsHiddenInside) list.Add(u.Id);
                }
                return list;
            }
            if (_selectedSquadId >= 0)
            {
                var sq = _world.GetSquad(_selectedSquadId);
                if (sq != null)
                {
                    var lt = _world.GetUnit(sq.LieutenantUnitId);
                    if (lt != null && lt.IsAlive && !lt.IsHiddenInside) list.Add(lt.Id);
                    for (int i = 0; i < sq.MemberIds.Count; i++)
                    {
                        var m = _world.GetUnit(sq.MemberIds[i]);
                        if (m != null && m.IsAlive && !m.IsHiddenInside && !list.Contains(m.Id)) list.Add(m.Id);
                    }
                }
                return list;
            }
            if (_selectedUnitId >= 0)
            {
                var su = _world.GetUnit(_selectedUnitId);
                if (su != null && su.IsAlive && !su.IsHiddenInside) list.Add(su.Id);
            }
            return list;
        }

        private void StartTutorialMatch()
        {
            FlushActiveMatchTelemetry(evaluateAndSave: true);
            _localFaction = FactionId.Player;
            _world = SimulationWorld.CreateTutorialWorld(4401);
            ActivateMatchWorld();
            _hud.ShowToast("TUTORIAL — Follow objectives at top!", new Color(0.46f, 0.94f, 0.56f));
        }

        private void HandleLassoUpdate(Rect2? screenRect)
        {
            if (!screenRect.HasValue || _world == null || !_inMatch || _inReplayMode || _inMapEditor || _pauseMenuOpen) { _hud.SetLassoRect(null); return; }
            var sr = screenRect.Value;
            Vector2 wa = _camera.ScreenToWorld(sr.Position);
            Vector2 wb = _camera.ScreenToWorld(sr.End);
            var wr = new Rect2(new Vector2(Math.Min(wa.X, wb.X), Math.Min(wa.Y, wb.Y)), new Vector2(Math.Abs(wb.X - wa.X), Math.Abs(wb.Y - wa.Y)));
            int combat = 0, workers = 0;
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.Faction != _localFaction) continue;
                Vector2 gp = new(u.Position.X, u.Position.Y);
                if (wr.HasPoint(gp) || (u.Spec.IsFlying && wr.HasPoint(gp - new Vector2(0f, 30f))))
                {
                    if (u.IsWorker) workers++;
                    else combat++;
                }
            }
            string badge = combat > 0
                ? (workers > 0 ? $"BOX SELECT • {combat} (+{workers} wrk excl)" : $"BOX SELECT • {combat}")
                : (workers > 0 ? $"BOX SELECT • {workers} Worker{(workers == 1 ? "" : "s")}" : "BOX SELECT");
            _hud.SetLassoRect(sr, badge);
        }

        private void HandleLassoCommit(Rect2 worldRect)
        {
            if (_world == null || !_inMatch || _inReplayMode || _inMapEditor || _pauseMenuOpen) return;
            var combat = new System.Collections.Generic.List<int>();
            var workers = new System.Collections.Generic.List<int>();
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.Faction != _localFaction) continue;
                Vector2 gp = new(u.Position.X, u.Position.Y);
                if (worldRect.HasPoint(gp) || (u.Spec.IsFlying && worldRect.HasPoint(gp - new Vector2(0f, 30f))))
                {
                    if (u.IsWorker) workers.Add(u.Id);
                    else combat.Add(u.Id);
                }
            }
            bool combatOnly = combat.Count > 0;
            var picked = combatOnly ? combat : workers;
            if (picked.Count > 0)
            {
                bool additive = Godot.Input.IsKeyPressed(Key.Shift);
                if (!additive)
                    _selectedUnitIds.Clear();
                else if (_selectedUnitIds.Count == 0 && (_selectedUnitId >= 0 || _selectedSquadId >= 0))
                    _selectedUnitIds.AddRange(CollectActiveSelectionUnitIds());
                for (int pi = 0; pi < picked.Count; pi++)
                    if (!_selectedUnitIds.Contains(picked[pi])) _selectedUnitIds.Add(picked[pi]);
                _selectedUnitId = _selectedUnitIds[0];
                _selectedBuildingId = -1; _selectedSquadId = -1;
                SyncSelectionToViews();
                _audio.PlaySelectUnit();
                string label = combatOnly && workers.Count > 0
                    ? $"Selected {_selectedUnitIds.Count} combat units"
                    : $"Selected {_selectedUnitIds.Count} unit(s)";
                if (combatOnly && _selectedUnitIds.Count >= 1)
                {
                    int sqCnt = _world.GetFactionSquads(_localFaction).Count;
                    if (sqCnt < 4) label += $" — tap [{sqCnt + 1}+] or CMD -> New Co. to group";
                }
                _hud.ShowToast(label, new Color(0.52f, 0.96f, 0.68f));
            }
            if (_lassoModeEnabled)
            {
                _lassoModeEnabled = false;
                _camera.LassoModeEnabled = false;
                _hud.SetLassoActive(false);
            }
        }

        private void StartCustomMatch(string mapCode)
        {
            FlushActiveMatchTelemetry(evaluateAndSave: true);
            _localFaction = FactionId.Player;
            var preset = (MapPreset)Math.Clamp(_profile.Data.LastMapPreset, 0, WorldMap.PresetCount - 1);
            var diff = (SkirmishDifficulty)Math.Clamp(_profile.Data.LastDifficulty, 0, 2);
            var pRace = (RaceId)Math.Clamp(_profile.Data.LastPlayerRace, 0, 1);
            var eRace = (RaceId)Math.Clamp(_profile.Data.LastEnemyRace, 0, 1);
            var doc = (CommanderDoctrine)Math.Clamp(_profile.Data.LastDoctrine, 0, 4);
            AiStrategyStyle? forcedAi = _profile.Data.LastAiStrategy is >= 0 and <= 4 ? (AiStrategyStyle)_profile.Data.LastAiStrategy : null;
            _world = new SimulationWorld(seed: 1337, preset: preset, difficulty: diff, playerRace: pRace, enemyRace: eRace, customMapCode: mapCode, playerDoctrine: doc, forcedAiStrategy: forcedAi);
            if (_selectedMutators != BattleMutator.None) _world.ApplyMutators(_selectedMutators);
            ActivateMatchWorld();
            _hud.ShowToast($"Custom Map: {_world.Preset} (seed {_world.Seed})", new Color(0.54f, 0.94f, 0.62f));
        }

        private void SaveCurrentReplayIfMeaningful()
        {
            if (_world == null || _inReplayMode || _inMapEditor || _replayRecorder.FrameCount < 2) return;
            _lastReplayData = _replayRecorder.FinalizeMatch(_world);
            byte[] gz = MatchReplayCodec.SerializeCompressed(_lastReplayData, out _);
            _profile.SaveLatestReplay("FLGZ:" + Convert.ToBase64String(gz));
        }

        private bool SaveGameToSlot(int slot, bool silent)
        {
            if (_world == null || _inReplayMode || _inMapEditor || _lan.IsConnectedMatch || _world.Status != MatchStatus.Playing)
            {
                if (!silent) _hud.ShowToast("Cannot save right now.", new Color(1f, 0.56f, 0.42f));
                return false;
            }
            string appVer = ProjectSettings.GetSetting("application/config/version", "1.0.0").AsString();
            float origSpeed = _world.SimSpeed;
            if (_pauseMenuOpen && _world.SimSpeed <= 0.01f)
                _world.SimSpeed = _prePauseSpeed > 0.01f ? _prePauseSpeed : 1.0f;
            var meta = WorldSaveCodec.BuildMeta(_world, slot, appVer);
            string json = WorldSaveCodec.Serialize(_world, meta);
            _world.SimSpeed = origSpeed;
            bool ok = _profile.SaveMatchSlot(slot, json);
            if (ok) PersistLiveAccoladeDeltas();
            if (!silent)
            {
                _audio.PlayUiClick();
                _hud.ShowToast(ok ? (slot == 0 ? "Auto-Saved battle." : $"Saved to Slot {slot}!") : "Save failed (storage limit).", ok ? new Color(0.56f, 0.94f, 0.64f) : new Color(1f, 0.46f, 0.36f));
            }
            return ok;
        }

        private bool LoadGameFromSlot(int slot)
        {
            string? json = _profile.LoadMatchSlot(slot);
            if (string.IsNullOrWhiteSpace(json))
            {
                _hud.ShowToast(slot == 0 ? "No Auto-Save found." : $"Slot {slot} is empty.", new Color(1f, 0.72f, 0.36f));
                return false;
            }
            var loaded = WorldSaveCodec.Deserialize(json);
            if (loaded == null)
            {
                string? bak = _profile.LoadMatchSlotBackup(slot);
                if (!string.IsNullOrWhiteSpace(bak)) loaded = WorldSaveCodec.Deserialize(bak);
            }
            if (loaded == null)
            {
                _hud.ShowToast("Could not load save file.", new Color(1f, 0.46f, 0.36f));
                return false;
            }
            FlushActiveMatchTelemetry(evaluateAndSave: true);
            if (_lan != null && (_lan.IsHost || _lan.IsClient || _lan.IsSpectator))
            {
                _lan.Disconnect();
                _hud.SetSpectatorMode(false);
            }
            _localFaction = FactionId.Player;
            loaded.SimSpeed = (float.IsFinite(loaded.SimSpeed) && loaded.SimSpeed > 0.01f) ? Math.Clamp(loaded.SimSpeed, 0.5f, 2.0f) : 1.0f;
            _world = loaded;
            _prePauseSpeed = _world.SimSpeed;
            _autoSaveTimer = 120f;
            ActivateMatchWorld();
            _audio.PlayUiClick();
            _hud.ShowToast(slot == 0 ? "Resumed Auto-Save!" : $"Loaded Slot {slot}!", new Color(0.56f, 0.90f, 1f));
            return true;
        }

        private void OpenReplayTheater(MatchReplayData? overrideData)
        {
            MatchReplayData? data = overrideData ?? _lastReplayData;
            if (data == null)
            {
                string? saved = _profile.LoadLatestReplay();
                if (!string.IsNullOrWhiteSpace(saved))
                    data = MatchReplayCodec.Deserialize(saved);
            }
            if (data == null && _world != null && _replayRecorder.FrameCount >= 1)
                data = _replayRecorder.FinalizeMatch(_world);
            if (data == null)
            {
                _hud.ShowToast("Play a match first to record a replay!", new Color(1f, 0.72f, 0.36f));
                return;
            }
            if (_lan != null && (_lan.IsHost || _lan.IsClient || _lan.IsSpectator))
                _lan.Disconnect();
            _lastReplayData = data;
            _inMatch = false; _inMapEditor = false; _inReplayMode = true; _pauseMenuOpen = false;
            _camera.SuppressSingleFingerDrag = false;
            _replayFogMode = 0; _editorDragging = false; _editorStampKind = -1;
            _hud.SetReplayFogModeLabel(0);
            CancelPendingModes();
            _hud.SetMapEditorMode(false); _hud.SetSpectatorMode(false);
            var repPreset = (MapPreset)Math.Clamp(data.Header.MapPreset, 0, WorldMap.PresetCount - 1);
            var repPRace = (RaceId)Math.Clamp(data.Header.PlayerRace, 0, 1);
            var repERace = (RaceId)Math.Clamp(data.Header.EnemyRace, 0, 1);
            var repDiff = (SkirmishDifficulty)Math.Clamp(data.Header.Difficulty, 0, 2);
            if (data.Header.MissionId > 0)
                _world = SimulationWorld.CreateCampaignWorld(data.Header.MissionId, repDiff);
            else if (data.Header.IsTutorialMode)
                _world = SimulationWorld.CreateTutorialWorld();
            else if (data.Header.IsSurvivalMode)
                _world = SimulationWorld.CreateSurvivalWorld(repPRace, (CommanderDoctrine)0, data.Header.Seed);
            else
                _world = new SimulationWorld(data.Header.Seed, repPreset, repDiff, repPRace, repERace, data.Header.CustomMapCode, disableEnemyAi: data.Header.DisableEnemyAi);
            if (data.Header.Mutators != 0)
                _world.RestoreMutatorsAndBlessings((BattleMutator)data.Header.Mutators, 1f, 1f, 1f);
            _world.DisableEnemyAi = true;
            // Clear pre-spawned match entities so snapshot Seek reconstructs exact recorded Factions/Types/TileOrigins
            _world.Units.Clear();
            _world.Buildings.Clear();
            Array.Fill(_world.Map.BuildingOccupancy, -1);
            _world.Squads.Clear();
            _world.Commanders.Clear();
            _world.RelicDrops.Clear();
            _world.Map.RevealAll();
            _localFaction = FactionId.Player;
            _renderer.LocalFaction = _localFaction;
            _hud.LocalFaction = _localFaction;
            SyncRevealAllUnits();
            _audio.LocalFaction = _localFaction;
            _audio.LocalRaceIsXeno = _world.GetFaction(_localFaction).Race == RaceId.XenoHive;
            _audio.ResetMatchAudio();
            _hud.ClearSubtitle();
            _renderer.IsTitleDiorama = false;
            SyncProfileCosmeticsAndVisuals();
            _renderer.BindWorld(_world);
            _hud.BindWorld(_world, _camera);
            _hud.ShowGameplayHud();
            _hud.SetReplayMode(true);
            _camera.WorldBounds = new Vector2(_world.Map.WorldWidth, _world.Map.WorldHeight);
            _camera.MinZoom = (_world.Map.Width >= 112 || _world.Map.Height >= 76) ? 0.38f : 0.52f;
            _camera.InputEnabled = true;
            _replayPlayer = new ReplayPlayer(data) { Playing = true, Speed = 1.0f };
            _replayPlayer.Seek(_replayPlayer.StartTime, _world);
            _world.DrainEvents();
            var kp = _world.GetKeep(FactionId.Player);
            if (kp != null) _camera.FocusWorldPosition(new Vector2(kp.Center.X + 180f, kp.Center.Y - 80f));
        }

        private void ExitReplayToTitle()
        {
            _inReplayMode = false; _replayPlayer = null; _replayFogMode = 0;
            CancelPendingModes();
            _localFaction = FactionId.Player;
            _renderer.LocalFaction = FactionId.Player;
            _hud.LocalFaction = FactionId.Player;
            _audio.LocalFaction = FactionId.Player;
            SyncRevealAllUnits();
            _hud.SetReplayMode(false);
            _camera.InputEnabled = false;
            _renderer.CosmeticHeroAura = _profile.Data.SelectedHeroAura;
            _renderer.CosmeticHeroSkin = _profile.Data.SelectedHeroSkin;
            _renderer.CosmeticKeepBanner = _profile.Data.SelectedKeepBanner;
            _renderer.ColorblindMode = _profile.Data.ColorblindMode;
            _camera.ShakeScale = _profile.Data.ShakeScalePct / 100f;
            _camera.TouchPanSensitivity = _profile.Data.TouchPanSensitivityPct / 100f;
            _audio.ResetMatchAudio();
            _hud.ClearSubtitle();
            _hud.SetReplayFogModeLabel(0);
            _hud.SyncTitleConfig(_profile.Data); _hud.ShowTitleScreen();
        }

        private void OpenMapEditor()
        {
            if (_lan != null && (_lan.IsHost || _lan.IsClient || _lan.IsSpectator))
                _lan.Disconnect();
            _inMatch = false; _inReplayMode = false; _inMapEditor = true; _pauseMenuOpen = false;
            _replayFogMode = 0; _editorDragging = false; _editorStampKind = -1;
            _hud.SetReplayFogModeLabel(0);
            CancelPendingModes();
            _hud.SetReplayMode(false); _hud.SetSpectatorMode(false);
            var preset = (MapPreset)Math.Clamp(_profile.Data.LastMapPreset, 0, WorldMap.PresetCount - 1);
            var pRace = (RaceId)Math.Clamp(_profile.Data.LastPlayerRace, 0, 1);
            var eRace = (RaceId)Math.Clamp(_profile.Data.LastEnemyRace, 0, 1);
            _world = new SimulationWorld(1337, preset, SkirmishDifficulty.Lord, pRace, eRace, _profile.Data.CustomMapCode);
            _world.DisableEnemyAi = true;
            StripMaterializedCustomObjectivesForEditor(_world);
            _world.Map.RevealAll();
            _localFaction = FactionId.Player;
            _renderer.LocalFaction = _localFaction;
            _hud.LocalFaction = _localFaction;
            SyncRevealAllUnits();
            _audio.LocalFaction = _localFaction;
            _audio.LocalRaceIsXeno = _world.GetFaction(_localFaction).Race == RaceId.XenoHive;
            _audio.ResetMatchAudio();
            _hud.ClearSubtitle();
            _renderer.IsTitleDiorama = false;
            SyncProfileCosmeticsAndVisuals();
            _renderer.BindWorld(_world);
            _hud.BindWorld(_world, _camera);
            _hud.ShowGameplayHud();
            _hud.SetMapEditorMode(true);
            _hud.SetActiveBrush(_editorBrush, _editorBrushRadius);
            _hud.SetMapEditorCode(_world.Map.EncodeCustomMapCode());
            SyncMapEditorUndoRedoUi();
            _camera.WorldBounds = new Vector2(_world.Map.WorldWidth, _world.Map.WorldHeight);
            _camera.MinZoom = (_world.Map.Width >= 112 || _world.Map.Height >= 76) ? 0.38f : 0.52f;
            _camera.InputEnabled = true;
            _camera.SetZoomImmediate(0.76f);
            _camera.FocusWorldPosition(new Vector2(_world.Map.WorldWidth * 0.5f, _world.Map.WorldHeight * 0.5f));
        }

        private void CycleAlertHistoryOrKeep()
        {
            if (_world == null) return;
            if (_alertHistory.Count > 0)
            {
                if (_alertHistoryCursor >= _alertHistory.Count) _alertHistoryCursor = 0;
                var entry = _alertHistory[_alertHistoryCursor];
                int shownIdx = _alertHistoryCursor + 1;
                _alertHistoryCursor = (_alertHistoryCursor + 1) % _alertHistory.Count;
                _camera.FocusWorldPosition(new Vector2(entry.Pos.X, entry.Pos.Y));
                _hud.ShowToast($"Alert ({shownIdx}/{_alertHistory.Count}): {entry.Label}", new Color(1f, 0.86f, 0.40f));
                return;
            }
            var (alT, alPos, _) = _world.GetAlertState(_localFaction);
            if (alT > 0f && alPos.LengthSquared() > 1f)
            {
                _camera.FocusWorldPosition(new Vector2(alPos.X, alPos.Y));
                return;
            }
            var k = _world.GetKeep(_localFaction);
            if (k != null) _camera.FocusWorldPosition(new Vector2(k.Center.X, k.Center.Y));
        }

        private static void StripMaterializedCustomObjectivesForEditor(SimulationWorld w)
        {
            if (w.Map.CustomObjectives.Count == 0) return;
            for (int i = 0; i < w.Map.CustomObjectives.Count; i++)
            {
                var (tile, _) = w.Map.CustomObjectives[i];
                Vec2 wp = w.Map.TileToWorldCenter(tile.X, tile.Y);
                w.Shrines.RemoveAll(s => Vec2.Distance(s.Position, wp) < WorldMap.TileSize * 1.5f);
                w.ControlBeacons.RemoveAll(cb => Vec2.Distance(cb.Position, wp) < WorldMap.TileSize * 1.5f);
            }
        }

        private void SyncMapEditorUndoRedoUi()
        {
            if (_world == null) return;
            _hud.UpdateMapEditorUndoRedoState(_world.Map.EditorUndoCount > 0, _world.Map.EditorRedoCount > 0);
        }

        private void ExitMapEditorToTitle()
        {
            _audio.PlayUiClick();
            _inMapEditor = false; _editorDragging = false; _editorTouchDown = false; _editorTouchId = -1; _editorStampKind = -1;
            _camera.SuppressSingleFingerDrag = false;
            _hud.ClearMapEditorCodeFocus();
            CancelPendingModes();
            _localFaction = FactionId.Player;
            _renderer.LocalFaction = FactionId.Player;
            _hud.LocalFaction = FactionId.Player;
            _audio.LocalFaction = FactionId.Player;
            SyncRevealAllUnits();
            _hud.SetMapEditorMode(false);
            _camera.InputEnabled = false;
            _renderer.CosmeticHeroAura = _profile.Data.SelectedHeroAura;
            _renderer.CosmeticHeroSkin = _profile.Data.SelectedHeroSkin;
            _renderer.CosmeticKeepBanner = _profile.Data.SelectedKeepBanner;
            _renderer.ColorblindMode = _profile.Data.ColorblindMode;
            _camera.ShakeScale = _profile.Data.ShakeScalePct / 100f;
            _camera.TouchPanSensitivity = _profile.Data.TouchPanSensitivityPct / 100f;
            _audio.ResetMatchAudio(); _hud.ClearSubtitle();
            _hud.SyncTitleConfig(_profile.Data); _hud.ShowTitleScreen();
        }

        private bool _missionPillToggleFocus;
        private Func<Vec2, bool>? _isPosVisibleDelegate;

        private bool IsWorldPosVisible(Vec2 pos)
        {
            if (_world == null) return false;
            var vt = _world.Map.WorldToTile(pos);
            return _world.Map.GetFog(vt.X, vt.Y) == FogState.Visible;
        }

        private void FocusMissionOrSideQuest()
        {
            if (_world == null || !_inMatch) return;
            if (_world.IsTutorialMode || _world.IsSurvivalMode)
            {
                Vec2? focusPt = null;
                if (_world.IsTutorialMode)
                {
                    if (_world.TutorialStep == 2)
                        focusPt = _world.GetBuildingOfType(_localFaction, BuildingType.Barracks, true)?.Center;
                    else if (_world.TutorialStep == 3)
                        focusPt = _world.GetBuildingOfType(_localFaction, BuildingType.Watchtower, true)?.Center;
                    else if (_world.TutorialStep >= 4)
                    {
                        for (int i = 0; i < _world.Units.Count; i++)
                            if (_world.Units[i].IsAlive && _world.Units[i].Faction == FactionId.Enemy) { focusPt = _world.Units[i].Position; break; }
                    }
                }
                focusPt ??= _world.GetKeep(_localFaction)?.Center;
                if (focusPt.HasValue)
                {
                    _camera.FocusWorldPosition(new Vector2(focusPt.Value.X, focusPt.Value.Y));
                    _hud.AddMinimapPing(focusPt.Value, new Color(0.56f, 0.94f, 0.62f));
                    _hud.ShowToast(_world.GetMissionProgressText(), new Color(0.98f, 0.88f, 0.42f));
                    _audio.PlayUiClick();
                }
                return;
            }
            _missionPillToggleFocus = !_missionPillToggleFocus;
            if (_world.SideQuestActive && !_world.SideQuestCompleted && _world.SideQuestTargetPos.LengthSquared() > 1f && _missionPillToggleFocus)
            {
                _camera.FocusWorldPosition(new Vector2(_world.SideQuestTargetPos.X, _world.SideQuestTargetPos.Y));
                _hud.AddMinimapPing(_world.SideQuestTargetPos, new Color(1f, 0.86f, 0.28f));
                var sq = CampaignCatalog.GetSideQuest(_world.ActiveMissionId);
                string msg = sq != null ? $"BONUS: {sq.Description} ({sq.RewardSummary})" : $"BONUS: {_world.SideQuestTitle}";
                _hud.ShowToast(msg, new Color(1f, 0.88f, 0.36f));
                _audio.PlayUiClick();
                return;
            }
            Vec2? target = _world.GetPrimaryObjectiveTarget();
            if (target == null && _world.ActiveMissionGoalKind == MissionGoalKind.CollectRelics)
            {
                for (int i = 0; i < _world.RelicDrops.Count; i++)
                    if (!_world.RelicDrops[i].Collected && _world.RelicDrops[i].IsObjectiveRelic) { target = _world.RelicDrops[i].Position; break; }
            }
            else if (_world.ActiveMissionGoalKind == MissionGoalKind.CaptureRelays)
            {
                for (int i = 0; i < _world.ControlBeacons.Count; i++)
                    if (_world.ControlBeacons[i].Owner != _localFaction) { target = _world.ControlBeacons[i].Position; break; }
            }
            else if (_world.ActiveMissionGoalKind == MissionGoalKind.DestroyStructures)
            {
                for (int i = 0; i < _world.Buildings.Count; i++)
                    if (_world.Buildings[i].IsAlive && _world.Buildings[i].Faction == FactionId.Enemy && _world.Buildings[i].Type == _world.MissionGoalTargetBuilding)
                    { target = _world.Buildings[i].Center; break; }
            }
            if (!target.HasValue)
                target = _world.GetKeep(FactionId.Enemy)?.Center ?? _world.GetKeep(_localFaction)?.Center;
            if (target.HasValue)
            {
                _camera.FocusWorldPosition(new Vector2(target.Value.X, target.Value.Y));
                _hud.AddMinimapPing(target.Value, new Color(0.98f, 0.78f, 0.30f));
                _hud.ShowToast($"Objective: {_world.ActiveMissionObjective}", new Color(0.98f, 0.86f, 0.42f));
                _audio.PlayUiClick();
            }
        }

        private void StartCampaignMission(int missionId)
        {
            FlushActiveMatchTelemetry(evaluateAndSave: true);
            _localFaction = FactionId.Player;
            var spec = CampaignCatalog.GetMission(missionId);
            int priorMastery = spec != null ? _profile.Data.CountArcMasteredMissions(spec.CampaignArc) : 0;
            _world = SimulationWorld.CreateCampaignWorld(missionId, (SkirmishDifficulty)_profile.Data.CampaignDifficulty, priorMastery);
            ActivateMatchWorld();
            _hud.ShowToast($"{_world.ActiveMissionTitle} — {_world.ActiveMissionObjective}", new Color(1f, 0.88f, 0.42f));
            if (!string.IsNullOrEmpty(_world.ActiveMissionUnlockCallout))
                _hud.ShowToast(_world.ActiveMissionUnlockCallout, new Color(0.54f, 0.92f, 1f));
        }

        private void SyncProfileCosmeticsAndVisuals()
        {
            if (_profile == null) return;
            if (_renderer != null)
            {
                _renderer.CosmeticHeroAura = _profile.Data.SelectedHeroAura;
            _renderer.CosmeticHeroSkin = _profile.Data.SelectedHeroSkin;
                _renderer.CosmeticKeepBanner = _profile.Data.SelectedKeepBanner;
                _renderer.ColorblindMode = _profile.Data.ColorblindMode;
            }
            if (_camera != null)
            {
                _camera.ShakeScale = _profile.Data.ShakeScalePct / 100f;
                _camera.TouchPanSensitivity = _profile.Data.TouchPanSensitivityPct / 100f;
            }
            if (_hud != null)
                _hud.ColorblindMode = _profile.Data.ColorblindMode;
            SyncControlGroupPinsToHud();
        }

        private void CheckAndToastNewMedals()
        {
            if (_profile == null) return;
            var unlocked = _profile.Data.EvaluateAchievementsDetailed();
            _profile.Save();
            if (unlocked.Count == 1)
                _hud.ShowToast($"Medal Unlocked: {unlocked[0]}!", new Color(1f, 0.88f, 0.30f));
            else if (unlocked.Count > 1)
                _hud.ShowToast($"{unlocked.Count} Medals Unlocked: {unlocked[0]} & more!", new Color(1f, 0.88f, 0.30f));
        }

        private void PersistLiveAccoladeDeltas(bool evaluateAndSave = true)
        {
            if (_world == null || _world.IsTutorialMode || _lan.IsSpectator || _profile == null) return;
            int curSlain = _world.GetFactionStats(_localFaction).Slain;
            var acc = _world.GetFactionAccoladeStats(_localFaction);
            int dSlain = Math.Max(0, curSlain - _persistedSlain);
            int dBoss = Math.Max(0, acc.Bosses - _persistedBosses);
            int dRel = Math.Max(0, acc.Relics - _persistedRelics);
            if (dSlain > 0 || dBoss > 0 || dRel > 0)
            {
                _profile.Data.TotalEnemiesSlain += dSlain;
                _profile.Data.TotalBossesSlain += dBoss;
                _profile.Data.TotalRelicsClaimed += dRel;
                _persistedSlain = Math.Max(_persistedSlain, curSlain);
                _persistedBosses = Math.Max(_persistedBosses, acc.Bosses);
                _persistedRelics = Math.Max(_persistedRelics, acc.Relics);
                if (evaluateAndSave) CheckAndToastNewMedals();
            }
        }

        private void PersistLiveSurvivalProgress(bool evaluateAndSave = true)
        {
            if (_world == null || !_world.IsSurvivalMode || _lan.IsSpectator || _profile == null) return;
            bool changed = false;
            if (_world.SurvivalWave > _profile.Data.BestSurvivalWave) { _profile.Data.BestSurvivalWave = _world.SurvivalWave; changed = true; }
            if (_world.SurvivalScore > _profile.Data.BestSurvivalScore) { _profile.Data.BestSurvivalScore = _world.SurvivalScore; changed = true; }
            PersistLiveAccoladeDeltas(evaluateAndSave);
            if (changed && evaluateAndSave) CheckAndToastNewMedals();
        }

        private void FlushActiveMatchTelemetry(bool evaluateAndSave = true)
        {
            if (!_inMatch || _inReplayMode || _inMapEditor || _world == null || _lan.IsSpectator || _profile == null) return;
            PersistLiveSurvivalProgress(evaluateAndSave);
            PersistLiveAccoladeDeltas(evaluateAndSave);
        }

        private void RestartCurrentMode()
        {
            if (_lan != null && _lan.IsConnectedMatch)
            {
                _hud.ShowToast("Cannot restart an active LAN match.", new Color(0.95f, 0.80f, 0.45f));
                return;
            }
            PersistLiveSurvivalProgress();
            PersistLiveAccoladeDeltas();
            if (_world != null && _world.ActiveMissionId > 0)
                StartCampaignMission(_world.ActiveMissionId);
            else if (_world != null && _world.IsTutorialMode)
                StartTutorialMatch();
            else if (_world != null && _world.IsSurvivalMode)
                StartSurvivalMatch();
            else if (_world != null && !string.IsNullOrWhiteSpace(_world.CustomMapCode))
                StartCustomMatch(_world.CustomMapCode);
            else
                StartNewMatch();
        }

        private void ActivateMatchWorld()
        {
            if (_world == null) return;
            _inMatch = true; _inReplayMode = false; _inMapEditor = false; _pauseMenuOpen = false; _wasTacticallyPausedBeforeMenu = false; _prePauseSpeed = _world.SimSpeed > 0.01f ? _world.SimSpeed : 1.0f; _endModalShown = false; _accum = 0f; _autoSaveTimer = 120f;
            var initAcc = _world.GetFactionAccoladeStats(_localFaction);
            _persistedSlain = _world.GetFactionStats(_localFaction).Slain;
            _persistedBosses = initAcc.Bosses;
            _persistedRelics = initAcc.Relics;
            _hud.SetReplayMode(false); _hud.SetMapEditorMode(false);
            if (!_lan.IsSpectator) _hud.SetSpectatorMode(false);
            string appVer = ProjectSettings.GetSetting("application/config/version", "1.0.0").AsString();
            _replayRecorder.Begin(_world, appVer);
            CancelPendingModes();
            _alertHistory.Clear();
            _alertHistoryCursor = 0;
            for (int cgi = 0; cgi < _controlGroups.Length; cgi++) _controlGroups[cgi].Clear();
            _selectedUnitIds.Clear();
            SyncControlGroupPinsToHud();

            _camera.WorldBounds = new Vector2(_world.Map.WorldWidth, _world.Map.WorldHeight);
            _camera.MinZoom = (_world.Map.Width >= 112 || _world.Map.Height >= 76) ? 0.38f : 0.52f;
            _camera.InputEnabled = true;
            _renderer.LocalFaction = _localFaction;
            _hud.LocalFaction = _localFaction;
            SyncRevealAllUnits();
            _audio.LocalFaction = _localFaction;
            _audio.LocalRaceIsXeno = _world.GetFaction(_localFaction).Race == RaceId.XenoHive;
            _audio.ResetMatchAudio();
            _hud.ClearSubtitle();
            _renderer.IsTitleDiorama = false;
            SyncProfileCosmeticsAndVisuals();
            _renderer.BindWorld(_world);
            _hud.BindWorld(_world, _camera);
            _hud.ShowGameplayHud();

            var keep = _world.GetKeep(_localFaction);
            if (keep != null) _camera.FocusWorldPosition(new Vector2(keep.Center.X + 90f, keep.Center.Y - 40f));
            var squads = _world.GetFactionSquads(_localFaction);
            if (squads.Count > 0) SelectSquad(squads[0].Id); else ClearSelection();
        }

        public override void _Process(double delta)
        {
            _renderer.IsCutsceneActive = _hud.IsCutsceneVisible;
            _renderer.TopHudSafePx = _hud.GetTopCenterSafeY();
            if (_inMatch && !_inReplayMode && !_inMapEditor && !_pauseMenuOpen && _world != null && !_lan.IsSpectator && !_hud.IsRadialOrQuickMenuOpen
                && _camera.TryGetLongPressProgress(out Vector2 lpScreen, out float lpProg))
            {
                Vector2 wp = _camera.ScreenToWorld(lpScreen);
                bool onEntity = FindUnitAt(wp, _localFaction, 42f) != null
                    || (FindBuildingAt(wp, 16f) is { } lb && lb.Faction == _localFaction);
                _hud.SetLongPressCharge(true, lpScreen, lpProg, onEntity);
            }
            else if (!_hud.IsHudButtonHoldCharging)
            {
                _hud.SetLongPressCharge(false, Vector2.Zero, 0f, false);
            }

            if (_profileSaveDebounce > 0f)
            {
                _profileSaveDebounce -= (float)delta;
                if (_profileSaveDebounce <= 0f) _profile.Save();
            }
            if (_inMatch && _world != null)
            {
                PruneDeadSelection();
                _pinSyncTimer -= (float)delta;
                if (_pinSyncTimer <= 0f) { _pinSyncTimer = 0.5f; SyncControlGroupPinsToHud(); }
            }
            bool xenoMusic = _world != null && _world.GetFaction(_localFaction).Race == RaceId.XenoHive;
            bool bossActive = false;
            if (_inMatch && _world != null && _world.Status == MatchStatus.Playing)
            {
                if (_world.IsSurvivalMode && _world.SurvivalWave > 0 && _world.SurvivalWave % 5 == 0)
                {
                    // Only keep Boss music active while a Survival Boss is actually alive (clears cleanly on boss death!)
                    for (int bi = 0; bi < _world.Units.Count; bi++)
                    {
                        var bu = _world.Units[bi];
                        if (!bu.IsAlive || bu.Faction != FactionId.Enemy) continue;
                        if (bu.IsHero || bu.IsCustomScaledBoss || bu.Type is UnitType.HiveLeviathan or UnitType.BroodQueen or UnitType.Dragon or UnitType.Champion)
                        { bossActive = true; break; }
                    }
                }
                else if (_audio.CombatHeat > 0.25f)
                {
                    Vec2 camWorld = new(_camera.Position.X, _camera.Position.Y);
                    for (int bi = 0; bi < _world.Units.Count; bi++)
                    {
                        var bu = _world.Units[bi];
                        if (!bu.IsAlive || bu.Faction == _localFaction) continue;
                        bool isNeutralBossFighting = bu.Faction == FactionId.Neutral && SimulationWorld.IsNeutralBoss(bu.Type) && bu.State == UnitState.Combat;
                        if (bu.Faction == FactionId.Neutral && !isNeutralBossFighting) continue;
                        if (!(bu.IsHero || bu.Type == UnitType.HiveLeviathan || isNeutralBossFighting)) continue;
                        Int2 bt = _world.Map.WorldToTile(bu.Position);
                        if (_world.Map.GetFog(bt.X, bt.Y) != FogState.Visible) continue;
                        if (bu.State == UnitState.Combat || Vec2.DistanceSquared(bu.Position, camWorld) <= 950f * 950f)
                        { bossActive = true; break; }
                    }
                }
            }
            if (bossActive) _bossMusicHoldTimer = 4.0f;
            else if (_bossMusicHoldTimer > 0f) { _bossMusicHoldTimer -= (float)delta; bossActive = _bossMusicHoldTimer > 0f; }
            MatchStatus ResolveLocalMatchStatus() => _world == null
                ? MatchStatus.Playing
                : (_localFaction == FactionId.Enemy && _world.Status is MatchStatus.Victory or MatchStatus.Defeat
                    ? (_world.Status == MatchStatus.Victory ? MatchStatus.Defeat : MatchStatus.Victory)
                    : _world.Status);
            MatchStatus localStatus = ResolveLocalMatchStatus();
            RaceId localRace = _world?.GetFaction(_localFaction).Race ?? RaceId.IronCrown;
            bool briefingOpen = _hud.IsCampaignBriefingVisible;
            bool matchOrReplayAudio = (_inMatch && !briefingOpen) || _inReplayMode || _inMapEditor;
            _audio.LocalRaceIsXeno = matchOrReplayAudio && localRace == RaceId.XenoHive;
            float replayHeat = 0f;
            if (_inReplayMode && _world != null && _replayPlayer != null && _replayPlayer.Playing)
            {
                int fighting = 0;
                for (int ri = 0; ri < _world.Units.Count; ri++)
                    if (_world.Units[ri].IsAlive && _world.Units[ri].State == UnitState.Combat) fighting++;
                replayHeat = Math.Clamp(fighting * 0.08f + _world.Projectiles.Count * 0.06f, 0f, 1f);
            }
            bool dramaActive = (!matchOrReplayAudio && (_hud.IsLoreCodexVisible || briefingOpen)) || (_inMatch && !briefingOpen && _hud.IsCutsceneVisible);
            bool audioSoftened = _pauseMenuOpen || _hud.HasOpenSubModal || (_inReplayMode && _replayPlayer != null && !_replayPlayer.Playing);
            MatchStatus musicStatus = (_inMapEditor || briefingOpen) ? MatchStatus.Playing : localStatus;
            _audio.SetMusicState(matchOrReplayAudio, audioSoftened, _splash.IsPlaying, _world?.NightFactor ?? 0f, replayHeat, xenoMusic, !_inMapEditor && bossActive, dramaActive, musicStatus, _world?.Preset ?? MapPreset.TwinFords);
            _audio.UpdateAmbience(matchOrReplayAudio, audioSoftened, _world?.IsNight ?? false, _world?.CurrentWeather ?? WeatherKind.Clear, _world?.Preset ?? MapPreset.TwinFords, localRace);
#if DEBUG
            if (_trailer != null && _trailer.Active)
            {
                _trailer.Tick((float)delta, this, _inMatch ? _world : null, _camera, _renderer, _hud, _audio, StartNewMatch);
            }
#endif
            if (_judge != null && _judge.Active)
            {
                _judge.Tick(
                    (float)delta,
                    this,
                    _world,
                    _camera,
                    _renderer,
                    _hud,
                    _audio,
                    () =>
                    {
                        int prevP = _profile.Data.LastPlayerRace, prevE = _profile.Data.LastEnemyRace;
                        _profile.Data.LastPlayerRace = (int)RaceId.IronCrown;
                        _profile.Data.LastEnemyRace = (int)RaceId.XenoHive;
                        StartNewMatch();
                        _profile.Data.LastPlayerRace = prevP;
                        _profile.Data.LastEnemyRace = prevE;
                    },
                    () =>
                    {
                        int prevP = _profile.Data.LastPlayerRace, prevE = _profile.Data.LastEnemyRace;
                        _profile.Data.LastPlayerRace = (int)RaceId.XenoHive;
                        _profile.Data.LastEnemyRace = (int)RaceId.IronCrown;
                        StartNewMatch();
                        _profile.Data.LastPlayerRace = prevP;
                        _profile.Data.LastEnemyRace = prevE;
                    },
                    SelectUnit,
                    SelectSquad,
                    SelectBuilding,
                    SetPauseMenuOpen,
                    bt => { _placingBuilding = bt; _renderer.PlacingBuildingType = bt; },
                    OpenMapEditor,
                    () => OpenReplayTheater(_replayRecorder.CurrentData),
                    ExitMapEditorToTitle,
                    StartSurvivalMatch,
                    StartTutorialMatch,
                    idx => BindControlGroup(idx),
                    HandleWorldLongPress);
            }
            if (_inReplayMode && _replayPlayer != null && _world != null)
            {
                _camera.AllowLongPress = false;
                if (_judge?.Active != true)
                    _camera.InputEnabled = !_hud.HasOpenSubModal;
                if (!_hud.HasOpenSubModal)
                {
                    _replayPlayer.Step((float)delta, _world);
                    if (_replayAutoFollow && _replayPlayer.Playing && _replayPlayer.Data.Bookmarks.Count > 0)
                    {
                        var bms = _replayPlayer.Data.Bookmarks;
                        for (int bi = bms.Count - 1; bi >= 0; bi--)
                        {
                            float dtBm = _replayPlayer.CurrentTime - bms[bi].TimeSec;
                            if (dtBm >= 0f && dtBm <= 1.2f)
                            {
                                Vector2 target = new(bms[bi].X, bms[bi].Y);
                                _camera.FocusWorldPosition(_camera.Position.Lerp(target, Math.Clamp((float)delta * 3.5f, 0f, 1f)));
                                break;
                            }
                        }
                    }
                }
                if (_replayFogMode == 0) { _renderer.LocalFaction = FactionId.Player; _hud.LocalFaction = FactionId.Player; _world.Map.RevealAll(); }
                else
                {
                    var rf = _replayFogMode == 1 ? FactionId.Player : FactionId.Enemy;
                    _renderer.LocalFaction = rf;
                    _hud.LocalFaction = rf;
                    _world.UpdateFogOfWar(rf);
                }
                SyncRevealAllUnits();
                _hud.UpdateReplayBar(_replayPlayer.CurrentTime, _replayPlayer.Duration, _replayPlayer.Playing, _replayPlayer.Speed, _world, _replayPlayer.Data.Bookmarks.Count, _replayPlayer.Data.Bookmarks, _replayPlayer.StartTime);
                _world.DrainEvents();
                _hud.Refresh(0f, false);
                return;
            }
            if (_inMapEditor && _world != null)
            {
                bool modalBlocking = _hud.HasOpenSubModal;
                _camera.AllowLongPress = false;
                if (_judge?.Active != true)
                    _camera.InputEnabled = !modalBlocking;
                _camera.SuppressSingleFingerDrag = !modalBlocking && _editorStampKind < 0;
                Vector2 ptrScreen = _editorTouchDown ? _editorTouchPos : GetViewport().GetMousePosition();
                Vector2 mWorld = _camera.ScreenToWorld(ptrScreen);
                _renderer.CursorWorldPos = mWorld;
                bool mouseDown = !modalBlocking && _editorStampKind < 0 && (_editorTouchDown || (Godot.Input.IsMouseButtonPressed(MouseButton.Left) && GetViewport().GuiGetHoveredControl() == null));
                if (mouseDown)
                {
                    _hud.ClearMapEditorCodeFocus();
                    Int2 dtile = _world.Map.WorldToTile(new Vec2(mWorld.X, mWorld.Y));
                    if (_world.Map.CanPaintTileBrushChange(dtile.X, dtile.Y, _editorBrush, _editorBrushRadius))
                    {
                        if (!_editorDragging) { _world.Map.PushEditorUndo(); _editorDragging = true; }
                        if (_world.Map.PaintTileBrush(dtile.X, dtile.Y, _editorBrush, _editorBrushRadius))
                        {
                            _hud.SetMapEditorCode(_world.Map.EncodeCustomMapCode());
                            SyncMapEditorUndoRedoUi();
                            double nowSec = Time.GetTicksMsec() * 0.001;
                            if (nowSec - _lastEditorPaintClickSec >= 0.09)
                            {
                                _lastEditorPaintClickSec = nowSec;
                                _audio.PlayUiClick();
                            }
                        }
                    }
                }
                else _editorDragging = false;
                _hud.Refresh(0f, false);
                return;
            }
            if (!_inMatch || _world == null)
            {
                // Keep Title Screen diorama alive with gentle ambient camera pan!
                if (!_inMatch && _world != null && !_splash.IsPlaying)
                {
                    var k = _world.GetKeep(FactionId.Player);
                    if (k != null)
                    {
                        float t = (float)Time.GetTicksMsec() * 0.00028f;
                        _camera.FocusWorldPosition(new Vector2(k.Center.X + 80f + MathF.Sin(t) * 65f, k.Center.Y - 40f + MathF.Cos(t * 0.7f) * 32f));
                    }
                    _world.Step(FixedDt * 0.4f);
                    _world.DrainEvents();
                }
                return;
            }

            if (_judge?.Active != true)
            {
                _camera.InputEnabled = _inMatch && !_pauseMenuOpen && !_hud.HasOpenSubModal && !_hud.IsBlockingCutsceneVisible && !_endModalShown;
                _camera.AllowLongPress = !HasPendingMode();
                bool isTouch = _isTouchDevice || OS.HasFeature("android") || OS.HasFeature("ios");
                _renderer.CursorWorldPos = (isTouch && _placingBuilding.HasValue)
                    ? _camera.Position
                    : _camera.ScreenToWorld(GetViewport().GetMousePosition());
                bool guiHovered = GetViewport().GuiGetHoveredControl() != null;
                _renderer.SuppressWorldHover = _pauseMenuOpen || _hud.HasOpenSubModal || _hud.IsRadialOrQuickMenuOpen || guiHovered || isTouch;
                _renderer.SuppressBuildingGhost = _pauseMenuOpen || _hud.HasOpenSubModal || (!isTouch && guiHovered);
                _renderer.SuppressPendingReticle = _pauseMenuOpen || _hud.HasOpenSubModal || (!isTouch && guiHovered) || (isTouch && HasPendingTacticalMapOrder());
            }
            _camera.SuppressSingleFingerDrag = false;
            if ((!_pauseMenuOpen && !_hud.HasOpenSubModal) || _lan.IsConnectedMatch)
            {
                if (!_lan.IsClient && !_lan.IsSpectator)
                {
                    // Gentle 0.25x tactical slow-mo in single-player Survival while picking 1 of 3 War Blessings (or opening cutscene)!
                    float stepScale = (!_lan.IsConnectedMatch && _world.IsSurvivalMode && _world.PendingBlessingChoices.Count > 0) ? 0.25f : 1.0f;
                    _accum += (float)delta * stepScale;
                    int steps = 0;
                    while (_accum >= FixedDt && steps < 4) { _world.Step(FixedDt); _accum -= FixedDt; steps++; }
                }
                else
                {
                    // Smoothly extrapolate remote units between 10 Hz LAN snapshots so Client & Spectator motion stays fluid
                    float rdt = MathF.Min((float)delta, 0.05f);
                    float decay = MathF.Exp(-8.5f * rdt);
                    for (int ri = 0; ri < _world.Units.Count; ri++)
                    {
                        var ru = _world.Units[ri];
                        if (!ru.IsAlive || ru.IsHiddenInside || ru.Velocity.LengthSquared() < 1f) continue;
                        ru.Position = new Vec2(
                            Math.Clamp(ru.Position.X + ru.Velocity.X * rdt, 0f, _world.Map.WorldWidth),
                            Math.Clamp(ru.Position.Y + ru.Velocity.Y * rdt, 0f, _world.Map.WorldHeight));
                        ru.Velocity *= decay;
                    }
                }
                if (_lan.IsHost && _lan.IsConnectedMatch)
                {
                    _netSnapTimer -= (float)delta;
                    if (_netSnapTimer <= 0f) { _netSnapTimer = 0.10f; _lan.BroadcastSnapshot(_world); }
                }
                else if (!_inReplayMode && !_inMapEditor && !_world.IsTutorialMode && _world.Status == MatchStatus.Playing)
                {
                    _autoSaveTimer -= (float)delta;
                    if (_autoSaveTimer <= 0f)
                    {
                        _autoSaveTimer = 120f;
                        SaveGameToSlot(0, silent: true);
                    }
                }
                float recStepScale = (!_lan.IsClient && !_lan.IsSpectator && !_lan.IsConnectedMatch && _world.IsSurvivalMode && _world.PendingBlessingChoices.Count > 0) ? 0.25f : 1.0f;
                var events = _world.DrainEvents();
                _replayRecorder.RecordTick(_world, (float)delta * recStepScale * _world.SimSpeed, events);
                if (events.Count > 0)
                {
                    _judge?.ObserveEvents(events);
                    _renderer.ConsumeSimEvents(events);
                    bool suppressCampaignWinVoice = _world.ActiveMissionId > 0 && ResolveLocalMatchStatus() == MatchStatus.Victory
                        && !string.IsNullOrEmpty(CampaignCatalog.GetMission(_world.ActiveMissionId)?.VictoryEpilogue);
                    _isPosVisibleDelegate ??= IsWorldPosVisible;
                    _audio.ConsumeSimEvents(events, new Vec2(_camera.Position.X, _camera.Position.Y),
                        isVisible: _isPosVisibleDelegate,
                        suppressVictoryVoice: suppressCampaignWinVoice);
                    for (int i = 0; i < events.Count; i++)
                    {
                        var ev = events[i];
                        if (ev.Kind == SimEventKind.ObjectiveUpdated)
                        {
                            _hud.ShowToast(ev.Text, ev.Faction == FactionId.Rogue ? new Color(1.0f, 0.62f, 0.24f) : new Color(0.46f, 1.0f, 0.78f));
                        }
                        if (ev.Kind == SimEventKind.CinematicLine)
                        {
                            var parts = ev.Text.Split('|');
                            if (parts.Length >= 5)
                            {
                                var portrait = Enum.IsDefined((UnitType)(int)MathF.Round(ev.Value))
                                    ? (UnitType)(int)MathF.Round(ev.Value)
                                    : UnitType.Footman;
                                bool gentleMidTip = parts[3] != "1" || _world.ElapsedTime >= 6.0f;
                                float lineDur = string.IsNullOrEmpty(parts[2]) ? 4.8f : MathF.Max(7.8f, _audio.GetVoiceDurationSec(parts[2]) + 0.6f);
                                _hud.ShowCutsceneLine(parts[0], parts[1], portrait, ev.Faction, parts[4], lineDur, hideHud: !gentleMidTip);
                                _audio.PlayCinematicVoice(parts[2]);
                                if (parts[3] == "1" && _judge?.Active != true)
                                {
                                    _world.Map.RevealCircle(ev.Position, 7f);
                                    if (_world.ElapsedTime < 6.0f)
                                        _camera.FocusWorldPosition(new Vector2(ev.Position.X, ev.Position.Y));
                                    else
                                    {
                                        _hud.AddMinimapPing(ev.Position, AlertCategory.Army);
                                        RecordAlertHistory(ev.Position, parts[0]);
                                    }
                                }
                            }
                            continue;
                        }
                        if (ev.Kind == SimEventKind.UnderAttack)
                        {
                            var cat = (AlertCategory)Math.Clamp((int)MathF.Round(ev.Value), 0, 5);
                            if (ev.Faction == _localFaction) _hud.AddMinimapPing(ev.Position, cat);
                            if (ev.Faction == _localFaction) RecordAlertHistory(ev.Position, cat == AlertCategory.Keep ? "Base Under Attack" : (cat == AlertCategory.Hero ? "Hero In Danger" : (cat == AlertCategory.Workers ? "Workers Attacked" : "Combat Alert")));
                            if (ev.Faction == _localFaction && cat is AlertCategory.Keep or AlertCategory.Workers or AlertCategory.Hero or AlertCategory.Expansion)
                            {
                                bool isXenoP = _world.GetFaction(_localFaction).Race == RaceId.XenoHive;
                                string alertMsg = cat switch
                                {
                                    AlertCategory.Keep => isXenoP ? "OVERHIVE UNDER SIEGE!" : "KEEP UNDER SIEGE!",
                                    AlertCategory.Workers => isXenoP ? "DRONES UNDER ATTACK!" : "PEASANTS UNDER ATTACK!",
                                    AlertCategory.Hero => "HERO IN DANGER!",
                                    _ => isXenoP ? "NEST UNDER ATTACK!" : "OUTPOST UNDER ATTACK!"
                                };
                                Color alertCol = cat switch
                                {
                                    AlertCategory.Keep => _profile.Data.ColorblindMode ? new Color(1f, 0.72f, 0.14f) : new Color(1f, 0.24f, 0.24f),
                                    AlertCategory.Workers => new Color(1f, 0.80f, 0.22f),
                                    AlertCategory.Hero => new Color(1f, 0.44f, 0.90f),
                                    _ => new Color(1f, 0.56f, 0.22f)
                                };
                                _hud.ShowToast(alertMsg, alertCol);
                                if (_profile.Data.SubtitlesEnabled && !_hud.IsCutsceneVisible) _hud.ShowSubtitle($"[ALERT] {alertMsg}", 3.5f);
                            }
                        }
                        else if (ev.Kind == SimEventKind.HeroLevelUp && ev.Faction == _localFaction)
                        {
                            string lvMsg = string.IsNullOrEmpty(ev.Text) ? "Hero Leveled Up!" : ev.Text;
                            if ((int)ev.Value == 3) lvMsg += " — LV.3 TALENT READY!";
                            else if ((int)ev.Value == 6) lvMsg += " — ULTIMATE + TALENT READY!";
                            _hud.ShowToast(lvMsg, new Color(1f, 0.88f, 0.32f));
                            RecordAlertHistory(ev.Position, lvMsg);
                        }
                        else if (ev.Kind == SimEventKind.UnitDied && ev.Faction == _localFaction)
                        {
                            var dp = ev.Text.Split('|');
                            if (dp.Length >= 3 && int.TryParse(dp[2], out int hLin) && hLin > 0)
                            {
                                bool isXenoP = _world.GetFaction(_localFaction).Race == RaceId.XenoHive;
                                string fallMsg = isXenoP
                                    ? "[HERO FALLEN] A Brood Hero has perished — revive at the Overhive!"
                                    : "[HERO FALLEN] Your Hero has fallen — revive at the Altar of Lords!";
                                if (_profile.Data.SubtitlesEnabled && !_hud.IsCutsceneVisible) _hud.ShowSubtitle(fallMsg, 4.5f);
                            }
                        }
                        else if (ev.Kind == SimEventKind.BuildingDestroyed)
                        {
                            Int2 bTile = _world.Map.WorldToTile(ev.Position);
                            if (ev.Faction == _localFaction || _world.Map.GetFog(bTile.X, bTile.Y) == FogState.Visible)
                                _camera.AddShake(9f);
                            if (!string.IsNullOrEmpty(ev.Text) && ev.Text.Contains("WARD_PYLON", StringComparison.Ordinal))
                                _hud.ShowToast(ev.Faction == _localFaction ? "Ward Pylon lost!" : "Ward Pylon shattered! Shield weakened!", ev.Faction == _localFaction ? new Color(1f, 0.34f, 0.28f) : new Color(0.42f, 0.94f, 1f));
                        }
                        else if (ev.Kind == SimEventKind.HeroAbilityCast || (ev.Kind == SimEventKind.AttackRanged && ev.Text == "BOULDER_HIT"))
                        {
                            Int2 shTile = _world.Map.WorldToTile(ev.Position);
                            bool shakeVisible = ev.Faction == _localFaction || _world.Map.GetFog(shTile.X, shTile.Y) == FogState.Visible;
                            if (shakeVisible)
                            {
                                if (ev.Kind == SimEventKind.AttackRanged) _camera.AddShake(4.2f);
                                else if (ev.Text.Contains("ULT") || ev.Text.Contains("TECTONIC_GORE")) _camera.AddShake(7.5f);
                                else if (ev.Text.Contains("METEOR") || ev.Text.Contains("BILE_NOVA") || ev.Text.Contains("ARCHON_SLAM") || ev.Text.Contains("BOSS")) _camera.AddShake(5.0f);
                                else if (ev.Text.Contains("CALL_TO_ARMS") || ev.Text.Contains("RELAY_CAPTURED") || ev.Text.Contains("TOWN_PORTAL")) _camera.AddShake(3.8f);
                                else if (ev.Text == "FIREBREATH") _camera.AddShake(2.2f);
                            }
                        }

                        // Route major announcements into top-center HUD toast lane so combat HP bars stay crisp
                        if (ev.Kind == SimEventKind.HeroAscended)
                        {
                            bool isHostile = ev.Faction != _localFaction;
                            string clean = ev.Text.StartsWith("HERO: ") ? ev.Text.Substring(6) : ev.Text;
                            bool standaloneBanner = clean.StartsWith("BOSS SLAIN!", StringComparison.Ordinal)
                                || clean.StartsWith("BONUS COMPLETE:", StringComparison.Ordinal)
                                || clean.StartsWith("DAWN RELIEF:", StringComparison.Ordinal)
                                || clean.StartsWith("APEX RELIEF:", StringComparison.Ordinal)
                                || clean.StartsWith("REVIVED:", StringComparison.Ordinal);
                            string msg = standaloneBanner
                                ? clean
                                : (isHostile ? (clean.Contains("DREADLORD") ? clean : $"ENEMY HERO: {clean}") : $"HERO: {clean}");
                            _hud.ShowToast(msg, isHostile ? new Color(1f, 0.30f, 0.26f) : new Color(1f, 0.86f, 0.32f));
                            if (clean.StartsWith("BOSS SLAIN!", StringComparison.Ordinal) && _profile.Data.SubtitlesEnabled && !_hud.IsCutsceneVisible)
                                _hud.ShowSubtitle($"[BOSS] {clean}", 4.2f);
                            if (IsLanClient && !isHostile && !standaloneBanner && ev.Text.StartsWith("HERO: ", StringComparison.Ordinal))
                            {
                                _profile.Data.TotalHeroesAscended++;
                                CheckAndToastNewMedals();
                            }
                        }
                        else if ((ev.Kind == SimEventKind.Promoted || ev.Kind == SimEventKind.CommanderOrder) && ev.Faction == _localFaction)
                            _hud.ShowToast(ev.Text, new Color(0.96f, 0.82f, 0.38f));
                        else if (ev.Kind == SimEventKind.RelicCollected && ev.Faction == _localFaction)
                            _hud.ShowToast(ev.Value > 0.5f ? $"Relic Resonance Surge! {ev.Text} (+50 Ore & Healed)" : ev.Text, new Color(0.98f, 0.86f, 0.38f));
                        else if ((ev.Kind == SimEventKind.UpgradeComplete || ev.Kind == SimEventKind.BuildingComplete) && ev.Faction == _localFaction)
                        {
                            string cleanTxt = ev.Text == "XENO_HIVE_READY" ? "Hive Structure Morphed!" : ev.Text;
                            _hud.ShowToast(cleanTxt, new Color(0.48f, 0.92f, 0.68f));
                        }
                        else if (ev.Kind == SimEventKind.OrderIssued && ev.Text.StartsWith("GUARDIAN_SEAL|", StringComparison.Ordinal) && ev.Faction == _localFaction)
                        {
                            int gCnt = Math.Max(1, (int)MathF.Round(ev.Value));
                            _hud.ShowToast($"Relic Sealed — Slay {gCnt} nearby Guardian{(gCnt == 1 ? "" : "s")} first!", new Color(1f, 0.44f, 0.30f));
                        }
                        else if (ev.Kind == SimEventKind.OrderIssued && ev.Text.StartsWith("SURVIVAL_BOSS|", StringComparison.Ordinal))
                        {
                            var sp = ev.Text.Split('|');
                            string wLabel = sp.Length >= 3 ? $"BOSS WAVE {sp[1]}: {sp[2]}!" : "BOSS WAVE INBOUND!";
                            _hud.ShowToast(wLabel, new Color(1f, 0.28f, 0.24f));
                            if (_profile.Data.SubtitlesEnabled && !_hud.IsCutsceneVisible) _hud.ShowSubtitle($"[SURVIVAL] {wLabel}", 4.2f);
                            _hud.AddMinimapPing(ev.Position, AlertCategory.Army);
                            RecordAlertHistory(ev.Position, wLabel);
                            PersistLiveSurvivalProgress();
                        }
                        else if (ev.Kind == SimEventKind.OrderIssued && ev.Text.StartsWith("SURVIVAL_WAVE|", StringComparison.Ordinal))
                        {
                            var sp = ev.Text.Split('|');
                            string wLabel = sp.Length >= 3 ? $"WAVE {sp[1]}: {sp[2]}" : "SURVIVAL WAVE INBOUND";
                            _hud.ShowToast(wLabel, new Color(1f, 0.78f, 0.26f));
                            if (_profile.Data.SubtitlesEnabled && !_hud.IsCutsceneVisible) _hud.ShowSubtitle($"[SURVIVAL] {wLabel}", 3.6f);
                            _hud.AddMinimapPing(ev.Position, AlertCategory.Army);
                            PersistLiveSurvivalProgress();
                        }
                        else if (ev.Kind == SimEventKind.OrderIssued && ev.Text.StartsWith("SUPPLY_CACHE|", StringComparison.Ordinal) && ev.Faction == _localFaction)
                        {
                            string cName = ev.Text.Length > 13 ? ev.Text.Substring(13) : "Supply Cache";
                            _hud.ShowToast($"Supply Cache dropped: {cName} (+40 Ore)!", new Color(1f, 0.88f, 0.34f));
                            _hud.AddMinimapPing(ev.Position, AlertCategory.Army);
                            RecordAlertHistory(ev.Position, $"Supply Cache: {cName}");
                        }
                        else if (ev.Kind == SimEventKind.OrderIssued && ev.Text.StartsWith("WAR BLESSING AVAILABLE!", StringComparison.Ordinal) && ev.Faction == _localFaction)
                            _hud.ShowToast(ev.Text, new Color(0.86f, 0.56f, 1f));
                        else if (ev.Kind == SimEventKind.OrderIssued && ev.Text.StartsWith("RELIC STORM:", StringComparison.Ordinal))
                        {
                            _hud.ShowToast(ev.Text, new Color(1f, 0.86f, 0.30f));
                            _hud.AddMinimapPing(ev.Position, AlertCategory.Army);
                            RecordAlertHistory(ev.Position, ev.Text);
                        }
                        else if (ev.Kind == SimEventKind.OrderIssued && ev.Text == "WORKER_IDLE_BUILDER" && ev.Faction == _localFaction)
                        {
                            _hud.ShowToast("Builder finished & is now idle [.]", new Color(1f, 0.84f, 0.28f));
                            _audio.PlayUiClick();
                        }
                        else if (ev.Kind == SimEventKind.OrderIssued && (ev.Text == "ORE_DEPLETED" || ev.Text == "TIMBER_DEPLETED") && ev.Faction == _localFaction)
                        {
                            string depMsg = ev.Text == "ORE_DEPLETED" ? "Ore vein exhausted! Seek expansion" : "Forest grove cleared! Reassign workers";
                            _hud.ShowToast(depMsg, new Color(1f, 0.62f, 0.26f));
                            if (_profile.Data.SubtitlesEnabled && !_hud.IsCutsceneVisible) _hud.ShowSubtitle($"[ECONOMY] {depMsg}", 3.5f);
                        }
                        else if (ev.Kind == SimEventKind.OrderIssued && ev.Text.Contains(':') &&
                            (ev.Faction == _localFaction || ev.Text.StartsWith("HIVE MIND:") || ev.Text.StartsWith("ALERT:") || ev.Text.StartsWith("IRON CROWN:") || ev.Text.StartsWith("REINFORCEMENTS:")))
                            _hud.ShowToast(ev.Text, ev.Text.StartsWith("HIVE") || ev.Text.StartsWith("Elder") ? new Color(0.86f, 0.42f, 1f) : new Color(0.96f, 0.86f, 0.42f));
                    }
                }
            }

            _hud.Refresh(_world.SimSpeed, _renderer.ShowAllZones);

            if (_world.Status != MatchStatus.Playing && !_endModalShown)
            {
                // Recompute AFTER _world.Step(FixedDt) so the tick that triggers Victory never reads stale MatchStatus.Playing!
                localStatus = ResolveLocalMatchStatus();
                _audio.SetMusicState(_inMatch, _pauseMenuOpen, _splash.IsPlaying, _world.NightFactor, 0f, xenoMusic, bossActive, dramaActive, localStatus, _world.Preset);
                _endModalShown = true; _pauseMenuOpen = false; _camera.InputEnabled = false;
                SaveCurrentReplayIfMeaningful();
                List<string>? endRewards = null;
                if (!_lan.IsSpectator)
                {
                int preStars = _profile.Data.CountTotalCampaignStars();
                bool[] preAuras = { _profile.Data.IsAuraUnlocked(0), _profile.Data.IsAuraUnlocked(1), _profile.Data.IsAuraUnlocked(2), _profile.Data.IsAuraUnlocked(3) };
                bool[] preBanners = { _profile.Data.IsBannerUnlocked(0), _profile.Data.IsBannerUnlocked(1), _profile.Data.IsBannerUnlocked(2), _profile.Data.IsBannerUnlocked(3) };
                if (!_world.IsTutorialMode && !_world.IsSurvivalMode) _profile.Data.MatchesPlayed++;
                if (localStatus == MatchStatus.Victory && !_world.IsTutorialMode)
                {
                    _profile.Data.Wins++;
                    if (_profile.Data.BestWinSeconds <= 0f || _world.ElapsedTime < _profile.Data.BestWinSeconds)
                        _profile.Data.BestWinSeconds = _world.ElapsedTime;
                    if (_world.ActiveMissionId >= 1 && _world.ActiveMissionId <= 16)
                    {
                        _profile.Data.CompletedMissionMask |= 1 << (_world.ActiveMissionId - 1);
                        int diffStars = Math.Clamp((int)_world.Difficulty + 1, 1, 3);
                        if (_profile.Data.MissionBestDifficulty == null || _profile.Data.MissionBestDifficulty.Length < 17)
                        {
                            var resized = _profile.Data.MissionBestDifficulty ?? Array.Empty<int>();
                            Array.Resize(ref resized, 17);
                            _profile.Data.MissionBestDifficulty = resized;
                        }
                        _profile.Data.MissionBestDifficulty[_world.ActiveMissionId] = Math.Max(_profile.Data.MissionBestDifficulty[_world.ActiveMissionId], diffStars);
                        if (_world.SideQuestCompleted)
                            _profile.Data.SideQuestsCompletedMask |= 1 << _world.ActiveMissionId;
                        if (_world.ActiveMissionId <= 8 && _world.ActiveMissionId >= _profile.Data.HighestCampaignMissionUnlocked)
                            _profile.Data.HighestCampaignMissionUnlocked = Math.Min(8, _world.ActiveMissionId + 1);
                        else if (_world.ActiveMissionId >= 9 && _world.ActiveMissionId >= _profile.Data.HighestXenoCampaignUnlocked)
                            _profile.Data.HighestXenoCampaignUnlocked = Math.Min(16, _world.ActiveMissionId + 1);
                    }
                }
                if (_world.IsSurvivalMode)
                {
                    if (_world.SurvivalWave > _profile.Data.BestSurvivalWave) _profile.Data.BestSurvivalWave = _world.SurvivalWave;
                    if (_world.SurvivalScore > _profile.Data.BestSurvivalScore) _profile.Data.BestSurvivalScore = _world.SurvivalScore;
                }
                if (_world.IsTutorialMode && localStatus == MatchStatus.Victory)
                    _profile.Data.TutorialCompleted = true;
                PersistLiveAccoladeDeltas(evaluateAndSave: false);
                if (localStatus == MatchStatus.Victory && !_world.IsTutorialMode)
                {
                    if (localRace == RaceId.XenoHive) _profile.Data.XenoWins++;
                    else _profile.Data.CrownWins++;
                }
                var newMedalNames = _profile.Data.EvaluateAchievementsDetailed();
                int newMedals = newMedalNames.Count;
                _profile.Save();
                _hud.SyncMasteryArmory(_profile.Data);
                int earnedStars = Math.Max(0, _profile.Data.CountTotalCampaignStars() - preStars);
                endRewards = new List<string>();
                if (earnedStars > 0) endRewards.Add($"+{earnedStars} Mastery Star{(earnedStars == 1 ? "" : "s")} ({_profile.Data.CountTotalCampaignStars()}/48)");
                for (int ai = 1; ai < 4; ai++)
                    if (!preAuras[ai] && _profile.Data.IsAuraUnlocked(ai))
                        endRewards.Add($"Aura Unlocked: {PlayerProfileData.GetAuraName(ai)}");
                for (int bi = 1; bi < 4; bi++)
                    if (!preBanners[bi] && _profile.Data.IsBannerUnlocked(bi))
                        endRewards.Add($"Banner Unlocked: {PlayerProfileData.GetBannerName(bi)}");
                for (int mi = 0; mi < newMedalNames.Count; mi++)
                    endRewards.Add($"Medal: {newMedalNames[mi]}");
                if (newMedals == 1)
                    _hud.ShowToast($"Medal Unlocked: {newMedalNames[0]}!", new Color(1f, 0.88f, 0.30f));
                else if (newMedals > 1)
                    _hud.ShowToast($"{newMedals} Medals Unlocked: {newMedalNames[0]} & more!", new Color(1f, 0.88f, 0.30f));
                }
                if (_profile.Data.SubtitlesEnabled && !_hud.IsCutsceneVisible)
                {
                    bool hasCampEpilogue = localStatus == MatchStatus.Victory && _world.ActiveMissionId > 0
                        && !string.IsNullOrEmpty(CampaignCatalog.GetMission(_world.ActiveMissionId)?.VictoryEpilogue);
                    if (!hasCampEpilogue)
                    {
                        RaceId myR = _world.GetFaction(_localFaction).Race;
                        RaceId foeR = _world.GetFaction(_localFaction == FactionId.Player ? FactionId.Enemy : FactionId.Player).Race;
                        string endSub = _world.IsSurvivalMode
                            ? $"[MATCH] Survival complete — {_world.SurvivalWave} waves endured!"
                            : (_world.IsTutorialMode
                                ? (localStatus == MatchStatus.Victory ? "[MATCH] Tutorial complete! You are ready for battle." : "[MATCH] Tutorial ended.")
                                : (localStatus == MatchStatus.Victory
                                    ? (_world.ActiveMissionId > 0 && _world.ActiveMissionGoalKind != MissionGoalKind.DestroyStronghold
                                        ? "[MATCH] Victory! Mission objective complete."
                                        : (foeR == RaceId.XenoHive ? "[MATCH] Victory! The enemy Overhive has fallen." : "[MATCH] Victory! The enemy stronghold has fallen."))
                                    : (myR == RaceId.XenoHive ? "[MATCH] Defeat — your Overhive has fallen." : "[MATCH] Defeat — your stronghold has fallen.")));
                        _hud.ShowSubtitle(endSub, 4.5f);
                    }
                }
                _hud.ShowEndModal(localStatus, _world.ElapsedTime, _world.ActiveMissionId, _world, endRewards);
            }
        }

        private void HandleWorldTap(Vector2 worldPos)
        {
            if (!_inMapEditor && !_inReplayMode && IsInstanceValid(_renderer))
            {
                Vector2 tapScreen = _renderer.GetCanvasTransform() * worldPos;
                if (_hud.TryHitEdgeAlert(tapScreen, out Vec2 edgeTarget))
                {
                    _camera.FocusWorldPosition(new Vector2(edgeTarget.X, edgeTarget.Y));
                    _audio.PlayUiClick();
                    return;
                }
            }
            if (_inMapEditor && _world != null)
            {
                if (_hud.HasOpenSubModal) { _editorDragging = false; return; }
                _hud.ClearMapEditorCodeFocus();
                Int2 tile = _world.Map.WorldToTile(new Vec2(worldPos.X, worldPos.Y));
                if (_editorStampKind >= 0)
                {
                    if (_world.Map.StampObjective(tile.X, tile.Y, (byte)_editorStampKind))
                    {
                        _audio.PlayBuildPlace();
                        _hud.SetMapEditorCode(_world.Map.EncodeCustomMapCode());
                        SyncMapEditorUndoRedoUi();
                        string nm = _editorStampKind == 0 ? "Healing Fountain" : (_editorStampKind == 1 ? "Merchant Camp" : "Starwarden Relay");
                        _hud.ShowToast($"Stamped {nm}!", new Color(0.56f, 0.94f, 0.62f));
                    }
                    else
                    {
                        _audio.PlayError();
                        _hud.ShowToast("Cannot stamp here — pick walkable open ground!", new Color(1f, 0.56f, 0.42f));
                    }
                    return;
                }
                // Single-click brush painting is already pushed + painted on press by _Process; avoid double undo push on tap release!
                if (!_editorDragging && _world.Map.CanPaintTileBrushChange(tile.X, tile.Y, _editorBrush, _editorBrushRadius))
                {
                    _world.Map.PushEditorUndo();
                    if (_world.Map.PaintTileBrush(tile.X, tile.Y, _editorBrush, _editorBrushRadius))
                    {
                        _audio.PlayUiClick();
                        _hud.SetMapEditorCode(_world.Map.EncodeCustomMapCode());
                        SyncMapEditorUndoRedoUi();
                    }
                }
                return;
            }
            if (_inReplayMode || _lan.IsSpectator) return;
            if (!_inMatch || _pauseMenuOpen || _world == null) return;
            _renderer.CursorWorldPos = worldPos;

            if (_placingBuilding.HasValue)
            {
                BuildingType bt = _placingBuilding.Value;
                BuildingSpec spec = GameCatalog.GetBuilding(bt);
                Int2 tile = _world.Map.WorldToTile(new Vec2(worldPos.X, worldPos.Y));
                Int2 origin = new(tile.X - spec.WidthTiles / 2, tile.Y - spec.HeightTiles / 2);
                if (_lan.IsClient && _lan.IsConnectedMatch)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.PlaceBuilding, IntArg = (int)bt, X = origin.X, Y = origin.Y });
                    _audio.PlayBuildPlace();
                    _renderer.SpawnCommandPing(worldPos, new Color(0.56f, 0.90f, 1f));
                    CancelPendingModes();
                    return;
                }
                if (_world.PlaceBuilding(_localFaction, bt, origin, out _))
                {
                    _audio.PlayBuildPlace();
                    _renderer.SpawnCommandPing(worldPos, new Color(0.45f, 1f, 0.56f));
                    CancelPendingModes();
                }
                else
                {
                    _audio.PlayError();
                    _world.CheckPlaceBuilding(_localFaction, bt, origin, out string failReason);
                    string msg = string.IsNullOrEmpty(failReason) ? "Cannot place here" : failReason;
                    _renderer.SpawnFloatingText(worldPos, msg, new Color(1f, 0.42f, 0.36f), 1.0f);
                    _hud.ShowToast(msg, new Color(1f, 0.46f, 0.36f));
                }
                return;
            }

            if (_pendingMoveUnitId >= 0)
            {
                if (IsLanClient)
                {
                    if (_selectedUnitIds.Count > 1)
                        SendLanGroupCommand(NetCmdKind.MoveUnit, _selectedUnitIds, new Vec2(worldPos.X, worldPos.Y));
                    else
                        _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.MoveUnit, EntityId = _pendingMoveUnitId, X = worldPos.X, Y = worldPos.Y });
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(worldPos, new Color(0.28f, 0.96f, 0.80f));
                }
                else if (_selectedUnitIds.Count > 1)
                {
                    _world.IssueGroupMove(_selectedUnitIds, new Vec2(worldPos.X, worldPos.Y), _groupFormation);
                    _audio.PlayOrderMove();
                    var leadMv = _world.GetUnit(_selectedUnitIds[0]);
                    if (leadMv != null) _audio.PlayUnitOrderVoice(leadMv, "move");
                    _renderer.SpawnCommandPing(worldPos, new Color(0.28f, 0.96f, 0.80f));
                }
                else if (_world.IssueUnitMove(_pendingMoveUnitId, new Vec2(worldPos.X, worldPos.Y)))
                {
                    _audio.PlayOrderMove();
                    var mvU = _world.GetUnit(_pendingMoveUnitId);
                    if (mvU != null) _audio.PlayUnitOrderVoice(mvU, "move");
                    _renderer.SpawnCommandPing(worldPos, new Color(0.28f, 0.96f, 0.80f));
                }
                CancelPendingModes();
                return;
            }

            if (_pendingAttackMoveUnitId >= 0)
            {
                bool shiftQueue = Godot.Input.IsKeyPressed(Key.Shift);
                var amDest = new Vec2(worldPos.X, worldPos.Y);
                if (shiftQueue)
                {
                    if (IsLanClient)
                    {
                        if (_selectedUnitIds.Count > 1)
                            SendLanGroupCommand(NetCmdKind.EnqueueWaypoint, _selectedUnitIds, amDest, intArg: 1);
                        else _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.EnqueueWaypoint, EntityId = _pendingAttackMoveUnitId, X = amDest.X, Y = amDest.Y, IntArg = 1 });
                    }
                    else if (_selectedUnitIds.Count > 1)
                        _world.EnqueueGroupWaypoint(_selectedUnitIds, amDest, attackMove: true, _groupFormation);
                    else _world.EnqueueUnitWaypoint(_pendingAttackMoveUnitId, amDest, attackMove: true);
                    _hud.ShowToast("Attack-Move waypoint queued", new Color(1f, 0.56f, 0.36f));
                }
                else if (IsLanClient)
                {
                    if (_selectedUnitIds.Count > 1) SendLanGroupCommand(NetCmdKind.AttackMove, _selectedUnitIds, amDest);
                    else _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.AttackMove, EntityId = _pendingAttackMoveUnitId, X = worldPos.X, Y = worldPos.Y });
                }
                else if (_selectedUnitIds.Count > 1)
                    _world.IssueGroupAttackMove(_selectedUnitIds, amDest, _groupFormation);
                else
                    _world.IssueUnitAttackMove(_pendingAttackMoveUnitId, amDest);
                _audio.PlayOrderMove();
                var amU = _world.GetUnit(_selectedUnitIds.Count > 1 ? _selectedUnitIds[0] : _pendingAttackMoveUnitId);
                if (amU != null) _audio.PlayUnitOrderVoice(amU, "attack");
                _renderer.SpawnCommandPing(worldPos, new Color(1f, 0.42f, 0.30f), CommandPingKind.AttackMove);
                if (!shiftQueue) CancelPendingModes();
                return;
            }

            if (_pendingPatrolUnitId >= 0)
            {
                if (IsLanClient)
                {
                    if (_selectedUnitIds.Count > 1) SendLanGroupCommand(NetCmdKind.Patrol, _selectedUnitIds, new Vec2(worldPos.X, worldPos.Y));
                    else _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.Patrol, EntityId = _pendingPatrolUnitId, X = worldPos.X, Y = worldPos.Y });
                }
                else if (_selectedUnitIds.Count > 1)
                    _world.IssueGroupPatrol(_selectedUnitIds, new Vec2(worldPos.X, worldPos.Y), _groupFormation);
                else
                    _world.IssueUnitPatrol(_pendingPatrolUnitId, new Vec2(worldPos.X, worldPos.Y));
                _audio.PlayOrderMove();
                var patU = _world.GetUnit(_selectedUnitIds.Count > 1 ? _selectedUnitIds[0] : _pendingPatrolUnitId);
                if (patU != null) _audio.PlayUnitOrderVoice(patU, "move");
                _renderer.SpawnCommandPing(worldPos, new Color(0.38f, 0.82f, 1.0f));
                _hud.ShowToast("Patrol route set!", new Color(0.46f, 0.86f, 1f));
                CancelPendingModes();
                return;
            }

            if (_pendingBombardUnitId >= 0)
            {
                var bombIds = new List<int>();
                var activeIds = CollectActiveSelectionUnitIds();
                for (int bi = 0; bi < activeIds.Count; bi++)
                {
                    var bu = _world.GetUnit(activeIds[bi]);
                    if (bu != null && bu.IsAlive && !bu.IsHiddenInside && bu.Faction == _localFaction && bu.CanAttackGround)
                        bombIds.Add(bu.Id);
                }
                if (bombIds.Count == 0) bombIds.Add(_pendingBombardUnitId);
                int ordered = 0;
                for (int bi = 0; bi < bombIds.Count; bi++)
                {
                    int bid = bombIds[bi];
                    if (IsLanClient)
                    {
                        _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.AttackGround, EntityId = bid, X = worldPos.X, Y = worldPos.Y });
                        ordered++;
                    }
                    else if (_world.IssueUnitAttackGround(bid, new Vec2(worldPos.X, worldPos.Y)))
                        ordered++;
                }
                if (ordered > 0)
                {
                    _audio.PlayOrderMove();
                    var bombU = _world.GetUnit(bombIds[0]);
                    if (bombU != null) _audio.PlayUnitOrderVoice(bombU, "siege");
                    _renderer.SpawnCommandPing(worldPos, new Color(1.0f, 0.56f, 0.16f));
                    _hud.ShowToast(ordered > 1 ? $"Bombardment locked ({ordered} siege)!" : "Bombardment target locked!", new Color(1.0f, 0.72f, 0.28f));
                }
                CancelPendingModes();
                return;
            }

            if (_pendingMoveSquadId >= 0)
            {
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SquadMove, EntityId = _pendingMoveSquadId, X = worldPos.X, Y = worldPos.Y });
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(worldPos, new Color(0.28f, 0.96f, 0.80f));
                }
                else if (_world.IssueSquadMove(_pendingMoveSquadId, new Vec2(worldPos.X, worldPos.Y)))
                {
                    _audio.PlayOrderMove();
                    PlaySquadVoice(_pendingMoveSquadId, "move");
                    _renderer.SpawnCommandPing(worldPos, new Color(0.28f, 0.96f, 0.80f));
                }
                CancelPendingModes();
                return;
            }

            if (_pendingRallyBuildingId >= 0)
            {
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SetBuildingRally, EntityId = _pendingRallyBuildingId, X = worldPos.X, Y = worldPos.Y });
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(worldPos, new Color(1f, 0.86f, 0.34f));
                    _hud.ShowToast("Rally Point Set", new Color(0.54f, 0.88f, 1f));
                }
                else if (_world.SetBuildingRallyPoint(_pendingRallyBuildingId, new Vec2(worldPos.X, worldPos.Y)))
                {
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(worldPos, new Color(1f, 0.86f, 0.34f));
                    _hud.ShowToast("Rally Point Set", new Color(0.54f, 0.88f, 1f));
                }
                CancelPendingModes();
                return;
            }

            if (_pendingAssignSquadId >= 0)
            {
                var sq = _world.GetSquad(_pendingAssignSquadId);
                if (sq == null) { CancelPendingModes(); return; }
                Vec2 aTap = new(worldPos.X, worldPos.Y);
                UnitEntity? pick = null; float pDist = 42f;
                for (int i = 0; i < _world.Units.Count; i++)
                {
                    var u = _world.Units[i];
                    if (!u.IsAlive || u.IsHiddenInside || u.Faction != _localFaction || !u.IsCombatUnit || u.IsLieutenant) continue;
                    float d = Vec2.Distance(aTap, u.Position);
                    if (d < pDist) { pDist = d; pick = u; }
                }
                if (pick != null)
                {
                    if (IsLanClient)
                    {
                        if (sq.MemberIds.Count >= GameCatalog.MaxSquadMembers)
                        {
                            _renderer.SpawnFloatingText(worldPos, "Company full", new Color(1f, 0.44f, 0.36f), 0.9f);
                            CancelPendingModes();
                            return;
                        }
                        _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 0, EntityId = pick.Id, TargetId = sq.Id });
                        Color sc = WorldRenderer.GetSquadColor(sq.ColorIndex, _profile.Data.ColorblindMode);
                        _audio.PlayOrderHorn();
                        _renderer.SpawnCommandPing(new Vector2(pick.Position.X, pick.Position.Y), sc);
                        _hud.ShowToast($"{pick.Spec.Name} -> {sq.Name}", sc);
                        int estCnt = sq.MemberIds.Count + 1;
                        if (estCnt >= GameCatalog.MaxSquadMembers) CancelPendingModes();
                        else _hud.SetModeBanner($"Tap soldiers to assign to {sq.Name} ({estCnt}/{GameCatalog.MaxSquadMembers})");
                        return;
                    }
                    if (_world.AssignUnitToSquad(pick.Id, sq.Id))
                    {
                        Color sc = WorldRenderer.GetSquadColor(sq.ColorIndex, _profile.Data.ColorblindMode);
                        _audio.PlayOrderHorn();
                        _renderer.SpawnCommandPing(new Vector2(pick.Position.X, pick.Position.Y), sc);
                        _hud.ShowToast($"{pick.Spec.Name} -> {sq.Name}", sc);
                        if (sq.MemberIds.Count >= GameCatalog.MaxSquadMembers) CancelPendingModes();
                        else _hud.SetModeBanner($"Tap soldiers to assign to {sq.Name} ({sq.MemberIds.Count}/{GameCatalog.MaxSquadMembers})");
                    }
                    else
                    {
                        _renderer.SpawnFloatingText(worldPos, "Company full", new Color(1f, 0.44f, 0.36f), 0.9f);
                        CancelPendingModes();
                    }
                }
                else
                {
                    _hud.ShowToast("Tap a friendly soldier to assign (workers & officers excluded)", new Color(0.96f, 0.82f, 0.36f));
                }
                return;
            }

            if (_pendingOrderType.HasValue && _pendingOrderSquadId >= 0)
            {
                var ord = _pendingOrderType.Value;
                if (IsLanClient)
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SquadOrder, EntityId = _pendingOrderSquadId, IntArg = (int)ord, X = worldPos.X, Y = worldPos.Y });
                else
                    _world.IssueSquadOrder(_pendingOrderSquadId, ord, new Vec2(worldPos.X, worldPos.Y));
                bool atk = ord == SquadOrderType.AttackTarget || ord == SquadOrderType.HuntArea;
                if (atk) _audio.PlayOrderAttack(); else _audio.PlayOrderMove();
                PlaySquadVoice(_pendingOrderSquadId, ord switch { SquadOrderType.HuntArea => "hunt", SquadOrderType.AttackTarget => "attack", _ => "hold" });
                _renderer.SpawnCommandPing(worldPos, atk ? new Color(1f, 0.36f, 0.30f) : new Color(0.36f, 0.88f, 1f));
                CancelPendingModes();
                return;
            }

            // 1. Friendly unit click (or Sunpriest/Acolyte smart heal when clicking a wounded ally)
            UnitEntity? friendly = FindUnitAt(worldPos, _localFaction, 38f);
            if (friendly != null)
            {
                if (_selectedUnitId >= 0 && _selectedUnitId != friendly.Id)
                {
                    var selU = _world.GetUnit(_selectedUnitId);
                    if (selU != null && selU.IsAlive && selU.CanHeal && friendly.HpRatio < 0.98f)
                    {
                        if (IsLanClient)
                            _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.MoveUnit, EntityId = selU.Id, X = friendly.Position.X, Y = friendly.Position.Y });
                        else
                            _world.IssueUnitMove(selU.Id, friendly.Position);
                        _audio.PlayOrderMove();
                        _audio.PlayUnitOrderVoice(selU, "heal");
                        _renderer.SpawnCommandPing(new Vector2(friendly.Position.X, friendly.Position.Y), new Color(0.36f, 1f, 0.72f));
                        _hud.ShowToast($"Healing {friendly.DisplayName}", new Color(0.42f, 1f, 0.74f));
                        return;
                    }
                }
                _audio.PlaySelectUnit();
                TriggerUnitSelectVoice(friendly);
                if (Godot.Input.IsKeyPressed(Key.Shift) && (_selectedUnitIds.Count > 0 || _selectedUnitId >= 0 || _selectedSquadId >= 0))
                {
                    if (_selectedUnitIds.Count == 0)
                    {
                        var seeded = CollectActiveSelectionUnitIds();
                        for (int si = 0; si < seeded.Count; si++)
                            if (!_selectedUnitIds.Contains(seeded[si])) _selectedUnitIds.Add(seeded[si]);
                    }
                    if (_selectedUnitIds.Contains(friendly.Id))
                    {
                        if (_selectedUnitIds.Count > 1) _selectedUnitIds.Remove(friendly.Id);
                    }
                    else _selectedUnitIds.Add(friendly.Id);
                    _selectedUnitId = _selectedUnitIds[0];
                    _selectedBuildingId = -1;
                    _selectedSquadId = -1;
                    SyncSelectionToViews();
                }
                else if (friendly.IsLieutenant && friendly.SquadId >= 0) SelectSquad(friendly.SquadId);
                else SelectUnit(friendly.Id);
                return;
            }

            // 2. Hostile unit click (context smart attack for selected combat unit, multi-selection, or company)
            if (_selectedSquadId >= 0 || _selectedUnitId >= 0 || _selectedUnitIds.Count > 0)
            {
                UnitEntity? enemy = FindHostileUnitAt(worldPos, 40f);
                if (enemy != null)
                {
                    if (_selectedSquadId >= 0)
                    {
                        if (IsLanClient)
                            _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SquadOrder, EntityId = _selectedSquadId, IntArg = (int)SquadOrderType.AttackTarget, TargetId = enemy.Id, X = enemy.Position.X, Y = enemy.Position.Y });
                        else
                            _world.IssueSquadAttackTarget(_selectedSquadId, enemy.Position, targetUnitId: enemy.Id);
                        _audio.PlayOrderAttack();
                        PlaySquadVoice(_selectedSquadId, "attack");
                        _renderer.SpawnCommandPing(new Vector2(enemy.Position.X, enemy.Position.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                        _hud.ShowToast($"Company attacking {enemy.DisplayName}", new Color(1f, 0.48f, 0.38f));
                        return;
                    }
                    if (_selectedUnitIds.Count > 1)
                    {
                        _selectedUnitIds.RemoveAll(id => { var cu = _world.GetUnit(id); return cu == null || !cu.IsAlive || cu.IsHiddenInside; });
                        if (_selectedUnitIds.Count == 1) _selectedUnitId = _selectedUnitIds[0];
                        if (_selectedUnitIds.Count > 1)
                        {
                            if (IsLanClient)
                            {
                                var atkIds = new System.Collections.Generic.List<int>();
                                for (int i = 0; i < _selectedUnitIds.Count; i++)
                                {
                                    var mu = _world.GetUnit(_selectedUnitIds[i]);
                                    if (mu != null && mu.IsAlive && !mu.IsHiddenInside && mu.IsCombatUnit && SimulationWorld.CanAttackUnit(mu, enemy))
                                        atkIds.Add(mu.Id);
                                }
                                if (atkIds.Count > 0)
                                {
                                    SendLanGroupCommand(NetCmdKind.AttackUnit, atkIds, enemy.Position, targetId: enemy.Id);
                                    _audio.PlayOrderAttack();
                                    _renderer.SpawnCommandPing(new Vector2(enemy.Position.X, enemy.Position.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                                    _hud.ShowToast($"{atkIds.Count} units attacking {enemy.DisplayName}", new Color(1f, 0.48f, 0.38f));
                                    return;
                                }
                            }
                            else
                            {
                                int issued = _world.IssueGroupAttackUnit(_selectedUnitIds, enemy.Id);
                                if (issued > 0)
                                {
                                    _audio.PlayOrderAttack();
                                    _renderer.SpawnCommandPing(new Vector2(enemy.Position.X, enemy.Position.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                                    _hud.ShowToast($"{issued} units attacking {enemy.DisplayName}", new Color(1f, 0.48f, 0.38f));
                                    return;
                                }
                            }
                            _hud.ShowToast(enemy.Spec.IsFlying ? "Melee units cannot hit flying units" : "Selected units cannot attack that target", new Color(1f, 0.56f, 0.34f));
                            return;
                        }
                    }
                    var selU = _world.GetUnit(_selectedUnitId);
                    if (selU != null && selU.IsAlive && selU.IsCombatUnit)
                    {
                        if (!SimulationWorld.CanAttackUnit(selU, enemy))
                        {
                            _hud.ShowToast("Melee units cannot hit flying targets", new Color(1f, 0.56f, 0.34f));
                            return;
                        }
                        if (IsLanClient)
                        {
                            _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.AttackUnit, EntityId = selU.Id, TargetId = enemy.Id });
                            _audio.PlayOrderAttack();
                            _renderer.SpawnCommandPing(new Vector2(enemy.Position.X, enemy.Position.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                            return;
                        }
                        if (_world.IssueUnitAttackUnit(selU.Id, enemy.Id))
                        {
                            _audio.PlayOrderAttack();
                            _renderer.SpawnCommandPing(new Vector2(enemy.Position.X, enemy.Position.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                            _hud.ShowToast($"{selU.DisplayName} attacking {enemy.DisplayName}", new Color(1f, 0.48f, 0.38f));
                            return;
                        }
                    }
                }
            }

            // 3. Building click (smart build/repair, dojo/stables training, resource drop-off, enemy siege, or select)
            BuildingEntity? bld = FindBuildingAt(worldPos);
            if (bld != null)
            {
                if (bld.Faction != _localFaction)
                {
                    if (_selectedSquadId >= 0)
                    {
                        if (IsLanClient)
                            _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SquadOrder, EntityId = _selectedSquadId, TargetId = bld.Id, IntArg = (int)SquadOrderType.AttackTarget, X = bld.Center.X, Y = bld.Center.Y });
                        else
                            _world.IssueSquadAttackTarget(_selectedSquadId, bld.Center, targetBuildingId: bld.Id);
                        _audio.PlayOrderAttack();
                        PlaySquadVoice(_selectedSquadId, "attack");
                        _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                        _hud.ShowToast($"Company sieging {bld.Spec.ShortName}", new Color(1f, 0.48f, 0.38f));
                        return;
                    }
                    if (_selectedUnitIds.Count > 1)
                    {
                        if (IsLanClient)
                        {
                            var bAtkIds = new System.Collections.Generic.List<int>();
                            for (int i = 0; i < _selectedUnitIds.Count; i++)
                            {
                                var mu = _world.GetUnit(_selectedUnitIds[i]);
                                if (mu != null && mu.IsAlive && !mu.IsHiddenInside && mu.IsCombatUnit)
                                    bAtkIds.Add(mu.Id);
                            }
                            if (bAtkIds.Count > 0)
                            {
                                SendLanGroupCommand(NetCmdKind.AttackBuilding, bAtkIds, bld.Center, targetId: bld.Id);
                                _audio.PlayOrderAttack();
                                _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                                _hud.ShowToast($"{bAtkIds.Count} units sieging {bld.Spec.ShortName}", new Color(1f, 0.48f, 0.38f));
                                return;
                            }
                        }
                        else
                        {
                            int issued = _world.IssueGroupAttackBuilding(_selectedUnitIds, bld.Id);
                            if (issued > 0)
                            {
                                _audio.PlayOrderAttack();
                                _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                                _hud.ShowToast($"{issued} units sieging {bld.Spec.ShortName}", new Color(1f, 0.48f, 0.38f));
                                return;
                            }
                        }
                    }
                    if (_selectedUnitId >= 0)
                    {
                        var selU = _world.GetUnit(_selectedUnitId);
                        if (selU != null && selU.IsAlive && selU.IsCombatUnit && IsLanClient)
                        {
                            _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.AttackBuilding, EntityId = selU.Id, TargetId = bld.Id });
                            _audio.PlayOrderAttack();
                            _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                            return;
                        }
                        if (selU != null && selU.IsAlive && selU.IsCombatUnit && _world.IssueUnitAttackBuilding(selU.Id, bld.Id))
                        {
                            _audio.PlayOrderAttack();
                            _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                            _hud.ShowToast($"{selU.DisplayName} sieging {bld.Spec.ShortName}", new Color(1f, 0.48f, 0.38f));
                            return;
                        }
                    }
                }
                else
                {
                    if (_selectedUnitIds.Count > 1)
                    {
                        bool canWorkBld = (!bld.IsConstructed && !bld.IsMorphing) || (bld.IsConstructed && !bld.Spec.IsOrganic && bld.Hp < bld.MaxHp);
                        if (canWorkBld)
                        {
                            int sentB = 0;
                            for (int gi = 0; gi < _selectedUnitIds.Count; gi++)
                            {
                                var gu = _world.GetUnit(_selectedUnitIds[gi]);
                                if (gu == null || !gu.IsAlive || !gu.IsWorker) continue;
                                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.WorkerBuildOrRepair, EntityId = gu.Id, TargetId = bld.Id }); sentB++; }
                                else if (_world.OrderWorkerToBuildOrRepair(gu.Id, bld.Id)) sentB++;
                            }
                            if (sentB > 0)
                            {
                                _audio.PlayBuildClick();
                                _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.86f, 0.34f), CommandPingKind.Gather);
                                _hud.ShowToast($"{sentB} worker{(sentB == 1 ? "" : "s")} -> {(bld.IsConstructed ? "Repair" : "Build")} {bld.Spec.ShortName}", new Color(1f, 0.86f, 0.38f));
                                return;
                            }
                        }
                        if (bld.IsConstructed && (bld.Type == BuildingType.Keep || bld.Type == BuildingType.Overhive || bld.Type == BuildingType.LumberMill))
                        {
                            int retCnt = 0;
                            for (int gi = 0; gi < _selectedUnitIds.Count; gi++)
                            {
                                var gu = _world.GetUnit(_selectedUnitIds[gi]);
                                if (gu == null || !gu.IsAlive || !gu.IsWorker || gu.CarriedAmount <= 0) continue;
                                if (bld.Type == BuildingType.LumberMill && gu.CarriedResourceKind != TileKind.Forest) continue;
                                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.WorkerReturnResources, EntityId = gu.Id }); retCnt++; }
                                else if (_world.OrderWorkerReturnResources(gu.Id)) retCnt++;
                            }
                            if (retCnt > 0)
                            {
                                _audio.PlayOrderMove();
                                _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(0.55f, 0.94f, 0.48f), CommandPingKind.Gather);
                                _hud.ShowToast($"{retCnt} worker{(retCnt == 1 ? "" : "s")} returning resources", new Color(0.55f, 0.94f, 0.48f));
                                return;
                            }
                        }
                    }
                    if (_selectedUnitId >= 0)
                    {
                        var selU = _world.GetUnit(_selectedUnitId);
                        bool canWorkSelBld = (!bld.IsConstructed && !bld.IsMorphing) || (bld.IsConstructed && !bld.Spec.IsOrganic && bld.Hp < bld.MaxHp);
                        if (selU != null && selU.IsAlive && selU.IsWorker && canWorkSelBld)
                        {
                            if (IsLanClient)
                            {
                                _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.WorkerBuildOrRepair, EntityId = selU.Id, TargetId = bld.Id });
                                _audio.PlayBuildClick();
                                _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.86f, 0.34f), CommandPingKind.Gather);
                                _hud.ShowToast($"{selU.Spec.Name} -> {(bld.IsConstructed ? "Repair" : "Build")} {bld.Spec.ShortName}", new Color(1f, 0.86f, 0.38f));
                                return;
                            }
                            if (_world.OrderWorkerToBuildOrRepair(selU.Id, bld.Id))
                            {
                                _audio.PlayBuildClick();
                                _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.86f, 0.34f), CommandPingKind.Gather);
                                _hud.ShowToast($"{selU.Spec.Name} -> {(bld.IsConstructed ? "Repair" : "Build")} {bld.Spec.ShortName}", new Color(1f, 0.86f, 0.38f));
                                return;
                            }
                        }
                    }

                    // Left-tap smart Dojo dispatch is reserved for Peasants (touch-friendly 1-tap training);
                    // combat soldiers & Lieutenants use Right-Click / Quick Menu / Dojo dock so clicking your own buildings never steals them!
                    if (_selectedUnitIds.Count > 1 && bld.IsConstructed)
                    {
                        int sentW = 0;
                        int maxLanSlots = Math.Max(0, GameCatalog.MaxDojoQueue - bld.ActiveTraineeIds.Count);
                        for (int gi = 0; gi < _selectedUnitIds.Count; gi++)
                        {
                            var gu = _world.GetUnit(_selectedUnitIds[gi]);
                            if (gu == null || !gu.IsAlive || !gu.IsWorker) continue;
                            if (IsLanClient)
                            {
                                if (sentW < maxLanSlots && _world.CanSendUnitToBuilding(gu.Id, bld.Id, out _))
                                {
                                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SendUnitToBuilding, EntityId = gu.Id, TargetId = bld.Id });
                                    sentW++;
                                }
                            }
                            else if (_world.CanSendUnitToBuilding(gu.Id, bld.Id, out _) && _world.SendUnitToBuilding(gu.Id, bld.Id))
                            {
                                sentW++;
                            }
                        }
                        if (sentW > 0)
                        {
                            _audio.PlayBuildClick();
                            _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(0.98f, 0.84f, 0.36f), CommandPingKind.Gather);
                            _hud.ShowToast($"Sent {sentW} worker{(sentW == 1 ? "" : "s")} -> {bld.Spec.ShortName}", new Color(0.98f, 0.86f, 0.42f));
                            return;
                        }
                    }
                    var directU = _selectedUnitId >= 0 ? _world.GetUnit(_selectedUnitId) : null;
                    if (directU != null && directU.IsWorker && TrySmartTrainAtBuilding(directU.Id, bld))
                        return;

                    if (_selectedUnitId >= 0)
                    {
                        var selU = _world.GetUnit(_selectedUnitId);
                        if (selU != null && selU.IsAlive && selU.IsWorker && selU.CarriedAmount > 0
                            && (bld.Type == BuildingType.Keep || bld.Type == BuildingType.Overhive || (bld.Type == BuildingType.LumberMill && selU.CarriedResourceKind == TileKind.Forest)))
                        {
                            if (IsLanClient)
                            {
                                _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.WorkerReturnResources, EntityId = selU.Id });
                                _audio.PlayOrderMove();
                                _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(0.55f, 0.94f, 0.48f));
                                _hud.ShowToast("Returning resources", new Color(0.55f, 0.94f, 0.48f));
                                return;
                            }
                            if (_world.OrderWorkerReturnResources(selU.Id))
                            {
                                _audio.PlayOrderMove();
                                _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(0.55f, 0.94f, 0.48f));
                                _hud.ShowToast("Returning resources", new Color(0.55f, 0.94f, 0.48f));
                                return;
                            }
                        }
                    }
                }
                // Snapshot prior combat selection before selecting a friendly Dojo/Stables so Touch Double-Tap Tap 2 can train them!
                if (bld.Faction == _localFaction && (_selectedUnitId >= 0 || _selectedUnitIds.Count > 0 || _selectedSquadId >= 0))
                {
                    _prevSelUnitId = _selectedUnitId;
                    _prevSelUnitIds.Clear();
                    _prevSelUnitIds.AddRange(_selectedUnitIds);
                    _prevSelBuildingId = _selectedBuildingId;
                    _prevSelSquadId = _selectedSquadId;
                    _prevSelTimeSec = Time.GetTicksMsec() * 0.001;
                }
                _audio.PlaySelectBuilding(bld.Type); SelectBuilding(bld.Id); return;
            }

            // 4. Resource tile click (selected single or multiple Peasants/Drones gather ore or chop timber)
            if (_selectedUnitIds.Count > 1 && TryFindResourceTileNear(worldPos, out Int2 multiResTile, out TileKind multiResKind))
            {
                int sentG = 0;
                UnitEntity? firstW = null;
                for (int gi = 0; gi < _selectedUnitIds.Count; gi++)
                {
                    var gu = _world.GetUnit(_selectedUnitIds[gi]);
                    if (gu == null || !gu.IsAlive || !gu.IsWorker) continue;
                    if (IsLanClient)
                    {
                        _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.GatherTile, EntityId = gu.Id, X = multiResTile.X, Y = multiResTile.Y });
                        firstW ??= gu;
                        sentG++;
                    }
                    else if (_world.OrderWorkerToGatherTile(gu.Id, multiResTile))
                    {
                        firstW ??= gu;
                        sentG++;
                    }
                }
                if (sentG > 0)
                {
                    _audio.PlayOrderMove();
                    if (firstW != null) _audio.PlayUnitOrderVoice(firstW, multiResKind == TileKind.OreVein ? "ore" : "timber");
                    Color col = multiResKind == TileKind.OreVein ? new Color(1f, 0.86f, 0.32f) : new Color(0.55f, 0.94f, 0.48f);
                    _renderer.SpawnCommandPing(worldPos, col);
                    _hud.ShowToast($"{sentG} worker{(sentG == 1 ? "" : "s")} -> {(multiResKind == TileKind.OreVein ? "Mine Ore" : "Chop Timber")}", col);
                    return;
                }
            }
            if (_selectedUnitId >= 0)
            {
                var selU = _world.GetUnit(_selectedUnitId);
                if (selU != null && selU.IsAlive && selU.IsWorker && TryFindResourceTileNear(worldPos, out Int2 resTile, out TileKind resKind))
                {
                    if (IsLanClient)
                    {
                        _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.GatherTile, EntityId = selU.Id, X = resTile.X, Y = resTile.Y });
                        _audio.PlayOrderMove();
                        _renderer.SpawnCommandPing(worldPos, resKind == TileKind.OreVein ? new Color(1f, 0.86f, 0.32f) : new Color(0.55f, 0.94f, 0.48f));
                        return;
                    }
                    if (_world.OrderWorkerToGatherTile(selU.Id, resTile))
                    {
                        _audio.PlayOrderMove();
                        _audio.PlayUnitOrderVoice(selU, resKind == TileKind.OreVein ? "ore" : "timber");
                        Color col = resKind == TileKind.OreVein ? new Color(1f, 0.86f, 0.32f) : new Color(0.55f, 0.94f, 0.48f);
                        _renderer.SpawnCommandPing(worldPos, col);
                        _hud.ShowToast($"{selU.DisplayName} -> {(resKind == TileKind.OreVein ? "Mine Ore" : "Chop Timber")}", col);
                        return;
                    }
                }
                // 5. Relic drop click (works for single Hero, Warband/Company with a Hero, or gives clear hint for non-Heroes!)
            }
            if (_selectedUnitId >= 0 || _selectedUnitIds.Count > 0 || _selectedSquadId >= 0)
            {
                Vec2 hTap = new(worldPos.X, worldPos.Y);
                RelicDropEntity? clickedRelic = null;
                for (int i = 0; i < _world.RelicDrops.Count; i++)
                {
                    var rd = _world.RelicDrops[i];
                    if (rd.Collected) continue;
                    Int2 rt = _world.Map.WorldToTile(rd.Position);
                    if (!rd.IsObjectiveRelic && _world.Map.GetFog(rt.X, rt.Y) == FogState.Unexplored) continue;
                    if (Vec2.Distance(hTap, rd.Position) <= 44f) { clickedRelic = rd; break; }
                }
                if (clickedRelic != null)
                {
                    var activeIds = CollectActiveSelectionUnitIds();
                    UnitEntity? heroInSel = null;
                    for (int i = 0; i < activeIds.Count; i++)
                    {
                        var cu = _world.GetUnit(activeIds[i]);
                        if (cu != null && cu.IsAlive && cu.IsHero) { heroInSel = cu; break; }
                    }
                    bool sealedRelic = _world.IsObjectiveRelicSealed(clickedRelic, out int gCount);
                    if (sealedRelic)
                    {
                        if (IsLanClient)
                        {
                            if (_selectedSquadId >= 0) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SquadOrder, EntityId = _selectedSquadId, IntArg = (int)SquadOrderType.AttackTarget, X = clickedRelic.Position.X, Y = clickedRelic.Position.Y });
                            else SendLanGroupCommand(NetCmdKind.AttackMove, activeIds, clickedRelic.Position);
                        }
                        else if (_selectedSquadId >= 0) _world.IssueSquadAttackTarget(_selectedSquadId, clickedRelic.Position);
                        else if (activeIds.Count > 1) _world.IssueGroupAttackMove(activeIds, clickedRelic.Position, _groupFormation);
                        else if (activeIds.Count == 1) _world.IssueUnitAttackMove(activeIds[0], clickedRelic.Position);
                        _audio.PlayOrderAttack();
                        _renderer.SpawnCommandPing(new Vector2(clickedRelic.Position.X, clickedRelic.Position.Y), new Color(1f, 0.40f, 0.28f), CommandPingKind.AttackMove);
                        _hud.ShowToast($"Relic Sealed — Slay {gCount} nearby Guardian{(gCount == 1 ? "" : "s")} first!", new Color(1f, 0.48f, 0.34f));
                        return;
                    }
                    if (heroInSel != null)
                    {
                        if (IsLanClient)
                            _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.MoveUnit, EntityId = heroInSel.Id, X = clickedRelic.Position.X, Y = clickedRelic.Position.Y });
                        else
                            _world.IssueUnitMove(heroInSel.Id, clickedRelic.Position);
                        _audio.PlayOrderMove();
                        _renderer.SpawnCommandPing(new Vector2(clickedRelic.Position.X, clickedRelic.Position.Y), new Color(1f, 0.86f, 0.32f));
                        _hud.ShowToast($"{heroInSel.Name} collecting Relic", new Color(1f, 0.86f, 0.34f));
                        return;
                    }
                    bool isXeno = _world.GetFaction(_localFaction).Race == RaceId.XenoHive;
                    _hud.ShowToast(isXeno ? "Only Heroes can claim Relics (Ascend at Lair/Overhive)" : "Only Heroes can claim Relics (Ascend at Altar)", new Color(1f, 0.82f, 0.36f));
                    return;
                }
            }

            // 5b. Tapping a Shrine / Merchant / Relay with units selected marches them there instead of clearing selection!
            if (_selectedUnitId >= 0 || _selectedUnitIds.Count > 0 || _selectedSquadId >= 0)
            {
                Vec2 poiTap = new(worldPos.X, worldPos.Y);
                Vec2? poiPos = null;
                string poiName = "";
                for (int i = 0; i < _world.Shrines.Count; i++)
                {
                    var sh = _world.Shrines[i];
                    if (Vec2.Distance(poiTap, sh.Position) <= 52f)
                    {
                        poiPos = sh.Position;
                        poiName = sh.Kind == ShrineKind.MerchantCamp ? "Merchant Camp" : (sh.Kind == ShrineKind.HealingFountain ? "Healing Fountain" : "Shrine of Fury");
                        break;
                    }
                }
                if (!poiPos.HasValue)
                {
                    for (int i = 0; i < _world.ControlBeacons.Count; i++)
                    {
                        var cb = _world.ControlBeacons[i];
                        if (Vec2.Distance(poiTap, cb.Position) <= 56f) { poiPos = cb.Position; poiName = cb.Label; break; }
                    }
                }
                if (poiPos.HasValue)
                {
                    var dest = poiPos.Value;
                    if (IsLanClient)
                    {
                        if (_selectedUnitIds.Count > 1) SendLanGroupCommand(NetCmdKind.MoveUnit, _selectedUnitIds, dest);
                        else if (_selectedSquadId >= 0) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SquadMove, EntityId = _selectedSquadId, X = dest.X, Y = dest.Y });
                        else if (_selectedUnitId >= 0) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.MoveUnit, EntityId = _selectedUnitId, X = dest.X, Y = dest.Y });
                    }
                    else
                    {
                        if (_selectedUnitIds.Count > 1) _world.IssueGroupMove(_selectedUnitIds, dest, _groupFormation);
                        else if (_selectedSquadId >= 0) _world.IssueSquadMove(_selectedSquadId, dest);
                        else if (_selectedUnitId >= 0) _world.IssueUnitMove(_selectedUnitId, dest);
                    }
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(new Vector2(dest.X, dest.Y), new Color(0.42f, 0.94f, 0.78f));
                    _hud.ShowToast($"Moving -> {poiName}", new Color(0.56f, 0.94f, 0.82f));
                    return;
                }
            }

            ClearSelection(rememberPrevious: true);
        }

        private bool TrySelectVisibleSameType(UnitEntity u)
        {
            if (_world == null || u.Faction != _localFaction || u.IsLieutenant) return false;
            Vector2 halfVp = (GetViewport().GetVisibleRect().Size / Math.Max(0.1f, _camera.Zoom.X)) * 0.55f;
            var sameType = new List<int>();
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var c = _world.Units[i];
                if (!c.IsAlive || c.IsHiddenInside || c.Faction != _localFaction || c.Type != u.Type || c.IsWorker != u.IsWorker || c.IsLieutenant) continue;
                if (MathF.Abs(c.Position.X - _camera.Position.X) <= halfVp.X && MathF.Abs(c.Position.Y - _camera.Position.Y) <= halfVp.Y)
                    sameType.Add(c.Id);
            }
            if (sameType.Count < 2) return false;
            _selectedUnitIds.Clear();
            _selectedUnitIds.AddRange(sameType);
            _selectedUnitId = u.Id;
            _selectedBuildingId = -1;
            _selectedSquadId = -1;
            SyncSelectionToViews();
            _audio.PlaySelectUnit();
            string suffix = u.IsWorker ? " • Right-Click Ore/Timber/Build" : " • Tap New Co. / ->Co.# or Hold G#";
            _hud.ShowToast($"Selected ×{sameType.Count} {u.Spec.Name}{suffix}", new Color(0.46f, 0.88f, 1f));
            return true;
        }

        private void HandleWorldDoubleClick(Vector2 worldPos)
        {
            if (!_inMatch || _inReplayMode || _inMapEditor || _pauseMenuOpen || _lan.IsSpectator || _world == null) return;
            if (HasPendingMode())
            {
                HandleWorldTap(worldPos);
                return;
            }
            UnitEntity? u = FindUnitAt(worldPos, _localFaction, 40f);
            if (u != null)
            {
                if (TrySelectVisibleSameType(u)) return;
                _camera.FocusWorldPosition(new Vector2(u.Position.X, u.Position.Y));
                if (u.SquadId >= 0 && u.IsCombatUnit)
                {
                    SelectSquad(u.SquadId);
                    var sq = _world.GetSquad(u.SquadId);
                    if (sq != null) _hud.ShowToast($"Selected {sq.Name}", WorldRenderer.GetSquadColor(sq.ColorIndex, _profile.Data.ColorblindMode));
                }
                else SelectUnit(u.Id);
                _audio.PlaySelectUnit();
                return;
            }
            BuildingEntity? b = FindBuildingAt(worldPos);
            if (b != null)
            {
                if (b.Faction == _localFaction)
                {
                    _camera.FocusWorldPosition(new Vector2(b.Center.X, b.Center.Y));
                    SelectBuilding(b.Id);
                    _audio.PlaySelectBuilding(b.Type);
                }
                else
                {
                    HandleWorldTap(worldPos);
                }
            }
        }

        private void HandleSmartCommand(Vector2 worldPos, bool fromTouchDoubleTap)
        {
            if (!_inMatch || _inReplayMode || _inMapEditor || _pauseMenuOpen || _lan.IsSpectator || _world == null) return;
            if (HasPendingMode()) { CancelPendingModes(); return; }

            double now = Time.GetTicksMsec() * 0.001;
            // On touch double-tap, tap 1 on empty ground/resource/enemy may have just cleared selection — OR tap 1 on a friendly Dojo/Stables may have replaced a combat selection!
            if (fromTouchDoubleTap && (now - _prevSelTimeSec) <= 0.48)
            {
                bool restoreForEmpty = _selectedUnitId < 0 && _selectedUnitIds.Count == 0 && _selectedBuildingId < 0 && _selectedSquadId < 0;
                bool restoreForFriendlyDojo = false;
                if (!restoreForEmpty && _selectedBuildingId >= 0 && (_prevSelUnitId >= 0 || _prevSelUnitIds.Count > 0 || _prevSelSquadId >= 0))
                {
                    var tappedB = FindBuildingAt(worldPos);
                    if (tappedB != null && tappedB.Id == _selectedBuildingId && tappedB.Faction == _localFaction && tappedB.IsConstructed
                        && (tappedB.Spec.EvolvesTo.HasValue || tappedB.Type is BuildingType.Stables or BuildingType.Blacksmith))
                        restoreForFriendlyDojo = true;
                }
                if (restoreForEmpty || restoreForFriendlyDojo)
                {
                    _selectedUnitId = _prevSelUnitId;
                    _selectedUnitIds.Clear();
                    _selectedUnitIds.AddRange(_prevSelUnitIds);
                    _selectedBuildingId = _prevSelBuildingId;
                    _selectedSquadId = _prevSelSquadId;
                    SyncSelectionToViews();
                }
            }

            // Touch double-tap selects all visible same-type units (including Workers!) or focuses lone unit without interrupting orders
            if (fromTouchDoubleTap)
            {
                UnitEntity? tappedSelf = FindUnitAt(worldPos, _localFaction, 40f);
                if (tappedSelf != null && !tappedSelf.IsLieutenant && _selectedUnitId == tappedSelf.Id && _selectedSquadId < 0)
                {
                    if (TrySelectVisibleSameType(tappedSelf)) return;
                    _camera.FocusWorldPosition(new Vector2(tappedSelf.Position.X, tappedSelf.Position.Y));
                    return;
                }
                else if (tappedSelf != null && tappedSelf.IsCombatUnit && tappedSelf.IsLieutenant && tappedSelf.SquadId >= 0
                    && (_selectedUnitId == tappedSelf.Id || _selectedSquadId == tappedSelf.SquadId))
                {
                    SelectSquad(tappedSelf.SquadId);
                    var sq = _world.GetSquad(tappedSelf.SquadId);
                    if (sq != null) _hud.ShowToast($"Selected {sq.Name}", WorldRenderer.GetSquadColor(sq.ColorIndex, _profile.Data.ColorblindMode));
                    _audio.PlaySelectUnit();
                    return;
                }
            }

            // 1. Production building Rally Point (touch double-tap on the building itself focuses camera instead of self-rallying!)
            if (_selectedBuildingId >= 0)
            {
                var sb = _world.GetBuilding(_selectedBuildingId);
                if (sb != null && sb.IsAlive && sb.Faction == _localFaction && sb.SupportsRallyPoint && sb.IsConstructed)
                {
                    if (fromTouchDoubleTap && FindBuildingAt(worldPos)?.Id == _selectedBuildingId)
                    {
                        _camera.FocusWorldPosition(new Vector2(sb.Center.X, sb.Center.Y));
                        return;
                    }
                    if (IsLanClient)
                    {
                        _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SetBuildingRally, EntityId = sb.Id, X = worldPos.X, Y = worldPos.Y });
                        _audio.PlayOrderMove();
                        _renderer.SpawnCommandPing(worldPos, new Color(1f, 0.86f, 0.34f));
                        _hud.ShowToast("Rally Point Set", new Color(0.54f, 0.88f, 1f));
                        return;
                    }
                    if (_world.SetBuildingRallyPoint(sb.Id, new Vec2(worldPos.X, worldPos.Y)))
                    {
                        _audio.PlayOrderMove();
                        _renderer.SpawnCommandPing(worldPos, new Color(1f, 0.86f, 0.34f));
                        _hud.ShowToast("Rally Point Set", new Color(0.54f, 0.88f, 1f));
                        return;
                    }
                }
            }

            BuildingEntity? bld = FindBuildingAt(worldPos);
            UnitEntity? hostileU = FindHostileUnitAt(worldPos, 42f);

            // 2. Selected Squad smart order
            if (_selectedSquadId >= 0)
            {
                var sqObj = _world.GetSquad(_selectedSquadId);
                if (bld != null && bld.Faction == _localFaction && bld.IsConstructed && sqObj != null)
                {
                    int sentSq = 0;
                    int sentMembers = 0;
                    int maxLanSlots = Math.Max(0, GameCatalog.MaxDojoQueue - bld.ActiveTraineeIds.Count);
                    if (sqObj.LieutenantUnitId >= 0 && TrySmartTrainAtBuilding(sqObj.LieutenantUnitId, bld)) sentSq++;
                    for (int mi = 0; mi < sqObj.MemberIds.Count; mi++)
                    {
                        int mid = sqObj.MemberIds[mi];
                        var mu = _world.GetUnit(mid);
                        if (mu == null || !mu.IsAlive || mu.IsHiddenInside) continue;
                        if (IsLanClient)
                        {
                            if (sentSq < maxLanSlots && _world.CanSendUnitToBuilding(mid, bld.Id, out _))
                            {
                                _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SendUnitToBuilding, EntityId = mid, TargetId = bld.Id });
                                sentSq++;
                                sentMembers++;
                            }
                        }
                        else if (_world.CanSendUnitToBuilding(mid, bld.Id, out _) && _world.SendUnitToBuilding(mid, bld.Id))
                        {
                            sentSq++;
                            sentMembers++;
                        }
                    }
                    if (sentSq > 0)
                    {
                        if (sentMembers > 0)
                        {
                            _audio.PlayBuildClick();
                            _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(0.98f, 0.84f, 0.36f), CommandPingKind.Gather);
                            _hud.ShowToast($"Company sending {sentSq} unit{(sentSq == 1 ? "" : "s")} -> {bld.Spec.ShortName}", new Color(0.98f, 0.86f, 0.42f));
                        }
                        return;
                    }
                }
                if (hostileU != null)
                {
                    if (IsLanClient) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SquadOrder, EntityId = _selectedSquadId, IntArg = (int)SquadOrderType.AttackTarget, TargetId = hostileU.Id, X = hostileU.Position.X, Y = hostileU.Position.Y });
                    else _world.IssueSquadAttackTarget(_selectedSquadId, hostileU.Position, targetUnitId: hostileU.Id);
                    _audio.PlayOrderAttack();
                    PlaySquadVoice(_selectedSquadId, "attack");
                    _renderer.SpawnCommandPing(new Vector2(hostileU.Position.X, hostileU.Position.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                    _hud.ShowToast($"Company attacking {hostileU.DisplayName}", new Color(1f, 0.48f, 0.38f));
                    return;
                }
                if (bld != null && bld.Faction != _localFaction)
                {
                    if (IsLanClient) _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SquadOrder, EntityId = _selectedSquadId, IntArg = (int)SquadOrderType.AttackTarget, TargetId = bld.Id, X = bld.Center.X, Y = bld.Center.Y });
                    else _world.IssueSquadAttackTarget(_selectedSquadId, bld.Center, targetBuildingId: bld.Id);
                    _audio.PlayOrderAttack();
                    PlaySquadVoice(_selectedSquadId, "siege");
                    _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                    _hud.ShowToast($"Company sieging {bld.Spec.ShortName}", new Color(1f, 0.48f, 0.38f));
                    return;
                }
                if (!fromTouchDoubleTap && Godot.Input.IsKeyPressed(Key.Shift))
                {
                    var sqIds = CollectActiveSelectionUnitIds();
                    if (sqIds.Count > 0)
                    {
                        var destV = new Vec2(worldPos.X, worldPos.Y);
                        if (IsLanClient)
                            SendLanGroupCommand(NetCmdKind.EnqueueWaypoint, sqIds, destV);
                        else
                        {
                            var sqRef = _world.GetSquad(_selectedSquadId);
                            _world.EnqueueGroupWaypoint(sqIds, destV, attackMove: false, sqRef?.Formation ?? FormationKind.Line);
                        }
                        _audio.PlayOrderMove();
                        PlaySquadVoice(_selectedSquadId, "move");
                        _renderer.SpawnCommandPing(worldPos, new Color(0.36f, 0.96f, 0.62f));
                        _hud.ShowToast($"Company waypoint queued ({sqIds.Count} units)", new Color(0.48f, 0.96f, 0.68f));
                        return;
                    }
                }
                if (IsLanClient)
                {
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SquadMove, EntityId = _selectedSquadId, X = worldPos.X, Y = worldPos.Y });
                    _audio.PlayOrderMove();
                    PlaySquadVoice(_selectedSquadId, "move");
                    _renderer.SpawnCommandPing(worldPos, new Color(0.28f, 0.96f, 0.80f));
                }
                else if (_world.IssueSquadMove(_selectedSquadId, new Vec2(worldPos.X, worldPos.Y)))
                {
                    _audio.PlayOrderMove();
                    PlaySquadVoice(_selectedSquadId, "move");
                    _renderer.SpawnCommandPing(worldPos, new Color(0.28f, 0.96f, 0.80f));
                }
                return;
            }

            // 2b. Multi-Unit Selection smart order
            if (_selectedUnitIds.Count > 1)
            {
                _selectedUnitIds.RemoveAll(id => { var cu = _world.GetUnit(id); return cu == null || !cu.IsAlive || cu.IsHiddenInside; });
                if (_selectedUnitIds.Count == 1) _selectedUnitId = _selectedUnitIds[0];
                if (_selectedUnitIds.Count > 1)
                {
                    var firstU = _world.GetUnit(_selectedUnitIds[0]);
                    if (hostileU != null)
                    {
                        if (IsLanClient)
                        {
                            var rAtkIds = new System.Collections.Generic.List<int>();
                            UnitEntity? voiceU = null;
                            for (int i = 0; i < _selectedUnitIds.Count; i++)
                            {
                                var mu = _world.GetUnit(_selectedUnitIds[i]);
                                if (mu != null && mu.IsAlive && !mu.IsHiddenInside && mu.IsCombatUnit && SimulationWorld.CanAttackUnit(mu, hostileU))
                                {
                                    rAtkIds.Add(mu.Id);
                                    voiceU ??= mu;
                                }
                            }
                            if (rAtkIds.Count > 0)
                            {
                                SendLanGroupCommand(NetCmdKind.AttackUnit, rAtkIds, hostileU.Position, targetId: hostileU.Id);
                                _audio.PlayOrderAttack();
                                if (voiceU != null) _audio.PlayUnitOrderVoice(voiceU, "attack");
                                _renderer.SpawnCommandPing(new Vector2(hostileU.Position.X, hostileU.Position.Y), new Color(1f, 0.34f, 0.30f));
                                _hud.ShowToast($"{rAtkIds.Count} units attacking {hostileU.DisplayName}", new Color(1f, 0.48f, 0.38f));
                                return;
                            }
                            _hud.ShowToast(hostileU.Spec.IsFlying ? "Melee units cannot hit flying units" : "Selected units cannot attack that target", new Color(1f, 0.56f, 0.34f));
                            return;
                        }
                        int n = _world.IssueGroupAttackUnit(_selectedUnitIds, hostileU.Id);
                        if (n > 0)
                        {
                            _audio.PlayOrderAttack();
                            if (firstU != null) _audio.PlayUnitOrderVoice(firstU, "attack");
                            _renderer.SpawnCommandPing(new Vector2(hostileU.Position.X, hostileU.Position.Y), new Color(1f, 0.34f, 0.30f));
                            _hud.ShowToast($"{n} units attacking {hostileU.DisplayName}", new Color(1f, 0.48f, 0.38f));
                            return;
                        }
                        _hud.ShowToast(hostileU.Spec.IsFlying ? "Melee units cannot hit flying units" : "Selected units cannot attack that target", new Color(1f, 0.56f, 0.34f));
                        return;
                    }
                    if (bld != null && bld.Faction == _localFaction && ((!bld.IsConstructed && !bld.IsMorphing) || (bld.IsConstructed && !bld.Spec.IsOrganic && bld.Hp < bld.MaxHp)))
                    {
                        int sentB = 0;
                        UnitEntity? voiceW = null;
                        for (int gi = 0; gi < _selectedUnitIds.Count; gi++)
                        {
                            var gu = _world.GetUnit(_selectedUnitIds[gi]);
                            if (gu == null || !gu.IsAlive || !gu.IsWorker) continue;
                            if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.WorkerBuildOrRepair, EntityId = gu.Id, TargetId = bld.Id }); voiceW ??= gu; sentB++; }
                            else if (_world.OrderWorkerToBuildOrRepair(gu.Id, bld.Id)) { voiceW ??= gu; sentB++; }
                        }
                        if (sentB > 0)
                        {
                            _audio.PlayBuildClick();
                            if (voiceW != null) _audio.PlayUnitOrderVoice(voiceW, bld.IsConstructed ? "repair" : "build");
                            _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.86f, 0.34f));
                            _hud.ShowToast($"{sentB} worker{(sentB == 1 ? "" : "s")} -> {(bld.IsConstructed ? "Repair" : "Build")} {bld.Spec.ShortName}", new Color(1f, 0.86f, 0.38f));
                            return;
                        }
                    }
                    if (bld != null && bld.Faction == _localFaction && bld.IsConstructed)
                    {
                        int trainedSent = 0;
                        UnitEntity? trainedVoiceU = null;
                        for (int gi = 0; gi < _selectedUnitIds.Count; gi++)
                        {
                            int uid = _selectedUnitIds[gi];
                            if (_world.CanSendUnitToBuilding(uid, bld.Id, out _))
                            {
                                var gu = _world.GetUnit(uid);
                                if (IsLanClient)
                                {
                                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SendUnitToBuilding, EntityId = uid, TargetId = bld.Id });
                                    trainedVoiceU ??= gu;
                                    trainedSent++;
                                }
                                else if (_world.SendUnitToBuilding(uid, bld.Id))
                                {
                                    trainedVoiceU ??= gu;
                                    trainedSent++;
                                }
                            }
                        }
                        if (trainedSent > 0)
                        {
                            _audio.PlayOrderMove();
                            if (trainedVoiceU != null) _audio.PlayUnitOrderVoice(trainedVoiceU, bld.Type == BuildingType.Stables ? "mount" : "train");
                            _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.86f, 0.34f));
                            _hud.ShowToast($"Sent {trainedSent} unit{(trainedSent == 1 ? "" : "s")} -> {bld.Spec.ShortName}", new Color(1f, 0.86f, 0.38f));
                            return;
                        }
                        if (bld.Type == BuildingType.Keep || bld.Type == BuildingType.Overhive || bld.Type == BuildingType.LumberMill)
                        {
                            int retCnt = 0;
                            UnitEntity? retW = null;
                            for (int gi = 0; gi < _selectedUnitIds.Count; gi++)
                            {
                                var gu = _world.GetUnit(_selectedUnitIds[gi]);
                                if (gu == null || !gu.IsAlive || !gu.IsWorker || gu.CarriedAmount <= 0) continue;
                                if (bld.Type == BuildingType.LumberMill && gu.CarriedResourceKind != TileKind.Forest) continue;
                                if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.WorkerReturnResources, EntityId = gu.Id }); retW ??= gu; retCnt++; }
                                else if (_world.OrderWorkerReturnResources(gu.Id)) { retW ??= gu; retCnt++; }
                            }
                            if (retCnt > 0)
                            {
                                _audio.PlayOrderMove();
                                if (retW != null) _audio.PlayUnitOrderVoice(retW, "move");
                                _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(0.55f, 0.94f, 0.48f));
                                _hud.ShowToast($"{retCnt} worker{(retCnt == 1 ? "" : "s")} returning resources", new Color(0.55f, 0.94f, 0.48f));
                                return;
                            }
                        }
                    }
                    if (bld == null && TryFindResourceTileNear(worldPos, out Int2 grpResTile, out TileKind grpResKind))
                    {
                        int sentG = 0;
                        UnitEntity? voiceW = null;
                        for (int gi = 0; gi < _selectedUnitIds.Count; gi++)
                        {
                            var gu = _world.GetUnit(_selectedUnitIds[gi]);
                            if (gu == null || !gu.IsAlive || !gu.IsWorker) continue;
                            if (IsLanClient) { _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.GatherTile, EntityId = gu.Id, X = grpResTile.X, Y = grpResTile.Y }); voiceW ??= gu; sentG++; }
                            else if (_world.OrderWorkerToGatherTile(gu.Id, grpResTile)) { voiceW ??= gu; sentG++; }
                        }
                        if (sentG > 0)
                        {
                            _audio.PlayOrderMove();
                            if (voiceW != null) _audio.PlayUnitOrderVoice(voiceW, grpResKind == TileKind.OreVein ? "ore" : "timber");
                            Color col = grpResKind == TileKind.OreVein ? new Color(1f, 0.86f, 0.32f) : new Color(0.55f, 0.94f, 0.48f);
                            _renderer.SpawnCommandPing(worldPos, col);
                            _hud.ShowToast($"{sentG} worker{(sentG == 1 ? "" : "s")} -> {(grpResKind == TileKind.OreVein ? "Mine Ore" : "Chop Timber")}", col);
                            return;
                        }
                    }
                    if (bld != null && bld.Faction != _localFaction)
                    {
                        if (IsLanClient)
                        {
                            var rbAtkIds = new System.Collections.Generic.List<int>();
                            UnitEntity? voiceU = null;
                            for (int i = 0; i < _selectedUnitIds.Count; i++)
                            {
                                var mu = _world.GetUnit(_selectedUnitIds[i]);
                                if (mu != null && mu.IsAlive && !mu.IsHiddenInside && mu.IsCombatUnit)
                                {
                                    rbAtkIds.Add(mu.Id);
                                    voiceU ??= mu;
                                }
                            }
                            if (rbAtkIds.Count > 0)
                            {
                                SendLanGroupCommand(NetCmdKind.AttackBuilding, rbAtkIds, bld.Center, targetId: bld.Id);
                                _audio.PlayOrderAttack();
                                if (voiceU != null) _audio.PlayUnitOrderVoice(voiceU, "siege");
                                _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                                _hud.ShowToast($"{rbAtkIds.Count} units sieging {bld.Spec.ShortName}", new Color(1f, 0.48f, 0.38f));
                                return;
                            }
                            _hud.ShowToast("Selected units cannot siege that building", new Color(1f, 0.56f, 0.34f));
                            return;
                        }
                        int n = _world.IssueGroupAttackBuilding(_selectedUnitIds, bld.Id);
                        if (n > 0)
                        {
                            _audio.PlayOrderAttack();
                            if (firstU != null) _audio.PlayUnitOrderVoice(firstU, "siege");
                            _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                            _hud.ShowToast($"{n} units sieging {bld.Spec.ShortName}", new Color(1f, 0.48f, 0.38f));
                            return;
                        }
                    }
                    if (!fromTouchDoubleTap && Godot.Input.IsKeyPressed(Key.Shift))
                    {
                        if (IsLanClient)
                        {
                            SendLanGroupCommand(NetCmdKind.EnqueueWaypoint, _selectedUnitIds, new Vec2(worldPos.X, worldPos.Y));
                            _audio.PlayOrderMove();
                            if (firstU != null) _audio.PlayUnitOrderVoice(firstU, "move");
                            _renderer.SpawnCommandPing(worldPos, new Color(0.36f, 0.96f, 0.62f));
                            _hud.ShowToast($"Waypoint queued ({_selectedUnitIds.Count} units)", new Color(0.48f, 0.96f, 0.68f));
                            return;
                        }
                        var destV = new Vec2(worldPos.X, worldPos.Y);
                        int queued = _world.EnqueueGroupWaypoint(_selectedUnitIds, destV, attackMove: false, _groupFormation);
                        if (queued > 0)
                        {
                            _audio.PlayOrderMove();
                            if (firstU != null) _audio.PlayUnitOrderVoice(firstU, "move");
                            _renderer.SpawnCommandPing(worldPos, new Color(0.36f, 0.96f, 0.62f));
                            _hud.ShowToast($"Waypoint queued ({queued} units)", new Color(0.48f, 0.96f, 0.68f));
                            return;
                        }
                    }
                    if (IsLanClient)
                    {
                        SendLanGroupCommand(NetCmdKind.MoveUnit, _selectedUnitIds, new Vec2(worldPos.X, worldPos.Y));
                        _audio.PlayOrderMove();
                        if (firstU != null) _audio.PlayUnitOrderVoice(firstU, "move");
                        _renderer.SpawnCommandPing(worldPos, new Color(0.28f, 0.96f, 0.80f));
                        return;
                    }
                    int moved = _world.IssueGroupMove(_selectedUnitIds, new Vec2(worldPos.X, worldPos.Y), _groupFormation);
                    if (moved > 0)
                    {
                        _audio.PlayOrderMove();
                        if (firstU != null) _audio.PlayUnitOrderVoice(firstU, "move");
                        _renderer.SpawnCommandPing(worldPos, new Color(0.28f, 0.96f, 0.80f));
                    }
                    return;
                }
            }

            // 3. Selected Individual Unit smart order
            if (_selectedUnitId >= 0)
            {
                var selU = _world.GetUnit(_selectedUnitId);
                if (selU != null && selU.IsAlive)
                {
                    if (selU.IsWorker)
                    {
                        if (bld != null && bld.Faction == _localFaction)
                        {
                            if ((!bld.IsConstructed && !bld.IsMorphing) || (bld.IsConstructed && !bld.Spec.IsOrganic && bld.Hp < bld.MaxHp))
                            {
                                if (IsLanClient)
                                {
                                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.WorkerBuildOrRepair, EntityId = selU.Id, TargetId = bld.Id });
                                    _audio.PlayBuildClick();
                                    _audio.PlayUnitOrderVoice(selU, bld.IsConstructed ? "repair" : "build");
                                    _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.86f, 0.34f), CommandPingKind.Gather);
                                    _hud.ShowToast($"{selU.Spec.Name} -> {(bld.IsConstructed ? "Repair" : "Build")} {bld.Spec.ShortName}", new Color(1f, 0.86f, 0.38f));
                                    return;
                                }
                                if (_world.OrderWorkerToBuildOrRepair(selU.Id, bld.Id))
                                {
                                    _audio.PlayBuildClick();
                                    _audio.PlayUnitOrderVoice(selU, bld.IsConstructed ? "repair" : "build");
                                    _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.86f, 0.34f), CommandPingKind.Gather);
                                    _hud.ShowToast($"{selU.Spec.Name} -> {(bld.IsConstructed ? "Repair" : "Build")} {bld.Spec.ShortName}", new Color(1f, 0.86f, 0.38f));
                                    return;
                                }
                            }
                            if (TrySmartTrainAtBuilding(selU.Id, bld)) return;
                            if (selU.CarriedAmount > 0 && (bld.Type == BuildingType.Keep || bld.Type == BuildingType.Overhive || (bld.Type == BuildingType.LumberMill && selU.CarriedResourceKind == TileKind.Forest)))
                            {
                                if (IsLanClient)
                                {
                                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.WorkerReturnResources, EntityId = selU.Id });
                                    _audio.PlayOrderMove();
                                    _audio.PlayUnitOrderVoice(selU, "move");
                                    _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(0.55f, 0.94f, 0.48f), CommandPingKind.Gather);
                                    _hud.ShowToast("Returning resources", new Color(0.55f, 0.94f, 0.48f));
                                    return;
                                }
                                if (_world.OrderWorkerReturnResources(selU.Id))
                                {
                                    _audio.PlayOrderMove();
                                    _audio.PlayUnitOrderVoice(selU, "move");
                                    _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(0.55f, 0.94f, 0.48f), CommandPingKind.Gather);
                                    _hud.ShowToast("Returning resources", new Color(0.55f, 0.94f, 0.48f));
                                    return;
                                }
                            }
                        }
                        if (TryFindResourceTileNear(worldPos, out Int2 resTile, out TileKind resKind))
                        {
                            if (IsLanClient)
                            {
                                _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.GatherTile, EntityId = selU.Id, X = resTile.X, Y = resTile.Y });
                                _audio.PlayOrderMove();
                                _audio.PlayUnitOrderVoice(selU, resKind == TileKind.OreVein ? "ore" : "timber");
                                Color col = resKind == TileKind.OreVein ? new Color(1f, 0.86f, 0.32f) : new Color(0.55f, 0.94f, 0.48f);
                                _renderer.SpawnCommandPing(worldPos, col, CommandPingKind.Gather);
                                _hud.ShowToast($"{selU.DisplayName} -> {(resKind == TileKind.OreVein ? "Mine Ore" : "Chop Timber")}", col);
                                return;
                            }
                            if (_world.OrderWorkerToGatherTile(selU.Id, resTile))
                            {
                                _audio.PlayOrderMove();
                                _audio.PlayUnitOrderVoice(selU, resKind == TileKind.OreVein ? "ore" : "timber");
                                Color col = resKind == TileKind.OreVein ? new Color(1f, 0.86f, 0.32f) : new Color(0.55f, 0.94f, 0.48f);
                                _renderer.SpawnCommandPing(worldPos, col, CommandPingKind.Gather);
                                _hud.ShowToast($"{selU.DisplayName} -> {(resKind == TileKind.OreVein ? "Mine Ore" : "Chop Timber")}", col);
                                return;
                            }
                        }
                    }
                    else
                    {
                        if (bld != null && bld.Faction == _localFaction && TrySmartTrainAtBuilding(selU.Id, bld)) return;
                        if (hostileU != null)
                        {
                            if (!SimulationWorld.CanAttackUnit(selU, hostileU))
                            {
                                _hud.ShowToast("Melee units cannot hit flying targets", new Color(1f, 0.56f, 0.34f));
                                return;
                            }
                            if (IsLanClient)
                            {
                                _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.AttackUnit, EntityId = selU.Id, TargetId = hostileU.Id });
                                _audio.PlayOrderAttack();
                                _audio.PlayUnitOrderVoice(selU, "attack");
                                _renderer.SpawnCommandPing(new Vector2(hostileU.Position.X, hostileU.Position.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                                _hud.ShowToast($"{selU.DisplayName} attacking {hostileU.DisplayName}", new Color(1f, 0.48f, 0.38f));
                                return;
                            }
                            if (_world.IssueUnitAttackUnit(selU.Id, hostileU.Id))
                            {
                                _audio.PlayOrderAttack();
                                _audio.PlayUnitOrderVoice(selU, "attack");
                                _renderer.SpawnCommandPing(new Vector2(hostileU.Position.X, hostileU.Position.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                                _hud.ShowToast($"{selU.DisplayName} attacking {hostileU.DisplayName}", new Color(1f, 0.48f, 0.38f));
                                return;
                            }
                        }
                        if (bld != null && bld.Faction != _localFaction)
                        {
                            if (IsLanClient)
                            {
                                _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.AttackBuilding, EntityId = selU.Id, TargetId = bld.Id });
                                _audio.PlayOrderAttack();
                                _audio.PlayUnitOrderVoice(selU, "siege");
                                _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                                _hud.ShowToast($"{selU.DisplayName} sieging {bld.Spec.ShortName}", new Color(1f, 0.48f, 0.38f));
                                return;
                            }
                            if (_world.IssueUnitAttackBuilding(selU.Id, bld.Id))
                            {
                                _audio.PlayOrderAttack();
                                _audio.PlayUnitOrderVoice(selU, "siege");
                                _renderer.SpawnCommandPing(new Vector2(bld.Center.X, bld.Center.Y), new Color(1f, 0.34f, 0.30f), CommandPingKind.AttackTarget);
                                _hud.ShowToast($"{selU.DisplayName} sieging {bld.Spec.ShortName}", new Color(1f, 0.48f, 0.38f));
                                return;
                            }
                        }
                        if (selU.CanHeal)
                        {
                            UnitEntity? ally = FindUnitAt(worldPos, _localFaction, 40f);
                            if (ally != null && ally.Id != selU.Id && ally.HpRatio < 0.98f)
                            {
                                if (IsLanClient)
                                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.MoveUnit, EntityId = selU.Id, X = ally.Position.X, Y = ally.Position.Y });
                                else
                                    _world.IssueUnitMove(selU.Id, ally.Position);
                                _audio.PlayOrderMove();
                                _audio.PlayUnitOrderVoice(selU, "heal");
                                _renderer.SpawnCommandPing(new Vector2(ally.Position.X, ally.Position.Y), new Color(0.36f, 1f, 0.72f));
                                _hud.ShowToast($"Healing {ally.DisplayName}", new Color(0.42f, 1f, 0.74f));
                                return;
                            }
                        }
                    }

                    if (!fromTouchDoubleTap && Godot.Input.IsKeyPressed(Key.Shift))
                    {
                        if (IsLanClient)
                        {
                            _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.EnqueueWaypoint, EntityId = selU.Id, X = worldPos.X, Y = worldPos.Y, IntArg = 0 });
                            _audio.PlayOrderMove();
                            _audio.PlayUnitOrderVoice(selU, "move");
                            _renderer.SpawnCommandPing(worldPos, new Color(0.36f, 0.96f, 0.62f));
                            _hud.ShowToast("Waypoint queued", new Color(0.48f, 0.96f, 0.68f));
                        }
                        else if (_world.EnqueueUnitWaypoint(selU.Id, new Vec2(worldPos.X, worldPos.Y), attackMove: false))
                        {
                            _audio.PlayOrderMove();
                            _audio.PlayUnitOrderVoice(selU, "move");
                            _renderer.SpawnCommandPing(worldPos, new Color(0.36f, 0.96f, 0.62f));
                            _hud.ShowToast($"Waypoint queued ({selU.WaypointQueue.Count})", new Color(0.48f, 0.96f, 0.68f));
                        }
                    }
                    else if (IsLanClient)
                    {
                        _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.MoveUnit, EntityId = selU.Id, X = worldPos.X, Y = worldPos.Y });
                        _audio.PlayOrderMove();
                        _audio.PlayUnitOrderVoice(selU, "move");
                        _renderer.SpawnCommandPing(worldPos, new Color(0.28f, 0.96f, 0.80f));
                    }
                    else if (_world.IssueUnitMove(selU.Id, new Vec2(worldPos.X, worldPos.Y)))
                    {
                        _audio.PlayOrderMove();
                        _audio.PlayUnitOrderVoice(selU, "move");
                        _renderer.SpawnCommandPing(worldPos, new Color(0.28f, 0.96f, 0.80f));
                    }
                }
                return;
            }

            // 4. Nothing selected -> tapping Ore/Forest assigns nearest available workers
            if (TryFindResourceTileNear(worldPos, out Int2 rTile, out TileKind rKind))
            {
                if (IsLanClient)
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.AssignWorkersToTile, X = rTile.X, Y = rTile.Y });
                else
                    _world.AssignWorkersToResourceTile(_localFaction, rTile);
                Color col = rKind == TileKind.OreVein ? new Color(1f, 0.86f, 0.32f) : new Color(0.55f, 0.94f, 0.48f);
                _audio.PlayOrderMove();
                _renderer.SpawnCommandPing(worldPos, col, CommandPingKind.Gather);
                _hud.ShowToast($"Workers -> {(rKind == TileKind.OreVein ? "Mine Ore" : "Chop Timber")}", col);
            }
        }

        private bool TrySmartTrainAtBuilding(int unitId, BuildingEntity b)
        {
            if (_world == null) return false;
            if (!_world.CanSendUnitToBuilding(unitId, b.Id, out UnitType resulting)) return false;
            var u = _world.GetUnit(unitId)!;
            var resSpec = GameCatalog.GetUnit(resulting);
            if (IsLanClient)
            {
                _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.SendUnitToBuilding, EntityId = unitId, TargetId = b.Id });
                _audio.PlayOrderMove();
                _audio.PlayUnitOrderVoice(u, b.Type == BuildingType.Stables ? "mount" : "train");
                _renderer.SpawnCommandPing(new Vector2(b.Center.X, b.Center.Y), new Color(1f, 0.86f, 0.34f));
                _hud.ShowToast($"{u.Spec.Name} -> {b.Spec.ShortName} ({resSpec.Name})", new Color(1f, 0.86f, 0.38f));
                return true;
            }
            if (_world.SendUnitToBuilding(unitId, b.Id))
            {
                _audio.PlayOrderMove();
                _audio.PlayUnitOrderVoice(u, b.Type == BuildingType.Stables ? "mount" : "train");
                _renderer.SpawnCommandPing(new Vector2(b.Center.X, b.Center.Y), new Color(1f, 0.86f, 0.34f));
                _hud.ShowToast($"{u.Spec.Name} -> {b.Spec.ShortName} ({resSpec.Name})", new Color(1f, 0.86f, 0.38f));
                return true;
            }
            _hud.ShowToast($"Need {resSpec.TrainCostTimber} Timb • {resSpec.TrainCostOre} Ore for {resSpec.Name}", new Color(1f, 0.46f, 0.36f));
            return true;
        }

        private void RecordAlertHistory(Vec2 pos, string label)
        {
            if (pos.LengthSquared() < 1f) return;
            double now = Time.GetTicksMsec() * 0.001;
            if (_alertHistory.Count > 0 && Vec2.Distance(_alertHistory[0].Pos, pos) < 120f && now - _lastAlertHistorySec < 2.5)
                return;
            _lastAlertHistorySec = now;
            _alertHistory.Insert(0, (pos, label));
            if (_alertHistory.Count > 5) _alertHistory.RemoveAt(_alertHistory.Count - 1);
            _alertHistoryCursor = 0;
        }

        private void HandleWorldLongPress(Vector2 screenPos, Vector2 worldPos)
        {
            if (!_inMatch || _inReplayMode || _inMapEditor || _pauseMenuOpen || _world == null || _lan.IsSpectator) return;
            if (HasPendingMode()) return;
            var lpBld = FindBuildingAt(worldPos, roofPadY: 16f);
            bool insideBldTileRect = lpBld != null && new Rect2(
                lpBld.TileOrigin.X * WorldMap.TileSize, lpBld.TileOrigin.Y * WorldMap.TileSize,
                lpBld.WidthTiles * WorldMap.TileSize, lpBld.HeightTiles * WorldMap.TileSize).HasPoint(worldPos);
            // Prefer friendly unit ONLY if not directly on top of a friendly building's footprint
            var lpUnit = FindUnitAt(worldPos, _localFaction, lpBld != null && lpBld.Faction == _localFaction ? 22f : 42f);
            if (lpUnit != null && !(lpBld != null && lpBld.Faction == _localFaction && insideBldTileRect))
            {
                // Preserve multi-unit lasso selection if long-pressing a unit already inside it!
                if (!(_selectedUnitIds.Count > 1 && _selectedUnitIds.Contains(lpUnit.Id)))
                    SelectUnit(lpUnit.Id);
                _audio.PlaySelectUnit();
                _hud.ShowUnitQuickMenu(screenPos, lpUnit);
                return;
            }
            if (lpBld != null && lpBld.Faction == _localFaction)
            {
                SelectBuilding(lpBld.Id);
                _audio.PlaySelectBuilding(lpBld.Type);
                if (!lpBld.IsConstructed)
                {
                    _hud.SetContextCollapsed(false);
                    string verb = lpBld.Spec.IsOrganic ? "morphing" : "under construction";
                    _hud.ShowToast($"{lpBld.Spec.ShortName} {verb} ({(int)(lpBld.BuildRatio * 100f)}%)", new Color(0.96f, 0.84f, 0.36f));
                    return;
                }
                if (!_hud.ShowBuildingQuickMenu(screenPos, lpBld))
                    _hud.SetContextCollapsed(false);
                return; // NEVER fall through to unit Move/Patrol/Hold radial wheel when long-pressing a friendly building!
            }
            bool hasUnit = _selectedUnitId >= 0 || _selectedUnitIds.Count > 0 || _selectedSquadId >= 0;
            bool hasSkill = false;
            bool isLurker = false;
            bool isWorker = false;
            if (_selectedUnitIds.Count > 1)
            {
                bool allW = true;
                for (int gi = 0; gi < _selectedUnitIds.Count; gi++)
                {
                    var gu = _world.GetUnit(_selectedUnitIds[gi]);
                    if (gu == null || !gu.IsAlive) continue;
                    if (!gu.IsWorker) allW = false;
                    if (gu.Type == UnitType.SporeLurker) isLurker = true;
                    if (gu.IsHero || GameCatalog.HasSpecialSkill1(gu)) hasSkill = true;
                }
                isWorker = allW;
            }
            else if (_selectedSquadId >= 0)
            {
                var sq = _world.GetSquad(_selectedSquadId);
                var lt = sq != null ? _world.GetUnit(sq.LieutenantUnitId) : null;
                if (lt != null && lt.IsAlive)
                {
                    hasSkill = lt.IsHero || GameCatalog.HasSpecialSkill1(lt);
                    isLurker = lt.Type == UnitType.SporeLurker;
                }
            }
            else if (_selectedUnitId >= 0)
            {
                var su = _world.GetUnit(_selectedUnitId);
                hasSkill = su != null && (su.IsHero || GameCatalog.HasSpecialSkill1(su));
                isLurker = su?.Type == UnitType.SporeLurker;
                isWorker = su?.IsWorker == true;
            }
            string? skillLabel = null;
            UnitEntity? skillUnit = _selectedSquadId >= 0
                ? (_world.GetSquad(_selectedSquadId) is { } rsq ? _world.GetUnit(rsq.LieutenantUnitId) : null)
                : (_selectedUnitId >= 0 ? _world.GetUnit(_selectedUnitId) : null);
            if (skillUnit != null && skillUnit.IsAlive)
            {
                if (skillUnit.Type == UnitType.SporeLurker)
                    skillLabel = skillUnit.IsBurrowed ? "UNBURR" : "BURROW";
                else if (skillUnit.IsHero)
                    skillLabel = GameCatalog.GetHeroSkillShortLabel(skillUnit.HeroLineage);
                else if (skillUnit.IsCommander)
                    skillLabel = skillUnit.Spec.IsXeno ? "PULSE" : "WARHORN";
                else if (GameCatalog.HasSpecialSkill1(skillUnit))
                    skillLabel = skillUnit.Type == UnitType.Warlock ? "METEOR"
                        : (skillUnit.Type == UnitType.Templar ? "SMITE"
                        : (skillUnit.Type == UnitType.Champion ? "SLAM"
                        : (skillUnit.Type == UnitType.BroodQueen ? "CREEP"
                        : (skillUnit.Type == UnitType.Cerebrate ? "NOVA"
                        : (skillUnit.Type == UnitType.GryphonRider ? "BOLT"
                        : (skillUnit.Type == UnitType.HiveLeviathan ? "GORE" : "SKILL"))))));
            }
            _hud.ShowRadialWheel(screenPos, worldPos, hasUnit, hasSkill, isLurker, isWorker, skillLabel);
        }

        private bool TryFindResourceTileNear(Vector2 worldPos, out Int2 tile, out TileKind kind)
        {
            tile = default;
            kind = TileKind.Grass;
            if (_world == null) return false;
            Int2 center = _world.Map.WorldToTile(new Vec2(worldPos.X, worldPos.Y));
            TileKind ck = _world.Map.GetTile(center.X, center.Y);
            if ((ck == TileKind.Forest || ck == TileKind.OreVein) && _world.Map.GetResource(center.X, center.Y) > 0)
            {
                tile = center; kind = ck; return true;
            }
            Vec2 wp = new(worldPos.X, worldPos.Y);
            int[] dx = { 0, 1, -1, 0 };
            int[] dy = { 1, 0, 0, -1 };
            float bestD = 38f;
            bool found = false;
            for (int i = 0; i < 4; i++)
            {
                Int2 nt = new(center.X + dx[i], center.Y + dy[i]);
                TileKind nk = _world.Map.GetTile(nt.X, nt.Y);
                if ((nk != TileKind.Forest && nk != TileKind.OreVein) || _world.Map.GetResource(nt.X, nt.Y) <= 0) continue;
                float d = Vec2.Distance(wp, _world.Map.TileToWorldCenter(nt.X, nt.Y));
                if (d < bestD) { bestD = d; tile = nt; kind = nk; found = true; }
            }
            return found;
        }

        private UnitEntity? FindUnitAt(Vector2 worldPos, FactionId faction, float maxDist = 38f)
        {
            if (_world == null) return null;
            Vec2 tap = new(worldPos.X, worldPos.Y);
            UnitEntity? best = null;
            float bestDist = maxDist;
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.Faction != faction) continue;
                float d = Vec2.Distance(tap, u.Position);
                if (d < bestDist) { bestDist = d; best = u; }
            }
            return best;
        }

        private UnitEntity? FindHostileUnitAt(Vector2 worldPos, float maxDist = 40f)
        {
            if (_world == null) return null;
            Vec2 tap = new(worldPos.X, worldPos.Y);
            UnitEntity? best = null;
            float bestDist = maxDist;
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside || !SimulationWorld.AreHostile(_localFaction, u.Faction)) continue;
                Int2 t = _world.Map.WorldToTile(u.Position);
                if (_world.Map.GetFog(t.X, t.Y) != FogState.Visible || !_world.IsUnitDetected(u, _localFaction)) continue;
                float d = Vec2.Distance(tap, u.Position);
                if (d < bestDist) { bestDist = d; best = u; }
            }
            return best;
        }

        private bool ToggleSelectedLurkersBurrow(int fallbackUid)
        {
            if (_world == null) return false;
            var lurkers = new List<UnitEntity>();
            var bIds = CollectActiveSelectionUnitIds();
            for (int bi = 0; bi < bIds.Count; bi++)
            {
                var lu = _world.GetUnit(bIds[bi]);
                if (lu != null && lu.IsAlive && !lu.IsHiddenInside && lu.Faction == _localFaction && lu.Type == UnitType.SporeLurker)
                    lurkers.Add(lu);
            }
            if (lurkers.Count == 0 && fallbackUid >= 0)
            {
                var fb = _world.GetUnit(fallbackUid);
                if (fb != null && fb.IsAlive && !fb.IsHiddenInside && fb.Faction == _localFaction && fb.Type == UnitType.SporeLurker)
                    lurkers.Add(fb);
            }
            if (lurkers.Count == 0) return false;
            bool anyUnburrowed = false;
            for (int li = 0; li < lurkers.Count; li++)
                if (!lurkers[li].IsBurrowed) { anyUnburrowed = true; break; }
            int toggled = 0;
            for (int li = 0; li < lurkers.Count; li++)
            {
                var lurk = lurkers[li];
                if (anyUnburrowed && lurk.IsBurrowed) continue;
                if (IsLanClient)
                    _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.ToggleBurrow, EntityId = lurk.Id });
                else
                    _world.ToggleBurrow(lurk.Id);
                toggled++;
            }
            _audio.PlayUiClick();
            if (toggled > 0)
                _hud.ShowToast(anyUnburrowed ? $"Burrowed {toggled} Spore Lurker{(toggled == 1 ? "" : "s")}" : $"Unburrowed {toggled} Spore Lurker{(toggled == 1 ? "" : "s")}", new Color(0.76f, 0.42f, 1f));
            return true;
        }

        private BuildingEntity? FindBuildingAt(Vector2 worldPos, float roofPadY = 0f)
        {
            if (_world == null) return null;
            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                if (b.Faction != _localFaction)
                {
                    bool anyExplored = false;
                    for (int dy = 0; dy < b.HeightTiles && !anyExplored; dy++)
                        for (int dx = 0; dx < b.WidthTiles && !anyExplored; dx++)
                            if (_world.Map.GetFog(b.TileOrigin.X + dx, b.TileOrigin.Y + dy) != FogState.Unexplored)
                                anyExplored = true;
                    if (!anyExplored) continue;
                }
                if (new Rect2(b.TileOrigin.X * WorldMap.TileSize, b.TileOrigin.Y * WorldMap.TileSize - roofPadY,
                    b.WidthTiles * WorldMap.TileSize, b.HeightTiles * WorldMap.TileSize + roofPadY).HasPoint(worldPos))
                    return b;
            }
            return null;
        }

        private void ShowLoreSubtitleIfEnabled(string voiceId)
        {
            if (!_profile.Data.SubtitlesEnabled || string.IsNullOrEmpty(voiceId)) return;
            string? text = voiceId switch
            {
                "lore_survival_chronicle" => "The outer garrisons have fallen. Endless waves converge on the last bastion. Hold the line, claim the sacred shrines, and endure the storm!",
                "lore_victory_chronicler" => "Another chapter is carved in iron and flame. The chronicle of the Forsaken Lords marches on.",
                "hivemind_victory" => "Victory. All biomass belongs to the Swarm.",
                "lore_chronicle_intro" => "Three centuries the Iron Crown stood unbroken, bound by the six Sunforged Relics. Then the high throne shattered, lords turned on lords, and a living violet star tore open the sky. Now medieval steel and dragonfire face the creeping Xeno Hive.",
                "lore_iron_crown_prologue" => "The realm bleeds from civil war, and now alien spires erupt from Crown Basin. Rally the peasants, forge our blades, and reclaim the Shattered Crown before darkness takes Valenreach!",
                "lore_xeno_hive_prologue" => "We have crossed the cold void to claim the star-beacons of this world. Spread the living creep. Assimilate their keeps. Their steel shall feed the Overhive.",
                "lore_caldera_finale" => "Ash chokes the Obsidian Caldera. Above the magma rim, every blade, dragon, and brood-beast gathers for the final reckoning of Valenreach.",
                _ => null
            };
            if (text == null && voiceId.StartsWith("brief_", StringComparison.Ordinal))
            {
                for (int mi = 0; mi < CampaignCatalog.Missions.Length; mi++)
                {
                    if (string.Equals(CampaignCatalog.Missions[mi].NarratorVoiceId, voiceId, StringComparison.Ordinal))
                    {
                        text = CampaignCatalog.Missions[mi].StoryPrologue;
                        break;
                    }
                }
            }
            if (text != null)
                _hud.ShowSubtitle(text, MathF.Max(6.5f, _audio.GetVoiceDurationSec(voiceId) + 0.5f));
        }

        private void PlaySquadVoice(int squadId, string action)
        {
            if (_world == null) return;
            var sq = _world.GetSquad(squadId);
            var lt = sq != null ? _world.GetUnit(sq.LieutenantUnitId) : null;
            if (lt != null && lt.IsAlive) _audio.PlayUnitOrderVoice(lt, action);
        }

        private void PlaySpecialVoice(UnitEntity u, int slot)
        {
            if (u.Spec.IsXeno) return; // ConsumeSimEvents plays bespoke Xeno ability voices (never bark attack lines during Transfuse/Inject Larva!)
            string act = slot == 1
                ? (u.IsCommander ? "warcry" : u.Type switch
                {
                    UnitType.Champion => "slam",
                    UnitType.Acolyte => "sunfire",
                    UnitType.Templar => "smite",
                    _ => "attack"
                })
                : (u.IsCommander ? "banner" : u.Type switch
                {
                    UnitType.Champion => "storm",
                    UnitType.Acolyte => "ward",
                    _ => "attack"
                });
            _audio.PlayUnitOrderVoice(u, act);
        }

        private void TriggerUnitSelectVoice(UnitEntity u)
        {
            double now = Time.GetTicksMsec() * 0.001;
            if (u.Id == _lastVoiceUnitId && (now - _lastUnitClickTimeSec) <= 6.0)
                _sameUnitClickCount++;
            else
            {
                _lastVoiceUnitId = u.Id;
                _sameUnitClickCount = 1;
            }
            _lastUnitClickTimeSec = now;
            _audio.PlayUnitSelectVoice(u, _sameUnitClickCount);
        }

        private static string FormatUnitIdsCsv(IReadOnlyList<int> ids)
        {
            if (ids.Count == 0) return "";
            var sb = new System.Text.StringBuilder(ids.Count * 4);
            for (int i = 0; i < ids.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(ids[i]);
            }
            return sb.ToString();
        }

        private void SelectUnit(int id) { _selectedUnitIds.Clear(); _activeSubgroupType = null; _hud?.SetActiveSubgroup(null); _selectedUnitId = id; _selectedBuildingId = -1; _selectedSquadId = -1; SyncSelectionToViews(); }
        private void SelectBuilding(int id) { _selectedUnitIds.Clear(); _activeSubgroupType = null; _hud?.SetActiveSubgroup(null); _selectedUnitId = -1; _selectedBuildingId = id; _selectedSquadId = -1; SyncSelectionToViews(); }
        private void SelectSquad(int id) { _selectedUnitIds.Clear(); _activeSubgroupType = null; _hud?.SetActiveSubgroup(null); _selectedUnitId = -1; _selectedBuildingId = -1; _selectedSquadId = id; SyncSelectionToViews(); }

        private bool HasPendingTacticalMapOrder() =>
            _pendingAttackMoveUnitId >= 0 || _pendingMoveUnitId >= 0 || _pendingPatrolUnitId >= 0
            || _pendingBombardUnitId >= 0 || _pendingMoveSquadId >= 0 || _pendingRallyBuildingId >= 0
            || _pendingOrderType.HasValue;

        private Color GetPendingTacticalPingColor()
        {
            if (_pendingAttackMoveUnitId >= 0 || _pendingBombardUnitId >= 0 || _pendingOrderType == SquadOrderType.HuntArea)
                return new Color(1f, 0.40f, 0.30f);
            if (_pendingRallyBuildingId >= 0 || _pendingOrderType == SquadOrderType.HoldZone)
                return new Color(1f, 0.86f, 0.34f);
            if (_pendingPatrolUnitId >= 0)
                return new Color(0.42f, 0.84f, 1f);
            return new Color(0.28f, 0.96f, 0.80f);
        }

        private void RallyCombatForces(bool unassignedOnly)
        {
            if (_world == null || !_inMatch || _inReplayMode || _inMapEditor || _pauseMenuOpen) return;
            Vec2 target = new(_camera.Position.X, _camera.Position.Y);
            int count = _world.RallyCombatUnits(_localFaction, target, unassignedOnly, out var ralliedIds);
            if (count == 0)
            {
                string emptyMsg = unassignedOnly ? "No unassigned combat units (workers excluded)" : "No combat units ready";
                _hud.ShowToast(emptyMsg, new Color(0.92f, 0.78f, 0.42f));
                return;
            }
            _selectedUnitIds.Clear();
            for (int i = 0; i < ralliedIds.Count; i++) _selectedUnitIds.Add(ralliedIds[i]);
            _selectedUnitId = ralliedIds[0];
            _selectedBuildingId = -1;
            _selectedSquadId = -1;
            SyncSelectionToViews();
            _renderer.SpawnCommandPing(_camera.Position, unassignedOnly ? new Color(0.36f, 0.86f, 1f) : new Color(1f, 0.48f, 0.28f));
            _audio.PlayOrderMove();
            string tag = unassignedOnly ? "unassigned force(s)" : "combat force(s)";
            _hud.ShowToast($"Rallying {count} {tag} here!", unassignedOnly ? new Color(0.46f, 0.90f, 1f) : new Color(1f, 0.74f, 0.42f));
        }

        private void SelectAllCombatArmy()
        {
            if (_world == null || !_inMatch || _inReplayMode || _inMapEditor || _pauseMenuOpen) return;
            var army = _world.GetCombatUnits(_localFaction);
            if (army.Count == 0)
            {
                _hud.ShowToast("No combat units ready", new Color(0.92f, 0.78f, 0.42f));
                return;
            }
            bool alreadyAllSelected = _selectedUnitIds.Count == army.Count;
            _selectedUnitIds.Clear();
            Vec2 sum = Vec2.Zero;
            for (int i = 0; i < army.Count; i++)
            {
                _selectedUnitIds.Add(army[i].Id);
                sum += army[i].Position;
            }
            _selectedUnitId = army[0].Id;
            _selectedBuildingId = -1;
            _selectedSquadId = -1;
            SyncSelectionToViews();
            _audio.PlaySelectUnit();
            if (alreadyAllSelected)
                _camera.FocusWorldPosition(new Vector2(sum.X / army.Count, sum.Y / army.Count));
            _hud.ShowToast($"Army selected ({army.Count} units)", new Color(0.56f, 0.96f, 0.68f));
        }

        private void SelectDefaultUnitsForCommandMenu()
        {
            if (_world == null || !_inMatch || _inReplayMode || _inMapEditor || _pauseMenuOpen) return;
            var army = _world.GetCombatUnits(_localFaction);
            if (army.Count == 1)
            {
                SelectUnit(army[0].Id);
                _audio.PlaySelectUnit();
                return;
            }
            if (army.Count > 1)
            {
                _selectedUnitIds.Clear();
                for (int i = 0; i < army.Count; i++)
                    _selectedUnitIds.Add(army[i].Id);
                _selectedUnitId = army[0].Id;
                _selectedBuildingId = -1;
                _selectedSquadId = -1;
                SyncSelectionToViews();
                _audio.PlaySelectUnit();
                return;
            }
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (u.IsAlive && !u.IsHiddenInside && u.Faction == _localFaction)
                {
                    SelectUnit(u.Id);
                    _audio.PlaySelectUnit();
                    return;
                }
            }
            var keep = _world.GetKeep(_localFaction);
            if (keep != null)
            {
                SelectBuilding(keep.Id);
                _audio.PlaySelectUnit();
                return;
            }
            _hud.ShowToast("No units available to command.", new Color(0.92f, 0.78f, 0.42f));
        }

        public bool BindControlGroup(int idx)
        {
            if (_world == null || idx < 0 || idx >= _controlGroups.Length) return false;
            var slot = _controlGroups[idx];
            string boundLabel = "";
            if (_selectedUnitIds.Count > 1)
            {
                slot.Clear();
                for (int i = 0; i < _selectedUnitIds.Count; i++)
                {
                    var u = _world.GetUnit(_selectedUnitIds[i]);
                    if (u != null && u.IsAlive && u.Faction == _localFaction) slot.UnitIds.Add(u.Id);
                }
                if (slot.UnitIds.Count > 0) boundLabel = $"{slot.UnitIds.Count} units";
            }
            else if (_selectedUnitId >= 0)
            {
                var bu = _world.GetUnit(_selectedUnitId);
                if (bu != null && bu.IsAlive && bu.Faction == _localFaction) { slot.Clear(); slot.UnitIds.Add(bu.Id); boundLabel = bu.DisplayName; }
            }
            else if (_selectedBuildingId >= 0)
            {
                var bb = _world.GetBuilding(_selectedBuildingId);
                if (bb != null && bb.IsAlive && bb.Faction == _localFaction) { slot.Clear(); slot.BuildingId = bb.Id; boundLabel = bb.Spec.Name; }
            }
            else if (_selectedSquadId >= 0)
            {
                var bsq = _world.GetSquad(_selectedSquadId);
                if (bsq != null && bsq.Faction == _localFaction) { slot.Clear(); slot.SquadId = bsq.Id; boundLabel = bsq.Name; }
            }
            if (string.IsNullOrEmpty(boundLabel)) return false;
            SyncControlGroupPinsToHud();
            _hud.ShowToast($"Pin {idx + 1} bound: {boundLabel}", new Color(0.95f, 0.86f, 0.42f));
            _audio.PlayUiClick();
            return true;
        }

        public bool AppendToControlGroup(int idx)
        {
            if (_world == null || idx < 0 || idx >= _controlGroups.Length) return false;
            var slot = _controlGroups[idx];
            slot.UnitIds.RemoveAll(id => { var u = _world.GetUnit(id); return u == null || !u.IsAlive; });
            if (slot.BuildingId >= 0) { var bd = _world.GetBuilding(slot.BuildingId); if (bd == null || !bd.IsAlive) slot.BuildingId = -1; }
            if (slot.SquadId >= 0 && _world.GetSquad(slot.SquadId) == null) slot.SquadId = -1;

            var addIds = CollectActiveSelectionUnitIds();
            if (addIds.Count == 0) return BindControlGroup(idx);

            // If this slot maps to an existing Company (via ResolveSlotSquad), append combat units into that Company!
            var squads = _world.GetFactionSquads(_localFaction);
            var targetSq = ResolveSlotSquad(idx, squads);
            if (targetSq != null)
            {
                var combatIds = new List<int>();
                for (int i = 0; i < addIds.Count; i++)
                {
                    var cu = _world.GetUnit(addIds[i]);
                    if (cu != null && cu.IsAlive && !cu.IsHiddenInside && cu.Faction == _localFaction && cu.IsCombatUnit && !cu.IsWorker)
                        combatIds.Add(cu.Id);
                }
                if (combatIds.Count > 0)
                {
                    if (IsLanClient)
                    {
                        _lan.SendCommandToHost(new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 2, TargetId = targetSq.Id, Text = FormatUnitIdsCsv(combatIds) });
                        _audio.PlayOrderHorn();
                        return true;
                    }
                    int addedSq = _world.AssignUnitsToSquad(_localFaction, combatIds, targetSq.Id);
                    if (addedSq > 0)
                    {
                        Color sc = WorldRenderer.GetSquadColor(targetSq.ColorIndex, _profile.Data.ColorblindMode);
                        _audio.PlayOrderHorn();
                        _hud.ShowToast($"Added {addedSq} troop{(addedSq == 1 ? "" : "s")} -> Group {idx + 1} ({targetSq.Name})", sc);
                        SyncControlGroupPinsToHud();
                        return true;
                    }
                }
            }

            if (slot.BuildingId >= 0 || slot.SquadId >= 0)
            {
                // Convert squad pin to unit-list union if appending units
                if (slot.SquadId >= 0)
                {
                    var sq = _world.GetSquad(slot.SquadId);
                    slot.Clear();
                    if (sq != null)
                    {
                        if (_world.GetUnit(sq.LieutenantUnitId) is { IsAlive: true } lt) slot.UnitIds.Add(lt.Id);
                        for (int i = 0; i < sq.MemberIds.Count; i++)
                            if (!slot.UnitIds.Contains(sq.MemberIds[i])) slot.UnitIds.Add(sq.MemberIds[i]);
                    }
                }
                else slot.Clear();
            }
            int added = 0;
            for (int i = 0; i < addIds.Count; i++)
            {
                var u = _world.GetUnit(addIds[i]);
                if (u != null && u.IsAlive && u.Faction == _localFaction && !slot.UnitIds.Contains(u.Id))
                {
                    slot.UnitIds.Add(u.Id);
                    added++;
                }
            }
            SyncControlGroupPinsToHud();
            _hud.ShowToast(added > 0 ? $"Pin {idx + 1}: +{added} unit{(added == 1 ? "" : "s")} ({slot.UnitIds.Count} total)" : $"Pin {idx + 1}: {slot.UnitIds.Count} units", new Color(0.95f, 0.86f, 0.42f));
            _audio.PlayUiClick();
            return true;
        }

        public bool RecallControlGroup(int idx, bool snap, bool allowSquadFallback)
        {
            if (_world == null || idx < 0 || idx >= _controlGroups.Length) return false;
            var cg = _controlGroups[idx];
            cg.UnitIds.RemoveAll(id => { var u = _world.GetUnit(id); return u == null || !u.IsAlive; });
            if (cg.UnitIds.Count > 1)
            {
                _selectedUnitIds.Clear();
                _selectedUnitIds.AddRange(cg.UnitIds);
                _selectedUnitId = cg.UnitIds[0];
                _selectedBuildingId = -1;
                _selectedSquadId = -1;
                SyncSelectionToViews();
                _audio.PlaySelectUnit();
                if (snap)
                {
                    Vec2 sum = Vec2.Zero;
                    int cnt = 0;
                    for (int i = 0; i < cg.UnitIds.Count; i++) { var u = _world.GetUnit(cg.UnitIds[i]); if (u != null) { sum += u.Position; cnt++; } }
                    if (cnt > 0) _camera.FocusWorldPosition(new Vector2(sum.X / cnt, sum.Y / cnt));
                }
                return true;
            }
            if (cg.UnitIds.Count == 1)
            {
                var u = _world.GetUnit(cg.UnitIds[0]);
                if (u != null && u.IsAlive)
                {
                    SelectUnit(u.Id);
                    _audio.PlaySelectUnit();
                    if (snap) _camera.FocusWorldPosition(new Vector2(u.Position.X, u.Position.Y));
                    return true;
                }
                cg.Clear();
            }
            if (cg.BuildingId >= 0)
            {
                var b = _world.GetBuilding(cg.BuildingId);
                if (b != null && b.IsAlive)
                {
                    SelectBuilding(b.Id);
                    _audio.PlaySelectUnit();
                    if (snap) _camera.FocusWorldPosition(new Vector2(b.Center.X, b.Center.Y));
                    return true;
                }
                cg.Clear();
            }
            if (cg.SquadId >= 0)
            {
                var sq = _world.GetSquad(cg.SquadId);
                if (sq != null)
                {
                    SelectSquad(sq.Id);
                    _audio.PlaySelectUnit();
                    if (snap)
                    {
                        var lt = _world.GetUnit(sq.LieutenantUnitId);
                        var pos = lt != null && lt.IsAlive && !lt.IsHiddenInside ? lt.Position : sq.ZoneCenter;
                        _camera.FocusWorldPosition(new Vector2(pos.X, pos.Y));
                    }
                    return true;
                }
                cg.Clear();
            }
            SyncControlGroupPinsToHud();
            return false;
        }

        private void SyncControlGroupPinsToHud()
        {
            string[] labels = new string[4];
            bool[] filled = new bool[4];
            Color[] colors = new Color[4];
            var squads = _world != null ? _world.GetFactionSquads(_localFaction) : null;
            bool hasCombatSelected = false;
            if (_world != null)
            {
                if (_selectedUnitIds.Count > 0)
                {
                    for (int si = 0; si < _selectedUnitIds.Count; si++)
                    {
                        var cu = _world.GetUnit(_selectedUnitIds[si]);
                        if (cu != null && cu.IsAlive && !cu.IsHiddenInside && cu.Faction == _localFaction && cu.IsCombatUnit && !cu.IsWorker)
                        { hasCombatSelected = true; break; }
                    }
                }
                else if (_selectedUnitId >= 0)
                {
                    var cu = _world.GetUnit(_selectedUnitId);
                    if (cu != null && cu.IsAlive && !cu.IsHiddenInside && cu.Faction == _localFaction && cu.IsCombatUnit && !cu.IsWorker)
                        hasCombatSelected = true;
                }
            }
            var tooltips = new string[4];
            for (int i = 0; i < 4; i++)
            {
                var cg = _controlGroups[i];
                if (_world != null)
                {
                    cg.UnitIds.RemoveAll(id => { var u = _world.GetUnit(id); return u == null || !u.IsAlive; });
                    if (cg.BuildingId >= 0) { var bd = _world.GetBuilding(cg.BuildingId); if (bd == null || !bd.IsAlive) cg.BuildingId = -1; }
                    if (cg.SquadId >= 0 && _world.GetSquad(cg.SquadId) == null) cg.SquadId = -1;
                }
                var sqSlot = ResolveSlotSquad(i, squads);
                if (sqSlot != null)
                {
                    int totalTroops = sqSlot.MemberIds.Count + (_world?.GetUnit(sqSlot.LieutenantUnitId) is { IsAlive: true } ? 1 : 0);
                    labels[i] = $"G{i + 1}:{totalTroops}";
                    filled[i] = true;
                    colors[i] = WorldRenderer.GetSquadColor(sqSlot.ColorIndex, _profile.Data.ColorblindMode);
                    tooltips[i] = $"{sqSlot.Name} ({totalTroops} troops • {sqSlot.Order})\nTap: Select • Double-tap: Center • Hold / Shift / Right-click: Add selected";
                }
                else if (cg.UnitIds.Count > 1)
                {
                    labels[i] = $"{i + 1}:×{cg.UnitIds.Count}"; filled[i] = true; colors[i] = new Color(0.40f, 0.62f, 0.86f);
                    var compCounts = new Dictionary<UnitType, int>();
                    for (int ci = 0; ci < cg.UnitIds.Count; ci++)
                    {
                        var cu = _world?.GetUnit(cg.UnitIds[ci]);
                        if (cu == null) continue;
                        compCounts[cu.Type] = compCounts.TryGetValue(cu.Type, out int cnt) ? cnt + 1 : 1;
                    }
                    var compParts = new List<string>();
                    foreach (var kv in compCounts)
                    {
                        if (compParts.Count >= 3) { compParts.Add("..."); break; }
                        compParts.Add($"{kv.Value}× {GameCatalog.GetUnit(kv.Key).Name}");
                    }
                    string compStr = compParts.Count > 0 ? string.Join(", ", compParts) : $"{cg.UnitIds.Count} units";
                    tooltips[i] = $"Control Group {i + 1} ({cg.UnitIds.Count} units): {compStr}\nTap: Select • Double-tap: Center • Ctrl+{i + 1}: Rebind";
                }
                else if (cg.UnitIds.Count == 1)
                {
                    var u = _world?.GetUnit(cg.UnitIds[0]);
                    labels[i] = u != null && u.IsHero ? $"{i + 1}:H" : $"{i + 1}:U"; filled[i] = true; colors[i] = new Color(0.40f, 0.62f, 0.86f);
                    tooltips[i] = $"Control Group {i + 1}: {(u != null ? u.Name : "Unit")}\nTap: Select • Double-tap: Center";
                }
                else if (cg.BuildingId >= 0)
                {
                    var b = _world?.GetBuilding(cg.BuildingId);
                    labels[i] = b?.Type is BuildingType.Keep or BuildingType.Overhive ? $"{i + 1}:KP" : $"{i + 1}:B"; filled[i] = true; colors[i] = new Color(0.46f, 0.68f, 0.56f);
                    tooltips[i] = $"Pinned Building {i + 1}: {(b != null ? b.Spec.Name : "Building")}\nTap: Select • Double-tap: Center";
                }
                else if (cg.SquadId >= 0)
                {
                    var sq = _world?.GetSquad(cg.SquadId);
                    labels[i] = $"{i + 1}:SQ"; filled[i] = true; colors[i] = new Color(0.40f, 0.62f, 0.86f);
                    tooltips[i] = $"Control Group {i + 1}: {(sq != null ? sq.Name : "Company")}\nTap: Select • Double-tap: Center";
                }
                else if (hasCombatSelected && squads != null && squads.Count < 4 && !Array.Exists(labels, l => l != null && l.EndsWith('+')))
                {
                    labels[i] = $"{i + 1}+";
                    filled[i] = true;
                    colors[i] = new Color(0.94f, 0.76f, 0.30f); // Golden 1-tap "Form Group" cue on first empty slot!
                    tooltips[i] = $"Tap to form Group {i + 1} from selected combat troops!";
                }
                else
                {
                    labels[i] = $"{i + 1}"; filled[i] = false; colors[i] = new Color(0.20f, 0.24f, 0.34f);
                    tooltips[i] = $"Empty Slot {i + 1} — Select troops & tap to form Group {i + 1}, or press Ctrl+{i + 1}";
                }
            }
            _hud.UpdateControlGroupPins(labels, filled, colors, tooltips);
        }

        private SquadEntity? ResolveSlotSquad(int slotIdx, List<SquadEntity>? squads)
        {
            if (squads == null || slotIdx < 0 || slotIdx >= _controlGroups.Length) return null;
            if (!_controlGroups[slotIdx].IsEmpty) return null;
            int freeRank = 0;
            for (int s = 0; s < slotIdx; s++)
            {
                if (_controlGroups[s].IsEmpty) freeRank++;
            }
            return freeRank < squads.Count ? squads[freeRank] : null;
        }
        private void ClearSelection(bool rememberPrevious = false)
        {
            if (rememberPrevious && (_selectedUnitId >= 0 || _selectedUnitIds.Count > 0 || _selectedBuildingId >= 0 || _selectedSquadId >= 0))
            {
                _prevSelUnitId = _selectedUnitId;
                _prevSelUnitIds.Clear();
                _prevSelUnitIds.AddRange(_selectedUnitIds);
                _prevSelBuildingId = _selectedBuildingId;
                _prevSelSquadId = _selectedSquadId;
                _prevSelTimeSec = Time.GetTicksMsec() * 0.001;
            }
            _selectedUnitIds.Clear();
            _activeSubgroupType = null;
            _hud?.SetActiveSubgroup(null);
            _selectedUnitId = -1; _selectedBuildingId = -1; _selectedSquadId = -1;
            SyncSelectionToViews();
        }

        private void PruneDeadSelection()
        {
            if (_world == null) return;
            bool changed = false;
            if (_selectedUnitIds.Count > 0)
            {
                for (int i = _selectedUnitIds.Count - 1; i >= 0; i--)
                {
                    var u = _world.GetUnit(_selectedUnitIds[i]);
                    if (u == null || !u.IsAlive || u.IsHiddenInside)
                    {
                        _selectedUnitIds.RemoveAt(i);
                        changed = true;
                    }
                }
            }
            if (_selectedUnitId >= 0)
            {
                var lead = _world.GetUnit(_selectedUnitId);
                if (lead == null || !lead.IsAlive || lead.IsHiddenInside)
                {
                    _selectedUnitId = _selectedUnitIds.Count > 0 ? _selectedUnitIds[0] : -1;
                    changed = true;
                }
            }
            if (_selectedBuildingId >= 0)
            {
                var b = _world.GetBuilding(_selectedBuildingId);
                if (b == null || !b.IsAlive) { _selectedBuildingId = -1; changed = true; }
            }
            if (_selectedSquadId >= 0 && _world.GetSquad(_selectedSquadId) == null)
            {
                _selectedSquadId = -1;
                changed = true;
            }
            if (changed)
            {
                if (_selectedUnitId < 0 && _selectedUnitIds.Count == 0 && _selectedBuildingId < 0 && _selectedSquadId < 0)
                {
                    _activeSubgroupType = null;
                    _hud?.SetActiveSubgroup(null);
                }
                SyncSelectionToViews();
            }
        }

        private void SyncRevealAllUnits()
        {
            bool reveal = _inMapEditor || (_lan != null && _lan.IsSpectator) || (_inReplayMode && _replayFogMode == 0);
            if (_renderer != null) _renderer.RevealAllUnits = reveal;
            if (_hud != null) _hud.RevealAllUnits = reveal;
        }

        private void SyncSelectionToViews()
        {
            _hud.GroupFormation = _groupFormation;
            if (_world != null && _activeSubgroupType.HasValue)
            {
                var ids = CollectActiveSelectionUnitIds();
                UnitType? firstType = null;
                bool hasMultipleTypes = false;
                bool hasActiveType = false;
                for (int i = 0; i < ids.Count; i++)
                {
                    var u = _world.GetUnit(ids[i]);
                    if (u == null || !u.IsAlive || u.IsHiddenInside) continue;
                    if (!firstType.HasValue) firstType = u.Type;
                    else if (firstType.Value != u.Type) hasMultipleTypes = true;
                    if (u.Type == _activeSubgroupType.Value) hasActiveType = true;
                }
                if (!hasMultipleTypes || !hasActiveType)
                {
                    _activeSubgroupType = null;
                    _hud.SetActiveSubgroup(null);
                }
            }
            _renderer.SelectedUnitId = _selectedUnitId;
            _renderer.SelectedUnitIds.Clear();
            _renderer.SelectedUnitIds.AddRange(_selectedUnitIds);
            _renderer.SelectedBuildingId = _selectedBuildingId;
            _renderer.SelectedSquadId = _selectedSquadId;
            _hud.UpdateSelection(_selectedUnitId, _selectedBuildingId, _selectedSquadId, _selectedUnitIds);
            SyncControlGroupPinsToHud();
        }

        public override void _ExitTree()
        {
            if (_profileSaveDebounce > 0f)
            {
                _profileSaveDebounce = 0f;
                _profile?.Save();
            }
            if (GetViewport() != null)
                GetViewport().SizeChanged -= OnRootViewportResized;
#if DEBUG
            _trailer?.Dispose();
#endif
        }

        private void CancelPendingModes()
        {
            _placingBuilding = null; _pendingOrderSquadId = -1; _pendingOrderType = null;
            _pendingMoveUnitId = -1; _pendingAttackMoveUnitId = -1; _pendingPatrolUnitId = -1; _pendingBombardUnitId = -1; _pendingMoveSquadId = -1; _pendingRallyBuildingId = -1; _pendingAssignSquadId = -1;
            _renderer.PlacingBuildingType = null; _renderer.PendingZoneOrder = null;
            _renderer.PendingMoveMode = false; _renderer.PendingOrderCursor = null; _renderer.PendingRallyBuildingId = -1; _renderer.PendingAssignSquadId = -1;
            _renderer.HoveredAbilityHeroId = -1; _renderer.HoveredAbilityIsUlt = false;
            _lassoModeEnabled = false;
            if (_camera != null) _camera.LassoModeEnabled = false;
            _hud.SetLassoActive(false); _hud.SetLassoRect(null);
            _hud.SetActivePlacingBuilding(null); _hud.SetModeBanner(null); _hud.HideRadialWheel();
        }
    }
}
