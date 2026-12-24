#!/usr/bin/env python3
"""
Generate 12 bespoke v0.46.0 Hero Relic & Consumable icons via Paid-Tier Gemini Interactions API
(gemini-nano-banana-2.1, fallback gemini-3.1-flash-lite-image).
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
OUT_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v46_raw")

BASE_STYLE = (
    "crisp painterly glossy dark fantasy RPG inventory item icon style, "
    "bold metallic highlights, high contrast readable at small size, "
    "centered with generous padding, "
    "isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no text, no border, no UI frame, zero pink or magenta colors anywhere on the item itself."
)

PROMPTS = [
    ("icon_relic_tome_strength_raw",
     "A heavy crimson leather-bound Tome of Strength fantasy spellbook with brass corner clasps and a glowing golden embossed clenched fist emblem on the cover, " + BASE_STYLE),
    ("icon_relic_tome_wisdom_raw",
     "An ornate sapphire blue leather Tome of Wisdom astral spellbook with glowing silver celestial star-chart runes and ornate steel clasps floating open slightly, " + BASE_STYLE),
    ("icon_relic_tome_fortitude_raw",
     "A sturdy emerald-green and blackened-iron Tome of Fortitude codex featuring a glowing golden shield and oak crest embossed on the cover, " + BASE_STYLE),
    ("icon_relic_boots_swift_raw",
     "A pair of ornate highland leather-and-gold Boots of Swiftness greaves with sculpted white-gold feathered wings and bright cyan wind streaks curving around the heels, " + BASE_STYLE),
    ("icon_relic_cloak_shadows_raw",
     "A sleek hooded midnight-blue and charcoal Cloak of Shadows ranger mantle fastened by a gleaming crescent silver moon clasp with subtle wispy twilight mist, " + BASE_STYLE),
    ("icon_relic_runeblade_raw",
     "A radiant twin-edged golden Runeblade of Dawn greatsword angled diagonally, blazing amber-gold arcane runes etched along the steel fuller, ornate sun-guard hilt, " + BASE_STYLE),
    ("icon_relic_void_core_raw",
     "A hovering alien Void Symbiote Core bio-crystal orb wrapped in jagged dark obsidian chitin talons pulsing with eerie neon emerald-green and deep indigo energy veins, " + BASE_STYLE),
    ("icon_relic_mana_crystal_raw",
     "A brilliant faceted translucent cyan Crystal of Mana arcane shard floating vertically with sharp glowing sky-blue crystal edges and radiant white-blue starlight sparkles, " + BASE_STYLE),
    ("icon_relic_warhorn_raw",
     "An ornate curved ivory-and-burnished-brass Horn of the Ancients warhorn banded with engraved gold rings and hanging crimson-gold braided cord tassels, " + BASE_STYLE),
    ("icon_relic_scroll_prot_raw",
     "A rolled antique parchment Scroll of Protection tied with a scarlet wax seal and glowing pale-gold and azure protective barrier shield sigil floating over the paper, " + BASE_STYLE),
    ("icon_item_salve_raw",
     "An ornate rounded glass alchemy flask Healing Salve potion stopped with a cork and gold wire, filled with luminous glowing emerald-green swirling herbal elixir, " + BASE_STYLE),
    ("icon_item_portal_raw",
     "An unrolled enchanted royal-blue arcane Town Portal scroll radiating a miniature swirling electric-cyan vortex ring rune floating just above the parchment, " + BASE_STYLE),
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
    print("All 12 v0.46.0 relic/consumable icons generated!", flush=True)


if __name__ == "__main__":
    main()
