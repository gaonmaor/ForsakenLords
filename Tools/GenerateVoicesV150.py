#!/usr/bin/env python3
"""
Generate v1.5.0 cycling voice lines for Sunshield Bulwark (UnitType.RoyalGuard)
via Gemini 3.8 Flash TTS, mastering to .ogg (Desktop/Android) + .mp3 (WebAssembly).
Never logs GEMINI_API_KEY.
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
TMP_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\voices_v150")

GUARD_STYLE = "Deep, stoic, dignified medieval royal guard veteran wearing a heavy steel helm, calm ironclad authority with subtle dry humor, crisp RTS unit bark."

LINES = [
    ("royalguard_select_0", "Algenib", GUARD_STYLE, "The wall stands."),
    ("royalguard_select_1", "Algenib", GUARD_STYLE, "Shields locked, my lord."),
    ("royalguard_select_2", "Algenib", GUARD_STYLE, "For the Shattered Crown."),
    ("royalguard_move_0", "Algenib", GUARD_STYLE, "Advancing in formation."),
    ("royalguard_move_1", "Algenib", GUARD_STYLE, "Steady march. No one breaks through."),
    ("royalguard_move_2", "Algenib", GUARD_STYLE, "Taking the front line."),
    ("royalguard_attack_0", "Algenib", GUARD_STYLE, "Hold nothing back!"),
    ("royalguard_attack_1", "Algenib", GUARD_STYLE, "Break upon my shield!"),
    ("royalguard_attack_2", "Algenib", GUARD_STYLE, "Halberd ready!"),
    ("royalguard_poked_0", "Algenib", GUARD_STYLE, "Careful—that polish took three squires and an afternoon."),
    ("royalguard_poked_1", "Algenib", GUARD_STYLE, "No, I do not blink during sieges. Or naps."),
    ("royalguard_poked_2", "Algenib", GUARD_STYLE, "If you poke the shield again, it pokes back."),
]


def get_api_key() -> str:
    key = os.environ.get("GEMINI_API_KEY", "").strip()
    if key:
        return key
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
            print(f"[{i}/{len(LINES)}] SKIP {stem}")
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
                print(f"  [WARN] {stem} HTTP {e.code}")
                time.sleep(12 if e.code == 429 else 2)
        if not wav_path.exists():
            raise RuntimeError(f"Failed TTS for {stem}")
        subprocess.run([str(FFMPEG), "-y", "-i", str(wav_path), "-af", "loudnorm=I=-15:TP=-1.5:LRA=7", "-c:a", "libvorbis", "-q:a", "4", "-ar", "24000", str(ogg_out)], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        subprocess.run([str(FFMPEG), "-y", "-i", str(wav_path), "-af", "loudnorm=I=-15:TP=-1.5:LRA=7", "-c:a", "libmp3lame", "-b:a", "64k", "-ar", "24000", str(mp3_out)], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        print(f"[{i}/{len(LINES)}] [OK] {stem}")
        time.sleep(4.5)
    print(f"Done! Generated {len(LINES)} v1.5.0 voice lines.")


if __name__ == "__main__":
    main()
