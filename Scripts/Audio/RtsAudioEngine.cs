using System;
using System.Collections.Generic;
using System.Globalization;
using ForsakenLords.Core;
using Godot;

namespace ForsakenLords.Audio
{
    /// <summary>
    /// Orchestral SoundFont2 Music Director & Mastered 32-SFX Engine for Forsaken Lords v0.3.0.
    /// Loads 4 seamless orchestral OGG Vorbis themes (Title, Peacetime, Night, Battle) with
    /// dual-deck 2.0s crossfade, plus 32 mastered Foley+Orchestral WAV sound effects with
    /// cooldown throttling and natural pitch variation.
    /// WebAssembly bridges identical mastered assets directly to Web Audio API (window.__flWebAudio).
    /// </summary>
    public partial class RtsAudioEngine : Node
    {
        private static bool IsWeb => OperatingSystem.IsBrowser() || OS.HasFeature("web");
        private const int SampleRate = 22050;
        private const float CrossfadeSeconds = 2.0f;

        public bool SfxMuted { get; set; }
        public float MusicVolume
        {
            get => _musicVolume;
            set => _musicVolume = Math.Clamp(value, 0f, 1f);
        }
        public float SfxVolume
        {
            get => _sfxVolume;
            set => _sfxVolume = Math.Clamp(value, 0f, 1f);
        }
        public bool MusicMuted
        {
            get => _musicMuted;
            set
            {
                _musicMuted = value;
                if (IsWeb)
                {
                    if (_musicMuted)
                    {
                        _webMusicId = "";
                        _lastWebMusicGain = -1f;
                        JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.stopMusic();");
                    }
                    return;
                }
                if (_musicMuted)
                {
                    _musicDeckA?.Stop();
                    _musicDeckB?.Stop();
                }
            }
        }

        private bool _musicMuted;
        private float _musicVolume = 0.85f;
        private float _sfxVolume = 0.90f;
        private readonly Dictionary<string, AudioStreamWav> _clips = new();
        private readonly Dictionary<string, AudioStreamOggVorbis> _musicTracks = new();
        private readonly Dictionary<string, AudioStreamOggVorbis> _voiceClips = new();
        private readonly Dictionary<string, string> _lastVoicePick = new();
        private readonly Dictionary<string, float> _lastPlayedAt = new();
        private readonly HashSet<string> _distinctSfxPlayed = new();
        private readonly HashSet<string> _distinctMusicPlayed = new();
        private readonly List<AudioStreamPlayer> _pool = new();

        public int DistinctSfxPlayedCount => _distinctSfxPlayed.Count;
        public int DistinctMusicPlayedCount => _distinctMusicPlayed.Count;
        public int LoadedSfxCount => _clips.Count;
        public int LoadedMusicCount => _musicTracks.Count;
        public int LoadedVoiceCount => _voiceClips.Count;
        public string ActiveMusicId => _activeMusicId;
        private readonly Random _rng = new(109);

        private AudioStreamPlayer? _musicDeckA;
        private AudioStreamPlayer? _musicDeckB;
        private AudioStreamPlayer? _voicePlayer;
        private bool _activeIsA = true;
        private string _activeMusicId = "";
        private string _webMusicId = "";
        private float _lastWebMusicGain = -1f;
        private float _crossfade = 1.0f;
        private float _combatHeat;
        private bool _suspended;
        private float _clock;
        private float _lastVoiceTime = -10f;
        private float _lastOrderVoiceTime = -10f;
        private float _lastReadyVoiceTime = -10f;
        private float _lastHeraldAttackTime = -30f;
        private float _lastPopFullTime = -30f;

        private static readonly string[] MusicIds =
        {
            "music_title",
            "music_peacetime",
            "music_night",
            "music_battle"
        };

        private static readonly string[] SfxFiles =
        {
            "sfx_sword_hit_1", "sfx_sword_hit_2", "sfx_bow_shoot", "sfx_arrow_hit",
            "sfx_arcane_cast", "sfx_frost_cast", "sfx_tower_fire", "sfx_heal", "sfx_unit_die",
            "sfx_chop_wood", "sfx_mine_ore", "sfx_deposit", "sfx_build_place", "sfx_build_hammer",
            "sfx_build_complete", "sfx_building_destroy", "sfx_select_unit", "sfx_select_building",
            "sfx_order_move", "sfx_order_attack", "sfx_commander_directive", "sfx_train_complete",
            "sfx_promote", "sfx_upgrade_complete", "sfx_hero_ascend", "sfx_hero_levelup",
            "sfx_hero_skill", "sfx_hero_ult", "sfx_relic_pickup", "sfx_alert", "sfx_victory", "sfx_defeat"
        };

