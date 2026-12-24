#!/usr/bin/env python3
"""
Generate 8 bespoke v0.49.0 Neutral Boss action/windup/breath/phase pose sprites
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
OUT_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v49_raw")

BASE_STYLE = (
    "crisp painterly cel-shaded dark fantasy RTS art style, "
    "centered with full silhouette visible and generous padding, "
    "isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no ground shadow, no text, no UI, no frame, zero pink or magenta colors anywhere on the subject itself."
)

PROMPTS = [
    ("unit_neutral_forest_golem_attack_raw",
     "Dark fantasy RTS isometric top-down 3/4 view boss sprite of an ancient mossy stone Forest Golem guardian slamming BOTH massive boulder fists violently downward in a ground-shattering quake slam attack, "
     "glowing bright amber shockwave runes flaring along its forearms and chest, mossy oak roots whipping outward, " + BASE_STYLE),
    ("unit_neutral_forest_golem_windup_raw",
     "Dark fantasy RTS isometric top-down 3/4 view boss sprite of an ancient mossy stone Forest Golem guardian rearing back and lifting BOTH massive mossy boulder fists high overhead charging up a slam attack, "
     "glowing warm amber runes intensifying across its granite shoulders and eyes, " + BASE_STYLE),
    ("unit_neutral_ember_drake_breath_raw",
     "Dark fantasy RTS isometric top-down 3/4 view flying dragon boss sprite of a fierce crimson-and-obsidian Ember Drake wyvern with wings flared wide, jaws stretched open unleashing a fierce roaring torrent of molten orange-gold magma fire breath forward, "
     "glowing lava veins along leathery membranes, " + BASE_STYLE),
    ("unit_neutral_ember_drake_down_raw",
     "Dark fantasy RTS isometric top-down 3/4 view flying dragon boss sprite of a fierce crimson-and-obsidian Ember Drake wyvern mid-flight on a powerful deep wing downstroke beat, "
     "arched horns, glowing molten orange wing veins, coiled spiked tail tucked beneath, " + BASE_STYLE),
    ("unit_neutral_void_stalker_attack_raw",
     "Sci-fi dark fantasy RTS isometric top-down 3/4 view boss sprite of a predatory four-legged obsidian-and-indigo Void Stalker rift beast lunging forward furiously slashing wide with blazing icy-cyan energy claws, "
     "bright cyan motion slash arcs, multiple glowing eyes, pulsing emerald dorsal spines, " + BASE_STYLE),
    ("unit_neutral_void_stalker_phase_raw",
     "Sci-fi dark fantasy RTS isometric top-down 3/4 view boss sprite of a predatory four-legged obsidian-and-indigo Void Stalker rift beast crouched low coiling for a phase teleport blink, "
     "shimmering bright cyan-and-teal rift energy tendrils crackling around its chitin limbs and dorsal spines, " + BASE_STYLE),
    ("unit_neutral_bone_colossus_attack_raw",
     "Dark fantasy RTS isometric top-down 3/4 view boss sprite of a towering ancient Bone Colossus skeletal juggernaut swinging its colossal rusted iron war-cleaver horizontally in a devastating soul-cleave sweep, "
     "eerie glowing sea-green necrotic flame trailing from the blade and flaring inside its ribcage, " + BASE_STYLE),
    ("unit_neutral_bone_colossus_windup_raw",
     "Dark fantasy RTS isometric top-down 3/4 view boss sprite of a towering ancient Bone Colossus skeletal juggernaut raising its colossal rusted iron war-cleaver high overhead behind its spiked iron pauldrons, "
     "bright sea-green soul flames erupting from its empty eye sockets and heavy ribcage, " + BASE_STYLE),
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
        time.sleep(0.8)
    print("All 8 v0.49.0 boss pose sprites generated!", flush=True)


if __name__ == "__main__":
    main()
