#!/usr/bin/env python3
"""
Wave-75 Voice Synthesis & Franchise-Purity Remaster:
1. Overwrites 3 active Xeno voice clips that still spoke legacy terms ("Overmind"/"Cerebrate")
   with franchise-clean Forsaken Lords terms ("Apex Will" / "Synapse Lord"):
   - hero_camp_kraxthul_select
   - broodqueen_select_2
   - cerebrate_ready
2. Overwrites cine_kraxthul_x1_awake so X2 Beat 0 has unique dialogue separate from M4 Beat 1.
3. Synthesizes 15 bespoke cine_* cutscene clips so ALL 48/48 campaign cutscene beats speak
   their exact displayed story dialogue verbatim.

Outputs BOTH Assets/Audio/Voices/<id>.ogg AND ForsakenLords.web/wwwroot/audio/voices/<id>.mp3,
and writes measured durations to scratch/wave75_voice_durations.json.
Reads GEMINI_API_KEY strictly from environment — never prints or logs it.
"""
import json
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
RAW_DIR = SCRATCH / "wave75_voices_raw"
DUR_OUT = SCRATCH / "wave75_voice_durations.json"

# (id, voice, dsp_mode, force_overwrite, style, text)
ITEMS = [
    # --- P0-1: 3 franchise-clean Xeno voice replacements ---
    ("hero_camp_kraxthul_select", "Sadaltager", "xeno_leviathan", True,
     "titanic subterranean alien overlord rumbling with ancient cold malice, deep guttural power",
     "The Apex Will listens through my mind."),
    ("broodqueen_select_2", "Algenib", "xeno_matriarch", True,
     "predatory venomous alien brood queen hissing with cruel hunger, slow guttural menace",
     "My brood hungers, Apex Will."),
    ("cerebrate_ready", "Sadaltager", "xeno_synapse", True,
     "cold alien telepathic monstrosity awakening slowly with sinister void resonance",
     "Synapse Lord online. The Hive hungers."),

    # --- P2-3: Unique X2 Beat 0 dialogue ---
    ("cine_kraxthul_x1_awake", "Sadaltager", "xeno_leviathan", True,
     "titanic subterranean alien overlord commanding a creeping swarm across warm river valleys, deep chilling dread",
     "The river valley warms beneath our roots. Morph fresh Spine Crawlers and swallow the Iron Crown garrison!"),

    # --- P0-2: 15 bespoke campaign cutscene beats ---
    ("cine_steward_m1_hovel", "Puck", "dry", False,
     "warm helpful medieval village steward giving clear practical field advice",
     "Build a Hovel in the BUILD tab whenever your population approaches full so we can train more troops."),
    ("cine_aldric_m1_march", "Fenrir", "field", False,
     "heroic resolute royal knight commander rallying frontier soldiers into battle",
     "Select your Shieldguards, tap Attack-Move across the ford, and shatter the raider camp!"),
    ("cine_aldric_m2_press", "Fenrir", "field", False,
     "fierce determined royal knight commander pressing an assault across contested bridges",
     "Their line bends! Press the crossings with Longbowmen and shatter Kael's Keep!"),
    ("cine_bram_m3_dawn", "Fenrir", "helm", False,
     "boisterous booming veteran siege marshal arriving with cavalry relief at sunrise",
     "Dawn breaks over the pass! Royal Bulwarks are riding in — hold steady, brothers!"),
    ("cine_aldric_m4_sanctum", "Fenrir", "field", False,
     "urgent commanding royal knight marshal fighting an alien bio-invasion",
     "Cross-train Dawnblades and Starweavers at the Sanctum — burn this Overhive to ash!"),
    ("cine_lyra_m5_relic", "Kore", "shimmer", False,
     "fierce radiant archmage declaring righteous fury over ancient stolen relics",
     "Traitors and alien broods alike shall answer to the Sun-Seal! Claim the last Relic!"),
    ("cine_lyra_m8_siege", "Kore", "shimmer", False,
     "triumphant resonant archmage directing the final siege atop a volcanic crater",
     "Bram's trebuchets are aligned and the Sun-Seal burns bright — shatter the Obsidian Overhive!"),
    ("cine_hivemind_x1_creep", "Orus", "xeno_hivemind", False,
     "colossal ancient alien hive mind instructing newborn drones in eerie booming tones",
     "Every living structure grows from a Drone and slowly heals itself atop Bio-Creep."),
    ("cine_kraxthul_x1_larva", "Sadaltager", "xeno_leviathan", False,
     "titanic subterranean alien overlord unleashing a swift swarm assault",
     "Spend Larva charges to hatch twin Scythelings and overrun their wooden camp!"),
    ("cine_kraxthul_x2_push", "Sadaltager", "xeno_leviathan", False,
     "monstrous ancient alien overlord crushing mortal defenses with chilling contempt",
     "Their wooden towers splinter beneath our Spine Crawlers. Flood the crossings and assimilate their Keep!"),
    ("cine_vexara_x3_ravagers", "Algenib", "xeno_matriarch", False,
     "feral triumphant alien brood matriarch unleashing heavy armored monsters",
     "Fresh Apex Ravagers erupt from the Spawning Pool! Shred the final crusader wave!"),
    ("cine_kraxthul_x4_evo", "Sadaltager", "xeno_leviathan", False,
     "eldritch ancient alien overlord drinking crystal relic energy with cold triumph",
     "The crystal resonance strengthens our Evolution Chamber. Seize the final Sunforged Relic!"),
    ("cine_vexara_x6_wyrms", "Algenib", "xeno_matriarch", False,
     "cruel mocking alien brood matriarch hunting dragons in volcanic skies",
     "Their sky-wyrms bleed! Tear down their spires with Vesperwings and Brood Queens!"),
    ("cine_vexara_x7_relays", "Algenib", "xeno_matriarch", False,
     "sinister exultant alien matriarch corrupting ancient crystal beacons",
     "The crystal network pulses with our spore-song. Crush Lyra's riders and lock the final Relay!"),
    ("cine_kraxthul_x8_eclipse", "Sadaltager", "xeno_leviathan", False,
     "colossal apocalyptic alien overlord proclaiming final victory over a dying realm",
     "The Sun-Seal dims at last. Unleash Broodlords and Leviathans — let the Endless Eclipse begin!"),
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


def main() -> None:
    api_key = rx.get_api_key()
    if not api_key:
        raise RuntimeError("GEMINI_API_KEY not found in environment")
    RAW_DIR.mkdir(parents=True, exist_ok=True)
    OUT_OGG.mkdir(parents=True, exist_ok=True)
    OUT_MP3.mkdir(parents=True, exist_ok=True)

    durations: dict[str, float] = {}
    for idx, (vid, voice, mode, force, style, text) in enumerate(ITEMS, 1):
        raw_wav = RAW_DIR / f"{vid}.wav"
        out_ogg = OUT_OGG / f"{vid}.ogg"
        out_mp3 = OUT_MP3 / f"{vid}.mp3"

        need_tts = not (raw_wav.exists() and raw_wav.stat().st_size > 4000)
        if need_tts:
            wav_bytes = rx.synth_tts(api_key, voice, style, text)
            raw_wav.write_bytes(wav_bytes)
            time.sleep(4.0)

        need_master = force or not (out_ogg.exists() and out_mp3.exists() and out_ogg.stat().st_size > 3000)
        if need_master:
            if mode.startswith("xeno_"):
                dur = rx.master_voice(raw_wav, out_ogg, out_mp3, mode)
            else:
                master_to_ogg(str(rx.FFMPEG), raw_wav.read_bytes(), out_ogg, mode)
                transcode_mp3(out_ogg, out_mp3)
                dur = rx.probe_duration(out_ogg)
        else:
            dur = rx.probe_duration(out_ogg)

        if dur < 1.0:
            raise RuntimeError(f"Clip {vid} unexpectedly short: {dur:.2f}s")
        durations[vid] = round(dur, 2)
        print(f"[{idx:02d}/{len(ITEMS)}] {vid}: {dur:.2f}s ({mode})", flush=True)

    DUR_OUT.write_text(json.dumps(durations, indent=2), encoding="utf-8")
    print(f"ALL_DONE ({len(durations)} clips) -> {DUR_OUT}", flush=True)


if __name__ == "__main__":
    main()
