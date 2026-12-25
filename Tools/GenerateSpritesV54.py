#!/usr/bin/env python3
"""
Generate Sprint 14 (v0.54.0) assets via Paid-Tier Gemini Interactions API
(gemini-nano-banana-2.1, fallback gemini-3.1-flash-lite-image):
- 4 Obsidian Caldera volcanic props (obsidian spire, lava vent, ash tree, bone pile)
- 3 bespoke Neutral Shrine / Merchant camp sprites (Healing Fountain, Shrine of Fury, Merchant Camp)
- 7 priority unit attack/back poses (Griffin, Dawnstrider, Dreadlord, Mutalisk, Cerebrate, Brood Queen, Leviathan)
Reads GEMINI_API_KEY strictly from env — never prints it.
"""
import base64
import io
import json
import os
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

from PIL import Image

API_URL = "https://generativelanguage.googleapis.com/v1beta/interactions"
MODELS = ["gemini-nano-banana-2.1", "gemini-3.1-flash-lite-image"]
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v54_raw")
SPRITES_ROOT = Path(r"c:\projects\ForsakenLords\Assets\Sprites")

CUTOUT_STYLE = (
    "crisp painterly cel-shaded dark fantasy RTS art style, "
    "centered with full silhouette visible and generous padding, "
    "isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no ground shadow, no text, no UI, no frame, zero pink or magenta colors anywhere on the subject itself."
)

JOBS = [
    ("props/prop_obsidian_spire.png", 192,
     "Dark fantasy RTS isometric top-down 3/4 view environment prop of a jagged black volcanic obsidian crystal spire rock formation with faint glowing molten orange fissures along its base, " + CUTOUT_STYLE),
    ("props/prop_lava_vent.png", 192,
     "Dark fantasy RTS isometric top-down 3/4 view environment prop of a cracked basalt volcanic fumarole lava vent bubbling with bright amber-orange magma inside dark scorched rim stones, " + CUTOUT_STYLE),
    ("props/prop_ash_tree.png", 192,
     "Dark fantasy RTS isometric top-down 3/4 view environment prop of a gnarled charred leafless volcanic ash tree with twisted dark charcoal bark and subtle glowing ember sparks caught in dead branches, " + CUTOUT_STYLE),
    ("props/prop_bone_pile.png", 160,
     "Dark fantasy RTS isometric top-down 3/4 view environment prop of a bleached ancient dragon ribcage and weathered battle skulls scattered beside a rusted iron sword hilt on dark ash, " + CUTOUT_STYLE),
    ("props/prop_shrine_fountain.png", 256,
     "Dark fantasy RTS isometric top-down 3/4 view world landmark of an ancient ornate white marble Healing Fountain shrine overflowing with shimmering luminous cyan-blue sacred water inside mossy golden rim carvings, " + CUTOUT_STYLE),
    ("props/prop_shrine_fury.png", 256,
     "Dark fantasy RTS isometric top-down 3/4 view world landmark of a menacing dark basalt Shrine of Fury war altar with crossed iron blades and blazing amber-crimson sacred braziers flickering atop carved stone steps, " + CUTOUT_STYLE),
    ("props/prop_merchant_camp.png", 256,
     "Dark fantasy RTS isometric top-down 3/4 view world landmark of a cozy medieval Wayfarer Merchant trading tent with striped royal blue-and-gold canvas canopy, wooden supply crates, glowing amber lantern, barrels and rolled silk carpets, " + CUTOUT_STYLE),
    ("units/unit_griffin_attack.png", 256,
     "Dark fantasy RTS isometric top-down 3/4 view flying unit sprite of an armored Skyclaw Griffin rider diving aggressively forward with golden eagle talons slashed wide and crackling cyan lightning arcing from the rider's lance, " + CUTOUT_STYLE),
    ("units/unit_dawnstrider_attack.png", 256,
     "Dark fantasy RTS isometric top-down 3/4 view cavalry sprite of a radiant Dawnstrider mounted paladin rearing atop an armored white warhorse sweeping a blazing golden sun-mace forward with warm divine light arcs, " + CUTOUT_STYLE),
    ("units/hero_dreadlord_attack.png", 256,
     "Dark fantasy RTS isometric top-down 3/4 view hero boss sprite of Dreadlord Kael in blackened spiked iron plate armor swinging a colossal crimson-ember runic greatsword in a ferocious wide cleave, " + CUTOUT_STYLE),
    ("units/unit_xeno_mutalisk_attack.png", 256,
     "Sci-fi dark fantasy RTS isometric top-down 3/4 view flying alien creature sprite of a sleek dark-violet winged Mutalisk banking sharply mid-air spitting a bright glowing neon-green bouncing bio-glaive spine projectile, " + CUTOUT_STYLE),
    ("units/unit_xeno_cerebrate_back.png", 256,
     "Sci-fi dark fantasy RTS isometric top-down 3/4 view BACK view (facing away north-east) of a floating dark-purple and obsidian alien Cerebrate hive commander showing pulsing emerald bio-veins and serrated carapace spines along its rear crest, " + CUTOUT_STYLE),
    ("units/unit_xeno_brood_queen_back.png", 256,
     "Sci-fi dark fantasy RTS isometric top-down 3/4 view BACK view (facing away north-east) of a towering regal obsidian-and-violet alien Brood Queen showing splayed dorsal talon-fins and glowing lime-green egg sacs pulsing along her rear carapace, " + CUTOUT_STYLE),
    ("units/unit_xeno_leviathan_back.png", 256,
     "Sci-fi dark fantasy RTS isometric top-down 3/4 view BACK view (facing away north-east) of a colossal armored obsidian-violet Hive Leviathan juggernaut showing massive spiked carapace plates, muscular segmented tail, and faint emerald vents, " + CUTOUT_STYLE),
]