        private static readonly string[] VoiceIds =
        {
            "peasant_ready", "peasant_select_1", "peasant_select_2", "peasant_select_3",
            "peasant_order_timber", "peasant_order_ore", "peasant_order_build", "peasant_order_train",
            "peasant_move", "peasant_poked_1", "peasant_poked_2", "peasant_poked_3",
            "footman_ready", "footman_select_1", "footman_select_2", "footman_move_1", "footman_move_2",
            "footman_attack_1", "footman_attack_2", "footman_poked_1", "footman_poked_2",
            "archer_ready", "archer_select_1", "archer_select_2", "archer_move_1", "archer_move_2",
            "archer_attack_1", "archer_attack_2", "archer_poked_1", "archer_poked_2",
            "acolyte_ready", "acolyte_select_1", "acolyte_select_2", "acolyte_move", "acolyte_heal",
            "acolyte_attack", "acolyte_poked_1", "acolyte_poked_2",
            "warden_ready", "warden_select_1", "warden_select_2", "warden_move", "warden_attack", "warden_poked_1",
            "templar_ready", "templar_select_1", "templar_select_2", "templar_move", "templar_attack_1", "templar_attack_2", "templar_poked_1",
            "spellbow_ready", "spellbow_select_1", "spellbow_select_2", "spellbow_move", "spellbow_attack_1", "spellbow_attack_2", "spellbow_poked_1",
            "champion_ready", "champion_select_1", "champion_select_2", "champion_move", "champion_attack_1", "champion_attack_2", "champion_poked_1",
            "cavalry_ready", "cavalry_select_1", "cavalry_select_2", "cavalry_move", "cavalry_attack_1", "cavalry_attack_2", "cavalry_poked_1",
            "windstrider_ready", "windstrider_select_1", "windstrider_select_2", "windstrider_move", "windstrider_attack", "windstrider_poked_1",
            "ballista_ready", "ballista_select_1", "ballista_select_2", "ballista_move_1", "ballista_move_2",
            "ballista_attack_1", "ballista_attack_2", "ballista_poked_1", "ballista_poked_2",
            "dragon_ready", "dragon_select_1", "dragon_select_2", "dragon_move", "dragon_attack_1", "dragon_attack_2",
            "dragon_poked_1", "dragon_poked_2",
            "officer_ready_lt", "officer_ready_cmdr", "officer_select_1", "officer_select_2",
            "officer_order_hold", "officer_order_hunt", "officer_order_assault", "officer_poked_1",
            "hero_warlord_ready", "hero_warlord_select_1", "hero_warlord_select_2", "hero_warlord_skill", "hero_warlord_ult", "hero_warlord_poked_1",
            "hero_shadowstalker_ready", "hero_shadowstalker_select_1", "hero_shadowstalker_select_2", "hero_shadowstalker_skill", "hero_shadowstalker_ult", "hero_shadowstalker_poked_1",
            "hero_archmage_ready", "hero_archmage_select_1", "hero_archmage_select_2", "hero_archmage_skill", "hero_archmage_ult", "hero_archmage_poked_1",
            "dreadlord_spawn_1", "dreadlord_spawn_2",
            "herald_pop_full", "herald_under_attack", "herald_hero_ascended", "herald_upgrade_done", "herald_victory", "herald_defeat"
        };

