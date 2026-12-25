#!/usr/bin/env python3
"""
Generate 57 new cycling unit/officer/hero voice lines (v1.0.2: 370 -> 427 voices)
via Gemini 3.8 Flash TTS -> Assets/Audio/Voices/*.ogg (mastered via GenerateVoices.master_to_ogg)
and matching *.mp3 in ForsakenLords.web/wwwroot/audio/voices/.
Reads GEMINI_API_KEY strictly from environment — never logs or prints it.
"""
import base64
import json
import os
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.request
from concurrent.futures import ThreadPoolExecutor, as_completed
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from GenerateVoices import master_to_ogg  # noqa: E402

API_URL = "https://generativelanguage.googleapis.com/v1beta/interactions"
MODEL = "gemini-3.8-flash-tts"
FFMPEG = Path(os.environ["LOCALAPPDATA"]) / r"android-build\ffmpeg\ffmpeg-master-latest-win64-gpl\bin\ffmpeg.exe"
FFPROBE = FFMPEG.with_name("ffprobe.exe")
OUT_DIR = Path(r"c:\projects\ForsakenLords\Assets\Audio\Voices")
WEB_OUT_DIR = Path(r"c:\projects\ForsakenLords\ForsakenLords.web\wwwroot\audio\voices")
SCRIPT_JSON = Path(r"c:\projects\ForsakenLords\Tools\voice_script.json")

