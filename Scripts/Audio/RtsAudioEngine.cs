using System;
using System.Collections.Generic;
using System.Globalization;
using ForsakenLords.Core;
using Godot;

namespace ForsakenLords.Audio
{
    /// <summary>
    /// Procedural 22,050 Hz fantasy SFX + adaptive looping medieval music engine.
    /// Desktop/Android: cached 16-bit PCM AudioStreamWav.
    /// WebAssembly: identical PCM clips bridged to hardware-thread Web Audio API (window.__flWebAudio).
    /// </summary>
    public partial class RtsAudioEngine : Node
    {
        private static bool IsWeb => OperatingSystem.IsBrowser() || OS.HasFeature("web");
        private const int SampleRate = 22050;

        public bool SfxMuted { get; set; }
        public bool MusicMuted
        {
            get => _musicMuted;
            set
            {
                _musicMuted = value;
                if (IsWeb)
                {
                    if (_musicMuted) JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.stopMusic();");
                    return;
                }
                if (_musicPlayer != null)
                {
                    if (_musicMuted) _musicPlayer.Stop();
                    else if (_activeMusicTrack != null) _musicPlayer.Play();
                }
            }
        }

        private bool _musicMuted;
        private readonly Dictionary<string, AudioStreamWav> _clips = new();
        private readonly List<AudioStreamPlayer> _pool = new();
        private AudioStreamPlayer? _musicPlayer;
        private AudioStreamWav? _musicTitle;
        private AudioStreamWav? _musicBattle;
        private AudioStreamWav? _activeMusicTrack;
        private string _webMusicId = "";

        private bool _suspended;
        private float _lastHitTime;
        private float _clock;

        private static readonly float[] EvolveChord = { 330f, 440f, 659f };
        private static readonly float[] AlertChord = { 220f, 261f };
        private static readonly float[] VictoryChord = { 261.6f, 329.6f, 392f, 523.2f };
        private static readonly float[] DefeatChord = { 220f, 207.6f, 164.8f };
        private static readonly float[] HeroChord = { 293.6f, 440f, 587.3f, 880f };
        private static readonly float[] RelicChord = { 523.2f, 659.2f, 784f, 1046.5f };

        public override void _Ready()
        {
            if (!IsWeb)
            {
                for (int i = 0; i < 10; i++)
                {
                    var p = new AudioStreamPlayer { VolumeDb = -8f };
                    AddChild(p);
                    _pool.Add(p);
                }
                _musicPlayer = new AudioStreamPlayer { VolumeDb = -13f };
                AddChild(_musicPlayer);
            }

            RegisterClip("warhorn", MakeTonePcm(196f, 246f, 0.36f, 0.32f, saw: true));
            RegisterClip("hit", MakeNoiseBurstPcm(0.08f, 0.16f));
            RegisterClip("heal", MakeTonePcm(523f, 784f, 0.24f, 0.22f, saw: false));
            RegisterClip("evolve", MakeChordPcm(EvolveChord, 0.42f, 0.24f));
            RegisterClip("build", MakeTonePcm(130f, 92f, 0.18f, 0.28f, saw: true));
            RegisterClip("alert", MakeChordPcm(AlertChord, 0.42f, 0.30f));
            RegisterClip("hero_ascend", MakeChordPcm(HeroChord, 0.65f, 0.28f));
            RegisterClip("hero_cast", MakeTonePcm(340f, 680f, 0.26f, 0.28f, saw: true));
            RegisterClip("level_up", MakeChordPcm(RelicChord, 0.48f, 0.26f));
            RegisterClip("relic_pickup", MakeChordPcm(RelicChord, 0.56f, 0.28f));
            RegisterClip("wolf_howl", SynthWolfHowlPcm(1.28f));
            RegisterClip("nose_plop", SynthNosePlopPcm(1.15f));
            RegisterClip("victory", MakeChordPcm(VictoryChord, 0.85f, 0.26f));
            RegisterClip("defeat", MakeChordPcm(DefeatChord, 0.95f, 0.26f));

            _musicTitle = RegisterMusic("music_title", SynthTitleMusicPcm());
            _musicBattle = RegisterMusic("music_battle", SynthBattleMusicPcm());
        }

        public override void _Process(double delta) => _clock += (float)delta;

        public void SetMuted(bool muted)
        {
            _suspended = muted;
            if (IsWeb)
            {
                if (muted) JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.suspend();");
                else JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.resume();");
            }
            else if (_musicPlayer != null)
            {
                _musicPlayer.StreamPaused = muted;
            }
        }

