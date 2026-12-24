#!/usr/bin/env python3
"""
Generate 10 bespoke v0.38.0 sprites via Paid-Tier Gemini Interactions API
(gemini-nano-banana-2.1, fallback gemini-3.1-flash-lite-image on 503).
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
OUT_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v38_raw")

BASE_STYLE = (
    "crisp painterly cel-shaded Warcraft III / StarCraft RTS art style, "
    "centered with full silhouette visible and generous padding, "
    "isolated on a completely flat solid pure neon magenta background (#FF00FF), "
    "no ground shadow, no text, no UI, no frame, zero pink or magenta colors anywhere on the subject itself."
)

PROMPTS = [
    ("bld_keep_t2_raw",
     "Dark fantasy RTS isometric top-down 3/4 view game building sprite of a fortified medieval Iron Crown Stronghold (Tier 2 Castle Keep), "
     "heavy cut grey stone walls, twin square battlements corner towers, iron steel portcullis gatehouse, slate-blue pitched roofs, gold-trimmed royal blue banners, warm glowing amber torchlight windows, " + BASE_STYLE),
    ("bld_keep_t3_raw",
     "Dark fantasy RTS isometric top-down 3/4 view game building sprite of a soaring medieval Iron Crown Grand Citadel (Tier 3 Castle Fortress), "
     "grand white-and-slate stone cathedral fortress with gleaming golden spires, massive domed keep tower topped with a radiant golden crown crest, stained-glass azure windows, royal blue and gold banners, " + BASE_STYLE),
    ("bld_xeno_overhive_t2_raw",
     "Dark fantasy sci-fi RTS isometric top-down 3/4 view game building sprite of an evolved alien living Xeno Lair (Tier 2 Hive Fortress), "
     "expanded towering obsidian-violet chitinous spire with thick pulsing crimson-purple bio-ribs, gaping organic entrance maw lined with ivory fangs, glowing neon emerald green spore vents and bio-fissures, organic root tendrils, " + BASE_STYLE),
    ("bld_xeno_overhive_t3_raw",
     "Dark fantasy sci-fi RTS isometric top-down 3/4 view game building sprite of a colossal Apex Overhive (Tier 3 Alien Hive Citadel), "
     "towering bio-crown fortress of dark obsidian-purple chitin and curved ivory bone spires cradling a giant glowing neon emerald green Overmind psychic eye-core at the summit, pulsing lime-green veins and thick root tendrils, " + BASE_STYLE),
    ("bld_watchtower_frost_raw",
     "Dark fantasy RTS isometric top-down 3/4 view game building sprite of an upgraded Arcane Frost Spire Watchtower, "
     "medieval reinforced stone watchtower with slate-blue trim and glowing silver rune bands, crowned by a levitating faceted icy-cyan crystal spire radiating frost energy at its peak, " + BASE_STYLE),
    ("bld_watchtower_cannon_raw",
     "Dark fantasy RTS isometric top-down 3/4 view game building sprite of an upgraded Iron Cannon Bastion Watchtower, "
     "reinforced dark-iron and heavy stone round bastion tower with riveted steel battlements, topped by a massive brass-and-steel siege cannon turret with glowing ember fuse, " + BASE_STYLE),
    ("bld_xeno_spine_venom_raw",
     "Dark fantasy sci-fi RTS isometric top-down 3/4 view game building sprite of an evolved Venom Spine Crown alien defense tower, "
     "coiled dark obsidian-purple organic root base erupting into jagged curved bone-chitin spire blades dripping with pulsing neon toxic lime-green venom sacs and glowing green veins, " + BASE_STYLE),
    ("bld_xeno_spore_plasma_raw",
     "Dark fantasy sci-fi RTS isometric top-down 3/4 view game building sprite of an evolved Bio-Plasma Spire alien anti-air defense tower, "
     "massive dark-violet root mound opening into sharp obsidian chitin petals cradling a brilliant glowing emerald-cyan bio-plasma energy sphere aimed skyward with electric lime filaments, " + BASE_STYLE),
    ("unit_xeno_brood_queen_cast_raw",
     "Dark fantasy sci-fi RTS isometric top-down 3/4 view game unit sprite of an alien Brood Queen matriarch mid-spellcast, "
     "rearing up powerfully on her rear obsidian-violet arachnid legs, mandibles wide open channeling blazing neon emerald-green bio-energy forward, crest spines and translucent emerald egg-sac blazing bright lime green, " + BASE_STYLE),
    ("unit_xeno_leviathan_attack_raw",
     "Dark fantasy sci-fi RTS isometric top-down 3/4 view game unit sprite of a colossal alien Hive Leviathan Ultralisk-like siege behemoth mid-attack slam, "
     "massive crimson-brown and obsidian-purple layered carapace rearing forward, twin gigantic curved acid-yellow bone scythe tusks swinging forward in a brutal crushing strike, bright lime-green bio-fissures flaring between armor plates, " + BASE_STYLE),
]


def extract_image(resp_obj: dict):
    steps = resp_obj.get("steps") or []
    for step in reversed(steps):
        for part in reversed(step.get("content") or []):
            if part.get("type") == "image" and part.get("data"):
                mime = part.get("mime_type", "image/png")
                return base64.b64decode(part["data"]), mime
    outputs = resp_obj.get("outputs") or []
    for part in reversed(outputs):
        if part.get("type") == "image" and part.get("data"):
            mime = part.get("mime_type", "image/png")
            return base64.b64decode(part["data"]), mime
    raise RuntimeError(f"No image data found in response keys={list(resp_obj.keys())}")


def generate_one(api_key: str, stem: str, prompt: str) -> Path:
    last_err = None
    for model in MODELS:
        payload = {
            "model": model,
            "input": [{"type": "user_input", "content": [{"type": "text", "text": prompt}]}],
            "response_format": {"type": "image", "aspect_ratio": "1:1", "image_size": "1K"},
            "store": False,
        }
        body = json.dumps(payload).encode("utf-8")
        headers = {
            "x-goog-api-key": api_key,
            "Content-Type": "application/json",
            "Api-Revision": "2026-05-20",
        }
        for attempt in range(1, 3):
            req = urllib.request.Request(API_URL, data=body, headers=headers, method="POST")
            try:
                print(f"[gen] {stem} via {model} (attempt {attempt})...", flush=True)
                with urllib.request.urlopen(req, timeout=180) as resp:
                    obj = json.loads(resp.read().decode("utf-8"))
                img_bytes, mime = extract_image(obj)
                ext = ".jpg" if "jpeg" in mime or "jpg" in mime else ".png"
                target = OUT_DIR / f"{stem}{ext}"
                target.write_bytes(img_bytes)
                print(f"  OK {target.name} ({len(img_bytes)} B, {mime}, model={model})", flush=True)
                return target
            except urllib.error.HTTPError as err:
                err_body = err.read().decode("utf-8", errors="replace")[:400]
                last_err = f"{model} HTTP {err.code}: {err_body}"
                print(f"  WARN {last_err}", flush=True)
                if err.code in (500, 502, 503, 504, 429) and attempt < 2:
                    time.sleep(3.0)
                    continue
                break
            except Exception as err:
                last_err = f"{model}: {err}"
                print(f"  WARN {last_err}", flush=True)
                if attempt < 2:
                    time.sleep(3.0)
                    continue
                break
    raise RuntimeError(f"Failed to generate {stem}: {last_err}")


def main() -> int:
    api_key = os.environ.get("GEMINI_API_KEY", "").strip()
    if not api_key:
        print("ERROR: GEMINI_API_KEY missing in environment.", file=sys.stderr)
        return 2
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    for stem, prompt in PROMPTS:
        existing = list(OUT_DIR.glob(f"{stem}.*"))
        if existing and existing[0].stat().st_size > 10000:
            print(f"[skip] {existing[0].name} already exists", flush=True)
            continue
        generate_one(api_key, stem, prompt)
    print(f"All {len(PROMPTS)} v0.38.0 sprites ready in {OUT_DIR}", flush=True)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