        private static readonly Dictionary<string, string[]> VoicePoolMap = new()
        {
            ["peasant_select"] = new[] { "peasant_select_1", "peasant_select_2", "peasant_select_3" },
            ["peasant_poked"] = new[] { "peasant_poked_1", "peasant_poked_2", "peasant_poked_3" },
            ["footman_select"] = new[] { "footman_select_1", "footman_select_2" },
            ["footman_move"] = new[] { "footman_move_1", "footman_move_2" },
            ["footman_attack"] = new[] { "footman_attack_1", "footman_attack_2" },
            ["footman_poked"] = new[] { "footman_poked_1", "footman_poked_2" },
            ["archer_select"] = new[] { "archer_select_1", "archer_select_2" },
            ["archer_move"] = new[] { "archer_move_1", "archer_move_2" },
            ["archer_attack"] = new[] { "archer_attack_1", "archer_attack_2" },
            ["archer_poked"] = new[] { "archer_poked_1", "archer_poked_2" },
            ["acolyte_select"] = new[] { "acolyte_select_1", "acolyte_select_2" },
            ["acolyte_poked"] = new[] { "acolyte_poked_1", "acolyte_poked_2" },
            ["warden_select"] = new[] { "warden_select_1", "warden_select_2" },
            ["templar_select"] = new[] { "templar_select_1", "templar_select_2" },
            ["templar_attack"] = new[] { "templar_attack_1", "templar_attack_2" },
            ["spellbow_select"] = new[] { "spellbow_select_1", "spellbow_select_2" },
            ["spellbow_attack"] = new[] { "spellbow_attack_1", "spellbow_attack_2" },
            ["champion_select"] = new[] { "champion_select_1", "champion_select_2" },
            ["champion_attack"] = new[] { "champion_attack_1", "champion_attack_2" },
            ["cavalry_select"] = new[] { "cavalry_select_1", "cavalry_select_2" },
            ["cavalry_attack"] = new[] { "cavalry_attack_1", "cavalry_attack_2" },
            ["windstrider_select"] = new[] { "windstrider_select_1", "windstrider_select_2" },
            ["ballista_select"] = new[] { "ballista_select_1", "ballista_select_2" },
            ["ballista_move"] = new[] { "ballista_move_1", "ballista_move_2" },
            ["ballista_attack"] = new[] { "ballista_attack_1", "ballista_attack_2" },
            ["ballista_poked"] = new[] { "ballista_poked_1", "ballista_poked_2" },
            ["dragon_select"] = new[] { "dragon_select_1", "dragon_select_2" },
            ["dragon_attack"] = new[] { "dragon_attack_1", "dragon_attack_2" },
            ["dragon_poked"] = new[] { "dragon_poked_1", "dragon_poked_2" },
            ["officer_select"] = new[] { "officer_select_1", "officer_select_2" },
            ["hero_warlord_select"] = new[] { "hero_warlord_select_1", "hero_warlord_select_2" },
            ["hero_shadowstalker_select"] = new[] { "hero_shadowstalker_select_1", "hero_shadowstalker_select_2" },
            ["hero_archmage_select"] = new[] { "hero_archmage_select_1", "hero_archmage_select_2" },
            ["dreadlord_spawn"] = new[] { "dreadlord_spawn_1", "dreadlord_spawn_2" },
        };

        public override void _Ready()
        {
            if (!IsWeb)
            {
                for (int i = 0; i < 16; i++)
                {
                    var p = new AudioStreamPlayer { VolumeDb = -8f };
                    AddChild(p);
                    _pool.Add(p);
                }
                _musicDeckA = new AudioStreamPlayer { VolumeDb = -80f };
                _musicDeckB = new AudioStreamPlayer { VolumeDb = -80f };
                _voicePlayer = new AudioStreamPlayer { VolumeDb = -2f };
                AddChild(_musicDeckA);
                AddChild(_musicDeckB);
                AddChild(_voicePlayer);
            }

            // Iconic Wonky Wolf Games splash audio (unchanged)
            RegisterRawClip("wolf_howl", SynthWolfHowlPcm(1.28f));
            RegisterRawClip("nose_plop", SynthNosePlopPcm(1.15f));

            if (IsWeb)
            {
                // Fetch browser-native WAV SFX, MP3 music, and MP3 voice lines asynchronously from wwwroot/audio/
                string sfxJson = "[" + string.Join(",", Array.ConvertAll(SfxFiles, id => $"\"{id}\"")) + "]";
                string musicJson = "[" + string.Join(",", Array.ConvertAll(MusicIds, id => $"\"{id}\"")) + "]";
                string voiceJson = "[" + string.Join(",", Array.ConvertAll(VoiceIds, id => $"\"{id}\"")) + "]";
                JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.initAssets({sfxJson},{musicJson});window.__flWebAudio&&window.__flWebAudio.initVoices({voiceJson});");
                return;
            }

            // Load 32 mastered SFX (with graceful procedural fallback if missing)
            for (int i = 0; i < SfxFiles.Length; i++)
            {
                string id = SfxFiles[i];
                string path = $"res://Assets/Audio/Sfx/{id}.wav";
                if (ResourceLoader.Exists(path))
                {
                    var wav = GD.Load<AudioStreamWav>(path);
                    if (wav != null)
                    {
                        _clips[id] = wav;
                        continue;
                    }
                }
                RegisterClipFallback(id);
            }

            // Load 4 seamless orchestral themes
            for (int i = 0; i < MusicIds.Length; i++)
            {
                string id = MusicIds[i];
                string path = $"res://Assets/Audio/Music/{id}.ogg";
                if (ResourceLoader.Exists(path))
                {
                    var ogg = GD.Load<AudioStreamOggVorbis>(path);
                    if (ogg != null)
                    {
                        ogg.Loop = true;
                        _musicTracks[id] = ogg;
                    }
                }
            }

            // Load Warcraft-style character voice lines (single-channel OGG Vorbis)
            for (int i = 0; i < VoiceIds.Length; i++)
            {
                string id = VoiceIds[i];
                string path = $"res://Assets/Audio/Voices/{id}.ogg";
                if (ResourceLoader.Exists(path))
                {
                    var ogg = GD.Load<AudioStreamOggVorbis>(path);
                    if (ogg != null)
                    {
                        ogg.Loop = false;
                        _voiceClips[id] = ogg;
                    }
                }
            }
        }

