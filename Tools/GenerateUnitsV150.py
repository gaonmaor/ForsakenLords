#!/usr/bin/env python3
"""
Generate Forsaken Lords v1.5.0 New Units Art Pack (8 bespoke PNGs via gemini-nano-banana-3):
- Iron Crown: Sunshield Bulwark (UnitType.RoyalGuard)
    unit_royal_guard.png, unit_royal_guard_back.png, unit_royal_guard_attack.png, portrait_royal_guard.png
- Xeno Hive: Void Stinger (UnitType.VoidStinger)
    unit_xeno_void_stinger.png, unit_xeno_void_stinger_back.png, unit_xeno_void_stinger_attack.png, portrait_void_stinger.png
Never logs GEMINI_API_KEY.
"""
import base64
import concurrent.futures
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
UNIT_DIR = Path(r"c:\projects\ForsakenLords\Assets\Sprites\units")
PORTRAIT_DIR = Path(r"c:\projects\ForsakenLords\Assets\Sprites\portraits")

JOBS = [
    # Sunshield Bulwark (Iron Crown T3 frontline tank)
    ("unit", "unit_royal_guard.png", 192, True,
     "Isometric 3/4 view hand-painted dark fantasy RTS unit sprite with crisp dark ink linework, Warcraft-inspired painterly illustration. "
     "An imposing Iron Crown Sunshield Bulwark royal guard knight in ornate gilded silver-and-cobalt-blue full plate armor, holding a massive gleaming kite tower shield embossed with a golden sunburst crest in his left hand and a tall steel-and-gold halberd in his right hand, fluttering royal blue plumed helm, broad heroic stance facing right."),
    ("unit", "unit_royal_guard_back.png", 192, True,
     "Isometric 3/4 REAR BACK view walking away toward the upper-right, hand-painted dark fantasy RTS unit sprite with crisp dark ink linework. "
     "An imposing Iron Crown Sunshield Bulwark royal guard knight seen from behind: gilded silver plate pauldrons, flowing royal blue cape trimmed with gold embroidery, plumed helm crest, halberd held upright, heavy tower shield slung across left side."),
    ("unit", "unit_royal_guard_attack.png", 192, True,
     "Isometric 3/4 view hand-painted dark fantasy RTS unit sprite with crisp dark ink linework. "
     "An imposing Iron Crown Sunshield Bulwark royal guard knight mid-attack thrusting forward toward the right: bracing his gleaming golden-sunburst kite shield while lunging with a crackling gold-lit halberd strike, billowing royal blue cape."),
    ("portrait", "portrait_royal_guard.png", 256, False,
     "Square head-and-shoulders painterly dark fantasy RTS character portrait, dramatic warm torchlight vs cool sapphire moonlight. "
     "An imposing Iron Crown Sunshield Bulwark royal guard knight in gilded crowned steel helm with visor slightly open showing resolute eyes, flowing royal blue plume, golden sunburst crest gleaming on heavy plate pauldron and tower shield rim, castle cathedral embers blurred behind."),
    # Void Stinger (Xeno Hive T2 stealthy bio-assassin)
    ("unit", "unit_xeno_void_stinger.png", 192, True,
     "Isometric 3/4 view hand-painted dark sci-fi fantasy RTS alien unit sprite with crisp dark ink linework. "
     "A sleek lethal Xeno Hive Void Stinger bio-assassin crouched forward facing right: glossy obsidian-violet chitin exoskeleton with razor-thin glowing emerald energy blades along both forearms, long whip-like scorpion tail ending in a bright neon-green venom stinger arched overhead, four slender predatory mantis legs, glowing toxic green eye slits."),
    ("unit", "unit_xeno_void_stinger_back.png", 192, True,
     "Isometric 3/4 REAR BACK view stalking away toward the upper-right, hand-painted dark sci-fi fantasy RTS alien unit sprite with crisp dark ink linework. "
     "A sleek lethal Xeno Hive Void Stinger bio-assassin seen from behind: segmented dark purple-black carapace spine glowing faintly emerald along fissures, sweeping curved scorpion tail tipped with bright toxic green stinger barb, sharp mantis scythe arms flanking its sides."),
    ("unit", "unit_xeno_void_stinger_attack.png", 192, True,
     "Isometric 3/4 view hand-painted dark sci-fi fantasy RTS alien unit sprite with crisp dark ink linework. "
     "A sleek lethal Xeno Hive Void Stinger bio-assassin mid-lunge attacking right: body coiled in mid-leap, whipping its glowing neon-green scorpion tail stinger forward in a vicious arc while slashing with dual emerald-lit bone forearm blades."),
    ("portrait", "portrait_void_stinger.png", 256, False,
     "Square head-and-shoulders painterly dark sci-fi fantasy RTS creature portrait, eerie violet-and-emerald rim lighting. "
     "A terrifying sleek Xeno Hive Void Stinger alien assassin: angular obsidian-violet crested skull, piercing slanted neon-green predatory eyes, razor bone cheek-spines, curved glowing emerald venom stinger tip arching menacingly behind its shoulder, dark misty alien hive cavern."),
]