def extract_image(resp_obj: dict):
    for step in reversed(resp_obj.get("steps") or []):
        for part in reversed(step.get("content") or []):
            if part.get("type") == "image" and part.get("data"):
                return base64.b64decode(part["data"]), part.get("mime_type", "image/png")
    for part in reversed(resp_obj.get("outputs") or []):
        if part.get("type") == "image" and part.get("data"):
            return base64.b64decode(part["data"]), part.get("mime_type", "image/png")
    raise RuntimeError(f"No image data found in response keys={list(resp_obj.keys())}")


def chroma_key_magenta(img: Image.Image) -> Image.Image:
    rgba = img.convert("RGBA")
    px = rgba.load()
    w, h = rgba.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            mag = min(r, b) - g
            if mag > 95 and g < 120:
                px[x, y] = (0, 0, 0, 0)
            elif mag > 45 and g < 150:
                alpha = int(max(0, min(255, (1.0 - (mag - 45) / 50.0) * 255)))
                px[x, y] = (min(r, g + 35), g, min(b, g + 35), alpha)
    bbox = rgba.getbbox()
    if bbox:
        pad = 6
        x0 = max(0, bbox[0] - pad)
        y0 = max(0, bbox[1] - pad)
        x1 = min(w, bbox[2] + pad)
        y1 = min(h, bbox[3] + pad)
        rgba = rgba.crop((x0, y0, x1, y1))
    side = max(rgba.size)
    sq = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    sq.paste(rgba, ((side - rgba.width) // 2, (side - rgba.height) // 2))
    return sq


def generate_raw(api_key: str, stem: str, prompt: str) -> bytes:
    raw_file = RAW_DIR / f"{stem}.bin"
    if raw_file.exists():
        return raw_file.read_bytes()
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
                img_bytes, _ = extract_image(obj)
                raw_file.write_bytes(img_bytes)
                print(f"  OK {stem} ({len(img_bytes)} B) via {model}", flush=True)
                return img_bytes
            except urllib.error.HTTPError as e:
                body = e.read().decode("utf-8", errors="ignore")[:200]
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
    raise RuntimeError(f"Failed {stem}: {last_err}")


def main():
    api_key = os.environ.get("GEMINI_API_KEY", "").strip()
    if not api_key:
        print("GEMINI_API_KEY not set.", file=sys.stderr)
        sys.exit(2)
    RAW_DIR.mkdir(parents=True, exist_ok=True)
    for rel, size, prompt in JOBS:
        out_path = SPRITES_ROOT / rel
        out_path.parent.mkdir(parents=True, exist_ok=True)
        if out_path.exists():
            print(f"  SKIP {rel} (exists)", flush=True)
            continue
        stem = rel.replace("/", "_").replace(".png", "")
        raw = generate_raw(api_key, stem, prompt)
        im = Image.open(io.BytesIO(raw))
        cut = chroma_key_magenta(im).resize((size, size), Image.Resampling.LANCZOS)
        cut.save(out_path, "PNG")
        print(f"  SAVED {rel} ({size}x{size})", flush=True)
        time.sleep(0.5)
    print("ALL 14 V54 ASSETS DONE.", flush=True)


if __name__ == "__main__":
    main()
