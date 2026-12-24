#!/usr/bin/env python3
"""
Generate painted 16:9 title key art for Forsaken Lords v0.39.0
via Paid-Tier Gemini Interactions API (gemini-nano-banana-2.1, fallback gemini-3.1-flash-lite-image).
Stdlib only. Reads GEMINI_API_KEY strictly from environment — never prints it.
"""
import base64
import json
import os
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

API_URL = "https://generativelanguage.googleapis.com/v1beta/interactions"
MODELS = ["gemini-nano-banana-2.1", "gemini-3.1-flash-lite-image"]
OUT_PATH = Path(r"c:\projects\ForsakenLords\store_kit\itch\key_art_v39_16x9.jpg")

PROMPT = (
    "Epic wide-angle 16:9 dark-fantasy meets alien sci-fi real-time strategy game key art illustration, "
    "rich painterly Warcraft III meets StarCraft concept-art style, cinematic volumetric lighting, crisp brushwork. "
    "Composition deliberately leaves the LEFT THIRD darker, calmer, and atmospheric with deep indigo-slate twilight mist, "
    "distant shadowed mountains, and a subtle misty fortress silhouette so left-aligned menu text would read effortlessly. "
    "The CENTER AND RIGHT TWO-THIRDS erupt with dramatic epic battle spectacle: on the left-center hillside stands a gleaming "
    "white-and-slate medieval Iron Crown Grand Citadel with golden spires and royal blue banners, with charging armored Sunlance Knights "
    "on warsteeds and an Ironbolt Ballista firing a flaming bolt across a sparkling river valley; soaring overhead at center-right, "
    "a colossal crimson Emberwyrm Dragon spreads vast backlit wings and breathes a roaring torrent of golden dragonfire down upon "
    "the far bank where a towering obsidian-violet alien Xeno Overhive surges upward with pulsing neon emerald green bio-veins, "
    "a gigantic armored Hive Leviathan behemoth with scythe tusks, and swooping violet alien Mutalisks circling beneath dramatic "
    "golden-and-violet storm clouds torn by a falling glowing violet bio-meteor. "
    "Rich warm gold versus electric emerald and obsidian-violet color harmony. "
    "STRICTLY NO TEXT, NO LETTERS, NO LOGOS, NO UI, NO BORDERS, NO WATERMARKS, NO SIGNATURES."
)


def extract_image(resp_obj: dict):
    steps = resp_obj.get("steps") or []
    for step in reversed(steps):
        for part in reversed(step.get("content") or []):
            if part.get("type") == "image" and part.get("data"):
                mime = part.get("mime_type", "image/jpeg")
                return base64.b64decode(part["data"]), mime
    outputs = resp_obj.get("outputs") or []
    for part in reversed(outputs):
        if part.get("type") == "image" and part.get("data"):
            mime = part.get("mime_type", "image/jpeg")
            return base64.b64decode(part["data"]), mime
    raise RuntimeError(f"No image data found in response keys={list(resp_obj.keys())}")


def main() -> int:
    api_key = os.environ.get("GEMINI_API_KEY", "").strip()
    if not api_key:
        print("ERROR: GEMINI_API_KEY not set in environment", file=sys.stderr)
        return 1

    OUT_PATH.parent.mkdir(parents=True, exist_ok=True)
    last_err = None
    for model in MODELS:
        payload = {
            "model": model,
            "input": [{"type": "user_input", "content": [{"type": "text", "text": PROMPT}]}],
            "response_format": {"type": "image", "aspect_ratio": "16:9", "image_size": "2K"},
            "store": False,
        }
        body = json.dumps(payload).encode("utf-8")
        headers = {
            "x-goog-api-key": api_key,
            "Content-Type": "application/json",
            "Api-Revision": "2026-05-20",
        }
        for attempt in range(1, 3):
            req = urllib.request.Request(API_URL, data=body, headers=headers, method="POST")
            try:
                print(f"[gen] key_art_v39_16x9 via {model} (attempt {attempt})...", flush=True)
                with urllib.request.urlopen(req, timeout=240) as resp:
                    obj = json.loads(resp.read().decode("utf-8"))
                img_bytes, mime = extract_image(obj)
                OUT_PATH.write_bytes(img_bytes)
                print(f"  OK {OUT_PATH} ({len(img_bytes)} B, {mime}, model={model})", flush=True)
                return 0
            except urllib.error.HTTPError as err:
                err_body = err.read().decode("utf-8", errors="replace")[:500]
                last_err = f"{model} HTTP {err.code}: {err_body}"
                print(f"  WARN {last_err}", flush=True)
                if err.code in (500, 502, 503, 504, 429) and attempt < 2:
                    time.sleep(3.0)
                    continue
                break
            except Exception as err:
                last_err = f"{model}: {err}"
                print(f"  WARN {last_err}", flush=True)
                if attempt < 2:
                    time.sleep(3.0)
                    continue
                break

    print(f"ERROR: Failed to generate key art: {last_err}", file=sys.stderr)
    return 1


if __name__ == "__main__":
    raise SystemExit(main())
