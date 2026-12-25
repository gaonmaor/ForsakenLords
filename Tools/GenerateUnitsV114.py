#!/usr/bin/env python3
"""
Generate v1.1.4 new playable units & neutral monster sprites via Nano Banana 3 (native alpha,
fallback to Nano Banana 2.1 chroma-key):
- Alchemist Sapper (Iron Crown T2 siege demolitionist): front, back, attack
- Spore Broodlord (Xeno Hive T3 flying siege caster): front, flap down, cast/attack
- Dire Wolf (Neutral T1 forest predator): front, back, attack
- Crystal Basilisk (Neutral T2 armored arcane guardian): front, attack
- Magma Behemoth (Neutral T3 volcanic mini-boss): front, windup, slam attack
Reads GEMINI_API_KEY strictly from env/registry — never prints it.
"""
import base64
import io
import json
import os
import time
import urllib.error
import urllib.request
from pathlib import Path

from PIL import Image

API_URL = "https://generativelanguage.googleapis.com/v1beta/interactions"
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\units_v114_raw")
OUT_DIR = Path(r"c:\projects\ForsakenLords\Assets\Sprites\units")


def get_api_key() -> str:
    key = os.environ.get("GEMINI_API_KEY", "").strip()
    if key:
        return key
    try:
        import winreg
        for root, sub in [
            (winreg.HKEY_CURRENT_USER, r"Environment"),
            (winreg.HKEY_LOCAL_MACHINE, r"SYSTEM\CurrentControlSet\Control\Session Manager\Environment"),
        ]:
            try:
                with winreg.OpenKey(root, sub) as k:
                    val, _ = winreg.QueryValueEx(k, "GEMINI_API_KEY")
                    if val and str(val).strip():
                        return str(val).strip()
            except OSError:
                pass
    except Exception:
        pass
    raise RuntimeError("GEMINI_API_KEY not found.")


def extract_image(resp_obj: dict):
    for step in reversed(resp_obj.get("steps") or []):
        for part in reversed(step.get("content") or []):
            if part.get("type") == "image" and part.get("data"):
                return base64.b64decode(part["data"])
    for part in reversed(resp_obj.get("outputs") or []):
        if part.get("type") == "image" and part.get("data"):
            return base64.b64decode(part["data"])
    raise RuntimeError(f"No image found in response keys={list(resp_obj.keys())}")


def chroma_key_if_opaque(img: Image.Image) -> Image.Image:
    rgba = img.convert("RGBA")
    w, h = rgba.size
    corners = [rgba.getpixel((2, 2)), rgba.getpixel((w - 3, 2)), rgba.getpixel((2, h - 3)), rgba.getpixel((w - 3, h - 3))]
    if all(c[3] < 32 for c in corners):
        return rgba
    px = rgba.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            mag = min(r, b) - g
            if mag > 90 and g < 120:
                px[x, y] = (0, 0, 0, 0)
            elif mag > 42 and g < 155:
                alpha = int(max(0, min(255, (1.0 - (mag - 42) / 48.0) * 255)))
                px[x, y] = (min(r, g + 35), g, min(b, g + 35), alpha)
    return rgba


