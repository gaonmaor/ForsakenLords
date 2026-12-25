#!/usr/bin/env python3
"""
Generate Sprint 40 (v0.80.0) 12 hand-painted dark-fantasy sprites via Gemini Interactions API
(gemini-nano-banana-2.1, fallback gemini-3.1-flash-lite-image):
- 3 world objective props (Starwarden Relay, Bio-Creep Node, Starwarden Obelisk)
- 4 Neutral Boss bust portraits (Forest Golem, Ember Drake, Void Stalker, Bone Colossus)
- 5 bespoke HUD/Upgrade icons (Militia Bell, Keen Axes, War Barding, Volcanic Scales, Torsion Siege)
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
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v80_raw")
SPRITES_ROOT = Path(r"c:\projects\ForsakenLords\Assets\Sprites")

PROP_STYLE = (
    "Isometric top-down 3/4 view dark fantasy RTS world prop, crisp painterly cel-shaded art style, "
    "centered with generous padding, isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no ground shadow, no text, no UI, no frame, zero pink or magenta hues anywhere on the object."
)

PORTRAIT_STYLE = (
    "Dramatic dark-fantasy painted bust portrait icon facing slightly right, crisp cel-shaded rim lighting, "
    "rich ornate charcoal-slate square vignette background with subtle gold rim border feel, no text, no UI labels."
)

ICON_STYLE = (
    "Centered bold crisp dark-fantasy RTS skill/upgrade medallion icon, high-contrast hand-painted shading, "
    "clean dark obsidian square background with glowing bevel, zero text, zero numbers, zero letters."
)

JOBS = [
    ("props/prop_starwarden_relay.png", 256, True,
     "Ancient marble-and-bronze floating crystal control relay obelisk surrounded by carved rune stone pedestal and glowing cerulean sky-blue levitating diamond crystal, " + PROP_STYLE),
    ("props/prop_bio_creep_node.png", 256, True,
     "Sci-fi dark fantasy alien organic bio-creep spore cyst node with glossy deep obsidian-indigo chitin ridges, pulsing acid-emerald bioluminescent venom core and splayed root tendrils, " + PROP_STYLE),
    ("props/prop_starwarden_obelisk.png", 256, True,
     "Tall weathered ancient star-carved grey granite obelisk monolith inlaid with glowing pale gold and teal celestial runes and moss at its base, " + PROP_STYLE),

    ("portraits/portrait_forest_golem.png", 128, False,
     "Massive mossy granite Forest Golem boss head and shoulders, gnarled tree-root crown, glowing amber rune eyes and stone cracks, " + PORTRAIT_STYLE),
    ("portraits/portrait_ember_drake.png", 128, False,
     "Fierce volcanic Ember Drake dragon boss bust portrait, cracked black obsidian scales with glowing molten orange lava veins and fiery amber eyes, " + PORTRAIT_STYLE),
    ("portraits/portrait_void_stalker.png", 128, False,
     "Shadowy Void Stalker aberration boss bust portrait, jagged midnight-indigo chitin armor, glowing cyan eyes and swirling astral shadow wisps, " + PORTRAIT_STYLE),
    ("portraits/portrait_bone_colossus.png", 128, False,
     "Towering undead Bone Colossus giant skull and horned ribcage pauldrons, glowing pale emerald necromantic eye sockets, " + PORTRAIT_STYLE),

    ("ui/icon_cmd_militia_bell.png", 128, False,
     "Ornate gleaming forged bronze keep alarm bell ringing with golden shockwave arcs and small steel sword behind it, " + ICON_STYLE),
    ("ui/icon_upg_axes.png", 128, False,
     "Crossed sharpened steel woodcutter axes with gleaming honed bevel edges and warm amber lantern highlight, " + ICON_STYLE),
    ("ui/icon_upg_barding.png", 128, False,
     "Ornate royal blue and gilded gold armored warhorse chamfron head-plate and mail barding emblem, " + ICON_STYLE),
    ("ui/icon_upg_scales.png", 128, False,
     "Glowing molten ember dragon scale shield emblem surrounded by flickering orange-gold fire sparks, " + ICON_STYLE),
    ("ui/icon_upg_siege.png", 128, False,
     "Reinforced brass gear-wheel interlocking with iron-banded wooden siege torsion winch and glowing amber rim, " + ICON_STYLE),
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
            headers={"x-goog-api-key": api_key, "Content-Type": "application/json"},
            method="POST",
        )
        for attempt in range(2):
            try:
                with urllib.request.urlopen(req, timeout=120) as resp:
                    obj = json.loads(resp.read().decode("utf-8"))
                img_bytes, _ = extract_image(obj)
                raw_file.write_bytes(img_bytes)
                print(f"  [ok] {stem} via {model} ({len(img_bytes)} B)", flush=True)
                return img_bytes
            except Exception as ex:
                last_err = f"{model}#{attempt+1}: {ex}"
                print(f"  [warn] {stem} {last_err}", flush=True)
                time.sleep(2.5)
    raise RuntimeError(f"Failed to generate {stem}: {last_err}")


def main():
    api_key = os.environ.get("GEMINI_API_KEY", "").strip()
    if not api_key:
        print("ERROR: GEMINI_API_KEY missing in env", file=sys.stderr)
        sys.exit(1)
    RAW_DIR.mkdir(parents=True, exist_ok=True)
    ok = 0
    for rel, size, do_key, prompt in JOBS:
        dst = SPRITES_ROOT / rel
        dst.parent.mkdir(parents=True, exist_ok=True)
        stem = Path(rel).stem
        if dst.exists() and dst.stat().st_size > 1000:
            print(f"  [skip] {rel}", flush=True)
            ok += 1
            continue
        raw = generate_raw(api_key, stem, prompt)
        img = Image.open(io.BytesIO(raw)).convert("RGBA")
        if do_key:
            img = chroma_key_magenta(img)
        img = img.resize((size, size), Image.Resampling.LANCZOS)
        img.save(dst, "PNG")
        print(f"  [saved] {rel} ({dst.stat().st_size} B)", flush=True)
        ok += 1
    print(f"GenerateSpritesV80 done: {ok}/{len(JOBS)} saved.", flush=True)


if __name__ == "__main__":
    main()
