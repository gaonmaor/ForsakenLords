#!/usr/bin/env python3
"""
Reusable chroma-key (#FF00FF magenta or #00FF00 green) + spill-suppress + 256x256
foot-anchored normalizer for Wave-77 Nano Banana unit sprites.
Usage:
  python Tools/ChromaKeyUnitSprite.py <src_jpg_or_png> <dst_unit_png_name> [--bg magenta|green]
"""
import sys
import statistics
from pathlib import Path
from PIL import Image

UNITS_DIR = Path(r"c:\projects\ForsakenLords\Assets\Sprites\units")


def chroma_key_magenta(im: Image.Image) -> Image.Image:
    im = im.convert("RGBA")
    w, h = im.size
    px = im.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            # Magenta-ness score: high R & B, low G
            m = min(r, b) - g
            if m > 110 and r > 120 and b > 120:
                px[x, y] = (r, g, b, 0)
            elif m > 42 and r > 80 and b > 80:
                # Smooth anti-aliased edge ramp + magenta despill!
                t = max(0.0, min(1.0, (110.0 - m) / 68.0))
                na = int(a * t)
                # Despill R & B toward G luminance ceiling
                cap = int(g + (r + b - 2 * g) * 0.18)
                nr = min(r, cap)
                nb = min(b, cap)
                px[x, y] = (nr, g, nb, na)
    return im


def chroma_key_green(im: Image.Image) -> Image.Image:
    im = im.convert("RGBA")
    w, h = im.size
    px = im.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            # Green-ness score: high G, low R & B (preserves violet/purple/dark acid chitin!)
            # Note: Xeno neon green acid glows have high G AND noticeable R/B or dark rim,
            # while a flat #00FF00 background has G >> max(R, B) and very low R, B.
            mx = max(r, b)
            gs = g - mx
            if gs > 115 and g > 140 and mx < 120:
                px[x, y] = (r, g, b, 0)
            elif gs > 52 and g > 95 and mx < 155:
                t = max(0.0, min(1.0, (115.0 - gs) / 63.0))
                na = int(a * t)
                cap = int(mx + (g - mx) * 0.22)
                ng = min(g, cap)
                px[x, y] = (r, ng, b, na)
    return im


def normalize_to_256(im: Image.Image, target_bh: float = 222.0) -> Image.Image:
    w, h = im.size
    px = im.load()
    x0, y0, x1, y1 = w, h, -1, -1
    pts = []
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > 36:
                if x < x0: x0 = x
                if x > x1: x1 = x
                if y < y0: y0 = y
                if y > y1: y1 = y
                pts.append((x, y))
    if x1 < x0 or y1 < y0:
        raise RuntimeError("Empty image after chroma key!")
    bw, bh = x1 - x0 + 1, y1 - y0 + 1
    foot_band = max(y0, (y1 + 1) - max(6, int(bh * 0.14)))
    fx = [x for x, y in pts if y >= foot_band]
    foot_cx = float(statistics.median(fx)) if fx else (x0 + x1) * 0.5

    crop = im.crop((x0, y0, x1 + 1, y1 + 1))
    scale = target_bh / max(1.0, float(bh))
    if bw * scale > 242.0:
        scale = 242.0 / bw
    if bh * scale > 236.0:
        scale = 236.0 / bh
    nw = max(1, int(round(bw * scale)))
    nh = max(1, int(round(bh * scale)))
    res = crop.resize((nw, nh), Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    px_off = max(4, min(252 - nw, int(round(128.0 - (foot_cx - x0) * scale))))
    py_off = max(6, 242 - nh)
    canvas.alpha_composite(res, (px_off, py_off))
    return canvas


def main() -> None:
    if len(sys.argv) < 3:
        raise SystemExit("Usage: ChromaKeyUnitSprite.py <src_path> <dst_filename.png> [--bg magenta|green]")
    bg = "magenta"
    args = sys.argv[1:]
    if "--bg" in args:
        i = args.index("--bg")
        if i + 1 < len(args):
            bg = args[i + 1].lower()
            del args[i:i + 2]
    src = Path(args[0])
    dst_arg = Path(args[1])
    dst = dst_arg if dst_arg.is_absolute() else (UNITS_DIR / dst_arg.name)
    im = Image.open(src)
    keyed = chroma_key_green(im) if bg == "green" else chroma_key_magenta(im)
    norm = normalize_to_256(keyed, 222.0)
    norm.save(dst, "PNG", optimize=True)
    print(f"Keyed ({bg}) & normalized {src.name} -> {dst} (256x256, feet y=242, cx=128)")


if __name__ == "__main__":
    main()
