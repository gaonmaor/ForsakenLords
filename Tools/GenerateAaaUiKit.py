#!/usr/bin/env python3
"""
Generate Forsaken Lords AAA UI Kit (v1.1.0) into Assets/Sprites/ui/:
- 6 sculpted 9-slice button frames (Gold, Steel, Crimson, Emerald, Arcane, Xeno Chitin)
- 2 ornate modal/panel 9-slice frames (Crown Sheet, Xeno Living Panel)
- 1 decorative golden crest divider
- 6 bespoke hand-painted menu icons
Uses Gemini Interactions API (v1beta, gemini-nano-banana-3 with native transparency,
automatic fallback to gemini-nano-banana-2.1 chroma-keying).
Reads GEMINI_API_KEY strictly from env/registry — never prints or logs it.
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
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\ui_v110_raw")
OUT_DIR = Path(r"c:\projects\ForsakenLords\Assets\Sprites\ui")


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


def extract_image(resp_obj: dict):
    for step in reversed(resp_obj.get("steps") or []):
        for part in reversed(step.get("content") or []):
            if part.get("type") == "image" and part.get("data"):
                return base64.b64decode(part["data"]), part.get("mime_type", "image/png")
    for part in reversed(resp_obj.get("outputs") or []):
        if part.get("type") == "image" and part.get("data"):
            return base64.b64decode(part["data"]), part.get("mime_type", "image/png")
    raise RuntimeError(f"No image found in response keys={list(resp_obj.keys())}")


def chroma_key_if_opaque(img: Image.Image) -> Image.Image:
    rgba = img.convert("RGBA")
    # Check if already transparent in corners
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


def trim_and_fit(img: Image.Image, target_w: int, target_h: int, pad: int = 2, square_pad: bool = False) -> Image.Image:
    rgba = chroma_key_if_opaque(img)
    bbox = rgba.getbbox()
    if bbox:
        rgba = rgba.crop(bbox)
    if square_pad:
        side = max(rgba.size) + pad * 2
        sq = Image.new("RGBA", (side, side), (0, 0, 0, 0))
        sq.paste(rgba, ((side - rgba.width) // 2, (side - rgba.height) // 2))
        return sq.resize((target_w, target_h), Image.Resampling.LANCZOS)
    return rgba.resize((target_w, target_h), Image.Resampling.LANCZOS)


def generate_asset(api_key: str, stem: str, prompt: str, aspect: str = "1:1") -> bytes:
    raw_path = RAW_DIR / f"{stem}.png"
    if raw_path.exists() and raw_path.stat().st_size > 1000:
        return raw_path.read_bytes()

    attempts = [
        ("gemini-nano-banana-3", True),
        ("gemini-nano-banana-2.1", False),
    ]
    last_err = None
    for model, native_alpha in attempts:
        if native_alpha:
            payload = {
                "model": model,
                "input": prompt + " Transparent background, zero text, zero letters, zero watermark.",
                "response_format": {
                    "type": "image",
                    "mime_type": "image/png",
                    "background": "transparent",
                },
                "generation_config": {
                    "thinking_level": "medium",
                    "image_config": {"aspect_ratio": aspect},
                },
            }
        else:
            payload = {
                "model": model,
                "input": prompt + " Centered on a completely flat solid pure neon magenta background (#FF00FF), zero shadow outside the object, zero text, zero letters, zero pink hues on the object.",
                "response_modalities": ["image"],
                "generation_config": {"image_config": {"aspect_ratio": aspect}},
            }
        req = urllib.request.Request(
            API_URL,
            data=json.dumps(payload).encode("utf-8"),
            headers={"Content-Type": "application/json", "x-goog-api-key": api_key},
            method="POST",
        )
        for retry in range(2):
            try:
                with urllib.request.urlopen(req, timeout=180) as resp:
                    obj = json.loads(resp.read().decode("utf-8"))
                data, mime = extract_image(obj)
                raw_path.write_bytes(data)
                print(f"  [GEN] {stem} via {model} ({mime}, {len(data)//1024} KB)")
                return data
            except urllib.error.HTTPError as e:
                body = e.read().decode("utf-8", errors="replace")[:260]
                last_err = f"{model} HTTP {e.code}: {body}"
                print(f"  [WARN] {last_err}")
                if e.code == 429:
                    time.sleep(8)
                    continue
                break
            except Exception as e:
                last_err = f"{model}: {e}"
                print(f"  [WARN] {last_err}")
                time.sleep(3)
    raise RuntimeError(f"Failed to generate {stem}: {last_err}")


BTN_STYLE = (
    "AAA dark fantasy RTS game UI 9-slice horizontal rectangular button plaque seen straight-on flat orthographic front view, "
    "filling almost the entire frame edge-to-edge with crisp symmetrical straight horizontal and vertical borders, "
    "compact riveted corner clasps strictly in the 4 corners, completely clean smooth flat gradient interior suitable for placing white text on top, "
    "painterly hand-crafted metallic RPG interface style like a premium strategy game, no emblems in center, no glow halo outside border, no text."
)

PANEL_STYLE = (
    "AAA dark fantasy RTS game UI 9-slice square window panel frame seen straight-on flat orthographic front view, "
    "filling the entire frame edge-to-edge with thin crisp symmetrical sculpted borders and ornate corner clasps strictly in the 4 corners, "
    "very dark calm nearly solid interior for crisp UI readability, painterly RPG interface style, no center emblem, no text."
)

ICON_STYLE = (
    "AAA dark fantasy RTS game UI medallion icon, crisp hand-painted painterly fantasy style with rich metallic lighting, "
    "warm rim light, readable silhouette at 32px, centered filling 80% of the frame, no text, no labels."
)

JOBS = [
    # 6 sculpted 9-slice button plaques (21:9 aspect => crisp wide button aspect, trimmed & resized to 256x96)
    ("ui_btn_crown_gold", 256, 96, "16:9", False,
     "Royal forged antique GOLD and burnished brass framed button plaque with deep luminous amber-gold brushed metallic beveled interior gradient (brighter top, richer warm gold bottom) and tiny steel corner rivets. " + BTN_STYLE),
    ("ui_btn_crown_steel", 256, 96, "16:9", False,
     "Forged brushed gunmetal STEEL and silver-rimmed button plaque with dark royal slate-blue polished beveled stone-metal interior gradient (subtle sheen on top) and tiny bronze corner rivets. " + BTN_STYLE),
    ("ui_btn_crown_crimson", 256, 96, "16:9", False,
     "Burnished bronze-gold rimmed button plaque with deep royal CRIMSON ruby enamel beveled interior gradient (bright ruby highlight at top, deep burgundy bottom) and tiny gold corner rivets. " + BTN_STYLE),
    ("ui_btn_crown_emerald", 256, 96, "16:9", False,
     "Antique brass-gold rimmed button plaque with deep EMERALD jade enamel beveled interior gradient (luminous teal-green top highlight, deep forest green bottom) and tiny gold corner rivets. " + BTN_STYLE),
    ("ui_btn_crown_arcane", 256, 96, "16:9", False,
     "Ornate silver-rimmed button plaque with deep ARCANE royal violet-amethyst enamel beveled interior gradient (soft lavender top sheen, rich indigo-purple bottom) and tiny silver corner clasps. " + BTN_STYLE),
    ("ui_btn_xeno_chitin", 256, 96, "16:9", False,
     "Alien bio-mechanical sci-fi fantasy button plaque framed by sculpted dark obsidian-purple chitin armor plates with subtle thin glowing emerald-green bioluminescent vein highlights strictly along the border rim and dark plum-indigo smooth interior. " + BTN_STYLE),

    # 2 sculpted 9-slice panel frames (1:1 => 256x256 with crisp 44px corners)
    ("ui_sheet_ornate", 256, 256, "1:1", False,
     "Ornate dark obsidian-slate fantasy RTS modal window frame with slender sculpted antique gold filigree trim, small jeweled diamond corner clasps in the 4 corners, and very dark smooth matte charcoal-navy (#10141E) interior. " + PANEL_STYLE),
    ("ui_panel_xeno", 256, 256, "1:1", False,
     "Alien living sci-fi RTS HUD frame made of dark obsidian-indigo carved carapace bone borders with thin glowing emerald-lime and violet bioluminescent edge seams strictly on the thin outer border, and very dark calm charcoal-plum interior. " + PANEL_STYLE),

    # 1 decorative crest divider
    ("ui_crest_divider", 512, 64, "21:9", False,
     "Horizontal decorative dark fantasy golden filigree divider bar seen flat straight-on, slender tapering antique gold sculpted lines extending left and right from a small glowing sapphire-and-gold diamond crown crest at dead center. Transparent background, zero text."),

    # 6 bespoke menu icons
    ("icon_menu_settings", 128, 128, "1:1", True,
     "Ornate forged antique gold and gunmetal steel medieval mechanical gear wheel icon with a tiny glowing sapphire gem centered inside the hub. " + ICON_STYLE),
    ("icon_menu_audio", 128, 128, "1:1", True,
     "Ornate gilded brass medieval warhorn trumpet with subtle golden sound wave shimmer accents gleaming from its bell. " + ICON_STYLE),
    ("icon_menu_display", 128, 128, "1:1", True,
     "Ornate antique gold brass celestial astrolabe ring holding a glowing sapphire-cyan glass lens framed in dark steel. " + ICON_STYLE),
    ("icon_menu_save", 128, 128, "1:1", True,
     "Rich leather-bound medieval chronicle spellbook with gilded golden corner clasps and a royal crimson wax bookmark ribbon seal. " + ICON_STYLE),
    ("icon_menu_medals", 128, 128, "1:1", True,
     "Radiant sculpted golden commander star medal hanging from a crisp royal blue and crimson silk ribbon. " + ICON_STYLE),
    ("icon_menu_trophy", 128, 128, "1:1", True,
     "Gleaming sculpted golden winged victory chalice trophy studded with tiny glowing amber gems. " + ICON_STYLE),
]


def main():
    RAW_DIR.mkdir(parents=True, exist_ok=True)
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    api_key = get_api_key()
    ok = 0
    for stem, tw, th, aspect, sq, prompt in JOBS:
        print(f"[{ok + 1}/{len(JOBS)}] {stem} ({tw}x{th})...")
        data = generate_asset(api_key, stem, prompt, aspect)
        img = Image.open(io.BytesIO(data))
        final = trim_and_fit(img, tw, th, pad=4, square_pad=sq)
        out_path = OUT_DIR / f"{stem}.png"
        final.save(out_path, "PNG", optimize=True)
        print(f"  [SAVED] {out_path.name} ({out_path.stat().st_size//1024} KB)")
        ok += 1
        time.sleep(0.4)
    print(f"Done! Generated {ok}/{len(JOBS)} AAA UI assets.")


if __name__ == "__main__":
    main()
