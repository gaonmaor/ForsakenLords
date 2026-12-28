#!/usr/bin/env python3
"""
Generate 16 unique Campaign Mission Briefing narrations (brief_m1..brief_m8, brief_x1..brief_x8)
plus 5 rich epic Trailer Narrator voiceover lines (scratch/trailer_v173_vo/vo_0..4.wav).
- Iron Crown briefings (brief_m1..brief_m8): Charon chronicler + epic mastering (.ogg + .mp3)
- Xeno Hive briefings (brief_x1..brief_x8): Orus Hive Mind + RemasterXenoVoicesV167 hivemind bio-horror DSP (.ogg + .mp3)
- Trailer narration (vo_0..vo_4): Charon epic cinematic narrator (.wav in scratch/trailer_v173_vo/)

Reads GEMINI_API_KEY strictly from environment — never prints or logs it.
"""
import concurrent.futures
import json
import os
import subprocess
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import RemasterXenoVoicesV167 as rx  # noqa: E402
from GenerateVoices import master_to_ogg  # noqa: E402

REPO = Path(r"c:\projects\ForsakenLords")
OUT_OGG = REPO / "Assets" / "Audio" / "Voices"
OUT_MP3 = REPO / "ForsakenLords.web" / "wwwroot" / "audio" / "voices"
SCRATCH = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch")
RAW_DIR = SCRATCH / "briefings_v173_raw"
TRAILER_VO_DIR = SCRATCH / "trailer_v173_vo"

BRIEFING_LINES = [
    # Iron Crown Arc (M1..M8)
    ("brief_m1", "Charon", "epic", "dramatic dark-fantasy chronicler narration, warm solemn gravitas",
     "Before the great war reaches the heartland, a modest border village must gather timber and ore, raise its first Barracks, and clear a band of rogue raiders camped across the ford."),
    ("brief_m2", "Charon", "epic", "dramatic dark-fantasy chronicler narration, deep urgent gravitas",
     "When High King Varion vanished atop the Obsidian Caldera, the Five Houses splintered into civil war. Now borderland raiders flying Dreadlord Kael's crimson banner threaten the river crossings of Twin Fords."),
    ("brief_m3", "Charon", "epic", "dramatic dark-fantasy chronicler narration, tense heroic defiance",
     "Furious at his loss at the fords, Dreadlord Kael hurls his finest siege column against the narrow Iron Pass. If the pass falls, Valenreach's capital stands undefended."),
    ("brief_m4", "Charon", "epic", "dramatic dark-fantasy chronicler narration, eerie ominous dread",
     "The fallen star was no comet. Crown Basin now writhes beneath violet Bio-Creep, bleeding obsidian spires, and clicking alien beasts that swallow steel and flesh alike."),
    ("brief_m5", "Charon", "epic", "dramatic dark-fantasy chronicler narration, ancient mystic urgency",
     "Three of the six Sunforged Relics rest in ruined highland shrines. Should the Xeno Apex Will absorb their resonance, it will awaken broods across every province."),
    ("brief_m6", "Charon", "epic", "dramatic dark-fantasy chronicler narration, booming battle-hardened grit",
     "Across Crown Basin, corrosive acid rains from three entrenched Xeno Spore Nests. Marshal Bram wheels his newest Ironbolt Ballistas, Trebuchets, and Alchemist Sappers onto the ridge."),
    ("brief_m7", "Charon", "epic", "dramatic dark-fantasy chronicler narration, soaring fiery majesty",
     "Vesperwing clouds swarm above the river valleys. Desperate, the Iron Crown unchains the ancient Emberwyrm Dragons and Skyclaw Griffins of Wyrmspire to rule the burning sky."),
    ("brief_m8", "Charon", "epic", "dramatic dark-fantasy chronicler narration, climactic apocalyptic grandeur",
     "Beneath storm-torn volcanic skies, the Apex Overhive coils around the sunken crater of the Shattered Crown. Infested Dreadlord Kael stands at the Apex Will's right hand as Valenreach gathers for its final reckoning."),

    # Xeno Hive Arc (X1..X8)
    ("brief_x1", "Orus", "xeno_hivemind", "colossal ancient alien hive mind awakening in cold mist, deep ominous resonance",
     "The meteor shell cracks open in silent river mist. A newborn Overhive hungers for ore and timber, teaching its first Drones to morph living flesh into an unstoppable swarm."),
    ("brief_x2", "Orus", "xeno_hivemind", "colossal ancient alien hive mind tasting mortal steel, slow predatory menace",
     "Across a thousand cold light-years, the psychic song of Valenreach's Relics drew our meteor home. Now the Overhive pulses alive in warm river mud, tasting frightened human steel."),
    ("brief_x3", "Orus", "xeno_hivemind", "colossal ancient alien hive mind directing subterranean ambush, chilling guttural dread",
     "Iron Crown lancers march on our vulnerable Spawning Grounds before the deeper brood chambers mature. Hide Spore Lurkers beneath the soil and bleed their ranks dry."),
    ("brief_x4", "Orus", "xeno_hivemind", "colossal ancient alien hive mind coveting star-metal relics, eerie eldritch hunger",
     "The star-metal artifacts left by the Starwardens sing with familiar energy. Absorb three Sunforged Relics to fuse ancient magic directly into the Hive's chitinous genome."),
    ("brief_x5", "Orus", "xeno_hivemind", "colossal ancient alien hive mind unleashing corrosive siege beasts, sinister booming wrath",
     "Four fortified Watchtowers seal the approaches to the volcanic caldera. Unleash swollen Bile Bombers and burrowed Lurkers to drown their stone parapets in toxic acid."),
    ("brief_x6", "Orus", "xeno_hivemind", "colossal ancient alien hive mind marshaling apex titans, terrifying abyssal triumph",
     "All biomass converges atop the Obsidian Caldera. The Iron Crown's surviving dragons, knights, and champions make one final stand before their Citadel joins the eternal Hive."),
    ("brief_x7", "Orus", "xeno_hivemind", "colossal ancient alien hive mind corrupting sky-wards, cold vast psychic malice",
     "Even as the Caldera fortress cracks, Archmage Lyra anchors a sky-ward network across three ancient Starwarden Relays. Sever the mortals' sightlines and bind the crystal network to the living Hive."),
    ("brief_x8", "Orus", "xeno_hivemind", "colossal ancient alien hive mind proclaiming endless cosmic eclipse, bone-rattling finale dread",
     "Blinded and cornered atop the smoking rim of Obsidian Caldera, the surviving banners of the Five Houses unite beneath Commander Aldric for one final dawn. Let the Hive answer with an endless eclipse."),
]