        public void SetMusicState(bool inMatch, bool paused, bool splashPlaying)
        {
            if (_suspended) return;
            if (IsWeb)
            {
                if (splashPlaying || _musicMuted)
                {
                    if (!string.IsNullOrEmpty(_webMusicId))
                    {
                        _webMusicId = "";
                        JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.stopMusic();");
                    }
                    return;
                }
                string id = inMatch ? "music_battle" : "music_title";
                float gain = paused ? 0.14f : (inMatch ? 0.28f : 0.24f);
                string gStr = gain.ToString("F3", CultureInfo.InvariantCulture);
                if (_webMusicId != id)
                {
                    _webMusicId = id;
                    JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.playMusic('{id}',{gStr},1.0);");
                }
                else
                {
                    JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.setMusicState({gStr},1.0,false);");
                }
                return;
            }

            if (_musicPlayer == null) return;
            if (splashPlaying || _musicMuted) { if (_musicPlayer.Playing) _musicPlayer.Stop(); return; }

            var desired = inMatch ? _musicBattle : _musicTitle;
            if (_activeMusicTrack != desired || !_musicPlayer.Playing)
            {
                _activeMusicTrack = desired;
                _musicPlayer.Stream = desired;
                _musicPlayer.Play();
            }
            float targetDb = paused ? -19f : (inMatch ? -12.5f : -13.5f);
            _musicPlayer.VolumeDb = Mathf.Lerp(_musicPlayer.VolumeDb, targetDb, 0.1f);
        }

        public void ConsumeSimEvents(List<SimEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                switch (events[i].Kind)
                {
                    case SimEventKind.Damage:
                        if (_clock - _lastHitTime > 0.14f) { _lastHitTime = _clock; Play("hit", -14f); }
                        break;
                    case SimEventKind.Heal: Play("heal", -11f); break;
                    case SimEventKind.UnitEvolved:
                    case SimEventKind.Promoted:
                    case SimEventKind.UpgradeComplete: Play("evolve", -7f); break;
                    case SimEventKind.HeroAscended: Play("hero_ascend", -5f); break;
                    case SimEventKind.HeroAbilityCast: Play("hero_cast", -7f); break;
                    case SimEventKind.HeroLevelUp: Play("level_up", -6f); break;
                    case SimEventKind.RelicCollected: Play("relic_pickup", -5f); break;
                    case SimEventKind.BuildingComplete: Play("build", -7f); break;
                    case SimEventKind.SquadOrder:
                    case SimEventKind.CommanderOrder: Play("warhorn", -9f); break;
                    case SimEventKind.UnderAttack: Play("alert", -6f); break;
                    case SimEventKind.MatchEnded:
                        Play(events[i].Faction == FactionId.Player ? "victory" : "defeat", -5f);
                        break;
                }
            }
        }

        public void PlayOrderHorn() => Play("warhorn", -9f);
        public void PlayBuildClick() => Play("build", -10f);
        public void PlayHowl() => Play("wolf_howl", -8f);
        public void PlayNosePlop() => Play("nose_plop", -8f);

        private void RegisterClip(string id, short[] pcm)
        {
            if (IsWeb) { RegisterWebPcm(id, pcm); return; }
            _clips[id] = CreateWavFromPcm(pcm, loop: false);
        }

        private AudioStreamWav RegisterMusic(string id, short[] pcm)
        {
            if (IsWeb) { RegisterWebPcm(id, pcm); return new AudioStreamWav(); }
            return CreateWavFromPcm(pcm, loop: true);
        }

        private static void RegisterWebPcm(string id, short[] pcm)
        {
            byte[] bytes = new byte[pcm.Length * 2];
            Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
            string b64 = Convert.ToBase64String(bytes);
            JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.register('{id}','{b64}',{SampleRate});");
        }

