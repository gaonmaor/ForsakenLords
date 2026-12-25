#!/usr/bin/env python3
"""
Generate Sprint 59 (v0.98.0) 8 hand-painted north-facing (rear 3/4) action & carry sprites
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
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v98_raw")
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
    ("unit_dawnstrider_attack_back.png", 192,
     "Rear 3/4 view of a mounted armored medieval knight-healer riding a white-armored warhorse facing away northward, "
     "sweeping a glowing golden warhammer forward with a pale gold arc flash, royal blue barding and cape billowing, " + CROWN_BACK),
    ("unit_windstrider_attack_back.png", 192,
     "Rear 3/4 view of a mounted medieval horse archer riding a swift brown steed facing away northward, "
     "twisting in the saddle drawing a recurve bow full back firing a gleaming arrow upward toward top-right, royal blue cloak, " + CROWN_BACK),
    ("unit_warden_attack_back.png", 192,
     "Rear 3/4 view of an agile medieval ranger-skirmisher in royal blue hood and steel breastplate lunging away northward, "
     "mid-swing slashing a twin curved blade with a crisp steel glint while carrying a bow across back, " + CROWN_BACK),
    ("unit_templar_attack_back.png", 192,
     "Rear 3/4 view of a heavily armored medieval Dawnblade knight-templar in gilded steel plate and royal blue cape "
     "facing away northward, raising and slamming a radiant gold-runed greatsword overhead with golden light rays, " + CROWN_BACK),
    ("unit_spellbow_attack_back.png", 192,
     "Rear 3/4 view of an arcane medieval elf-like spellbow archer in royal blue and gold hooded mantle facing away northward, "
     "releasing a glowing cyan-white enchanted arcane arrow from an ornate silver bow, " + CROWN_BACK),
    ("unit_xeno_leviathan_attack_back.png", 192,
     "Rear 3/4 view of a colossal four-legged alien siege behemoth carapace facing away northward, "
     "massive dorsal mortar sacs erupting with a bright acid-emerald bio-plasma blast shooting toward top-right, " + XENO_BACK),
    ("unit_xeno_brood_queen_cast_back.png", 192,
     "Rear 3/4 view of a towering regal alien hive queen with spiked obsidian-indigo crown crest facing away northward, "
     "rearing up with glowing green-cyan bioluminescent energy tendrils flaring outward while casting a brood spell, " + XENO_BACK),
    ("unit_xeno_drone_carry_back.png", 192,
     "Rear 3/4 view of a four-legged alien xeno worker drone crawling away northward, carrying a glowing amber-gold mineral ore "
     "crystal chunk clamped tightly in its front mandibles, obsidian-indigo insectoid shell with faint emerald stripes, " + XENO_BACK),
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
    print(f"DONE: {ok}/{len(JOBS)} v0.98.0 north-facing sprites ready.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
