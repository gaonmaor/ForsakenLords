using System;
using System.Collections.Generic;
using System.Globalization;
using ForsakenLords.Core;
using Godot;

namespace ForsakenLords.Audio
{
    /// <summary>
    /// Orchestral SoundFont2 Music Director, Ambient Soundscapes & 78-SFX / 456-Voice Engine for Forsaken Lords.
    /// Loads 22 seamless orchestral/sci-fi OGG Vorbis themes, 5 seamless ambient biome loops, 78 mastered SFX (76 WAV + 2 procedural),
    /// and 456 voiced unit/hero/cutscene lines with dual-deck crossfade, spatial attenuation, and music ducking.
    /// WebAssembly bridges identical mastered assets directly to Web Audio API (window.__flWebAudio).
    /// </summary>
    public partial class RtsAudioEngine : Node
    {
        private static bool IsWeb => OperatingSystem.IsBrowser() || OS.HasFeature("web");
        private const int SampleRate = 22050;
        private const float CrossfadeSeconds = 2.0f;

        private bool _sfxMuted;
        public bool SfxMuted
        {
            get => _sfxMuted;
            set
            {
                _sfxMuted = value;
                if (value) StopVoice();
            }
        }
        public float MusicVolume
        {
            get => _musicVolume;
            set => _musicVolume = Math.Clamp(value, 0f, 1f);
        }
        public float SfxVolume
        {
            get => _sfxVolume;
            set { _sfxVolume = Math.Clamp(value, 0f, 1f); SyncLiveVoiceGain(); }
        }
        public float AmbienceVolume
        {
            get => _ambienceVolume;
            set => _ambienceVolume = Math.Clamp(value, 0f, 1f);
        }
        public float VoiceVolume
        {
            get => _voiceVolume;
            set { _voiceVolume = Math.Clamp(value, 0f, 1f); SyncLiveVoiceGain(); }
        }

        private float _lastVoiceVolDb;
        private void SyncLiveVoiceGain()
        {
            float eff = Math.Clamp(_sfxVolume * _voiceVolume, 0f, 1.5f);
            if (_sfxMuted || eff <= 0.001f)
            {
                StopVoice();
                return;
            }
            if (IsWeb)
            {
                float g = Math.Clamp(MathF.Pow(10f, _lastVoiceVolDb / 20f) * eff, 0.001f, 1.35f);
                if (_webAudioObj != null) _webAudioObj.Call("setVoiceGain", g);
                else
                {
                    string gs = g.ToString("F3", CultureInfo.InvariantCulture);
                    JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.setVoiceGain&&window.__flWebAudio.setVoiceGain({gs});");
                }
                return;
            }
            float db = _lastVoiceVolDb + Mathf.LinearToDb(eff);
            if (_voicePlayer != null && _voicePlayer.Playing) _voicePlayer.VolumeDb = db;
            if (_narrationPlayer != null && _narrationPlayer.Playing) _narrationPlayer.VolumeDb = db;
        }

