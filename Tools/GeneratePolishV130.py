#!/usr/bin/env python3
"""
Generate Forsaken Lords v1.3.0 Art Polish:
- Regenerates unit_sapper_attack.png with a royal blue hood matching unit_sapper.png & unit_sapper_back.png
- Generates 5 bespoke painterly portraits in Assets/Sprites/portraits/ matching portrait_aldric.png:
    portrait_sapper.png, portrait_broodlord.png, portrait_dire_wolf.png,
    portrait_crystal_basilisk.png, portrait_magma_behemoth.png
Uses Gemini Interactions API (v1beta, gemini-nano-banana-3). Never logs GEMINI_API_KEY.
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
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\polish_v130_raw")
UNIT_DIR = Path(r"c:\projects\ForsakenLords\Assets\Sprites\units")
PORTRAIT_DIR = Path(r"c:\projects\ForsakenLords\Assets\Sprites\portraits")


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
    raise RuntimeError("GEMINI_API_KEY not found in environment or Windows registry.")


def extract_image(resp_obj: dict) -> bytes:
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


def fit_sprite_transparent(raw_bytes: bytes, target_size: tuple[int, int]) -> Image.Image:
    img = Image.open(io.BytesIO(raw_bytes))
    rgba = chroma_key_if_opaque(img)
    bbox = rgba.getbbox()
    if bbox:
        rgba = rgba.crop(bbox)
    tw, th = target_size
    pad = max(6, tw // 16)
    max_w = tw - pad * 2
    max_h = th - pad * 2
    scale = min(max_w / rgba.width, max_h / rgba.height)
    nw = max(1, int(round(rgba.width * scale)))
    nh = max(1, int(round(rgba.height * scale)))
    resized = rgba.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    canvas.paste(resized, ((tw - nw) // 2, (th - nh) // 2))
    return canvas


def fit_portrait(raw_bytes: bytes, target_size: tuple[int, int]) -> Image.Image:
    img = Image.open(io.BytesIO(raw_bytes)).convert("RGBA")
    w, h = img.size
    side = min(w, h)
    left = (w - side) // 2
    top = (h - side) // 2
    cropped = img.crop((left, top, left + side, top + side))
    return cropped.resize(target_size, Image.Resampling.LANCZOS)


def generate_raw(api_key: str, stem: str, prompt: str, native_alpha: bool) -> bytes:
    RAW_DIR.mkdir(parents=True, exist_ok=True)
    raw_path = RAW_DIR / f"{stem}.png"
    if raw_path.exists() and raw_path.stat().st_size > 1000:
        print(f"  [cache] {stem}")
        return raw_path.read_bytes()

    models = [("gemini-nano-banana-3", native_alpha)]
    if native_alpha:
        models.append(("gemini-nano-banana-2.1", False))
    else:
        models.append(("gemini-nano-banana-2.1", False))

    last_err = None
    for model, use_alpha in models:
        payload = {
            "model": model,
            "input": prompt + (
                " Isolated on a completely transparent background, clean silhouette, zero ground shadow, zero text, zero watermark."
                if use_alpha
                else " Zero text, zero letters, zero frame border, zero UI, zero watermark."
            ),
            "response_format": {
                "type": "image",
                "mime_type": "image/png",
                **({"background": "transparent"} if use_alpha else {}),
            },
            "generation_config": {
                "thinking_level": "medium",
                "image_config": {"aspect_ratio": "1:1"},
            },
        }
        req = urllib.request.Request(
            API_URL,
            data=json.dumps(payload).encode("utf-8"),
            headers={
                "Content-Type": "application/json",
                "x-goog-api-key": api_key,
            },
            method="POST",
        )
        for attempt in range(2):
            try:
                print(f"  [gen] {stem} via {model} (try {attempt+1})...")
                with urllib.request.urlopen(req, timeout=120) as resp:
                    obj = json.loads(resp.read().decode("utf-8"))
                data = extract_image(obj)
                raw_path.write_bytes(data)
                return data
            except urllib.error.HTTPError as e:
                body = e.read().decode("utf-8", errors="replace")[:260]
                last_err = f"HTTP {e.code}: {body}"
                print(f"  [warn] {stem} {model}: {last_err}")
                if e.code == 429 or e.code >= 500:
                    time.sleep(3)
                    continue
                break
            except Exception as e:
                last_err = str(e)
                print(f"  [warn] {stem} {model}: {last_err}")
                time.sleep(2)
    raise RuntimeError(f"Failed to generate {stem}: {last_err}")


def main():
    api_key = get_api_key()
    sapper_ref_size = Image.open(UNIT_DIR / "unit_sapper.png").size
    portrait_ref_size = Image.open(PORTRAIT_DIR / "portrait_aldric.png").size
    print(f"Target sizes: unit_sapper_attack={sapper_ref_size}, portraits={portrait_ref_size}")

    # 1. Regenerate unit_sapper_attack.png matching unit_sapper.png (royal blue hood + bearded stout alchemist)
    sapper_raw = generate_raw(
        api_key,
        "unit_sapper_attack_blue",
        (
            "Isometric 3/4 view hand-painted dark fantasy RTS unit sprite in Warcraft-inspired painterly illustration style, "
            "clean dark ink linework, crisp rim lighting. A stout bearded human demolition sapper in a ROYAL BLUE CLOTH HOOD "
            "and matching royal blue rolled-sleeve tunic, wearing a weathered brown leather blacksmith apron loaded with vials "
            "and tools, brass goggles over his brow, heavy brown leather gloves and boots, and a strapped oak gunpowder barrel "
            "on his back with a lit sparking fuse puffing smoke. Mid-throw attack pose facing right: leaning forward dynamically "
            "as his right hand hurls a glowing orange flaming glass fire-flask trailing fiery sparks and dark smoke, left hand "
            "gripping a lit wooden matchstick. Consistent royal blue hood color (matching cobalt-cerulean blue faction cloth, NOT brown)."
        ),
        native_alpha=True,
    )
    fit_sprite_transparent(sapper_raw, sapper_ref_size).save(UNIT_DIR / "unit_sapper_attack.png")
    print(f"  [saved] {UNIT_DIR / 'unit_sapper_attack.png'}")

    # 2. Five bespoke painterly portraits matching portrait_aldric.png
    portraits = [
        (
            "portrait_sapper",
            (
                "Square head-and-shoulders painterly dark fantasy character portrait for an RTS unit frame, matching dramatic warm-vs-cool oil painting lighting. "
                "A stout weathered bearded demolition sapper wearing a royal blue cloth hood, brass goggles resting over his brow, and a thick brown leather apron strap over a blue tunic. "
                "Warm orange firelight from a glowing corked fire-flask below reflects across his grin and goggles, dim stone forge archway and floating embers behind him."
            ),
        ),
        (
            "portrait_broodlord",
            (
                "Square head-and-shoulders painterly dark sci-fi fantasy creature portrait for an RTS unit frame, rich atmospheric lighting. "
                "A terrifying winged alien Xeno Broodlord hovering in misty purple-emerald twilight: segmented armored obsidian-violet chitin headplate, glowing toxic green eyes, jagged bone mandibles, "
                "frayed dark bat-like leathery wings flared behind, bioluminescent acid-green spore glow rising from beneath its jaws."
            ),
        ),
        (
            "portrait_dire_wolf",
            (
                "Square head-and-shoulders painterly dark fantasy beast portrait for an RTS unit frame, crisp dramatic moonlight and amber fire rim light. "
                "A massive battle-scarred timber-black Dire Wolf baring sharp fangs in a fierce snarl, thick ragged dark-grey mane, glowing pale amber eyes, frost-dusted snout, "
                "dark pine forest mist blurred in the background."
            ),
        ),
        (
            "portrait_crystal_basilisk",
            (
                "Square head-and-shoulders painterly dark fantasy monster portrait for an RTS unit frame, glowing cool cyan illumination. "
                "An armored subterranean Crystal Basilisk reptile: slate-charcoal scaled head cracked with bright cerulean energy veins, jagged translucent sky-blue crystal horns and dorsal spines, "
                "piercing glowing icy-cyan eyes, shadowy cavern crystals softly blurred behind it."
            ),
        ),
        (
            "portrait_magma_behemoth",
            (
                "Square head-and-shoulders painterly dark fantasy boss portrait for an RTS unit frame, intense volcanic orange-amber lighting. "
                "A towering volcanic Magma Behemoth golem forged of jagged black basalt rock plates split by glowing molten orange lava cracks, fierce fiery molten eyes and blazing jaw fissure, "
                "wisps of dark ash smoke and glowing sparks rising against a dim crimson cavern haze."
            ),
        ),
    ]
    for stem, prompt in portraits:
        raw = generate_raw(api_key, stem, prompt, native_alpha=False)
        fit_portrait(raw, portrait_ref_size).save(PORTRAIT_DIR / f"{stem}.png")
        print(f"  [saved] {PORTRAIT_DIR / f'{stem}.png'}")

    print("ALL v1.3.0 POLISH ART COMPLETE!")


if __name__ == "__main__":
    main()
