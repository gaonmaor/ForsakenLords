#!/usr/bin/env python3
"""
Generate the 2 final missing north-facing monster back poses (v1.4.0):
- unit_neutral_crystal_basilisk_back.png
- unit_neutral_magma_behemoth_back.png
Uses gemini-nano-banana-3 with native transparency. Never logs GEMINI_API_KEY.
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
UNIT_DIR = Path(r"c:\projects\ForsakenLords\Assets\Sprites\units")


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


def fit_sprite(raw_bytes: bytes, target_size: tuple[int, int]) -> Image.Image:
    rgba = Image.open(io.BytesIO(raw_bytes)).convert("RGBA")
    bbox = rgba.getbbox()
    if bbox:
        rgba = rgba.crop(bbox)
    tw, th = target_size
    pad = max(6, tw // 16)
    scale = min((tw - pad * 2) / rgba.width, (th - pad * 2) / rgba.height)
    nw = max(1, int(round(rgba.width * scale)))
    nh = max(1, int(round(rgba.height * scale)))
    resized = rgba.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    canvas.paste(resized, ((tw - nw) // 2, (th - nh) // 2))
    return canvas


def gen_one(api_key: str, ref_name: str, out_name: str, prompt: str):
    size = Image.open(UNIT_DIR / ref_name).size
    payload = {
        "model": "gemini-nano-banana-3",
        "input": prompt + " Isolated on a completely transparent background, clean silhouette, zero ground shadow, zero text, zero watermark.",
        "response_format": {"type": "image", "mime_type": "image/png", "background": "transparent"},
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
            fit_sprite(extract_image(obj), size).save(UNIT_DIR / out_name)
            print(f"  [saved] {out_name} {size}")
            return
        except urllib.error.HTTPError as e:
            if e.code == 429 or e.code >= 500:
                time.sleep(3)
                continue
            raise
    raise RuntimeError(f"Failed {out_name}")


def main():
    api_key = get_api_key()
    gen_one(
        api_key,
        "unit_neutral_crystal_basilisk.png",
        "unit_neutral_crystal_basilisk_back.png",
        "Isometric 3/4 REAR BACK view walking away toward the upper-right, hand-painted dark fantasy RTS monster sprite with crisp dark ink linework. "
        "An armored subterranean Crystal Basilisk six-legged reptile seen from behind: slate-charcoal scaled back and heavy spiked tail cracked with glowing cerulean energy veins, "
        "jagged translucent sky-blue crystal clusters erupting along its dorsal spine and flanks.",
    )
    gen_one(
        api_key,
        "unit_neutral_magma_behemoth.png",
        "unit_neutral_magma_behemoth_back.png",
        "Isometric 3/4 REAR BACK view striding away toward the upper-right, hand-painted dark fantasy RTS boss sprite with crisp dark ink linework. "
        "A hulking volcanic Magma Behemoth golem seen from behind: broad jagged black basalt shoulder plates and massive rock forearms split by blazing molten orange lava fissures, "
        "wisps of dark ash smoke curling off its fiery spine.",
    )
    print("DONE!")


if __name__ == "__main__":
    main()
