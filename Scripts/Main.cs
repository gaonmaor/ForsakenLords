using System;
using ForsakenLords.Audio;
using ForsakenLords.Core;
using ForsakenLords.Input;
using ForsakenLords.Judge;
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
        private StudioSplashOverlay _splash = null!;
        private RtsAiJudge? _judge;
        private TrailerDirector? _trailer;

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
        private int _pendingMoveUnitId = -1;
        private int _pendingMoveSquadId = -1;
        private int _pendingRallyBuildingId = -1;
        private int _pendingAssignSquadId = -1;

        public override void _Ready()
        {
            _profile = new PlayerProfileStore();
            _profile.Load();

            _camera = new CameraTouchController { Name = "Camera" };
            AddChild(_camera);
            _camera.OnWorldTap += HandleWorldTap;
            _camera.OnWorldRightClick += HandleWorldRightClick;

            _renderer = new WorldRenderer { Name = "WorldRenderer" };
            AddChild(_renderer);

            _audio = new RtsAudioEngine { Name = "AudioEngine" };
            AddChild(_audio);
            _audio.MusicMuted = _profile.Data.MusicMuted;
            _audio.SfxMuted = _profile.Data.SfxMuted;
            _audio.MusicVolume = _profile.Data.MusicVolume;
            _audio.SfxVolume = _profile.Data.SfxVolume;

            _hud = new RtsHud { Name = "RtsHud" };
            AddChild(_hud);
            _hud.SyncTitleConfig(_profile.Data);
            WireHudEvents();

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
            GetViewport().SizeChanged += SyncSplashSize;
            SyncSplashSize();

            bool skipSplash = false, autoStart = false, runJudge = false, runTrailer = false;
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
            var preset = (MapPreset)Math.Clamp(_profile.Data.LastMapPreset, 0, 2);
            _world = new SimulationWorld(seed: 1337, preset: preset, difficulty: SkirmishDifficulty.Lord);
            _world.SimSpeed = 0.6f;
            _camera.WorldBounds = new Vector2(_world.Map.WorldWidth, _world.Map.WorldHeight);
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
            bool isWeb = OperatingSystem.IsBrowser() || OS.HasFeature("web");
            if (what == NotificationApplicationPaused || (!isWeb && what == NotificationWMWindowFocusOut))
            {
                _audio?.SetMuted(true);
                if (_inMatch && _world != null && _world.Status == MatchStatus.Playing && !_pauseMenuOpen)
                    SetPauseMenuOpen(true);
            }
            else if (what == NotificationApplicationResumed || what == NotificationWMWindowFocusIn)
                _audio?.SetMuted(false);
            else if (what == NotificationWMGoBackRequest && !_splash.IsPlaying)
                HandleBackOrMenuAction();
        }

        private void HandleBackOrMenuAction()
        {
            if (!_inMatch || _world == null || _world.Status != MatchStatus.Playing) return;
            if (_placingBuilding.HasValue || _pendingOrderType.HasValue || _pendingMoveUnitId >= 0 || _pendingMoveSquadId >= 0 || _pendingRallyBuildingId >= 0 || _pendingAssignSquadId >= 0) { CancelPendingModes(); return; }
            SetPauseMenuOpen(!_pauseMenuOpen);
        }

        private void SetPauseMenuOpen(bool open)
        {
            if (_world == null || open == _pauseMenuOpen) return;
            _pauseMenuOpen = open;
            if (open) { _prePauseSpeed = _world.SimSpeed > 0.01f ? _world.SimSpeed : 1.0f; _world.SimSpeed = 0f; _camera.InputEnabled = false; }
            else { _world.SimSpeed = _prePauseSpeed; _camera.InputEnabled = _inMatch; }
            _hud.SetPauseMenuVisible(open);
        }

        private void WireHudEvents()
        {
            _hud.OnStartMatch += StartNewMatch;
            _hud.OnReturnToTitle += () =>
            {
                _inMatch = false; _pauseMenuOpen = false; _camera.InputEnabled = false;
                CancelPendingModes(); _hud.SyncTitleConfig(_profile.Data); _hud.ShowTitleScreen();
            };
            _hud.OnReplayIntro += () =>
            {
                _inMatch = false; _pauseMenuOpen = false; _camera.InputEnabled = false;
                CancelPendingModes(); _hud.HideAll(); SyncSplashSize(); _splash.StartSplash();
            };
            _hud.OnExitGame += () => GetTree().Quit();
            _hud.OnTogglePauseMenu += () => SetPauseMenuOpen(!_pauseMenuOpen);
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
            _hud.OnMusicVolumeChanged += vol =>
            {
                _profile.Data.MusicVolume = Math.Clamp(vol, 0f, 1f);
                _audio.MusicVolume = _profile.Data.MusicVolume;
                _profile.Save();
            };
            _hud.OnSfxVolumeChanged += vol =>
            {
                _profile.Data.SfxVolume = Math.Clamp(vol, 0f, 1f);
                _audio.SfxVolume = _profile.Data.SfxVolume;
                _profile.Save();
            };
            _hud.OnSetWorkerDuty += (uid, duty) =>
            {
                var u = _world?.GetUnit(uid);
                if (u == null || !u.IsAlive || !u.IsWorker) return;
                u.AssignedDuty = duty;
                u.TargetTile = null;
                u.TargetBuildingId = -1;
                u.State = UnitState.Idle;
                _audio.PlayUiClick();
                _renderer.SpawnCommandPing(new Vector2(u.Position.X, u.Position.Y), new Color(0.55f, 0.94f, 0.48f));
            };
            _hud.OnSelectMapPreset += mp => { _profile.Data.LastMapPreset = (int)mp; _profile.Save(); _hud.SyncTitleConfig(_profile.Data); };
            _hud.OnSelectDifficulty += d => { _profile.Data.LastDifficulty = (int)d; _profile.Save(); _hud.SyncTitleConfig(_profile.Data); };
            _hud.OnSetSimSpeed += spd => { if (_world != null) { _world.SimSpeed = spd; if (spd > 0.01f) _prePauseSpeed = spd; } };
            _hud.OnSnapCamp += () => { var k = _world?.GetKeep(FactionId.Player); if (k != null) _camera.FocusWorldPosition(new Vector2(k.Center.X, k.Center.Y)); };
            _hud.OnSnapCommander += () =>
            {
                var c = _world?.GetCommander(FactionId.Player);
                var cu = c != null ? _world?.GetUnit(c.CommanderUnitId) : null;
                if (cu != null) { _camera.FocusWorldPosition(new Vector2(cu.Position.X, cu.Position.Y)); if (cu.SquadId >= 0) SelectSquad(cu.SquadId); }
            };
            _hud.OnSnapSquad += idx =>
            {
                if (_world == null) return;
                var sqs = _world.GetFactionSquads(FactionId.Player);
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
            _hud.OnCastHeroSkill += hid => _world?.CastHeroSkill(hid);
            _hud.OnCastHeroUlt += hid => _world?.CastHeroUltimate(hid);
            _hud.OnSnapAlert += () => { if (_world != null) _camera.FocusWorldPosition(new Vector2(_world.LastAlertPosition.X, _world.LastAlertPosition.Y)); };
            _hud.OnToggleZones += () => _renderer.ShowAllZones = !_renderer.ShowAllZones;
            _hud.OnSelectPlaceBuilding += bt =>
            {
                CancelPendingModes(); _placingBuilding = bt; _renderer.PlacingBuildingType = bt; _hud.SetActivePlacingBuilding(bt);
                _audio.PlayUiClick();
                if (bt.HasValue) { var s = GameCatalog.GetBuilding(bt.Value); _hud.SetModeBanner($"Tap map to place {s.Name} ({s.CostTimber} T • {s.CostOre} O)"); }
            };
            _hud.OnQueuePeasant += () => { if (_world?.QueuePeasantAtAnyKeep(FactionId.Player) == true) _audio.PlayUiClick(); };
            _hud.OnToggleAutoTrain += () => { var k = _world?.GetKeep(FactionId.Player); if (k != null) { _world!.ToggleAutoTrain(k.Id); _audio.PlayUiClick(); } };
            _hud.OnEvolveByBuildingType += bt => { if (_world?.OrderEvolveByBuildingType(FactionId.Player, bt) == true) _audio.PlayOrderMove(); };
            _hud.OnCrossTrainUnit += ut =>
            {
                if (_world == null) return;
                if (_world.OrderCrossTrain(FactionId.Player, ut, _selectedUnitId, out var du, out var dj) && du != null && dj != null)
                {
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(new Vector2(du.Position.X, du.Position.Y), new Color(1f, 0.86f, 0.34f));
                    _renderer.SpawnCommandPing(new Vector2(dj.Center.X, dj.Center.Y), new Color(1f, 0.86f, 0.34f));
                    _hud.ShowToast($"{du.Spec.Name} → {dj.Spec.ShortName} ({GameCatalog.GetUnit(ut).Name})", new Color(1f, 0.86f, 0.38f));
                }
            };
            _hud.OnOrderMountCavalry += ut =>
            {
                if (_world == null) return;
                if (_world.OrderMountCavalry(FactionId.Player, ut, _selectedUnitId, out var du, out var st) && du != null && st != null)
                {
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(new Vector2(du.Position.X, du.Position.Y), new Color(0.46f, 0.86f, 1f));
                    _renderer.SpawnCommandPing(new Vector2(st.Center.X, st.Center.Y), new Color(0.46f, 0.86f, 1f));
                    _hud.ShowToast($"{du.Spec.Name} → Stables ({GameCatalog.GetUnit(ut).Name})", new Color(0.54f, 0.90f, 1f));
                }
                else
                {
                    bool hasStables = _world.GetBuildingOfType(FactionId.Player, BuildingType.Stables, true) != null;
                    _hud.ShowToast(hasStables ? "Need eligible soldier & resources" : "Build Warhorse Stables first!", new Color(1f, 0.46f, 0.36f));
                }
            };
            _hud.OnQueueBallista += () =>
            {
                if (_world == null) return;
                if (_world.QueueBallista(FactionId.Player))
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast("Forging Ironbolt Ballista!", new Color(0.95f, 0.78f, 0.34f));
                }
                else
                {
                    bool hasForge = _world.GetBuildingOfType(FactionId.Player, BuildingType.Blacksmith, true) != null;
                    _hud.ShowToast(hasForge ? "Need 85T • 95O & free Pop" : "Build Blacksmith first!", new Color(1f, 0.46f, 0.36f));
                }
            };
            _hud.OnQueueDragon += () =>
            {
                if (_world == null) return;
                if (_world.QueueDragon(FactionId.Player))
                {
                    _audio.PlayOrderHorn();
                    _hud.ShowToast("Hatching Emberwyrm Dragon!", new Color(1f, 0.50f, 0.20f));
                }
                else
                {
                    bool hasSpire = _world.GetBuildingOfType(FactionId.Player, BuildingType.DragonRoost, true) != null;
                    _hud.ShowToast(hasSpire ? "Need 110T • 145O & free Pop" : "Build Wyrmspire first!", new Color(1f, 0.46f, 0.36f));
                }
            };
            _hud.OnSendUnitToBuilding += (uid, bt) =>
            {
                if (_world == null) return;
                var u = _world.GetUnit(uid);
                if (u != null && _world.SendUnitToDisciplineBuilding(uid, bt))
                {
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(new Vector2(u.Position.X, u.Position.Y), new Color(1f, 0.86f, 0.34f));
                    var b = _world.GetBuilding(u.TrainingBuildingId);
                    if (b != null) _renderer.SpawnCommandPing(new Vector2(b.Center.X, b.Center.Y), new Color(1f, 0.86f, 0.34f));
                    _hud.ShowToast($"{u.Spec.Name} → {GameCatalog.GetBuilding(bt).ShortName}", new Color(1f, 0.86f, 0.38f));
                }
                else if (u != null)
                {
                    _renderer.SpawnFloatingText(new Vector2(u.Position.X, u.Position.Y), "Need dojo / resources", new Color(1f, 0.44f, 0.36f), 0.9f);
                }
            };
            _hud.OnResearchUpgrade += kind =>
            {
                if (_world != null && _world.ResearchUpgrade(FactionId.Player, kind))
                    _audio.PlayUiClick();
            };
            _hud.OnReviveHero += idx => _world?.ReviveFallenHero(FactionId.Player, idx);
            _hud.OnAdjustDuty += (duty, delta) => _world?.AdjustDutyTarget(FactionId.Player, duty, delta);
            _hud.OnBeginSquadOrder += (sqId, order) =>
            {
                if (_world == null) return;
                if (order == SquadOrderType.GuardCamp) { _world.IssueSquadOrder(sqId, order, _world.GetKeep(FactionId.Player)?.Center ?? Vec2.Zero); CancelPendingModes(); }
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
                if (_world.AssignUnitToSquad(uid, sqId))
                {
                    var sq = _world.GetSquad(sqId);
                    var u = _world.GetUnit(uid);
                    _audio.PlayOrderHorn();
                    if (u != null && sq != null)
                    {
                        Color sc = WorldRenderer.SquadColors[sq.ColorIndex % WorldRenderer.SquadColors.Length];
                        _renderer.SpawnCommandPing(new Vector2(u.Position.X, u.Position.Y), sc);
                        _hud.ShowToast($"{u.DisplayName} → {sq.Name}", sc);
                    }
                }
            };
            _hud.OnLeaveSquad += uid =>
            {
                if (_world?.LeaveSquad(uid) == true)
                {
                    _audio.PlayUiClick();
                    _hud.ShowToast("Soldier detached from company", new Color(0.86f, 0.88f, 0.94f));
                }
            };
            _hud.OnSelectSquad += sqId => { _audio.PlaySelectUnit(); SelectSquad(sqId); };
            _hud.OnCommanderDirective += dir => _world?.IssueCommanderDirective(FactionId.Player, dir);
            _hud.OnRallyAllSquads += () => _world?.AttachAllSquadsToCommander(FactionId.Player);
            _hud.OnReattachSquad += sqId => _world?.ReattachSquadToCommander(sqId);
            _hud.OnRecruitSquad += sqId => { if (_world != null && _world.RecruitNearestToSquad(sqId) > 0) _audio.PlayOrderHorn(); };
            _hud.OnToggleAutoRecruit += sqId => _world?.ToggleSquadAutoRecruit(sqId);
            _hud.OnPromoteUnit += uid => { if (_world != null && _world.PromoteToLieutenant(uid, out var sq) && sq != null) SelectSquad(sq.Id); };
            _hud.OnPromoteCommander += uid => { if (_world != null && _world.PromoteToCommander(uid, out _) && _world.GetUnit(uid)?.SquadId >= 0) SelectSquad(_world.GetUnit(uid)!.SquadId); };
            _hud.OnAscendHero += uid => { if (_world?.AscendToHero(uid) == true) { _profile.Data.TotalHeroesAscended++; _profile.Save(); SelectUnit(uid); } };
            _hud.OnJoinNearestSquad += uid => _world?.JoinNearestSquad(uid);
            _hud.OnMinimapJump += pos => _camera.FocusWorldPosition(pos);
            _hud.OnCancelModes += CancelPendingModes;
        }

        private void StartNewMatch()
        {
            var preset = (MapPreset)Math.Clamp(_profile.Data.LastMapPreset, 0, 2);
            var diff = (SkirmishDifficulty)Math.Clamp(_profile.Data.LastDifficulty, 0, 2);
            _world = new SimulationWorld(seed: 1337 + (int)(_profile.Data.MatchesPlayed * 13), preset: preset, difficulty: diff);
            _inMatch = true; _pauseMenuOpen = false; _prePauseSpeed = 1.0f; _endModalShown = false; _accum = 0f;
            CancelPendingModes();

            _camera.WorldBounds = new Vector2(_world.Map.WorldWidth, _world.Map.WorldHeight);
            _camera.InputEnabled = true;
            _renderer.IsTitleDiorama = false;
            _renderer.BindWorld(_world);
            _hud.BindWorld(_world, _camera);
            _hud.ShowGameplayHud();

            var keep = _world.GetKeep(FactionId.Player);
            if (keep != null) _camera.FocusWorldPosition(new Vector2(keep.Center.X + 90f, keep.Center.Y - 40f));
            var squads = _world.GetFactionSquads(FactionId.Player);
            if (squads.Count > 0) SelectSquad(squads[0].Id); else ClearSelection();
        }

        public override void _Process(double delta)
        {
            _audio.SetMusicState(_inMatch, _pauseMenuOpen, _splash.IsPlaying, _world?.NightFactor ?? 0f);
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
                    StartNewMatch,
                    SelectUnit,
                    SelectSquad,
                    SelectBuilding,
                    SetPauseMenuOpen,
                    bt => { _placingBuilding = bt; _renderer.PlacingBuildingType = bt; });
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
                _renderer.CursorWorldPos = _camera.ScreenToWorld(GetViewport().GetMousePosition());
            if (!_pauseMenuOpen)
            {
                _accum += (float)delta;
                int steps = 0;
                while (_accum >= FixedDt && steps < 4) { _world.Step(FixedDt); _accum -= FixedDt; steps++; }
                var events = _world.DrainEvents();
                if (events.Count > 0)
                {
                    _judge?.ObserveEvents(events);
                    _renderer.ConsumeSimEvents(events);
                    _audio.ConsumeSimEvents(events);
                    for (int i = 0; i < events.Count; i++)
                    {
                        var ev = events[i];
                        if (ev.Kind == SimEventKind.UnderAttack) _hud.AddMinimapPing(ev.Position);
                        else if (ev.Kind == SimEventKind.BuildingDestroyed) _camera.AddShake(9f);
                        else if (ev.Kind == SimEventKind.HeroAbilityCast && ev.Text.Contains("ULT")) _camera.AddShake(7f);

                        // Route major announcements into top-center HUD toast lane so combat HP bars stay crisp
                        if (ev.Kind == SimEventKind.HeroAscended)
                        {
                            string clean = ev.Text.StartsWith("HERO: ") ? ev.Text.Substring(6) : ev.Text;
                            _hud.ShowToast(ev.Faction == FactionId.Enemy
                                ? (clean.Contains("DREADLORD") ? clean : $"ENEMY HERO: {clean}")
                                : $"HERO: {clean}",
                                ev.Faction == FactionId.Enemy ? new Color(1f, 0.30f, 0.26f) : new Color(1f, 0.86f, 0.32f));
                        }
                        else if (ev.Kind == SimEventKind.Promoted || ev.Kind == SimEventKind.CommanderOrder)
                            _hud.ShowToast(ev.Text, new Color(0.96f, 0.82f, 0.38f));
                        else if (ev.Kind == SimEventKind.UpgradeComplete || ev.Kind == SimEventKind.RelicCollected || ev.Kind == SimEventKind.BuildingComplete)
                            _hud.ShowToast(ev.Text, new Color(0.48f, 0.92f, 0.68f));
                    }
                }
            }

            _hud.Refresh(_world.SimSpeed, _renderer.ShowAllZones);

            if (_world.Status != MatchStatus.Playing && !_endModalShown)
            {
                _endModalShown = true; _pauseMenuOpen = false; _camera.InputEnabled = false;
                _profile.Data.MatchesPlayed++;
                if (_world.Status == MatchStatus.Victory)
                {
                    _profile.Data.Wins++;
                    if (_profile.Data.BestWinSeconds <= 0f || _world.ElapsedTime < _profile.Data.BestWinSeconds)
                        _profile.Data.BestWinSeconds = _world.ElapsedTime;
                }
                _profile.Save();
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
                    _audio.PlayBuildPlace();
                    _renderer.SpawnCommandPing(worldPos, new Color(0.45f, 1f, 0.56f));
                    CancelPendingModes();
                }
                else _renderer.SpawnFloatingText(worldPos, "Cannot place here", new Color(1f, 0.42f, 0.36f), 0.9f);
                return;
            }

            if (_pendingMoveUnitId >= 0)
            {
                if (_world.IssueUnitMove(_pendingMoveUnitId, new Vec2(worldPos.X, worldPos.Y)))
                {
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(worldPos, new Color(0.28f, 0.96f, 0.80f));
                }
                CancelPendingModes();
                return;
            }

            if (_pendingMoveSquadId >= 0)
            {
                if (_world.IssueSquadMove(_pendingMoveSquadId, new Vec2(worldPos.X, worldPos.Y)))
                {
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(worldPos, new Color(0.28f, 0.96f, 0.80f));
                }
                CancelPendingModes();
                return;
            }

            if (_pendingRallyBuildingId >= 0)
            {
                if (_world.SetBuildingRallyPoint(_pendingRallyBuildingId, new Vec2(worldPos.X, worldPos.Y)))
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
                    if (!u.IsAlive || u.IsHiddenInside || u.Faction != FactionId.Player || !u.IsCombatUnit || u.IsLieutenant) continue;
                    float d = Vec2.Distance(aTap, u.Position);
                    if (d < pDist) { pDist = d; pick = u; }
                }
                if (pick != null)
                {
                    if (_world.AssignUnitToSquad(pick.Id, sq.Id))
                    {
                        Color sc = WorldRenderer.SquadColors[sq.ColorIndex % WorldRenderer.SquadColors.Length];
                        _audio.PlayOrderHorn();
                        _renderer.SpawnCommandPing(new Vector2(pick.Position.X, pick.Position.Y), sc);
                        _hud.ShowToast($"{pick.Spec.Name} → {sq.Name}", sc);
                        if (sq.MemberIds.Count >= GameCatalog.MaxSquadMembers) CancelPendingModes();
                        else _hud.SetModeBanner($"Tap soldiers to assign to {sq.Name} ({sq.MemberIds.Count}/{GameCatalog.MaxSquadMembers})");
                    }
                    else
                    {
                        _renderer.SpawnFloatingText(worldPos, "Company full", new Color(1f, 0.44f, 0.36f), 0.9f);
                        CancelPendingModes();
                    }
                }
                return;
            }

            if (_pendingOrderType.HasValue && _pendingOrderSquadId >= 0)
            {
                var ord = _pendingOrderType.Value;
                _world.IssueSquadOrder(_pendingOrderSquadId, ord, new Vec2(worldPos.X, worldPos.Y));
                bool atk = ord == SquadOrderType.AttackTarget || ord == SquadOrderType.HuntArea;
                if (atk) _audio.PlayOrderAttack(); else _audio.PlayOrderMove();
                _renderer.SpawnCommandPing(worldPos, atk ? new Color(1f, 0.36f, 0.30f) : new Color(0.36f, 0.88f, 1f));
                CancelPendingModes();
                return;
            }

            Vec2 tap = new(worldPos.X, worldPos.Y);
            UnitEntity? bestUnit = null; float bestDist = 38f;
            for (int i = 0; i < _world.Units.Count; i++)
            {
                var u = _world.Units[i];
                if (!u.IsAlive || u.IsHiddenInside || u.Faction != FactionId.Player) continue;
                float d = Vec2.Distance(tap, u.Position);
                if (d < bestDist) { bestDist = d; bestUnit = u; }
            }
            if (bestUnit != null)
            {
                _audio.PlaySelectUnit();
                if (bestUnit.IsLieutenant && bestUnit.SquadId >= 0) SelectSquad(bestUnit.SquadId);
                else SelectUnit(bestUnit.Id);
                return;
            }

            for (int i = 0; i < _world.Buildings.Count; i++)
            {
                var b = _world.Buildings[i];
                if (!b.IsAlive) continue;
                if (new Rect2(b.TileOrigin.X * WorldMap.TileSize, b.TileOrigin.Y * WorldMap.TileSize,
                    b.WidthTiles * WorldMap.TileSize, b.HeightTiles * WorldMap.TileSize).HasPoint(worldPos))
                {
                    // If a trainable friendly unit (or 2-discipline Lieutenant) is selected and taps a dojo, send them directly!
                    int directUid = _selectedUnitId >= 0 ? _selectedUnitId
                        : (_selectedSquadId >= 0 ? (_world.GetSquad(_selectedSquadId)?.LieutenantUnitId ?? -1) : -1);
                    if (directUid >= 0 && b.Faction == FactionId.Player && _world.CanSendUnitToBuilding(directUid, b.Id, out UnitType resulting))
                    {
                        var u = _world.GetUnit(directUid)!;
                        if (_world.SendUnitToBuilding(directUid, b.Id))
                        {
                            _audio.PlayOrderMove();
                            _renderer.SpawnCommandPing(new Vector2(b.Center.X, b.Center.Y), new Color(1f, 0.86f, 0.34f));
                            _hud.ShowToast($"{u.Spec.Name} → {b.Spec.ShortName} ({GameCatalog.GetUnit(resulting).Name})", new Color(1f, 0.86f, 0.38f));
                            return;
                        }
                    }
                    _audio.PlaySelectBuilding(); SelectBuilding(b.Id); return;
                }
            }
            ClearSelection();
        }

        private void HandleWorldRightClick(Vector2 worldPos)
        {
            if (!_inMatch || _pauseMenuOpen || _world == null) return;
            if (_placingBuilding.HasValue || _pendingOrderType.HasValue || _pendingMoveUnitId >= 0 || _pendingMoveSquadId >= 0 || _pendingRallyBuildingId >= 0 || _pendingAssignSquadId >= 0) { CancelPendingModes(); return; }

            // Right-clicking with a production building selected sets its Rally Point!
            if (_selectedBuildingId >= 0)
            {
                var sb = _world.GetBuilding(_selectedBuildingId);
                if (sb != null && sb.IsAlive && sb.Faction == FactionId.Player && sb.SupportsRallyPoint && sb.IsConstructed)
                {
                    if (_world.SetBuildingRallyPoint(sb.Id, new Vec2(worldPos.X, worldPos.Y)))
                    {
                        _audio.PlayOrderMove();
                        _renderer.SpawnCommandPing(worldPos, new Color(1f, 0.86f, 0.34f));
                        _hud.ShowToast("Rally Point Set", new Color(0.54f, 0.88f, 1f));
                        return;
                    }
                }
            }

            // Right-clicking a friendly dojo sends the selected Peasant / T1 / T2 / 2-discipline Lieutenant directly to train!
            int directUid = _selectedUnitId >= 0 ? _selectedUnitId
                : (_selectedSquadId >= 0 ? (_world.GetSquad(_selectedSquadId)?.LieutenantUnitId ?? -1) : -1);
            if (directUid >= 0)
            {
                for (int i = 0; i < _world.Buildings.Count; i++)
                {
                    var b = _world.Buildings[i];
                    if (!b.IsAlive || b.Faction != FactionId.Player) continue;
                    if (new Rect2(b.TileOrigin.X * WorldMap.TileSize, b.TileOrigin.Y * WorldMap.TileSize,
                        b.WidthTiles * WorldMap.TileSize, b.HeightTiles * WorldMap.TileSize).HasPoint(worldPos))
                    {
                        if (_world.CanSendUnitToBuilding(directUid, b.Id, out UnitType res) && _world.SendUnitToBuilding(directUid, b.Id))
                        {
                            var u = _world.GetUnit(directUid)!;
                            _audio.PlayOrderMove();
                            _renderer.SpawnCommandPing(new Vector2(b.Center.X, b.Center.Y), new Color(1f, 0.86f, 0.34f));
                            _hud.ShowToast($"{u.Spec.Name} → {b.Spec.ShortName} ({GameCatalog.GetUnit(res).Name})", new Color(1f, 0.86f, 0.38f));
                            return;
                        }
                    }
                }
            }

            if (_selectedSquadId >= 0)
            {
                _world.IssueSquadOrder(_selectedSquadId, SquadOrderType.HuntArea, new Vec2(worldPos.X, worldPos.Y));
                _audio.PlayOrderAttack();
                _renderer.SpawnCommandPing(worldPos, new Color(1f, 0.72f, 0.25f));
                return;
            }
            if (_selectedUnitId >= 0)
            {
                var selU = _world.GetUnit(_selectedUnitId);
                var tile = _world.Map.WorldToTile(new Vec2(worldPos.X, worldPos.Y));
                TileKind tk = _world.Map.GetTile(tile.X, tile.Y);
                if (selU != null && selU.IsWorker && (tk == TileKind.Forest || tk == TileKind.OreVein))
                {
                    _world.AssignWorkersToResourceTile(FactionId.Player, tile);
                    _renderer.SpawnCommandPing(worldPos, new Color(0.55f, 0.94f, 0.48f));
                }
                else if (selU != null && _world.IssueUnitMove(_selectedUnitId, new Vec2(worldPos.X, worldPos.Y)))
                {
                    _audio.PlayOrderMove();
                    _renderer.SpawnCommandPing(worldPos, new Color(0.28f, 0.96f, 0.80f));
                }
                return;
            }
            _world.AssignWorkersToResourceTile(FactionId.Player, _world.Map.WorldToTile(new Vec2(worldPos.X, worldPos.Y)));
            _renderer.SpawnCommandPing(worldPos, new Color(0.55f, 0.94f, 0.48f));
        }

        private void SelectUnit(int id) { _selectedUnitId = id; _selectedBuildingId = -1; _selectedSquadId = -1; SyncSelectionToViews(); }
        private void SelectBuilding(int id) { _selectedUnitId = -1; _selectedBuildingId = id; _selectedSquadId = -1; SyncSelectionToViews(); }
        private void SelectSquad(int id) { _selectedUnitId = -1; _selectedBuildingId = -1; _selectedSquadId = id; SyncSelectionToViews(); }
        private void ClearSelection() { _selectedUnitId = -1; _selectedBuildingId = -1; _selectedSquadId = -1; SyncSelectionToViews(); }

        private void SyncSelectionToViews()
        {
            _renderer.SelectedUnitId = _selectedUnitId;
            _renderer.SelectedBuildingId = _selectedBuildingId;
            _renderer.SelectedSquadId = _selectedSquadId;
            _hud.UpdateSelection(_selectedUnitId, _selectedBuildingId, _selectedSquadId);
        }

        private void CancelPendingModes()
        {
            _placingBuilding = null; _pendingOrderSquadId = -1; _pendingOrderType = null;
            _pendingMoveUnitId = -1; _pendingMoveSquadId = -1; _pendingRallyBuildingId = -1; _pendingAssignSquadId = -1;
            _renderer.PlacingBuildingType = null; _renderer.PendingZoneOrder = null;
            _renderer.PendingMoveMode = false; _renderer.PendingRallyBuildingId = -1; _renderer.PendingAssignSquadId = -1;
            _hud.SetActivePlacingBuilding(null); _hud.SetModeBanner(null);
        }
    }
}
