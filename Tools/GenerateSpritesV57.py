#!/usr/bin/env python3
"""
Generate Sprint 17 (v0.57.0) 11 back-3/4 directional unit sprites (facing north/away)
via Paid-Tier Gemini Interactions API (gemini-nano-banana-2.1, fallback gemini-3.1-flash-lite-image).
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
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v57_raw")
SPRITES_ROOT = Path(r"c:\projects\ForsakenLords\Assets\Sprites")

BACK_STYLE = (
    "BACK 3/4 VIEW seen from behind facing away toward the upper-right, showing back of armor/cloak/wings/tail, "
    "crisp painterly cel-shaded dark fantasy RTS art style, "
    "centered with full silhouette visible and generous padding, "
    "isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no ground shadow, no text, no UI, no frame, zero pink or magenta colors anywhere on the subject itself."
)

JOBS = [
    ("units/unit_sunlance_back.png", 256,
     "Dark fantasy RTS isometric mounted Sunlance knight cavalryman on armored brown warhorse in royal blue-and-gold plate armor with flowing blue cape and lance tilted forward, " + BACK_STYLE),
    ("units/unit_windstrider_back.png", 256,
     "Dark fantasy RTS isometric mounted Windstrider horse archer on bay warhorse wearing blue-and-gold cloak with quiver of fletched arrows on back and recurve bow raised ahead, " + BACK_STYLE),
    ("units/unit_dawnstrider_back.png", 256,
     "Dark fantasy RTS isometric mounted Dawnstrider paladin on armored white warhorse with radiant gold-trimmed white cloak and glowing sun-mace raised forward, " + BACK_STYLE),
    ("units/unit_ironbreaker_back.png", 256,
     "Dark fantasy RTS isometric heavy Ironbreaker berserker warrior in broad riveted steel pauldrons with twin battleaxes strapped/wielded and ragged crimson-brown fur mantle, " + BACK_STYLE),
    ("units/unit_arbalest_back.png", 256,
     "Dark fantasy RTS isometric armored Arbalest crossbowman with blue-and-gold hooded tabard, steel bolt quiver across his shoulders and heavy iron crossbow aimed ahead, " + BACK_STYLE),
    ("units/unit_pyromancer_back.png", 256,
     "Dark fantasy RTS isometric hooded Pyromancer warlock in dark charcoal-and-ember-gold robes with glowing orange fire staff raised ahead and scorched hem swaying, " + BACK_STYLE),
    ("units/hero_dreadlord_back.png", 256,
     "Dark fantasy RTS isometric hero boss Dreadlord Kael in spiked blackened iron plate armor with tattered dark crimson cloak and ember-glowing runic greatsword angled forward, " + BACK_STYLE),
    ("units/unit_dragon_back.png", 256,
     "Dark fantasy RTS isometric flying Emberwyrm crimson-and-obsidian dragon mid-flight seen from behind showing massive outstretched veined wings, spiked spine ridge and trailing forked tail, " + BACK_STYLE),
    ("units/unit_griffin_back.png", 256,
     "Dark fantasy RTS isometric flying Skyclaw Griffin rider seen from behind showing feathered brown-and-gold eagle wings spread wide, armored blue-and-gold knight rider and lion tail trailing, " + BACK_STYLE),
    ("units/unit_xeno_mutalisk_back.png", 256,
     "Sci-fi dark fantasy RTS isometric flying dark-violet alien Vesperwing creature seen from behind showing serrated obsidian wing membranes, emerald dorsal bio-vents and curling whip tail, " + BACK_STYLE),
    ("units/unit_xeno_spore_lurker_back.png", 256,
     "Sci-fi dark fantasy RTS isometric heavy dark-purple alien Spore Lurker siege beast seen from behind showing thick layered spiked chitin plates, glowing green spore vents and clawed rear legs, " + BACK_STYLE),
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
    print("ALL 11 V57 ASSETS DONE.", flush=True)


if __name__ == "__main__":
    main()