TRAILER_VO_LINES = [
    ("vo_0", "Charon", "epic cinematic movie-trailer narrator, deep commanding dark-fantasy gravitas",
     "For three centuries, the Iron Crown bound Valenreach in peace — until the high throne shattered, and a living violet star tore open the sky."),
    ("vo_1", "Charon", "epic cinematic movie-trailer narrator, intense dramatic contrast",
     "Now two asymmetric worlds collide: cross-trained medieval knights and spellcasters against the creeping, morphing horrors of the Xeno Hive."),
    ("vo_2", "Charon", "epic cinematic movie-trailer narrator, thunderous warlike energy",
     "Roll out Trebuchets and Ballistas, muster Officer-led Companies, and turn every ridge into a fortress of arcane fire."),
    ("vo_3", "Charon", "epic cinematic movie-trailer narrator, soaring fiery awe",
     "Unleash fire-breathing Emberwyrm Dragons, Skyclaw Griffins, and venomous Vesperwings across storm-lashed night battlefields."),
    ("vo_4", "Charon", "epic cinematic movie-trailer narrator, grand climactic finale call-to-arms",
     "Sixteen voiced campaign missions, endless Survival, Map Editor, Replay Theater, and LAN multiplayer — command the Forsaken Lords!"),
]


def transcode_mp3(src_ogg: Path, dst_mp3: Path) -> None:
    cmd = [
        str(rx.FFMPEG), "-y", "-loglevel", "error",
        "-i", str(src_ogg),
        "-ar", "22050", "-ac", "1",
        "-c:a", "libmp3lame", "-b:a", "64k",
        str(dst_mp3),
    ]
    res = subprocess.run(cmd, capture_output=True, text=True)
    if res.returncode != 0:
        raise RuntimeError(f"mp3 failed for {src_ogg.name}: {res.stderr.strip()}")


def process_briefing(api_key: str, item: tuple[str, str, str, str, str]) -> tuple[str, float]:
    vid, voice, mode, style, text = item
    out_ogg = OUT_OGG / f"{vid}.ogg"
    out_mp3 = OUT_MP3 / f"{vid}.mp3"
    raw_wav = RAW_DIR / f"{vid}.wav"

    if out_ogg.exists() and out_mp3.exists() and out_ogg.stat().st_size > 4000:
        dur = rx.probe_duration(out_ogg)
        return (vid, dur)

    if not (raw_wav.exists() and raw_wav.stat().st_size > 4000):
        wav_bytes = rx.synth_tts(api_key, voice, style, text)
        raw_wav.write_bytes(wav_bytes)

    if mode == "xeno_hivemind":
        dur = rx.master_voice(raw_wav, out_ogg, out_mp3, "hivemind")
    else:
        master_to_ogg(str(rx.FFMPEG), raw_wav.read_bytes(), out_ogg, "epic")
        transcode_mp3(out_ogg, out_mp3)
        dur = rx.probe_duration(out_ogg)

    if dur < 1.5:
        raise RuntimeError(f"Unexpectedly short duration {dur:.2f}s for {vid}")
    return (vid, dur)


