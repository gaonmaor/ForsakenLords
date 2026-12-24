#!/usr/bin/env python3
"""
Generate 8 bespoke v0.44.0 sprites (4 Neutral Boss Monsters + 4 World Landmarks)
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
OUT_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v44_raw")

BASE_STYLE = (
    "crisp painterly cel-shaded dark fantasy RTS art style, "
    "centered with full silhouette visible and generous padding, "
    "isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no ground shadow, no text, no UI, no frame, zero pink or magenta colors anywhere on the subject itself."
)

PROMPTS = [
    ("unit_neutral_forest_golem_raw",
     "Dark fantasy RTS isometric top-down 3/4 view game boss monster sprite of an ancient mossy stone Forest Golem guardian, "
     "hulking boulder shoulders wrapped in gnarled oak roots and emerald moss, glowing warm amber carved rune lines across its chest and eyes, massive rocky fists, " + BASE_STYLE),
    ("unit_neutral_ember_drake_raw",
     "Dark fantasy RTS isometric top-down 3/4 view game boss monster sprite of a fierce wild crimson-and-obsidian Ember Drake wyvern mid-flight, "
     "leathery spread wings veined with glowing molten orange magma, horned volcanic snout exhaling glowing sparks, coiled spiked tail, " + BASE_STYLE),
    ("unit_neutral_void_stalker_raw",
     "Sci-fi dark fantasy RTS isometric top-down 3/4 view game boss monster sprite of a predatory four-legged Void Stalker rift beast, "
     "sleek obsidian-violet chitinous armor plates, glowing icy cyan claws and multiple predatory cyan eyes, jagged dorsal spines pulsing faintly emerald, " + BASE_STYLE),
    ("unit_neutral_bone_colossus_raw",
     "Dark fantasy RTS isometric top-down 3/4 view game boss monster sprite of a towering ancient Bone Colossus skeletal juggernaut, "
     "bleached heavy ribcage cradling eerie glowing sea-green soul flames, spiked iron pauldrons, wielding a colossal rusted war cleaver, " + BASE_STYLE),
    ("prop_landmark_watermill_raw",
     "Dark fantasy RTS isometric top-down 3/4 view game environmental landmark sprite of a charming medieval timber-and-stone riverside Watermill, "
     "weathered oak wooden waterwheel attached to the side, mossy slate shingled roof, warm glowing amber lantern window, wooden crate porch, " + BASE_STYLE),
    ("prop_landmark_ruined_castle_raw",
     "Dark fantasy RTS isometric top-down 3/4 view game environmental landmark sprite of a crumbling ancient stone castle archway ruin, "
     "broken gothic stone battlements draped in dark emerald ivy and moss, tattered royal blue and gold heraldic banner hanging from one cracked pillar, " + BASE_STYLE),
    ("prop_landmark_varion_statue_raw",
     "Dark fantasy RTS isometric top-down 3/4 view game environmental landmark sprite of a heroic weathered stone-and-bronze statue of an ancient crowned knight king, "
     "holding a broadsword upright upon a carved mossy granite pedestal with faint golden runes, " + BASE_STYLE),
    ("prop_landmark_crashed_pod_raw",
     "Sci-fi dark fantasy RTS isometric top-down 3/4 view game environmental landmark sprite of a crashed alien bio-meteor pod embedded in charred dark rock, "
     "ribbed dark obsidian-purple shell cracked open with glowing neon emerald green energy fissures and faint wispy green smoke, " + BASE_STYLE),
]


def extract_image(resp_obj: dict):
    steps = resp_obj.get("steps") or []
    for step in reversed(steps):
        for part in reversed(step.get("content") or []):
            if part.get("type") == "image" and part.get("data"):
                return base64.b64decode(part["data"]), part.get("mime_type", "image/png")
    outputs = resp_obj.get("outputs") or []
    for part in reversed(outputs):
        if part.get("type") == "image" and part.get("data"):
            return base64.b64decode(part["data"]), part.get("mime_type", "image/png")
    raise RuntimeError(f"No image data found in response keys={list(resp_obj.keys())}")


def generate_one(api_key: str, stem: str, prompt: str) -> Path:
    last_err = None
    for model in MODELS:
        payload = {
            "model": model,
            "input": prompt,
            "response_modalities": ["image"],
            "generation_config": {"image_config": {"aspect_ratio": "1:1"}},
        }
        req = urllib.request.Request(
            API_URL,
            data=json.dumps(payload).encode("utf-8"),
            headers={"x-goog-api-key": api_key, "Content-Type": "application/json"},
            method="POST",
        )
        for attempt in range(2):
            try:
                with urllib.request.urlopen(req, timeout=120) as resp:
                    obj = json.loads(resp.read().decode("utf-8"))
                img_bytes, mime = extract_image(obj)
                ext = ".jpg" if "jpeg" in mime else ".png"
                out_path = OUT_DIR / f"{stem}{ext}"
                out_path.write_bytes(img_bytes)
                print(f"  OK {stem}{ext} ({len(img_bytes)} B) via {model}", flush=True)
                return out_path
            except urllib.error.HTTPError as e:
                body = e.read().decode("utf-8", errors="ignore")[:220]
                last_err = f"{model} HTTP {e.code}: {body}"
                print(f"  RETRY {stem} ({last_err})", flush=True)
                if e.code in (429, 503):
                    time.sleep(5.0)
                    continue
                break
            except Exception as e:
                last_err = f"{model}: {e}"
                print(f"  RETRY {stem} ({last_err})", flush=True)
                time.sleep(3.0)
    raise RuntimeError(f"Failed to generate {stem}: {last_err}")


def main():
    api_key = os.environ.get("GEMINI_API_KEY", "").strip()
    if not api_key:
        print("GEMINI_API_KEY not set.", file=sys.stderr)
        sys.exit(2)
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    for stem, prompt in PROMPTS:
        existing = list(OUT_DIR.glob(f"{stem}.*"))
        if existing:
            print(f"  SKIP {existing[0].name} (exists)", flush=True)
            continue
        generate_one(api_key, stem, prompt)
        time.sleep(1.0)
    print("All 8 v0.44.0 sprites generated!", flush=True)


if __name__ == "__main__":
    main()
