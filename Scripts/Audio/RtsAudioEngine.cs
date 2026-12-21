using System;
using System.Collections.Generic;
using System.Globalization;
using ForsakenLords.Core;
using Godot;

namespace ForsakenLords.Audio
{
    /// <summary>
    /// Procedural 22,050 Hz SFX engine.
    /// Desktop/Android: cached 16-bit PCM AudioStreamWav via Godot AudioStreamPlayer pool.
    /// WebAssembly: identical PCM clips bridged to hardware-thread Web Audio API (window.__flWebAudio).
    /// </summary>
    public partial class RtsAudioEngine : Node
    {
        private static bool IsWeb => OperatingSystem.IsBrowser() || OS.HasFeature("web");
        private const int SampleRate = 22050;

        private readonly Dictionary<string, AudioStreamWav> _clips = new();
        private readonly List<AudioStreamPlayer> _pool = new();

        private bool _muted;
        private float _lastHitTime;
        private float _clock;

        private static readonly float[] EvolveChord = { 330f, 440f, 659f };
        private static readonly float[] AlertChord = { 220f, 261f };
        private static readonly float[] VictoryChord = { 261.6f, 329.6f, 392f, 523.2f };
        private static readonly float[] DefeatChord = { 220f, 207.6f, 164.8f };

        public override void _Ready()
        {
            if (!IsWeb)
            {
                for (int i = 0; i < 8; i++)
                {
                    var p = new AudioStreamPlayer { VolumeDb = -8f };
                    AddChild(p);
                    _pool.Add(p);
                }
            }

            RegisterClip("warhorn", MakeTonePcm(196f, 246f, 0.36f, 0.32f, saw: true));
            RegisterClip("hit", MakeNoiseBurstPcm(0.08f, 0.16f));
            RegisterClip("heal", MakeTonePcm(523f, 784f, 0.24f, 0.22f, saw: false));
            RegisterClip("evolve", MakeChordPcm(EvolveChord, 0.42f, 0.24f));
            RegisterClip("build", MakeTonePcm(130f, 92f, 0.18f, 0.28f, saw: true));
            RegisterClip("alert", MakeChordPcm(AlertChord, 0.42f, 0.30f));
            RegisterClip("wolf_howl", SynthWolfHowlPcm(1.28f));
            RegisterClip("nose_plop", SynthNosePlopPcm(1.15f));
            RegisterClip("victory", MakeChordPcm(VictoryChord, 0.85f, 0.26f));
            RegisterClip("defeat", MakeChordPcm(DefeatChord, 0.95f, 0.26f));
        }

        public override void _Process(double delta)
        {
            _clock += (float)delta;
        }

        public void SetMuted(bool muted)
        {
            _muted = muted;
            if (IsWeb)
            {
                if (muted) JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.suspend();");
                else JavaScriptBridge.Eval("window.__flWebAudio&&window.__flWebAudio.resume();");
            }
        }

        public void ConsumeSimEvents(List<SimEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                switch (events[i].Kind)
                {
                    case SimEventKind.Damage:
                        if (_clock - _lastHitTime > 0.14f)
                        {
                            _lastHitTime = _clock;
                            Play("hit", -14f);
                        }
                        break;
                    case SimEventKind.Heal: Play("heal", -11f); break;
                    case SimEventKind.UnitEvolved:
                    case SimEventKind.Promoted: Play("evolve", -7f); break;
                    case SimEventKind.BuildingComplete: Play("build", -7f); break;
                    case SimEventKind.SquadOrder: Play("warhorn", -9f); break;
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
            if (IsWeb)
            {
                byte[] bytes = new byte[pcm.Length * 2];
                Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
                string b64 = Convert.ToBase64String(bytes);
                JavaScriptBridge.Eval($"window.__flWebAudio&&window.__flWebAudio.register('{id}','{b64}',{SampleRate});");
                return;
            }
            _clips[id] = CreateWavFromPcm(pcm);
        }

        private void Play(string id, float volumeDb, float pitchScale = 1.0f)
        {
            if (_muted) return;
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
                    _pool[i].Stream = wav;
                    _pool[i].VolumeDb = volumeDb;
                    _pool[i].PitchScale = pitchScale;
                    _pool[i].Play();
                    return;
                }
            }
        }

        private static AudioStreamWav CreateWavFromPcm(short[] pcm)
        {
            byte[] bytes = new byte[pcm.Length * 2];
            Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
            return new AudioStreamWav
            {
                Format = AudioStreamWav.FormatEnum.Format16Bits,
                MixRate = SampleRate,
                Stereo = false,
                Data = bytes
            };
        }