def process_trailer_vo(api_key: str, item: tuple[str, str, str, str]) -> tuple[str, float]:
    vid, voice, style, text = item
    raw_wav = TRAILER_VO_DIR / f"{vid}_raw.wav"
    out_wav = TRAILER_VO_DIR / f"{vid}.wav"
    if out_wav.exists() and out_wav.stat().st_size > 8000:
        return (vid, rx.probe_duration(out_wav))
    if not (raw_wav.exists() and raw_wav.stat().st_size > 4000):
        wav_bytes = rx.synth_tts(api_key, voice, style, text)
        raw_wav.write_bytes(wav_bytes)
    # Master crisp cinematic narrator WAV (44.1kHz stereo, warm low-end presence, clean loudnorm)
    cmd = [
        str(rx.FFMPEG), "-y", "-loglevel", "error",
        "-i", str(raw_wav),
        "-af", "highpass=f=75,equalizer=f=150:t=q:w=1.2:g=2.5,equalizer=f=3200:t=q:w=1.4:g=2.0,acompressor=threshold=-16dB:ratio=3:attack=8:release=140,loudnorm=I=-14:TP=-1.5:LRA=9",
        "-ar", "44100", "-ac", "2",
        str(out_wav),
    ]
    res = subprocess.run(cmd, capture_output=True, text=True)
    if res.returncode != 0:
        raise RuntimeError(f"trailer vo master failed for {vid}: {res.stderr.strip()}")
    return (vid, rx.probe_duration(out_wav))


def main() -> None:
    api_key = rx.get_api_key()
    if not api_key:
        raise RuntimeError("GEMINI_API_KEY not found in environment.")
    RAW_DIR.mkdir(parents=True, exist_ok=True)
    TRAILER_VO_DIR.mkdir(parents=True, exist_ok=True)
    OUT_OGG.mkdir(parents=True, exist_ok=True)
    OUT_MP3.mkdir(parents=True, exist_ok=True)

    durations: dict[str, float] = {}
    for item in BRIEFING_LINES:
        vid = item[0]
        cached = (OUT_OGG / f"{vid}.ogg").exists() and (OUT_MP3 / f"{vid}.mp3").exists()
        for attempt in range(5):
            try:
                vid, dur = process_briefing(api_key, item)
                durations[vid] = dur
                print(f"[BRIEF] {vid}: {dur:.2f}s" + (" (cached)" if cached else ""), flush=True)
                break
            except Exception as e:
                if "429" in str(e) and attempt < 4:
                    wait_s = 12 + attempt * 10
                    print(f"[RATE] {vid} hit 429, sleeping {wait_s}s...", flush=True)
                    time.sleep(wait_s)
                    continue
                raise
        if not cached:
            time.sleep(4.0)

    vo_durs: dict[str, float] = {}
    for item in TRAILER_VO_LINES:
        vid = item[0]
        cached = (TRAILER_VO_DIR / f"{vid}.wav").exists()
        for attempt in range(5):
            try:
                vid, dur = process_trailer_vo(api_key, item)
                vo_durs[vid] = dur
                print(f"[TRAILER_VO] {vid}: {dur:.2f}s" + (" (cached)" if cached else ""), flush=True)
                break
            except Exception as e:
                if "429" in str(e) and attempt < 4:
                    wait_s = 12 + attempt * 10
                    print(f"[RATE] {vid} hit 429, sleeping {wait_s}s...", flush=True)
                    time.sleep(wait_s)
                    continue
                raise
        if not cached:
            time.sleep(4.0)

    print("\n--- C# CineVoiceDurations entries ---")
    for vid in [x[0] for x in BRIEFING_LINES]:
        print(f'            {{ "{vid}", {durations[vid]:.2f}f }},')
    print("\n--- Trailer VO Summary ---")
    for vid in [x[0] for x in TRAILER_VO_LINES]:
        print(f"  {vid}: {vo_durs[vid]:.2f}s")


if __name__ == "__main__":
    main()