        public bool IsWebVoiceLoading()
        {
            if (!IsWeb) return false;
            try
            {
                var r = _webAudioObj != null ? _webAudioObj.Call("isVoiceLoading") : JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.isVoiceLoading?window.__flWebAudio.isVoiceLoading():false;");
                return r.VariantType == Variant.Type.Bool && r.AsBool();
            }
            catch { return false; }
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
                    _activeMusicId = "";
                    _musicDeckA?.Stop();
                    _musicDeckB?.Stop();
                }
            }
        }

        private bool _musicMuted;
        private JavaScriptObject? _webAudioObj;
        private static HashSet<string>? _voiceIdSet;
        private float _musicVolume = 0.85f;
        private float _sfxVolume = 0.90f;
        private float _ambienceVolume = 0.70f;
        private float _voiceVolume = 0.95f;
        private readonly Dictionary<string, AudioStreamWav> _clips = new();
        private readonly Dictionary<string, AudioStreamOggVorbis> _musicTracks = new();
        private readonly Dictionary<string, AudioStreamOggVorbis> _ambienceTracks = new();
        private readonly Dictionary<string, AudioStreamOggVorbis> _voiceClips = new();
        private readonly Dictionary<string, int> _voiceCycleIndex = new();
        private readonly Dictionary<string, float> _lastPlayedAt = new();
        private readonly HashSet<string> _distinctSfxPlayed = new();
        private readonly HashSet<string> _distinctMusicPlayed = new();
        private readonly List<AudioStreamPlayer> _pool = new();

        public int DistinctSfxPlayedCount => _distinctSfxPlayed.Count;
        public int DistinctMusicPlayedCount => _distinctMusicPlayed.Count;
        public int LoadedSfxCount => _clips.Count;
        public int LoadedMusicCount => _musicTracks.Count;
        public int LoadedAmbienceCount => _ambienceTracks.Count;
        public int LoadedVoiceCount => _voiceClips.Count;
        public string ActiveMusicId => _activeMusicId;
        public FactionId LocalFaction { get; set; } = FactionId.Player;
        private readonly Random _rng = new(109);

        private AudioStreamPlayer? _musicDeckA;
        private AudioStreamPlayer? _musicDeckB;
        private AudioStreamPlayer? _ambiencePlayer;
        private AudioStreamPlayer? _ambiencePlayerB;
        private bool _ambActiveIsA = true;
        private float _ambCrossfade = 1f;
        private const float AmbCrossfadeSeconds = 1.6f;
        private AudioStreamPlayer? _voicePlayer;
        private AudioStreamPlayer? _narrationPlayer;
        private string _activeAmbienceId = "";
        private bool _activeIsA = true;
        private string _activeMusicId = "";
        private string _webMusicId = "";
        private bool _xenoMode;
        /// <summary>True strictly when the LOCAL player's faction is Xeno Hive (decoupled from enemy Xeno music!).</summary>
        public bool LocalRaceIsXeno
        {
            get => _xenoMode;
            set => _xenoMode = value;
        }
        private float _lastWebMusicGain = -1f;
        private float _lastWebAmbGain = -1f;
        private float _crossfade = 1.0f;
        private float _combatHeat;
        private bool _suspended;
        private float _clock;
        private float _lastVoiceTime = -10f;
        private float _webVoiceDuckTimer;
        private float _webVoiceStartGrace;
        private float _webVoicePollTimer;
        private bool _webVoicePlaying;
        private float _lastOrderVoiceTime = -10f;
        private float _lastReadyVoiceTime = -10f;
        private float _lastHeraldAttackTime = -30f;
        private float _lastBossSlainVoiceTime = -10f;
        private int _activeVoicePriority;
        private float _activeVoiceUntilClock;
        private readonly float[] _lastAlertVoiceAt = { -30f, -30f, -30f, -30f, -30f, -30f };
        private float _lastPopFullTime = -30f;
        private float _lastDreadlordVoiceTime = -30f;
        private float _musicTrackAge;
        private int _musicVariantIndex;
        private float _musicDuckCurrent = 1.0f;

        private static readonly string[] AmbienceIds =
        {
            "amb_day_forest",
            "amb_night_crickets",
            "amb_rain_storm",
            "amb_caldera_hive",
            "amb_volcano_magma"
        };

        private static readonly string[] MusicIds =
        {
            "music_title",
            "music_peacetime",
            "music_night",
            "music_battle",
            "music_xeno",
            "music_crown_march",
            "music_crown_siege",
            "music_xeno_ambient",
            "music_xeno_swarm",
            "music_boss_finale",
            "music_cutscene_drama",
            "music_victory_fanfare",
            "music_defeat_elegy",
            "music_xeno_night",
            "music_crown_citadel",
            "music_xeno_abyss",
            "music_caldera_war",
            "music_xeno_brood_march",
            "music_crown_citadel_hymn",
            "music_xeno_eclipse_terror",
            "music_crown_dawn",
            "music_xeno_citadel"
        };

        private static readonly string[] SfxFiles =
        {
            "sfx_sword_hit_1", "sfx_sword_hit_2", "sfx_bow_shoot", "sfx_arrow_hit",
            "sfx_arcane_cast", "sfx_frost_cast", "sfx_tower_fire", "sfx_heal", "sfx_unit_die",
            "sfx_chop_wood", "sfx_mine_ore", "sfx_deposit", "sfx_build_place", "sfx_build_hammer",
            "sfx_build_complete", "sfx_building_destroy", "sfx_select_unit", "sfx_select_building",
            "sfx_order_move", "sfx_order_attack", "sfx_commander_directive", "sfx_train_complete",
            "sfx_promote", "sfx_upgrade_complete", "sfx_hero_ascend", "sfx_hero_levelup",
            "sfx_hero_skill", "sfx_hero_ult", "sfx_relic_pickup", "sfx_alert", "sfx_victory", "sfx_defeat",
            "sfx_dragon_roar", "sfx_dragon_fire", "sfx_dragon_wing",
            "sfx_ballista_fire", "sfx_ballista_impact", "sfx_cavalry_charge",
            "sfx_mage_fireball", "sfx_mage_shield", "sfx_commander_horn", "sfx_champion_slam",
            "sfx_trebuchet_fire", "sfx_lightning_bolt",
            "sfx_xeno_chitter", "sfx_xeno_screech", "sfx_xeno_acid_spit", "sfx_xeno_morph",
            "sfx_xeno_hive_thrum", "sfx_xeno_bleed", "sfx_hivemind_pulse", "sfx_cerebrate_call",
            "sfx_bile_explode", "sfx_lurker_burrow", "sfx_hivemind_need_brood",
            "sfx_hivemind_under_attack", "sfx_hivemind_evo_done", "sfx_hivemind_victory",
            "sfx_tactical_ping", "sfx_boss_telegraph_warn", "sfx_consumable_use", "sfx_veteran_rankup",
            "sfx_militia_bell", "sfx_relay_capture", "sfx_merc_hire", "sfx_creep_node",
            "sfx_war_blessing", "sfx_resource_depleted", "sfx_thunder",
            "sfx_xeno_ravager_roar", "sfx_xeno_spitter_hiss", "sfx_xeno_bomber_bubble", "sfx_xeno_wing_buzz",
            "sfx_stinger_hero_fallen", "sfx_stinger_boss_slain",
            "sfx_wonky_wolf_howl"
        };

        // 456 mastered Gemini TTS clips present on disk (0 missing-file 404s on Desktop or WebAssembly)
        private static readonly string[] VoiceIds =
        {
            "acolyte_attack", "acolyte_attack_2", "acolyte_cast_sunfire", "acolyte_cast_ward",
            "acolyte_heal", "acolyte_heal_2", "acolyte_mount", "acolyte_move", "acolyte_move_2",
            "acolyte_poked_1", "acolyte_poked_2", "acolyte_poked_3", "acolyte_ready",
            "acolyte_select_1", "acolyte_select_2", "acolyte_select_3",
            "arbalest_attack", "arbalest_move", "arbalest_ready", "arbalest_select_1",
            "archer_attack_1", "archer_attack_2", "archer_attack_3", "archer_mount",
            "archer_move_1", "archer_move_2", "archer_move_3",
            "archer_poked_1", "archer_poked_2", "archer_poked_3", "archer_ready",
            "archer_select_1", "archer_select_2", "archer_select_3",
            "ballista_attack_1", "ballista_attack_2", "ballista_move_1", "ballista_move_2",
            "ballista_poked_1", "ballista_poked_2", "ballista_poked_3", "ballista_ready",
            "ballista_select_1", "ballista_select_2", "ballista_select_3", "ballista_siege",
            "cavalry_attack_1", "cavalry_attack_2", "cavalry_attack_3", "cavalry_move", "cavalry_move_2",
            "cavalry_poked_1", "cavalry_poked_2", "cavalry_ready",
            "cavalry_select_1", "cavalry_select_2", "cavalry_select_3",
            "cerebrate_attack", "cerebrate_cast_nova", "cerebrate_cast_swarm", "cerebrate_move",
            "cerebrate_poked_1", "cerebrate_poked_2", "cerebrate_ready",
            "cerebrate_select_1", "cerebrate_select_2",
            "champion_attack_1", "champion_attack_2", "champion_attack_3",
            "champion_cast_slam", "champion_cast_storm", "champion_move", "champion_move_2",
            "champion_poked_1", "champion_poked_2", "champion_poked_3", "champion_ready",
            "champion_select_1", "champion_select_2", "champion_select_3",
            "cine_aldric_m1_intro", "cine_aldric_m2_hold", "cine_aldric_m6_wings", "cine_aldric_m7_finale",
            "cine_aldric_m1_basics", "cine_kraxthul_x1_hatch",
            "sapper_select_0", "sapper_select_1", "sapper_select_2",
            "sapper_move_0", "sapper_move_1", "sapper_move_2",
            "sapper_attack_0", "sapper_attack_1", "sapper_attack_2",
            "sapper_poked_0", "sapper_poked_1", "sapper_poked_2",
            "cine_bram_m5_charge", "cine_bram_m5_siege", "cine_bram_x5_banter",
            "cine_vexara_m6_banter", "cine_vexara_m7_banter",
            "cine_kael_m1_taunt", "cine_kael_m4_twist", "cine_kael_m7_corrupted",
            "cine_kraxthul_x1_awake", "cine_kraxthul_x3_relics", "cine_kraxthul_x5_dominion",
            "cine_kraxthul_x6_relays", "cine_lyra_x6_counter", "cine_vexara_x7_eclipse", "cine_aldric_x7_laststand",
            "hero_camp_aldric_select", "hero_camp_aldric_move", "hero_camp_aldric_attack", "hero_camp_aldric_poked",
            "hero_camp_lyra_select", "hero_camp_lyra_move", "hero_camp_lyra_attack", "hero_camp_lyra_poked",
            "hero_camp_bram_select", "hero_camp_bram_move", "hero_camp_bram_attack", "hero_camp_bram_poked",
            "hero_camp_kael_select", "hero_camp_kael_move", "hero_camp_kael_attack", "hero_camp_kael_poked",
            "hero_camp_kraxthul_select", "hero_camp_kraxthul_move", "hero_camp_kraxthul_attack", "hero_camp_kraxthul_poked",
            "hero_camp_vexara_select", "hero_camp_vexara_move", "hero_camp_vexara_attack", "hero_camp_vexara_poked",
            "cine_kael_m2_taunt", "cine_kraxthul_m3_root", "cine_aldric_m6_reinforce", "cine_aldric_x1_blight",
            "cine_kael_x2_ally", "cine_lyra_x3_stop", "cine_vexara_x4_drop", "cine_aldric_x5_dragons",
            "catapult_ready_1", "catapult_select_1", "catapult_move_1", "catapult_attack_1",
            "broodqueen_select_1", "broodqueen_attack_1", "broodqueen_poked_1", "broodqueen_move", "broodqueen_ready",
            "leviathan_select_1", "leviathan_attack_1", "leviathan_poked_1", "leviathan_move", "leviathan_ready",
            "ironbreaker_select_2", "ironbreaker_attack_2",
            "arbalest_select_2", "arbalest_attack_2",
            "pyromancer_select_2", "pyromancer_attack_2",
            "griffin_select_2", "griffin_attack_2",
            "catapult_select_2", "catapult_attack_2",
            "catapult_poked_1", "catapult_poked_2",
            "ironbreaker_poked_1", "ironbreaker_poked_2",
            "arbalest_poked_1", "arbalest_poked_2",
            "pyromancer_poked_1", "pyromancer_poked_2",
            "griffin_poked_1", "griffin_poked_2",
            "cine_lyra_m3_contact", "cine_lyra_m4_seal",
            "cine_vexara_x2_ambush", "cine_vexara_x4_towers",
            "dragon_attack_1", "dragon_attack_2", "dragon_attack_3", "dragon_move", "dragon_move_2",
            "dragon_poked_1", "dragon_poked_2", "dragon_poked_3", "dragon_ready",
            "dragon_select_1", "dragon_select_2", "dragon_select_3", "dragon_siege",
            "dreadlord_spawn_1", "dreadlord_spawn_2", "dreadlord_spawn_3",
            "footman_attack_1", "footman_attack_2", "footman_attack_3", "footman_mount",
            "footman_move_1", "footman_move_2", "footman_move_3",
            "footman_poked_1", "footman_poked_2", "footman_poked_3", "footman_ready",
            "footman_select_1", "footman_select_2", "footman_select_3", "footman_siege",
            "griffin_attack", "griffin_move", "griffin_ready", "griffin_select_1",
            "herald_army_attack", "herald_base_attack", "herald_defeat", "herald_expansion_attack",
            "herald_hero_ascended", "herald_hero_danger", "herald_keep_attack", "herald_pop_full",
            "herald_shrine_captured", "herald_survival_boss", "herald_survival_wave",
            "herald_tutorial_welcome", "herald_under_attack", "herald_upgrade_done",
            "herald_victory", "herald_workers_attack",
            "herald_militia_bell", "herald_ore_depleted", "herald_timber_depleted", "herald_merc_hired", "herald_blessing",
            "herald_bombard_ready", "herald_boss_slain", "herald_hero_fallen",
            "hivemind_relay_captured", "hivemind_creep_node", "hivemind_ore_depleted", "hivemind_survival_wave", "hivemind_survival_boss", "hivemind_blessing",
            "hivemind_boss_slain", "hivemind_hero_fallen",
            "dreadlord_move_1", "dreadlord_attack_1", "dreadlord_skill_1", "broodqueen_attack_2", "leviathan_attack_2",
            "hero_archmage_move", "hero_archmage_poked_1", "hero_archmage_poked_2", "hero_archmage_ready",
            "hero_archmage_select_1", "hero_archmage_select_2", "hero_archmage_skill", "hero_archmage_ult",
            "hero_shadowstalker_move", "hero_shadowstalker_poked_1", "hero_shadowstalker_poked_2",
            "hero_shadowstalker_ready", "hero_shadowstalker_select_1", "hero_shadowstalker_select_2",
            "hero_shadowstalker_skill", "hero_shadowstalker_ult",
            "hero_warlord_move", "hero_warlord_poked_1", "hero_warlord_poked_2", "hero_warlord_ready",
            "hero_warlord_select_1", "hero_warlord_select_2", "hero_warlord_skill", "hero_warlord_ult",
            "hivemind_army_attack", "hivemind_base_attack", "hivemind_brood_queen", "hivemind_defeat",
            "hivemind_evo_done", "hivemind_expansion_attack", "hivemind_hero_ascended",
            "hivemind_hero_danger", "hivemind_keep_attack", "hivemind_leviathan",
            "hivemind_pop_full", "hivemind_tier_up", "hivemind_under_attack",
            "hivemind_victory", "hivemind_workers_attack",
            "ironbreaker_attack", "ironbreaker_move", "ironbreaker_ready", "ironbreaker_select_1",
            "lore_caldera_finale", "lore_chronicle_intro", "lore_iron_crown_prologue",
            "lore_survival_chronicle", "lore_victory_chronicler", "lore_xeno_hive_prologue",
            "brief_m1", "brief_m2", "brief_m3", "brief_m4", "brief_m5", "brief_m6", "brief_m7", "brief_m8",
            "brief_x1", "brief_x2", "brief_x3", "brief_x4", "brief_x5", "brief_x6", "brief_x7", "brief_x8",
            "cine_steward_m1_hovel", "cine_aldric_m1_march", "cine_aldric_m2_press", "cine_bram_m3_dawn",
            "cine_aldric_m4_sanctum", "cine_lyra_m5_relic", "cine_lyra_m8_siege", "cine_hivemind_x1_creep",
            "cine_kraxthul_x1_larva", "cine_kraxthul_x2_push", "cine_vexara_x3_ravagers", "cine_kraxthul_x4_evo",
            "cine_vexara_x6_wyrms", "cine_vexara_x7_relays", "cine_kraxthul_x8_eclipse",
            "officer_cast_banner", "officer_cast_warcry",
            "officer_order_assault", "officer_order_hold", "officer_order_hunt",
            "officer_order_move", "officer_order_retreat",
            "officer_poked_1", "officer_poked_2", "officer_poked_3",
            "officer_ready_cmdr", "officer_ready_lt",
            "officer_select_1", "officer_select_2", "officer_select_3",
            "peasant_move", "peasant_move_2", "peasant_move_3",
            "peasant_order_build", "peasant_order_build_2", "peasant_order_ore", "peasant_order_ore_2",
            "peasant_order_repair", "peasant_order_timber", "peasant_order_timber_2",
            "peasant_order_train", "peasant_order_train_2",
            "peasant_poked_1", "peasant_poked_2", "peasant_poked_3", "peasant_poked_4",
            "peasant_ready", "peasant_select_1", "peasant_select_2", "peasant_select_3", "peasant_select_4",
            "pyromancer_attack", "pyromancer_move", "pyromancer_ready", "pyromancer_select_1",
            "spellbow_attack_1", "spellbow_attack_2", "spellbow_mount", "spellbow_move", "spellbow_move_2",
            "spellbow_poked_1", "spellbow_poked_2",
            "spellbow_ready", "spellbow_select_1", "spellbow_select_2", "spellbow_select_3",
            "templar_attack_1", "templar_attack_2", "templar_cast_smite", "templar_mount",
            "templar_move", "templar_move_2", "templar_poked_1", "templar_poked_2",
            "templar_ready", "templar_select_1", "templar_select_2", "templar_select_3",
            "warden_attack", "warden_attack_2", "warden_move", "warden_move_2",
            "warden_poked_1", "warden_poked_2", "warden_ready",
            "warden_select_1", "warden_select_2", "warden_select_3",
            "windstrider_attack", "windstrider_attack_2", "windstrider_move", "windstrider_move_2",
            "windstrider_poked_1", "windstrider_poked_2", "windstrider_ready",
            "windstrider_select_1", "windstrider_select_2", "windstrider_select_3",
            // v1.0.2 cycling catch phrases (57 new lines -> 427 total!)
            "peasant_attack_1", "peasant_attack_2", "peasant_order_repair_2",
            "catapult_move_2", "ironbreaker_move_2", "arbalest_move_2", "pyromancer_move_2", "griffin_move_2",
            "ballista_siege_2", "dragon_siege_2", "footman_siege_2",
            "officer_order_move_2", "officer_order_hold_2", "officer_order_hunt_2", "officer_order_assault_2", "officer_order_retreat_2",
            "hero_warlord_move_2", "hero_warlord_attack_1", "hero_warlord_attack_2",
            "hero_shadowstalker_move_2", "hero_shadowstalker_attack_1", "hero_shadowstalker_attack_2",
            "hero_archmage_move_2", "hero_archmage_attack_1", "hero_archmage_attack_2",
            "cerebrate_move_2", "cerebrate_attack_2",
            "broodqueen_select_2", "broodqueen_move_2", "broodqueen_poked_2",
            "leviathan_select_2", "leviathan_move_2", "leviathan_poked_2",
            "hero_camp_aldric_select_2", "hero_camp_aldric_move_2", "hero_camp_aldric_attack_2", "hero_camp_aldric_poked_2",
            "hero_camp_lyra_select_2", "hero_camp_lyra_move_2", "hero_camp_lyra_attack_2", "hero_camp_lyra_poked_2",
            "hero_camp_bram_select_2", "hero_camp_bram_move_2", "hero_camp_bram_attack_2", "hero_camp_bram_poked_2",
            "hero_camp_kael_select_2", "hero_camp_kael_move_2", "hero_camp_kael_attack_2", "hero_camp_kael_poked_2",
            "hero_camp_kraxthul_select_2", "hero_camp_kraxthul_move_2", "hero_camp_kraxthul_attack_2", "hero_camp_kraxthul_poked_2",
            "hero_camp_vexara_select_2", "hero_camp_vexara_move_2", "hero_camp_vexara_attack_2", "hero_camp_vexara_poked_2",
            // v1.9.0 bespoke Sunshield Bulwark (RoyalGuard) voice lines (12 lines -> 453 total!)
            "royalguard_select_0", "royalguard_select_1", "royalguard_select_2",
            "royalguard_move_0", "royalguard_move_1", "royalguard_move_2",
            "royalguard_attack_0", "royalguard_attack_1", "royalguard_attack_2",
            "royalguard_poked_0", "royalguard_poked_1", "royalguard_poked_2"
        };

        private static readonly Dictionary<string, string[]> VoicePoolMap = new()
        {
            ["peasant_select"] = new[] { "peasant_select_1", "peasant_select_2", "peasant_select_3", "peasant_select_4" },
            ["peasant_move"] = new[] { "peasant_move", "peasant_move_2", "peasant_move_3" },
            ["peasant_attack"] = new[] { "peasant_attack_1", "peasant_attack_2" },
            ["peasant_order_timber"] = new[] { "peasant_order_timber", "peasant_order_timber_2" },
            ["peasant_order_ore"] = new[] { "peasant_order_ore", "peasant_order_ore_2" },
            ["peasant_order_build"] = new[] { "peasant_order_build", "peasant_order_build_2" },
            ["peasant_order_repair"] = new[] { "peasant_order_repair", "peasant_order_repair_2" },
            ["peasant_order_train"] = new[] { "peasant_order_train", "peasant_order_train_2" },
            ["peasant_poked"] = new[] { "peasant_poked_1", "peasant_poked_2", "peasant_poked_3", "peasant_poked_4" },
            ["footman_select"] = new[] { "footman_select_1", "footman_select_2", "footman_select_3" },
            ["footman_move"] = new[] { "footman_move_1", "footman_move_2", "footman_move_3" },
            ["footman_attack"] = new[] { "footman_attack_1", "footman_attack_2", "footman_attack_3" },
            ["footman_siege"] = new[] { "footman_siege", "footman_siege_2" },
            ["footman_poked"] = new[] { "footman_poked_1", "footman_poked_2", "footman_poked_3" },
            ["royalguard_select"] = new[] { "royalguard_select_0", "royalguard_select_1", "royalguard_select_2" },
            ["royalguard_move"] = new[] { "royalguard_move_0", "royalguard_move_1", "royalguard_move_2" },
            ["royalguard_attack"] = new[] { "royalguard_attack_0", "royalguard_attack_1", "royalguard_attack_2" },
            ["royalguard_poked"] = new[] { "royalguard_poked_0", "royalguard_poked_1", "royalguard_poked_2" },
            ["sapper_select"] = new[] { "sapper_select_0", "sapper_select_1", "sapper_select_2" },
            ["sapper_move"] = new[] { "sapper_move_0", "sapper_move_1", "sapper_move_2" },
            ["sapper_attack"] = new[] { "sapper_attack_0", "sapper_attack_1", "sapper_attack_2" },
            ["sapper_poked"] = new[] { "sapper_poked_0", "sapper_poked_1", "sapper_poked_2" },
            ["archer_select"] = new[] { "archer_select_1", "archer_select_2", "archer_select_3" },
            ["archer_move"] = new[] { "archer_move_1", "archer_move_2", "archer_move_3" },
            ["archer_attack"] = new[] { "archer_attack_1", "archer_attack_2", "archer_attack_3" },
            ["archer_poked"] = new[] { "archer_poked_1", "archer_poked_2", "archer_poked_3" },
            ["acolyte_select"] = new[] { "acolyte_select_1", "acolyte_select_2", "acolyte_select_3" },
            ["acolyte_move"] = new[] { "acolyte_move", "acolyte_move_2" },
            ["acolyte_heal"] = new[] { "acolyte_heal", "acolyte_heal_2" },
            ["acolyte_attack"] = new[] { "acolyte_attack", "acolyte_attack_2" },
            ["acolyte_poked"] = new[] { "acolyte_poked_1", "acolyte_poked_2", "acolyte_poked_3" },
            ["warden_select"] = new[] { "warden_select_1", "warden_select_2", "warden_select_3" },
            ["warden_move"] = new[] { "warden_move", "warden_move_2" },
            ["warden_attack"] = new[] { "warden_attack", "warden_attack_2" },
            ["warden_poked"] = new[] { "warden_poked_1", "warden_poked_2" },
            ["templar_select"] = new[] { "templar_select_1", "templar_select_2", "templar_select_3" },
            ["templar_move"] = new[] { "templar_move", "templar_move_2" },
            ["templar_attack"] = new[] { "templar_attack_1", "templar_attack_2" },
            ["templar_poked"] = new[] { "templar_poked_1", "templar_poked_2" },
            ["spellbow_select"] = new[] { "spellbow_select_1", "spellbow_select_2", "spellbow_select_3" },
            ["spellbow_move"] = new[] { "spellbow_move", "spellbow_move_2" },
            ["spellbow_attack"] = new[] { "spellbow_attack_1", "spellbow_attack_2" },
            ["spellbow_poked"] = new[] { "spellbow_poked_1", "spellbow_poked_2" },
            ["champion_select"] = new[] { "champion_select_1", "champion_select_2", "champion_select_3" },
            ["champion_move"] = new[] { "champion_move", "champion_move_2" },
            ["champion_attack"] = new[] { "champion_attack_1", "champion_attack_2", "champion_attack_3" },
            ["champion_poked"] = new[] { "champion_poked_1", "champion_poked_2", "champion_poked_3" },
            ["cavalry_select"] = new[] { "cavalry_select_1", "cavalry_select_2", "cavalry_select_3" },
            ["cavalry_move"] = new[] { "cavalry_move", "cavalry_move_2" },
            ["cavalry_attack"] = new[] { "cavalry_attack_1", "cavalry_attack_2", "cavalry_attack_3" },
            ["cavalry_poked"] = new[] { "cavalry_poked_1", "cavalry_poked_2" },
            ["windstrider_select"] = new[] { "windstrider_select_1", "windstrider_select_2", "windstrider_select_3" },
            ["windstrider_move"] = new[] { "windstrider_move", "windstrider_move_2" },
            ["windstrider_attack"] = new[] { "windstrider_attack", "windstrider_attack_2" },
            ["windstrider_poked"] = new[] { "windstrider_poked_1", "windstrider_poked_2" },
            ["ballista_select"] = new[] { "ballista_select_1", "ballista_select_2", "ballista_select_3" },
            ["ballista_move"] = new[] { "ballista_move_1", "ballista_move_2" },
            ["ballista_attack"] = new[] { "ballista_attack_1", "ballista_attack_2" },
            ["ballista_siege"] = new[] { "ballista_siege", "ballista_siege_2" },
            ["ballista_poked"] = new[] { "ballista_poked_1", "ballista_poked_2", "ballista_poked_3" },
            ["catapult_ready"] = new[] { "catapult_ready_1" },
            ["catapult_select"] = new[] { "catapult_select_1", "catapult_select_2" },
            ["catapult_move"] = new[] { "catapult_move_1", "catapult_move_2" },
            ["catapult_attack"] = new[] { "catapult_attack_1", "catapult_attack_2" },
            ["catapult_poked"] = new[] { "catapult_poked_1", "catapult_poked_2" },
            ["ironbreaker_select"] = new[] { "ironbreaker_select_1", "ironbreaker_select_2" },
            ["ironbreaker_move"] = new[] { "ironbreaker_move", "ironbreaker_move_2" },
            ["ironbreaker_attack"] = new[] { "ironbreaker_attack", "ironbreaker_attack_2" },
            ["ironbreaker_poked"] = new[] { "ironbreaker_poked_1", "ironbreaker_poked_2" },
            ["arbalest_select"] = new[] { "arbalest_select_1", "arbalest_select_2" },
            ["arbalest_move"] = new[] { "arbalest_move", "arbalest_move_2" },
            ["arbalest_attack"] = new[] { "arbalest_attack", "arbalest_attack_2" },
            ["arbalest_poked"] = new[] { "arbalest_poked_1", "arbalest_poked_2" },
            ["pyromancer_select"] = new[] { "pyromancer_select_1", "pyromancer_select_2" },
            ["pyromancer_move"] = new[] { "pyromancer_move", "pyromancer_move_2" },
            ["pyromancer_attack"] = new[] { "pyromancer_attack", "pyromancer_attack_2" },
            ["pyromancer_poked"] = new[] { "pyromancer_poked_1", "pyromancer_poked_2" },
            ["griffin_select"] = new[] { "griffin_select_1", "griffin_select_2" },
            ["griffin_move"] = new[] { "griffin_move", "griffin_move_2" },
            ["griffin_attack"] = new[] { "griffin_attack", "griffin_attack_2" },
            ["griffin_poked"] = new[] { "griffin_poked_1", "griffin_poked_2" },
            ["broodqueen_select"] = new[] { "broodqueen_select_1", "broodqueen_select_2" },
            ["broodqueen_move"] = new[] { "broodqueen_move", "broodqueen_move_2" },
            ["broodqueen_attack"] = new[] { "broodqueen_attack_1", "broodqueen_attack_2" },
            ["broodqueen_poked"] = new[] { "broodqueen_poked_1", "broodqueen_poked_2" },
            ["leviathan_select"] = new[] { "leviathan_select_1", "leviathan_select_2" },
            ["leviathan_move"] = new[] { "leviathan_move", "leviathan_move_2" },
            ["leviathan_attack"] = new[] { "leviathan_attack_1", "leviathan_attack_2" },
            ["leviathan_poked"] = new[] { "leviathan_poked_1", "leviathan_poked_2" },
            ["dragon_select"] = new[] { "dragon_select_1", "dragon_select_2", "dragon_select_3" },
            ["dragon_move"] = new[] { "dragon_move", "dragon_move_2" },
            ["dragon_attack"] = new[] { "dragon_attack_1", "dragon_attack_2", "dragon_attack_3" },
            ["dragon_siege"] = new[] { "dragon_siege", "dragon_siege_2" },
            ["dragon_poked"] = new[] { "dragon_poked_1", "dragon_poked_2", "dragon_poked_3" },
            ["officer_select"] = new[] { "officer_select_1", "officer_select_2", "officer_select_3" },
            ["officer_order_move"] = new[] { "officer_order_move", "officer_order_move_2" },
            ["officer_order_hold"] = new[] { "officer_order_hold", "officer_order_hold_2" },
            ["officer_order_hunt"] = new[] { "officer_order_hunt", "officer_order_hunt_2" },
            ["officer_order_assault"] = new[] { "officer_order_assault", "officer_order_assault_2" },
            ["officer_order_retreat"] = new[] { "officer_order_retreat", "officer_order_retreat_2" },
            ["officer_poked"] = new[] { "officer_poked_1", "officer_poked_2", "officer_poked_3" },
            ["hero_warlord_select"] = new[] { "hero_warlord_select_1", "hero_warlord_select_2" },
            ["hero_warlord_move"] = new[] { "hero_warlord_move", "hero_warlord_move_2" },
            ["hero_warlord_attack"] = new[] { "hero_warlord_attack_1", "hero_warlord_attack_2" },
            ["hero_warlord_poked"] = new[] { "hero_warlord_poked_1", "hero_warlord_poked_2" },
            ["hero_shadowstalker_select"] = new[] { "hero_shadowstalker_select_1", "hero_shadowstalker_select_2" },
            ["hero_shadowstalker_move"] = new[] { "hero_shadowstalker_move", "hero_shadowstalker_move_2" },
            ["hero_shadowstalker_attack"] = new[] { "hero_shadowstalker_attack_1", "hero_shadowstalker_attack_2" },
            ["hero_shadowstalker_poked"] = new[] { "hero_shadowstalker_poked_1", "hero_shadowstalker_poked_2" },
            ["hero_archmage_select"] = new[] { "hero_archmage_select_1", "hero_archmage_select_2" },
            ["hero_archmage_move"] = new[] { "hero_archmage_move", "hero_archmage_move_2" },
            ["hero_archmage_attack"] = new[] { "hero_archmage_attack_1", "hero_archmage_attack_2" },
            ["hero_archmage_poked"] = new[] { "hero_archmage_poked_1", "hero_archmage_poked_2" },
            ["cerebrate_select"] = new[] { "cerebrate_select_1", "cerebrate_select_2" },
            ["cerebrate_move"] = new[] { "cerebrate_move", "cerebrate_move_2" },
            ["cerebrate_attack"] = new[] { "cerebrate_attack", "cerebrate_attack_2" },
            ["cerebrate_poked"] = new[] { "cerebrate_poked_1", "cerebrate_poked_2" },
            ["hero_camp_aldric_select"] = new[] { "hero_camp_aldric_select", "hero_camp_aldric_select_2" },
            ["hero_camp_aldric_move"] = new[] { "hero_camp_aldric_move", "hero_camp_aldric_move_2" },
            ["hero_camp_aldric_attack"] = new[] { "hero_camp_aldric_attack", "hero_camp_aldric_attack_2" },
            ["hero_camp_aldric_poked"] = new[] { "hero_camp_aldric_poked", "hero_camp_aldric_poked_2" },
            ["hero_camp_lyra_select"] = new[] { "hero_camp_lyra_select", "hero_camp_lyra_select_2" },
            ["hero_camp_lyra_move"] = new[] { "hero_camp_lyra_move", "hero_camp_lyra_move_2" },
            ["hero_camp_lyra_attack"] = new[] { "hero_camp_lyra_attack", "hero_camp_lyra_attack_2" },
            ["hero_camp_lyra_poked"] = new[] { "hero_camp_lyra_poked", "hero_camp_lyra_poked_2" },
            ["hero_camp_bram_select"] = new[] { "hero_camp_bram_select", "hero_camp_bram_select_2" },
            ["hero_camp_bram_move"] = new[] { "hero_camp_bram_move", "hero_camp_bram_move_2" },
            ["hero_camp_bram_attack"] = new[] { "hero_camp_bram_attack", "hero_camp_bram_attack_2" },
            ["hero_camp_bram_poked"] = new[] { "hero_camp_bram_poked", "hero_camp_bram_poked_2" },
            ["hero_camp_kael_select"] = new[] { "hero_camp_kael_select", "hero_camp_kael_select_2" },
            ["hero_camp_kael_move"] = new[] { "hero_camp_kael_move", "hero_camp_kael_move_2" },
            ["hero_camp_kael_attack"] = new[] { "hero_camp_kael_attack", "hero_camp_kael_attack_2" },
            ["hero_camp_kael_poked"] = new[] { "hero_camp_kael_poked", "hero_camp_kael_poked_2" },
            ["hero_camp_kraxthul_select"] = new[] { "hero_camp_kraxthul_select", "hero_camp_kraxthul_select_2" },
            ["hero_camp_kraxthul_move"] = new[] { "hero_camp_kraxthul_move", "hero_camp_kraxthul_move_2" },
            ["hero_camp_kraxthul_attack"] = new[] { "hero_camp_kraxthul_attack", "hero_camp_kraxthul_attack_2" },
            ["hero_camp_kraxthul_poked"] = new[] { "hero_camp_kraxthul_poked", "hero_camp_kraxthul_poked_2" },
            ["hero_camp_vexara_select"] = new[] { "hero_camp_vexara_select", "hero_camp_vexara_select_2" },
            ["hero_camp_vexara_move"] = new[] { "hero_camp_vexara_move", "hero_camp_vexara_move_2" },
            ["hero_camp_vexara_attack"] = new[] { "hero_camp_vexara_attack", "hero_camp_vexara_attack_2" },
            ["hero_camp_vexara_poked"] = new[] { "hero_camp_vexara_poked", "hero_camp_vexara_poked_2" },
            ["dreadlord_spawn"] = new[] { "dreadlord_spawn_1", "dreadlord_spawn_2", "dreadlord_spawn_3" },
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
                _ambiencePlayer = new AudioStreamPlayer { VolumeDb = -80f };
                _ambiencePlayerB = new AudioStreamPlayer { VolumeDb = -80f };
                _voicePlayer = new AudioStreamPlayer { VolumeDb = -2f };
                _narrationPlayer = new AudioStreamPlayer { VolumeDb = -1f };
                AddChild(_musicDeckA);
                AddChild(_musicDeckB);
                AddChild(_ambiencePlayer);
                AddChild(_ambiencePlayerB);
                AddChild(_voicePlayer);
                AddChild(_narrationPlayer);
            }

            // Iconic Wonky Wolf Games splash audio (unchanged)
            RegisterRawClip("wolf_howl", SynthWolfHowlPcm(1.28f));
            RegisterRawClip("nose_plop", SynthNosePlopPcm(1.15f));

            if (IsWeb)
            {
                _webAudioObj = JavaScriptBridge.GetInterface("__flWebAudio");
                // Fetch browser-native WAV SFX, MP3 music, and MP3 voice lines asynchronously from wwwroot/audio/
                string sfxJson = "[" + string.Join(",", Array.ConvertAll(SfxFiles, id => $"\"{id}\"")) + "]";
                string musicJson = "[" + string.Join(",", Array.ConvertAll(MusicIds, id => $"\"{id}\"")) + "]";
                string voiceJson = "[" + string.Join(",", Array.ConvertAll(VoiceIds, id => $"\"{id}\"")) + "]";
                string ambJson = "[" + string.Join(",", Array.ConvertAll(AmbienceIds, id => $"\"{id}\"")) + "]";
                JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.initAssets({sfxJson},{musicJson});window.__flWebAudio&&window.__flWebAudio.initVoices({voiceJson});window.__flWebAudio&&window.__flWebAudio.initAmbience&&window.__flWebAudio.initAmbience({ambJson});");
                return;
            }

            // Load mastered SFX (with graceful procedural fallback if missing)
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

            // Load seamless orchestral/sci-fi themes
            for (int i = 0; i < MusicIds.Length; i++)
            {
                string id = MusicIds[i];
                string path = $"res://Assets/Audio/Music/{id}.ogg";
                if (ResourceLoader.Exists(path))
                {
                    var ogg = GD.Load<AudioStreamOggVorbis>(path);
                    if (ogg != null)
                    {
                        ogg.Loop = id is not ("music_victory_fanfare" or "music_defeat_elegy");
                        _musicTracks[id] = ogg;
                    }
                }
            }

            // Load 4 seamless ambient soundscape loops
            for (int i = 0; i < AmbienceIds.Length; i++)
            {
                string id = AmbienceIds[i];
                string path = $"res://Assets/Audio/Ambience/{id}.ogg";
                if (ResourceLoader.Exists(path))
                {
                    var ogg = GD.Load<AudioStreamOggVorbis>(path);
                    if (ogg != null)
                    {
                        ogg.Loop = true;
                        _ambienceTracks[id] = ogg;
                    }
                }
            }

            // Load character voice lines (single-channel OGG Vorbis)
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
            _musicTrackAge += dt;
            if (_musicTrackAge >= 85f) { _musicTrackAge = 0f; _musicVariantIndex++; }
            if (_webVoiceDuckTimer > 0f) _webVoiceDuckTimer = Math.Max(0f, _webVoiceDuckTimer - dt);
            if (_webVoiceStartGrace > 0f) _webVoiceStartGrace = Math.Max(0f, _webVoiceStartGrace - dt);
            if (IsWeb && (_webVoiceDuckTimer > 0f || _webVoicePlaying || _webVoiceStartGrace > 0f || _activeVoicePriority >= 3))
            {
                _webVoicePollTimer -= dt;
                if (_webVoicePollTimer <= 0f)
                {
                    _webVoicePollTimer = 0.2f;
                    var vpRes = _webAudioObj != null
                        ? _webAudioObj.Call("isVoicePlaying")
                        : JavaScriptBridge.Eval("!!(window.__flWebAudio&&window.__flWebAudio.isVoicePlaying&&window.__flWebAudio.isVoicePlaying())");
                    bool nowPlaying = vpRes.VariantType == Variant.Type.Bool && vpRes.AsBool();
                    if (nowPlaying && !_webVoicePlaying)
                        _webVoiceDuckTimer = MathF.Max(_webVoiceDuckTimer, 1.5f);
                    _webVoicePlaying = nowPlaying;
                    if (!_webVoicePlaying && _webVoiceStartGrace <= 0f)
                    {
                        if (_webVoiceDuckTimer > 0.5f) _webVoiceDuckTimer = 0.25f;
                        if (_activeVoicePriority >= 3 && _clock >= _activeVoiceUntilClock) _activeVoicePriority = 0;
                    }
                }
            }
            bool voiceSpeaking = (_voicePlayer != null && _voicePlayer.Playing)
                || (_narrationPlayer != null && _narrationPlayer.Playing)
                || _webVoicePlaying
                || _webVoiceDuckTimer > 0f;
            float duckTarget = voiceSpeaking ? 0.50f : 1.0f; // -6 dB smooth ducking during voice lines
            _musicDuckCurrent += (duckTarget - _musicDuckCurrent) * Math.Min(1f, dt * 8f);
            if (_combatHeat > 0f) _combatHeat = Math.Max(0f, _combatHeat - dt / 12.0f);
            if (_crossfade < 1f) _crossfade = Math.Min(1f, _crossfade + dt / CrossfadeSeconds);
            if (_ambCrossfade < 1f) _ambCrossfade = Math.Min(1f, _ambCrossfade + dt / AmbCrossfadeSeconds);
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
                    _lastWebAmbGain = -1f;
                    _webVoiceStartGrace = MathF.Max(_webVoiceStartGrace, 0.8f);
                    JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.resume();");
                }
            }
            else
            {
                if (_musicDeckA != null) _musicDeckA.StreamPaused = muted;
                if (_musicDeckB != null) _musicDeckB.StreamPaused = muted;
                if (_ambiencePlayer != null) _ambiencePlayer.StreamPaused = muted;
                if (_ambiencePlayerB != null) _ambiencePlayerB.StreamPaused = muted;
                if (_voicePlayer != null) _voicePlayer.StreamPaused = muted;
                if (_narrationPlayer != null) _narrationPlayer.StreamPaused = muted;
                if (_pool != null)
                    for (int i = 0; i < _pool.Count; i++)
                        if (_pool[i] != null) _pool[i].StreamPaused = muted;
            }
        }

        public override void _ExitTree()
        {
            StopVoice();
            if (IsWeb)
            {
                JavaScriptBridge.Eval("window.__flWebAudio&&(window.__flWebAudio.stopMusic&&window.__flWebAudio.stopMusic(),window.__flWebAudio.stopAmbience&&window.__flWebAudio.stopAmbience());");
            }
            else
            {
                if (_musicDeckA != null) { if (_musicDeckA.Playing) _musicDeckA.Stop(); _musicDeckA.Stream = null; }
                if (_musicDeckB != null) { if (_musicDeckB.Playing) _musicDeckB.Stop(); _musicDeckB.Stream = null; }
                if (_ambiencePlayer != null) { if (_ambiencePlayer.Playing) _ambiencePlayer.Stop(); _ambiencePlayer.Stream = null; }
                if (_ambiencePlayerB != null) { if (_ambiencePlayerB.Playing) _ambiencePlayerB.Stop(); _ambiencePlayerB.Stream = null; }
                if (_voicePlayer != null) { if (_voicePlayer.Playing) _voicePlayer.Stop(); _voicePlayer.Stream = null; }
                if (_narrationPlayer != null) { if (_narrationPlayer.Playing) _narrationPlayer.Stop(); _narrationPlayer.Stream = null; }
                for (int i = 0; i < _pool.Count; i++)
                {
                    if (_pool[i].Playing) _pool[i].Stop();
                    _pool[i].Stream = null;
                }
            }
            _clips.Clear();
            _musicTracks.Clear();
            _ambienceTracks.Clear();
            _voiceClips.Clear();
            base._ExitTree();
        }

        public void SetMusicState(bool inMatch, bool paused, bool splashPlaying, float nightFactor = 0f, float externalHeat = 0f, bool xenoActive = false, bool bossActive = false, bool dramaActive = false, MatchStatus matchStatus = MatchStatus.Playing, MapPreset preset = MapPreset.TwinFords)
        {
            if (_suspended) return;
            float heat = Math.Max(_combatHeat, externalHeat);
            string desiredId;
            if (!inMatch)
            {
                desiredId = dramaActive ? "music_cutscene_drama" : "music_title";
            }
            else if (matchStatus == MatchStatus.Victory)
            {
                desiredId = xenoActive ? "music_xeno_citadel" : "music_victory_fanfare";
            }
            else if (matchStatus == MatchStatus.Defeat)
            {
                desiredId = "music_defeat_elegy";
            }
            else if (bossActive)
            {
                desiredId = xenoActive ? "music_xeno_eclipse_terror" : "music_boss_finale";
            }
            else if (dramaActive)
            {
                desiredId = xenoActive ? "music_xeno_eclipse_terror" : "music_cutscene_drama";
            }
            else if (xenoActive)
            {
                if (heat > 0.25f)
                    desiredId = (_musicVariantIndex % 4) switch
                    {
                        0 => "music_xeno_swarm",
                        1 => "music_xeno_brood_march",
                        2 => "music_xeno_eclipse_terror",
                        _ => "music_xeno"
                    };
                else if (nightFactor > 0.55f)
                    desiredId = (_musicVariantIndex % 2 == 0) ? "music_xeno_night" : "music_xeno_abyss";
                else
                    desiredId = (_musicVariantIndex % 4) switch
                    {
                        0 => "music_xeno_ambient",
                        1 => "music_xeno_citadel",
                        2 => "music_xeno",
                        _ => "music_xeno_abyss"
                    };
            }
            else
            {
                if (heat > 0.25f)
                    desiredId = (preset is MapPreset.ObsidianCaldera or MapPreset.CalderaRing)
                        ? ((_musicVariantIndex % 2 == 0) ? "music_caldera_war" : "music_crown_siege")
                        : ((_musicVariantIndex % 2 == 0) ? "music_battle" : "music_crown_siege");
                else if (nightFactor > 0.55f)
                    desiredId = (preset is MapPreset.ObsidianCaldera or MapPreset.CalderaRing) ? "music_caldera_war" : "music_night";
                else
                    desiredId = (_musicVariantIndex % 5) switch
                    {
                        0 => (preset is MapPreset.ObsidianCaldera or MapPreset.CalderaRing) ? "music_crown_citadel" : "music_peacetime",
                        1 => "music_crown_march",
                        2 => "music_crown_dawn",
                        3 => "music_crown_citadel",
                        _ => "music_crown_citadel_hymn"
                    };
            }
            // Safe fallback if track wasn't loaded
            if (!IsWeb && !_musicTracks.ContainsKey(desiredId))
                desiredId = !inMatch ? "music_title" : (heat > 0.25f ? "music_battle" : (xenoActive ? "music_xeno" : "music_peacetime"));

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
                bool isHeavy = desiredId is "music_battle" or "music_crown_siege" or "music_xeno_swarm" or "music_boss_finale" or "music_caldera_war" or "music_xeno_brood_march" or "music_xeno_eclipse_terror";
                float gain = (paused ? 0.14f : (isHeavy ? 0.34f : 0.28f)) * _musicVolume * _musicDuckCurrent;
                string gStr = gain <= 0.0005f ? "0.0000" : gain.ToString("F4", CultureInfo.InvariantCulture);
                bool zeroCrossing = (gain <= 0.001f) != (_lastWebMusicGain <= 0.001f);
                if (_webMusicId != desiredId)
                {
                    _webMusicId = desiredId;
                    _musicTrackAge = 0f;
                    _lastWebMusicGain = gain;
                    _distinctMusicPlayed.Add(desiredId);
                    JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.playMusic('{desiredId}',{gStr},1.0);");
                }
                else if (zeroCrossing || MathF.Abs(gain - _lastWebMusicGain) > 0.018f)
                {
                    _lastWebMusicGain = gain;
                    if (_webAudioObj != null) _webAudioObj.Call("setMusicState", gain <= 0.0005f ? 0.0f : gain, 1.0f);
                    else JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.setMusicState({gStr},1.0);");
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
                _musicTrackAge = 0f;
                _activeIsA = !_activeIsA;
                _crossfade = 0f;
                var incoming = _activeIsA ? _musicDeckA : _musicDeckB;
                incoming.Stream = desiredStream;
                incoming.VolumeDb = -60f;
                incoming.Play();
                _distinctMusicPlayed.Add(desiredId);
            }

            bool heavyTrack = desiredId is "music_battle" or "music_crown_siege" or "music_xeno_swarm" or "music_boss_finale" or "music_caldera_war" or "music_xeno_brood_march" or "music_xeno_eclipse_terror";
            float duckDb = _musicDuckCurrent < 0.99f ? Mathf.LinearToDb(Math.Max(0.25f, _musicDuckCurrent)) : 0f;
            float volDbOffset = _musicVolume <= 0.001f ? -80f : Mathf.LinearToDb(_musicVolume);
            float targetDb = (paused ? -18f : (heavyTrack ? -8.5f : -10.5f)) + volDbOffset + duckDb;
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

        private static float SpatialDbOffset(Vec2 worldPos, Vec2? camPos, out bool culled)
        {
            if (!camPos.HasValue) { culled = false; return 0f; }
            float dist = Vec2.Distance(worldPos, camPos.Value);
            if (dist <= 760f) { culled = false; return 0f; }
            if (dist >= 1850f) { culled = true; return -36f; }
            culled = false;
            return -16f * ((dist - 760f) / (1850f - 760f));
        }

        public void ConsumeSimEvents(List<SimEvent> events, Vec2? cameraWorldPos = null, Func<Vec2, bool>? isVisible = null, bool suppressVictoryVoice = false)
        {
            bool IsHeard(SimEvent e) => e.Faction == LocalFaction || isVisible == null || isVisible(e.Position);
            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                switch (ev.Kind)
                {
                    case SimEventKind.AttackMelee:
                        if (!IsHeard(ev)) break;
                        _combatHeat = Math.Min(1f, _combatHeat + 0.14f);
                        {
                            float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                            if (culled) break;
                            if (ev.Text == "XENO_MELEE")
                                PlayThrottled((ev.Value > 0.5f) ? "sfx_xeno_chitter" : "sfx_xeno_bleed", -9.5f + spDb, 0.11f, 0.12f);
                            else
                            {
                                if (ev.Text == "CHARGE") PlayThrottled("sfx_cavalry_charge", -8.5f + spDb, 1.4f, 0.05f);
                                PlayThrottled((ev.Value > 0.5f) ? "sfx_sword_hit_1" : "sfx_sword_hit_2", -11f + spDb, 0.09f, 0.09f);
                            }
                        }
                        break;
                    case SimEventKind.AttackRanged:
                        if (!IsHeard(ev)) break;
                        _combatHeat = Math.Min(1f, _combatHeat + 0.10f);
                        {
                            float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                            if (culled) break;
                            if (ev.Text == "TREBUCHET") PlayThrottled("sfx_trebuchet_fire", -5.5f + spDb, 0.25f, 0.07f);
                            else if (ev.Text == "BOULDER_HIT") PlayThrottled("sfx_ballista_impact", -5.0f + spDb, 0.22f, 0.10f);
                            else if (ev.Text == "SIEGE") PlayThrottled("sfx_ballista_fire", -6.5f + spDb, 0.22f, 0.06f);
                            else if (ev.Text == "SIEGE_HIT") PlayThrottled("sfx_ballista_impact", -7.5f + spDb, 0.25f, 0.10f);
                            else if (ev.Text == "ARROW_HIT") PlayThrottled("sfx_arrow_hit", -16f + spDb, 0.14f, 0.22f);
                            else PlayThrottled("sfx_bow_shoot", -12f + spDb, 0.12f, 0.10f);
                        }
                        break;
                    case SimEventKind.AttackMagic:
                        if (!IsHeard(ev)) break;
                        {
                            float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                            if (ev.Text == "HEAL") { if (!culled) PlayThrottled("sfx_heal", -10f + spDb, 0.22f, 0.06f); }
                            else if (ev.Text == "ACID" || ev.Text == "ACID_HIT" || ev.Text.StartsWith("BIOGLAIVE|", StringComparison.Ordinal))
                            {
                                _combatHeat = Math.Min(1f, _combatHeat + 0.12f);
                                if (!culled) PlayThrottled("sfx_xeno_acid_spit", -7.0f + spDb, 0.16f, 0.10f);
                            }
                            else if (ev.Text == "BILE_BURST")
                            {
                                _combatHeat = Math.Min(1f, _combatHeat + 0.22f);
                                if (!culled)
                                {
                                    PlayThrottled("sfx_bile_explode", -4.5f + spDb, 0.10f, 0.08f);
                                    PlayThrottled("sfx_xeno_acid_spit", -8.0f + spDb, 0.14f, 0.10f);
                                }
                            }
                            else if (ev.Text == "CEREBRATE")
                            {
                                _combatHeat = Math.Min(1f, _combatHeat + 0.18f);
                                if (!culled) PlayThrottled("sfx_cerebrate_call", -5.5f + spDb, 1.4f, 0.06f);
                            }
                            else if (ev.Text == "LIGHTNING" || ev.Text.StartsWith("LIGHTNING|", StringComparison.Ordinal))
                            {
                                _combatHeat = Math.Min(1f, _combatHeat + 0.15f);
                                if (!culled) PlayThrottled("sfx_lightning_bolt", -6.5f + spDb, 0.16f, 0.08f);
                            }
                            else if (ev.Text == "SUNFIRE")
                            {
                                _combatHeat = Math.Min(1f, _combatHeat + 0.16f);
                                if (!culled) PlayThrottled("sfx_mage_fireball", -7.5f + spDb, 0.20f, 0.07f);
                            }
                            else if (ev.Text == "WARD")
                            {
                                if (!culled) PlayThrottled("sfx_mage_shield", -7.0f + spDb, 0.30f, 0.05f);
                            }
                            else if (ev.Text.StartsWith("FIRE", StringComparison.Ordinal))
                            {
                                _combatHeat = Math.Min(1f, _combatHeat + 0.20f);
                                if (!culled)
                                {
                                    PlayThrottled("sfx_dragon_fire", -6.0f + spDb, 0.28f, 0.06f);
                                    PlayThrottled("sfx_dragon_roar", -8.5f + spDb, 4.2f, 0.05f);
                                }
                            }
                            else if (ev.Text == "ARCANE_HIT")
                            {
                                _combatHeat = Math.Min(1f, _combatHeat + 0.08f);
                                if (!culled) PlayThrottled("sfx_arcane_cast", -10.5f + spDb, 0.14f, 0.08f);
                            }
                            else if (ev.Text == "FROST_HIT")
                            {
                                _combatHeat = Math.Min(1f, _combatHeat + 0.08f);
                                if (!culled) PlayThrottled("sfx_frost_cast", -10.5f + spDb, 0.14f, 0.08f);
                            }
                            else
                            {
                                _combatHeat = Math.Min(1f, _combatHeat + 0.12f);
                                if (!culled) PlayThrottled(ev.Value > 0.5f ? "sfx_frost_cast" : "sfx_arcane_cast", -10f + spDb, 0.14f, 0.08f);
                            }
                        }
                        break;
                    case SimEventKind.Damage:
                        if (!IsHeard(ev)) break;
                        if (ev.Text == "XENO_BLEED")
                        {
                            float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                            if (!culled) PlayThrottled("sfx_xeno_bleed", -11f + spDb, 0.65f, 0.10f);
                        }
                        else
                        {
                            _combatHeat = Math.Min(1f, _combatHeat + 0.08f);
                        }
                        break;
                    case SimEventKind.TowerFired:
                        if (!IsHeard(ev)) break;
                        _combatHeat = Math.Min(1f, _combatHeat + 0.12f);
                        {
                            float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                            if (culled) break;
                            if (ev.Text == "CANNON") PlayThrottled("sfx_ballista_fire", -8.5f + spDb, 0.25f, 0.06f);
                            else if (ev.Text == "FROST") PlayThrottled("sfx_frost_cast", -9.0f + spDb, 0.22f, 0.08f);
                            else if (ev.Text == "ACID") PlayThrottled("sfx_xeno_acid_spit", -8.0f + spDb, 0.20f, 0.08f);
                            else if (ev.Text == "PLASMA")
                            {
                                PlayThrottled("sfx_xeno_acid_spit", -8.5f + spDb, 0.22f, 0.08f);
                                PlayThrottled("sfx_hivemind_pulse", -10.0f + spDb, 0.28f, 0.06f);
                            }
                            else PlayThrottled("sfx_tower_fire", -10f + spDb, 0.18f, 0.08f);
                        }
                        break;
                    case SimEventKind.GatherChop:
                        if (!IsHeard(ev)) break;
                        {
                            float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                            if (!culled) PlayThrottled(ev.Text == "XENO" ? "sfx_xeno_bleed" : "sfx_chop_wood", -14f + spDb, 0.22f, 0.10f);
                        }
                        break;
                    case SimEventKind.GatherMine:
                        if (!IsHeard(ev)) break;
                        {
                            float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                            if (!culled) PlayThrottled(ev.Text == "XENO" ? "sfx_xeno_chitter" : "sfx_mine_ore", -14f + spDb, 0.22f, 0.10f);
                        }
                        break;
                    case SimEventKind.ResourceDeposit:
                        if (ev.Faction == LocalFaction) PlayThrottled(_xenoMode ? "sfx_xeno_bleed" : "sfx_deposit", _xenoMode ? -17f : -15f, 0.35f, 0.06f);
                        break;
                    case SimEventKind.BuildHammer:
                        if (!IsHeard(ev)) break;
                        if (ev.Text == "XENO_MORPH")
                        {
                            float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                            if (!culled || ev.Faction == LocalFaction)
                                PlayThrottled("sfx_xeno_morph", (ev.Faction == LocalFaction ? -5.5f : -7.5f + spDb), 0.24f, 0.06f);
                        }
                        else
                        {
                            float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                            if (!culled) PlayThrottled("sfx_build_hammer", -14f + spDb, 0.24f, 0.10f);
                        }
                        break;
                    case SimEventKind.BuildingComplete:
                        if (ev.Faction == LocalFaction)
                        {
                            if (ev.Text == "XENO_HIVE_READY")
                            {
                                PlayThrottled("sfx_xeno_hive_thrum", -5.0f, 0.35f, 0.04f);
                                PlayThrottled("sfx_hivemind_pulse", -7.0f, 0.45f, 0.04f);
                            }
                            else PlayThrottled("sfx_build_complete", -6f, 0.25f, 0.04f);
                        }
                        break;
                    case SimEventKind.BuildingDestroyed:
                        if (!IsHeard(ev)) break;
                        _combatHeat = Math.Min(1f, _combatHeat + 0.40f);
                        {
                            float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                            if (culled && ev.Faction != LocalFaction) break;
                            float bDb = ev.Faction == LocalFaction ? 0f : spDb;
                            bool isWardPylon = !string.IsNullOrEmpty(ev.Text) && ev.Text.Contains("WARD_PYLON", StringComparison.Ordinal);
                            var dbt = (BuildingType)(int)MathF.Round(ev.Value);
                            if (isWardPylon)
                            {
                                PlayThrottled("sfx_lightning_bolt", -4.0f + bDb, 0.25f, 0.05f);
                                PlayThrottled("sfx_relay_capture", -4.5f + bDb, 0.25f, 0.04f);
                                PlayThrottled("sfx_building_destroy", -5.5f + bDb, 0.22f, 0.06f);
                            }
                            else if (GameCatalog.IsXenoBuilding(dbt) || ev.Text == "Bio-Creep Node")
                            {
                                PlayThrottled("sfx_bile_explode", -4.5f + bDb, 0.22f, 0.06f);
                                PlayThrottled("sfx_xeno_bleed", -6.5f + bDb, 0.24f, 0.08f);
                            }
                            else PlayThrottled("sfx_building_destroy", -4f + bDb, 0.22f, 0.06f);
                        }
                        break;
                    case SimEventKind.Heal:
                        if (!IsHeard(ev)) break;
                        {
                            float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                            if (!culled) PlayThrottled("sfx_heal", -11f + spDb, 0.22f, 0.05f);
                        }
                        break;
                    case SimEventKind.UnitTrained:
                    case SimEventKind.UnitEvolved:
                        if (ev.Faction != LocalFaction)
                        {
                            // Gate hostile production SFX to visible local proximity (avoid leaking enemy macro through Fog of War!)
                            if (!IsHeard(ev)) break;
                            float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                            if (!culled && (ev.Text == "XENO_LEVIATHAN" || ev.Text == "XENO_BROOD_QUEEN"))
                                PlayThrottled(ev.Text == "XENO_LEVIATHAN" ? "sfx_xeno_ravager_roar" : "sfx_xeno_screech", -5.5f + spDb, 0.45f, 0.05f);
                            break;
                        }
                        if (ev.Text != null && ev.Text.StartsWith("Hired ", StringComparison.Ordinal))
                        {
                            PlayThrottled("sfx_merc_hire", -4.5f, 0.6f, 0.04f);
                            _lastReadyVoiceTime = _clock;
                            PlayVoiceId(_xenoMode ? "hivemind_evo_done" : "herald_merc_hired", -0.5f);
                            break;
                        }
                        else if (ev.Text == "XENO_CEREBRATE")
                            PlayThrottled("sfx_cerebrate_call", -4.5f, 0.35f, 0.04f);
                        else if (ev.Text == "XENO_BROOD_QUEEN")
                        {
                            PlayThrottled("sfx_xeno_screech", -4.5f, 0.35f, 0.04f);
                            if (_xenoMode)
                            {
                                _lastReadyVoiceTime = _clock;
                                int qc = _voiceCycleIndex.TryGetValue("xeno_bq_spawn", out int qv) ? qv : 0;
                                _voiceCycleIndex["xeno_bq_spawn"] = qc + 1;
                                PlayVoiceId((qc % 2 == 0) ? "hivemind_brood_queen" : "broodqueen_ready", -0.6f);
                            }
                        }
                        else if (ev.Text == "XENO_LEVIATHAN")
                        {
                            PlayThrottled("sfx_xeno_ravager_roar", -3.0f, 0.40f, 0.04f);
                            if (_xenoMode)
                            {
                                _lastReadyVoiceTime = _clock;
                                int lc = _voiceCycleIndex.TryGetValue("xeno_lev_spawn", out int lv) ? lv : 0;
                                _voiceCycleIndex["xeno_lev_spawn"] = lc + 1;
                                PlayVoiceId((lc % 2 == 0) ? "hivemind_leviathan" : "leviathan_ready", -0.4f);
                            }
                        }
                        else if (ev.Text == "XENO_VOID_STINGER")
                        {
                            PlayThrottled("sfx_xeno_wing_buzz", -6.0f, 0.30f, 0.06f);
                            PlayThrottled("sfx_xeno_screech", -9.0f, 0.35f, 0.08f);
                        }
                        else if (ev.Text == "XENO_BROODLORD")
                        {
                            PlayThrottled("sfx_xeno_wing_buzz", -5.0f, 0.35f, 0.05f);
                            PlayThrottled("sfx_xeno_ravager_roar", -6.5f, 0.40f, 0.05f);
                        }
                        else if (ev.Text == "XENO_SPORE_LURKER")
                        {
                            PlayThrottled("sfx_lurker_burrow", -6.0f, 0.35f, 0.05f);
                            PlayThrottled("sfx_xeno_spitter_hiss", -8.5f, 0.35f, 0.06f);
                        }
                        else if (ev.Text == "XENO_BILE_BOMBER")
                            PlayThrottled("sfx_xeno_bomber_bubble", -6.0f, 0.35f, 0.06f);
                        else if (ev.Text == "XENO_RAVAGER")
                            PlayThrottled("sfx_xeno_ravager_roar", -6.0f, 0.35f, 0.06f);
                        else if (ev.Text == "XENO_SPITTER")
                            PlayThrottled("sfx_xeno_spitter_hiss", -6.5f, 0.35f, 0.06f);
                        else if (ev.Text == "XENO_MUTALISK")
                            PlayThrottled("sfx_xeno_wing_buzz", -6.0f, 0.35f, 0.06f);
                        else if (ev.Text == "XENO_SPAWN")
                            PlayThrottled("sfx_xeno_screech", -8.0f, 0.35f, 0.10f);
                        else
                            PlayThrottled("sfx_train_complete", -7f, 0.18f, 0.04f);
                        if (ev.Faction == LocalFaction && _clock - _lastReadyVoiceTime > 2.4f)
                        {
                            string et = ev.Text ?? "";
                            string readyVoice = et == "XENO_CEREBRATE" ? "cerebrate_ready"
                                : et == "XENO_BROOD_QUEEN" ? "broodqueen_ready"
                                : et == "XENO_LEVIATHAN" ? "leviathan_ready"
                                : et.Contains("Emberwyrm") ? "dragon_ready"
                                : et.Contains("Trebuchet") ? "catapult_ready_1"
                                : et.Contains("Ballista") ? "ballista_ready"
                                : et.Contains("Peasant") ? "peasant_ready"
                                : et.Contains("Shieldguard") ? "footman_ready"
                                : et.Contains("Bulwark") ? "royalguard_select_0"
                                : et.Contains("Sapper") ? "sapper_select_0"
                                : et.Contains("Ironbreaker") ? "ironbreaker_ready"
                                : et.Contains("Longbow") ? "archer_ready"
                                : et.Contains("Arbalest") ? "arbalest_ready"
                                : et.Contains("Sunpriest") ? "acolyte_ready"
                                : et.Contains("Pyromancer") ? "pyromancer_ready"
                                : et.Contains("Bladewarden") ? "warden_ready"
                                : et.Contains("Dawnblade") ? "templar_ready"
                                : et.Contains("Starweaver") || et.Contains("Starfall") ? "spellbow_ready"
                                : et.Contains("Archon") ? "champion_ready"
                                : et.Contains("Sunlance") || et.Contains("Dawnstrider") || et.Contains("Stormrider") ? "cavalry_ready"
                                : et.Contains("Windstrider") ? "windstrider_ready"
                                : et.Contains("Skyclaw") ? "griffin_ready"
                                : "";
                            if (!string.IsNullOrEmpty(readyVoice))
                            {
                                _lastReadyVoiceTime = _clock;
                                PlayVoiceId(readyVoice, -1.5f);
                            }
                        }
                        break;
                    case SimEventKind.Promoted:
                        if (ev.Faction != LocalFaction)
                        {
                            // Never leak enemy Xeno/Crown promotions or veteran stars as local trumpets across Fog of War
                            break;
                        }
                        if (ev.Text.StartsWith("TALENT:", StringComparison.Ordinal))
                        {
                            PlayThrottled(_xenoMode ? "sfx_hivemind_evo_done" : "sfx_hero_levelup", -4.5f, 0.30f, 0.03f);
                        }
                        else if (ev.Text.StartsWith("VETERAN", StringComparison.Ordinal))
                        {
                            PlayThrottled(_xenoMode ? "sfx_xeno_ravager_roar" : "sfx_veteran_rankup", -5.5f, 0.45f, 0.05f);
                        }
                        else if (_xenoMode)
                        {
                            bool isCmdrPromo = ev.Text.Contains("Commander") || ev.Text.Contains("Cmdr") || ev.Text.Contains("Sovereign") || ev.Text.Contains("Hive Marshal");
                            bool isCompanyFormed = ev.Text.StartsWith("Formed ", StringComparison.Ordinal);
                            PlayThrottled("sfx_hivemind_pulse", -5.5f, 0.30f, 0.04f);
                            PlayThrottled(isCmdrPromo ? "sfx_cerebrate_call" : "sfx_xeno_ravager_roar", -6.5f, 0.35f, 0.06f);
                            PlayVoiceId(isCmdrPromo ? "hivemind_tier_up"
                                : (isCompanyFormed ? PickVoice("cerebrate_select", "cerebrate_select_1") : "hivemind_evo_done"), -0.8f, priority: 1);
                        }
                        else
                        {
                            PlayThrottled("sfx_promote", -5f, 0.30f, 0.03f);
                            PlayVoiceId(ev.Text.Contains("Commander") || ev.Text.Contains("Cmdr") ? "officer_ready_cmdr" : "officer_ready_lt", -1f, priority: 1);
                        }
                        break;
                    case SimEventKind.OrderIssued:
                        if (ev.Text is "XENO_BURROW" or "XENO_UNBURROW")
                        {
                            if (IsHeard(ev))
                            {
                                float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                                if (!culled || ev.Faction == LocalFaction)
                                    PlayThrottled("sfx_lurker_burrow", (ev.Faction == LocalFaction ? -5.5f : -7.5f + spDb), 0.18f, 0.06f);
                            }
                        }
                        else if (ev.Text == "BOSS_TELEGRAPH_WARN")
                        {
                            if (IsHeard(ev) && (!cameraWorldPos.HasValue || Vec2.Distance(cameraWorldPos.Value, ev.Position) <= 1400f))
                                PlayThrottled("sfx_boss_telegraph_warn", -4.5f, 1.2f, 0.04f);
                        }
                        else if (ev.Text == "CONSUMABLE_USED")
                        {
                            if (IsHeard(ev))
                            {
                                float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                                if (!culled || ev.Faction == LocalFaction)
                                    PlayThrottled("sfx_consumable_use", (ev.Faction == LocalFaction ? -5.0f : -7.5f + spDb), 0.25f, 0.04f);
                            }
                        }
                        else if (ev.Text.Contains("Bombard Ground") && ev.Faction == LocalFaction && !_xenoMode)
                            PlayVoiceId("herald_bombard_ready", -0.5f);
                        else if (ev.Text == "WORKER_IDLE_BUILDER" && ev.Faction == LocalFaction)
                            PlayThrottled("sfx_tactical_ping", -14.0f, 4.0f, 0.02f);
                        else if (ev.Text == "ORE_DEPLETED" && ev.Faction == LocalFaction)
                        {
                            PlayThrottled("sfx_resource_depleted", -5.5f, 8.0f, 0.02f);
                            PlayHeraldVoice("ore_depleted");
                        }
                        else if (ev.Text == "RELIC_DROPPED" && ev.Faction == LocalFaction)
                            Play("sfx_relic_pickup", -8.0f, 0.72f);
                        else if (ev.Text.StartsWith("Tutorial ", StringComparison.Ordinal) && ev.Faction == LocalFaction)
                            PlayThrottled("sfx_upgrade_complete", -6.0f, 0.5f, 0.03f);
                        else if (ev.Text == "TIMBER_DEPLETED" && ev.Faction == LocalFaction)
                        {
                            PlayThrottled("sfx_resource_depleted", -6.0f, 8.0f, 0.03f);
                            if (_xenoMode) PlayThrottled("sfx_hivemind_pulse", -8.0f, 8.0f, 0.04f);
                            else PlayHeraldVoice("timber_depleted");
                        }
                        else if (ev.Text.StartsWith("GUARDIAN_SEAL", StringComparison.Ordinal))
                            PlayThrottled(_xenoMode ? "sfx_xeno_hive_thrum" : "sfx_mage_shield", -5.5f, 1.5f, 0.04f);
                        else if (ev.Text.StartsWith("SUPPLY_CACHE|", StringComparison.Ordinal))
                            PlayThrottled(_xenoMode ? "sfx_hivemind_pulse" : "sfx_relic_pickup", -5.5f, 1.5f, 0.03f);
                        else if (ev.Text.StartsWith("RELIC STORM:", StringComparison.Ordinal))
                        {
                            PlayThrottled("sfx_relic_pickup", -4.5f, 1.5f, 0.03f);
                            PlayThrottled("sfx_war_blessing", -6.5f, 1.5f, 0.04f);
                        }
                        else if (ev.Text.StartsWith("SURVIVAL_BOSS"))
                        {
                            PlayThrottled(_xenoMode ? "sfx_xeno_ravager_roar" : "sfx_boss_telegraph_warn", -4.0f, 2.0f, 0.03f);
                            PlayHeraldVoice("survival_boss");
                        }
                        else if (ev.Text.StartsWith("SURVIVAL_WAVE"))
                        {
                            PlayThrottled(_xenoMode ? "sfx_cerebrate_call" : "sfx_commander_horn", -6.0f, 2.0f, 0.03f);
                            PlayHeraldVoice("survival_wave");
                        }
                        else if (ev.Text == "TUTORIAL_WELCOME" && !_xenoMode)
                            PlayVoiceId("herald_tutorial_welcome", -0.5f);
                        else if (ev.Faction == FactionId.Enemy && !string.IsNullOrEmpty(ev.Text)
                            && (ev.Text.StartsWith("ALERT:", StringComparison.Ordinal)
                                || ev.Text.StartsWith("WAVE ", StringComparison.Ordinal)
                                || ev.Text.Contains("RAID:", StringComparison.Ordinal)
                                || ev.Text.StartsWith("FORSAKEN VANGUARD:", StringComparison.Ordinal)))
                        {
                            bool xenoRaidAlert = ev.Text.Contains("Xeno", StringComparison.OrdinalIgnoreCase)
                                || ev.Text.Contains("HIVE", StringComparison.OrdinalIgnoreCase)
                                || ev.Text.Contains("Vex'ara", StringComparison.OrdinalIgnoreCase)
                                || ev.Text.Contains("Krax'thul", StringComparison.OrdinalIgnoreCase);
                            PlayThrottled(xenoRaidAlert ? "sfx_cerebrate_call" : "sfx_commander_horn", -5.5f, 3.5f, 0.04f);
                            PlayThrottled("sfx_alert", -8.0f, 3.5f, 0.03f);
                        }
                        break;
                    case SimEventKind.UpgradeComplete:
                        if (ev.Faction != LocalFaction) break;
                        if (_xenoMode)
                        {
                            PlayThrottled("sfx_hivemind_evo_done", -5.5f, 0.35f, 0.03f);
                            bool isTier = ev.Text.Contains("Lair") || ev.Text.Contains("Apex");
                            PlayVoiceId(isTier ? "hivemind_tier_up" : "hivemind_evo_done", -0.5f);
                        }
                        else
                        {
                            PlayThrottled("sfx_upgrade_complete", -5f, 0.30f, 0.03f);
                            PlayHeraldVoice("upgrade_done");
                        }
                        break;
                    case SimEventKind.HeroAscended:
                        if (ev.Text.StartsWith("BOSS SLAIN!", StringComparison.Ordinal))
                        {
                            PlayThrottled("sfx_stinger_boss_slain", -3.0f, 2.0f, 0.02f);
                            if (_clock - _lastBossSlainVoiceTime >= 2.5f)
                            {
                                _lastBossSlainVoiceTime = _clock;
                                PlayVoiceId(_xenoMode ? "hivemind_boss_slain" : "herald_boss_slain", -0.5f, priority: 2);
                            }
                        }
                        else if (ev.Text.StartsWith("BONUS COMPLETE:", StringComparison.Ordinal))
                        {
                            PlayThrottled(_xenoMode ? "sfx_hivemind_pulse" : "sfx_war_blessing", -3.5f, 0.5f, 0.03f);
                            PlayThrottled(_xenoMode ? "sfx_xeno_ravager_roar" : "sfx_commander_horn", -4.5f, 0.5f, 0.03f);
                        }
                        else if (ev.Text.StartsWith("DAWN RELIEF:", StringComparison.Ordinal) || ev.Text.StartsWith("APEX RELIEF:", StringComparison.Ordinal))
                        {
                            PlayThrottled(_xenoMode ? "sfx_cerebrate_call" : "sfx_commander_horn", -4.0f, 0.5f, 0.03f);
                            PlayVoiceId(_xenoMode ? "hivemind_tier_up" : "officer_cast_banner", -0.5f, priority: 2);
                        }
                        else if (ev.Faction == LocalFaction && _xenoMode)
                        {
                            PlayThrottled("sfx_cerebrate_call", -4.5f, 0.40f, 0.04f);
                            PlayThrottled("sfx_xeno_ravager_roar", -6.0f, 0.40f, 0.05f);
                            PlayHeraldVoice("hero_ascended");
                        }
                        else if (ev.Faction != LocalFaction && ev.Text.Contains("AWAKENS"))
                        {
                            PlayThrottled("sfx_cerebrate_call", -5.0f, 0.45f, 0.05f);
                            PlayThrottled("sfx_xeno_ravager_roar", -6.0f, 0.45f, 0.06f);
                        }
                        else if (ev.Faction != LocalFaction && ev.Text.Contains("DREADLORD"))
                        {
                            PlayThrottled("sfx_hero_ascend", -4f, 0.40f, 0.03f);
                            PlayDreadlordTaunt();
                        }
                        else if (ev.Faction == LocalFaction)
                        {
                            PlayThrottled("sfx_hero_ascend", -4f, 0.40f, 0.03f);
                            {
                                string hv = ev.Text.Contains("Archmage") ? "hero_archmage_ready"
                                    : ev.Text.Contains("Shadowstalker") ? "hero_shadowstalker_ready"
                                    : ev.Text.Contains("Warlord") ? "hero_warlord_ready"
                                    : "";
                                if (!string.IsNullOrEmpty(hv) && HasVoiceClip(hv)) PlayVoiceId(hv, -0.5f, priority: 1);
                                else PlayHeraldVoice("hero_ascended");
                            }
                        }
                        break;
                    case SimEventKind.HeroAbilityCast:
                        if (ev.Text == "CALL_TO_ARMS!")
                        {
                            if (IsHeard(ev))
                            {
                                float bellSpDb = ev.Faction == LocalFaction ? 0f : SpatialDbOffset(ev.Position, cameraWorldPos, out bool bellCulled) - (bellCulled ? 100f : 0f);
                                if (ev.Faction == LocalFaction || bellSpDb > -50f)
                                    PlayThrottled("sfx_militia_bell", -3.0f + bellSpDb, 0.50f, 0.03f);
                            }
                            if (ev.Faction == LocalFaction) PlayHeraldVoice("militia_bell");
                            break;
                        }
                        if (ev.Text == "RELAY_CAPTURED!")
                        {
                            if (ev.Faction == LocalFaction)
                            {
                                PlayThrottled("sfx_relay_capture", -3.5f, 0.50f, 0.03f);
                                PlayVoiceId(_xenoMode ? "hivemind_relay_captured" : "herald_shrine_captured", -0.5f);
                            }
                            else
                            {
                                PlayThrottled(_xenoMode ? "sfx_hivemind_under_attack" : "sfx_alert", -5.5f, 1.0f, 0.02f);
                                PlayThrottled(_xenoMode ? "sfx_cerebrate_call" : "sfx_commander_horn", -7.5f, 1.5f, 0.04f);
                            }
                            break;
                        }
                        if (ev.Text == "CREEP_NODE!")
                        {
                            if (IsHeard(ev))
                            {
                                float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                                if (!culled || ev.Faction == LocalFaction)
                                    PlayThrottled("sfx_creep_node", (ev.Faction == LocalFaction ? -4.5f : -7.5f + spDb), 0.8f, 0.06f);
                            }
                            if (ev.Faction == LocalFaction && _xenoMode) PlayVoiceId("hivemind_creep_node", -0.8f);
                            break;
                        }
                        if (ev.Text.StartsWith("BLESSING:", StringComparison.Ordinal))
                        {
                            PlayThrottled("sfx_war_blessing", -3.5f, 0.50f, 0.03f);
                            if (ev.Faction == LocalFaction) PlayHeraldVoice("blessing");
                            break;
                        }
                        if (!IsHeard(ev)) break;
                        bool isMacroCast = ev.Text.Contains("INJECT_LARVA") || ev.Text.Contains("TRANSFUSE") || ev.Text.Contains("CREEP_NODE");
                        if (!isMacroCast)
                            _combatHeat = Math.Min(1f, _combatHeat + 0.35f);
                        float castSpDb = ev.Faction == LocalFaction ? 0f : SpatialDbOffset(ev.Position, cameraWorldPos, out bool castCulled) - (castCulled ? 100f : 0f);
                        if (ev.Faction != LocalFaction && castSpDb < -50f) break;
                        if (ev.Text.Contains("WARHORN") || ev.Text.Contains("WAR_BANNER") || ev.Text.Contains("CALL BANNER") || ev.Text.Contains("RALLY"))
                            PlayThrottled((ev.Text.Contains("HIVE_") || (_xenoMode && ev.Faction == LocalFaction)) ? "sfx_cerebrate_call" : "sfx_commander_horn", -4.0f + castSpDb, 0.35f, 0.03f);
                        else if (ev.Text.Contains("ARCHON_SLAM") || ev.Text.Contains("CHITIN_SLAM") || ev.Text.Contains("QUAKE_SLAM") || ev.Text.Contains("MOLTEN_SLAM"))
                            PlayThrottled("sfx_champion_slam", -4.5f + castSpDb, 0.25f, 0.04f);
                        else if (ev.Text.Contains("HOLY_SMITE"))
                        {
                            PlayThrottled("sfx_heal", -7.5f + castSpDb, 0.22f, 0.04f);
                            PlayThrottled("sfx_arcane_cast", -6.5f + castSpDb, 0.22f, 0.04f);
                        }
                        else if (ev.Text.Contains("ASTRAL_STORM"))
                            PlayThrottled("sfx_frost_cast", -5.0f + castSpDb, 0.25f, 0.04f);
                        else if (ev.Text.Contains("BILE_NOVA") || ev.Text.Contains("BROODLINGS") || ev.Text.Contains("HIVE_CALL")
                            || ev.Text.Contains("ACID_VOLLEY") || ev.Text.Contains("GLAIVE_STORM") || ev.Text.Contains("PSIONIC_BILE")
                            || ev.Text.Contains("APEX FRENZY") || ev.Text.Contains("PLAGUE CLOUD") || ev.Text.Contains("BROOD SURGE") || ev.Text.Contains("SWARM CALL"))
                            PlayThrottled("sfx_cerebrate_call", -4.5f + castSpDb, 0.30f, 0.05f);
                        else if (ev.Text.Contains("TECTONIC_GORE"))
                            PlayThrottled("sfx_champion_slam", -3.5f + castSpDb, 0.30f, 0.04f);
                        else if (ev.Text.Contains("TRANSFUSE") || ev.Text.Contains("INJECT_LARVA") || ev.Text.Contains("HIVE_PULSE") || ev.Text.Contains("CREEP_NODE"))
                            PlayThrottled("sfx_hivemind_pulse", -5.5f + castSpDb, 0.30f, 0.05f);
                        else if (ev.Text.Contains("METEOR") || ev.Text.Contains("IGNITE") || ev.Text.Contains("MAGMA_NOVA"))
                            PlayThrottled("sfx_mage_fireball", -4.5f + castSpDb, 0.25f, 0.04f);
                        else if (ev.Text.Contains("FIREBREATH"))
                            PlayThrottled("sfx_dragon_fire", -9.0f + castSpDb, 0.35f, 0.07f);
                        else if (ev.Text == "SUNFIRE_HIT")
                        {
                            float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                            if (!culled) PlayThrottled("sfx_mage_fireball", -8.5f + spDb, 0.18f, 0.08f);
                        }
                        else if (ev.Text.Contains("TOWN_PORTAL") || ev.Text.Contains("WARD_SCROLL"))
                        {
                            // Handled by CONSUMABLE_USED SFX (avoid double-firing sfx_hero_skill)
                        }
                        else
                            PlayThrottled(ev.Text.Contains("ULT") ? "sfx_hero_ult" : "sfx_hero_skill", (ev.Text.Contains("ULT") ? -3f : -6f) + castSpDb, 0.25f, 0.04f);

                        if (ev.Faction == LocalFaction && _clock - _lastVoiceTime > 1.0f)
                        {
                            if (_xenoMode)
                            {
                                if (ev.Text.Contains("TECTONIC_GORE"))
                                    PlayVoiceId(PickVoice("leviathan_attack", "leviathan_attack_1"), -0.4f);
                                else if (ev.Text.Contains("TRANSFUSE") || ev.Text.Contains("INJECT_LARVA") || ev.Text.Contains("CREEP_NODE"))
                                    PlayVoiceId(PickVoice("broodqueen_select", "broodqueen_select_1"), -0.6f);
                                else if (ev.Text.Contains("BROODLINGS") || ev.Text.Contains("HIVE_CALL")
                                    || ev.Text.Contains("APEX FRENZY") || ev.Text.Contains("PLAGUE CLOUD")
                                    || ev.Text.Contains("BROOD SURGE") || ev.Text.Contains("SWARM CALL")
                                    || ev.Text.Contains("CALL BANNER") || ev.Text.Contains("WAR_BANNER")
                                    || ev.Text.Contains("AVATAR") || ev.Text.Contains("BARRAGE") || ev.Text.Contains("STARFALL"))
                                    PlayVoiceId("cerebrate_cast_swarm", -0.5f);
                                else if (ev.Text.Contains("BILE_NOVA") || ev.Text.Contains("HIVE_PULSE")
                                    || ev.Text.Contains("CHITIN_SLAM") || ev.Text.Contains("ACID_VOLLEY")
                                    || ev.Text.Contains("GLAIVE_STORM") || ev.Text.Contains("PSIONIC_BILE")
                                    || ev.Text.Contains("RALLY") || ev.Text.Contains("WARHORN")
                                    || ev.Text.Contains("VOLLEY") || ev.Text.Contains("CLEAVE") || ev.Text.Contains("NOVA"))
                                    PlayVoiceId("cerebrate_cast_nova", -0.5f);
                            }
                            else
                            {
                                if (ev.Text.Contains("AVATAR")) PlayVoiceId("hero_warlord_ult", 0f);
                                else if (ev.Text.Contains("CLEAVE")) PlayVoiceId("hero_warlord_skill", -0.5f);
                                else if (ev.Text.Contains("BARRAGE")) PlayVoiceId("hero_shadowstalker_ult", 0f);
                                else if (ev.Text.Contains("VOLLEY") && !ev.Text.Contains("ACID_VOLLEY")) PlayVoiceId("hero_shadowstalker_skill", -0.5f);
                                else if (ev.Text.Contains("STARFALL")) PlayVoiceId("hero_archmage_ult", 0f);
                                else if (ev.Text.Contains("NOVA") && !ev.Text.Contains("BILE_NOVA") && !ev.Text.Contains("MAGMA_NOVA")) PlayVoiceId("hero_archmage_skill", -0.5f);
                                else if (ev.Text.Contains("RALLY")) PlayVoiceId("officer_cast_warcry", -0.5f);
                                else if (ev.Text.Contains("CALL BANNER")) PlayVoiceId("officer_cast_banner", -0.5f);
                                else if (ev.Text.Contains("ARCHON_SLAM")) PlayVoiceId("champion_cast_slam", -0.5f);
                                else if (ev.Text.Contains("ASTRAL_STORM")) PlayVoiceId("champion_cast_storm", -0.5f);
                                else if (ev.Text.Contains("WARHORN")) PlayVoiceId("officer_cast_warcry", -0.5f);
                                else if (ev.Text.Contains("WAR_BANNER")) PlayVoiceId("officer_cast_banner", -0.5f);
                                else if (ev.Text.Contains("HOLY_SMITE")) PlayVoiceId("templar_cast_smite", -0.5f);
                            }
                        }
                        else if (ev.Faction != LocalFaction && ev.Faction != FactionId.Neutral && _clock - _lastDreadlordVoiceTime > 14f && _clock - _lastVoiceTime > 2.0f
                            && (!cameraWorldPos.HasValue || Vec2.Distance(cameraWorldPos.Value, ev.Position) <= 950f)
                            && (ev.Text.Contains("AVATAR") || ev.Text.Contains("CLEAVE") || ev.Text.Contains("BARRAGE") || ev.Text.Contains("STARFALL") || ev.Text.Contains("NOVA")
                                || ev.Text.Contains("RALLY") || ev.Text.Contains("CALL BANNER") || ev.Text.Contains("CHITIN_SLAM")
                                || ev.Text.Contains("ACID_VOLLEY") || ev.Text.Contains("GLAIVE_STORM") || ev.Text.Contains("PSIONIC_BILE")
                                || ev.Text.Contains("APEX FRENZY") || ev.Text.Contains("PLAGUE CLOUD") || ev.Text.Contains("BROOD SURGE") || ev.Text.Contains("SWARM CALL")))
                        {
                            _lastDreadlordVoiceTime = _clock;
                            bool isEnemyXenoCast = ev.Text.Contains("CHITIN_SLAM") || ev.Text.Contains("ACID_VOLLEY")
                                || ev.Text.Contains("GLAIVE_STORM") || ev.Text.Contains("PSIONIC_BILE")
                                || ev.Text.Contains("APEX FRENZY") || ev.Text.Contains("PLAGUE CLOUD")
                                || ev.Text.Contains("BROOD SURGE") || ev.Text.Contains("SWARM CALL")
                                || ev.Text.Contains("BILE_NOVA");
                            if (isEnemyXenoCast)
                            {
                                bool isUlt = ev.Text.Contains("APEX FRENZY") || ev.Text.Contains("PLAGUE CLOUD")
                                    || ev.Text.Contains("BROOD SURGE") || ev.Text.Contains("SWARM CALL");
                                PlayVoiceId(isUlt ? "cerebrate_cast_swarm" : "cerebrate_cast_nova", -0.8f);
                            }
                            else
                            {
                                string dlLine = ev.Text.Contains("AVATAR") || ev.Text.Contains("STARFALL") || ev.Text.Contains("BARRAGE") || ev.Text.Contains("CALL BANNER")
                                    ? "dreadlord_skill_1"
                                    : (ev.Text.Contains("CLEAVE") || ev.Text.Contains("SOUL_CLEAVE") ? "dreadlord_attack_1" : "dreadlord_move_1");
                                PlayVoiceId(dlLine, -0.8f);
                            }
                        }
                        break;
                    case SimEventKind.HeroLevelUp:
                        if (ev.Faction == LocalFaction) Play(_xenoMode ? "sfx_hivemind_evo_done" : "sfx_hero_levelup", -4.5f);
                        break;
                    case SimEventKind.RelicCollected:
                        if (ev.Faction == LocalFaction)
                        {
                            Play("sfx_relic_pickup", -4f);
                            if (ev.Value > 0.5f)
                            {
                                PlayThrottled(_xenoMode ? "sfx_hivemind_pulse" : "sfx_war_blessing", -4.5f, 0.6f, 0.03f);
                                PlayThrottled("sfx_heal", -7.5f, 0.6f, 0.04f);
                            }
                        }
                        break;
                    case SimEventKind.SquadOrder:
                        if (ev.Faction == LocalFaction)
                            PlayThrottled(_xenoMode ? "sfx_hivemind_pulse" : "sfx_order_move", _xenoMode ? -11f : -8f, 0.15f, 0.05f);
                        break;
                    case SimEventKind.CommanderOrder:
                        if (ev.Faction != LocalFaction) break;
                        if (_xenoMode)
                        {
                            PlayThrottled("sfx_cerebrate_call", -5.0f, 0.30f, 0.04f);
                            if (ev.Text.Contains("Promoted"))
                                PlayVoiceId("hivemind_tier_up", -0.6f, priority: 1);
                            else if (ev.Text.Contains("Assault"))
                                PlayVoiceId("cerebrate_cast_swarm", -0.8f, priority: 1);
                            else if (ev.Text.Contains("Defend"))
                                PlayVoiceId(PickVoice("cerebrate_select", "cerebrate_select_1"), -0.8f, priority: 1);
                            else if (ev.Text.Contains("Expand"))
                                PlayVoiceId(PickVoice("cerebrate_move", "cerebrate_move"), -0.8f, priority: 1);
                            else
                                PlayVoiceId(PickVoice("cerebrate_attack", "cerebrate_attack"), -0.8f, priority: 1);
                        }
                        else
                        {
                            PlayThrottled("sfx_commander_directive", -6f, 0.30f, 0.03f);
                            string dirVoice = ev.Text.Contains("Promoted") ? "officer_ready_cmdr"
                                : ev.Text.Contains("Assault") ? "officer_order_assault"
                                : ev.Text.Contains("Defend") ? "officer_order_hold"
                                : ev.Text.Contains("Expand") ? "officer_order_move"
                                : "officer_order_hunt";
                            PlayVoiceId(PickVoice(dirVoice, dirVoice), -1f, priority: 1);
                        }
                        break;
                    case SimEventKind.UnderAttack:
                        if (ev.Faction != LocalFaction) break;
                        _combatHeat = Math.Min(1f, _combatHeat + 0.45f);
                        PlayThrottled(_xenoMode ? "sfx_hivemind_under_attack" : "sfx_alert", _xenoMode ? -6.5f : -5f, 2.2f, 0.0f);
                        var alertCat = (AlertCategory)Math.Clamp((int)MathF.Round(ev.Value), 0, 5);
                        if (alertCat == AlertCategory.Army && cameraWorldPos.HasValue && Vec2.Distance(cameraWorldPos.Value, ev.Position) < 420f)
                            break;
                        int ci = (int)alertCat;
                        float catCd = alertCat switch
                        {
                            AlertCategory.Keep or AlertCategory.Hero => 8f,
                            AlertCategory.Army => 16f,
                            _ => 12f
                        };
                        bool urgent = alertCat is AlertCategory.Keep or AlertCategory.Hero;
                        if (_clock - _lastAlertVoiceAt[ci] >= catCd && (urgent || _clock - _lastHeraldAttackTime >= 3.2f))
                        {
                            _lastAlertVoiceAt[ci] = _clock;
                            _lastHeraldAttackTime = _clock;
                            string voiceKey = alertCat switch
                            {
                                AlertCategory.Keep => "keep_attack",
                                AlertCategory.Expansion => "expansion_attack",
                                AlertCategory.Workers => "workers_attack",
                                AlertCategory.Hero => "hero_danger",
                                AlertCategory.Army => "army_attack",
                                _ => "base_attack"
                            };
                            PlayHeraldVoice(voiceKey);
                        }
                        break;
                    case SimEventKind.UnitDied:
                        if (IsHeard(ev)) _combatHeat = Math.Min(1f, _combatHeat + 0.16f);
                        {
                            float spDb = SpatialDbOffset(ev.Position, cameraWorldPos, out bool culled);
                            bool parsedMeta = false;
                            UnitType diedType = UnitType.Footman;
                            HeroLineage diedLin = HeroLineage.None;
                            bool hasKillerFaction = false;
                            FactionId killerFaction = FactionId.Neutral;
                            if (!string.IsNullOrEmpty(ev.Text))
                            {
                                var dp = ev.Text.Split('|');
                                if (dp.Length >= 3 && int.TryParse(dp[0], out int dui) && int.TryParse(dp[2], out int dli))
                                {
                                    parsedMeta = true;
                                    diedType = (UnitType)dui;
                                    diedLin = (HeroLineage)dli;
                                    if (dp.Length >= 6 && int.TryParse(dp[5], out int kfi))
                                    {
                                        hasKillerFaction = true;
                                        killerFaction = (FactionId)kfi;
                                    }
                                }
                            }
                            if (!culled && IsHeard(ev))
                            {
                                string deathSfx;
                                float deathDb;
                                float deathCd = 0.16f;
                                if (parsedMeta)
                                {
                                    bool isXenoDeath = parsedMeta && GameCatalog.GetUnit(diedType).IsXeno;
                                    if (diedType is UnitType.Ballista or UnitType.Catapult)
                                    { deathSfx = "sfx_building_destroy"; deathDb = -8.5f; deathCd = 0.28f; }
                                    else if (diedType is UnitType.Dragon or UnitType.EmberDrake)
                                    { deathSfx = "sfx_dragon_roar"; deathDb = -6.0f; deathCd = 0.35f; }
                                    else if (diedType is UnitType.ForestGolem or UnitType.MagmaBehemoth or UnitType.BoneColossus)
                                    { deathSfx = "sfx_champion_slam"; deathDb = -6.5f; deathCd = 0.30f; }
                                    else if (diedType == UnitType.BileBomber)
                                    { deathSfx = "sfx_bile_explode"; deathDb = -8.0f; deathCd = 0.20f; }
                                    else if (diedType is UnitType.Ravager or UnitType.HiveLeviathan or UnitType.BroodQueen or UnitType.Broodlord)
                                    { deathSfx = "sfx_xeno_ravager_roar"; deathDb = -7.5f; deathCd = 0.28f; }
                                    else if (isXenoDeath)
                                    { deathSfx = "sfx_xeno_screech"; deathDb = -11.5f; }
                                    else
                                    { deathSfx = "sfx_unit_die"; deathDb = -10.0f; }
                                }
                                else
                                {
                                    deathSfx = "sfx_unit_die";
                                    deathDb = -10.0f;
                                }
                                PlayThrottled(deathSfx, deathDb + spDb, deathCd, 0.12f);
                            }
                            if (parsedMeta)
                            {
                                if (SimulationWorld.IsNeutralBoss(diedType) && (hasKillerFaction ? killerFaction == LocalFaction : IsHeard(ev)))
                                {
                                    PlayThrottled("sfx_stinger_boss_slain", -3.0f, 2.0f, 0.02f);
                                    if (_clock - _lastBossSlainVoiceTime >= 2.5f)
                                    {
                                        _lastBossSlainVoiceTime = _clock;
                                        PlayVoiceId(_xenoMode ? "hivemind_boss_slain" : "herald_boss_slain", -0.5f, priority: 2);
                                    }
                                }
                                else if (diedLin != HeroLineage.None && ev.Faction == LocalFaction)
                                {
                                    PlayThrottled("sfx_stinger_hero_fallen", -3.5f, 3.0f, 0.02f);
                                    PlayVoiceId(_xenoMode ? "hivemind_hero_fallen" : "herald_hero_fallen", -0.5f, priority: 2);
                                }
                            }
                        }
                        break;
                    case SimEventKind.ObjectiveUpdated:
                        {
                            string objTxt = ev.Text ?? "";
                            if (objTxt.Contains("GARRISON RESCUED", StringComparison.OrdinalIgnoreCase)
                                || objTxt.Contains("CONVOY ARRIVED", StringComparison.OrdinalIgnoreCase)
                                || objTxt.Contains("REINFORCEMENTS", StringComparison.OrdinalIgnoreCase))
                            {
                                PlayThrottled(_xenoMode ? "sfx_hivemind_pulse" : "sfx_war_blessing", -3.2f, 0.8f, 0.02f);
                                if (!_xenoMode) PlayThrottled("sfx_commander_horn", -5.5f, 1.2f, 0.03f);
                            }
                            else if (objTxt.Contains("ELIMINATE", StringComparison.OrdinalIgnoreCase))
                            {
                                PlayThrottled("sfx_boss_telegraph_warn", -3.5f, 1.0f, 0.03f);
                                PlayThrottled(_xenoMode ? "sfx_xeno_ravager_roar" : "sfx_commander_horn", -5.0f, 1.2f, 0.03f);
                            }
                            else if (objTxt.Contains("WARD SHIELD", StringComparison.OrdinalIgnoreCase)
                                || objTxt.Contains("SHATTER", StringComparison.OrdinalIgnoreCase))
                            {
                                PlayThrottled(_xenoMode ? "sfx_xeno_hive_thrum" : "sfx_mage_shield", -3.8f, 0.8f, 0.03f);
                            }
                            else if (objTxt.Contains("RESCUE", StringComparison.OrdinalIgnoreCase))
                            {
                                PlayThrottled("sfx_tactical_ping", -4.5f, 0.8f, 0.02f);
                            }
                            else
                            {
                                PlayThrottled(_xenoMode ? "sfx_hivemind_pulse" : "sfx_relay_capture", -4.2f, 0.6f, 0.02f);
                            }
                        }
                        break;
                    case SimEventKind.MatchEnded:
                        if (_xenoMode)
                        {
                            if (ev.Faction == LocalFaction) Play("sfx_hivemind_victory", -6.5f);
                            else Play("sfx_xeno_hive_thrum", -4.0f, 0.72f);
                        }
                        else
                            Play(ev.Faction == LocalFaction ? "sfx_victory" : "sfx_defeat", -4f);
                        if (!(suppressVictoryVoice && ev.Faction == LocalFaction))
                            PlayHeraldVoice(ev.Faction == LocalFaction ? "victory" : "defeat");
                        break;
                }
            }
        }

        public void PlayError()
        {
            if (_lastPlayedAt.TryGetValue("__ui_err", out float prev) && _clock - prev < 0.22f) return;
            _lastPlayedAt["__ui_err"] = _clock;
            Play(_xenoMode ? "sfx_xeno_chitter" : "sfx_tactical_ping", _xenoMode ? -10.5f : -9.0f, _xenoMode ? 0.66f : 0.68f);
        }

        public void PlaySelectUnit() => PlayThrottled(_xenoMode ? "sfx_xeno_chitter" : "sfx_select_unit", _xenoMode ? -12.5f : -10f, 0.06f, 0.04f);
        public void PlaySelectBuilding(BuildingType? type = null)
        {
            PlayThrottled(_xenoMode ? "sfx_xeno_hive_thrum" : "sfx_select_building", _xenoMode ? -12.0f : -10f, 0.06f, 0.03f);
            if (!type.HasValue) return;
            switch (type.Value)
            {
                case BuildingType.Blacksmith:
                case BuildingType.SiegeWorkshop:
                    PlayThrottled("sfx_build_hammer", -16.5f, 0.18f, 0.05f);
                    break;
                case BuildingType.ArcaneSanctum:
                case BuildingType.AltarOfLords:
                    PlayThrottled("sfx_mage_shield", -17.5f, 0.18f, 0.04f);
                    break;
                case BuildingType.DragonRoost:
                    PlayThrottled("sfx_dragon_fire", -18.5f, 0.22f, 0.05f);
                    break;
                case BuildingType.SpawningPool:
                case BuildingType.EvoChamber:
                case BuildingType.BroodPit:
                    PlayThrottled("sfx_xeno_bomber_bubble", -16.0f, 0.18f, 0.06f);
                    break;
                case BuildingType.BioSpire:
                case BuildingType.AbyssalDen:
                    PlayThrottled("sfx_xeno_wing_buzz", -16.5f, 0.18f, 0.06f);
                    break;
                case BuildingType.Overhive:
                    PlayThrottled("sfx_hivemind_pulse", -15.5f, 0.18f, 0.04f);
                    break;
            }
        }
        public void PlayOrderMove() => PlayThrottled(_xenoMode ? "sfx_hivemind_pulse" : "sfx_order_move", _xenoMode ? -11.0f : -8f, 0.12f, 0.04f);
        public void PlayOrderAttack() => PlayThrottled(_xenoMode ? "sfx_xeno_chitter" : "sfx_order_attack", _xenoMode ? -9.0f : -7f, 0.14f, 0.04f);
        public void PlayOrderHorn() => PlayOrderMove();
        public void PlayTacticalPing() => PlayThrottled("sfx_tactical_ping", -5.5f, 0.25f, 0.02f);
        public void PlayThunderStrike() => PlayThrottled("sfx_thunder", -5.0f, 3.0f, 0.08f);
        public void PlayBuildPlace() => Play(_xenoMode ? "sfx_xeno_morph" : "sfx_build_place", _xenoMode ? -7.0f : -8f);
        public void PlayBuildClick() => PlayBuildPlace();
        public void PlayUiClick() => PlayThrottled(_xenoMode ? "sfx_xeno_chitter" : "sfx_select_unit", _xenoMode ? -15.0f : -14f, 0.05f, 0.03f);
        public void PlayMerchantPurchase() => PlayThrottled("sfx_relic_pickup", -7.5f, 0.12f, 0.05f);
        public void PlayTalentUnlock() => PlayThrottled("sfx_upgrade_complete", -5.5f, 0.15f, 0.04f);
        public void PlayHowl()
        {
            if (IsWeb || _clips.ContainsKey("sfx_wonky_wolf_howl"))
                Play("sfx_wonky_wolf_howl", -2.5f);
            else
                Play("wolf_howl", -8f);
        }
        public void PlayNosePlop() => Play("nose_plop", -8f);

        // ---- CHARACTER & HERALD VOICE ENGINE ----

        public static string ResolveVoiceArchetype(UnitEntity u)
        {
            if (u.Spec.IsXeno)
            {
                return u.Type switch
                {
                    UnitType.BroodQueen => "broodqueen",
                    UnitType.HiveLeviathan => "leviathan",
                    _ => "cerebrate"
                };
            }
            if (u.IsHero)
            {
                return u.HeroLineage switch
                {
                    HeroLineage.Warlord => "hero_warlord",
                    HeroLineage.Shadowstalker => "hero_shadowstalker",
                    HeroLineage.Archmage => "hero_archmage",
                    HeroLineage.ApexBehemoth or HeroLineage.VenomMatriarch or HeroLineage.BroodSovereign or HeroLineage.ElderCerebrate => "cerebrate",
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
                UnitType.Berserker => "ironbreaker",
                UnitType.Crossbowman => "arbalest",
                UnitType.Warlock => "pyromancer",
                UnitType.GryphonRider => "griffin",
                UnitType.Catapult => "catapult",
                UnitType.Sapper => "sapper",
                UnitType.RoyalGuard => "royalguard",
                UnitType.VoidStinger => "cerebrate",
                _ => "footman"
            };
        }

        private static string GetCampaignHeroVoiceSlug(CampaignHeroId id) => id switch
        {
            CampaignHeroId.Aldric => "aldric",
            CampaignHeroId.Lyra => "lyra",
            CampaignHeroId.Bram => "bram",
            CampaignHeroId.Kael => "kael",
            CampaignHeroId.Kraxthul => "kraxthul",
            CampaignHeroId.Vexara => "vexara",
            _ => ""
        };

        private void PlayXenoCreatureBioCycle(UnitEntity u, string mode, int consecutiveClicks)
        {
            string sfxKey = $"xeno_bio_{u.Type}_{mode}";
            int idx = _voiceCycleIndex.TryGetValue(sfxKey, out int cur) ? cur : 0;
            _voiceCycleIndex[sfxKey] = (idx + 1) % 3;

            (string id, float pitch) pick = u.Type switch
            {
                UnitType.Ravager => mode == "attack"
                    ? (idx % 3) switch { 0 => ("sfx_xeno_ravager_roar", 0.94f), 1 => ("sfx_xeno_ravager_roar", 1.08f), _ => ("sfx_xeno_screech", 0.82f) }
                    : (idx % 3) switch { 0 => ("sfx_xeno_ravager_roar", 1.02f), 1 => ("sfx_xeno_chitter", 0.78f), _ => ("sfx_xeno_ravager_roar", 0.88f) },
                UnitType.SporeLurker => u.IsBurrowed
                    ? (idx % 3) switch { 0 => ("sfx_lurker_burrow", 0.95f), 1 => ("sfx_xeno_spitter_hiss", 0.84f), _ => ("sfx_lurker_burrow", 1.10f) }
                    : (idx % 3) switch { 0 => ("sfx_xeno_spitter_hiss", 0.88f), 1 => ("sfx_xeno_chitter", 0.82f), _ => ("sfx_lurker_burrow", 1.04f) },
                UnitType.AcidSpitter => mode == "attack"
                    ? (idx % 3) switch { 0 => ("sfx_xeno_acid_spit", 0.96f), 1 => ("sfx_xeno_spitter_hiss", 1.08f), _ => ("sfx_xeno_acid_spit", 1.12f) }
                    : (idx % 3) switch { 0 => ("sfx_xeno_spitter_hiss", 0.92f), 1 => ("sfx_xeno_chitter", 1.06f), _ => ("sfx_xeno_spitter_hiss", 1.10f) },
                UnitType.BileBomber => mode == "attack"
                    ? (idx % 3) switch { 0 => ("sfx_xeno_bomber_bubble", 1.05f), 1 => ("sfx_xeno_screech", 1.18f), _ => ("sfx_xeno_bomber_bubble", 0.88f) }
                    : (idx % 3) switch { 0 => ("sfx_xeno_bomber_bubble", 0.92f), 1 => ("sfx_xeno_chitter", 1.14f), _ => ("sfx_xeno_bomber_bubble", 1.12f) },
                UnitType.VoidStinger => mode == "attack"
                    ? (idx % 3) switch { 0 => ("sfx_xeno_screech", 1.32f), 1 => ("sfx_xeno_spitter_hiss", 1.36f), _ => ("sfx_xeno_wing_buzz", 1.28f) }
                    : (consecutiveClicks >= 3 ? ("sfx_xeno_screech", 1.38f + idx * 0.08f)
                        : (idx % 3) switch { 0 => ("sfx_xeno_wing_buzz", 1.30f), 1 => ("sfx_xeno_spitter_hiss", 1.26f), _ => ("sfx_xeno_chitter", 1.38f) }),
                UnitType.Mutalisk => mode == "attack"
                    ? (idx % 3) switch { 0 => ("sfx_xeno_screech", 1.16f), 1 => ("sfx_xeno_wing_buzz", 1.12f), _ => ("sfx_xeno_screech", 0.98f) }
                    : (idx % 3) switch { 0 => ("sfx_xeno_wing_buzz", 0.95f), 1 => ("sfx_xeno_wing_buzz", 1.14f), _ => ("sfx_xeno_chitter", 1.20f) },
                UnitType.Broodlord => mode == "attack"
                    ? (idx % 3) switch { 0 => ("sfx_xeno_ravager_roar", 0.72f), 1 => ("sfx_xeno_wing_buzz", 0.76f), _ => ("sfx_xeno_spitter_hiss", 0.70f) }
                    : (consecutiveClicks >= 3 ? ("sfx_xeno_ravager_roar", 0.68f + idx * 0.05f)
                        : (idx % 3) switch { 0 => ("sfx_xeno_wing_buzz", 0.74f), 1 => ("sfx_xeno_ravager_roar", 0.78f), _ => ("sfx_xeno_spitter_hiss", 0.72f) }),
                UnitType.HiveLeviathan => mode == "attack"
                    ? (idx % 3) switch { 0 => ("sfx_xeno_ravager_roar", 0.58f), 1 => ("sfx_xeno_ravager_roar", 0.66f), _ => ("sfx_xeno_screech", 0.60f) }
                    : (consecutiveClicks >= 3 ? ("sfx_xeno_ravager_roar", 0.56f + idx * 0.05f)
                        : (idx % 3) switch { 0 => ("sfx_xeno_ravager_roar", 0.62f), 1 => ("sfx_xeno_chitter", 0.64f), _ => ("sfx_xeno_ravager_roar", 0.70f) }),
                UnitType.Scytheling => mode == "attack"
                    ? (idx % 3) switch { 0 => ("sfx_xeno_screech", 1.04f), 1 => ("sfx_xeno_chitter", 1.18f), _ => ("sfx_xeno_screech", 1.22f) }
                    : (consecutiveClicks >= 3 ? ("sfx_xeno_screech", 1.06f + idx * 0.08f)
                        : (idx % 3) switch { 0 => ("sfx_xeno_chitter", 0.92f), 1 => ("sfx_xeno_chitter", 1.10f), _ => ("sfx_xeno_chitter", 1.26f) }),
                _ => mode == "attack"
                    ? (idx % 3) switch { 0 => ("sfx_xeno_screech", 0.96f), 1 => ("sfx_xeno_chitter", 0.88f), _ => ("sfx_xeno_chitter", 1.08f) }
                    : (consecutiveClicks >= 3 ? ("sfx_xeno_screech", 0.90f + idx * 0.07f)
                        : (idx % 3) switch { 0 => ("sfx_xeno_chitter", 0.86f), 1 => ("sfx_xeno_chitter", 1.00f), _ => ("sfx_xeno_chitter", 1.14f) }),
            };
            float minCd = mode == "attack" ? 0.35f : 0.22f;
            float vol = mode == "attack" ? -6.2f : -6.8f;
            if (_lastPlayedAt.TryGetValue(pick.id, out float prev) && _clock - prev < minCd) return;
            _lastPlayedAt[pick.id] = _clock;
            Play(pick.id, vol, pick.pitch * Jitter(0.03f));
        }

        private string PickPokeVoice(string key, int consecutiveClicks, string fallback)
        {
            if (VoicePoolMap.TryGetValue(key, out var pool) && pool.Length > 0)
                return pool[(Math.Max(0, consecutiveClicks - 4)) % pool.Length];
            return HasVoiceClip(key) ? key : (HasVoiceClip($"{key}_1") ? $"{key}_1" : fallback);
        }

        public void PlayUnitSelectVoice(UnitEntity u, int consecutiveClicks)
        {
            if (_clock - _lastVoiceTime < 0.22f) return;
            if (u.CampaignHeroId != CampaignHeroId.None)
            {
                string slug = GetCampaignHeroVoiceSlug(u.CampaignHeroId);
                string vid = consecutiveClicks >= 4
                    ? PickPokeVoice($"hero_camp_{slug}_poked", consecutiveClicks, $"hero_camp_{slug}_select")
                    : PickVoice($"hero_camp_{slug}_select", $"hero_camp_{slug}_select");
                if (HasVoiceClip(vid)) { _lastVoiceTime = _clock; PlayVoiceId(vid, -0.8f); return; }
            }
            if (u.Spec.IsXeno || _xenoMode)
            {
                if (u.Type == UnitType.BroodQueen)
                {
                    _lastVoiceTime = _clock;
                    PlayThrottled("sfx_xeno_screech", -10f, 0.45f, 0.08f);
                    string id = consecutiveClicks >= 4
                        ? PickPokeVoice("broodqueen_poked", consecutiveClicks, "broodqueen_poked_1")
                        : PickVoice("broodqueen_select", "broodqueen_select_1");
                    PlayVoiceId(id, -0.8f);
                }
                else if (u.Type == UnitType.HiveLeviathan)
                {
                    _lastVoiceTime = _clock;
                    PlayThrottled("sfx_xeno_ravager_roar", -7.5f, 0.55f, 0.10f);
                    string id = consecutiveClicks >= 4
                        ? PickPokeVoice("leviathan_poked", consecutiveClicks, "leviathan_poked_1")
                        : PickVoice("leviathan_select", "leviathan_select_1");
                    PlayVoiceId(id, -0.6f);
                }
                else if (u.Type == UnitType.Cerebrate || u.IsHero || u.IsCommander || u.IsLieutenant)
                {
                    PlayThrottled("sfx_cerebrate_call", -9.5f, 0.45f, 0.06f);
                    string id = consecutiveClicks >= 4
                        ? PickPokeVoice("cerebrate_poked", consecutiveClicks, "cerebrate_poked_1")
                        : PickVoice("cerebrate_select", "cerebrate_select_1");
                    PlayVoiceId(id, -1.0f);
                }
                else
                {
                    PlayXenoCreatureBioCycle(u, "select", consecutiveClicks);
                }
                return;
            }
            string arch = ResolveVoiceArchetype(u);
            if (consecutiveClicks >= 4)
            {
                string id = PickPokeVoice($"{arch}_poked", consecutiveClicks, $"{arch}_select_1");
                PlayVoiceId(id, -0.5f);
            }
            else
            {
                string id = PickVoice($"{arch}_select", $"{arch}_select_1");
                PlayVoiceId(id, -1.5f);
            }
        }

        public void PlayUnitOrderVoice(UnitEntity u, string action)
        {
            if (_clock - _lastOrderVoiceTime < 0.55f) return;
            _lastOrderVoiceTime = _clock;
            if (u.CampaignHeroId != CampaignHeroId.None)
            {
                string slug = GetCampaignHeroVoiceSlug(u.CampaignHeroId);
                string poolKey = action is "attack" or "siege" ? $"hero_camp_{slug}_attack" : $"hero_camp_{slug}_move";
                string vid = PickVoice(poolKey, poolKey);
                if (HasVoiceClip(vid)) { PlayVoiceId(vid, -0.8f); return; }
            }
            if (u.Spec.IsXeno || _xenoMode)
            {
                if (action == "warcry") { PlayVoiceId("cerebrate_cast_nova", -0.6f); return; }
                if (action == "banner") { PlayVoiceId("cerebrate_cast_swarm", -0.6f); return; }
                bool atk = action is "attack" or "siege";
                if (u.Type == UnitType.BroodQueen)
                {
                    PlayThrottled("sfx_xeno_screech", -10f, 0.55f, 0.08f);
                    PlayVoiceId(PickVoice(atk ? "broodqueen_attack" : "broodqueen_move", atk ? "broodqueen_attack_1" : "broodqueen_move"), -0.8f);
                }
                else if (u.Type == UnitType.HiveLeviathan)
                {
                    PlayThrottled("sfx_xeno_ravager_roar", -7.5f, 0.65f, 0.10f);
                    PlayVoiceId(PickVoice(atk ? "leviathan_attack" : "leviathan_move", atk ? "leviathan_attack_1" : "leviathan_move"), -0.6f);
                }
                else if (u.Type == UnitType.Cerebrate || u.IsHero || u.IsCommander || u.IsLieutenant)
                {
                    PlayThrottled("sfx_cerebrate_call", -10f, 0.65f, 0.07f);
                    PlayVoiceId(PickVoice(atk ? "cerebrate_attack" : "cerebrate_move", atk ? "cerebrate_attack" : "cerebrate_move"), -1.2f);
                }
                else
                {
                    PlayXenoCreatureBioCycle(u, atk ? "attack" : "move", 0);
                }
                return;
            }
            string arch = ResolveVoiceArchetype(u);
            string key = action switch
            {
                "timber" when arch == "peasant" => "peasant_order_timber",
                "ore" when arch == "peasant" => "peasant_order_ore",
                "build" when arch == "peasant" => "peasant_order_build",
                "repair" when arch == "peasant" => "peasant_order_repair",
                "train" when arch == "peasant" => "peasant_order_train",
                "mount" => arch switch
                {
                    "acolyte" => "acolyte_mount",
                    "footman" => "footman_mount",
                    "archer" => "archer_mount",
                    "templar" => "templar_mount",
                    "spellbow" => "spellbow_mount",
                    _ => "cavalry_ready"
                },
                "heal" when arch == "acolyte" => "acolyte_heal",
                "sunfire" => "acolyte_cast_sunfire",
                "ward" => "acolyte_cast_ward",
                "smite" => "templar_cast_smite",
                "slam" => "champion_cast_slam",
                "storm" => "champion_cast_storm",
                "warcry" => "officer_cast_warcry",
                "banner" => "officer_cast_banner",
                "hold" => arch == "officer" ? "officer_order_hold" : $"{arch}_select",
                "retreat" when arch == "officer" => "officer_order_retreat",
                "hunt" when arch == "officer" => "officer_order_hunt",
                "assault" when arch == "officer" => "officer_order_assault",
                "siege" => arch switch
                {
                    "ballista" => "ballista_siege",
                    "dragon" => "dragon_siege",
                    "footman" => "footman_siege",
                    "officer" => "officer_order_assault",
                    _ => $"{arch}_attack"
                },
                "attack" => arch == "officer" ? "officer_order_assault" : $"{arch}_attack",
                _ => arch switch
                {
                    "hero_warlord" => "hero_warlord_move",
                    "hero_shadowstalker" => "hero_shadowstalker_move",
                    "hero_archmage" => "hero_archmage_move",
                    "officer" => "officer_order_move",
                    _ => $"{arch}_move"
                }
            };
            string fallback = HasVoiceClip($"{arch}_move") ? $"{arch}_move" : $"{arch}_select_1";
            PlayVoiceId(PickVoice(key, fallback), -1.2f);
        }

        public void PlayHeraldVoice(string lineId)
        {
            if (lineId == "pop_full")
            {
                if (_clock - _lastPopFullTime < 6.0f) return;
                _lastPopFullTime = _clock;
                if (_xenoMode) PlayThrottled("sfx_hivemind_need_brood", -6.0f, 3.0f, 0.03f);
            }
            int prio = lineId is "keep_attack" or "hero_danger" or "hero_fallen" or "boss_slain" or "victory" or "defeat" or "survival_boss" ? 2 : 1;
            if (lineId == "base_attack")
            {
                string altKey = _xenoMode ? "hivemind_under_attack" : "herald_under_attack";
                string mainKey = _xenoMode ? "hivemind_base_attack" : "herald_base_attack";
                int idx = _voiceCycleIndex.TryGetValue("base_attack_alt", out int c) ? c : 0;
                _voiceCycleIndex["base_attack_alt"] = (idx + 1) & 1;
                string pick = (idx == 1 && HasVoiceClip(altKey)) ? altKey : mainKey;
                if (HasVoiceClip(pick)) PlayVoiceId(pick, -0.5f, priority: prio);
                return;
            }
            if (_xenoMode)
            {
                string hiveId = lineId == "upgrade_done" ? "hivemind_evo_done" : $"hivemind_{lineId}";
                if (HasVoiceClip(hiveId)) { PlayVoiceId(hiveId, -0.5f, priority: prio); return; }
                return;
            }
            PlayVoiceId($"herald_{lineId}", -0.5f, priority: prio);
        }

        public void PlayLoreVoice(string voiceId)
        {
            if (string.IsNullOrWhiteSpace(voiceId)) return;
            PlayVoiceId(voiceId, 0f, isNarration: true);
        }

        // Measured durations of all 33 cinematic voice clips (ensures WebAssembly subtitles never cut off before speech ends)
        private static readonly Dictionary<string, float> CineVoiceDurations = new(StringComparer.OrdinalIgnoreCase)
        {
            { "cine_aldric_m1_basics", 9.06f },
            { "cine_aldric_m1_intro", 5.70f },
            { "cine_aldric_m2_hold", 5.40f },
            { "cine_aldric_m6_reinforce", 4.90f },
            { "cine_aldric_m6_wings", 8.40f },
            { "cine_aldric_m7_finale", 6.90f },
            { "cine_aldric_x1_blight", 3.90f },
            { "cine_aldric_x5_dragons", 7.00f },
            { "cine_aldric_x7_laststand", 5.48f },
            { "cine_bram_m5_charge", 5.70f },
            { "cine_bram_m5_siege", 7.60f },
            { "cine_bram_x5_banter", 5.39f },
            { "cine_kael_m1_taunt", 6.60f },
            { "cine_kael_m2_taunt", 9.70f },
            { "cine_kael_m4_twist", 9.30f },
            { "cine_kael_m7_corrupted", 10.20f },
            { "cine_kael_x2_ally", 9.10f },
            { "cine_kraxthul_m3_root", 9.28f },
            { "cine_kraxthul_x1_awake", 12.42f },
            { "cine_kraxthul_x1_hatch", 14.95f },
            { "cine_kraxthul_x1_larva", 9.93f },
            { "cine_kraxthul_x2_push", 12.02f },
            { "cine_kraxthul_x3_relics", 10.35f },
            { "cine_kraxthul_x4_evo", 10.22f },
            { "cine_kraxthul_x5_dominion", 10.83f },
            { "cine_kraxthul_x6_relays", 11.40f },
            { "cine_kraxthul_x8_eclipse", 13.25f },
            { "cine_hivemind_x1_creep", 10.86f },
            { "cine_steward_m1_hovel", 5.91f },
            { "cine_aldric_m1_march", 5.97f },
            { "cine_aldric_m2_press", 4.72f },
            { "cine_bram_m3_dawn", 6.22f },
            { "cine_aldric_m4_sanctum", 5.55f },
            { "cine_lyra_m3_contact", 7.50f },
            { "cine_lyra_m4_seal", 6.70f },
            { "cine_lyra_m5_relic", 7.33f },
            { "cine_lyra_m8_siege", 7.95f },
            { "cine_lyra_x3_stop", 6.30f },
            { "cine_lyra_x6_counter", 5.19f },
            { "cine_vexara_m6_banter", 11.56f },
            { "cine_vexara_m7_banter", 11.48f },
            { "cine_vexara_x2_ambush", 9.58f },
            { "cine_vexara_x3_ravagers", 10.18f },
            { "cine_vexara_x4_drop", 7.29f },
            { "cine_vexara_x4_towers", 10.69f },
            { "cine_vexara_x6_wyrms", 10.85f },
            { "cine_vexara_x7_eclipse", 11.78f },
            { "cine_vexara_x7_relays", 11.38f },
            { "lore_victory_chronicler", 7.89f },
            { "lore_survival_chronicle", 10.54f },
            { "lore_caldera_finale", 11.68f },
            { "lore_iron_crown_prologue", 14.66f },
            { "lore_xeno_hive_prologue", 18.82f },
            { "lore_chronicle_intro", 25.19f },
            { "brief_m1", 14.91f },
            { "brief_m2", 19.39f },
            { "brief_m3", 14.93f },
            { "brief_m4", 18.32f },
            { "brief_m5", 13.66f },
            { "brief_m6", 16.26f },
            { "brief_m7", 14.97f },
            { "brief_m8", 20.81f },
            { "brief_x1", 23.69f },
            { "brief_x2", 25.72f },
            { "brief_x3", 22.65f },
            { "brief_x4", 20.17f },
            { "brief_x5", 22.14f },
            { "brief_x6", 21.61f },
            { "brief_x7", 22.14f },
            { "brief_x8", 25.37f },
        };

        public float GetVoiceDurationSec(string voiceId)
        {
            if (string.IsNullOrWhiteSpace(voiceId)) return 0f;
            if (!IsWeb && _voiceClips.TryGetValue(voiceId, out var st) && st != null)
                return (float)st.GetLength();
            return CineVoiceDurations.TryGetValue(voiceId, out float dur) ? dur : 0f;
        }

        public void PlayCinematicVoice(string voiceId)
        {
            if (string.IsNullOrWhiteSpace(voiceId)) return;
            PlayVoiceId(voiceId, 0.5f, isNarration: true);
        }

        public void PlayDreadlordTaunt() => PlayVoiceId(PickVoice("dreadlord_spawn", "dreadlord_spawn_1"), 0f);
        public void PlayDragonWingSfx() => PlayThrottled("sfx_dragon_wing", -17f, 0.55f, 0.08f);

        private bool HasVoiceClip(string id) => IsWeb ? (_voiceIdSet ??= new HashSet<string>(VoiceIds, StringComparer.Ordinal)).Contains(id) : _voiceClips.ContainsKey(id);

        private string PickVoice(string key, string fallback)
        {
            if (VoicePoolMap.TryGetValue(key, out var pool) && pool.Length > 0)
            {
                int idx = _voiceCycleIndex.TryGetValue(key, out int cur) ? cur : 0;
                string pick = pool[idx % pool.Length];
                _voiceCycleIndex[key] = (idx + 1) % pool.Length;
                return pick;
            }
            if (HasVoiceClip(key)) return key;
            return fallback;
        }

        public void UpdateAmbience(bool inMatch, bool paused, bool isNight, WeatherKind weather, MapPreset preset, RaceId playerRace)
        {
            if (IsWeb)
            {
                if (!inMatch || _suspended || (MusicMuted && SfxMuted) || _ambienceVolume <= 0.005f)
                {
                    if (!string.IsNullOrEmpty(_activeAmbienceId) && !(_suspended && inMatch))
                    {
                        _activeAmbienceId = "";
                        _lastWebAmbGain = -1f;
                        if (_webAudioObj != null) _webAudioObj.Call("stopAmbience");
                        else JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.stopAmbience&&window.__flWebAudio.stopAmbience();");
                    }
                    return;
                }
                string wDesired = (weather is WeatherKind.Rain or WeatherKind.Storm) ? "amb_rain_storm"
                    : playerRace == RaceId.XenoHive ? "amb_caldera_hive"
                    : preset is MapPreset.ObsidianCaldera or MapPreset.CalderaRing ? "amb_volcano_magma"
                    : isNight ? "amb_night_crickets" : "amb_day_forest";
                float g = (paused ? 0.08f : 0.20f) * _ambienceVolume * _musicDuckCurrent;
                if (_activeAmbienceId != wDesired || MathF.Abs(g - _lastWebAmbGain) > 0.005f)
                {
                    _activeAmbienceId = wDesired;
                    _lastWebAmbGain = g;
                    if (_webAudioObj != null) _webAudioObj.Call("playAmbience", wDesired, g);
                    else
                    {
                        string gStr = g.ToString("F3", CultureInfo.InvariantCulture);
                        JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.playAmbience&&window.__flWebAudio.playAmbience('{wDesired}',{gStr});");
                    }
                }
                return;
            }
            if (_ambiencePlayer == null) return;
            if (!inMatch || _suspended || (MusicMuted && SfxMuted) || _ambienceVolume <= 0.005f)
            {
                if (_ambiencePlayer.Playing) _ambiencePlayer.Stop();
                if (_ambiencePlayerB != null && _ambiencePlayerB.Playing) _ambiencePlayerB.Stop();
                _activeAmbienceId = "";
                _ambCrossfade = 1f;
                return;
            }
            string desired = (weather is WeatherKind.Rain or WeatherKind.Storm) ? "amb_rain_storm"
                : playerRace == RaceId.XenoHive ? "amb_caldera_hive"
                : preset == MapPreset.ObsidianCaldera ? "amb_volcano_magma"
                : isNight ? "amb_night_crickets" : "amb_day_forest";
            if (_activeAmbienceId != desired && _ambienceTracks.TryGetValue(desired, out var stream))
            {
                bool firstStart = string.IsNullOrEmpty(_activeAmbienceId);
                _activeAmbienceId = desired;
                if (!firstStart && _ambiencePlayerB != null)
                {
                    _ambActiveIsA = !_ambActiveIsA;
                    _ambCrossfade = 0f;
                    var inP = _ambActiveIsA ? _ambiencePlayer : _ambiencePlayerB;
                    inP.Stream = stream;
                    inP.VolumeDb = -80f;
                    inP.Play();
                }
                else
                {
                    _ambActiveIsA = true;
                    _ambCrossfade = 1f;
                    _ambiencePlayer.Stream = stream;
                    _ambiencePlayer.Play();
                }
            }
            float targetLin = MathF.Pow(10f, (paused ? -26f : -16f) / 20f) * _ambienceVolume * _musicDuckCurrent;
            float fadeIn = Math.Clamp(_ambCrossfade, 0f, 1f);
            float fadeOut = 1f - fadeIn;
            var actP = _ambActiveIsA ? _ambiencePlayer : (_ambiencePlayerB ?? _ambiencePlayer);
            var oldP = _ambActiveIsA ? _ambiencePlayerB : _ambiencePlayer;
            actP.VolumeDb = targetLin * fadeIn > 0.0005f ? Mathf.LinearToDb(targetLin * fadeIn) : -80f;
            if (oldP != null && oldP != actP && oldP.Playing)
            {
                if (fadeOut <= 0.005f) oldP.Stop();
                else oldP.VolumeDb = targetLin * fadeOut > 0.0005f ? Mathf.LinearToDb(targetLin * fadeOut) : -80f;
            }
        }

        public void ResetMatchAudio()
        {
            StopVoice();
            _combatHeat = 0f;
            _musicTrackAge = 0f;
            _lastBossSlainVoiceTime = -10f;
            _activeAmbienceId = "";
            _lastWebAmbGain = -1f;
            if (IsWeb)
            {
                if (_webAudioObj != null) _webAudioObj.Call("stopAmbience");
                else JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.stopAmbience&&window.__flWebAudio.stopAmbience();");
            }
            else
            {
                if (_ambiencePlayer != null && _ambiencePlayer.Playing) _ambiencePlayer.Stop();
                if (_ambiencePlayerB != null && _ambiencePlayerB.Playing) _ambiencePlayerB.Stop();
                _ambCrossfade = 1f;
            }
        }

        public void StopVoice()
        {
            _webVoiceDuckTimer = 0f;
            _webVoicePlaying = false;
            _webVoiceStartGrace = 0f;
            _activeVoicePriority = 0;
            _activeVoiceUntilClock = 0f;
            if (IsWeb)
            {
                JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.stopVoice&&window.__flWebAudio.stopVoice();");
                return;
            }
            if (_voicePlayer != null && _voicePlayer.Playing) _voicePlayer.Stop();
            if (_narrationPlayer != null && _narrationPlayer.Playing) _narrationPlayer.Stop();
        }

        public bool RecordVoiceAudit { get; set; }
        public readonly List<(bool XenoMode, string ClipId, string Context)> VoiceAuditLog = new();
        public void ClearVoiceAudit() => VoiceAuditLog.Clear();

        public static bool IsHumanOnlyVoiceClip(string clipId)
        {
            if (string.IsNullOrEmpty(clipId)) return false;
            return clipId.StartsWith("peasant_", StringComparison.Ordinal)
                || clipId.StartsWith("footman_", StringComparison.Ordinal)
                || clipId.StartsWith("archer_", StringComparison.Ordinal)
                || clipId.StartsWith("acolyte_", StringComparison.Ordinal)
                || clipId.StartsWith("templar_", StringComparison.Ordinal)
                || clipId.StartsWith("warden_", StringComparison.Ordinal)
                || clipId.StartsWith("spellbow_", StringComparison.Ordinal)
                || clipId.StartsWith("champion_", StringComparison.Ordinal)
                || clipId.StartsWith("commander_", StringComparison.Ordinal)
                || clipId.StartsWith("cavalry_", StringComparison.Ordinal)
                || clipId.StartsWith("ballista_", StringComparison.Ordinal)
                || clipId.StartsWith("dragon_", StringComparison.Ordinal)
                || clipId.StartsWith("hero_warlord_", StringComparison.Ordinal)
                || clipId.StartsWith("hero_archmage_", StringComparison.Ordinal)
                || clipId.StartsWith("hero_shadowstalker_", StringComparison.Ordinal)
                || clipId.StartsWith("announcer_base_", StringComparison.Ordinal)
                || clipId.StartsWith("announcer_hero_", StringComparison.Ordinal)
                || clipId.StartsWith("announcer_upgrade_", StringComparison.Ordinal)
                || clipId.StartsWith("announcer_keep_", StringComparison.Ordinal)
                || clipId.StartsWith("herald_", StringComparison.Ordinal)
                || clipId.StartsWith("officer_", StringComparison.Ordinal)
                || clipId.StartsWith("royalguard_", StringComparison.Ordinal)
                || clipId.StartsWith("sapper_", StringComparison.Ordinal)
                || clipId.StartsWith("ironbreaker_", StringComparison.Ordinal)
                || clipId.StartsWith("arbalest_", StringComparison.Ordinal)
                || clipId.StartsWith("pyromancer_", StringComparison.Ordinal)
                || clipId.StartsWith("griffin_", StringComparison.Ordinal)
                || clipId.StartsWith("catapult_", StringComparison.Ordinal)
                || clipId.StartsWith("windstrider_", StringComparison.Ordinal);
        }

        private void PlayVoiceId(string id, float volumeDb, bool isNarration = false, int priority = 0)
        {
            if (RecordVoiceAudit && !string.IsNullOrEmpty(id))
                VoiceAuditLog.Add((LocalRaceIsXeno, id, isNarration ? "narration" : "sfx_voice"));
            if (SfxMuted || _suspended || _sfxVolume <= 0.001f || _voiceVolume <= 0.001f || string.IsNullOrEmpty(id)) return;
            // Validate clip existence BEFORE mutating priority/ducking timers so unmapped IDs never silence music or block real lines!
            if (IsWeb)
            {
                if (!HasVoiceClip(id)) return;
            }
            else
            {
                if (!isNarration && _narrationPlayer != null && _narrationPlayer.Playing) return;
                if (!_voiceClips.TryGetValue(id, out _)) return;
            }
            int effPrio = isNarration ? Math.Max(3, priority) : priority;
            if (!isNarration && effPrio < _activeVoicePriority && (_clock < _activeVoiceUntilClock || (IsWeb && _activeVoicePriority >= 3 && _webVoicePlaying)))
            {
                bool stillPlaying = IsWeb ? (_webVoiceDuckTimer > 0.1f || _webVoicePlaying) : ((_voicePlayer != null && _voicePlayer.Playing) || (_narrationPlayer != null && _narrationPlayer.Playing));
                if (stillPlaying) return; // Never let low-priority unit click cut off urgent alerts, Hero Fallen, Boss Slain, or Narration!
            }
            _lastVoiceTime = _clock;
            _lastVoiceVolDb = volumeDb;
            float durSec = GetVoiceDurationSec(id);
            _activeVoicePriority = effPrio;
            _activeVoiceUntilClock = _clock + (durSec > 0.1f ? durSec : (isNarration ? 8.0f : (effPrio >= 2 ? 3.2f : 1.8f)));
            float effVol = Math.Clamp(_sfxVolume * _voiceVolume, 0.001f, 1.5f);
            if (IsWeb)
            {
                bool longNarration = isNarration || id.StartsWith("cine_", StringComparison.Ordinal) || id.StartsWith("lore_", StringComparison.Ordinal);
                _webVoiceDuckTimer = MathF.Max(longNarration ? 9.5f : 3.2f, durSec > 0.1f ? durSec + 1.0f : 0f);
                _webVoiceStartGrace = 1.6f; // Allow async MP3 fetch/decode before shrinking duck timer
                float gain = Math.Clamp(MathF.Pow(10f, volumeDb / 20f) * effVol, 0.001f, 1.35f);
                if (_webAudioObj != null)
                {
                    _webAudioObj.Call("playVoice", id, gain, longNarration);
                }
                else
                {
                    string g = gain.ToString("F3", CultureInfo.InvariantCulture);
                    string narrFlag = longNarration ? "true" : "false";
                    JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.playVoice('{id}',{g},{narrFlag});");
                }
                return;
            }
            var player = isNarration ? (_narrationPlayer ?? _voicePlayer) : _voicePlayer;
            if (player == null || !_voiceClips.TryGetValue(id, out var clip)) return;
            if (isNarration && _voicePlayer != null && _voicePlayer != player && _voicePlayer.Playing)
                _voicePlayer.Stop(); // Never let campaign epilogue/lore narration collide with herald_victory/hivemind_victory!
            player.Stop();
            player.Stream = clip;
            player.VolumeDb = volumeDb + Mathf.LinearToDb(effVol);
            player.Play();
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
                float pitch = Math.Clamp(pitchScale, 0.5f, 2.2f);
                if (_webAudioObj != null) _webAudioObj.Call("playSfx", id, gain, pitch);
                else
                {
                    string g = gain.ToString("F3", CultureInfo.InvariantCulture);
                    string p = pitch.ToString("F3", CultureInfo.InvariantCulture);
                    JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.playSfx('{id}',{g},{p});");
                }
                return;
            }
            if (!_clips.TryGetValue(id, out var wav)) return;
            float scaledDb = volumeDb + Mathf.LinearToDb(_sfxVolume);
            int bestIdx = -1;
            float furthestPos = -1f;
            for (int i = 0; i < _pool.Count; i++)
            {
                if (!_pool[i].Playing) { bestIdx = i; break; }
                float pos = _pool[i].GetPlaybackPosition();
                if (pos > furthestPos) { furthestPos = pos; bestIdx = i; }
            }
            if (bestIdx >= 0)
            {
                _pool[bestIdx].Stream = wav;
                _pool[bestIdx].VolumeDb = scaledDb;
                _pool[bestIdx].PitchScale = pitchScale;
                _pool[bestIdx].Play();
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
