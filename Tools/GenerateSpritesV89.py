#!/usr/bin/env python3
"""
Generate Sprint 49 (v0.89.0) 8 north-facing (rear 3/4) action/attack sprites via Gemini Interactions API
(gemini-nano-banana-2.1, fallback gemini-3.1-flash-lite-image):
Fixes Audit #5 finding that northward-fighting armies stayed in idle back frames.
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
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v89_raw")
SPRITES_ROOT = Path(r"c:\projects\ForsakenLords\Assets\Sprites")

BACK_STYLE = (
    "Isometric rear 3/4 back view looking away toward top-right mid-action combat strike, "
    "dark fantasy RTS character sprite, crisp painterly cel-shaded art style matching medieval fantasy game sprites, "
    "centered with generous padding, isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no ground shadow, no text, no UI, zero pink or magenta hues anywhere on the unit."
)

XENO_BACK_STYLE = (
    "Isometric rear 3/4 back view looking away toward top-right mid-attack fierce lunge, "
    "dark sci-fi alien xeno creature RTS unit sprite, glossy obsidian-indigo chitin with faint acid-emerald bioluminescent accents, "
    "crisp painterly cel-shaded art style, centered with generous padding, isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no ground shadow, no text, no UI, zero pink or magenta hues anywhere on the creature."
)

JOBS = [
    ("units/unit_footman_attack_back.png", 192,
     "Medieval Iron Crown shieldguard footman in royal blue tabard and steel plate swinging a gleaming broadsword upward in a dynamic slashing arc northward with kite shield raised, " + BACK_STYLE),
    ("units/unit_archer_attack_back.png", 192,
     "Medieval Iron Crown longbowman archer in royal blue hood and leather armor drawing a tall oak longbow northward at full draw aiming an arrow diagonally up-right, " + BACK_STYLE),
    ("units/unit_sunlance_attack_back.png", 192,
     "Armored medieval Iron Crown mounted knight rider on royal blue caparisoned warhorse couching a long gilded steel lance forward northward in a galloping charge, " + BACK_STYLE),
    ("units/unit_champion_attack_back.png", 208,
     "Heroic ornate gilded-steel and royal blue paladin-archon champion unleashing an overhead two-handed runeblade cleave northward with glowing cyan-gold magic arc trail, " + BACK_STYLE),
    ("units/unit_xeno_scytheling_attack_back.png", 192,
     "Fast four-legged alien xeno scytheling raptor lunging forward northward with long curved obsidian blade-claws extended wide in mid-slash, " + XENO_BACK_STYLE),
    ("units/unit_xeno_spitter_attack_back.png", 192,
     "Alien xeno acid spitter creature rearing up from behind firing a bright acid-emerald corrosive glob jet forward northward, " + XENO_BACK_STYLE),
    ("units/unit_xeno_ravager_attack_back.png", 224,
     "Colossal heavily armored alien xeno ravager behemoth rearing and smashing huge serrated bone-scythe forelimbs forward northward, " + XENO_BACK_STYLE),
    ("units/unit_dragon_breath_back.png", 256,
     "Majestic flying dark-fantasy Emberwyrm dragon seen from rear 3/4 view with huge swept leather wings beating down, neck craned forward spewing a fierce roaring plume of orange-gold flame northward, " + BACK_STYLE),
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
    ok = 0
    for rel, size, prompt in JOBS:
        stem = Path(rel).stem
        out = SPRITES_ROOT / rel
        if out.exists() and "--force" not in sys.argv:
            print(f"[SKIP] {rel}")
            ok += 1
            continue
        data = generate_raw(api_key, stem, prompt)
        img = Image.open(io.BytesIO(data))
        img = chroma_key_magenta(img).resize((size, size), Image.Resampling.LANCZOS)
        out.parent.mkdir(parents=True, exist_ok=True)
        img.save(out, "PNG")
        print(f"  [SAVED] {rel} ({size}x{size})")
        ok += 1
    print(f"DONE: {ok}/{len(JOBS)} sprites ready.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