# (id, voice, dsp, style, text)
LINES = [
    # 1. Peasant (3)
    ("peasant_attack_1", "Puck", "dry", "panicked comedic medieval peasant swinging a pitchfork",
     "Whoa—me?! Alright, taste pitchfork!"),
    ("peasant_attack_2", "Puck", "dry", "plucky cheeky medieval peasant charging into a brawl",
     "For the village! Watch the knuckles!"),
    ("peasant_order_repair_2", "Puck", "dry", "upbeat weary medieval peasant patching walls",
     "Bit of timber and spit—good as new!"),

    # 2. Elite & Siege Move (5)
    ("catapult_move_2", "Fenrir", "helm", "gruff hearty heavy siege engineer",
     "Heave the timbers! Roll her forward!"),
    ("ironbreaker_move_2", "Fenrir", "helm", "fierce gruff dwarven-style berserker",
     "Heavy boots, steady march—let's go!"),
    ("arbalest_move_2", "Charon", "dry", "crisp disciplined veteran crossbowman",
     "Relocating firing line. Double time."),
    ("pyromancer_move_2", "Puck", "shimmer", "gleeful cackling arcane fire mage",
     "Ooh, moving! Mind the sparks, haha!"),
    ("griffin_move_2", "Kore", "field", "noble soaring sky-knight command",
     "Catch the updraft! Onward!"),

    # 3. Siege Specialties (3)
    ("ballista_siege_2", "Algenib", "workshop", "boisterous gravelly siege tinkerer, gleeful",
     "Aim for the keystone—watch it crumble!"),
    ("dragon_siege_2", "Algenib", "dragon", "slow, booming, menacing ancient dragon power",
     "Their stone towers shall melt to slag!"),
    ("footman_siege_2", "Charon", "helm", "crisp soldierly bark, resolute",
     "Breach the walls! Tear it down!"),

    # 4. Officers — Lieutenants & Commanders (5)
    ("officer_order_move_2", "Gacrux", "field", "crisp authoritative officer bark",
     "Column advance! Keep tight ranks!"),
    ("officer_order_hold_2", "Gacrux", "field", "crisp authoritative officer bark",
     "Plant your shields! Not one step back!"),
    ("officer_order_hunt_2", "Gacrux", "field", "crisp authoritative officer bark",
     "Sweep the perimeter—leave none standing!"),
    ("officer_order_assault_2", "Gacrux", "field", "crisp authoritative officer bark",
     "Sound the charge! Break their line!"),
    ("officer_order_retreat_2", "Gacrux", "field", "crisp authoritative officer bark",
     "Tactical withdrawal! Regroup at the keep!"),

    # 5. Skirmish Heroes (9)
    ("hero_warlord_move_2", "Algenib", "epic", "ferocious booming warlord king",
     "The road of conquest lies ahead!"),
    ("hero_warlord_attack_1", "Algenib", "epic", "ferocious booming warlord king",
     "Feel the weight of the Iron Crown!"),
    ("hero_warlord_attack_2", "Algenib", "epic", "ferocious booming warlord king",
     "Shatter them! Show no mercy!"),
    ("hero_shadowstalker_move_2", "Kore", "dry", "silky lethal hushed confidence",
     "Silent as dusk. Already there."),
    ("hero_shadowstalker_attack_1", "Kore", "dry", "silky lethal hushed confidence",
     "One arrow. One shadow. Done."),
    ("hero_shadowstalker_attack_2", "Kore", "dry", "silky lethal hushed confidence",
     "They never hear the bowstring."),
    ("hero_archmage_move_2", "Sadaltager", "reverb", "theatrical wise elder wizard",
     "By astral currents, I glide onward."),
    ("hero_archmage_attack_1", "Sadaltager", "reverb", "theatrical wise elder wizard",
     "Unleash the starfire upon them!"),
    ("hero_archmage_attack_2", "Sadaltager", "reverb", "theatrical wise elder wizard",
     "Witness the wrath of the arcane!"),

    # 6. Xeno Vocal Units (8)
    ("cerebrate_move_2", "Sadaltager", "hivemind", "cold sinister telepathic alien node, slow echoing",
     "The nexus drifts onward. Obey."),
    ("cerebrate_attack_2", "Sadaltager", "hivemind", "cold sinister telepathic alien node, menacing",
     "Sever their minds. Consume the flesh."),
    ("broodqueen_select_2", "Algenib", "hivemind", "regal ominous alien brood matriarch",
     "My brood hungers, Overmind."),
    ("broodqueen_move_2", "Algenib", "hivemind", "regal ominous alien brood matriarch",
     "The creep spreads where I tread."),
    ("broodqueen_poked_2", "Algenib", "hivemind", "irritated regal ominous alien brood matriarch",
     "Do not prod the matriarch, little drone."),
    ("leviathan_select_2", "Sadaltager", "hivemind", "titanic booming subterranean alien behemoth",
     "The deep earth trembles at my waking."),
    ("leviathan_move_2", "Sadaltager", "hivemind", "titanic booming subterranean alien behemoth",
     "Stone and bone part before the colossus."),
    ("leviathan_poked_2", "Sadaltager", "hivemind", "annoyed titanic booming subterranean alien behemoth",
     "Poke the mountain again and be crushed."),

    # 7. All 6 Campaign Heroes (24)
    ("hero_camp_aldric_select_2", "Fenrir", "field", "steadfast royal knight commander",
     "Valenreach endures while my blade stands."),
    ("hero_camp_aldric_move_2", "Fenrir", "field", "steadfast royal knight commander",
     "Vanguard forward! Stay on my banner!"),
    ("hero_camp_aldric_attack_2", "Fenrir", "field", "steadfast royal knight commander",
     "Strike true for the Shattered Crown!"),
    ("hero_camp_aldric_poked_2", "Fenrir", "field", "wry weary royal knight commander",
     "Easy, commander—this armor already weighs a ton."),

    ("hero_camp_lyra_select_2", "Kore", "shimmer", "serene mystical archmage poise",
     "The stars whisper our next move."),
    ("hero_camp_lyra_move_2", "Kore", "shimmer", "serene mystical archmage poise",
     "Swift as starlight—I am on my way."),
    ("hero_camp_lyra_attack_2", "Kore", "shimmer", "commanding mystical archmage casting",
     "Arcane fire, answer my call!"),
    ("hero_camp_lyra_poked_2", "Kore", "shimmer", "playful dry mystical archmage",
     "Careful—poke an archmage and you might sprout antlers."),

    ("hero_camp_bram_select_2", "Fenrir", "helm", "gruff hearty veteran siege marshal",
     "Steel checked, horses restless. What's the play?"),
    ("hero_camp_bram_move_2", "Fenrir", "helm", "gruff hearty veteran siege marshal",
     "Spurs in! Ride hard, lads!"),
    ("hero_camp_bram_attack_2", "Fenrir", "helm", "booming veteran siege marshal charging",
     "Trample their line to dust!"),
    ("hero_camp_bram_poked_2", "Fenrir", "helm", "grumbling humorous veteran siege marshal",
     "Hey! Keep tapping and I'll draft you to shovel the stables."),

    ("hero_camp_kael_select_2", "Charon", "dreadlord", "cold menacing dark warlord",
     "Speak swiftly. My patience rots."),
    ("hero_camp_kael_move_2", "Charon", "dreadlord", "cold menacing dark warlord",
     "Shadow claims every road I walk."),
    ("hero_camp_kael_attack_2", "Charon", "dreadlord", "chilling furious dark warlord",
     "Kneel before the Forsaken Throne!"),
    ("hero_camp_kael_poked_2", "Charon", "dreadlord", "darkly amused menacing warlord",
     "Amusing. Most mortals lose a hand after the third poke."),

    ("hero_camp_kraxthul_select_2", "Sadaltager", "hivemind", "deep resonant alien elder cerebrate",
     "A thousand minds listen through me."),
    ("hero_camp_kraxthul_move_2", "Sadaltager", "hivemind", "deep resonant alien elder cerebrate",
     "The swarm shifts like a dark tide."),
    ("hero_camp_kraxthul_attack_2", "Sadaltager", "hivemind", "wrathful alien elder cerebrate",
     "Drown them in chitin and acid!"),
    ("hero_camp_kraxthul_poked_2", "Sadaltager", "hivemind", "cold irritated alien elder cerebrate",
     "Your thoughts are loud, tiny commander. Cease."),

    ("hero_camp_vexara_select_2", "Algenib", "hivemind", "sinister predatory alien brood matriarch",
     "The huntress of the void awaits."),
    ("hero_camp_vexara_move_2", "Algenib", "hivemind", "sinister predatory alien brood matriarch",
     "Slipping through the spore mist."),
    ("hero_camp_vexara_attack_2", "Algenib", "hivemind", "ferocious predatory alien brood matriarch",
     "Tear their wings! Leave only bone!"),
    ("hero_camp_vexara_poked_2", "Algenib", "hivemind", "menacing dry alien brood matriarch",
     "Keep prodding and I'll feed you to the hatchlings."),
]


