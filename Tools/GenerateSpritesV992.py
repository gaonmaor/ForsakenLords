#!/usr/bin/env python3
"""
Generate Sprint 62 (v0.99.2) 8 hand-painted north-facing (rear 3/4) action/cast sprites
via Gemini Interactions API (gemini-nano-banana-2.1, fallback gemini-3.1-flash-lite-image).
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
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v992_raw")
OUT_DIR = Path(r"c:\projects\ForsakenLords\Assets\Sprites\units")

CROWN_BACK = (
    "Isometric rear 3/4 back view looking away toward top-right, dark fantasy medieval RTS unit sprite, "
    "crisp painterly cel-shaded art style matching steel-and-royal-blue medieval kingdom sprites, "
    "centered with generous padding, isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no ground shadow, no text, no UI, zero pink or magenta hues anywhere on the unit."
)

XENO_BACK = (
    "Isometric rear 3/4 back view looking away toward top-right, dark sci-fi fantasy alien hive RTS unit sprite, "
    "crisp painterly cel-shaded art style with glossy obsidian-indigo chitin carapace and bioluminescent emerald/lime highlights, "
    "centered with generous padding, isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no ground shadow, no text, no UI, zero pink or magenta hues anywhere on the unit."
)

JOBS = [
    ("unit_berserker_attack_back.png", 192,
     "Rear 3/4 view of a muscular medieval Ironbreaker berserker warrior in fur-trimmed steel shoulder pads and royal blue kilt "
     "lunging away northward swinging twin heavy battleaxes upward with sharp metallic slash arcs, " + CROWN_BACK),
    ("unit_crossbowman_attack_back.png", 192,
     "Rear 3/4 view of a medieval armored Arbalest crossbowman in steel kettle helm and royal blue surcoat "
     "bracing northward firing a heavy steel bolt from a wooden crossbow with a crisp flash spark, " + CROWN_BACK),
    ("unit_warlock_cast_back.png", 192,
     "Rear 3/4 view of a medieval Pyromancer battle-mage in ornate crimson-and-gold trimmed dark sapphire robes "
     "facing away northward thrusting a flame-crowned staff upward unleashing bright golden-orange fire embers, " + CROWN_BACK),
    ("unit_acolyte_cast_back.png", 192,
     "Rear 3/4 view of a medieval Sunpriest healer cleric in white-and-royal-blue vestments with golden sun mantle "
     "facing away northward lifting a radiant gold staff surrounded by soft golden-cyan healing light rings, " + CROWN_BACK),
    ("unit_griffin_attack_back.png", 192,
     "Rear 3/4 view of a flying medieval Skyclaw Griffin rider with huge golden-brown feathered wings spread upward "
     "facing away northward as the royal-blue armored rider raises a crackling cyan-white lightning spear, " + CROWN_BACK),
    ("unit_xeno_mutalisk_attack_back.png", 192,
     "Rear 3/4 view of a sleek winged alien Vesperwing flyer with jagged obsidian-indigo bat-like chitin wings "
     "gliding away northward spitting a glowing emerald-lime bio-glaive projectile ahead, " + XENO_BACK),
    ("unit_xeno_cerebrate_cast_back.png", 192,
     "Rear 3/4 view of a hovering alien Synapse Lord mystic with glowing translucent teal-violet neural cortex dome "
     "rimmed by curved obsidian chitin spines flaring intense emerald-cyan psychic wave rings outward, " + XENO_BACK),
    ("unit_xeno_spore_lurker_attack_back.png", 192,
     "Rear 3/4 view of a spiked armored alien Spore Lurker ambush beast facing away northward launching a sharp "
     "arc of glowing toxic-green acid spines upward from its arched dorsal ridge, " + XENO_BACK),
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
        x0, y0 = max(0, bbox[0] - pad), max(0, bbox[1] - pad)
        x1, y1 = min(w, bbox[2] + pad), min(h, bbox[3] + pad)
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
            headers={"Content-Type": "application/json", "x-goog-api-key": api_key},
            method="POST",
        )
        for attempt in range(2):
            try:
                with urllib.request.urlopen(req, timeout=120) as resp:
                    obj = json.loads(resp.read().decode("utf-8"))
                data, _ = extract_image(obj)
                raw_file.write_bytes(data)
                print(f"  [GEN] {stem} via {model} ({len(data)//1024} KB)")
                return data
            except urllib.error.HTTPError as e:
                body = e.read().decode("utf-8", errors="replace")[:260]
                last_err = f"{model} HTTP {e.code}: {body}"
                if e.code == 429:
                    time.sleep(8)
                else:
                    break
            except Exception as e:
                last_err = f"{model}: {e}"
                time.sleep(3)
    raise RuntimeError(f"All models failed for {stem}: {last_err}")


def main() -> int:
    api_key = os.environ.get("GEMINI_API_KEY", "").strip()
    if not api_key:
        print("ERROR: GEMINI_API_KEY missing in env.", file=sys.stderr)
        return 1
    RAW_DIR.mkdir(parents=True, exist_ok=True)
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    ok = 0
    for fname, size, prompt in JOBS:
        stem = Path(fname).stem
        out = OUT_DIR / fname
        if out.exists() and "--force" not in sys.argv:
            print(f"[SKIP] {fname}")
            ok += 1
            continue
        data = generate_raw(api_key, stem, prompt)
        img = Image.open(io.BytesIO(data))
        img = chroma_key_magenta(img).resize((size, size), Image.Resampling.LANCZOS)
        img.save(out, "PNG")
        print(f"  [SAVED] {fname} ({size}x{size})")
        ok += 1
    print(f"DONE: {ok}/{len(JOBS)} v0.99.2 north-facing sprites ready.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
