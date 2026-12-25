#!/usr/bin/env python3
"""
Generate Sprint 45 (v0.85.0) 11 hand-painted dark-fantasy sprites via Gemini Interactions API
(gemini-nano-banana-2.1, fallback gemini-3.1-flash-lite-image):
- 2 construction/morph overlays (bld_scaffold_crown, bld_xeno_cocoon)
- 3 collapse rubble & blast crater decals (prop_rubble_crown, prop_rubble_xeno, decal_crater)
- 4 Skirmish Hero bust portraits (portrait_warlord, portrait_shadowstalker, portrait_archmage, portrait_dreadlord)
- 2 missing resource-carry poses (unit_peasant_carry_back, unit_xeno_drone_carry)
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
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v85_raw")
SPRITES_ROOT = Path(r"c:\projects\ForsakenLords\Assets\Sprites")

ISO_MAGENTA = (
    "Isometric top-down 3/4 view dark fantasy RTS sprite, crisp painterly cel-shaded art style, "
    "centered with generous padding, isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no ground shadow, no text, no UI, no frame, zero pink or magenta hues anywhere on the object."
)

PORTRAIT_STYLE = (
    "Dramatic dark-fantasy painted bust portrait icon facing slightly right, crisp cel-shaded rim lighting, "
    "rich ornate charcoal-slate square vignette background with subtle gold rim border feel, no text, no UI labels."
)

UNIT_BACK_MAGENTA = (
    "Isometric rear 3/4 back view looking away toward top-right, dark fantasy RTS character sprite, "
    "crisp painterly cel-shaded art style matching medieval fantasy game sprites, centered with generous padding, "
    "isolated on a completely flat solid pure neon magenta background (#FF00FF), no ground shadow, no text, "
    "no UI, zero pink or magenta hues anywhere on the unit."
)

UNIT_FRONT_MAGENTA = (
    "Isometric front 3/4 view facing slightly right, dark fantasy sci-fi alien RTS unit sprite, "
    "crisp painterly cel-shaded art style, centered with generous padding, isolated on a completely flat solid "
    "pure neon magenta background (#FF00FF), no ground shadow, no text, no UI, zero pink or magenta hues anywhere on the unit."
)

JOBS = [
    ("buildings/bld_scaffold_crown.png", 256, True,
     "Medieval stone fortress foundation under construction with sturdy oak timber scaffolding poles, rope pulleys, wooden crane beam, stacked cut grey stones and coiled hemp rope, " + ISO_MAGENTA),
    ("buildings/bld_xeno_cocoon.png", 256, True,
     "Alien organic living building morphing cocoon, huge glossy obsidian-indigo chitin sac encased in branching dark purple-teal bio-tendrils with faint pulsing acid-emerald bioluminescent veins inside, zero wooden parts, " + ISO_MAGENTA),
    ("props/prop_rubble_crown.png", 256, True,
     "Collapsed medieval stone castle rubble mound with broken masonry blocks, shattered oak beams, cracked slate shingles and faint smoldering ash embers, " + ISO_MAGENTA),
    ("props/prop_rubble_xeno.png", 256, True,
     "Ruined alien hive bio-structure husk with cracked obsidian chitin plates, severed dark indigo tendrils, dried glowing emerald-green ichor pool and pale bone ribs, " + ISO_MAGENTA),
    ("props/decal_crater.png", 256, True,
     "Flat top-down round artillery blast impact scorch crater in dark charred earth with cracked soot rings and tiny cooling orange embers, centered, " + ISO_MAGENTA),

    ("portraits/portrait_warlord.png", 128, False,
     "Battle-scarred medieval Warlord hero bust portrait wearing ornate steel lion-crested pauldrons and crimson-trimmed royal blue cloak, fierce determined amber eyes, dark brown beard, " + PORTRAIT_STYLE),
    ("portraits/portrait_shadowstalker.png", 128, False,
     "Hooded medieval Shadowstalker ranger hero bust portrait wearing dark emerald-slate leather mantle and gilded clasp, sharp watchful green eyes, shadowy brow, quiver strap, " + PORTRAIT_STYLE),
    ("portraits/portrait_archmage.png", 128, False,
     "Wise regal medieval Archmage hero bust portrait wearing royal sapphire hooded robes with gold celestial embroidery, glowing pale cyan arcane eyes, floating tiny star motes, " + PORTRAIT_STYLE),
    ("portraits/portrait_dreadlord.png", 128, False,
     "Menacing fallen Dreadlord dark knight hero bust portrait wearing jagged blackened iron horned helm and battered crimson mantle, glowing molten amber eyes behind visor, " + PORTRAIT_STYLE),

    ("units/unit_peasant_carry_back.png", 192, True,
     "Rear 3/4 view of a medieval peasant worker in humble blue tunic and brown leather apron walking away northward while carrying a heavy rough-cut wooden timber log over his shoulder, " + UNIT_BACK_MAGENTA),
    ("units/unit_xeno_drone_carry.png", 192, True,
     "Four-legged alien xeno worker drone with sleek obsidian-indigo insectoid carapace and faint emerald bioluminescent stripes clasping a glowing amber-gold raw mineral ore crystal chunk in its front mandibles, " + UNIT_FRONT_MAGENTA),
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
    for rel, size, key_bg, prompt in JOBS:
        stem = Path(rel).stem
        out = SPRITES_ROOT / rel
        if out.exists() and "--force" not in sys.argv:
            print(f"[SKIP] {rel}")
            ok += 1
            continue
        data = generate_raw(api_key, stem, prompt)
        img = Image.open(io.BytesIO(data))
        if key_bg:
            img = chroma_key_magenta(img)
        else:
            img = img.convert("RGBA")
        img = img.resize((size, size), Image.Resampling.LANCZOS)
        out.parent.mkdir(parents=True, exist_ok=True)
        img.save(out, "PNG")
        print(f"  [SAVED] {rel} ({size}x{size})")
        ok += 1
    print(f"DONE: {ok}/{len(JOBS)} sprites ready.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
