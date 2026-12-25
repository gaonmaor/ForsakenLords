using System;
using System.Collections.Generic;
using System.IO;
using MeltySynth;

namespace AudioForge;

// Offline Orchestral Soundtrack & Mastered Foley SFX Generator for Forsaken Lords v0.3.0.
// Uses MeltySynth + GeneralUser GS v1.471.sf2 (full GM orchestral SoundFont) combined with
// physical-modeling DSP foley layers to produce classic fantasy orchestral music & SFX.
internal static class Program
{
    private const int MusicRate = 44100;
    private const int SfxRate = 22050;

    private static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("Usage: AudioForge <sf2Path> <rawOutDir>");
            return 1;
        }
        string sf2Path = args[0];
        string outDir = args[1];
        if (!File.Exists(sf2Path))
        {
            Console.Error.WriteLine($"SoundFont not found: {sf2Path}");
            return 1;
        }

        string musicDir = Path.Combine(outDir, "music");
        string sfxDir = Path.Combine(outDir, "sfx");
        Directory.CreateDirectory(musicDir);
        Directory.CreateDirectory(sfxDir);

        Console.WriteLine($"Loading SoundFont: {sf2Path}");
        var sf = new SoundFont(sf2Path);

        bool xenoOnly = args.Length >= 3 && args[2] == "--xeno-only";
        if (xenoOnly)
        {
            Console.WriteLine("=== Rendering Xeno Hive Theme (44.1kHz stereo) ===");
            RenderMusic(sf, Path.Combine(musicDir, "music_xeno_raw.wav"), ComposeXenoTheme(), 96f, 24);
            Console.WriteLine("AudioForge (xeno-only) complete!");
            return 0;
        }

        bool v41MusicOnly = args.Length >= 3 && args[2] == "--v41-music";
        if (v41MusicOnly)
        {
            Console.WriteLine("=== Rendering 6 v0.41.0 Faction & Cinematic Themes (44.1kHz stereo) ===");
            RenderMusic(sf, Path.Combine(musicDir, "music_crown_march_raw.wav"), ComposeCrownMarchTheme(), 112f, 24);
            RenderMusic(sf, Path.Combine(musicDir, "music_crown_siege_raw.wav"), ComposeCrownSiegeTheme(), 134f, 28);
            RenderMusic(sf, Path.Combine(musicDir, "music_xeno_ambient_raw.wav"), ComposeXenoAmbientTheme(), 74f, 24);
            RenderMusic(sf, Path.Combine(musicDir, "music_xeno_swarm_raw.wav"), ComposeXenoSwarmTheme(), 132f, 28);
            RenderMusic(sf, Path.Combine(musicDir, "music_boss_finale_raw.wav"), ComposeBossFinaleTheme(), 138f, 24);
            RenderMusic(sf, Path.Combine(musicDir, "music_cutscene_drama_raw.wav"), ComposeCutsceneDramaTheme(), 80f, 16);
            Console.WriteLine("AudioForge (v41-music) complete!");
            return 0;
        }

        bool v49MusicOnly = args.Length >= 3 && args[2] == "--v49-music";
        if (v49MusicOnly)
        {
            Console.WriteLine("=== Rendering 3 v0.49.0 Victory, Defeat & Xeno-Night Themes (44.1kHz stereo) ===");
            RenderMusic(sf, Path.Combine(musicDir, "music_victory_fanfare_raw.wav"), ComposeVictoryFanfareTheme(), 118f, 16);
            RenderMusic(sf, Path.Combine(musicDir, "music_defeat_elegy_raw.wav"), ComposeDefeatElegyTheme(), 68f, 16);
            RenderMusic(sf, Path.Combine(musicDir, "music_xeno_night_raw.wav"), ComposeXenoNightTheme(), 66f, 24);
            Console.WriteLine("AudioForge (v49-music) complete!");
            return 0;
        }

        bool sprint16Only = args.Length >= 3 && args[2] == "--sprint16-sfx";
        if (sprint16Only)
        {
            Console.WriteLine("=== Rendering 6 Sprint 16 Alien Bio-SFX & Hive Mind Cues (22.05kHz mono) ===");
            RenderSprint16Sfx(sfxDir);
            Console.WriteLine("AudioForge (sprint16-sfx) complete!");
            return 0;
        }

        bool v53AmbOnly = args.Length >= 3 && args[2] == "--v53-ambience";
        if (v53AmbOnly)
        {
            string ambDir = Path.Combine(outDir, "ambience");
            Directory.CreateDirectory(ambDir);
            Console.WriteLine("=== Rendering 4 Seamless v0.53.0 Ambient Soundscapes (22.05kHz stereo, 20s) ===");
            RenderAmbienceLoops(ambDir);
            Console.WriteLine("AudioForge (v53-ambience) complete!");
            return 0;
        }

        bool v60MusicOnly = args.Length >= 3 && args[2] == "--v60-music";
        if (v60MusicOnly)
        {
            Console.WriteLine("=== Rendering 2 v0.60.0 Citadel & Xeno Abyss Themes (44.1kHz stereo) ===");
            RenderMusic(sf, Path.Combine(musicDir, "music_crown_citadel_raw.wav"), ComposeCrownCitadelTheme(), 104f, 24);
            RenderMusic(sf, Path.Combine(musicDir, "music_xeno_abyss_raw.wav"), ComposeXenoAbyssTheme(), 60f, 24);
            Console.WriteLine("AudioForge (v60-music) complete!");
            return 0;
        }

        bool v65SfxOnly = args.Length >= 3 && args[2] == "--v65-sfx";
        if (v65SfxOnly)
        {
            Console.WriteLine("=== Rendering 4 v0.65.0 Bespoke Tactical SFX (22.05kHz mono) ===");
            RenderV65Sfx(sf, sfxDir);
            Console.WriteLine("AudioForge (v65-sfx) complete!");
            return 0;
        }

        bool v78SfxOnly = args.Length >= 3 && args[2] == "--v78-sfx";
        if (v78SfxOnly)
        {
            Console.WriteLine("=== Rendering 7 v0.78.0 Bespoke Macro/Storm SFX (22.05kHz mono) ===");
            RenderV78Sfx(sf, sfxDir);
            Console.WriteLine("AudioForge (v78-sfx) complete!");
            return 0;
        }

        bool v86AudioOnly = args.Length >= 3 && args[2] == "--v86-audio";
        if (v86AudioOnly)
        {
            string ambDir = Path.Combine(outDir, "ambience");
            Directory.CreateDirectory(ambDir);
            Console.WriteLine("=== Rendering v0.86.0 Audio Pack (2 Music + 1 Ambience + 6 SFX/Stingers) ===");
            RenderMusic(sf, Path.Combine(musicDir, "music_caldera_war_raw.wav"), ComposeCalderaWarTheme(), 124f, 24);
            RenderMusic(sf, Path.Combine(musicDir, "music_xeno_brood_march_raw.wav"), ComposeXenoBroodMarchTheme(), 116f, 24);
            RenderVolcanoAmbience(ambDir);
            RenderV86Sfx(sf, sfxDir);
            Console.WriteLine("AudioForge (v86-audio) complete!");
            return 0;
        }

        bool v99AudioOnly = args.Length >= 3 && args[2] == "--v99-audio";
        if (v99AudioOnly)
        {
            Console.WriteLine("=== Rendering v0.99.0 Audio Pack (2 Music Themes -> 20 total) ===");
            RenderMusic(sf, Path.Combine(musicDir, "music_crown_citadel_hymn_raw.wav"), ComposeCrownCitadelHymnTheme(), 94f, 24);
            RenderMusic(sf, Path.Combine(musicDir, "music_xeno_eclipse_terror_raw.wav"), ComposeXenoEclipseTerrorTheme(), 112f, 24);
            Console.WriteLine("AudioForge (v99-audio) complete!");
            return 0;
        }

        Console.WriteLine("=== Rendering 5 Seamless Orchestral/Sci-Fi Themes (44.1kHz stereo) ===");
        RenderMusic(sf, Path.Combine(musicDir, "music_title_raw.wav"), ComposeTitleTheme(), 84f, 24);
        RenderMusic(sf, Path.Combine(musicDir, "music_peacetime_raw.wav"), ComposePeacetimeTheme(), 102f, 32);
        RenderMusic(sf, Path.Combine(musicDir, "music_night_raw.wav"), ComposeNightTheme(), 82f, 24);
        RenderMusic(sf, Path.Combine(musicDir, "music_battle_raw.wav"), ComposeBattleTheme(), 126f, 32);
        RenderMusic(sf, Path.Combine(musicDir, "music_xeno_raw.wav"), ComposeXenoTheme(), 96f, 24);

        Console.WriteLine("=== Rendering 44 Orchestral + Foley SFX (22.05kHz mono) ===");
        RenderAllSfx(sf, sfxDir);

        Console.WriteLine("AudioForge complete!");
        return 0;
    }

    // -------------------------------------------------------------------------
    // Lightweight Event-Based MIDI-to-MeltySynth Orchestral Sequencer
    // -------------------------------------------------------------------------
    private readonly record struct SeqEvent(double Beat, int Order, Action<Synthesizer> Apply);

    private sealed class Score
    {
        private readonly List<SeqEvent> _events = new();
        private readonly double _totalBeats;

        public Score(int bars, int beatsPerBar = 4) => _totalBeats = bars * beatsPerBar;
        public double TotalBeats => _totalBeats;

        public void Program(int ch, int gmProgram, int pan = 64, int vol = 100, int reverb = 58, int chorus = 12)
        {
            _events.Add(new SeqEvent(0.0, 0, s =>
            {
                s.ProcessMidiMessage(ch, 0xC0, gmProgram, 0);
                s.ProcessMidiMessage(ch, 0xB0, 10, Math.Clamp(pan, 0, 127));
                s.ProcessMidiMessage(ch, 0xB0, 7, Math.Clamp(vol, 0, 127));
                s.ProcessMidiMessage(ch, 0xB0, 11, 118);
                s.ProcessMidiMessage(ch, 0xB0, 91, Math.Clamp(reverb, 0, 127));
                s.ProcessMidiMessage(ch, 0xB0, 93, Math.Clamp(chorus, 0, 127));
            }));
        }

        public void Expr(int ch, double beat, int val)
        {
            int v = Math.Clamp(val, 0, 127);
            _events.Add(new SeqEvent(beat, 1, s => s.ProcessMidiMessage(ch, 0xB0, 11, v)));
        }

        public void Note(int ch, int midi, double beat, double dur, int vel)
        {
            if (midi < 0 || midi > 127 || dur <= 0.01) return;
            int v = Math.Clamp(vel, 1, 127);
            double offBeat = beat + dur;
            _events.Add(new SeqEvent(beat, 2, s => s.NoteOn(ch, midi, v)));
            _events.Add(new SeqEvent(offBeat, 1, s => s.NoteOff(ch, midi)));
        }

        public void Chord(int ch, int[] notes, double beat, double dur, int vel, double strum = 0.0)
        {
            for (int i = 0; i < notes.Length; i++)
                Note(ch, notes[i], beat + i * strum, Math.Max(0.08, dur - i * strum), vel);
        }

        public void Drum(int key, double beat, int vel)
        {
            int v = Math.Clamp(vel, 1, 127);
            _events.Add(new SeqEvent(beat, 2, s => s.NoteOn(9, key, v)));
            _events.Add(new SeqEvent(beat + 0.18, 1, s => s.NoteOff(9, key)));
        }

        public void Arp(int ch, int[] notes, double startBeat, int steps, double stepDur, int vel, int accent = 12)
        {
            for (int i = 0; i < steps; i++)
            {
                int n = notes[i % notes.Length];
                int v = vel + (i % 4 == 0 ? accent : 0);
                Note(ch, n, startBeat + i * stepDur, stepDur * 1.45, v);
            }
        }

        public List<SeqEvent> BuildSorted(double offsetBeats = 0.0)
        {
            var list = new List<SeqEvent>(_events.Count);
            foreach (var e in _events)
                list.Add(new SeqEvent(e.Beat + offsetBeats, e.Order, e.Apply));
            list.Sort((a, b) =>
            {
                int c = a.Beat.CompareTo(b.Beat);
                return c != 0 ? c : a.Order.CompareTo(b.Order);
            });
            return list;
        }
    }

    // Channel layout for orchestral scores
    private const int ChHarp = 0;      // 46 Orchestral Harp
    private const int ChStrings = 1;   // 48 String Ensemble 1
    private const int ChCello = 2;     // 42 Cello
    private const int ChBass = 3;      // 43 Contrabass
    private const int ChHorn = 4;      // 60 French Horn
    private const int ChBrass = 5;     // 61 Brass Section / 56 Trumpet
    private const int ChWind = 6;      // 68 Oboe / 73 Flute
    private const int ChPluck = 7;     // 6 Harpsichord / 24 Lute
    private const int ChChoir = 8;     // 52 Choir Aahs / 53 Voice Oohs
    // Ch 9 = GM Percussion
    private const int ChTimpani = 10;  // 47 Timpani
    private const int ChTaiko = 11;    // 116 Taiko Drum
    private const int ChPizz = 12;     // 45 Pizzicato Strings
    private const int ChBell = 13;     // 14 Tubular Bells / 8 Celesta
    private const int ChCounter = 14;  // 71 Clarinet / 70 Bassoon / 56 Trumpet counterpoint
    private const int ChTrem = 15;     // 44 Tremolo Strings shimmer

    private static void RenderMusic(SoundFont sf, string outWav, Score score, float bpm, int bars)
    {
        double secPerBeat = 60.0 / bpm;
        double passBeats = bars * 4.0;
        int passSamples = (int)Math.Round(passBeats * secPerBeat * MusicRate);
        int totalSamples = passSamples * 2;

        var settings = new SynthesizerSettings(MusicRate) { EnableReverbAndChorus = true, MaximumPolyphony = 96 };
        var synth = new Synthesizer(sf, settings);

        // Build 2-pass seamless loop schedule: slice pass 2 so final reverb/sustain wraps into bar 1!
        var events = new List<SeqEvent>();
        events.AddRange(score.BuildSorted(0.0));
        events.AddRange(score.BuildSorted(passBeats));
        events.Sort((a, b) =>
        {
            int c = a.Beat.CompareTo(b.Beat);
            return c != 0 ? c : a.Order.CompareTo(b.Order);
        });

        float[] left = new float[passSamples];
        float[] right = new float[passSamples];
        const int block = 256;
        float[] tmpL = new float[block];
        float[] tmpR = new float[block];

        int evIdx = 0;
        for (int pos = 0; pos < totalSamples; pos += block)
        {
            double curBeat = pos / (MusicRate * secPerBeat);
            while (evIdx < events.Count && events[evIdx].Beat <= curBeat)
            {
                events[evIdx].Apply(synth);
                evIdx++;
            }
            int len = Math.Min(block, totalSamples - pos);
            synth.Render(tmpL.AsSpan(0, len), tmpR.AsSpan(0, len));
            if (pos + len > passSamples)
            {
                int srcStart = Math.Max(0, passSamples - pos);
                int dstStart = Math.Max(0, pos - passSamples);
                int copyLen = Math.Min(len - srcStart, passSamples - dstStart);
                if (copyLen > 0)
                {
                    Array.Copy(tmpL, srcStart, left, dstStart, copyLen);
                    Array.Copy(tmpR, srcStart, right, dstStart, copyLen);
                }
            }
        }

        // Tiny crossfade at seam (48ms) for guaranteed click-free looping
        int xf = (int)(MusicRate * 0.048);
        for (int i = 0; i < xf; i++)
        {
            float t = i / (float)xf;
            float inv = 1f - t;
            int tail = passSamples - xf + i;
            left[i] = left[i] * t + left[tail] * inv;
            right[i] = right[i] * t + right[tail] * inv;
        }

        NormalizeStereo(left, right, 0.90f);
        WriteWavStereo16(outWav, left, right, MusicRate);
        Console.WriteLine($"  -> {Path.GetFileName(outWav)} ({passSamples / (double)MusicRate:F1}s, {bars} bars @ {bpm} BPM)");
    }

    // -------------------------------------------------------------------------
    // THEME 1: "Crown of the Forsaken" (Title — D Dorian/Minor, 84 BPM, 24 bars)
    // -------------------------------------------------------------------------
    private static Score ComposeTitleTheme()
    {
        var s = new Score(24);
        s.Program(ChHarp, 46, pan: 42, vol: 98, reverb: 78);
        s.Program(ChStrings, 48, pan: 64, vol: 84, reverb: 82, chorus: 24);
        s.Program(ChCello, 42, pan: 84, vol: 96, reverb: 72);
        s.Program(ChBass, 43, pan: 72, vol: 90, reverb: 62);
        s.Program(ChHorn, 60, pan: 48, vol: 102, reverb: 84);
        s.Program(ChWind, 68, pan: 76, vol: 92, reverb: 74); // Oboe
        s.Program(ChChoir, 52, pan: 64, vol: 80, reverb: 92, chorus: 30);
        s.Program(ChTimpani, 47, pan: 60, vol: 100, reverb: 74);
        s.Program(ChBell, 14, pan: 36, vol: 72, reverb: 95);
        s.Program(ChCounter, 71, pan: 58, vol: 84, reverb: 78); // Clarinet inner counterpoint
        s.Program(ChTrem, 44, pan: 64, vol: 66, reverb: 88, chorus: 28); // Tremolo shimmer

        // Chord progression: Dm | C | Bb | A7sus4->A | Dm | F | C | G/B | Dm | C | Bb | Am | ...
        int[][] chords =
        {
            new[]{50,53,57}, new[]{48,52,55}, new[]{46,50,53}, new[]{45,50,52},
            new[]{50,53,57}, new[]{53,57,60}, new[]{48,52,55}, new[]{47,50,55},
            new[]{50,53,57}, new[]{48,52,55}, new[]{46,50,53}, new[]{45,48,52},
            new[]{50,53,57}, new[]{48,52,55}, new[]{46,50,53}, new[]{53,57,60},
            new[]{55,58,62}, new[]{50,53,57}, new[]{48,52,55}, new[]{45,49,52},
            new[]{50,53,57}, new[]{46,50,53}, new[]{48,52,55}, new[]{45,50,52}
        };
        int[] bass = { 38,36,34,33, 38,41,36,35, 38,36,34,33, 38,36,34,41, 43,38,36,33, 38,34,36,33 };

        for (int b = 0; b < 24; b++)
        {
            double t = b * 4.0;
            var ch = chords[b];
            // Harp arpeggios throughout + upper-octave counter-arpeggios in B/C
            int[] arp = { ch[0], ch[1], ch[2], ch[0] + 12, ch[2], ch[1], ch[0] + 12, ch[1] + 12 };
            s.Arp(ChHarp, arp, t, b >= 22 ? 4 : 8, 0.5, b < 4 ? 76 : (b >= 12 && b < 20 ? 86 : 74), 10);
            if (b >= 8 && b < 20)
                s.Arp(ChHarp, new[] { ch[2] + 12, ch[0] + 24, ch[1] + 24, ch[0] + 24 }, t + 0.25, 4, 1.0, 58, 8);

            // Dynamic MIDI Expression swells across phrases
            int swLo = b >= 12 && b < 20 ? 96 : 78;
            int swHi = b >= 12 && b < 20 ? 124 : 104;
            s.Expr(ChStrings, t, swLo);
            s.Expr(ChStrings, t + 2.0, swHi);
            s.Expr(ChChoir, t, b >= 12 && b < 20 ? 92 : 70);
            s.Expr(ChChoir, t + 2.0, b >= 12 && b < 20 ? 122 : 84);

            // Tremolo shimmer & Clarinet inner counterpoint harmony
            if (b >= 6 && b < 22)
                s.Chord(ChTrem, new[] { ch[0] + 24, ch[2] + 24 }, t, 3.85, b >= 12 && b < 20 ? 58 : 40, 0.03);
            if (b >= 4 && b < 12)
            {
                s.Note(ChCounter, ch[2] + 12, t + 0.5, 1.4, 62);
                s.Note(ChCounter, ch[1] + 12, t + 2.25, 1.5, 58);
            }
            if (b >= 12 && b < 20)
            {
                s.Note(ChCounter, ch[0] + 12, t, 1.8, 72);
                s.Note(ChCounter, ch[1] + 12, t + 2.0, 1.7, 74);
            }

            // Deep bass & cello from bar 4
            if (b >= 2 && b < 23)
            {
                s.Note(ChBass, bass[b], t, 3.8, b >= 12 && b < 20 ? 88 : 66);
                s.Note(ChCello, bass[b] + 12, t, 3.6, b >= 8 ? 78 : 62);
            }

            // Warm string pad from bar 4
            if (b >= 4)
            {
                int sv = b >= 12 && b < 20 ? 82 : (b >= 20 ? 60 : 66);
                s.Chord(ChStrings, new[] { ch[0] + 12, ch[1] + 12, ch[2] + 12 }, t, 3.9, sv, 0.04);
            }

            // Choir Aahs swell in heroic C section (bars 12-19)
            if (b >= 12 && b < 20)
                s.Chord(ChChoir, new[] { ch[0] + 12, ch[2] + 12, ch[0] + 24 }, t, 3.85, 72, 0.05);

            // Timpani crescendo roll into bar 12 + distant bell harmonic overtones
            if (b == 11)
            {
                for (int k = 0; k < 8; k++)
                    s.Note(ChTimpani, 33, t + 2.0 + k * 0.25, 0.22, 54 + k * 7);
            }
            if (b == 4 || b == 8 || b == 12 || b == 16 || b == 20)
                s.Note(ChTimpani, bass[b], t, 2.0, b >= 12 && b < 20 ? 96 : 72);
            if (b == 0 || b == 12 || b == 20)
            {
                s.Note(ChBell, 62, t, 3.5, 68);
                s.Note(ChBell, 69, t + 0.06, 3.4, 48);
                s.Note(ChBell, 74, t + 0.12, 3.2, 38);
            }
        }

        // Section A: Noble Oboe melody (bars 4-11)
        (int note, double beat, double dur, int vel)[] oboe =
        {
            (69, 16, 1.5, 86), (67, 17.5, 0.5, 76), (65, 18, 1.0, 82), (64, 19, 1.0, 78),
            (67, 20, 2.0, 84), (64, 22, 1.5, 78), (62, 23.5, 0.5, 72),
            (65, 24, 1.5, 86), (69, 25.5, 0.5, 80), (70, 26, 1.0, 84), (69, 27, 1.0, 80),
            (64, 28, 3.5, 84),
            (74, 32, 1.5, 92), (72, 33.5, 0.5, 82), (69, 34, 1.5, 88), (65, 35.5, 0.5, 76),
            (69, 36, 1.5, 90), (72, 37.5, 0.5, 84), (74, 38, 2.0, 94),
            (72, 40, 1.5, 86), (69, 41.5, 0.5, 78), (67, 42, 1.0, 82), (65, 43, 1.0, 78),
            (69, 44, 3.5, 88)
        };
        foreach (var n in oboe) s.Note(ChWind, n.note, n.beat, n.dur, n.vel);

        // Section B/C: Soaring French Horn main theme (bars 12-19)
        (int note, double beat, double dur, int vel)[] horn =
        {
            (62, 48, 1.5, 102), (65, 49.5, 0.5, 90), (69, 50, 2.0, 108),
            (67, 52, 1.5, 96), (64, 53.5, 0.5, 86), (60, 54, 2.0, 98),
            (62, 56, 1.0, 96), (65, 57, 1.0, 100), (70, 58, 2.0, 108),
            (69, 60, 1.5, 104), (65, 61.5, 0.5, 90), (60, 62, 2.0, 96),
            (67, 64, 1.5, 106), (70, 65.5, 0.5, 96), (74, 66, 2.0, 114),
            (72, 68, 1.5, 108), (69, 69.5, 0.5, 94), (65, 70, 2.0, 100),
            (67, 72, 1.5, 104), (64, 73.5, 0.5, 92), (60, 74, 1.0, 94), (64, 75, 1.0, 96),
            (69, 76, 3.6, 108)
        };
        foreach (var n in horn)
        {
            s.Note(ChHorn, n.note, n.beat, n.dur, n.vel);
            s.Note(ChCello, n.note - 12, n.beat, n.dur, n.vel - 18);
        }

        // Gentle closing horn echo (bars 20-23)
        s.Note(ChHorn, 62, 80, 3.2, 80);
        s.Note(ChHorn, 58, 84, 3.2, 74);
        s.Note(ChHorn, 60, 88, 3.2, 76);
        s.Note(ChHorn, 62, 92, 3.8, 72);
        return s;
    }

    // -------------------------------------------------------------------------
    // THEME 2: "Hearth and Timber" (Peacetime Day — A Dorian, 102 BPM, 32 bars)
    // Classic medieval village warmth!
    // -------------------------------------------------------------------------
    private static Score ComposePeacetimeTheme()
    {
        var s = new Score(32);
        s.Program(ChPluck, 6, pan: 38, vol: 84, reverb: 60);  // Harpsichord
        s.Program(ChHarp, 24, pan: 88, vol: 92, reverb: 66);  // Nylon Lute
        s.Program(ChPizz, 45, pan: 72, vol: 90, reverb: 54);  // Pizzicato Strings
        s.Program(ChWind, 73, pan: 52, vol: 94, reverb: 72);  // Flute
        s.Program(ChHorn, 60, pan: 46, vol: 88, reverb: 76);
        s.Program(ChStrings, 48, pan: 64, vol: 76, reverb: 74, chorus: 20);
        s.Program(ChCello, 42, pan: 84, vol: 86, reverb: 66);
        s.Program(ChBass, 43, pan: 68, vol: 82, reverb: 58);
        s.Program(ChCounter, 68, pan: 34, vol: 84, reverb: 72); // Oboe call-and-response counter-melody
        s.Program(ChBell, 14, pan: 82, vol: 54, reverb: 84);

        int[][] chords =
        {
            // A (0-7): Am | G | F | G | Am | G | D | E
            new[]{57,60,64}, new[]{55,59,62}, new[]{53,57,60}, new[]{55,59,62},
            new[]{57,60,64}, new[]{55,59,62}, new[]{50,54,57}, new[]{52,55,59},
            // B (8-15): C | G | Am | Em | F | C | Dm | G
            new[]{48,52,55}, new[]{55,59,62}, new[]{57,60,64}, new[]{52,55,59},
            new[]{53,57,60}, new[]{48,52,55}, new[]{50,53,57}, new[]{55,59,62},
            // A' (16-23)
            new[]{57,60,64}, new[]{55,59,62}, new[]{53,57,60}, new[]{55,59,62},
            new[]{57,60,64}, new[]{59,62,66}, new[]{50,54,57}, new[]{52,56,59},
            // C (24-31): F | G | Am | Em | F | Dm | G | Am
            new[]{53,57,60}, new[]{55,59,62}, new[]{57,60,64}, new[]{52,55,59},
            new[]{53,57,60}, new[]{50,53,57}, new[]{55,59,62}, new[]{57,60,64}
        };
        int[] bass =
        {
            45,43,41,43, 45,43,38,40,
            36,43,45,40, 41,36,38,43,
            45,43,41,43, 45,47,38,40,
            41,43,45,40, 41,38,43,45
        };

        for (int b = 0; b < 32; b++)
        {
            double t = b * 4.0;
            var ch = chords[b];
            // Lute + Harpsichord medieval accompaniment
            s.Chord(ChHarp, ch, t, 1.5, 76, 0.03);
            s.Note(ChHarp, ch[1], t + 1.5, 0.5, 64);
            s.Note(ChHarp, ch[2], t + 2.0, 1.0, 72);
            s.Note(ChHarp, ch[0] + 12, t + 3.0, 0.9, 68);

            if (b >= 4 && b < 28)
            {
                s.Arp(ChPluck, new[] { ch[0], ch[1], ch[2], ch[1] }, t, 8, 0.5, 60, 10);
                // Ornate harpsichord grace flourishes every 4th bar
                if (b % 4 == 3)
                {
                    s.Note(ChPluck, ch[2] + 12, t + 3.0, 0.22, 74);
                    s.Note(ChPluck, ch[1] + 12, t + 3.25, 0.22, 70);
                    s.Note(ChPluck, ch[0] + 12, t + 3.5, 0.42, 76);
                }
            }

            // Pizzicato walking bass
            s.Note(ChPizz, bass[b], t, 0.8, 86);
            s.Note(ChPizz, bass[b] + 7, t + 1.0, 0.6, 70);
            s.Note(ChPizz, bass[b] + 12, t + 2.0, 0.8, 80);
            s.Note(ChPizz, bass[b] + 7, t + 3.0, 0.6, 68);

            // Warm strings, lyrical cello counter-line & horn pads in B/C
            if (b >= 8 && b < 24)
            {
                s.Note(ChCello, bass[b] + 12, t, 1.4, 72);
                s.Note(ChCello, ch[1], t + 1.5, 1.0, 68);
                s.Note(ChCello, ch[2], t + 2.5, 1.4, 74);
            }
            if (b >= 8)
            {
                s.Chord(ChStrings, new[] { ch[0] + 12, ch[1] + 12, ch[2] + 12 }, t, 3.85, b >= 16 && b < 24 ? 64 : 74, 0.04);
                s.Expr(ChStrings, t, 86);
                s.Expr(ChStrings, t + 2.0, 114);
            }
            // Oboe call-and-response echoing flute phrases
            if ((b >= 4 && b < 12 && b % 2 == 1) || (b >= 20 && b < 28 && b % 2 == 1))
            {
                s.Note(ChCounter, ch[2] + 12, t + 1.5, 0.45, 70);
                s.Note(ChCounter, ch[1] + 12, t + 2.0, 0.90, 76);
                s.Note(ChCounter, ch[0] + 12, t + 3.0, 0.85, 72);
            }
            if (b >= 24)
            {
                s.Note(ChBass, bass[b], t, 3.7, 78);
                s.Note(ChHorn, ch[2] + 12, t, 3.6, 72);
            }

            // Medieval marching snare, tambourine & cadence fills
            if (b >= 8 && b < 30)
            {
                s.Drum(54, t + 1.0, 52); // tambourine
                s.Drum(54, t + 3.0, 50);
                if (b % 2 == 1) { s.Drum(38, t + 2.0, 48); s.Drum(38, t + 2.5, 42); }
                if (b % 4 == 3) { s.Drum(38, t + 3.0, 52); s.Drum(38, t + 3.33, 56); s.Drum(38, t + 3.66, 62); }
            }
            if (b == 15 || b == 27) s.Note(ChBell, 69, t + 3.0, 2.5, 58);
        }

        // Playful pastoral Flute melody
        int[] mA = { 69,72,74,76, 74,72,71,67, 69,72,69,65, 67,71,74,71, 69,72,76,79, 76,74,71,67, 69,71,74,78, 76,74,71,68 };
        for (int i = 0; i < mA.Length; i++)
        {
            double beat = 16.0 + i * 1.0; // bars 4-11? 32 beats = 8 bars
            s.Note(ChWind, mA[i], beat, 0.88, i % 4 == 0 ? 96 : 82);
        }
        // Heroic mid-section French Horn (bars 12-19, beats 48-79)
        (int n, double b, double d)[] hornB =
        {
            (65,48,1.5),(69,49.5,0.5),(72,50,2.0), (67,52,1.5),(71,53.5,0.5),(74,54,2.0),
            (69,56,2.0),(64,58,2.0), (67,60,3.5),
            (69,64,1.5),(72,65.5,0.5),(76,66,2.0), (74,68,1.5),(72,69.5,0.5),(69,70,2.0),
            (72,72,1.5),(71,73.5,0.5),(69,74,2.0), (71,76,3.5)
        };
        foreach (var h in hornB) s.Note(ChHorn, h.n, h.b, h.d, 90);
        // Flute reprise with upbeat harmony (bars 20-31)
        for (int i = 0; i < mA.Length; i++)
            s.Note(ChWind, mA[i], 80.0 + i, 0.86, 86);
        // Gentle tail
        s.Note(ChWind, 76, 112, 2.0, 84); s.Note(ChWind, 74, 114, 2.0, 80);
        s.Note(ChWind, 72, 116, 2.0, 82); s.Note(ChWind, 69, 118, 2.0, 78);
        s.Note(ChWind, 71, 120, 2.0, 76); s.Note(ChWind, 67, 122, 2.0, 74);
        s.Note(ChWind, 69, 124, 3.6, 78);
        return s;
    }

    // -------------------------------------------------------------------------
    // THEME 3: "Shadows Over the Fords" (Night — E Minor/Phrygian, 82 BPM, 24 bars)
    // Atmospheric dark-fantasy night theme
    // -------------------------------------------------------------------------
    private static Score ComposeNightTheme()
    {
        var s = new Score(24);
        s.Program(ChBass, 43, pan: 64, vol: 90, reverb: 84);
        s.Program(ChCello, 42, pan: 78, vol: 88, reverb: 86);
        s.Program(ChHarp, 46, pan: 36, vol: 82, reverb: 92);
        s.Program(ChBell, 8, pan: 84, vol: 84, reverb: 98, chorus: 34); // Celesta
        s.Program(ChStrings, 48, pan: 64, vol: 70, reverb: 94, chorus: 28);
        s.Program(ChChoir, 53, pan: 64, vol: 78, reverb: 98, chorus: 36); // Voice Oohs
        s.Program(ChHorn, 60, pan: 46, vol: 88, reverb: 92);
        s.Program(ChTrem, 44, pan: 58, vol: 62, reverb: 96, chorus: 32); // Ethereal tremolo strings
        s.Program(ChCounter, 73, pan: 72, vol: 66, reverb: 94); // Soft nocturnal flute echo

        int[][] chords =
        {
            new[]{52,55,59}, new[]{52,55,59}, new[]{53,57,60}, new[]{52,55,59},
            new[]{48,52,55}, new[]{50,53,57}, new[]{52,55,59}, new[]{51,54,59},
            new[]{52,55,59}, new[]{53,57,60}, new[]{55,58,62}, new[]{53,57,60},
            new[]{48,52,55}, new[]{47,50,54}, new[]{52,55,59}, new[]{52,55,59},
            new[]{53,57,60}, new[]{52,55,59}, new[]{50,53,57}, new[]{48,52,55},
            new[]{47,50,55}, new[]{53,57,60}, new[]{51,54,59}, new[]{52,55,59}
        };
        int[] bass = { 40,40,41,40, 36,38,40,39, 40,41,43,41, 36,35,40,40, 41,40,38,36, 35,41,39,40 };

        for (int b = 0; b < 24; b++)
        {
            double t = b * 4.0;
            var ch = chords[b];
            // Hypnotic slow cello + contrabass pedal ostinato
            s.Note(ChBass, bass[b], t, 3.85, 76);
            s.Note(ChCello, bass[b] + 12, t, 1.85, 68);
            s.Note(ChCello, ch[1], t + 2.0, 1.85, 60);

            // Eerie Harp & Celesta droplets
            s.Note(ChHarp, ch[0] + 12, t + 0.0, 1.4, 62);
            s.Note(ChHarp, ch[2] + 12, t + 1.0, 1.4, 58);
            s.Note(ChHarp, ch[1] + 12, t + 2.5, 1.4, 54);
            if (b % 2 == 0)
            {
                s.Note(ChBell, ch[2] + 24, t + 1.5, 2.2, 58);
                s.Note(ChBell, ch[1] + 24, t + 3.0, 1.8, 52);
            }

            // Whispered choir oohs, tremolo mist shimmer & breathing swells
            if (b >= 4)
            {
                s.Chord(ChStrings, new[] { ch[0] + 12, ch[2] + 12 }, t, 3.9, 58, 0.06);
                s.Chord(ChTrem, new[] { ch[0] + 24, ch[1] + 24 }, t, 3.8, b >= 12 && b < 20 ? 52 : 34, 0.05);
                s.Chord(ChChoir, new[] { ch[0] + 12, ch[1] + 12, ch[2] + 12, ch[0] + 24 }, t, 3.8, b >= 12 && b < 20 ? 74 : 56, 0.05);
                s.Expr(ChChoir, t, 68);
                s.Expr(ChChoir, t + 2.0, b >= 12 && b < 20 ? 116 : 92);
            }
            // Expressive nocturnal cello counter-line & woodwind echo
            if (b >= 8 && b < 20 && b % 2 == 0)
            {
                s.Note(ChCello, ch[2] + 12, t + 0.5, 1.8, 72);
                s.Note(ChCello, ch[1] + 12, t + 2.5, 1.4, 66);
            }
            if (b >= 5 && b < 21 && b % 4 == 1)
                s.Note(ChCounter, ch[2] + 24, t + 2.0, 1.7, 52);
        }

        // Mournful solitary French Horn calls
        (int n, double b, double d, int v)[] horn =
        {
            (64, 16, 2.8, 78), (65, 19, 1.0, 72), (64, 20, 3.6, 80),
            (67, 28, 2.2, 82), (65, 30.2, 0.8, 74), (64, 31, 3.0, 76),
            (71, 48, 2.5, 86), (72, 50.5, 1.5, 80), (67, 52, 2.8, 84), (65, 55, 1.0, 72),
            (64, 56, 3.5, 82), (62, 60, 2.0, 76), (59, 62, 2.0, 72),
            (65, 72, 2.5, 80), (64, 74.5, 1.5, 74), (59, 76, 3.6, 76),
            (64, 88, 4.0, 72), (64, 92, 3.8, 66)
        };
        foreach (var h in horn) s.Note(ChHorn, h.n, h.b, h.d, h.v);
        return s;
    }

    // -------------------------------------------------------------------------
    // THEME 4: "March of the Iron Lords" (Battle — D Minor, 126 BPM, 32 bars)
    // Epic orchestral war march!
    // -------------------------------------------------------------------------
    private static Score ComposeBattleTheme()
    {
        var s = new Score(32);
        s.Program(ChStrings, 48, pan: 52, vol: 98, reverb: 66, chorus: 18);
        s.Program(ChCello, 42, pan: 82, vol: 108, reverb: 56);
        s.Program(ChBass, 43, pan: 72, vol: 104, reverb: 50);
        s.Program(ChHorn, 60, pan: 42, vol: 112, reverb: 72);
        s.Program(ChBrass, 61, pan: 86, vol: 108, reverb: 74); // Brass section
        s.Program(ChChoir, 52, pan: 64, vol: 96, reverb: 84, chorus: 28);
        s.Program(ChTimpani, 47, pan: 56, vol: 116, reverb: 68);
        s.Program(ChTaiko, 116, pan: 70, vol: 118, reverb: 60);
        s.Program(ChCounter, 56, pan: 36, vol: 100, reverb: 72); // Bright heroic Trumpet harmony
        s.Program(ChTrem, 44, pan: 64, vol: 78, reverb: 64);     // Rapid 16th string ostinato drive

        int[] roots =
        {
            38,38,34,36, 38,38,41,33,
            38,34,36,38, 43,41,36,33,
            38,38,34,36, 38,41,43,33,
            38,34,36,41, 43,38,34,33
        };

        for (int b = 0; b < 32; b++)
        {
            double t = b * 4.0;
            int r = roots[b];

            // Driving orchestral war percussion (Taiko + Snare + Bass Drum + Cymbal crashes)
            s.Note(ChTaiko, r + 12, t + 0.0, 0.3, 114);
            s.Note(ChTaiko, r + 12, t + 2.0, 0.3, 102);
            s.Note(ChTaiko, r + 12, t + 3.5, 0.25, 96);
            s.Drum(36, t + 0.0, 112);
            s.Drum(36, t + 1.5, 88);
            s.Drum(36, t + 2.0, 104);
            s.Drum(38, t + 1.0, 96);
            s.Drum(38, t + 3.0, 100);
            if (b % 4 == 3) { s.Drum(38, t + 3.25, 86); s.Drum(38, t + 3.5, 98); s.Drum(38, t + 3.75, 110); }
            if (b == 7 || b == 15 || b == 23 || b == 31)
            {
                // Dramatic Timpani/Taiko triplet war-fill before major sections
                for (int k = 0; k < 6; k++)
                    s.Note(ChTaiko, r + 12, t + 2.0 + k * 0.333, 0.20, 90 + k * 6);
            }
            if (b == 0 || b == 8 || b == 16 || b == 24) s.Drum(49, t, 102); // Crash cymbal

            // Timpani strikes
            if (b % 2 == 0) s.Note(ChTimpani, r, t, 0.9, 106);
            if (b % 4 == 3) { s.Note(ChTimpani, r, t + 2.0, 0.4, 96); s.Note(ChTimpani, r + 7, t + 3.0, 0.5, 108); }

            // Driving staccato low-string spiccato gallop (da-da-da DUM) + rapid 16th string ostinato
            for (int k = 0; k < 4; k++)
            {
                s.Note(ChCello, r + 12, t + k, 0.38, k == 0 ? 104 : 88);
                s.Note(ChCello, r + 12, t + k + 0.5, 0.26, 78);
                s.Note(ChBass, r, t + k, 0.42, k == 0 ? 100 : 80);
                if (b >= 8)
                {
                    s.Note(ChTrem, r + 24, t + k, 0.20, 74);
                    s.Note(ChTrem, r + 24, t + k + 0.25, 0.20, 62);
                    s.Note(ChTrem, r + 24, t + k + 0.50, 0.20, 68);
                    s.Note(ChTrem, r + 24, t + k + 0.75, 0.20, 62);
                }
            }

            // Punchy Brass fifth stabs
            int bv = b >= 16 ? 104 : 86;
            s.Chord(ChBrass, new[] { r + 12, r + 19, r + 24 }, t, 0.85, bv);
            s.Chord(ChBrass, new[] { r + 12, r + 19, r + 24 }, t + 2.0, 0.85, bv - 8);
            if (b >= 8)
                s.Chord(ChStrings, new[] { r + 24, r + 27, r + 31 }, t, 3.8, 76, 0.02);

            // Dramatic Choir Aahs on climax (bars 16-31)
            if (b >= 16)
                s.Chord(ChChoir, new[] { r + 12, r + 19, r + 24 }, t, 3.85, b >= 24 ? 96 : 82, 0.03);
        }

        // Heroic Horn Fanfare Theme (bars 4-15)
        (int n, double b, double d, int v)[] fanfare1 =
        {
            (62,16,0.75,112),(62,16.75,0.25,92),(65,17,1.0,110),(69,18,2.0,118),
            (67,20,1.0,108),(65,21,0.5,96),(64,21.5,0.5,92),(62,22,2.0,114),
            (65,24,1.0,112),(69,25,1.0,114),(70,26,1.0,116),(69,27,1.0,108),
            (64,28,3.2,114),
            (74,32,1.5,120),(72,33.5,0.5,104),(69,34,1.0,112),(70,35,1.0,108),
            (67,36,1.5,112),(65,37.5,0.5,100),(64,38,2.0,110),
            (69,40,1.5,114),(70,41.5,0.5,106),(72,42,1.0,116),(74,43,1.0,120),
            (76,44,1.0,120),(74,45,1.0,116),(69,46,2.0,118),
            (67,48,1.5,112),(65,49.5,0.5,100),(62,50,2.0,114),
            (65,52,1.5,114),(69,53.5,0.5,102),(72,54,2.0,118),
            (70,56,1.5,114),(67,57.5,0.5,104),(64,58,2.0,112),
            (69,60,3.5,120)
        };
        foreach (var f in fanfare1)
        {
            s.Note(ChHorn, f.n, f.b, f.d, f.v);
            s.Note(ChStrings, f.n + 12, f.b, f.d, Math.Max(70, f.v - 20));
        }

        // Climax reprise an octave up with full brass & choir (bars 16-31)
        foreach (var f in fanfare1)
        {
            double nb = f.b + 48.0; // bars 16..27
            if (nb < 112.0)
            {
                s.Note(ChHorn, f.n, nb, f.d, f.v);
                s.Note(ChBrass, f.n + 12, nb, f.d, Math.Max(75, f.v - 18));
                // Trumpet harmony 3rds/5ths doubling the Horn fanfare in the climax!
                s.Note(ChCounter, f.n + 4, nb, f.d, Math.Max(70, f.v - 22));
                s.Note(ChCounter, f.n + 7, nb, f.d, Math.Max(68, f.v - 28));
            }
        }
        // Final driving cadence bars 28-31 (beats 112-127)
        s.Note(ChHorn, 74, 112, 1.5, 122); s.Note(ChHorn, 72, 113.5, 0.5, 108); s.Note(ChHorn, 69, 114, 2.0, 120);
        s.Note(ChCounter, 78, 112, 1.5, 104); s.Note(ChCounter, 76, 113.5, 0.5, 96); s.Note(ChCounter, 74, 114, 2.0, 108);
        s.Note(ChHorn, 70, 116, 2.0, 118); s.Note(ChHorn, 67, 118, 2.0, 114);
        s.Note(ChCounter, 74, 116, 2.0, 104); s.Note(ChCounter, 72, 118, 2.0, 100);
        s.Note(ChHorn, 69, 120, 2.0, 120); s.Note(ChHorn, 65, 122, 2.0, 114);
        s.Note(ChHorn, 64, 124, 3.6, 118);
        s.Note(ChCounter, 76, 124, 3.6, 108);
        return s;
    }

    // -------------------------------------------------------------------------
    // 5. Xeno Hive Sci-Fi / Bio-Horror Theme (96 BPM, 24 bars, D Phrygian / Locust)
    // -------------------------------------------------------------------------
    private static Score ComposeXenoTheme()
    {
        var s = new Score(24);
        const int ChSub = 0, ChPad = 1, ChLead = 2, ChPulse = 3, ChChime = 4, ChHorn = 5;
        s.Program(ChSub, 38, 64, 114, 52, 26);    // Synth Bass 1 (deep hive pulse)
        s.Program(ChPad, 95, 58, 86, 108, 48);    // Sweep Pad (alien atmosphere)
        s.Program(ChLead, 81, 70, 82, 86, 36);    // Saw Lead (muted eerie melody)
        s.Program(ChPulse, 45, 42, 92, 62, 18);   // Pizzicato Strings (chittering ostinato)
        s.Program(ChChime, 98, 92, 74, 112, 42);  // Crystal (bioluminescent shimmer)
        s.Program(ChHorn, 42, 64, 96, 86, 22);    // Cello (dark organic swell)

        int[][] roots =
        {
            new[] { 38, 45, 49, 53 }, // Dm/addb9 vibe
            new[] { 39, 46, 51, 55 }, // Eb (Phrygian tension!)
            new[] { 36, 43, 48, 51 }, // Cm
            new[] { 37, 44, 49, 52 }  // Db
        };

        for (int bar = 0; bar < 24; bar++)
        {
            double b = bar * 4.0;
            int[] ch = roots[(bar / 2) % roots.Length];
            int root = ch[0];

            // Deep pulsing alien hive heartbeat
            for (int k = 0; k < 8; k++)
                s.Note(ChSub, k % 4 == 0 ? root - 12 : (k % 2 == 0 ? root : root + 1), b + k * 0.5, 0.36, k % 4 == 0 ? 116 : 86);

            // Chittering rhythmic pizzicato ostinato
            s.Arp(ChPulse, new[] { ch[1] + 12, ch[2] + 12, ch[3] + 12, ch[1] + 24 }, b, 8, 0.5, 74, 16);

            // Creepy sweeping bio-pad
            if (bar % 2 == 0)
                s.Chord(ChPad, new[] { ch[1], ch[2], ch[3] }, b, 7.8, 72, 0.22);

            // Organic cello growl on alternating bars
            if (bar >= 4 && bar % 2 == 0)
            {
                s.Note(ChHorn, root + 12, b, 3.8, 92);
                s.Note(ChHorn, root + 13, b + 4.0, 3.8, 86);
            }

            // Alien tribal/chitin percussion
            s.Drum(35, b, 108);
            s.Drum(43, b + 1.5, 78);
            s.Drum(41, b + 2.0, 92);
            s.Drum(45, b + 3.0, 82);
            if (bar >= 8)
            {
                s.Drum(44, b + 0.5, 62);
                s.Drum(42, b + 2.5, 68);
                s.Drum(37, b + 3.5, 74);
            }

            // Bioluminescent crystal pings
            if (bar % 4 == 0 || bar % 4 == 3)
            {
                s.Note(ChChime, ch[3] + 24, b + 1.0, 2.2, 72);
                s.Note(ChChime, ch[2] + 36, b + 2.5, 1.8, 66);
            }
        }

        // Haunting Phrygian Cerebrate motif (bars 8-22)
        int[] motif = { 62, 63, 62, 57, 62, 67, 65, 63, 62, 61, 62, 69 };
        double[] times = { 32, 34, 35.5, 36, 40, 42, 43.5, 44, 48, 50, 51.5, 52 };
        for (int i = 0; i < motif.Length; i++)
        {
            s.Note(ChLead, motif[i], times[i], 1.65, 92);
            s.Note(ChHorn, motif[i] - 12, times[i], 1.85, 84);
            s.Note(ChLead, motif[i] + 12, times[i] + 32.0, 1.55, 88);
        }
        return s;
    }

    // -------------------------------------------------------------------------
    // 6. "Banners of the Iron Crown" (Crown March — G Dorian, 112 BPM, 24 bars)
    // Proud medieval garrison march with snare cadence, lute/harp, horns & trumpet
    // -------------------------------------------------------------------------
    private static Score ComposeCrownMarchTheme()
    {
        var s = new Score(24);
        s.Program(ChHarp, 46, pan: 36, vol: 90, reverb: 68);
        s.Program(ChStrings, 48, pan: 52, vol: 92, reverb: 72);
        s.Program(ChCello, 42, pan: 84, vol: 100, reverb: 60);
        s.Program(ChBass, 43, pan: 72, vol: 96, reverb: 56);
        s.Program(ChHorn, 60, pan: 44, vol: 106, reverb: 78);
        s.Program(ChCounter, 56, pan: 78, vol: 92, reverb: 76); // Trumpet
        s.Program(ChPluck, 24, pan: 92, vol: 84, reverb: 60);   // Nylon lute
        s.Program(ChTimpani, 47, pan: 58, vol: 104, reverb: 68);

        // G Dorian progression
        int[][] chords =
        {
            new[]{55,58,62}, new[]{55,58,62}, new[]{53,57,60}, new[]{55,58,62},
            new[]{51,55,58}, new[]{53,57,60}, new[]{55,58,62}, new[]{57,60,62},
            new[]{55,58,62}, new[]{58,62,65}, new[]{53,57,60}, new[]{55,58,62},
            new[]{50,53,57}, new[]{51,55,58}, new[]{53,57,60}, new[]{50,54,57},
            new[]{55,58,62}, new[]{53,57,60}, new[]{51,55,58}, new[]{55,58,62},
            new[]{53,57,60}, new[]{55,58,62}, new[]{50,54,57}, new[]{55,58,62}
        };
        int[] bass = { 43,43,41,43, 39,41,43,45, 43,46,41,43, 38,39,41,38, 43,41,39,43, 41,43,38,43 };

        for (int b = 0; b < 24; b++)
        {
            double t = b * 4.0;
            var ch = chords[b];
            int r = bass[b];

            // Proud snare & field drum march cadence
            s.Drum(36, t + 0.0, 96);
            s.Drum(36, t + 2.0, 90);
            s.Drum(38, t + 1.0, 74);
            s.Drum(38, t + 3.0, 78);
            s.Drum(38, t + 3.5, 62);
            if (b % 4 == 3) { s.Drum(38, t + 2.5, 66); s.Drum(38, t + 3.25, 76); s.Drum(38, t + 3.75, 88); }
            if (b % 2 == 0) s.Note(ChTimpani, r, t, 0.8, 92);

            // Walking cello + bass + lute arpeggio
            s.Note(ChBass, r, t, 1.85, 88);
            s.Note(ChBass, r + 7, t + 2.0, 1.85, 82);
            s.Arp(ChPluck, new[] { ch[0], ch[1], ch[2], ch[1] + 12 }, t, 8, 0.5, 66, 12);
            s.Arp(ChHarp, new[] { ch[0] + 12, ch[2] + 12, ch[1] + 12, ch[2] + 12 }, t, 4, 1.0, 56, 8);
            s.Chord(ChStrings, new[] { ch[0] + 12, ch[1] + 12, ch[2] + 12 }, t, 3.8, b >= 12 ? 78 : 62, 0.03);
            s.Note(ChCello, r + 12, t, 0.9, 82);
            s.Note(ChCello, r + 12, t + 2.0, 0.9, 76);
        }

        // Noble horn march theme
        (int n, double b, double d, int v)[] mel =
        {
            (67,8,1.5,104),(69,9.5,0.5,92),(70,10,1.0,106),(74,11,1.0,110),
            (72,12,1.5,104),(70,13.5,0.5,92),(69,14,2.0,100),
            (67,16,1.0,104),(65,17,1.0,96),(67,18,1.0,104),(70,19,1.0,108),
            (69,20,3.2,106),
            (74,32,1.5,112),(72,33.5,0.5,98),(70,34,1.0,106),(69,35,1.0,100),
            (67,36,1.5,108),(69,37.5,0.5,96),(70,38,2.0,106),
            (72,40,1.0,110),(74,41,1.0,112),(75,42,1.0,114),(74,43,1.0,108),
            (70,44,3.4,110),
            // Trumpet reprise bars 16-22
            (67,64,1.5,108),(70,65.5,0.5,98),(74,66,2.0,114),
            (72,68,1.5,106),(70,69.5,0.5,96),(69,70,2.0,104),
            (67,72,2.0,110),(69,74,1.0,102),(70,75,1.0,106),
            (66,76,2.0,104),(62,78,2.0,96),
            (67,80,3.8,112)
        };
        foreach (var m in mel)
        {
            s.Note(ChHorn, m.n, m.b, m.d, m.v);
            if (m.b >= 64) s.Note(ChCounter, m.n + 12, m.b, m.d, Math.Max(68, m.v - 16));
        }
        return s;
    }

    // -------------------------------------------------------------------------
    // 7. "Siege of Ash & Steel" (Crown Siege — C Minor, 134 BPM, 28 bars)
    // Relentless orchestral battle-siege anthem
    // -------------------------------------------------------------------------
    private static Score ComposeCrownSiegeTheme()
    {
        var s = new Score(28);
        s.Program(ChStrings, 48, pan: 50, vol: 100, reverb: 64);
        s.Program(ChCello, 42, pan: 84, vol: 112, reverb: 52);
        s.Program(ChBass, 43, pan: 70, vol: 108, reverb: 46);
        s.Program(ChHorn, 60, pan: 40, vol: 114, reverb: 70);
        s.Program(ChBrass, 61, pan: 86, vol: 112, reverb: 72);
        s.Program(ChChoir, 52, pan: 64, vol: 102, reverb: 86, chorus: 30);
        s.Program(ChTimpani, 47, pan: 56, vol: 118, reverb: 66);
        s.Program(ChTaiko, 116, pan: 68, vol: 120, reverb: 58);
        s.Program(ChTrem, 44, pan: 62, vol: 84, reverb: 62);
        s.Program(ChBell, 14, pan: 30, vol: 86, reverb: 90); // Tubular bells

        int[] roots =
        {
            36,36,32,34, 36,36,39,31,
            36,32,34,36, 41,39,34,31,
            36,36,32,34, 36,39,41,31,
            41,39,32,31
        };

        for (int b = 0; b < 28; b++)
        {
            double t = b * 4.0;
            int r = roots[b];

            // Thunderous double-kick + Taiko + Snare siege groove
            s.Note(ChTaiko, r + 12, t, 0.25, 118);
            s.Note(ChTaiko, r + 12, t + 1.5, 0.25, 102);
            s.Note(ChTaiko, r + 12, t + 2.0, 0.25, 112);
            s.Note(ChTaiko, r + 12, t + 3.0, 0.25, 108);
            s.Drum(36, t, 116); s.Drum(36, t + 0.5, 92); s.Drum(36, t + 2.0, 112); s.Drum(36, t + 2.5, 92);
            s.Drum(38, t + 1.0, 102); s.Drum(38, t + 3.0, 106);
            if (b % 4 == 0) s.Drum(49, t, 106);
            if (b % 4 == 0 && b >= 8) s.Note(ChBell, r + 24, t, 2.5, 94);
            if (b % 2 == 0) s.Note(ChTimpani, r, t, 0.8, 112);

            // Rapid 16th-note tremolo + spiccato gallop
            for (int k = 0; k < 4; k++)
            {
                s.Note(ChCello, r + 12, t + k, 0.34, k == 0 ? 112 : 96);
                s.Note(ChCello, r + 12, t + k + 0.5, 0.22, 86);
                s.Note(ChBass, r, t + k, 0.38, k == 0 ? 106 : 88);
                s.Note(ChTrem, r + 24, t + k, 0.18, 78);
                s.Note(ChTrem, r + 24, t + k + 0.25, 0.18, 66);
                s.Note(ChTrem, r + 24, t + k + 0.5, 0.18, 72);
                s.Note(ChTrem, r + 24, t + k + 0.75, 0.18, 66);
            }

            s.Chord(ChBrass, new[] { r + 12, r + 19, r + 24 }, t, 0.75, 104);
            s.Chord(ChBrass, new[] { r + 12, r + 19, r + 24 }, t + 2.0, 0.75, 96);
            if (b >= 8) s.Chord(ChChoir, new[] { r + 12, r + 15, r + 19, r + 24 }, t, 3.85, b >= 16 ? 104 : 86, 0.02);
        }

        // Urgent C-minor siege fanfare
        int[] notes = { 60,63,67,68, 67,63,62,60, 67,70,72,67, 68,67,63,62 };
        for (int i = 0; i < notes.Length; i++)
        {
            double beat = 16.0 + i * 2.0;
            s.Note(ChHorn, notes[i], beat, 1.75, 118);
            s.Note(ChStrings, notes[i] + 12, beat, 1.75, 96);
            s.Note(ChHorn, notes[i], beat + 48.0, 1.75, 122);
            s.Note(ChBrass, notes[i] + 7, beat + 48.0, 1.75, 106);
        }
        return s;
    }

    // -------------------------------------------------------------------------
    // 8. "Breathing Abyss" (Creepy Alien Bio-Ambient — C# Locrian, 74 BPM, 24 bars)
    // Slow ominous heartbeat, dissonant tritone/m2 bowed swells, echoing chitin ticks,
    // eerie bioluminescent crystal droplets, whispered dark choir
    // -------------------------------------------------------------------------
    private static Score ComposeXenoAmbientTheme()
    {
        var s = new Score(24);
        const int ChSub = 0, ChPad = 1, ChTrem = 2, ChCello = 3, ChChime = 4, ChChoir = 5, ChBowed = 6, ChTick = 7;
        s.Program(ChSub, 39, pan: 64, vol: 112, reverb: 86, chorus: 34);     // Synth Bass 2 (deep organic sub-thrum)
        s.Program(ChPad, 96, pan: 58, vol: 92, reverb: 118, chorus: 56);     // Ice Rain / Ethereal eerie pad
        s.Program(ChTrem, 44, pan: 34, vol: 74, reverb: 112, chorus: 44);    // Tremolo Strings (unsettling minor 2nd)
        s.Program(ChCello, 42, pan: 82, vol: 94, reverb: 108, chorus: 24);   // Bowed dark cello growl
        s.Program(ChChime, 98, pan: 96, vol: 70, reverb: 120, chorus: 48);   // Crystal bio-spores
        s.Program(ChChoir, 54, pan: 64, vol: 76, reverb: 122, chorus: 52);   // Synth Voice (alien whisper)
        s.Program(ChBowed, 92, pan: 42, vol: 84, reverb: 118, chorus: 46);   // Bowed Glass (sci-fi horror!)
        s.Program(ChTick, 115, pan: 76, vol: 68, reverb: 96);                // Woodblock (distant chitin ticks)

        int[][] clusters =
        {
            new[]{37,43,44}, // C# + G (tritone!) + D (minor 2nd!)
            new[]{36,42,43}, // C + F# + G
            new[]{37,38,43}, // C# + D + G
            new[]{35,41,42}  // B + F + F#
        };

        for (int b = 0; b < 24; b++)
        {
            double t = b * 4.0;
            var cl = clusters[(b / 2) % clusters.Length];

            // Slow living alien heartbeat (lub-dub every bar)
            s.Note(ChSub, cl[0] - 12, t + 0.0, 0.72, 108);
            s.Note(ChSub, cl[0] - 12, t + 0.65, 0.45, 76);
            if (b % 2 == 1) s.Note(ChSub, cl[0] - 11, t + 2.5, 0.90, 62);

            // Dissonant slow-breathing alien pad & bowed glass
            if (b % 2 == 0)
            {
                s.Chord(ChPad, new[] { cl[0] + 12, cl[1] + 12, cl[2] + 12 }, t, 7.8, 72, 0.45);
                s.Note(ChBowed, cl[1] + 24, t + 0.5, 6.8, 66);
                s.Note(ChBowed, cl[2] + 24, t + 1.5, 5.8, 56);
            }

            // Creepy minor-second tremolo shimmer swells
            if (b >= 2)
            {
                s.Chord(ChTrem, new[] { cl[0] + 24, cl[0] + 25 }, t, 3.8, b % 4 == 2 ? 62 : 42, 0.25);
                s.Expr(ChTrem, t, 36);
                s.Expr(ChTrem, t + 2.0, b >= 12 ? 94 : 74);
            }

            // Dark cello horror groan
            if (b % 3 == 0)
                s.Note(ChCello, cl[0], t, 3.6, 86);
            else if (b % 3 == 2)
                s.Note(ChCello, cl[1], t + 1.0, 2.8, 74);

            // Whispered alien choir abyss
            if (b >= 4 && b % 4 == 0)
                s.Chord(ChChoir, new[] { cl[0] + 12, cl[1] + 12 }, t, 7.2, 68, 0.6);

            // Unsettling echoing chitin ticks in the dark
            if (b % 2 == 0)
            {
                s.Note(ChTick, 76, t + 1.25, 0.08, 48);
                s.Note(ChTick, 71, t + 1.50, 0.08, 38);
                s.Note(ChTick, 67, t + 3.25, 0.08, 52);
            }
            else
            {
                s.Note(ChTick, 79, t + 0.75, 0.08, 42);
                s.Note(ChTick, 72, t + 2.75, 0.08, 46);
                s.Note(ChTick, 72, t + 3.00, 0.08, 32);
            }

            // Sparse bioluminescent crystal droplets
            if (b % 3 == 1)
            {
                s.Note(ChChime, cl[2] + 36, t + 1.8, 2.8, 64);
                s.Note(ChChime, cl[1] + 48, t + 3.1, 2.2, 48);
            }
        }
        return s;
    }

    // -------------------------------------------------------------------------
    // 9. "Tide of Carapace" (Xeno Swarm Combat — D Phrygian Dom, 132 BPM, 28 bars)
    // Terrifying frantic alien swarm rush
    // -------------------------------------------------------------------------
    private static Score ComposeXenoSwarmTheme()
    {
        var s = new Score(28);
        const int ChSub = 0, ChPizz = 1, ChLead = 2, ChPad = 3, ChCello = 4, ChTaiko = 5, ChTrem = 6;
        s.Program(ChSub, 38, pan: 64, vol: 120, reverb: 48, chorus: 32);
        s.Program(ChPizz, 45, pan: 36, vol: 100, reverb: 58);
        s.Program(ChLead, 81, pan: 72, vol: 96, reverb: 84, chorus: 40);
        s.Program(ChPad, 95, pan: 64, vol: 84, reverb: 96, chorus: 44);
        s.Program(ChCello, 42, pan: 84, vol: 112, reverb: 54);
        s.Program(ChTaiko, 116, pan: 52, vol: 120, reverb: 56);
        s.Program(ChTrem, 44, pan: 48, vol: 86, reverb: 68);

        int[][] phryg =
        {
            new[]{38,39,42,45}, // D Phrygian dominant (D Eb F# A)
            new[]{39,42,45,46},
            new[]{36,38,42,43},
            new[]{37,38,43,44}
        };

        for (int b = 0; b < 28; b++)
        {
            double t = b * 4.0;
            var sc = phryg[(b / 2) % phryg.Length];
            int r = sc[0];

            // Frantic skittering swarm percussion
            s.Note(ChTaiko, r + 12, t, 0.22, 118);
            s.Note(ChTaiko, r + 12, t + 1.0, 0.20, 96);
            s.Note(ChTaiko, r + 12, t + 1.5, 0.20, 108);
            s.Note(ChTaiko, r + 12, t + 2.5, 0.20, 104);
            s.Note(ChTaiko, r + 12, t + 3.5, 0.20, 112);
            s.Drum(35, t, 118); s.Drum(35, t + 2.0, 114);
            s.Drum(37, t + 0.5, 84); s.Drum(37, t + 1.5, 92); s.Drum(37, t + 2.5, 86); s.Drum(37, t + 3.25, 96);
            s.Drum(44, t + 0.25, 68); s.Drum(44, t + 0.75, 72); s.Drum(44, t + 1.75, 76); s.Drum(44, t + 3.75, 82);

            // Aggressive pulsing sub bass
            for (int k = 0; k < 8; k++)
                s.Note(ChSub, k % 4 == 3 ? r + 1 : r, t + k * 0.5, 0.30, k % 2 == 0 ? 118 : 96);

            // Skittering 16th pizzicato swarm arpeggio
            s.Arp(ChPizz, new[] { sc[0] + 24, sc[1] + 24, sc[2] + 24, sc[3] + 24, sc[1] + 36, sc[0] + 24 }, t, 12, 0.333, 86, 16);

            // Saw-teeth cello & tremolo stabs
            s.Note(ChCello, r + 12, t, 0.45, 110);
            s.Note(ChCello, r + 13, t + 1.5, 0.45, 104);
            s.Note(ChCello, r + 18, t + 3.0, 0.65, 112);
            if (b >= 8)
                s.Chord(ChTrem, new[] { r + 24, r + 25, r + 30 }, t, 3.8, 80, 0.02);
            if (b % 4 == 0)
                s.Chord(ChPad, new[] { r + 12, r + 13, r + 19 }, t, 7.6, 70, 0.12);
        }

        // Shrieking alien saw-lead combat motif
        int[] shriek = { 62,63,66,63, 62,69,68,66, 63,62,61,62, 74,73,69,66 };
        for (int i = 0; i < shriek.Length; i++)
        {
            double beat = 16.0 + i * 2.0;
            s.Note(ChLead, shriek[i], beat, 1.45, 102);
            s.Note(ChLead, shriek[i] + 12, beat + 48.0, 1.45, 98);
        }
        return s;
    }

    // -------------------------------------------------------------------------
    // 10. "Reckoning of Valenreach" (Boss / Finale — E Phrygian, 138 BPM, 24 bars)
    // Apocalyptic boss fight theme with tubular bells, war choir, blazing brass
    // -------------------------------------------------------------------------
    private static Score ComposeBossFinaleTheme()
    {
        var s = new Score(24);
        s.Program(ChStrings, 48, pan: 48, vol: 102, reverb: 68);
        s.Program(ChCello, 42, pan: 84, vol: 116, reverb: 52);
        s.Program(ChBass, 43, pan: 72, vol: 112, reverb: 48);
        s.Program(ChHorn, 60, pan: 40, vol: 118, reverb: 76);
        s.Program(ChBrass, 61, pan: 84, vol: 116, reverb: 78);
        s.Program(ChChoir, 52, pan: 64, vol: 114, reverb: 92, chorus: 36);
        s.Program(ChTimpani, 47, pan: 56, vol: 122, reverb: 72);
        s.Program(ChTaiko, 116, pan: 68, vol: 124, reverb: 62);
        s.Program(ChBell, 14, pan: 32, vol: 98, reverb: 98);
        s.Program(ChTrem, 44, pan: 60, vol: 88, reverb: 66);

        int[] roots = { 40,41,40,38, 40,41,43,39, 40,36,38,40, 41,43,38,39, 40,41,40,36, 38,41,39,40 };
        for (int b = 0; b < 24; b++)
        {
            double t = b * 4.0;
            int r = roots[b];
            if (b % 2 == 0) s.Note(ChBell, r + 24, t, 2.8, 108);
            s.Note(ChTaiko, r, t, 0.25, 122); s.Note(ChTaiko, r, t + 1.5, 0.25, 110);
            s.Note(ChTaiko, r, t + 2.0, 0.25, 118); s.Note(ChTaiko, r, t + 3.5, 0.25, 112);
            s.Drum(36, t, 120); s.Drum(36, t + 0.5, 98); s.Drum(36, t + 2.0, 116); s.Drum(36, t + 2.5, 98);
            s.Drum(38, t + 1.0, 108); s.Drum(38, t + 3.0, 112);
            if (b % 4 == 0) s.Drum(49, t, 114);
            s.Note(ChTimpani, r - 12, t, 0.9, 118);
            s.Note(ChTimpani, r - 5, t + 3.0, 0.6, 112);

            for (int k = 0; k < 4; k++)
            {
                s.Note(ChCello, r, t + k, 0.34, 114);
                s.Note(ChCello, r, t + k + 0.5, 0.22, 96);
                s.Note(ChBass, r - 12, t + k, 0.38, 110);
                s.Note(ChTrem, r + 12, t + k, 0.18, 82);
                s.Note(ChTrem, r + 12, t + k + 0.5, 0.18, 76);
            }
            s.Chord(ChChoir, new[] { r + 12, r + 15, r + 19, r + 24 }, t, 3.85, 110, 0.02);
            s.Chord(ChBrass, new[] { r + 12, r + 19, r + 24 }, t, 1.4, 112);
            s.Chord(ChBrass, new[] { r + 12, r + 19, r + 24 }, t + 2.0, 1.2, 106);
        }

        int[] apex = { 64,65,64,62, 64,67,69,68, 76,75,72,69, 71,69,65,64 };
        for (int i = 0; i < apex.Length; i++)
        {
            double beat = 16.0 + i * 2.0;
            s.Note(ChHorn, apex[i], beat, 1.8, 122);
            s.Note(ChBrass, apex[i] + 12, beat, 1.8, 102);
            s.Note(ChHorn, apex[i], beat + 40.0, 1.8, 124);
        }
        return s;
    }

    // -------------------------------------------------------------------------
    // 11. "Pages of the Fallen" (Cutscene & Lore — A Minor, 80 BPM, 16 bars)
    // Gentle harp arpeggios, expressive solo cello & oboe, warm strings & horn
    // -------------------------------------------------------------------------
    private static Score ComposeCutsceneDramaTheme()
    {
        var s = new Score(16);
        s.Program(ChHarp, 46, pan: 36, vol: 92, reverb: 96);
        s.Program(ChStrings, 48, pan: 58, vol: 84, reverb: 102);
        s.Program(ChCello, 42, pan: 78, vol: 100, reverb: 92);
        s.Program(ChWind, 68, pan: 66, vol: 90, reverb: 98);  // Oboe
        s.Program(ChHorn, 60, pan: 46, vol: 84, reverb: 104);
        s.Program(ChBass, 43, pan: 64, vol: 78, reverb: 84);

        int[][] chords =
        {
            new[]{57,60,64}, new[]{53,57,60}, new[]{55,59,62}, new[]{52,55,59},
            new[]{57,60,64}, new[]{50,53,57}, new[]{53,57,60}, new[]{52,56,59},
            new[]{57,60,64}, new[]{55,59,62}, new[]{53,57,60}, new[]{50,53,57},
            new[]{52,55,59}, new[]{53,57,60}, new[]{52,56,59}, new[]{57,60,64}
        };
        int[] bass = { 45,41,43,40, 45,38,41,40, 45,43,41,38, 40,41,40,45 };

        for (int b = 0; b < 16; b++)
        {
            double t = b * 4.0;
            var ch = chords[b];
            s.Note(ChBass, bass[b], t, 3.85, 76);
            s.Arp(ChHarp, new[] { ch[0], ch[1], ch[2], ch[0] + 12, ch[2], ch[1] }, t, 6, 0.666, 66, 10);
            s.Chord(ChStrings, new[] { ch[0] + 12, ch[1] + 12, ch[2] + 12 }, t, 3.9, b >= 4 ? 68 : 52, 0.08);
            s.Note(ChCello, ch[0], t, 1.9, 86);
            s.Note(ChCello, ch[2], t + 2.0, 1.9, 80);
        }

        (int n, double b, double d, int v)[] oboe =
        {
            (69,8,2.0,88),(72,10,1.5,90),(71,11.5,0.5,82),(69,12,2.5,88),(64,14.5,1.5,80),
            (65,16,2.0,86),(69,18,2.0,92),(67,20,3.2,86),
            (72,24,2.0,92),(74,26,1.0,90),(76,27,1.0,96),(71,28,3.6,88),
            (69,36,2.5,90),(71,38.5,1.5,86),(72,40,2.5,92),(69,42.5,1.5,84),
            (68,48,2.5,86),(64,50.5,1.5,80),(69,56,4.0,88),(69,60,3.8,76)
        };
        foreach (var o in oboe)
        {
            s.Note(ChWind, o.n, o.b, o.d, o.v);
            if (o.b >= 36) s.Note(ChHorn, o.n - 12, o.b, o.d, Math.Max(60, o.v - 18));
        }
        return s;
    }

    // -------------------------------------------------------------------------
    // v0.49.0: Triumphant Royal Victory Fanfare (D Major, 118 BPM, 16 bars)
    // -------------------------------------------------------------------------
    private static Score ComposeVictoryFanfareTheme()
    {
        var s = new Score(16);
        const int ChTimp = 8;
        s.Program(ChHorn, 60, pan: 42, vol: 108, reverb: 96);     // French Horns
        s.Program(ChBrass, 56, pan: 84, vol: 102, reverb: 92);    // Royal Trumpet
        s.Program(ChStrings, 48, pan: 64, vol: 92, reverb: 96);   // Lush Strings
        s.Program(ChChoir, 52, pan: 64, vol: 78, reverb: 108);    // Choir Aahs
        s.Program(ChTimp, 47, pan: 64, vol: 102, reverb: 78);     // Timpani
        s.Program(ChBass, 43, pan: 64, vol: 88, reverb: 76);      // Contrabass

        int[][] chords =
        {
            new[]{62,66,69}, new[]{59,62,66}, new[]{55,59,62}, new[]{57,61,64},
            new[]{62,66,69}, new[]{64,67,71}, new[]{55,59,62}, new[]{57,61,64},
            new[]{62,66,69}, new[]{59,62,66}, new[]{55,59,62}, new[]{57,61,64},
            new[]{62,66,69}, new[]{55,59,62}, new[]{57,61,64}, new[]{62,66,69}
        };
        int[] bass = { 38,35,31,33, 38,40,31,33, 38,35,31,33, 38,31,33,38 };

        for (int b = 0; b < 16; b++)
        {
            double t = b * 4.0;
            var ch = chords[b];
            s.Note(ChBass, bass[b], t, 3.85, 86);
            s.Chord(ChStrings, new[] { ch[0], ch[1], ch[2], ch[0] + 12 }, t, 3.9, 82, 0.04);
            if (b >= 4) s.Chord(ChChoir, new[] { ch[0] + 12, ch[1] + 12 }, t, 3.9, 72, 0.06);
            if (b % 2 == 0) { s.Note(ChTimp, bass[b] + 12, t, 0.6, 98); s.Note(ChTimp, bass[b] + 12, t + 2.0, 0.5, 76); }
            else { s.Note(ChTimp, bass[b] + 12, t + 3.0, 0.45, 82); s.Note(ChTimp, bass[b] + 12, t + 3.5, 0.45, 90); }
        }
        (int n, double b, double d, int v)[] fanfare =
        {
            (62,0,0.5,104),(62,0.5,0.5,100),(66,1,1.0,108),(69,2,2.0,112),
            (71,4,1.5,108),(69,5.5,0.5,102),(66,6,2.0,104),
            (67,8,1.0,106),(69,9,1.0,108),(71,10,2.0,112),(69,12,3.6,110),
            (74,16,1.5,112),(73,17.5,0.5,104),(71,18,2.0,108),
            (76,20,1.5,114),(74,21.5,0.5,104),(71,22,2.0,106),
            (74,24,1.0,110),(71,25,1.0,106),(69,26,2.0,110),(73,28,3.8,112),
            (74,32,0.75,114),(74,32.75,0.25,100),(78,33,1.5,116),(76,34.5,1.5,110),
            (74,40,1.5,112),(76,41.5,0.5,106),(78,42,2.0,116),(76,44,3.8,114),
            (74,48,1.5,112),(71,49.5,0.5,102),(69,50,2.0,110),
            (67,52,1.5,108),(69,53.5,0.5,104),(73,56,4.0,114),
            (74,60,3.9,118)
        };
        foreach (var f in fanfare)
        {
            s.Note(ChBrass, f.n, f.b, f.d, f.v);
            s.Note(ChHorn, f.n - 12, f.b, f.d, Math.Max(70, f.v - 10));
        }
        return s;
    }

    // -------------------------------------------------------------------------
    // v0.49.0: Somber Orchestral Defeat Elegy (D Minor, 68 BPM, 16 bars)
    // -------------------------------------------------------------------------
    private static Score ComposeDefeatElegyTheme()
    {
        var s = new Score(16);
        s.Program(ChCello, 42, pan: 72, vol: 98, reverb: 112);    // Solo Cello
        s.Program(ChStrings, 48, pan: 52, vol: 78, reverb: 116);  // Soft Strings
        s.Program(ChChoir, 52, pan: 64, vol: 66, reverb: 120);    // Mournful Choir
        s.Program(ChHorn, 60, pan: 46, vol: 76, reverb: 114);     // Distant Horn
        s.Program(ChBass, 43, pan: 64, vol: 72, reverb: 96);

        int[][] chords =
        {
            new[]{50,53,57}, new[]{46,50,53}, new[]{48,52,55}, new[]{45,48,52},
            new[]{50,53,57}, new[]{43,46,50}, new[]{46,50,53}, new[]{45,49,52},
            new[]{50,53,57}, new[]{48,52,55}, new[]{46,50,53}, new[]{43,46,50},
            new[]{45,48,52}, new[]{46,50,53}, new[]{45,49,52}, new[]{50,53,57}
        };
        int[] bass = { 38,34,36,33, 38,31,34,33, 38,36,34,31, 33,34,33,38 };

        for (int b = 0; b < 16; b++)
        {
            double t = b * 4.0;
            var ch = chords[b];
            s.Note(ChBass, bass[b], t, 3.9, 68);
            s.Chord(ChStrings, new[] { ch[0] + 12, ch[1] + 12, ch[2] + 12 }, t, 3.95, 58, 0.14);
            if (b >= 4) s.Chord(ChChoir, new[] { ch[0] + 12, ch[2] + 12 }, t, 3.95, 50, 0.18);
        }
        (int n, double b, double d, int v)[] elegy =
        {
            (57,0,3.5,86),(58,4,2.5,82),(57,6.5,1.5,76),(55,8,3.8,80),(52,12,3.8,74),
            (57,16,2.0,88),(60,18,2.0,90),(58,20,3.6,86),(53,24,2.0,78),(55,26,2.0,80),(52,28,3.8,74),
            (62,32,2.5,92),(60,34.5,1.5,82),(58,36,3.8,84),(57,40,2.5,82),(55,42.5,1.5,76),(53,44,3.8,78),
            (52,48,2.5,76),(50,50.5,1.5,72),(52,52,2.0,74),(53,54,2.0,78),(52,56,3.8,74),(50,60,3.9,72)
        };
        foreach (var e in elegy)
        {
            s.Note(ChCello, e.n, e.b, e.d, e.v);
            if (e.b >= 16 && e.b < 48) s.Note(ChHorn, e.n, e.b, e.d, Math.Max(46, e.v - 22));
        }
        return s;
    }

    // -------------------------------------------------------------------------
    // v0.49.0: Creepy Subterranean Xeno Night Ambient (Phrygian b2, 66 BPM, 24 bars)
    // -------------------------------------------------------------------------
    private static Score ComposeXenoNightTheme()
    {
        var s = new Score(24);
        const int ChSub = 0, ChPad = 1, ChTrem = 2, ChGlass = 3, ChTick = 4, ChChoir = 5;
        s.Program(ChSub, 89, pan: 64, vol: 92, reverb: 118);     // Warm dark sub drone
        s.Program(ChPad, 95, pan: 36, vol: 66, reverb: 124);     // Sweep alien pad
        s.Program(ChTrem, 44, pan: 92, vol: 58, reverb: 116);    // Tremolo strings
        s.Program(ChGlass, 98, pan: 24, vol: 72, reverb: 124);   // Crystal glass ping
        s.Program(ChTick, 115, pan: 100, vol: 52, reverb: 96);   // Chitin woodblock echo
        s.Program(ChChoir, 54, pan: 64, vol: 58, reverb: 124);   // Eerie Synth Voice

        int[] root = { 38,38,39,38, 38,44,39,38, 36,38,39,38, 38,39,44,38, 38,38,39,37, 38,39,36,38 };
        for (int b = 0; b < 24; b++)
        {
            double t = b * 4.0;
            int r = root[b];
            s.Note(ChSub, r, t, 3.95, 76);
            s.Note(ChSub, r + 6, t, 3.95, 50); // sinister tritone overtone
            if (b % 2 == 0)
                s.Chord(ChPad, new[] { r + 12, r + 13, r + 18 }, t, 7.6, 52, 0.25);
            if (b % 3 == 1)
                s.Note(ChTrem, r + 24, t + 1.0, 2.8, 48);
            if (b >= 6 && b % 4 == 2)
                s.Chord(ChChoir, new[] { r + 24, r + 25 }, t, 5.2, 46, 0.30);
            // Echoing subterranean chitin ticks & sonar pings
            s.Note(ChTick, 74 + (b % 5) * 2, t + 0.5, 0.14, 48);
            s.Note(ChTick, 78 - (b % 4) * 2, t + 0.72, 0.12, 34);
            if (b % 2 == 1)
                s.Note(ChGlass, r + 36 + ((b % 3) == 0 ? 1 : 6), t + 2.25, 2.4, 58);
        }
        return s;
    }

    // -------------------------------------------------------------------------
    // v0.60.0: "Sanctum of the Crown" — Grand Citadel Theme (F Major / D Minor, 104 BPM, 24 bars)
    // Regal harp ostinato, warm French horns, soaring oboe/strings & distant cathedral choir
    // -------------------------------------------------------------------------
    private static Score ComposeCrownCitadelTheme()
    {
        var s = new Score(24);
        const int ChTimp = 8;
        s.Program(ChHarp, 46, pan: 34, vol: 92, reverb: 102);
        s.Program(ChStrings, 48, pan: 62, vol: 88, reverb: 104);
        s.Program(ChHorn, 60, pan: 42, vol: 98, reverb: 98);
        s.Program(ChWind, 68, pan: 76, vol: 90, reverb: 100);   // Oboe
        s.Program(ChChoir, 52, pan: 64, vol: 72, reverb: 112);  // Cathedral Choir Aahs
        s.Program(ChBass, 43, pan: 64, vol: 84, reverb: 86);
        s.Program(ChTimp, 47, pan: 64, vol: 82, reverb: 84);

        int[][] chords =
        {
            new[]{53,57,60}, new[]{50,53,57}, new[]{55,58,62}, new[]{48,52,55},
            new[]{53,57,60}, new[]{57,60,64}, new[]{58,62,65}, new[]{48,52,55},
            new[]{50,53,57}, new[]{58,62,65}, new[]{53,57,60}, new[]{48,52,55},
            new[]{50,53,57}, new[]{53,57,60}, new[]{55,58,62}, new[]{57,61,64},
            new[]{53,57,60}, new[]{50,53,57}, new[]{58,62,65}, new[]{48,52,55},
            new[]{53,57,60}, new[]{55,58,62}, new[]{48,52,55}, new[]{53,57,60}
        };
        int[] bass = { 41,38,43,36, 41,45,46,36, 38,46,41,36, 38,41,43,45, 41,38,46,36, 41,43,36,41 };

        for (int b = 0; b < 24; b++)
        {
            double t = b * 4.0;
            var ch = chords[b];
            s.Note(ChBass, bass[b], t, 3.85, 80);
            s.Arp(ChHarp, new[] { ch[0], ch[1], ch[2], ch[0] + 12, ch[2], ch[1], ch[0], ch[2] }, t, 8, 0.5, 68, 8);
            s.Chord(ChStrings, new[] { ch[0] + 12, ch[1] + 12, ch[2] + 12 }, t, 3.9, b >= 4 ? 72 : 54, 0.08);
            if (b >= 8 && b < 22)
                s.Chord(ChChoir, new[] { ch[0] + 12, ch[2] + 12 }, t, 3.9, 62, 0.12);
            if (b % 4 == 0 && b >= 8)
                s.Note(ChTimp, bass[b] + 12, t, 0.7, 78);
        }

        (int n, double b, double d, int v)[] hornTheme =
        {
            (65,16,2.0,96),(69,18,1.5,98),(72,19.5,0.5,88),(70,20,2.5,94),(69,22.5,1.5,88),
            (67,24,2.0,90),(65,26,1.5,88),(64,27.5,0.5,82),(65,28,3.6,92),
            (72,32,2.0,100),(74,34,1.5,102),(72,35.5,0.5,90),(69,36,2.5,96),(67,38.5,1.5,90),
            (65,40,2.0,94),(67,42,2.0,96),(69,44,3.6,98),
            (74,48,2.0,102),(72,50,1.5,98),(70,51.5,0.5,90),(69,52,2.0,96),(65,54,2.0,92),
            (69,56,2.0,98),(67,58,1.5,92),(65,59.5,0.5,86),(64,60,3.8,90),
            (65,64,2.5,100),(69,66.5,1.5,96),(72,68,2.5,102),(74,70.5,1.5,98),
            (72,72,2.0,100),(69,74,2.0,94),(67,76,2.0,92),(65,78,2.0,88),(65,80,3.8,94),(69,84,3.8,92),(72,88,3.8,86),(65,92,3.9,82)
        };
        foreach (var h in hornTheme)
        {
            s.Note(ChHorn, h.n - 12, h.b, h.d, Math.Max(68, h.v - 8));
            if (h.b >= 32 && h.b < 80) s.Note(ChWind, h.n, h.b, h.d, Math.Max(62, h.v - 14));
        }
        return s;
    }

    // -------------------------------------------------------------------------
    // v0.60.0: "Echoes of the Rift" — Deep Creepy Xeno Abyss Theme (Locrian, 60 BPM, 24 bars)
    // Sub-bass heartbeat, dissonant choir clusters, bowed glass whispers & distant chitin echo
    // -------------------------------------------------------------------------
    private static Score ComposeXenoAbyssTheme()
    {
        var s = new Score(24);
        const int ChSub = 0, ChChoir = 1, ChTrem = 2, ChGlass = 3, ChTick = 4, ChDrone = 5;
        s.Program(ChSub, 39, pan: 64, vol: 90, reverb: 118);     // Synth Bass sub-pulse
        s.Program(ChChoir, 54, pan: 40, vol: 66, reverb: 126);   // Eerie Synth Voice
        s.Program(ChTrem, 44, pan: 88, vol: 62, reverb: 120);    // Tremolo strings
        s.Program(ChGlass, 98, pan: 26, vol: 74, reverb: 126);   // Crystal shards
        s.Program(ChTick, 115, pan: 98, vol: 54, reverb: 100);   // Chitin woodblock
        s.Program(ChDrone, 95, pan: 64, vol: 70, reverb: 126);   // Dark Sweep Pad

        int[] roots = { 35,35,36,35, 35,41,36,35, 33,35,36,34, 35,36,41,35, 35,36,35,33, 35,36,34,35 };
        for (int b = 0; b < 24; b++)
        {
            double t = b * 4.0;
            int r = roots[b];
            // Slow organic double-heartbeat pulse in the abyss
            s.Note(ChSub, r, t, 0.72, 82);
            s.Note(ChSub, r, t + 0.85, 0.50, 58);
            s.Note(ChSub, r + 6, t + 2.5, 1.10, 48); // diminished fifth unease

            if (b % 2 == 0)
                s.Chord(ChDrone, new[] { r + 12, r + 18, r + 19 }, t, 7.8, 54, 0.28);
            if (b % 3 == 0 && b >= 3)
                s.Chord(ChChoir, new[] { r + 24, r + 25, r + 30 }, t + 0.5, 6.2, 52, 0.36);
            if (b % 2 == 1)
                s.Note(ChTrem, r + 24 + (b % 5 == 1 ? 1 : 6), t + 1.0, 2.9, 54);
            // Skittering distant echo
            s.Note(ChTick, 72 + (b % 4) * 3, t + 1.5, 0.12, 44);
            s.Note(ChTick, 79 - (b % 3) * 2, t + 1.72, 0.10, 32);
            if (b % 2 == 0)
                s.Note(ChGlass, r + 37 + ((b % 4) == 0 ? 5 : 1), t + 3.0, 2.6, 56);
        }
        return s;
    }

    // -------------------------------------------------------------------------
    // 32 Orchestral + Physical-Modeling Foley SFX (22,050 Hz 16-bit mono)
    // -------------------------------------------------------------------------
    private static void RenderAllSfx(SoundFont sf, string sfxDir)
    {
        var rng = new Random(1337);

        // Combat (punchier layered metallic transients & body)
        SaveSfx(sfxDir, "sfx_sword_hit_1.wav", Mix(
            Mix(MetallicClang(0.24f, 880f, 1.05f, rng), LowBoom(0.14f, 145f, 55f, 0.36f)),
            BandNoise(0.12f, 0.72f, 1900f, 1.9f, rng, decay: 22f)));
        SaveSfx(sfxDir, "sfx_sword_hit_2.wav", Mix(
            Mix(MetallicClang(0.26f, 1120f, 1.02f, rng), LowBoom(0.15f, 130f, 48f, 0.34f)),
            BandNoise(0.14f, 0.68f, 1500f, 1.6f, rng, decay: 19f)));
        SaveSfx(sfxDir, "sfx_bow_shoot.wav", Mix(
            Mix(PluckString(0.24f, 210f, 0.88f, 0.992f, rng), WoodThwack(0.09f, 280f, rng)),
            BandNoise(0.16f, 0.62f, 2900f, 1.1f, rng, decay: 16f)));
        SaveSfx(sfxDir, "sfx_arrow_hit.wav", Mix(
            WoodThwack(0.14f, 195f, rng),
            BandNoise(0.08f, 0.45f, 1200f, 2.5f, rng, decay: 30f)));
        SaveSfx(sfxDir, "sfx_arcane_cast.wav", Mix(
            RenderOneShot(sf, 0.62f, s => { s.ProcessMidiMessage(0, 0xC0, 88, 0); s.ProcessMidiMessage(0, 0xB0, 91, 90); s.NoteOn(0, 74, 108); s.NoteOn(0, 81, 100); s.NoteOn(0, 86, 84); }),
            ChirpSweep(0.36f, 420f, 1620f, 0.48f)));
        SaveSfx(sfxDir, "sfx_frost_cast.wav", Mix(
            RenderOneShot(sf, 0.65f, s => { s.ProcessMidiMessage(0, 0xC0, 98, 0); s.ProcessMidiMessage(0, 0xB0, 91, 92); s.NoteOn(0, 86, 110); s.NoteOn(0, 91, 100); s.NoteOn(0, 93, 88); }),
            BandNoise(0.32f, 0.44f, 4400f, 2.0f, rng, decay: 9f)));
        SaveSfx(sfxDir, "sfx_tower_fire.wav", Mix(
            WoodThwack(0.20f, 145f, rng),
            PluckString(0.24f, 185f, 0.75f, 0.990f, rng)));
        SaveSfx(sfxDir, "sfx_heal.wav", RenderOneShot(sf, 0.95f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 46, 0); s.ProcessMidiMessage(0, 0xB0, 91, 98);
            s.ProcessMidiMessage(1, 0xC0, 53, 0); s.ProcessMidiMessage(1, 0xB0, 91, 100);
            s.ProcessMidiMessage(2, 0xC0, 8, 0); s.NoteOn(2, 81, 86);
            s.NoteOn(0, 69, 96); s.NoteOn(0, 73, 96); s.NoteOn(0, 76, 100); s.NoteOn(0, 81, 106);
            s.NoteOn(1, 76, 82);
        }));
        SaveSfx(sfxDir, "sfx_unit_die.wav", Mix(
            LowBoom(0.45f, 125f, 42f, 0.75f),
            BandNoise(0.28f, 0.55f, 650f, 1.4f, rng, decay: 11f)));

        // 10 New Specialized Unit, Siege, Dragon, Cavalry, Mage & Commander SFX (42 total)
        SaveSfx(sfxDir, "sfx_dragon_roar.wav", Mix(
            Mix(LowBoom(1.40f, 118f, 38f, 0.95f), ChirpSweep(0.95f, 210f, 82f, 0.55f)),
            Mix(BandNoise(1.25f, 0.78f, 520f, 1.1f, rng, decay: 2.2f),
                BandNoise(0.95f, 0.42f, 1480f, 1.8f, rng, decay: 3.1f))));
        SaveSfx(sfxDir, "sfx_dragon_fire.wav", Mix(
            Mix(LowBoom(1.05f, 92f, 34f, 0.78f), BandNoise(1.10f, 0.92f, 680f, 0.75f, rng, decay: 2.4f)),
            Mix(BandNoise(0.95f, 0.58f, 1950f, 1.0f, rng, decay: 2.8f),
                BandNoise(0.85f, 0.34f, 4200f, 2.2f, rng, decay: 3.6f))));
        SaveSfx(sfxDir, "sfx_dragon_wing.wav", Mix(
            LowBoom(0.42f, 84f, 32f, 0.85f),
            BandNoise(0.36f, 0.52f, 340f, 0.9f, rng, decay: 6.5f)));
        SaveSfx(sfxDir, "sfx_ballista_fire.wav", Mix(
            Mix(WoodThwack(0.26f, 112f, rng), PluckString(0.34f, 118f, 0.95f, 0.991f, rng)),
            BandNoise(0.24f, 0.65f, 2400f, 1.3f, rng, decay: 11f)));
        SaveSfx(sfxDir, "sfx_ballista_impact.wav", Mix(
            Mix(LowBoom(0.68f, 125f, 30f, 0.96f), WoodThwack(0.32f, 140f, rng)),
            BandNoise(0.55f, 0.82f, 780f, 1.0f, rng, decay: 5.5f)));
        SaveSfx(sfxDir, "sfx_cavalry_charge.wav", Mix(
            RenderOneShot(sf, 0.95f, s =>
            {
                s.ProcessMidiMessage(0, 0xC0, 56, 0); s.ProcessMidiMessage(0, 0xB0, 91, 88);
                s.NoteOn(0, 62, 108); s.NoteOn(0, 69, 112); s.NoteOn(0, 74, 114);
            }),
            Mix(WoodThwack(0.14f, 175f, rng),
                ShiftSamples(WoodThwack(0.14f, 155f, rng), (int)(SfxRate * 0.14f)))));
        SaveSfx(sfxDir, "sfx_mage_fireball.wav", Mix(
            Mix(LowBoom(0.58f, 165f, 44f, 0.72f), ChirpSweep(0.35f, 310f, 1180f, 0.50f)),
            BandNoise(0.52f, 0.78f, 1650f, 1.0f, rng, decay: 4.8f)));
        SaveSfx(sfxDir, "sfx_mage_shield.wav", RenderOneShot(sf, 1.05f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 98, 0); s.ProcessMidiMessage(0, 0xB0, 91, 100);
            s.ProcessMidiMessage(1, 0xC0, 8, 0); s.ProcessMidiMessage(1, 0xB0, 91, 98);
            s.NoteOn(0, 74, 96); s.NoteOn(0, 81, 100); s.NoteOn(0, 86, 104);
            s.NoteOn(1, 78, 92); s.NoteOn(1, 86, 98);
        }));
        SaveSfx(sfxDir, "sfx_commander_horn.wav", Mix(
            LowBoom(0.95f, 108f, 38f, 0.85f),
            RenderOneShot(sf, 1.45f, s =>
            {
                s.ProcessMidiMessage(0, 0xC0, 60, 0); s.ProcessMidiMessage(0, 0xB0, 91, 96);
                s.ProcessMidiMessage(1, 0xC0, 47, 0); s.NoteOn(1, 38, 112);
                s.NoteOn(0, 50, 116); s.NoteOn(0, 57, 114); s.NoteOn(0, 62, 120); s.NoteOn(0, 69, 118);
                s.NoteOn(9, 38, 104);
            })));
        SaveSfx(sfxDir, "sfx_champion_slam.wav", Mix(
            Mix(LowBoom(0.82f, 145f, 26f, 0.98f), MetallicClang(0.48f, 640f, 0.85f, rng)),
            BandNoise(0.55f, 0.72f, 1200f, 1.2f, rng, decay: 5.0f)));
        SaveSfx(sfxDir, "sfx_trebuchet_fire.wav", Mix(
            Mix(WoodThwack(0.38f, 92f, rng), LowBoom(0.68f, 118f, 36f, 0.92f)),
            BandNoise(0.52f, 0.78f, 520f, 0.85f, rng, decay: 3.4f)));
        SaveSfx(sfxDir, "sfx_lightning_bolt.wav", Mix(
            Mix(ChirpSweep(0.24f, 2400f, 320f, 0.58f), MetallicClang(0.28f, 1980f, 0.42f, rng)),
            BandNoise(0.44f, 0.85f, 3600f, 1.1f, rng, decay: 6.8f)));

        // Economy & Buildings
        SaveSfx(sfxDir, "sfx_chop_wood.wav", Mix(
            WoodThwack(0.18f, 165f, rng),
            BandNoise(0.10f, 0.58f, 920f, 1.8f, rng, decay: 26f)));
        SaveSfx(sfxDir, "sfx_mine_ore.wav", Mix(
            MetallicClang(0.28f, 1620f, 0.85f, rng),
            WoodThwack(0.15f, 240f, rng)));
        SaveSfx(sfxDir, "sfx_deposit.wav", RenderOneShot(sf, 0.50f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 14, 0); s.NoteOn(0, 81, 86);
            s.ProcessMidiMessage(1, 0xC0, 46, 0); s.NoteOn(1, 74, 92);
        }));
        SaveSfx(sfxDir, "sfx_build_place.wav", Mix(
            WoodThwack(0.22f, 130f, rng),
            LowBoom(0.22f, 98f, 52f, 0.65f)));
        SaveSfx(sfxDir, "sfx_build_hammer.wav", Mix(
            WoodThwack(0.16f, 220f, rng),
            MetallicClang(0.18f, 1240f, 0.55f, rng)));
        SaveSfx(sfxDir, "sfx_build_complete.wav", RenderOneShot(sf, 1.15f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 60, 0); s.ProcessMidiMessage(0, 0xB0, 91, 84);
            s.ProcessMidiMessage(1, 0xC0, 46, 0); s.ProcessMidiMessage(1, 0xB0, 91, 88);
            s.NoteOn(0, 62, 102); s.NoteOn(0, 69, 104);
            s.NoteOn(1, 74, 95); s.NoteOn(1, 78, 95); s.NoteOn(1, 81, 102);
        }));
        SaveSfx(sfxDir, "sfx_building_destroy.wav", Mix(
            Mix(LowBoom(1.05f, 118f, 26f, 1.0f), WoodThwack(0.40f, 120f, rng)),
            BandNoise(0.92f, 0.88f, 440f, 0.8f, rng, decay: 3.6f)));

        // UI, Orders, Officers, Heroes & Match
        SaveSfx(sfxDir, "sfx_select_unit.wav", RenderOneShot(sf, 0.25f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 45, 0); s.NoteOn(0, 69, 92);
        }));
        SaveSfx(sfxDir, "sfx_select_building.wav", RenderOneShot(sf, 0.30f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 46, 0); s.NoteOn(0, 62, 88); s.NoteOn(0, 69, 76);
        }));
        SaveSfx(sfxDir, "sfx_order_move.wav", RenderOneShot(sf, 0.65f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 60, 0); s.ProcessMidiMessage(0, 0xB0, 91, 82);
            s.NoteOn(0, 57, 102); s.NoteOn(0, 62, 108);
        }));
        SaveSfx(sfxDir, "sfx_order_attack.wav", Mix(
            RenderOneShot(sf, 0.80f, s =>
            {
                s.ProcessMidiMessage(0, 0xC0, 61, 0); s.ProcessMidiMessage(0, 0xB0, 91, 82);
                s.NoteOn(0, 50, 112); s.NoteOn(0, 57, 112); s.NoteOn(0, 62, 118);
            }),
            MetallicClang(0.28f, 1180f, 0.50f, rng)));
        SaveSfx(sfxDir, "sfx_commander_directive.wav", RenderOneShot(sf, 1.05f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 60, 0); s.ProcessMidiMessage(0, 0xB0, 91, 90);
            s.ProcessMidiMessage(1, 0xC0, 47, 0); s.NoteOn(1, 38, 106);
            s.NoteOn(0, 50, 110); s.NoteOn(0, 57, 108); s.NoteOn(0, 62, 114); s.NoteOn(0, 65, 106);
        }));
        SaveSfx(sfxDir, "sfx_train_complete.wav", RenderOneShot(sf, 0.80f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 60, 0); s.ProcessMidiMessage(0, 0xB0, 91, 80);
            s.NoteOn(0, 62, 98); s.NoteOn(0, 69, 106);
        }));
        SaveSfx(sfxDir, "sfx_promote.wav", RenderOneShot(sf, 1.15f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 56, 0); s.ProcessMidiMessage(0, 0xB0, 91, 88);
            s.ProcessMidiMessage(1, 0xC0, 48, 0); s.NoteOn(1, 62, 86); s.NoteOn(1, 69, 86);
            s.NoteOn(0, 62, 104); s.NoteOn(0, 69, 108); s.NoteOn(0, 74, 116);
        }));
        SaveSfx(sfxDir, "sfx_upgrade_complete.wav", Mix(
            MetallicClang(0.45f, 1480f, 0.72f, rng),
            RenderOneShot(sf, 0.90f, s =>
            {
                s.ProcessMidiMessage(0, 0xC0, 60, 0); s.NoteOn(0, 62, 98); s.NoteOn(0, 66, 98); s.NoteOn(0, 69, 104);
            })));
        SaveSfx(sfxDir, "sfx_hero_ascend.wav", RenderOneShot(sf, 1.65f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 61, 0); s.ProcessMidiMessage(0, 0xB0, 91, 96);
            s.ProcessMidiMessage(1, 0xC0, 52, 0); s.ProcessMidiMessage(1, 0xB0, 91, 100);
            s.ProcessMidiMessage(2, 0xC0, 14, 0); s.NoteOn(2, 74, 96);
            s.NoteOn(0, 50, 112); s.NoteOn(0, 57, 110); s.NoteOn(0, 62, 116); s.NoteOn(0, 69, 114);
            s.NoteOn(1, 62, 98); s.NoteOn(1, 69, 96); s.NoteOn(1, 74, 102);
        }));
        SaveSfx(sfxDir, "sfx_hero_levelup.wav", RenderOneShot(sf, 1.35f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 46, 0); s.ProcessMidiMessage(0, 0xB0, 91, 94);
            s.ProcessMidiMessage(1, 0xC0, 60, 0);
            s.NoteOn(0, 62, 96); s.NoteOn(0, 66, 96); s.NoteOn(0, 69, 100); s.NoteOn(0, 74, 108); s.NoteOn(0, 78, 108);
            s.NoteOn(1, 62, 100); s.NoteOn(1, 74, 108);
        }));
        SaveSfx(sfxDir, "sfx_hero_skill.wav", Mix(
            RenderOneShot(sf, 0.70f, s =>
            {
                s.ProcessMidiMessage(0, 0xC0, 61, 0); s.NoteOn(0, 69, 106); s.NoteOn(0, 74, 110);
            }),
            ChirpSweep(0.30f, 340f, 920f, 0.45f)));
        SaveSfx(sfxDir, "sfx_hero_ult.wav", Mix(
            LowBoom(0.85f, 130f, 34f, 0.90f),
            RenderOneShot(sf, 1.50f, s =>
            {
                s.ProcessMidiMessage(0, 0xC0, 61, 0); s.ProcessMidiMessage(0, 0xB0, 91, 102);
                s.ProcessMidiMessage(1, 0xC0, 52, 0); s.ProcessMidiMessage(1, 0xB0, 91, 104);
                s.NoteOn(0, 50, 116); s.NoteOn(0, 62, 118); s.NoteOn(0, 69, 116);
                s.NoteOn(1, 74, 104); s.NoteOn(1, 81, 100);
            })));
        SaveSfx(sfxDir, "sfx_relic_pickup.wav", RenderOneShot(sf, 1.20f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 8, 0); s.ProcessMidiMessage(0, 0xB0, 91, 98);
            s.ProcessMidiMessage(1, 0xC0, 46, 0);
            s.NoteOn(0, 74, 100); s.NoteOn(0, 78, 102); s.NoteOn(0, 81, 106); s.NoteOn(0, 86, 112);
            s.NoteOn(1, 62, 92); s.NoteOn(1, 69, 96);
        }));
        SaveSfx(sfxDir, "sfx_alert.wav", RenderOneShot(sf, 0.95f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 60, 0); s.ProcessMidiMessage(0, 0xB0, 91, 86);
            s.NoteOn(0, 57, 116); s.NoteOn(0, 58, 114);
        }));
        SaveSfx(sfxDir, "sfx_victory.wav", RenderOneShot(sf, 2.40f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 61, 0); s.ProcessMidiMessage(0, 0xB0, 91, 96);
            s.ProcessMidiMessage(1, 0xC0, 52, 0); s.ProcessMidiMessage(1, 0xB0, 91, 100);
            s.ProcessMidiMessage(2, 0xC0, 47, 0); s.NoteOn(2, 38, 112);
            s.NoteOn(0, 50, 112); s.NoteOn(0, 57, 110); s.NoteOn(0, 62, 118); s.NoteOn(0, 66, 114); s.NoteOn(0, 69, 118);
            s.NoteOn(1, 62, 100); s.NoteOn(1, 66, 98); s.NoteOn(1, 69, 102); s.NoteOn(1, 74, 108);
        }));
        SaveSfx(sfxDir, "sfx_defeat.wav", RenderOneShot(sf, 2.40f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 60, 0); s.ProcessMidiMessage(0, 0xB0, 91, 98);
            s.ProcessMidiMessage(1, 0xC0, 42, 0); s.ProcessMidiMessage(1, 0xB0, 91, 96);
            s.NoteOn(0, 50, 104); s.NoteOn(0, 53, 98); s.NoteOn(0, 57, 94);
            s.NoteOn(1, 38, 104); s.NoteOn(1, 45, 96);
        }));

        // 8 Asymmetric Xeno Hive Bio-SFX & Hive Mind / Cerebrate Psychic Audio (52 total)
        SaveSfx(sfxDir, "sfx_xeno_chitter.wav", Mix(
            Mix(ChirpSweep(0.055f, 1850f, 3200f, 0.55f),
                ShiftSamples(ChirpSweep(0.048f, 2400f, 1300f, 0.62f), (int)(SfxRate * 0.045f))),
            Mix(ShiftSamples(BandNoise(0.05f, 0.60f, 3400f, 2.4f, rng, decay: 42f), (int)(SfxRate * 0.085f)),
                ShiftSamples(ChirpSweep(0.052f, 2900f, 1650f, 0.50f), (int)(SfxRate * 0.115f)))));
        SaveSfx(sfxDir, "sfx_xeno_screech.wav", Mix(
            Mix(BioFmShriek(0.62f, 920f, 2650f, 190f, 42f, 0.72f),
                BioFmShriek(0.48f, 1480f, 3100f, 320f, 58f, 0.45f)),
            BandNoise(0.55f, 0.58f, 2800f, 1.8f, rng, decay: 4.8f)));
        SaveSfx(sfxDir, "sfx_xeno_acid_spit.wav", Mix(
            Mix(ChirpSweep(0.18f, 680f, 220f, 0.52f),
                BandNoise(0.46f, 0.85f, 2600f, 1.0f, rng, decay: 6.2f)),
            ShiftSamples(BandNoise(0.32f, 0.48f, 4200f, 1.4f, rng, decay: 8.5f), (int)(SfxRate * 0.06f))));
        SaveSfx(sfxDir, "sfx_xeno_morph.wav", Mix(
            Mix(LowBoom(0.88f, 96f, 34f, 0.88f),
                BioBubbleBurst(0.85f, rng, 0.78f)),
            BandNoise(0.75f, 0.45f, 720f, 1.2f, rng, decay: 3.8f)));
        SaveSfx(sfxDir, "sfx_xeno_hive_thrum.wav", Mix(
            Mix(LowBoom(1.45f, 68f, 44f, 0.92f),
                BioFormantDrone(1.55f, 72f, 144f, 0.65f, 2.2f)),
            BioBubbleBurst(0.95f, rng, 0.42f)));
        SaveSfx(sfxDir, "sfx_xeno_bleed.wav", Mix(
            BioBubbleBurst(0.34f, rng, 0.78f),
            BandNoise(0.28f, 0.58f, 1180f, 1.5f, rng, decay: 11f)));
        SaveSfx(sfxDir, "sfx_hivemind_pulse.wav", Mix(
            Mix(BioFormantDrone(1.85f, 58f, 116f, 0.85f, 1.8f),
                BioFormantDrone(1.75f, 87f, 174f, 0.52f, 2.7f)),
            Mix(LowBoom(1.40f, 64f, 28f, 0.72f),
                BioFmShriek(0.75f, 240f, 480f, 54f, 6.5f, 0.24f))));
        SaveSfx(sfxDir, "sfx_cerebrate_call.wav", Mix(
            Mix(BioFormantDrone(1.05f, 118f, 236f, 0.72f, 3.6f),
                BioFmShriek(0.72f, 540f, 1180f, 88f, 14f, 0.46f)),
            ShiftSamples(ChirpSweep(0.26f, 820f, 1680f, 0.42f), (int)(SfxRate * 0.20f))));
    }

    private static float[] BioFmShriek(float sec, float f0, float f1, float modFreq, float modIndex, float amp)
    {
        int n = Math.Max(64, (int)(sec * SfxRate));
        float[] b = new float[n];
        double ph = 0, mph = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float baseF = f0 + (f1 - f0) * MathF.Sin(t * MathF.PI * 0.82f);
            mph += 2.0 * Math.PI * modFreq / SfxRate;
            float f = baseF + MathF.Sin((float)mph) * modIndex * (1f + t * 2f);
            ph += 2.0 * Math.PI * f / SfxRate;
            float env = MathF.Min(1f, i / 220f) * MathF.Exp(-t * 3.2f);
            b[i] = MathF.Sin((float)ph) * env * amp;
        }
        return b;
    }

    private static float[] BioBubbleBurst(float sec, Random rng, float amp)
    {
        int n = Math.Max(64, (int)(sec * SfxRate));
        float[] b = new float[n];
        int bubbles = Math.Max(4, (int)(sec * 16f));
        for (int k = 0; k < bubbles; k++)
        {
            int start = (int)(rng.NextDouble() * Math.Max(1, n - 1400));
            int len = 500 + rng.Next(1100);
            float f0 = 160f + (float)rng.NextDouble() * 340f;
            float f1 = f0 * (1.8f + (float)rng.NextDouble() * 1.1f);
            double ph = 0;
            for (int i = 0; i < len && start + i < n; i++)
            {
                float t = i / (float)len;
                float f = f0 + (f1 - f0) * t * t;
                ph += 2.0 * Math.PI * f / SfxRate;
                b[start + i] += MathF.Sin((float)ph) * MathF.Sin(t * MathF.PI) * amp * 0.36f;
            }
        }
        return b;
    }

    private static float[] BioFormantDrone(float sec, float f0, float f1, float amp, float lfoHz)
    {
        int n = Math.Max(64, (int)(sec * SfxRate));
        float[] b = new float[n];
        double ph1 = 0, ph2 = 0, ph3 = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float ts = i / (float)SfxRate;
            float lfo = 0.5f + 0.5f * MathF.Sin(2f * MathF.PI * lfoHz * ts);
            float detune = 1f + MathF.Sin(2f * MathF.PI * 0.7f * ts) * 0.015f;
            ph1 += 2.0 * Math.PI * f0 / SfxRate;
            ph2 += 2.0 * Math.PI * (f1 * detune) / SfxRate;
            ph3 += 2.0 * Math.PI * (f0 * 3.01f) / SfxRate;
            float env = MathF.Min(1f, i / 1800f) * MathF.Min(1f, (n - i) / 3600f);
            float sig = MathF.Sin((float)ph1) * 0.55f + MathF.Sin((float)ph2) * (0.30f + lfo * 0.25f) + MathF.Sin((float)ph3) * (0.20f * lfo);
            b[i] = MathF.Tanh(sig * 1.4f) * env * amp;
        }
        return b;
    }

    private static float[] RenderOneShot(SoundFont sf, float seconds, Action<Synthesizer> trigger)
    {
        int n = Math.Max(64, (int)(seconds * SfxRate));
        var settings = new SynthesizerSettings(SfxRate) { EnableReverbAndChorus = true, MaximumPolyphony = 32 };
        var synth = new Synthesizer(sf, settings);
        trigger(synth);
        float[] l = new float[n];
        float[] r = new float[n];
        synth.Render(l, r);
        for (int i = 0; i < n; i++) l[i] = (l[i] + r[i]) * 0.5f;
        return l;
    }

    private static float[] Mix(float[] a, float[] b)
    {
        int n = Math.Max(a.Length, b.Length);
        float[] outBuf = new float[n];
        for (int i = 0; i < n; i++)
            outBuf[i] = (i < a.Length ? a[i] : 0f) + (i < b.Length ? b[i] : 0f);
        return outBuf;
    }

    private static float[] ShiftSamples(float[] src, int delaySamples)
    {
        float[] dst = new float[src.Length + delaySamples];
        Array.Copy(src, 0, dst, delaySamples, src.Length);
        return dst;
    }

    private static float[] LowBoom(float sec, float f0, float f1, float amp)
    {
        int n = (int)(sec * SfxRate);
        float[] b = new float[n];
        double ph = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float f = f0 + (f1 - f0) * MathF.Pow(t, 0.45f);
            ph += 2.0 * Math.PI * f / SfxRate;
            float env = MathF.Min(1f, i / 120f) * MathF.Exp(-t * 5.2f);
            b[i] = MathF.Sin((float)ph) * env * amp;
        }
        return b;
    }

    private static float[] ChirpSweep(float sec, float f0, float f1, float amp)
    {
        int n = (int)(sec * SfxRate);
        float[] b = new float[n];
        double ph = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float f = f0 + (f1 - f0) * t * t;
            ph += 2.0 * Math.PI * f / SfxRate;
            b[i] = MathF.Sin((float)ph) * MathF.Sin(t * MathF.PI) * amp;
        }
        return b;
    }

    private static float[] WoodThwack(float sec, float baseFreq, Random rng)
    {
        int n = (int)(sec * SfxRate);
        float[] b = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SfxRate;
            float env = MathF.Exp(-t * 30f);
            float body = MathF.Sin(2f * MathF.PI * (baseFreq + 90f * MathF.Exp(-t * 55f)) * t);
            float snap = (float)(rng.NextDouble() * 2 - 1) * MathF.Exp(-t * 80f) * 0.45f;
            b[i] = (body * 0.85f + snap) * env;
        }
        return b;
    }

    private static float[] MetallicClang(float sec, float freq, float amp, Random rng)
    {
        int n = (int)(sec * SfxRate);
        float[] b = new float[n];
        float[] ratios = { 1.0f, 1.59f, 2.14f, 2.76f, 3.88f };
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SfxRate;
            float env = MathF.Min(1f, i / 20f) * MathF.Exp(-t * 14f);
            float sum = 0f;
            for (int k = 0; k < ratios.Length; k++)
                sum += MathF.Sin(2f * MathF.PI * freq * ratios[k] * t) * MathF.Exp(-t * (6f + k * 6f)) / (k + 1f);
            float transient = (float)(rng.NextDouble() * 2 - 1) * MathF.Exp(-t * 95f) * 0.55f;
            b[i] = (sum * 0.72f + transient) * env * amp;
        }
        return b;
    }

    private static float[] BandNoise(float sec, float amp, float cutHz, float q, Random rng, float decay)
    {
        int n = (int)(sec * SfxRate);
        float[] b = new float[n];
        float f = Math.Clamp(2f * MathF.Sin(MathF.PI * cutHz / SfxRate), 0.05f, 0.8f);
        float damp = Math.Clamp(1f / q, 0.2f, 1.5f);
        float low = 0f, band = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SfxRate;
            float x = (float)(rng.NextDouble() * 2 - 1);
            low += f * band;
            float high = x - low - damp * band;
            band += f * high;
            b[i] = Math.Clamp(band, -2f, 2f) * MathF.Exp(-t * decay) * amp;
        }
        return b;
    }

    private static float[] PluckString(float sec, float freq, float amp, float damp, Random rng)
    {
        int n = (int)(sec * SfxRate);
        int delayLen = Math.Max(4, (int)(SfxRate / freq));
        float[] dl = new float[delayLen];
        for (int i = 0; i < delayLen; i++) dl[i] = (float)(rng.NextDouble() * 2 - 1);
        float[] b = new float[n];
        int p = 0;
        for (int i = 0; i < n; i++)
        {
            int next = (p + 1) % delayLen;
            float v = 0.5f * (dl[p] + dl[next]) * damp;
            dl[p] = v;
            p = next;
            b[i] = v * amp * MathF.Exp(-(i / (float)n) * 3.0f);
        }
        return b;
    }

    private static void RenderSprint16Sfx(string dir)
    {
        // 1. sfx_bile_explode.wav — wet pressurized acid detonation + low sub-pop
        {
            int n = (int)(SfxRate * 0.65f);
            var b = new float[n];
            var rng = new Random(1601);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float env = MathF.Exp(-t * 5.2f);
                float sub = MathF.Sin(MathF.Tau * (115f * MathF.Exp(-t * 4.5f) + 38f) * t) * MathF.Exp(-t * 7.5f);
                float fizz = ((float)rng.NextDouble() * 2f - 1f) * (0.4f + 0.6f * MathF.Sin(t * 95f)) * MathF.Exp(-t * 3.8f);
                float squelch = MathF.Sin(MathF.Tau * (340f + 220f * MathF.Sin(t * 42f)) * t) * MathF.Exp(-t * 6.5f) * 0.4f;
                b[i] = (sub * 0.9f + fizz * 0.55f + squelch) * env;
            }
            SaveSfx(dir, "sfx_bile_explode.wav", b);
        }
        // 2. sfx_lurker_burrow.wav — crunching dirt churn + chitin scrape descending pitch
        {
            int n = (int)(SfxRate * 0.52f);
            var b = new float[n];
            var rng = new Random(1602);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float env = MathF.Sin(MathF.PI * Math.Min(1f, t / 0.52f));
                float nse = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.80f + nse * 0.20f;
                float rumble = MathF.Sin(MathF.Tau * (85f - t * 48f) * t) * 0.55f;
                float scrape = MathF.Sin(MathF.Tau * (520f - t * 380f) * t) * 0.18f * (0.5f + 0.5f * MathF.Sin(t * 58f));
                b[i] = (lp * 0.85f + rumble + scrape) * env;
            }
            SaveSfx(dir, "sfx_lurker_burrow.wav", b);
        }
        // 3. sfx_hivemind_need_brood.wav — brooding pulsing warning tone
        {
            int n = (int)(SfxRate * 0.95f);
            var b = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float p1 = MathF.Exp(-MathF.Pow((t - 0.18f) * 6.5f, 2f));
                float p2 = MathF.Exp(-MathF.Pow((t - 0.56f) * 5.8f, 2f));
                float freq = 146.8f * (1f + 0.04f * MathF.Sin(t * 28f));
                float w = MathF.Sin(MathF.Tau * freq * t) + 0.45f * MathF.Sin(MathF.Tau * freq * 1.498f * t) + 0.22f * MathF.Sin(MathF.Tau * freq * 3f * t);
                b[i] = w * (p1 + p2 * 0.85f) * 0.42f;
            }
            SaveSfx(dir, "sfx_hivemind_need_brood.wav", b);
        }
        // 4. sfx_hivemind_under_attack.wav — urgent alien psychic shriek alarm
        {
            int n = (int)(SfxRate * 1.05f);
            var b = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float env = MathF.Exp(-t * 2.1f) * (0.4f + 0.6f * MathF.Abs(MathF.Sin(t * 16f)));
                float f = 220f + 130f * MathF.Sin(t * 18f) + 80f * MathF.Exp(-t * 4f);
                b[i] = (MathF.Sin(MathF.Tau * f * t) * 0.6f + MathF.Sin(MathF.Tau * f * 1.414f * t) * 0.35f + MathF.Sin(MathF.Tau * f * 0.5f * t) * 0.4f) * env * 0.5f;
            }
            SaveSfx(dir, "sfx_hivemind_under_attack.wav", b);
        }
        // 5. sfx_hivemind_evo_done.wav — ascending crystalline bio-chord chime
        {
            int n = (int)(SfxRate * 1.05f);
            var b = new float[n];
            float[] notes = { 146.83f, 220f, 293.66f, 349.23f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float s = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float st = k * 0.12f;
                    if (t >= st)
                    {
                        float dt = t - st;
                        s += (MathF.Sin(MathF.Tau * notes[k] * dt) + 0.3f * MathF.Sin(MathF.Tau * notes[k] * 2f * dt)) * MathF.Exp(-dt * 3.1f) * 0.32f;
                    }
                }
                b[i] = s;
            }
            SaveSfx(dir, "sfx_hivemind_evo_done.wav", b);
        }
        // 6. sfx_hivemind_victory.wav — resonant triumphant alien hive resonance
        {
            int n = (int)(SfxRate * 1.65f);
            var b = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float env = MathF.Min(1f, t / 0.15f) * MathF.Exp(-Math.Max(0f, t - 0.35f) * 1.85f);
                float c = MathF.Sin(MathF.Tau * 73.42f * t) * 0.55f
                        + MathF.Sin(MathF.Tau * 146.83f * t) * 0.40f
                        + MathF.Sin(MathF.Tau * 220f * t) * 0.35f
                        + MathF.Sin(MathF.Tau * 293.66f * t) * 0.25f
                        + MathF.Sin(MathF.Tau * 329.63f * t) * 0.18f;
                b[i] = c * (0.85f + 0.15f * MathF.Sin(t * 24f)) * env * 0.55f;
            }
            SaveSfx(dir, "sfx_hivemind_victory.wav", b);
        }
    }

    private static void RenderV65Sfx(SoundFont sf, string dir)
    {
        var rng = new Random(6501);
        // 1. sfx_tactical_ping.wav — crisp bright metallic radar/horn double-chime
        {
            int n = (int)(SfxRate * 0.58f);
            var b = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float hit1 = MathF.Exp(-t * 11.5f);
                float hit2 = t >= 0.14f ? MathF.Exp(-(t - 0.14f) * 8.5f) : 0f;
                float w1 = MathF.Sin(MathF.Tau * 880f * t) + 0.35f * MathF.Sin(MathF.Tau * 1760f * t);
                float w2 = MathF.Sin(MathF.Tau * 1318.5f * t) + 0.30f * MathF.Sin(MathF.Tau * 2637f * t);
                b[i] = (w1 * hit1 * 0.52f + w2 * hit2 * 0.62f) * 0.65f;
            }
            SaveSfx(dir, "sfx_tactical_ping.wav", b);
        }
        // 2. sfx_boss_telegraph_warn.wav — ominous rising sub-horn & resonant danger rumble
        {
            int n = (int)(SfxRate * 0.92f);
            var b = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float env = MathF.Min(1f, t / 0.10f) * MathF.Exp(-Math.Max(0f, t - 0.42f) * 4.2f);
                float f = 92f + 78f * (t / 0.92f);
                float horn = MathF.Sin(MathF.Tau * f * t) * 0.65f + MathF.Sin(MathF.Tau * f * 1.498f * t) * 0.35f + MathF.Sin(MathF.Tau * f * 2.0f * t) * 0.20f;
                float noise = (float)(rng.NextDouble() * 2 - 1) * 0.12f * MathF.Exp(-t * 2.2f);
                b[i] = (horn + noise) * env * 0.55f;
            }
            SaveSfx(dir, "sfx_boss_telegraph_warn.wav", b);
        }
        // 3. sfx_consumable_use.wav — sparkling arcane-alchemical chime + quick swoosh
        {
            SaveSfx(dir, "sfx_consumable_use.wav", Mix(
                RenderOneShot(sf, 0.72f, s =>
                {
                    s.ProcessMidiMessage(0, 0xC0, 46, 0); s.ProcessMidiMessage(0, 0xB0, 91, 96);
                    s.NoteOn(0, 74, 102); s.NoteOn(0, 78, 96); s.NoteOn(0, 81, 108); s.NoteOn(0, 86, 104);
                }),
                BandNoise(0.32f, 0.36f, 3400f, 1.8f, rng, decay: 10f)));
        }
        // 4. sfx_veteran_rankup.wav — crisp heroic brass flourish + metallic chime
        {
            SaveSfx(dir, "sfx_veteran_rankup.wav", Mix(
                RenderOneShot(sf, 0.85f, s =>
                {
                    s.ProcessMidiMessage(0, 0xC0, 56, 0); s.ProcessMidiMessage(0, 0xB0, 91, 88);
                    s.NoteOn(0, 62, 104); s.NoteOn(0, 69, 108); s.NoteOn(0, 74, 114);
                }),
                ChirpSweep(0.28f, 660f, 1320f, 0.25f)));
        }
    }

    private static void RenderV78Sfx(SoundFont sf, string dir)
    {
        var rng = new Random(7801);
        // 1. sfx_militia_bell.wav — resonant bronze alarm bell triple clang
        {
            int n = (int)(SfxRate * 1.45f);
            var b = new float[n];
            float[] hits = { 0f, 0.34f, 0.68f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float s = 0f;
                for (int h = 0; h < hits.Length; h++)
                {
                    if (t < hits[h]) continue;
                    float dt = t - hits[h];
                    float e = MathF.Exp(-dt * 4.4f);
                    s += (MathF.Sin(MathF.Tau * 392f * dt) * 0.48f
                        + MathF.Sin(MathF.Tau * 784f * dt) * 0.28f
                        + MathF.Sin(MathF.Tau * 1175f * dt) * 0.16f
                        + MathF.Sin(MathF.Tau * 1680f * dt) * 0.08f) * e;
                }
                b[i] = Math.Clamp(s * 0.55f, -0.95f, 0.95f);
            }
            SaveSfx(dir, "sfx_militia_bell.wav", b);
        }
        // 2. sfx_relay_capture.wav — ascending crystalline harmonic beacon chord
        {
            SaveSfx(dir, "sfx_relay_capture.wav", Mix(
                RenderOneShot(sf, 1.15f, s =>
                {
                    s.ProcessMidiMessage(0, 0xC0, 98, 0); s.ProcessMidiMessage(0, 0xB0, 91, 108);
                    s.NoteOn(0, 62, 100); s.NoteOn(0, 69, 104); s.NoteOn(0, 74, 108); s.NoteOn(0, 81, 102);
                }),
                ChirpSweep(0.45f, 440f, 1175f, 0.22f)));
        }
        // 3. sfx_merc_hire.wav — coin pouch jingle + steel draw
        {
            int n = (int)(SfxRate * 0.62f);
            var b = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float c1 = MathF.Exp(-t * 28f) * MathF.Sin(MathF.Tau * 3100f * t) * 0.35f;
                float c2 = t > 0.07f ? MathF.Exp(-(t - 0.07f) * 26f) * MathF.Sin(MathF.Tau * 3800f * (t - 0.07f)) * 0.32f : 0f;
                float c3 = t > 0.14f ? MathF.Exp(-(t - 0.14f) * 22f) * MathF.Sin(MathF.Tau * 4400f * (t - 0.14f)) * 0.28f : 0f;
                float draw = t > 0.18f ? MathF.Exp(-(t - 0.18f) * 9f) * (float)(rng.NextDouble() * 2 - 1) * 0.18f : 0f;
                b[i] = c1 + c2 + c3 + draw;
            }
            SaveSfx(dir, "sfx_merc_hire.wav", b);
        }
        // 4. sfx_creep_node.wav — wet organic bio-pulse + spore hiss
        {
            int n = (int)(SfxRate * 0.85f);
            var b = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float f = 68f + 54f * MathF.Sin(t * 14f) * MathF.Exp(-t * 3.5f);
                float pulse = MathF.Sin(MathF.Tau * f * t) * MathF.Exp(-t * 3.8f) * 0.65f;
                float hiss = (float)(rng.NextDouble() * 2 - 1) * 0.22f * MathF.Exp(-t * 4.5f);
                b[i] = pulse + hiss;
            }
            SaveSfx(dir, "sfx_creep_node.wav", b);
        }
        // 5. sfx_war_blessing.wav — celestial harp & warm horn swell
        {
            SaveSfx(dir, "sfx_war_blessing.wav", Mix(
                RenderOneShot(sf, 1.35f, s =>
                {
                    s.ProcessMidiMessage(0, 0xC0, 46, 0); s.ProcessMidiMessage(0, 0xB0, 91, 112);
                    s.NoteOn(0, 60, 96); s.NoteOn(0, 64, 100); s.NoteOn(0, 67, 104); s.NoteOn(0, 72, 110); s.NoteOn(0, 79, 104);
                }),
                RenderOneShot(sf, 1.25f, s =>
                {
                    s.ProcessMidiMessage(0, 0xC0, 60, 0); s.ProcessMidiMessage(0, 0xB0, 91, 96);
                    s.NoteOn(0, 48, 86); s.NoteOn(0, 55, 86);
                })));
        }
        // 6. sfx_resource_depleted.wav — hollow low wood/stone crack + subtle chime
        {
            SaveSfx(dir, "sfx_resource_depleted.wav", Mix(
                BandNoise(0.28f, 0.45f, 420f, 1.6f, rng, decay: 12f),
                ChirpSweep(0.45f, 392f, 261f, 0.32f)));
        }
        // 7. sfx_thunder.wav — deep rolling low-pass storm thunderclap
        {
            int n = (int)(SfxRate * 2.2f);
            var b = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float crack = MathF.Exp(-t * 14f) * (float)(rng.NextDouble() * 2 - 1) * 0.65f;
                float raw = (float)(rng.NextDouble() * 2 - 1);
                lp += 0.045f * (raw - lp);
                float rumbleEnv = MathF.Min(1f, t / 0.14f) * MathF.Exp(-Math.Max(0f, t - 0.18f) * 1.45f);
                float sub = MathF.Sin(MathF.Tau * (52f - 14f * (t / 2.2f)) * t) * 0.30f * rumbleEnv;
                b[i] = Math.Clamp(crack + lp * 2.8f * rumbleEnv + sub, -0.96f, 0.96f);
            }
            SaveSfx(dir, "sfx_thunder.wav", b);
        }
    }

    private static Score ComposeCalderaWarTheme()
    {
        // Dramatic D-minor volcanic war march: war drums, low brass ostinato, tense tremolo strings & choir
        var s = new Score(24);
        const int ChTimp = 8;
        s.Program(ChStrings, 44, pan: 52, vol: 90, reverb: 96);   // Tremolo Strings
        s.Program(ChHorn, 61, pan: 40, vol: 100, reverb: 92);     // Brass Section
        s.Program(ChChoir, 53, pan: 64, vol: 78, reverb: 112);    // Choir Oohs
        s.Program(ChBass, 42, pan: 64, vol: 96, reverb: 84);      // Cello / Low Bass
        s.Program(ChTimp, 47, pan: 64, vol: 98, reverb: 90);      // Timpani

        int[][] chords =
        {
            new[]{50,53,57}, new[]{50,53,57}, new[]{46,50,53}, new[]{48,52,55},
            new[]{50,53,57}, new[]{45,49,52}, new[]{46,50,53}, new[]{45,48,52},
            new[]{50,53,57}, new[]{55,58,62}, new[]{46,50,53}, new[]{45,49,52},
            new[]{50,53,57}, new[]{53,57,60}, new[]{48,52,55}, new[]{45,49,52},
            new[]{50,53,57}, new[]{46,50,53}, new[]{43,46,50}, new[]{45,49,52},
            new[]{50,53,57}, new[]{48,52,55}, new[]{46,50,53}, new[]{50,53,57}
        };
        int[] bass = { 38,38,34,36, 38,33,34,33, 38,43,34,33, 38,41,36,33, 38,34,31,33, 38,36,34,38 };
        for (int b = 0; b < 24; b++)
        {
            double t = b * 4.0;
            var ch = chords[b];
            for (int k = 0; k < 4; k++)
                s.Note(ChBass, bass[b], t + k, 0.85, k % 2 == 0 ? 94 : 76);
            s.Note(ChTimp, bass[b] + 12, t, 0.55, 96);
            if (b >= 4) s.Note(ChTimp, bass[b] + 12, t + 2.5, 0.45, 78);
            s.Chord(ChStrings, new[] { ch[0] + 12, ch[1] + 12, ch[2] + 12 }, t, 3.85, b >= 4 ? 76 : 58, 0.04);
            if (b >= 8 && b < 22) s.Chord(ChChoir, new[] { ch[0] + 12, ch[2] + 12 }, t, 3.9, 68, 0.08);
            if (b >= 8 && b % 2 == 0)
                s.Chord(ChHorn, new[] { ch[0], ch[1], ch[2] }, t, 1.85, 92, 0.04);
        }
        (int n, double b, double d, int v)[] brass =
        {
            (62,32,1.5,104),(65,33.5,0.5,90),(67,34,2.0,106),(69,36,3.0,110),
            (70,40,1.5,104),(69,41.5,0.5,92),(65,42,2.0,98),(64,44,3.5,96),
            (62,48,1.5,106),(69,49.5,0.5,96),(72,50,2.0,108),(70,52,2.5,102),(69,54.5,1.5,96),
            (67,56,2.0,100),(65,58,2.0,98),(64,60,3.5,94),(62,64,3.8,108),
            (69,68,2.0,106),(70,70,2.0,108),(72,72,2.5,112),(69,74.5,1.5,102),
            (67,76,2.0,98),(65,78,2.0,94),(64,80,3.5,92),(62,84,3.8,104),(62,92,3.8,90)
        };
        foreach (var h in brass) s.Note(ChHorn, h.n - 12, h.b, h.d, h.v);
        return s;
    }

    private static Score ComposeXenoBroodMarchTheme()
    {
        // Eerie alien C#-Phrygian pulsing march: synth bass, ominous choir, glass chimes & relentless percussion
        var s = new Score(24);
        const int ChTimp = 8;
        s.Program(ChStrings, 95, pan: 50, vol: 84, reverb: 112);   // Sweep Pad
        s.Program(ChHorn, 81, pan: 62, vol: 82, reverb: 96);       // Saw Synth pulse
        s.Program(ChChoir, 54, pan: 64, vol: 80, reverb: 118);     // Synth Voice
        s.Program(ChBass, 39, pan: 64, vol: 98, reverb: 84);       // Synth Bass
        s.Program(ChHarp, 98, pan: 84, vol: 72, reverb: 116);      // Crystal
        s.Program(ChTimp, 116, pan: 64, vol: 96, reverb: 92);      // Taiko Drum

        int[] roots = { 37,37,38,37, 37,40,38,36, 37,37,42,38, 37,38,40,36, 37,37,38,40, 37,38,36,37 };
        for (int b = 0; b < 24; b++)
        {
            double t = b * 4.0;
            int r = roots[b];
            for (int k = 0; k < 8; k++)
                s.Note(ChBass, r + (k == 7 ? 1 : 0), t + k * 0.5, 0.36, k % 2 == 0 ? 96 : 68);
            s.Note(ChTimp, r + 12, t, 0.45, 96);
            s.Note(ChTimp, r + 12, t + 1.5, 0.45, 76);
            s.Note(ChTimp, r + 12, t + 3.0, 0.45, 86);
            s.Chord(ChStrings, new[] { r + 24, r + 25, r + 31 }, t, 3.85, 58, 0.08);
            if (b >= 4 && b < 22)
                s.Chord(ChChoir, new[] { r + 24, r + 31 }, t, 3.9, 64, 0.14);
            if (b >= 8 && b % 2 == 0)
            {
                s.Note(ChHorn, r + 24, t, 0.4, 72);
                s.Note(ChHorn, r + 25, t + 1.0, 0.4, 78);
                s.Note(ChHorn, r + 31, t + 2.0, 0.6, 82);
                s.Note(ChHarp, r + 37, t + 2.5, 1.2, 62);
            }
        }
        return s;
    }

    private static Score ComposeCrownCitadelHymnTheme()
    {
        // Noble Bb-major / G-minor T3 Citadel cathedral hymn: church organ, brass choir, strings & timpani
        var s = new Score(24);
        const int ChTimp = 8;
        s.Program(ChStrings, 48, pan: 52, vol: 92, reverb: 106);   // String Ensemble
        s.Program(ChHorn, 60, pan: 42, vol: 94, reverb: 102);      // French Horn
        s.Program(ChChoir, 52, pan: 64, vol: 84, reverb: 118);     // Choir Aahs
        s.Program(ChBass, 19, pan: 64, vol: 86, reverb: 110);      // Church Organ
        s.Program(ChHarp, 46, pan: 84, vol: 72, reverb: 104);      // Orchestral Harp
        s.Program(ChTimp, 47, pan: 64, vol: 74, reverb: 96);       // Timpani

        int[][] chords =
        {
            new[]{46,50,53}, new[]{46,50,53}, new[]{43,46,50}, new[]{48,51,55},
            new[]{41,45,48}, new[]{46,50,53}, new[]{39,43,46}, new[]{41,45,48},
            new[]{46,50,53}, new[]{43,46,50}, new[]{39,43,46}, new[]{41,45,48},
            new[]{50,53,57}, new[]{43,46,50}, new[]{48,51,55}, new[]{41,45,48},
            new[]{46,50,53}, new[]{41,45,48}, new[]{39,43,46}, new[]{43,46,50},
            new[]{48,51,55}, new[]{41,45,48}, new[]{39,43,46}, new[]{46,50,53}
        };
        for (int b = 0; b < 24; b++)
        {
            double t = b * 4.0;
            var ch = chords[b];
            s.Chord(ChBass, new[] { ch[0], ch[1], ch[2] }, t, 3.9, 64, 0.04);
            s.Chord(ChStrings, new[] { ch[0] + 12, ch[1] + 12, ch[2] + 12 }, t, 3.85, b >= 8 ? 80 : 62, 0.05);
            if (b >= 4) s.Chord(ChChoir, new[] { ch[0] + 12, ch[2] + 12 }, t, 3.9, 70, 0.10);
            for (int k = 0; k < 4; k++)
                s.Note(ChHarp, ch[k % 3] + 24, t + k, 0.9, 54);
            if (b >= 8 && b % 4 == 0)
                s.Note(ChTimp, ch[0], t, 0.7, 78);
        }
        (int n, double b, double d, int v)[] horn =
        {
            (65,16,2.0,90),(67,18,1.0,86),(70,19,1.0,92),(69,20,3.5,96),
            (67,24,2.0,88),(65,26,2.0,86),(62,28,3.5,90),
            (65,32,1.5,96),(70,33.5,0.5,88),(72,34,2.0,100),(74,36,3.0,104),
            (72,40,2.0,96),(70,42,2.0,92),(69,44,3.5,90),
            (67,48,2.0,92),(70,50,2.0,96),(72,52,2.5,102),(74,54.5,1.5,98),
            (70,56,2.0,94),(69,58,2.0,90),(67,60,3.5,88),
            (70,64,3.5,98),(69,68,2.0,92),(65,70,2.0,88),(67,72,3.5,94),
            (70,80,3.8,100),(69,84,2.0,92),(65,86,2.0,88),(70,88,3.8,94),(70,92,3.8,86)
        };
        foreach (var h in horn) s.Note(ChHorn, h.n - 12, h.b, h.d, h.v);
        return s;
    }

    private static Score ComposeXenoEclipseTerrorTheme()
    {
        // Dread-soaked F#-Locrian/tritone climax: sub-bass heartbeat, dissonant strings, eerie synth choir & taiko
        var s = new Score(24);
        const int ChTimp = 8;
        s.Program(ChStrings, 44, pan: 50, vol: 90, reverb: 118);   // Tremolo Strings
        s.Program(ChHorn, 87, pan: 64, vol: 84, reverb: 102);      // Bass + Lead Synth
        s.Program(ChChoir, 54, pan: 64, vol: 88, reverb: 122);     // Eerie Synth Voice
        s.Program(ChBass, 39, pan: 64, vol: 102, reverb: 86);      // Synth Bass
        s.Program(ChHarp, 98, pan: 88, vol: 68, reverb: 120);      // Crystal Chimes
        s.Program(ChTimp, 116, pan: 64, vol: 100, reverb: 96);     // Taiko War Drum

        int[] roots = { 30,30,31,30, 36,30,31,29, 30,36,33,31, 30,30,36,31, 30,33,31,29, 30,31,36,30 };
        for (int b = 0; b < 24; b++)
        {
            double t = b * 4.0;
            int r = roots[b];
            // Heartbeat sub-bass pulse
            s.Note(ChBass, r, t, 0.35, 102);
            s.Note(ChBass, r, t + 0.5, 0.30, 74);
            s.Note(ChBass, r + (b % 2 == 1 ? 6 : 1), t + 2.0, 0.40, 96);
            s.Note(ChBass, r, t + 2.5, 0.30, 70);
            s.Note(ChTimp, r + 12, t, 0.5, 98);
            if (b >= 4) s.Note(ChTimp, r + 12, t + 2.0, 0.5, 86);
            if (b >= 8) s.Note(ChTimp, r + 12, t + 3.5, 0.35, 76);
            // Tritone dissonant strings
            s.Chord(ChStrings, new[] { r + 24, r + 25, r + 30 }, t, 3.9, b >= 6 ? 76 : 56, 0.06);
            if (b >= 4 && b < 23)
                s.Chord(ChChoir, new[] { r + 24, r + 30 }, t, 3.9, 72, 0.14);
            if (b >= 8 && b % 2 == 0)
            {
                s.Note(ChHorn, r + 24, t + 0.5, 0.5, 82);
                s.Note(ChHorn, r + 30, t + 1.5, 0.7, 90);
                s.Note(ChHarp, r + 36, t + 2.75, 1.1, 66);
                s.Note(ChHarp, r + 31, t + 3.25, 0.8, 58);
            }
        }
        return s;
    }

    private static void RenderVolcanoAmbience(string dir)
    {
        const int rate = 22050;
        const int len = rate * 20;
        const int fade = rate * 2;
        var rng = new Random(8601);
        var l = new float[len]; var r = new float[len];
        float lpL = 0f, lpR = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)rate;
            float nL = (float)(rng.NextDouble() * 2 - 1);
            float nR = (float)(rng.NextDouble() * 2 - 1);
            lpL += (nL - lpL) * 0.014f;
            lpR += (nR - lpR) * 0.014f;
            float rumble = MathF.Sin(MathF.Tau * 38f * t) * 0.16f + MathF.Sin(MathF.Tau * 51.5f * t + 0.5f * MathF.Sin(t * 0.7f)) * 0.08f;
            float crackle = rng.NextDouble() < 0.0025 ? (float)(rng.NextDouble() * 2 - 1) * 0.55f : 0f;
            float swell = 0.75f + 0.25f * MathF.Sin(t * 0.55f);
            l[i] = lpL * 0.85f * swell + rumble + crackle;
            r[i] = lpR * 0.85f * swell + rumble + crackle * 0.7f;
        }
        for (int i = 0; i < fade; i++)
        {
            float k = i / (float)fade;
            l[i] = l[i] * k + l[len - fade + i] * (1f - k);
            r[i] = r[i] * k + r[len - fade + i] * (1f - k);
        }
        NormalizeStereo(l, r, 0.36f);
        WriteWavStereo16(Path.Combine(dir, "amb_volcano_magma_raw.wav"), l, r, rate);
    }

    private static void RenderV86Sfx(SoundFont sf, string dir)
    {
        var rng = new Random(8602);
        // 1. sfx_xeno_ravager_roar.wav — deep sub-bass beastly roar
        {
            int n = (int)(SfxRate * 0.95f);
            var b = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float env = MathF.Min(1f, t / 0.06f) * MathF.Exp(-t * 2.2f);
                float f = 92f - 36f * (t / 0.95f) + MathF.Sin(t * 48f) * 9f;
                float grit = MathF.Tanh((MathF.Sin(MathF.Tau * f * t) + 0.6f * MathF.Sin(MathF.Tau * f * 1.48f * t)) * 2.4f);
                float breath = (float)(rng.NextDouble() * 2 - 1) * 0.28f;
                b[i] = (grit * 0.78f + breath) * env;
            }
            SaveSfx(dir, "sfx_xeno_ravager_roar.wav", b);
        }
        // 2. sfx_xeno_spitter_hiss.wav — wet pressurized acid hiss
        SaveSfx(dir, "sfx_xeno_spitter_hiss.wav", Mix(
            BandNoise(0.42f, 0.85f, 3400f, 1.8f, rng, decay: 5.5f),
            ChirpSweep(0.32f, 1600f, 480f, 0.35f)));
        // 3. sfx_xeno_bomber_bubble.wav — volatile gurgling acid sac
        {
            int n = (int)(SfxRate * 0.55f);
            var b = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float mod = MathF.Sin(t * 36f);
                float f = 220f + 140f * MathF.Max(0f, mod);
                b[i] = (MathF.Sin(MathF.Tau * f * t) * 0.65f + (float)(rng.NextDouble() * 2 - 1) * 0.14f) * MathF.Sin(MathF.PI * t / 0.55f);
            }
            SaveSfx(dir, "sfx_xeno_bomber_bubble.wav", b);
        }
        // 4. sfx_xeno_wing_buzz.wav — rapid chitin wing-flap flutter
        {
            int n = (int)(SfxRate * 0.45f);
            var b = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SfxRate;
                float flap = 0.35f + 0.65f * MathF.Pow(0.5f + 0.5f * MathF.Sin(MathF.Tau * 19f * t), 2f);
                b[i] = ((float)(rng.NextDouble() * 2 - 1) * 0.45f + MathF.Sin(MathF.Tau * 145f * t) * 0.45f) * flap * MathF.Sin(MathF.PI * t / 0.45f);
            }
            SaveSfx(dir, "sfx_xeno_wing_buzz.wav", b);
        }
        // 5. sfx_stinger_hero_fallen.wav — solemn minor horn + bell lament
        SaveSfx(dir, "sfx_stinger_hero_fallen.wav", RenderOneShot(sf, 2.2f, s =>
        {
            s.ProcessMidiMessage(0, 0xC0, 60, 0); s.ProcessMidiMessage(0, 0xB0, 91, 118);
            s.ProcessMidiMessage(1, 0xC0, 48, 0); s.ProcessMidiMessage(1, 0xB0, 91, 118);
            s.NoteOn(0, 50, 92); s.NoteOn(0, 53, 86); s.NoteOn(1, 38, 90); s.NoteOn(1, 45, 84);
        }));
        // 6. sfx_stinger_boss_slain.wav — triumphant orchestral brass + timpani fanfare
        SaveSfx(dir, "sfx_stinger_boss_slain.wav", Mix(
            RenderOneShot(sf, 2.1f, s =>
            {
                s.ProcessMidiMessage(0, 0xC0, 61, 0); s.ProcessMidiMessage(0, 0xB0, 91, 112);
                s.ProcessMidiMessage(1, 0xC0, 47, 0); s.ProcessMidiMessage(1, 0xB0, 91, 96);
                s.NoteOn(0, 50, 96); s.NoteOn(0, 54, 96); s.NoteOn(0, 57, 100); s.NoteOn(0, 62, 106);
                s.NoteOn(1, 38, 106);
            }),
            RenderOneShot(sf, 1.4f, s =>
            {
                s.ProcessMidiMessage(0, 0xC0, 46, 0); s.ProcessMidiMessage(0, 0xB0, 91, 116);
                s.NoteOn(0, 62, 92); s.NoteOn(0, 66, 92); s.NoteOn(0, 69, 98); s.NoteOn(0, 74, 104);
            })));
    }

    private static void RenderAmbienceLoops(string dir)
    {
        const int rate = 22050;
        const int len = rate * 20;
        const int fade = rate * 2;
        void SaveLoop(string name, float[] l, float[] r, float peak)
        {
            // Circular 2s equal-power crossfade so loop seam is completely inaudible
            var outL = new float[len - fade];
            var outR = new float[len - fade];
            for (int i = 0; i < outL.Length; i++)
            {
                if (i < fade)
                {
                    float t = i / (float)fade;
                    float a = MathF.Sin(t * MathF.PI * 0.5f);
                    float b = MathF.Cos(t * MathF.PI * 0.5f);
                    outL[i] = l[i] * a + l[outL.Length + i] * b;
                    outR[i] = r[i] * a + r[outL.Length + i] * b;
                }
                else
                {
                    outL[i] = l[i];
                    outR[i] = r[i];
                }
            }
            NormalizeStereo(outL, outR, peak);
            WriteWavStereo16(Path.Combine(dir, name), outL, outR, rate);
            Console.WriteLine($"  Wrote {name} ({outL.Length / (float)rate:F1}s)");
        }

        // 1. Daytime Forest Breeze + Distant Birds
        {
            var rng = new Random(5301);
            var l = new float[len]; var r = new float[len];
            float lpL = 0f, lpR = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)rate;
                float gust = 0.45f + 0.35f * MathF.Sin(t * 0.27f) + 0.20f * MathF.Sin(t * 0.63f + 1.1f);
                float nL = (float)(rng.NextDouble() * 2 - 1);
                float nR = (float)(rng.NextDouble() * 2 - 1);
                lpL += (nL - lpL) * (0.015f + 0.012f * gust);
                lpR += (nR - lpR) * (0.015f + 0.012f * gust);
                l[i] = lpL * gust * 0.42f;
                r[i] = lpR * gust * 0.42f;
            }
            // Distant gentle woodland bird chirps
            double[] chirpTimes = { 1.4, 3.8, 6.2, 9.7, 12.1, 15.6, 17.8 };
            foreach (double ct in chirpTimes)
            {
                int s0 = (int)(ct * rate);
                float pan = (float)(0.25 + rng.NextDouble() * 0.5);
                for (int n = 0; n < 2; n++)
                {
                    int off = s0 + n * (int)(0.16 * rate);
                    float f0 = 2100f + (float)rng.NextDouble() * 900f;
                    int d = (int)(0.10 * rate);
                    for (int k = 0; k < d && off + k < len; k++)
                    {
                        float tk = k / (float)d;
                        float env = MathF.Sin(tk * MathF.PI) * 0.045f;
                        float f = f0 + 480f * MathF.Sin(tk * MathF.PI);
                        float v = MathF.Sin(2f * MathF.PI * f * k / rate) * env;
                        l[off + k] += v * (1f - pan);
                        r[off + k] += v * pan;
                    }
                }
            }
            SaveLoop("amb_day_forest_raw.wav", l, r, 0.35f);
        }

        // 2. Night Crickets & Cool Air
        {
            var rng = new Random(5302);
            var l = new float[len]; var r = new float[len];
            float lpL = 0f, lpR = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)rate;
                float nL = (float)(rng.NextDouble() * 2 - 1);
                float nR = (float)(rng.NextDouble() * 2 - 1);
                lpL += (nL - lpL) * 0.008f;
                lpR += (nR - lpR) * 0.008f;
                float c1Env = MathF.Max(0f, MathF.Sin(t * 2.1f)) * (0.5f + 0.5f * MathF.Sin(t * 36f));
                float c2Env = MathF.Max(0f, MathF.Sin(t * 1.7f + 1.8f)) * (0.5f + 0.5f * MathF.Sin(t * 31f));
                float c1 = MathF.Sin(2f * MathF.PI * 4180f * t) * MathF.Pow(c1Env, 2f) * 0.032f;
                float c2 = MathF.Sin(2f * MathF.PI * 3840f * t) * MathF.Pow(c2Env, 2f) * 0.025f;
                l[i] = lpL * 0.25f + c1 * 0.8f + c2 * 0.3f;
                r[i] = lpR * 0.25f + c1 * 0.3f + c2 * 0.8f;
            }
            SaveLoop("amb_night_crickets_raw.wav", l, r, 0.34f);
        }

        // 3. Steady Rain & Distant Rolling Thunder
        {
            var rng = new Random(5303);
            var l = new float[len]; var r = new float[len];
            float lpL = 0f, lpR = 0f, hpL = 0f, hpR = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)rate;
                float nL = (float)(rng.NextDouble() * 2 - 1);
                float nR = (float)(rng.NextDouble() * 2 - 1);
                lpL += (nL - lpL) * 0.22f; lpR += (nR - lpR) * 0.22f;
                hpL += (lpL - hpL) * 0.015f; hpR += (lpR - hpR) * 0.015f;
                float rainL = (lpL - hpL) * 0.55f;
                float rainR = (lpR - hpR) * 0.55f;
                // Distant gentle thunder swell around t=7s and t=15s
                float th = MathF.Exp(-MathF.Pow((t - 7.5f) / 1.8f, 2f)) * 0.55f
                         + MathF.Exp(-MathF.Pow((t - 15.2f) / 2.1f, 2f)) * 0.45f;
                float sub = MathF.Sin(2f * MathF.PI * (48f + 12f * MathF.Sin(t * 2.3f)) * t) * th * 0.22f;
                l[i] = rainL + sub + hpL * th * 1.4f;
                r[i] = rainR + sub + hpR * th * 1.4f;
            }
            SaveLoop("amb_rain_storm_raw.wav", l, r, 0.42f);
        }

        // 4. Volcanic Magma Rumble & Eerie Xeno Bio-Pulse
        {
            var rng = new Random(5304);
            var l = new float[len]; var r = new float[len];
            float lpL = 0f, lpR = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)rate;
                float nL = (float)(rng.NextDouble() * 2 - 1);
                float nR = (float)(rng.NextDouble() * 2 - 1);
                lpL += (nL - lpL) * 0.010f;
                lpR += (nR - lpR) * 0.010f;
                float pulse = 0.55f + 0.45f * MathF.Sin(t * 1.25f);
                float droneL = MathF.Sin(2f * MathF.PI * 44f * t) * 0.14f * pulse + MathF.Sin(2f * MathF.PI * 66.4f * t) * 0.06f;
                float droneR = MathF.Sin(2f * MathF.PI * 44.3f * t) * 0.14f * pulse + MathF.Sin(2f * MathF.PI * 65.8f * t) * 0.06f;
                float breathe = 0.5f + 0.5f * MathF.Sin(t * 0.48f);
                l[i] = lpL * 0.72f * breathe + droneL;
                r[i] = lpR * 0.72f * breathe + droneR;
            }
            SaveLoop("amb_caldera_hive_raw.wav", l, r, 0.40f);
        }
    }

    private static void SaveSfx(string dir, string file, float[] mono)
    {
        NormalizeMono(mono, 0.90f);
        WriteWavMono16(Path.Combine(dir, file), mono, SfxRate);
    }

    private static void NormalizeMono(float[] x, float targetPeak)
    {
        float peak = 1e-6f;
        for (int i = 0; i < x.Length; i++) peak = Math.Max(peak, MathF.Abs(x[i]));
        float g = targetPeak / peak;
        for (int i = 0; i < x.Length; i++) x[i] = MathF.Tanh(x[i] * g * 1.15f) * targetPeak;
    }

    private static void NormalizeStereo(float[] l, float[] r, float targetPeak)
    {
        float peak = 1e-6f;
        for (int i = 0; i < l.Length; i++)
            peak = Math.Max(peak, Math.Max(MathF.Abs(l[i]), MathF.Abs(r[i])));
        float g = targetPeak / peak;
        for (int i = 0; i < l.Length; i++)
        {
            l[i] = MathF.Tanh(l[i] * g * 1.05f) * targetPeak;
            r[i] = MathF.Tanh(r[i] * g * 1.05f) * targetPeak;
        }
    }

    private static void WriteWavMono16(string path, float[] samples, int rate)
    {
        using var fs = new FileStream(path, FileMode.Create);
        using var bw = new BinaryWriter(fs);
        int dataBytes = samples.Length * 2;
        bw.Write("RIFF"u8); bw.Write(36 + dataBytes); bw.Write("WAVE"u8);
        bw.Write("fmt "u8); bw.Write(16); bw.Write((short)1); bw.Write((short)1);
        bw.Write(rate); bw.Write(rate * 2); bw.Write((short)2); bw.Write((short)16);
        bw.Write("data"u8); bw.Write(dataBytes);
        for (int i = 0; i < samples.Length; i++)
            bw.Write((short)Math.Clamp((int)(samples[i] * 32767f), -32767, 32767));
    }

    private static void WriteWavStereo16(string path, float[] l, float[] r, int rate)
    {
        using var fs = new FileStream(path, FileMode.Create);
        using var bw = new BinaryWriter(fs);
        int dataBytes = l.Length * 4;
        bw.Write("RIFF"u8); bw.Write(36 + dataBytes); bw.Write("WAVE"u8);
        bw.Write("fmt "u8); bw.Write(16); bw.Write((short)1); bw.Write((short)2);
        bw.Write(rate); bw.Write(rate * 4); bw.Write((short)4); bw.Write((short)16);
        bw.Write("data"u8); bw.Write(dataBytes);
        for (int i = 0; i < l.Length; i++)
        {
            bw.Write((short)Math.Clamp((int)(l[i] * 32767f), -32767, 32767));
            bw.Write((short)Math.Clamp((int)(r[i] * 32767f), -32767, 32767));
        }
    }
}