        private static short[] MakeTonePcm(float f0, float f1, float duration, float amp, bool saw)
        {
            int samples = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[samples];
            double phase = 0.0;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float env = MathF.Sin(t * MathF.PI) * (1f - t * 0.25f);
                float freq = f0 + (f1 - f0) * t;
                phase += (2.0 * Math.PI * freq) / SampleRate;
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
                for (int f = 0; f < freqs.Length; f++)
                    sum += Math.Sin(2.0 * Math.PI * freqs[f] * i / SampleRate);
                sum /= Math.Max(1, freqs.Length);
                pcm[i] = (short)Math.Clamp(sum * env * amp * 32767.0, -32767, 32767);
            }
            return pcm;
        }

        private static short[] MakeNoiseBurstPcm(float duration, float amp)
        {
            int samples = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[samples];
            var rng = new Random(42);
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float env = 1f - t;
                double w = rng.NextDouble() * 2.0 - 1.0;
                pcm[i] = (short)Math.Clamp(w * env * amp * 32767.0, -32767, 32767);
            }
            return pcm;
        }

        private static short[] SynthWolfHowlPcm(float duration)
        {
            int count = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[count];
            double p0 = 0.0, p1 = 0.0, p2 = 0.0;
            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                float u = (float)i / count;
                float rise = MathF.Min(1f, u / 0.24f);
                float fall = MathF.Max(0f, (u - 0.66f) / 0.34f);
                float baseF = 220f + 410f * (1f - MathF.Pow(1f - rise, 2.3f)) - 240f * fall * fall;
                float vib = MathF.Sin(sec * 32f) * (15f + 13f * rise) * (1f - 0.35f * fall);
                float f = MathF.Max(150f, baseF + vib);
                p0 += 2.0 * Math.PI * f / SampleRate;
                p1 += 2.0 * Math.PI * (f * 2.0f) / SampleRate;
                p2 += 2.0 * Math.PI * (f * 3.0f) / SampleRate;
                float sig = MathF.Sin((float)p0) + MathF.Sin((float)p1) * 0.34f + MathF.Sin((float)p2) * 0.14f;
                float env = MathF.Min(1f, sec / 0.085f) * MathF.Pow(MathF.Max(0f, 1f - fall), 1.3f);
                float s = MathF.Tanh(sig * 1.15f) * env * 0.56f;
                pcm[i] = (short)(Math.Clamp(s, -1f, 1f) * short.MaxValue);
            }
            return pcm;
        }

        private static short[] SynthNosePlopPcm(float duration)
        {
            int count = Math.Max(1, (int)(SampleRate * duration));
            short[] pcm = new short[count];
            double p0 = 0.0, p1 = 0.0, p2 = 0.0, p3 = 0.0;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float pop = 0f;
                if (t < 0.09f)
                {
                    p0 += 2.0 * Math.PI * (260f + (t / 0.09f) * 640f) / SampleRate;
                    pop = MathF.Sin((float)p0) * MathF.Exp(-t * 26f) * 0.72f;
                }
                float slide = 0f;
                if (t >= 0.05f && t < 0.56f)
                {
                    float st = t - 0.05f;
                    p1 += 2.0 * Math.PI * (610f * MathF.Exp(-st * 3.2f) + 165f) / SampleRate;
                    slide = MathF.Sin((float)p1) * MathF.Exp(-st * 4.2f) * 0.40f;
                }
                float boing1 = 0f;
                if (t >= 0.56f && t < 0.92f)
                {
                    float bt = t - 0.56f;
                    p2 += 2.0 * Math.PI * (210f + 160f * MathF.Exp(-bt * 14f) + MathF.Sin(bt * 68f) * 28f) / SampleRate;
                    boing1 = MathF.Sin((float)p2) * MathF.Exp(-bt * 9.5f) * 0.66f;
                }
                float plop2 = 0f;
                if (t >= 0.92f)
                {
                    float pt = t - 0.92f;
                    p3 += 2.0 * Math.PI * (155f + 90f * MathF.Exp(-pt * 18f)) / SampleRate;
                    plop2 = MathF.Sin((float)p3) * MathF.Exp(-pt * 14f) * 0.58f;
                }
                float s = MathF.Tanh((pop + slide + boing1 + plop2) * 1.15f) * 0.72f;
                pcm[i] = (short)(Math.Clamp(s, -1f, 1f) * short.MaxValue);
            }
            return pcm;
        }
    }
}
