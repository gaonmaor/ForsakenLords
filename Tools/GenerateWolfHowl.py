#!/usr/bin/env python3
"""
Generate a real, majestic, yet hilariously wonky wolf howl for the Wonky Wolf Games
company intro splash via Gemini 3.8 Flash TTS -> Assets/Audio/Sfx/sfx_wonky_wolf_howl.wav
and copy to ForsakenLords.web/wwwroot/audio/sfx/sfx_wonky_wolf_howl.wav.
Reads GEMINI_API_KEY strictly from env/registry — never prints or logs it.
"""
import base64
import json
import os
import shutil
import subprocess
import sys
import tempfile
import urllib.error
import urllib.request
from pathlib import Path

API_URL = "https://generativelanguage.googleapis.com/v1beta/interactions"
MODEL = "gemini-3.8-flash-tts"
FFMPEG = Path(os.environ["LOCALAPPDATA"]) / r"android-build\ffmpeg\ffmpeg-master-latest-win64-gpl\bin\ffmpeg.exe"
FFPROBE = FFMPEG.with_name("ffprobe.exe")
OUT_WAV = Path(r"c:\projects\ForsakenLords\Assets\Audio\Sfx\sfx_wonky_wolf_howl.wav")
WEB_WAV = Path(r"c:\projects\ForsakenLords\ForsakenLords.web\wwwroot\audio\sfx\sfx_wonky_wolf_howl.wav")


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


def main() -> int:
    api_key = get_api_key()
    if not api_key:
        print("ERROR: GEMINI_API_KEY missing.", file=sys.stderr)
        return 1

    payload = {
        "model": MODEL,
        "input": [{
            "type": "user_input",
            "content": [{
                "type": "text",
                "text": "<inhale> Awooooo—ooo-YIP! Ruff!",
                "annotations": [{
                    "type": "speech_metadata",
                    "style": "Short punchy 2.5-second comedic sound effect: starts as an authentic wild timber wolf howl, cracks into a hilarious squeaky yodel halfway through, and ends instantly with one proud playful wolf bark",
                }],
            }],
        }],
        "response_format": {"type": "audio"},
        "generation_config": {"speech_config": [{"voice": "Fenrir"}]},
        "store": False,
    }
    req = urllib.request.Request(
        API_URL,
        data=json.dumps(payload).encode("utf-8"),
        headers={"Content-Type": "application/json", "x-goog-api-key": api_key},
        method="POST",
    )
    try:
        with urllib.request.urlopen(req, timeout=90) as resp:
            obj = json.loads(resp.read().decode("utf-8"))
        wav_bytes = base64.b64decode(extract_audio_b64(obj))
    except urllib.error.HTTPError as e:
        print(f"ERROR HTTP {e.code}: {e.read().decode('utf-8', errors='replace')[:300]}", file=sys.stderr)
        return 1

    with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as tf:
        tf.write(wav_bytes)
        tmp_wav = Path(tf.name)
    try:
        OUT_WAV.parent.mkdir(parents=True, exist_ok=True)
        WEB_WAV.parent.mkdir(parents=True, exist_ok=True)
        af = (
            "silenceremove=start_periods=1:start_silence=0.03:start_threshold=-40dB,"
            "areverse,silenceremove=start_periods=1:start_silence=0.08:start_threshold=-40dB,areverse,"
            "highpass=f=70,equalizer=f=180:t=q:w=1.1:g=3.0,equalizer=f=2400:t=q:w=1.4:g=2.2,"
            "aecho=0.8:0.78:58|126:0.20|0.10,"
            "acompressor=threshold=-18dB:ratio=3.0:attack=6:release=120,"
            "loudnorm=I=-14:TP=-1.0:LRA=11,"
            "afade=t=out:st=3.6:d=0.4,atrim=0:4.0"
        )
        res = subprocess.run(
            [str(FFMPEG), "-y", "-loglevel", "error", "-i", str(tmp_wav),
             "-af", af, "-ar", "22050", "-ac", "1", "-c:a", "pcm_s16le", str(OUT_WAV)],
            capture_output=True, text=True,
        )
        if res.returncode != 0:
            print(f"FFmpeg error: {res.stderr}", file=sys.stderr)
            return 1
        shutil.copy2(OUT_WAV, WEB_WAV)
    finally:
        tmp_wav.unlink(missing_ok=True)

    dur_res = subprocess.run(
        [str(FFPROBE), "-v", "error", "-show_entries", "format=duration",
         "-of", "default=noprint_wrappers=1:nokey=1", str(OUT_WAV)],
        capture_output=True, text=True,
    )
    dur = float(dur_res.stdout.strip()) if dur_res.returncode == 0 else -1.0
    print(f"SUCCESS: {OUT_WAV} ({dur:.2f}s, {OUT_WAV.stat().st_size} bytes)")
    print(f"COPIED:  {WEB_WAV}")
    if dur < 1.0 or dur > 6.5:
        print(f"WARNING: duration {dur:.2f}s outside typical 1.2-4.5s range!", file=sys.stderr)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
