#!/usr/bin/env python3
"""
Generate 2 new full-length stereo themes for v1.1.4 via Lyria 4 (v1beta/interactions):
- music_crown_dawn: Warm heroic early-campaign pastoral-to-march orchestral theme (Iron Crown M1/M2)
- music_xeno_citadel: Deep menacing sci-fi bio-horror subterranean hive combat theme (Xeno X6/X8)
Converts outputs to seamless .ogg (Desktop/Android) + .mp3 (WebAssembly).
Reads GEMINI_API_KEY strictly from env/registry — never prints it.
"""
import base64
import json
import os
import subprocess
import urllib.error
import urllib.request
from pathlib import Path

API_URL = "https://generativelanguage.googleapis.com/v1beta/interactions"
FFMPEG = Path(os.environ["LOCALAPPDATA"]) / r"android-build\ffmpeg\ffmpeg-master-latest-win64-gpl\bin\ffmpeg.exe"
OUT_OGG_DIR = Path(r"c:\projects\ForsakenLords\Assets\Audio\Music")
OUT_MP3_DIR = Path(r"c:\projects\ForsakenLords\ForsakenLords.web\wwwroot\audio\music")
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\music_v114")

TRACKS = [
    ("music_crown_dawn",
     "Heroic medieval fantasy RTS orchestral music, warm morning horns, gentle wooden flute, plucked lute, marching snare pulse building smoothly into noble sweeping strings and brass. Classic high-fantasy strategy game soundtrack, completely instrumental, no vocals, seamless atmospheric energy suitable for looping."),
    ("music_xeno_citadel",
     "Dark ominous sci-fi horror alien hive RTS soundtrack, deep pulsing sub-bass bio-heartbeat, eerie dissonant cello harmonics, glassy metallic skittering percussion, brooding dark ambient synth swells rising into menacing tribal war-drums. Completely instrumental, no vocals, seamless atmospheric tension suitable for looping."),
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


def extract_audio(obj: dict) -> tuple[bytes, str]:
    for step in reversed(obj.get("steps") or []):
        for part in reversed(step.get("content") or []):
            if part.get("type") == "audio" and part.get("data"):
                return base64.b64decode(part["data"]), part.get("mime_type", "audio/mpeg")
    for part in reversed(obj.get("outputs") or []):
        if part.get("type") == "audio" and part.get("data"):
            return base64.b64decode(part["data"]), part.get("mime_type", "audio/mpeg")
    raise RuntimeError(f"No audio found in response keys={list(obj.keys())}")


def main():
    RAW_DIR.mkdir(parents=True, exist_ok=True)
    OUT_OGG_DIR.mkdir(parents=True, exist_ok=True)
    OUT_MP3_DIR.mkdir(parents=True, exist_ok=True)
    api_key = get_api_key()

    for stem, prompt in TRACKS:
        raw_path = RAW_DIR / f"{stem}.bin"
        if not raw_path.exists():
            ok = False
            for model in ["lyria-4", "lyria-3.5"]:
                payload = {
                    "model": model,
                    "input": prompt,
                    "response_format": {"type": "audio", "mime_type": "audio/wav"},
                }
                req = urllib.request.Request(
                    API_URL,
                    data=json.dumps(payload).encode("utf-8"),
                    headers={"Content-Type": "application/json", "x-goog-api-key": api_key},
                    method="POST",
                )
                try:
                    print(f"[GEN] {stem} via {model}...")
                    with urllib.request.urlopen(req, timeout=300) as resp:
                        obj = json.loads(resp.read().decode("utf-8"))
                    data, mime = extract_audio(obj)
                    raw_path.write_bytes(data)
                    print(f"  [OK] {stem} ({mime}, {len(data)//1024} KB)")
                    ok = True
                    break
                except urllib.error.HTTPError as e:
                    print(f"  [WARN] {model} HTTP {e.code}: {e.read().decode('utf-8', errors='replace')[:240]}")
                except Exception as e:
                    print(f"  [WARN] {model}: {e}")
            if not ok:
                raise RuntimeError(f"Failed generating {stem}")

        ogg_out = OUT_OGG_DIR / f"{stem}.ogg"
        mp3_out = OUT_MP3_DIR / f"{stem}.mp3"
        subprocess.run([str(FFMPEG), "-y", "-i", str(raw_path), "-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-c:a", "libvorbis", "-q:a", "5", "-ar", "44100", str(ogg_out)], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        subprocess.run([str(FFMPEG), "-y", "-i", str(raw_path), "-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-c:a", "libmp3lame", "-b:a", "128k", "-ar", "44100", str(mp3_out)], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        print(f"  [MASTERED] {ogg_out.name} ({ogg_out.stat().st_size//1024} KB) + {mp3_out.name} ({mp3_out.stat().st_size//1024} KB)")
    print("Done! Generated 2 new music themes.")


if __name__ == "__main__":
    main()
