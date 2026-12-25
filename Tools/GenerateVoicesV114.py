#!/usr/bin/env python3
"""
Generate v1.1.4 voice lines via Gemini 3.8 Flash TTS:
- 2 new onboarding campaign intro lines (M1 Lumber & Steel, X1 First Hatching)
- 12 cycling lines for new playable unit: Alchemist Sapper (select/move/attack/poked)
Masters each clip to .ogg (Desktop/Android) + .mp3 (WebAssembly).
Reads GEMINI_API_KEY strictly from env/registry — never prints it.
"""
import base64
import json
import os
import subprocess
import time
import urllib.error
import urllib.request
from pathlib import Path

API_URL = "https://generativelanguage.googleapis.com/v1beta/interactions"
MODEL = "gemini-3.8-flash-tts"
FFMPEG = Path(os.environ["LOCALAPPDATA"]) / r"android-build\ffmpeg\ffmpeg-master-latest-win64-gpl\bin\ffmpeg.exe"
OUT_OGG = Path(r"c:\projects\ForsakenLords\Assets\Audio\Voices")
OUT_MP3 = Path(r"c:\projects\ForsakenLords\ForsakenLords.web\wwwroot\audio\voices")
TMP_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\voices_v114")

ALDRIC_STYLE = "Noble, resonant, heroic medieval human commander speaking with calm determination."
KRAX_STYLE = "Deep, ominous, resonant alien hive overlord telepathic voice, slight raspy menacing undertone."
SAPPER_STYLE = "Excited, raspy, manic-cheerful fantasy demolitionist alchemist with a mischievous grin, short punchy RTS unit bark."

LINES = [
    ("cine_aldric_m1_basics", "Orus", ALDRIC_STYLE, "First, gather timber and ore, raise a Barracks, and train our Shieldguards. Together we reclaim the frontier!"),
    ("cine_kraxthul_x1_hatch", "Charon", KRAX_STYLE, "Awaken, little Drones. Morph the Spawning Pool, expand the living creep, and consume their weak outpost."),

    ("sapper_select_0", "Puck", SAPPER_STYLE, "Got a match?"),
    ("sapper_select_1", "Puck", SAPPER_STYLE, "Volatile and ready!"),
    ("sapper_select_2", "Puck", SAPPER_STYLE, "Careful, that barrel ticks!"),
    ("sapper_move_0", "Puck", SAPPER_STYLE, "Walking very gently!"),
    ("sapper_move_1", "Puck", SAPPER_STYLE, "Don't bump my keg!"),
    ("sapper_move_2", "Puck", SAPPER_STYLE, "Rolling out the sparks!"),
    ("sapper_attack_0", "Puck", SAPPER_STYLE, "Light the fuse!"),
    ("sapper_attack_1", "Puck", SAPPER_STYLE, "Stand back, big boom incoming!"),
    ("sapper_attack_2", "Puck", SAPPER_STYLE, "Special delivery of brimstone!"),
    ("sapper_poked_0", "Puck", SAPPER_STYLE, "Hey! Keep sparks away from my pockets!"),
    ("sapper_poked_1", "Puck", SAPPER_STYLE, "Tick-tock! Keep poking and we both fly!"),
    ("sapper_poked_2", "Puck", SAPPER_STYLE, "I lost two eyebrows in training. Best day ever!"),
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
                pass
    except Exception:
        pass
    raise RuntimeError("GEMINI_API_KEY not found.")


def extract_audio(obj: dict) -> bytes:
    for step in reversed(obj.get("steps") or []):
        for part in reversed(step.get("content") or []):
            if part.get("type") == "audio" and part.get("data"):
                return base64.b64decode(part["data"])
    for part in reversed(obj.get("outputs") or []):
        if part.get("type") == "audio" and part.get("data"):
            return base64.b64decode(part["data"])
    raise RuntimeError(f"No audio in response keys={list(obj.keys())}")


def main():
    TMP_DIR.mkdir(parents=True, exist_ok=True)
    OUT_OGG.mkdir(parents=True, exist_ok=True)
    OUT_MP3.mkdir(parents=True, exist_ok=True)
    api_key = get_api_key()

    for i, (stem, voice_name, style, text) in enumerate(LINES, 1):
        ogg_out = OUT_OGG / f"{stem}.ogg"
        mp3_out = OUT_MP3 / f"{stem}.mp3"
        if ogg_out.exists() and mp3_out.exists():
            print(f"[{i}/{len(LINES)}] SKIP {stem} (exists)")
            continue
        wav_path = TMP_DIR / f"{stem}.wav"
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
            "generation_config": {"speech_config": [{"voice": voice_name}]},
            "response_format": {"type": "audio"},
        }
        req = urllib.request.Request(
            API_URL,
            data=json.dumps(payload).encode("utf-8"),
            headers={"Content-Type": "application/json", "x-goog-api-key": api_key},
            method="POST",
        )
        for attempt in range(3):
            try:
                with urllib.request.urlopen(req, timeout=120) as resp:
                    obj = json.loads(resp.read().decode("utf-8"))
                wav_path.write_bytes(extract_audio(obj))
                break
            except urllib.error.HTTPError as e:
                print(f"  [WARN] {stem} HTTP {e.code}: {e.read().decode('utf-8', errors='replace')[:180]}")
                time.sleep(6 if e.code == 429 else 2)
        if not wav_path.exists():
            raise RuntimeError(f"Failed TTS for {stem}")
        subprocess.run([str(FFMPEG), "-y", "-i", str(wav_path), "-af", "loudnorm=I=-15:TP=-1.5:LRA=7", "-c:a", "libvorbis", "-q:a", "4", "-ar", "24000", str(ogg_out)], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        subprocess.run([str(FFMPEG), "-y", "-i", str(wav_path), "-af", "loudnorm=I=-15:TP=-1.5:LRA=7", "-c:a", "libmp3lame", "-b:a", "64k", "-ar", "24000", str(mp3_out)], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        print(f"[{i}/{len(LINES)}] [OK] {stem}")
        time.sleep(0.5)
    print(f"Done! Generated {len(LINES)} v1.1.4 voice lines.")


if __name__ == "__main__":
    main()
