#!/usr/bin/env python3
"""
Generate Sprint 55 (v0.94.0) 4 hand-painted Xeno Hive Hero Lineage bust portraits
via Gemini Interactions API (gemini-nano-banana-2.1, fallback gemini-3.1-flash-lite-image):
- portrait_apex_behemoth.png
- portrait_venom_matriarch.png
- portrait_brood_sovereign.png
- portrait_elder_cerebrate.png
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
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v94_raw")
OUT_DIR = Path(r"c:\projects\ForsakenLords\Assets\Sprites\portraits")

PORTRAIT_STYLE = (
    "Dramatic dark sci-fi fantasy alien bust portrait icon facing slightly right, crisp painterly cel-shaded rim lighting, "
    "rich ornate deep obsidian-indigo square vignette background with subtle bioluminescent emerald/violet glow, "
    "no text, no UI labels, no frame border."
)

JOBS = [
    ("portrait_apex_behemoth.png", 128,
     "Colossal alien Apex Behemoth war-beast hero bust portrait, armored obsidian-indigo chitin skull with curved bone scythe horns, "
     "molten emerald eyes, glowing green acid vents along massive jaw, predatory ferocity, " + PORTRAIT_STYLE),
    ("portrait_venom_matriarch.png", 128,
     "Sinister alien Venom Matriarch ranged hunter hero bust portrait, sleek royal indigo crested carapace head with elongated venom-sac throat, "
     "four piercing toxic-lime eyes, subtle drifting acid-green vapor wisps, " + PORTRAIT_STYLE),
    ("portrait_brood_sovereign.png", 128,
     "Regal terrifying alien Brood Sovereign queen-commander hero bust portrait, towering crown of curved violet-obsidian hive spines, "
     "glowing magenta-violet psionic core crystal on forehead, fierce luminous amber-green eyes, " + PORTRAIT_STYLE),
    ("portrait_elder_cerebrate.png", 128,
     "Ancient alien Elder Cerebrate hive-mind mystic hero bust portrait, hovering translucent violet-emerald veined neural cortex crest "
     "rimmed by curved obsidian-teal chitin plates, glowing hypnotic cyan-green eye cluster, subtle drifting spore motes, " + PORTRAIT_STYLE),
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
        img = Image.open(io.BytesIO(data)).convert("RGBA")
        img = img.resize((size, size), Image.Resampling.LANCZOS)
        img.save(out, "PNG")
        print(f"  [SAVED] {fname} ({size}x{size})")
        ok += 1
    print(f"DONE: {ok}/{len(JOBS)} Xeno portraits ready.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
