#!/usr/bin/env python3
"""
Generate the 4 v0.37.0 Xeno sprites via Paid-Tier Gemini Interactions API
(gemini-nano-banana-2.1, fallback gemini-3.1-flash-lite-image on 503).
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
OUT_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v37_raw")

PROMPTS = [
    (
        "xeno_brood_queen_raw.png",
        "Dark fantasy sci-fi RTS isometric top-down 3/4 view game unit sprite of a towering alien Brood Queen matriarch creature, "
        "obsidian-violet segmented chitin carapace with glowing toxic neon emerald green crest spines and a translucent pulsing emerald egg-sac abdomen, "
        "four sharp curved arachnid-like legs poised on the ground, menacing mandibles, crisp painterly cel-shaded Warcraft III / StarCraft RTS art style, "
        "centered with full body visible and generous padding, isolated on a completely flat solid pure neon magenta background (#FF00FF), "
        "no shadow on ground, no text, no UI, no frame, zero pink or magenta colors anywhere on the creature itself."
    ),
    (
        "xeno_leviathan_raw.png",
        "Dark fantasy sci-fi RTS isometric top-down 3/4 view game unit sprite of a colossal alien Hive Leviathan Ultralisk-like siege behemoth, "
        "massive armored crimson-brown and dark obsidian-purple layered chitin carapace with glowing lime-green bio-fissures between armor plates, "
        "two gigantic curved acid-yellow bone scythe tusks extending forward from its head, heavy crushing armored legs, crisp painterly Warcraft III / StarCraft RTS art style, "
        "centered with full body visible and generous padding, isolated on a completely flat solid pure neon magenta background (#FF00FF), "
        "no shadow on ground, no text, no UI, no frame, zero pink or magenta colors anywhere on the creature itself."
    ),
    (
        "xeno_spore_cannon_raw.png",
        "Dark fantasy sci-fi RTS isometric top-down 3/4 view game building sprite of an alien living Spore Cannon anti-air defense turret, "
        "gnarled dark-violet and obsidian-purple root mound base, jagged bone-white and slate chitin petals curving upward cradling a large glowing pulsing neon emerald green acid plasma sac pointed toward the sky, "
        "crisp painterly Warcraft III / StarCraft RTS art style, centered with generous padding, isolated on a completely flat solid pure neon magenta background (#FF00FF), "
        "no shadow on ground, no text, no UI, no frame, zero pink or magenta colors anywhere on the building itself."
    ),
    (
        "xeno_abyssal_den_raw.png",
        "Dark fantasy sci-fi RTS isometric top-down 3/4 view game building sprite of an alien living Abyssal Den monster cavern lair, "
        "wide ribbed obsidian-purple and dark charcoal chitin dome rising from organic root tendrils, a gaping dark maw entrance lined with jagged ivory tusks, "
        "glowing lime-green and molten amber bio-fissures venting warm light from deep inside the lair, crisp painterly Warcraft III / StarCraft RTS art style, "
        "centered with generous padding, isolated on a completely flat solid pure neon magenta background (#FF00FF), "
        "no shadow on ground, no text, no UI, no frame, zero pink or magenta colors anywhere on the building itself."
    ),
]


def extract_image(resp_obj: dict):
    steps = resp_obj.get("steps") or []
    for step in reversed(steps):
        for part in reversed(step.get("content") or []):
            if part.get("type") == "image" and part.get("data"):
                mime = part.get("mime_type", "image/png")
                return base64.b64decode(part["data"]), mime
    outputs = resp_obj.get("outputs") or []
    for part in reversed(outputs):
        if part.get("type") == "image" and part.get("data"):
            mime = part.get("mime_type", "image/png")
            return base64.b64decode(part["data"]), mime
    raise RuntimeError(f"No image data found in response keys={list(resp_obj.keys())}")


def generate_one(api_key: str, filename: str, prompt: str) -> Path:
    out_path = OUT_DIR / filename
    last_err = None
    for model in MODELS:
        payload = {
            "model": model,
            "input": [{"type": "user_input", "content": [{"type": "text", "text": prompt}]}],
            "response_format": {"type": "image", "aspect_ratio": "1:1", "image_size": "1K"},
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
                print(f"[gen] {filename} via {model} (attempt {attempt})...", flush=True)
                with urllib.request.urlopen(req, timeout=180) as resp:
                    obj = json.loads(resp.read().decode("utf-8"))
                img_bytes, mime = extract_image(obj)
                ext = ".jpg" if "jpeg" in mime or "jpg" in mime else ".png"
                target = out_path if ext == ".png" else out_path.with_suffix(ext)
                target.write_bytes(img_bytes)
                print(f"  OK {target.name} ({len(img_bytes)} B, {mime}, model={model})", flush=True)
                return target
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
    raise RuntimeError(f"Failed to generate {filename}: {last_err}")


def main() -> int:
    api_key = os.environ.get("GEMINI_API_KEY", "").strip()
    if not api_key:
        print("ERROR: GEMINI_API_KEY missing in environment.", file=sys.stderr)
        return 2
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    for fname, prompt in PROMPTS:
        generate_one(api_key, fname, prompt)
    print(f"All {len(PROMPTS)} v0.37.0 sprites saved to {OUT_DIR}", flush=True)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
