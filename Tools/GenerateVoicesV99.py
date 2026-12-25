#!/usr/bin/env python3
"""
Generate 6 tactical Sprint 61 (v0.99.1) voice lines via Gemini 3.8 Flash TTS
(separate RPD bucket from flash-lite-tts) -> Assets/Audio/Voices/*.ogg.
Reads GEMINI_API_KEY strictly from env — never logs or prints it.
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
from pathlib import Path

API_URL = "https://generativelanguage.googleapis.com/v1beta/interactions"
MODEL = "gemini-3.8-flash-tts"
FFMPEG = Path(os.environ["LOCALAPPDATA"]) / r"android-build\ffmpeg\ffmpeg-master-latest-win64-gpl\bin\ffmpeg.exe"
OUT_DIR = Path(r"c:\projects\ForsakenLords\Assets\Audio\Voices")

HERALD_FILTER = (
    "highpass=f=80,equalizer=f=160:t=q:w=1.0:g=2.2,equalizer=f=3200:t=q:w=1.5:g=2.0,"
    "aecho=0.8:0.75:26:0.12,acompressor=threshold=-20dB:ratio=3.5:attack=5:release=110"
)
HIVEMIND_COMPLEX = (
    "[0:a]asetrate=24000*0.84,aresample=24000,atempo=1.18,volume=0.85[low];"
    "[0:a]asetrate=24000*0.97,aresample=24000,atempo=1.03,volume=0.55[mid];"
    "[0:a]volume=0.45[dry];"
    "[low][mid][dry]amix=inputs=3:duration=longest:dropout_transition=0,"
    "highpass=f=50,equalizer=f=110:t=q:w=1.0:g=4.0,aecho=0.8:0.86:36|78:0.28|0.18,"
    "acompressor=threshold=-20dB:ratio=3.5:attack=6:release=140"
)

LINES = [
    ("herald_bombard_ready", "Charon", "Urgent medieval battlefield herald calling out artillery fire",
     "Artillery range locked. Level the earth!", "herald"),
    ("herald_boss_slain", "Charon", "Triumphant epic medieval herald announcing a fallen giant boss",
     "A titan falls! Valenreach breathes easier this day!", "herald"),
    ("herald_hero_fallen", "Charon", "Solemn urgent medieval herald warning that a champion fell",
     "A champion has fallen! Restore them at the Altar!", "herald"),
    ("hivemind_boss_slain", "Orus", "Ominous deep alien hive mind speaking coldly and slowly with dark menace",
     "The giant is devoured. Absorb its essence into the brood.", "hivemind"),
    ("hivemind_hero_fallen", "Orus", "Ominous deep alien hive mind warning coldly that an apex brood unit fell",
     "An apex vessel severed. Reconstitute it within the Overhive.", "hivemind"),
    ("hivemind_under_attack", "Orus", "Menacing urgent alien hive mind echoing from deep beneath the earth",
     "The hive carapace bleeds! Swarm the intruders!", "hivemind"),
]


def extract_audio_b64(obj: dict) -> str:
    for step in reversed(obj.get("steps") or []):
        for part in reversed(step.get("content") or []):
            if part.get("type") == "audio" and part.get("data"):
                return part["data"]
    out = obj.get("output_audio")
    if isinstance(out, dict) and out.get("data"):
        return out["data"]
    raise RuntimeError(f"No audio payload found keys={list(obj.keys())}")


def synth_one(api_key: str, voice: str, direction: str, text: str) -> bytes:
    payload = {
        "model": MODEL,
        "input": [{
            "type": "user_input",
            "content": [{
                "type": "text",
                "text": text,
                "annotations": [{"type": "speech_metadata", "style": direction}],
            }],
        }],
        "response_format": {"type": "audio"},
        "generation_config": {"speech_config": [{"voice": voice}]},
        "store": False,
    }
    req = urllib.request.Request(
        API_URL,
        data=json.dumps(payload).encode("utf-8"),
        headers={"Content-Type": "application/json", "x-goog-api-key": api_key},
        method="POST",
    )
    for attempt in range(3):
        try:
            with urllib.request.urlopen(req, timeout=90) as resp:
                obj = json.loads(resp.read().decode("utf-8"))
            return base64.b64decode(extract_audio_b64(obj))
        except urllib.error.HTTPError as e:
            body = e.read().decode("utf-8", errors="replace")[:280]
            if e.code == 429 and attempt < 2:
                time.sleep(8)
                continue
            raise RuntimeError(f"HTTP {e.code}: {body}")
    raise RuntimeError("Retries exhausted")


def main() -> int:
    api_key = os.environ.get("GEMINI_API_KEY", "").strip()
    if not api_key:
        print("ERROR: GEMINI_API_KEY missing in env.", file=sys.stderr)
        return 1
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    ok = 0
    for vid, voice, direction, text, dsp in LINES:
        out_ogg = OUT_DIR / f"{vid}.ogg"
        if out_ogg.exists() and "--force" not in sys.argv:
            print(f"[SKIP] {vid}")
            ok += 1
            continue
        wav_bytes = synth_one(api_key, voice, direction, text)
        with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as tf:
            tf.write(wav_bytes)
            tmp_wav = Path(tf.name)
        try:
            if dsp == "hivemind":
                cmd = [str(FFMPEG), "-y", "-i", str(tmp_wav), "-filter_complex", HIVEMIND_COMPLEX,
                       "-ar", "24000", "-ac", "1", "-c:a", "libvorbis", "-q:a", "4", str(out_ogg), "-loglevel", "error"]
            else:
                cmd = [str(FFMPEG), "-y", "-i", str(tmp_wav), "-af", HERALD_FILTER,
                       "-ar", "24000", "-ac", "1", "-c:a", "libvorbis", "-q:a", "4", str(out_ogg), "-loglevel", "error"]
            subprocess.run(cmd, check=True)
            print(f"  [SAVED] {vid}.ogg ({out_ogg.stat().st_size // 1024} KB)")
            ok += 1
        finally:
            tmp_wav.unlink(missing_ok=True)
    print(f"DONE: {ok}/{len(LINES)} v0.99.1 voice lines ready.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