def get_api_key() -> str:
    key = os.environ.get("GEMINI_API_KEY", "").strip()
    if key:
        return key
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
    raise RuntimeError("GEMINI_API_KEY not found.")


def extract_image(resp_obj: dict) -> bytes:
    for step in reversed(resp_obj.get("steps") or []):
        for part in reversed(step.get("content") or []):
            if part.get("type") == "image" and part.get("data"):
                return base64.b64decode(part["data"])
    for part in reversed(resp_obj.get("outputs") or []):
        if part.get("type") == "image" and part.get("data"):
            return base64.b64decode(part["data"])
    raise RuntimeError(f"No image found in response keys={list(resp_obj.keys())}")


def fit_asset(raw_bytes: bytes, kind: str, target_px: int):
    img = Image.open(io.BytesIO(raw_bytes)).convert("RGBA")
    if kind == "portrait":
        w, h = img.size
        s = min(w, h)
        return img.crop(((w - s) // 2, (h - s) // 2, (w + s) // 2, (h + s) // 2)).resize((target_px, target_px), Image.Resampling.LANCZOS)
    bbox = img.getbbox()
    if bbox:
        img = img.crop(bbox)
    pad = max(6, target_px // 16)
    scale = min((target_px - pad * 2) / img.width, (target_px - pad * 2) / img.height)
    nw = max(1, int(round(img.width * scale)))
    nh = max(1, int(round(img.height * scale)))
    resized = img.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (target_px, target_px), (0, 0, 0, 0))
    canvas.paste(resized, ((target_px - nw) // 2, (target_px - nh) // 2))
    return canvas


def worker(api_key: str, job):
    kind, fname, px, alpha, prompt = job
    out_path = (UNIT_DIR if kind == "unit" else PORTRAIT_DIR) / fname
    tail = (
        " Isolated on a completely transparent background, clean silhouette, zero ground shadow, zero text, zero watermark."
        if alpha
        else " Zero text, zero letters, zero frame border, zero UI, zero watermark."
    )
    payload = {
        "model": "gemini-nano-banana-3",
        "input": prompt + tail,
        "response_format": {
            "type": "image",
            "mime_type": "image/png",
            **({"background": "transparent"} if alpha else {}),
        },
        "generation_config": {"thinking_level": "medium", "image_config": {"aspect_ratio": "1:1"}},
    }
    req = urllib.request.Request(
        API_URL,
        data=json.dumps(payload).encode("utf-8"),
        headers={"Content-Type": "application/json", "x-goog-api-key": api_key},
        method="POST",
    )
    for attempt in range(3):
        try:
            with urllib.request.urlopen(req, timeout=120) as resp:
                obj = json.loads(resp.read().decode("utf-8"))
            fit_asset(extract_image(obj), kind, px).save(out_path)
            return f"ok:{fname}"
        except urllib.error.HTTPError as e:
            if e.code == 429 or e.code >= 500:
                time.sleep(3 * (attempt + 1))
                continue
            raise
    raise RuntimeError(f"FAIL:{fname}")


def main():
    api_key = get_api_key()
    with concurrent.futures.ThreadPoolExecutor(max_workers=4) as ex:
        futs = [ex.submit(worker, api_key, j) for j in JOBS]
        for f in concurrent.futures.as_completed(futs):
            print(" ", f.result())
    print("ALL 8 v1.5.0 UNIT ASSETS READY!")


if __name__ == "__main__":
    main()