        public override void _Process(double delta)
        {
            float dt = (float)delta;
            _clock += dt;
            if (_combatHeat > 0f) _combatHeat = Math.Max(0f, _combatHeat - dt / 12.0f);
            if (_crossfade < 1f) _crossfade = Math.Min(1f, _crossfade + dt / CrossfadeSeconds);
        }

        public float CombatHeat => _combatHeat;

        public void SetMuted(bool muted)
        {
            _suspended = muted;
            if (IsWeb)
            {
                if (muted) JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.suspend();");
                else
                {
                    _lastWebMusicGain = -1f;
                    JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.resume();");
                }
            }
            else
            {
                if (_musicDeckA != null) _musicDeckA.StreamPaused = muted;
                if (_musicDeckB != null) _musicDeckB.StreamPaused = muted;
            }
        }

        public void SetMusicState(bool inMatch, bool paused, bool splashPlaying, float nightFactor = 0f, float externalHeat = 0f)
        {
            if (_suspended) return;
            float heat = Math.Max(_combatHeat, externalHeat);
            string desiredId = !inMatch
                ? "music_title"
                : (heat > 0.25f ? "music_battle" : (nightFactor > 0.55f ? "music_night" : "music_peacetime"));

            if (IsWeb)
            {
                if (splashPlaying || _musicMuted)
                {
                    if (!string.IsNullOrEmpty(_webMusicId))
                    {
                        _webMusicId = "";
                        _lastWebMusicGain = -1f;
                        JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.stopMusic();");
                    }
                    return;
                }
                float gain = (paused ? 0.14f : (desiredId == "music_battle" ? 0.34f : 0.28f)) * _musicVolume;
                string gStr = Math.Max(0.0001f, gain).ToString("F3", CultureInfo.InvariantCulture);
                if (_webMusicId != desiredId)
                {
                    _webMusicId = desiredId;
                    _lastWebMusicGain = gain;
                    _distinctMusicPlayed.Add(desiredId);
                    JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.playMusic('{desiredId}',{gStr},1.0);");
                }
                else if (MathF.Abs(gain - _lastWebMusicGain) > 0.005f)
                {
                    _lastWebMusicGain = gain;
                    JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.setMusicState({gStr},1.0);");
                }
                return;
            }

            if (_musicDeckA == null || _musicDeckB == null) return;
            if (splashPlaying || _musicMuted)
            {
                if (_musicDeckA.Playing) _musicDeckA.Stop();
                if (_musicDeckB.Playing) _musicDeckB.Stop();
                _activeMusicId = "";
                return;
            }

            if (_activeMusicId != desiredId && _musicTracks.TryGetValue(desiredId, out var desiredStream))
            {
                _activeMusicId = desiredId;
                _activeIsA = !_activeIsA;
                _crossfade = 0f;
                var incoming = _activeIsA ? _musicDeckA : _musicDeckB;
                incoming.Stream = desiredStream;
                incoming.VolumeDb = -60f;
                incoming.Play();
                _distinctMusicPlayed.Add(desiredId);
            }

            float volDbOffset = _musicVolume <= 0.001f ? -80f : Mathf.LinearToDb(_musicVolume);
            float targetDb = (paused ? -18f : (desiredId == "music_battle" ? -8.5f : -10.5f)) + volDbOffset;
            var active = _activeIsA ? _musicDeckA : _musicDeckB;
            var fading = _activeIsA ? _musicDeckB : _musicDeckA;

            float inLin = MathF.Sin(_crossfade * MathF.PI * 0.5f);
            float outLin = MathF.Cos(_crossfade * MathF.PI * 0.5f);
            active.VolumeDb = (_musicVolume > 0.001f && inLin > 0.005f) ? targetDb + Mathf.LinearToDb(inLin) : -80f;
            if (fading.Playing)
            {
                if (_crossfade >= 0.99f || outLin <= 0.005f || _musicVolume <= 0.001f) fading.Stop();
                else fading.VolumeDb = targetDb + Mathf.LinearToDb(outLin);
            }
        }

