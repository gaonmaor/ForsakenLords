#!/usr/bin/env python3
"""
Generate Sprint 12 (v0.52.0) assets via Paid-Tier Gemini Interactions API
(gemini-nano-banana-2.1, fallback gemini-3.1-flash-lite-image):
- unit_windstrider.png (fixes missing mounted HorseArcher sprite!)
- 2 bespoke relic icons (BannerOfHaste, AegisShard)
- 12 missing SpriteVault UI stat/upgrade/command icons
- 6 bespoke painted Campaign Hero portraits (Aldric, Lyra, Bram, Kael, Krax'thul, Vex'ara)
Stdlib + PIL only. Reads GEMINI_API_KEY strictly from env — never prints it.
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
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v52_raw")
SPRITES_ROOT = Path(r"c:\projects\ForsakenLords\Assets\Sprites")

CUTOUT_STYLE = (
    "crisp painterly cel-shaded dark fantasy RTS art style, "
    "centered with full silhouette visible and generous padding, "
    "isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no ground shadow, no text, no UI, no frame, zero pink or magenta colors anywhere on the subject itself."
)

PORTRAIT_STYLE = (
    "dramatic richly painted dark fantasy RTS hero bust portrait, head and shoulders centered, "
    "heroic rim lighting, sharp expressive eyes, painterly brushstrokes, moody dark vignette background, "
    "no text, no UI, no border, no watermark."
)

CUTOUT_JOBS = [
    ("units/unit_windstrider.png", 256,
     "Dark fantasy RTS isometric top-down 3/4 view sprite of an elite mounted Windstrider horse archer on a sleek armored bay warhorse galloping diagonally right, rider in blue-and-gold Iron Crown leather lamellar cloak drawing a curved recurve longbow with glowing pale-blue arrow tip, " + CUTOUT_STYLE),
    ("ui/icon_relic_banner_haste.png", 128,
     "Dark fantasy RPG inventory icon of a fluttering ornate gilded royal blue-and-gold war standard banner radiating subtle golden wind speed streaks, " + CUTOUT_STYLE),
    ("ui/icon_relic_aegis_shard.png", 128,
     "Dark fantasy RPG inventory icon of a jagged radiant sapphire-and-gold divine shield crystal shard hovering upright with faint steel runes, " + CUTOUT_STYLE),
    ("ui/icon_stat_hp.png", 96,
     "Dark fantasy RTS HUD icon of a crisp ornate crimson heart vitality emblem framed in thin brushed bronze, bold readable silhouette, " + CUTOUT_STYLE),
    ("ui/icon_stat_melee.png", 96,
     "Dark fantasy RTS HUD icon of a gleaming steel broadsword angled diagonally with a subtle golden crossguard, crisp silhouette, " + CUTOUT_STYLE),
    ("ui/icon_stat_ranged.png", 96,
     "Dark fantasy RTS HUD icon of a taut dark-wood recurve bow and nocked silver arrow, crisp readable silhouette, " + CUTOUT_STYLE),
    ("ui/icon_stat_hybrid.png", 96,
     "Dark fantasy RTS HUD icon of a crossed silver longsword and glowing cyan runic arrow emblem, crisp readable silhouette, " + CUTOUT_STYLE),
    ("ui/icon_stat_armor.png", 96,
     "Dark fantasy RTS HUD icon of a sturdy kite shield in riveted dark iron with subtle gold boss trim, crisp readable silhouette, " + CUTOUT_STYLE),
    ("ui/icon_stat_magic.png", 96,
     "Dark fantasy RTS HUD icon of a crackling azure arcane crystal orb glowing with golden runes, crisp readable silhouette, " + CUTOUT_STYLE),
    ("ui/icon_upg_arcane.png", 96,
     "Dark fantasy RTS upgrade icon of an open gilded spellbook floating with glowing blue arcane flames rising off the pages, " + CUTOUT_STYLE),
    ("ui/icon_upg_sanctuary.png", 96,
     "Dark fantasy RTS upgrade icon of a golden chalice altar emblem radiating warm holy sunbeams upward, " + CUTOUT_STYLE),
    ("ui/icon_upg_masonry.png", 96,
     "Dark fantasy RTS upgrade icon of a fortified stone battlement turret wall reinforced with iron bands and mason chisel, " + CUTOUT_STYLE),
    ("ui/icon_cmd_assign.png", 96,
     "Dark fantasy RTS command icon of a glowing emerald arrow pointing into a golden company shield emblem, crisp readable silhouette, " + CUTOUT_STYLE),
    ("ui/icon_cmd_leave.png", 96,
     "Dark fantasy RTS command icon of an amber exit arrow pulling away from a steel shield emblem, crisp readable silhouette, " + CUTOUT_STYLE),
    ("ui/icon_cmd_evolve.png", 96,
     "Dark fantasy RTS command icon of a rising golden phoenix-winged chevron arrow glowing with amber forge sparks, crisp readable silhouette, " + CUTOUT_STYLE),
]

PORTRAIT_JOBS = [
    ("portraits/portrait_aldric.png", 256,
     "Heroic weathered male paladin commander Lord Aldric of the Iron Crown, steel plate pauldrons trimmed in gold and royal blue cloak, short chestnut beard, resolute amber eyes, warm golden fortress torchlight behind him, " + PORTRAIT_STYLE),
    ("portraits/portrait_lyra.png", 256,
     "Fierce agile female ranger-arcane spellbow Captain Lyra, emerald-and-gold hooded mantle, glowing cyan arcane runes shimmering near her temple, silver hair braid, crisp sapphire starlight behind her, " + PORTRAIT_STYLE),
    ("portraits/portrait_bram.png", 256,
     "Stalwart veteran Sunlance cavalry captain Sir Bram, crested golden lion helm visor raised, scarred proud jaw, burnished steel lance edge over shoulder, warm sunrise battlefield smoke behind him, " + PORTRAIT_STYLE),
    ("portraits/portrait_kael.png", 256,
     "Menacing fallen human dreadlord General Kael, spiked blackened steel crown and scarred pale visage, glowing ember-crimson eyes, dark ash-and-red tattered mantle, stormy volcanic twilight behind him, " + PORTRAIT_STYLE),
    ("portraits/portrait_kraxthul.png", 256,
     "Ancient terrifying alien hive cerebrate entity Elder Krax'thul, massive iridescent deep-purple and obsidian chitin crown, glowing sickly emerald bioluminescent neural eyes, swirling dark toxic spores behind it, " + PORTRAIT_STYLE),
    ("portraits/portrait_vexara.png", 256,
     "Deadly regal alien brood matriarch Vex'ara, sleek obsidian-violet horned carapace crest, razor mandible fins, luminous amber-green compound eyes pulsing with hive energy, eerie bioluminescent mist behind her, " + PORTRAIT_STYLE),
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
            # Smooth magenta key (handles JPEG edge compression around #FF00FF)
            mag = min(r, b) - g
            if mag > 95 and g < 120:
                px[x, y] = (0, 0, 0, 0)
            elif mag > 45 and g < 150:
                alpha = int(max(0, min(255, (1.0 - (mag - 45) / 50.0) * 255)))
                # Despill pink edge slightly
                nr = min(r, g + 35)
                nb = min(b, g + 35)
                px[x, y] = (nr, g, nb, alpha)
    bbox = rgba.getbbox()
    if bbox:
        pad = 6
        x0 = max(0, bbox[0] - pad)
        y0 = max(0, bbox[1] - pad)
        x1 = min(w, bbox[2] + pad)
        y1 = min(h, bbox[3] + pad)
        rgba = rgba.crop((x0, y0, x1, y1))
    # Fit centered into square canvas preserving aspect ratio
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
    for rel, size, prompt in CUTOUT_JOBS:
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
    for rel, size, prompt in PORTRAIT_JOBS:
        out_path = SPRITES_ROOT / rel
        out_path.parent.mkdir(parents=True, exist_ok=True)
        if out_path.exists():
            print(f"  SKIP {rel} (exists)", flush=True)
            continue
        stem = rel.replace("/", "_").replace(".png", "")
        raw = generate_raw(api_key, stem, prompt)
        im = Image.open(io.BytesIO(raw)).convert("RGBA").resize((size, size), Image.Resampling.LANCZOS)
        im.save(out_path, "PNG")
        print(f"  SAVED {rel} ({size}x{size})", flush=True)
        time.sleep(0.5)
    print("ALL 21 V52 ASSETS DONE.", flush=True)


if __name__ == "__main__":
    main()