def trim_square(img: Image.Image, target_size: int) -> Image.Image:
    rgba = chroma_key_if_opaque(img)
    bbox = rgba.getbbox()
    if bbox:
        rgba = rgba.crop(bbox)
    side = max(rgba.size) + 12
    sq = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    sq.paste(rgba, ((side - rgba.width) // 2, (side - rgba.height) // 2))
    return sq.resize((target_size, target_size), Image.Resampling.LANCZOS)


def generate_raw(api_key: str, stem: str, prompt: str) -> bytes:
    raw_path = RAW_DIR / f"{stem}.png"
    if raw_path.exists() and raw_path.stat().st_size > 1000:
        return raw_path.read_bytes()
    attempts = [("gemini-nano-banana-3", True), ("gemini-nano-banana-2.1", False)]
    last_err = None
    for model, native_alpha in attempts:
        if native_alpha:
            payload = {
                "model": model,
                "input": prompt + " Transparent background, zero ground shadow, zero text.",
                "response_format": {"type": "image", "mime_type": "image/png", "background": "transparent"},
                "generation_config": {"thinking_level": "medium", "image_config": {"aspect_ratio": "1:1"}},
            }
        else:
            payload = {
                "model": model,
                "input": prompt + " Isolated on a completely flat solid pure neon magenta background (#FF00FF), zero ground shadow, zero text, zero pink hues on character.",
                "response_modalities": ["image"],
                "generation_config": {"image_config": {"aspect_ratio": "1:1"}},
            }
        req = urllib.request.Request(
            API_URL,
            data=json.dumps(payload).encode("utf-8"),
            headers={"Content-Type": "application/json", "x-goog-api-key": api_key},
            method="POST",
        )
        for _ in range(2):
            try:
                with urllib.request.urlopen(req, timeout=180) as resp:
                    obj = json.loads(resp.read().decode("utf-8"))
                data = extract_image(obj)
                raw_path.write_bytes(data)
                print(f"  [GEN] {stem} via {model} ({len(data)//1024} KB)")
                return data
            except urllib.error.HTTPError as e:
                last_err = f"{model} HTTP {e.code}: {e.read().decode('utf-8', errors='replace')[:220]}"
                print(f"  [WARN] {last_err}")
                if e.code == 429:
                    time.sleep(8)
                    continue
                break
            except Exception as e:
                last_err = f"{model}: {e}"
                print(f"  [WARN] {last_err}")
                time.sleep(3)
    raise RuntimeError(f"Failed {stem}: {last_err}")


BASE_STYLE = "Hand-painted painterly cel-shaded dark fantasy RTS character sprite, isometric top-down 3/4 view, rich rim lighting, bold readable silhouette, centered with generous padding."

JOBS = [
    ("unit_sapper", 192,
     f"{BASE_STYLE} Compact stout medieval human Alchemist Sapper demolitionist facing right-front, wearing royal blue hooded coat with brass goggles, heavy leather apron, wooden barrel keg of black powder strapped to back, holding a glowing burning fire-bomb glass flask."),
    ("unit_sapper_back", 192,
     f"{BASE_STYLE} Back 3/4 view walking away north of a compact medieval human Alchemist Sapper wearing royal blue hooded coat, heavy strapped brass-banded gunpowder barrel keg on back with sparkling lit fuse, leather boots."),
    ("unit_sapper_attack", 192,
     f"{BASE_STYLE} Dynamic throwing attack pose facing right of a medieval human Alchemist Sapper hurling a blazing orange-gold alchemical fire flask forward with bright sparks and billowing smoke."),

    ("unit_xeno_broodlord", 224,
     f"{BASE_STYLE} Massive floating alien sci-fi fantasy Xeno Spore Broodlord sky-behemoth facing right-front, thick glossy obsidian-purple chitin armored body hovering above ground, wide sweeping torn leathery bat-like wings raised UP, glowing emerald-green spore sacs bulging underneath its belly."),
    ("unit_xeno_broodlord_down", 224,
     f"{BASE_STYLE} Massive floating alien sci-fi fantasy Xeno Spore Broodlord sky-behemoth facing right-front, wide sweeping obsidian-purple wings flapping DOWN mid-stroke, glowing emerald-lime spore sacs pulsing beneath carapace."),
    ("unit_xeno_broodlord_attack", 224,
     f"{BASE_STYLE} Massive floating alien Xeno Spore Broodlord rearing forward launching a glowing toxic emerald-violet parasite spore pod burst from beneath its jaw, wings flared wide, glowing bioluminescent veins."),

    ("unit_neutral_dire_wolf", 192,
     f"{BASE_STYLE} Fierce wild timber Dire Wolf forest predator facing right-front, bristling charcoal-grey and silver fur, glowing pale amber eyes, muscular crouched hunting stance, bared fangs."),
    ("unit_neutral_dire_wolf_back", 192,
     f"{BASE_STYLE} Back 3/4 view running north of a fierce charcoal-grey and silver timber Dire Wolf with thick bushy tail and raised hackles."),
    ("unit_neutral_dire_wolf_attack", 192,
     f"{BASE_STYLE} Dynamic lunging bite attack pose facing right of a fierce charcoal-grey timber Dire Wolf mid-leap with jaws wide open snapping white fangs."),

    ("unit_neutral_crystal_basilisk", 224,
     f"{BASE_STYLE} Armored six-legged arcane Crystal Basilisk lizard guardian facing right-front, dark slate-blue stony scales with jagged glowing sapphire-cyan ice crystals erupting along its spine and tail."),
    ("unit_neutral_crystal_basilisk_attack", 224,
     f"{BASE_STYLE} Attack pose facing right of an armored six-legged Crystal Basilisk rearing up spitting a sharp bright cyan frost-crystal shard breath burst, dorsal crystals glowing brightly."),

    ("unit_neutral_magma_behemoth", 256,
     f"{BASE_STYLE} Towering hulking volcanic Magma Behemoth stone titan boss facing right-front, jagged cracked black basalt rock armor plates glowing intensely molten orange-amber inside every fissure, massive boulder fists."),
    ("unit_neutral_magma_behemoth_windup", 256,
     f"{BASE_STYLE} Threatening windup pose facing right-front of a hulking volcanic Magma Behemoth raising BOTH massive glowing molten-orange basalt boulder fists high overhead before slamming down."),
    ("unit_neutral_magma_behemoth_attack", 256,
     f"{BASE_STYLE} Explosive ground-slam attack pose of a hulking volcanic Magma Behemoth smashing both glowing molten-orange fists down with fiery magma splash arcs around its knuckles."),
]


def main():
    RAW_DIR.mkdir(parents=True, exist_ok=True)
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    api_key = get_api_key()
    for i, (stem, sz, prompt) in enumerate(JOBS, 1):
        print(f"[{i}/{len(JOBS)}] {stem} ({sz}x{sz})...")
        data = generate_raw(api_key, stem, prompt)
        img = Image.open(io.BytesIO(data))
        final = trim_square(img, sz)
        out = OUT_DIR / f"{stem}.png"
        final.save(out, "PNG", optimize=True)
        print(f"  [SAVED] {out.name} ({out.stat().st_size//1024} KB)")
        time.sleep(0.4)
    print(f"Done! Generated {len(JOBS)} v1.1.4 sprites.")


if __name__ == "__main__":
    main()