        public void ConsumeSimEvents(List<SimEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                switch (ev.Kind)
                {
                    case SimEventKind.AttackMelee:
                        _combatHeat = Math.Min(1f, _combatHeat + 0.14f);
                        PlayThrottled((ev.Value > 0.5f) ? "sfx_sword_hit_1" : "sfx_sword_hit_2", -11f, 0.09f, 0.09f);
                        break;
                    case SimEventKind.AttackRanged:
                        _combatHeat = Math.Min(1f, _combatHeat + 0.10f);
                        if (ev.Text == "SIEGE") PlayThrottled("sfx_tower_fire", -7.5f, 0.22f, 0.06f);
                        else if (ev.Text == "SIEGE_HIT") PlayThrottled("sfx_building_destroy", -12f, 0.25f, 0.12f);
                        else PlayThrottled("sfx_bow_shoot", -12f, 0.12f, 0.10f);
                        break;
                    case SimEventKind.AttackMagic:
                        if (ev.Text == "HEAL") PlayThrottled("sfx_heal", -10f, 0.22f, 0.06f);
                        else if (ev.Text.StartsWith("FIRE", StringComparison.Ordinal))
                        {
                            _combatHeat = Math.Min(1f, _combatHeat + 0.18f);
                            PlayThrottled("sfx_hero_ult", -9.5f, 0.28f, 0.08f);
                        }
                        else
                        {
                            _combatHeat = Math.Min(1f, _combatHeat + 0.12f);
                            PlayThrottled(ev.Value > 0.5f ? "sfx_frost_cast" : "sfx_arcane_cast", -10f, 0.14f, 0.08f);
                        }
                        break;
                    case SimEventKind.Damage:
                        _combatHeat = Math.Min(1f, _combatHeat + 0.08f);
                        break;
                    case SimEventKind.TowerFired:
                        _combatHeat = Math.Min(1f, _combatHeat + 0.12f);
                        PlayThrottled("sfx_tower_fire", -10f, 0.18f, 0.08f);
                        break;
                    case SimEventKind.GatherChop:
                        PlayThrottled("sfx_chop_wood", -14f, 0.22f, 0.10f);
                        break;
                    case SimEventKind.GatherMine:
                        PlayThrottled("sfx_mine_ore", -14f, 0.22f, 0.10f);
                        break;
                    case SimEventKind.ResourceDeposit:
                        if (ev.Faction == FactionId.Player) PlayThrottled("sfx_deposit", -15f, 0.35f, 0.06f);
                        break;
                    case SimEventKind.BuildHammer:
                        PlayThrottled("sfx_build_hammer", -14f, 0.24f, 0.10f);
                        break;
                    case SimEventKind.BuildingComplete:
                        Play("sfx_build_complete", -6f);
                        break;
                    case SimEventKind.BuildingDestroyed:
                        _combatHeat = Math.Min(1f, _combatHeat + 0.40f);
                        Play("sfx_building_destroy", -4f, Jitter(0.06f));
                        break;
                    case SimEventKind.Heal:
                        PlayThrottled("sfx_heal", -11f, 0.22f, 0.05f);
                        break;
                    case SimEventKind.UnitTrained:
                    case SimEventKind.UnitEvolved:
                        PlayThrottled("sfx_train_complete", -7f, 0.18f, 0.04f);
                        if (ev.Faction == FactionId.Player && _clock - _lastReadyVoiceTime > 2.4f)
                        {
                            _lastReadyVoiceTime = _clock;
                            string readyVoice = ev.Text.Contains("Emberwyrm") ? "dragon_ready"
                                : ev.Text.Contains("Ballista") ? "ballista_ready"
                                : ev.Text.Contains("Peasant") ? "peasant_ready"
                                : ev.Text.Contains("Shieldguard") ? "footman_ready"
                                : ev.Text.Contains("Longbow") ? "archer_ready"
                                : ev.Text.Contains("Sunpriest") ? "acolyte_ready"
                                : ev.Text.Contains("Bladewarden") ? "warden_ready"
                                : ev.Text.Contains("Dawnblade") ? "templar_ready"
                                : ev.Text.Contains("Starweaver") ? "spellbow_ready"
                                : ev.Text.Contains("Archon") ? "champion_ready"
                                : ev.Text.Contains("Sunlance") || ev.Text.Contains("Dawnstrider") ? "cavalry_ready"
                                : ev.Text.Contains("Windstrider") ? "windstrider_ready"
                                : "";
                            if (!string.IsNullOrEmpty(readyVoice)) PlayVoiceId(readyVoice, -1.5f);
                        }
                        break;
                    case SimEventKind.Promoted:
                        Play("sfx_promote", -5f);
                        if (ev.Faction == FactionId.Player)
                            PlayVoiceId(ev.Text.Contains("Commander") || ev.Text.Contains("Cmdr") ? "officer_ready_cmdr" : "officer_ready_lt", -1f);
                        break;
                    case SimEventKind.UpgradeComplete:
                        Play("sfx_upgrade_complete", -5f);
                        if (ev.Faction == FactionId.Player) PlayHeraldVoice("upgrade_done");
                        break;
                    case SimEventKind.HeroAscended:
                        Play("sfx_hero_ascend", -4f);
                        if (ev.Faction == FactionId.Enemy && ev.Text.Contains("DREADLORD")) PlayDreadlordTaunt();
                        else if (ev.Faction == FactionId.Player) PlayHeraldVoice("hero_ascended");
                        break;
                    case SimEventKind.HeroAbilityCast:
                        _combatHeat = Math.Min(1f, _combatHeat + 0.35f);
                        Play(ev.Text.Contains("ULT") ? "sfx_hero_ult" : "sfx_hero_skill", ev.Text.Contains("ULT") ? -3f : -6f);
                        if (ev.Faction == FactionId.Player && _clock - _lastVoiceTime > 1.2f)
                        {
                            if (ev.Text.Contains("AVATAR")) PlayVoiceId("hero_warlord_ult", 0f);
                            else if (ev.Text.Contains("CLEAVE")) PlayVoiceId("hero_warlord_skill", -0.5f);
                            else if (ev.Text.Contains("BARRAGE")) PlayVoiceId("hero_shadowstalker_ult", 0f);
                            else if (ev.Text.Contains("VOLLEY")) PlayVoiceId("hero_shadowstalker_skill", -0.5f);
                            else if (ev.Text.Contains("STARFALL")) PlayVoiceId("hero_archmage_ult", 0f);
                            else if (ev.Text.Contains("NOVA")) PlayVoiceId("hero_archmage_skill", -0.5f);
                        }
                        break;
                    case SimEventKind.HeroLevelUp:
                        Play("sfx_hero_levelup", -4f);
                        break;
                    case SimEventKind.RelicCollected:
                        Play("sfx_relic_pickup", -4f);
                        break;
                    case SimEventKind.SquadOrder:
                        PlayThrottled("sfx_order_move", -8f, 0.15f, 0.05f);
                        break;
                    case SimEventKind.CommanderOrder:
                        Play("sfx_commander_directive", -6f);
                        if (ev.Faction == FactionId.Player)
                            PlayVoiceId(ev.Text.Contains("Assault") ? "officer_order_assault" : "officer_order_hunt", -1f);
                        break;
                    case SimEventKind.UnderAttack:
                        _combatHeat = Math.Min(1f, _combatHeat + 0.45f);
                        PlayThrottled("sfx_alert", -5f, 2.2f, 0.0f);
                        if (_clock - _lastHeraldAttackTime > 14f)
                        {
                            _lastHeraldAttackTime = _clock;
                            PlayHeraldVoice("under_attack");
                        }
                        break;
                    case SimEventKind.UnitDied:
                        _combatHeat = Math.Min(1f, _combatHeat + 0.16f);
                        PlayThrottled("sfx_unit_die", -10f, 0.16f, 0.10f);
                        break;
                    case SimEventKind.MatchEnded:
                        Play(ev.Faction == FactionId.Player ? "sfx_victory" : "sfx_defeat", -4f);
                        PlayHeraldVoice(ev.Faction == FactionId.Player ? "victory" : "defeat");
                        break;
                }
            }
        }