def get_api_key() -> str:
    key = os.environ.get("GEMINI_API_KEY", "").strip()
    if key:
        return key
    try:
        import winreg
        for root, sub in [
            (winreg.HKEY_CURRENT_USER, r"Environment"),
            (winreg.HKEY_LOCAL_MACHINE, r"SYSTEM\CurrentControlSet\Control\Session Manager\Environment"),
        ]:
            try:
                with winreg.OpenKey(root, sub) as k:
                    val, _ = winreg.QueryValueEx(k, "GEMINI_API_KEY")
                    if val and str(val).strip():
                        return str(val).strip()
            except OSError:
                continue
    except ImportError:
        pass
    return ""


def extract_audio_b64(obj: dict) -> str:
    for step in reversed(obj.get("steps") or []):
        for part in reversed(step.get("content") or []):
            if part.get("type") == "audio" and part.get("data"):
                return part["data"]
    out = obj.get("output_audio")
    if isinstance(out, dict) and out.get("data"):
        return out["data"]
    raise RuntimeError(f"No audio payload found keys={list(obj.keys())}")


def synth_one(api_key: str, voice: str, style: str, text: str) -> bytes:
    payload = {
        "model": MODEL,
        "input": [{
            "type": "user_input",
            "content": [{
                "type": "text",
                "text": text,
                "annotations": [{"type": "speech_metadata", "style": style}],
            }],
        }],
        "response_format": {"type": "audio"},
        "generation_config": {"speech_config": [{"voice": voice}]},
        "store": False,
    }
    data = json.dumps(payload).encode("utf-8")
    req = urllib.request.Request(
        API_URL,
        data=data,
        headers={"Content-Type": "application/json", "x-goog-api-key": api_key},
        method="POST",
    )
    delay = 6.0
    for attempt in range(5):
        try:
            with urllib.request.urlopen(req, timeout=90) as resp:
                obj = json.loads(resp.read().decode("utf-8"))
            return base64.b64decode(extract_audio_b64(obj))
        except urllib.error.HTTPError as e:
            body = e.read().decode("utf-8", errors="replace")[:260]
            if e.code in (429, 500, 502, 503, 504) and attempt < 4:
                time.sleep(delay)
                delay = min(delay * 1.8, 35.0)
                continue
            raise RuntimeError(f"HTTP {e.code}: {body}")
        except Exception as e:
            if attempt < 4:
                time.sleep(delay)
                delay = min(delay * 1.6, 25.0)
                continue
            raise
    raise RuntimeError("Retries exhausted")


