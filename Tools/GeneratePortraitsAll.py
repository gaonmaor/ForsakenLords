#!/usr/bin/env python3
"""
Generate ALL 28 remaining bespoke painterly unit portraits for Forsaken Lords (v1.4.0)
so 37/37 units & monsters have cohesive hand-painted Warcraft/SC2-caliber portraits
matching portrait_aldric.png & portrait_sapper.png.
Uses ThreadPoolExecutor(max_workers=4) against gemini-nano-banana-3. Never logs GEMINI_API_KEY.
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
RAW_DIR = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\portraits_v140_raw")
PORTRAIT_DIR = Path(r"c:\projects\ForsakenLords\Assets\Sprites\portraits")

STYLE_TAIL = (
    " Square head-and-shoulders painterly dark fantasy RTS unit portrait, dramatic warm-vs-cool oil painting lighting, "
    "rich atmospheric background, crisp silhouette and expressive face, zero text, zero letters, zero frame border, zero UI, zero watermark."
)

UNITS = [
    # Iron Crown (18)
    ("portrait_peasant", "A sturdy medieval village worker peasant with rolled linen shirt, leather vest, weathered cap, holding a wooden axe over his shoulder, warm lantern light and pine timber mill behind him, hopeful gritty expression."),
    ("portrait_footman", "A stalwart Iron Crown medieval Shieldguard footman in steel bascinet helm and royal blue surcoat over chainmail, scratched steel tower shield edge visible, warm torchlight and stone barracks battlements behind him."),
    ("portrait_archer", "A keen-eyed medieval Longbowman ranger in deep royal blue hooded cloak and leather brigandine, carved yew bowstring drawn near his cheek, cool forest moonlight and warm campfire rim light."),
    ("portrait_acolyte", "A serene Sunpriest healer acolyte in ivory-and-gold trimmed royal blue vestments, warm radiant amber healing light glowing from cupped hands, softly lit stone sanctum arches behind."),
    ("portrait_warden", "A fierce Bladewarden hybrid warrior-ranger in royal blue leather-and-steel armor, twin-blade scarf and bow quiver over shoulder, dusk forest mist and cool moonlight."),
    ("portrait_templar", "A noble Dawnblade Templar paladin in gilded steel plate and royal blue tabard, glowing golden holy rune light reflected across his visorless determined face, stained-glass sunbeams behind."),
    ("portrait_spellbow", "A mystical Starweaver arcane archer in midnight-blue hooded mantle, frost-blue crystalline arrow glow illuminating sharp eyes and runic bracers, drifting snow sparks behind."),
    ("portrait_champion", "An awe-inspiring Grand Archon champion wearing ornate gold-and-sapphire crown helm, glowing arcane sigils swirling above steel pauldrons, dramatic stormlight and battlefield embers."),
    ("portrait_knight_rider", "A heroic Sunlance mounted knight in gleaming silver-and-gold full plate with fluttering royal blue plume, charging spear tip catching golden sunset flares, dust and banners blurred behind."),
    ("portrait_horse_archer", "A swift Windstrider mounted ranger in royal blue riding coat and wind-swept scarf, recurve bow raised at a gallop, golden highland grass sky and sunbeams behind."),
    ("portrait_paladin_rider", "A radiant Dawnstrider mounted paladin in white-gold enameled armor with sapphire mantle, soft golden sun-halo glow framing his noble helm, misty dawn hills behind."),
    ("portrait_ballista", "Close-up painterly portrait of a heavy Ironbolt Ballista siege engine operator and iron-bound torsion crossbow head, thick steel bolts and coiled rope gleaming in fiery siege light, smoke behind."),
    ("portrait_dragon", "A majestic crimson-and-gold flying Emberwyrm Dragon head-and-neck portrait, armored obsidian horns, fierce molten amber eyes, glowing ember throat smoke rising through stormy sunset clouds."),
    ("portrait_berserker", "A rugged Ironbreaker berserker dwarf-built shock trooper with braided red-brown beard, scarred cheek, riveted iron shoulder plates, roaring battle cry amid glowing forge sparks."),
    ("portrait_crossbowman", "A disciplined Arbalest heavy crossbowman in steel kettle helm, dark royal blue brigandine, peering calmly down an iron-tipped crossbow bolt in rain-lit stone courtyard."),
    ("portrait_warlock", "An intense Pyromancer fire mage in charred crimson-and-blue scholar robes, dancing orange fireball illuminating his soot-streaked face and glowing ember eyes, ash swirling behind."),
    ("portrait_catapult", "Dramatic painterly portrait of a towering Brimstone Trebuchet siege machine head and glowing molten boulder sling silhouetted against smoky castle sunset and flying sparks."),
    ("portrait_gryphon_rider", "A noble Skyclaw Griffin and armored rider portrait soaring above sunlit mountain clouds: fierce golden-eagle beak, tufted feathers, sapphire-clad storm lance rider glimpsed beside its wing."),
    # Xeno Hive (10)
    ("portrait_drone", "An eerie alien Xeno Hive worker Drone creature: glossy purple-obsidian insectoid carapace, glowing emerald compound eyes, segmented harvesting mandibles dripping faint amber resin, dim cavern mist."),
    ("portrait_scytheling", "A savage fast Xeno Scytheling bio-warrior: jagged bone scythe claws framing a sleek violet-black chitin skull, bioluminescent toxic green mouth glow, snarling alien ferocity, misty purple swarm haze."),
    ("portrait_acid_spitter", "A menacing Xeno Acid Spitter alien: elongated crested cobra-like purple chitin hood, bulging glowing chartreuse venom sacs along its neck, hissing mouth misting emerald acid vapor."),
    ("portrait_ravager", "A heavily armored Xeno Ravager apex brute: massive horned obsidian-violet skull plate, thick bone jaw spikes, fierce glowing green eyes, scars and dripping acid steam, dark hive backdrop."),
    ("portrait_mutalisk", "A terrifying airborne Xeno Vesperwing flyer: sweeping torn violet-bronze bat membranes, sleek horned alien dragon head, glowing emerald eye slits streaking through stormy purple twilight."),
    ("portrait_cerebrate", "A sinister floating Xeno Synapse Lord hive-caster: oversized pulsing bioluminescent brain-dome beneath spiked obsidian chitin crest, trailing psychic emerald tendrils, eerie dark nebula void."),
    ("portrait_bile_bomber", "A grotesque volatile Xeno Bile Bomber beetle creature: swollen glowing neon-green explosive acid abdomen visible behind armored purple carapace head, sputtering emerald embers, dark spore fog."),
    ("portrait_spore_lurker", "An ambushing subterranean Xeno Spore Lurker crustacean-beast: armored dark slate-purple spiny head crest emerging from churning dirt, glaring venomous green eyes, razor ridge plates."),
    ("portrait_brood_queen", "A regal terrifying Xeno Brood Queen matriarch: tall fanned violet bone crown, glowing emerald synaptic forehead gem, sharp elegant mandibles, brooding purple hive mist and floating spores."),
    ("portrait_hive_leviathan", "A colossal Xeno Hive Leviathan living titan: mountainous scarred obsidian-purple armored visage, towering curved tusks, burning toxic green maw, spore lightning arcing in dark storm clouds."),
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


def fit_portrait(raw_bytes: bytes, target_size: tuple[int, int]) -> Image.Image:
    img = Image.open(io.BytesIO(raw_bytes)).convert("RGBA")
    w, h = img.size
    side = min(w, h)
    left = (w - side) // 2
    top = (h - side) // 2
    return img.crop((left, top, left + side, top + side)).resize(target_size, Image.Resampling.LANCZOS)


def worker(api_key: str, target_size: tuple[int, int], stem: str, desc: str) -> str:
    out_path = PORTRAIT_DIR / f"{stem}.png"
    raw_path = RAW_DIR / f"{stem}.png"
    if out_path.exists() and out_path.stat().st_size > 8000:
        return f"skip:{stem}"
    if raw_path.exists() and raw_path.stat().st_size > 4000:
        fit_portrait(raw_path.read_bytes(), target_size).save(out_path)
        return f"cache:{stem}"

    for model in ("gemini-nano-banana-3", "gemini-nano-banana-2.1"):
        payload = {
            "model": model,
            "input": desc + STYLE_TAIL,
            "response_format": {"type": "image", "mime_type": "image/png"},
            "generation_config": {
                "thinking_level": "medium",
                "image_config": {"aspect_ratio": "1:1"},
            },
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
                data = extract_image(obj)
                raw_path.write_bytes(data)
                fit_portrait(data, target_size).save(out_path)
                return f"ok:{stem}:{model}"
            except urllib.error.HTTPError as e:
                if e.code == 429 or e.code >= 500:
                    time.sleep(2.5 * (attempt + 1))
                    continue
                break
            except Exception:
                time.sleep(2)
    raise RuntimeError(f"FAIL:{stem}")


def main():
    RAW_DIR.mkdir(parents=True, exist_ok=True)
    api_key = get_api_key()
    target_size = Image.open(PORTRAIT_DIR / "portrait_aldric.png").size
    print(f"Generating {len(UNITS)} portraits at {target_size} (4 workers)...")
    ok = 0
    failed = []
    with concurrent.futures.ThreadPoolExecutor(max_workers=4) as ex:
        futs = {ex.submit(worker, api_key, target_size, s, d): s for s, d in UNITS}
        for f in concurrent.futures.as_completed(futs):
            stem = futs[f]
            try:
                res = f.result()
                print(f"  [{ok+1:02d}/{len(UNITS)}] {res}")
                ok += 1
            except Exception as e:
                print(f"  [ERR] {stem}: {e}")
                failed.append(stem)
    print(f"DONE: {ok}/{len(UNITS)} portraits ready. Failed: {failed}")
    if failed:
        sys.exit(1)


if __name__ == "__main__":
    main()