        public void PlaySelectUnit() => PlayThrottled("sfx_select_unit", -10f, 0.06f, 0.04f);
        public void PlaySelectBuilding() => PlayThrottled("sfx_select_building", -10f, 0.06f, 0.03f);
        public void PlayOrderMove() => PlayThrottled("sfx_order_move", -8f, 0.12f, 0.04f);
        public void PlayOrderAttack() => PlayThrottled("sfx_order_attack", -7f, 0.14f, 0.04f);
        public void PlayOrderHorn() => PlayOrderMove();
        public void PlayBuildPlace() => Play("sfx_build_place", -8f);
        public void PlayBuildClick() => PlayBuildPlace();
        public void PlayUiClick() => PlayThrottled("sfx_select_unit", -14f, 0.05f, 0.03f);
        public void PlayHowl() => Play("wolf_howl", -8f);
        public void PlayNosePlop() => Play("nose_plop", -8f);

        // ---- WARCRAFT-STYLE CHARACTER & HERALD VOICE ENGINE ----

        public static string ResolveVoiceArchetype(UnitEntity u)
        {
            if (u.IsHero)
            {
                return u.HeroLineage switch
                {
                    HeroLineage.Warlord => "hero_warlord",
                    HeroLineage.Shadowstalker => "hero_shadowstalker",
                    HeroLineage.Archmage => "hero_archmage",
                    _ => "officer"
                };
            }
            if (u.IsLieutenant) return "officer";
            return u.Type switch
            {
                UnitType.Peasant => "peasant",
                UnitType.Footman => "footman",
                UnitType.Archer => "archer",
                UnitType.Acolyte => "acolyte",
                UnitType.Warden => "warden",
                UnitType.Templar => "templar",
                UnitType.Spellbow => "spellbow",
                UnitType.Champion => "champion",
                UnitType.KnightRider => "cavalry",
                UnitType.PaladinRider => "cavalry",
                UnitType.HorseArcher => "windstrider",
                UnitType.Ballista => "ballista",
                UnitType.Dragon => "dragon",
                _ => "footman"
            };
        }