def probe_duration(path: Path) -> float:
    res = subprocess.run(
        [str(FFPROBE), "-v", "error", "-show_entries", "format=duration",
         "-of", "default=noprint_wrappers=1:nokey=1", str(path)],
        capture_output=True, text=True,
    )
    if res.returncode != 0:
        return -1.0
    try:
        return float(res.stdout.strip())
    except ValueError:
        return -1.0


def transcode_mp3(ogg_path: Path, mp3_path: Path) -> None:
    mp3_path.parent.mkdir(parents=True, exist_ok=True)
    res = subprocess.run(
        [str(FFMPEG), "-y", "-loglevel", "error", "-i", str(ogg_path),
         "-ar", "22050", "-ac", "1", "-c:a", "libmp3lame", "-q:a", "5", str(mp3_path)],
        capture_output=True, text=True,
    )
    if res.returncode != 0:
        raise RuntimeError(f"MP3 transcode failed for {ogg_path.name}: {res.stderr.strip()}")


def process_line(api_key: str, item: tuple) -> tuple:
    vid, voice, dsp, style, text = item
    out_ogg = OUT_DIR / f"{vid}.ogg"
    out_mp3 = WEB_OUT_DIR / f"{vid}.mp3"
    if out_ogg.exists() and out_ogg.stat().st_size > 2000 and "--force" not in sys.argv:
        dur = probe_duration(out_ogg)
        if dur >= 0.3:
            if not out_mp3.exists() or out_mp3.stat().st_size < 1000:
                transcode_mp3(out_ogg, out_mp3)
            return vid, "SKIP", dur
    wav_bytes = synth_one(api_key, voice, style, text)
    master_to_ogg(str(FFMPEG), wav_bytes, out_ogg, dsp)
    dur = probe_duration(out_ogg)
    if dur < 0.3:
        raise RuntimeError(f"Duration too short ({dur:.2f}s) for {vid}")
    transcode_mp3(out_ogg, out_mp3)
    return vid, "GEN", dur


def append_to_voice_script() -> int:
    raw = json.loads(SCRIPT_JSON.read_text(encoding="utf-8"))
    if isinstance(raw, dict):
        items = raw.setdefault("lines", [])
    else:
        items = raw
    existing = {it.get("id") for it in items if isinstance(it, dict)}
    added = 0
    for vid, voice, dsp, style, text in LINES:
        if vid not in existing:
            items.append({
                "id": vid,
                "voice": voice,
                "dsp": dsp,
                "style": style,
                "text": text,
            })
            added += 1
    if added > 0:
        SCRIPT_JSON.write_text(json.dumps(raw, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    return added


def main() -> int:
    api_key = get_api_key()
    if not api_key:
        print("ERROR: GEMINI_API_KEY not found in environment.", file=sys.stderr)
        return 1
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    WEB_OUT_DIR.mkdir(parents=True, exist_ok=True)

    assert len(LINES) == 57, f"Expected 57 lines, got {len(LINES)}"
    ok = 0
    gen = 0
    failed = []
    with ThreadPoolExecutor(max_workers=4) as ex:
        futs = {ex.submit(process_line, api_key, item): item[0] for item in LINES}
        for fut in as_completed(futs):
            vid = futs[fut]
            try:
                _, status, dur = fut.result()
                ok += 1
                if status == "GEN":
                    gen += 1
                print(f"[{status}] {vid:32s} {dur:.2f}s", flush=True)
            except Exception as e:
                failed.append((vid, str(e)))
                print(f"[FAIL] {vid:32s} {e}", flush=True)

    added = append_to_voice_script()
    ogg_cnt = len(list(OUT_DIR.glob("*.ogg")))
    mp3_cnt = len(list(WEB_OUT_DIR.glob("*.mp3")))
    print(f"\nDONE: ok={ok}/{len(LINES)} generated={gen} failed={len(failed)} script_added={added} ogg_total={ogg_cnt} mp3_total={mp3_cnt}")
    if failed:
        for vid, err in failed:
            print(f"  FAILED {vid}: {err}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
