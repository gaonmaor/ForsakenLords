#!/usr/bin/env python3
"""
Generate Sprint 69 (v0.99.9) 6 remaining hand-painted Tier-2 upgraded buildings
via Gemini Interactions API (gemini-nano-banana-2.1, fallback gemini-3.1-flash-lite-image).
Swapped in dynamically when a faction reaches Keep Tier >= 2.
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
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v999_raw")
OUT_DIR = Path(r"c:\projects\ForsakenLords\Assets\Sprites\buildings")

ISO_CROWN = (
    "Isometric top-down 3/4 view dark fantasy medieval RTS building sprite, crisp painterly cel-shaded art style, "
    "royal blue roofs and gilded steel trim, centered with generous padding, isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no ground shadow, no text, no UI, zero pink or magenta hues anywhere on the building."
)

ISO_XENO = (
    "Isometric top-down 3/4 view dark sci-fi fantasy alien hive RTS bio-structure sprite, crisp painterly cel-shaded art style, "
    "glossy obsidian-indigo chitin armor plated with glowing emerald-lime bioluminescent sacs and bone spires, "
    "centered with generous padding, isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no ground shadow, no text, no UI, zero pink or magenta hues anywhere on the building."
)

JOBS = [
    ("bld_hovel_t2.png", 256,
     "Fortified Tier-2 medieval townhouse manor dwelling with cut stone ground floor, timber-framed upper balcony, "
     "steep royal blue slate roof with gilded ridge finials, glowing warm lantern beside oak door and brick chimney, " + ISO_CROWN),
    ("bld_lumber_mill_t2.png", 256,
     "Grand Tier-2 medieval Royal Timber Mill with reinforced stone foundation, large wooden geared saw-wheel mounted on side, "
     "stacked neatly cut oak logs under covered royal blue tiled porch, gilded crane arm and warm glowing windows, " + ISO_CROWN),
    ("bld_arcane_sanctum_t2.png", 256,
     "Grand Tier-2 medieval Arcane Sanctum citadel spire with white marble arches, towering royal blue and gold celestial observatory dome, "
     "two floating glowing sapphire-cyan crystal obelisks hovering beside rune-etched buttresses, " + ISO_CROWN),
    ("bld_altar_t2.png", 256,
     "Radiant Tier-2 medieval High Altar of Lords sanctuary temple with gilded marble colonnade pillars, carved golden phoenix reliefs, "
     "grand central circular fire brazier blazing with royal blue-and-gold heroic flame light, " + ISO_CROWN),
    ("bld_xeno_brood_pit_t2.png", 256,
     "Evolved Tier-2 alien Greater Brood Pit incubator mound with armored obsidian-indigo chitin shell plates, towering jagged bone ridges, "
     "clusters of bright pulsing emerald-lime translucent hatch sacs glowing vividly inside, " + ISO_XENO),
    ("bld_xeno_abyssal_den_t2.png", 256,
     "Evolved Tier-2 alien Apex Abyssal Den cathedral cavern structure bristling with towering curved ivory ribs and razor chitin fins, "
     "deep central maw glowing intensely with pulsing violet-emerald abyssal plasma energy, " + ISO_XENO),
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
    print(f"DONE: {ok}/{len(JOBS)} v0.99.9 Tier-2 building sprites ready.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
