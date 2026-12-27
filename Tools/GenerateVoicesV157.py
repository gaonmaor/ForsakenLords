#!/usr/bin/env python3
"""
Generate 3 new dual-speaker mid-mission banter cutscene voices (v1.57.0 M4):
- cine_vexara_m6_banter (M6, Vex'ara)
- cine_vexara_m7_banter (M7, Vex'ara)
- cine_bram_x5_banter (X5, Marshal Bram)
Outputs .ogg (Desktop/Android) + .mp3 (WebAssembly).
Never logs GEMINI_API_KEY.
"""
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import GenerateVoicesV102 as v102  # noqa: E402
from GenerateVoices import master_to_ogg  # noqa: E402

LINES = [
    ("cine_vexara_m6_banter", "Algenib", "hivemind",
     "sinister predatory alien brood matriarch taunting siege engines",
     "Your wooden wheels creak in fear, mortal! My acid will melt your cannons to slag!"),
    ("cine_vexara_m7_banter", "Algenib", "hivemind",
     "menacing mocking alien brood matriarch commanding sky swarms",
     "Pretty wings of ash and bone! My Vesperwings will tear your dragons from the clouds!"),
    ("cine_bram_x5_banter", "Fenrir", "helm",
     "urgent booming veteran siege marshal defending fortress parapets",
     "Hold the parapets, men! Do not let those bloated horrors reach the Watchtowers!"),
]


def main():
    api_key = v102.get_api_key()
    if not api_key:
        raise RuntimeError("GEMINI_API_KEY not found.")
    for vid, voice, dsp, style, text in LINES:
        out_ogg = v102.OUT_DIR / f"{vid}.ogg"
        out_mp3 = v102.WEB_OUT_DIR / f"{vid}.mp3"
        if out_ogg.exists() and out_mp3.exists() and out_ogg.stat().st_size > 2000:
            print(f"[SKIP] {vid}")
            continue
        wav_bytes = v102.synth_one(api_key, voice, style, text)
        master_to_ogg(str(v102.FFMPEG), wav_bytes, out_ogg, dsp)
        dur = v102.probe_duration(out_ogg)
        if dur < 0.5:
            raise RuntimeError(f"Short duration {dur:.2f}s for {vid}")
        v102.transcode_mp3(out_ogg, out_mp3)
        print(f"[OK] {vid} ({dur:.2f}s, {out_ogg.stat().st_size}B ogg, {out_mp3.stat().st_size}B mp3)")
        time.sleep(2.5)
    print(f"Done! {len(LINES)} v1.57.0 banter voices ready.")


if __name__ == "__main__":
    main()