        public void PlayUnitSelectVoice(UnitEntity u, bool isPoked)
        {
            if (_clock - _lastVoiceTime < 0.25f) return;
            string arch = ResolveVoiceArchetype(u);
            string id = PickVoice(isPoked ? $"{arch}_poked" : $"{arch}_select", $"{arch}_select_1");
            PlayVoiceId(id, isPoked ? -0.5f : -1.5f);
        }

        public void PlayUnitOrderVoice(UnitEntity u, string action)
        {
            if (_clock - _lastOrderVoiceTime < 0.65f) return;
            _lastOrderVoiceTime = _clock;
            string arch = ResolveVoiceArchetype(u);
            string key = action switch
            {
                "timber" when arch == "peasant" => "peasant_order_timber",
                "ore" when arch == "peasant" => "peasant_order_ore",
                "build" when arch == "peasant" => "peasant_order_build",
                "train" when arch == "peasant" => "peasant_order_train",
                "heal" when arch == "acolyte" => "acolyte_heal",
                "hold" when arch == "officer" => "officer_order_hold",
                "hunt" when arch == "officer" => "officer_order_hunt",
                "assault" when arch == "officer" => "officer_order_assault",
                "attack" => $"{arch}_attack",
                _ => $"{arch}_move"
            };
            string fallback = $"{arch}_select_1";
            PlayVoiceId(PickVoice(key, fallback), -1.2f);
        }

        public void PlayHeraldVoice(string lineId)
        {
            if (lineId == "pop_full")
            {
                if (_clock - _lastPopFullTime < 6.0f) return;
                _lastPopFullTime = _clock;
            }
            PlayVoiceId($"herald_{lineId}", -0.5f);
        }

        public void PlayDreadlordTaunt() => PlayVoiceId(PickVoice("dreadlord_spawn", "dreadlord_spawn_1"), 0f);

        private string PickVoice(string key, string fallback)
        {
            if (VoicePoolMap.TryGetValue(key, out var pool) && pool.Length > 0)
            {
                string pick = pool[_rng.Next(pool.Length)];
                if (pool.Length > 1 && _lastVoicePick.TryGetValue(key, out var prev) && prev == pick)
                    pick = pool[(Array.IndexOf(pool, pick) + 1) % pool.Length];
                _lastVoicePick[key] = pick;
                return pick;
            }
            if (IsWeb || _voiceClips.ContainsKey(key)) return key;
            return fallback;
        }

        private void PlayVoiceId(string id, float volumeDb)
        {
            if (SfxMuted || _suspended || _sfxVolume <= 0.001f || string.IsNullOrEmpty(id)) return;
            _lastVoiceTime = _clock;
            if (IsWeb)
            {
                float gain = Math.Clamp(MathF.Pow(10f, volumeDb / 20f) * _sfxVolume, 0.05f, 1.35f);
                string g = gain.ToString("F3", CultureInfo.InvariantCulture);
                JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.playVoice('{id}',{g});");
                return;
            }
            if (_voicePlayer == null || !_voiceClips.TryGetValue(id, out var clip)) return;
            _voicePlayer.Stop();
            _voicePlayer.Stream = clip;
            _voicePlayer.VolumeDb = volumeDb + Mathf.LinearToDb(_sfxVolume);
            _voicePlayer.Play();
        }

        private float Jitter(float amt) => amt <= 0.001f ? 1f : 1f + ((float)_rng.NextDouble() * 2f - 1f) * amt;

        private void PlayThrottled(string id, float volumeDb, float minInterval, float pitchJitter)
        {
            if (_lastPlayedAt.TryGetValue(id, out float prev) && _clock - prev < minInterval) return;
            _lastPlayedAt[id] = _clock;
            Play(id, volumeDb, Jitter(pitchJitter));
        }

        private void RegisterRawClip(string id, short[] pcm)
        {
            if (IsWeb) { RegisterWebPcm(id, pcm); return; }
            _clips[id] = CreateWavFromPcm(pcm, loop: false);
        }

        private void RegisterClipFallback(string id)
        {
            short[] pcm = MakeTonePcm(220f, 330f, 0.16f, 0.20f, saw: false);
            RegisterRawClip(id, pcm);
        }

        private static void RegisterWebPcm(string id, short[] pcm)
        {
            byte[] bytes = new byte[pcm.Length * 2];
            Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
            string b64 = Convert.ToBase64String(bytes);
            JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.register('{id}','{b64}',{SampleRate},1);");
        }