        private void Play(string id, float volumeDb, float pitchScale = 1.0f)
        {
            if (SfxMuted || _suspended) return;
            if (IsWeb)
            {
                float gain = Math.Clamp(MathF.Pow(10f, volumeDb / 20f), 0.02f, 1.25f);
                string g = gain.ToString("F3", CultureInfo.InvariantCulture);
                string p = Math.Clamp(pitchScale, 0.5f, 2.2f).ToString("F3", CultureInfo.InvariantCulture);
                JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.playSfx('{id}',{g},{p});");
                return;
            }
            if (!_clips.TryGetValue(id, out var wav)) return;
            for (int i = 0; i < _pool.Count; i++)
            {
                if (!_pool[i].Playing)
                {
                    _pool[i].Stream = wav; _pool[i].VolumeDb = volumeDb; _pool[i].PitchScale = pitchScale; _pool[i].Play(); return;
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

        // Medieval harp & warm cello drone (D Dorian, 88 BPM, 16 beats)
        private static short[] SynthTitleMusicPcm()
        {
            const float bpm = 88f;
            float beatSec = 60f / bpm;
            int count = (int)(SampleRate * beatSec * 16f);
            short[] pcm = new short[count];
            float[] roots = { 73.42f, 65.41f, 87.31f, 73.42f };
            float[][] harp =
            {
                new[] { 293.66f, 349.23f, 440.00f, 523.25f },
                new[] { 261.63f, 329.63f, 392.00f, 493.88f },
                new[] { 261.63f, 349.23f, 440.00f, 587.33f },
                new[] { 293.66f, 349.23f, 440.00f, 587.33f }
            };
            double pBass = 0, pFifth = 0, pHarp = 0;
            for (int i = 0; i < count; i++)
            {
                float bp = (float)i / SampleRate / beatSec;
                int bar = Math.Min(3, (int)(bp / 4f));
                int noteIdx = (int)(bp * 2f) % 4;
                float sub = bp % 0.5f;
                pBass += 2.0 * Math.PI * roots[bar] / SampleRate;
                pFifth += 2.0 * Math.PI * (roots[bar] * 1.498f) / SampleRate;
                pHarp += 2.0 * Math.PI * harp[bar][noteIdx] / SampleRate;
                float drone = (MathF.Sin((float)pBass) * 0.48f + MathF.Sin((float)pFifth) * 0.24f) * (0.76f + 0.24f * MathF.Sin(bp * MathF.PI * 0.5f));
                float pluck = MathF.Sin((float)pHarp) * MathF.Min(1f, sub * 32f) * MathF.Exp(-sub * 5.6f) * 0.36f;
                pcm[i] = (short)(Math.Clamp(MathF.Tanh((drone + pluck) * 0.9f) * 0.54f, -1f, 1f) * 32767f);
            }
            return pcm;
        }

        // Low war drums + brass fifths + string motif (D minor, 108 BPM, 32 beats)
        private static short[] SynthBattleMusicPcm()
        {
            const float bpm = 108f;
            float beatSec = 60f / bpm;
            int count = (int)(SampleRate * beatSec * 32f);
            short[] pcm = new short[count];
            float[] prog = { 73.42f, 73.42f, 58.27f, 65.41f, 73.42f, 87.31f, 65.41f, 55.00f };
            float[] motif = { 293.66f, 0f, 349.23f, 440.00f, 392.00f, 0f, 349.23f, 329.63f };
            double pBass = 0, pBrass = 0, pMotif = 0;
            for (int i = 0; i < count; i++)
            {
                float bp = (float)i / SampleRate / beatSec;
                int bar = Math.Min(7, (int)(bp / 4f));
                float inBeat = bp % 1f;
                int beatInBar = (int)bp % 4;
                pBass += 2.0 * Math.PI * prog[bar] / SampleRate;
                pBrass += 2.0 * Math.PI * (prog[bar] * 1.498f) / SampleRate;
                float drum = (beatInBar == 0 || beatInBar == 2 || (beatInBar == 3 && inBeat > 0.5f))
                    ? MathF.Sin(2f * MathF.PI * (102f - 54f * Math.Min(1f, inBeat / 0.16f)) * (inBeat % 0.5f)) * MathF.Exp(-(inBeat % 0.5f) * 18f) * 0.48f
                    : 0f;
                float brass = (MathF.Sin((float)pBass) * 0.45f + MathF.Sin((float)pBrass) * 0.28f + MathF.Sin((float)pBass * 2f) * 0.16f) * 0.40f;
                float mf = motif[(int)(bp * 2f) % motif.Length];
                float str = 0f;
                if (bar >= 2 && mf > 0f)
                {
                    pMotif += 2.0 * Math.PI * mf / SampleRate;
                    float sub = (bp * 2f) % 1f;
                    str = MathF.Sin((float)pMotif) * MathF.Min(1f, sub * 18f) * MathF.Exp(-sub * 2.8f) * 0.24f;
                }
                pcm[i] = (short)(Math.Clamp(MathF.Tanh((drum + brass + str) * 1.0f) * 0.55f, -1f, 1f) * 32767f);
            }
            return pcm;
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

        private static short[] MakeChordPcm(float[] freqs, float duration, float amp)
        {
            int samples = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float env = MathF.Min(1f, t * 14f) * MathF.Exp(-t * 2.4f);
                double sum = 0.0;
                for (int f = 0; f < freqs.Length; f++) sum += Math.Sin(2.0 * Math.PI * freqs[f] * i / SampleRate);
                pcm[i] = (short)Math.Clamp((sum / Math.Max(1, freqs.Length)) * env * amp * 32767.0, -32767, 32767);
            }
            return pcm;
        }

        private static short[] MakeNoiseBurstPcm(float duration, float amp)
        {
            int samples = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[samples]; var rng = new Random(42);
            for (int i = 0; i < samples; i++)
                pcm[i] = (short)Math.Clamp((rng.NextDouble() * 2.0 - 1.0) * (1f - i / (float)samples) * amp * 32767.0, -32767, 32767);
            return pcm;
        }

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