        private void Play(string id, float volumeDb, float pitchScale = 1.0f)
        {
            if (SfxMuted || _suspended || _sfxVolume <= 0.001f) return;
            _distinctSfxPlayed.Add(id);
            if (IsWeb)
            {
                float gain = Math.Clamp(MathF.Pow(10f, volumeDb / 20f) * _sfxVolume, 0.005f, 1.35f);
                string g = gain.ToString("F3", CultureInfo.InvariantCulture);
                string p = Math.Clamp(pitchScale, 0.5f, 2.2f).ToString("F3", CultureInfo.InvariantCulture);
                JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.playSfx('{id}',{g},{p});");
                return;
            }
            if (!_clips.TryGetValue(id, out var wav)) return;
            float scaledDb = volumeDb + Mathf.LinearToDb(_sfxVolume);
            for (int i = 0; i < _pool.Count; i++)
            {
                if (!_pool[i].Playing)
                {
                    _pool[i].Stream = wav;
                    _pool[i].VolumeDb = scaledDb;
                    _pool[i].PitchScale = pitchScale;
                    _pool[i].Play();
                    return;
                }
            }
        }

        private static AudioStreamWav CreateWavFromPcm(short[] pcm, bool loop)
        {
            byte[] bytes = new byte[pcm.Length * 2];
            Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
            var wav = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = SampleRate, Stereo = false, Data = bytes };
            if (loop) { wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward; wav.LoopBegin = 0; wav.LoopEnd = pcm.Length; }
            return wav;
        }

        private static short[] MakeTonePcm(float f0, float f1, float duration, float amp, bool saw)
        {
            int samples = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[samples]; double phase = 0.0;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float env = MathF.Sin(t * MathF.PI) * (1f - t * 0.25f);
                phase += (2.0 * Math.PI * (f0 + (f1 - f0) * t)) / SampleRate;
                double w = saw ? (2.0 * ((phase / (2.0 * Math.PI)) % 1.0) - 1.0) : Math.Sin(phase);
                pcm[i] = (short)Math.Clamp(w * env * amp * 32767.0, -32767, 32767);
            }
            return pcm;
        }

        // Exact Wonky Wolf Games studio splash signature audio
        private static short[] SynthWolfHowlPcm(float duration)
        {
            int count = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[count]; double p0 = 0, p1 = 0, p2 = 0;
            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate, u = (float)i / count;
                float rise = MathF.Min(1f, u / 0.24f), fall = MathF.Max(0f, (u - 0.66f) / 0.34f);
                float baseF = 220f + 410f * (1f - MathF.Pow(1f - rise, 2.3f)) - 240f * fall * fall;
                float f = MathF.Max(150f, baseF + MathF.Sin(sec * 32f) * (15f + 13f * rise) * (1f - 0.35f * fall));
                p0 += 2.0 * Math.PI * f / SampleRate; p1 += 2.0 * Math.PI * f * 2.0 / SampleRate; p2 += 2.0 * Math.PI * f * 3.0 / SampleRate;
                float sig = MathF.Sin((float)p0) + MathF.Sin((float)p1) * 0.34f + MathF.Sin((float)p2) * 0.14f;
                float env = MathF.Min(1f, sec / 0.085f) * MathF.Pow(MathF.Max(0f, 1f - fall), 1.3f);
                pcm[i] = (short)(Math.Clamp(MathF.Tanh(sig * 1.15f) * env * 0.56f, -1f, 1f) * short.MaxValue);
            }
            return pcm;
        }

        private static short[] SynthNosePlopPcm(float duration)
        {
            int count = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[count]; double p0 = 0, p1 = 0, p2 = 0, p3 = 0;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate; float pop = 0, slide = 0, boing1 = 0, plop2 = 0;
                if (t < 0.09f) { p0 += 2.0 * Math.PI * (260f + t / 0.09f * 640f) / SampleRate; pop = MathF.Sin((float)p0) * MathF.Exp(-t * 26f) * 0.72f; }
                if (t >= 0.05f && t < 0.56f) { float st = t - 0.05f; p1 += 2.0 * Math.PI * (610f * MathF.Exp(-st * 3.2f) + 165f) / SampleRate; slide = MathF.Sin((float)p1) * MathF.Exp(-st * 4.2f) * 0.40f; }
                if (t >= 0.56f && t < 0.92f) { float bt = t - 0.56f; p2 += 2.0 * Math.PI * (210f + 160f * MathF.Exp(-bt * 14f) + MathF.Sin(bt * 68f) * 28f) / SampleRate; boing1 = MathF.Sin((float)p2) * MathF.Exp(-bt * 9.5f) * 0.66f; }
                if (t >= 0.92f) { float pt = t - 0.92f; p3 += 2.0 * Math.PI * (155f + 90f * MathF.Exp(-pt * 18f)) / SampleRate; plop2 = MathF.Sin((float)p3) * MathF.Exp(-pt * 14f) * 0.58f; }
                pcm[i] = (short)(Math.Clamp(MathF.Tanh((pop + slide + boing1 + plop2) * 1.15f) * 0.72f, -1f, 1f) * short.MaxValue);
            }
            return pcm;
        }
    }
}
