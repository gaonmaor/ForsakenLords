#!/usr/bin/env python3
"""
Build a Warcraft-2 style multi-frame walk-cycle sprite sheet from horizontal
chroma-keyed 4-frame strips (magenta #FF00FF or green #00FF00 background).

Usage:
  python Tools/BuildWalkSpriteSheet.py \
      --rows <front_strip_img> [<side_strip_img>] <back_strip_img> \
      --refs <ref_front_png> [<ref_side_png>] <ref_back_png> \
      --out Assets/Sprites/sheets/walk_<name>.png \
      --preview scratch/preview_walk_<name>.png \
      [--bg magenta|green] [--cols 4] [--cell 256]
"""
import argparse
import statistics
from pathlib import Path
from typing import List, Tuple
from PIL import Image, ImageDraw


def chroma_key_magenta(im: Image.Image) -> Tuple[Image.Image, int]:
    im = im.convert("RGBA")
    w, h = im.size
    px = im.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            m = min(r, b) - g
            if m > 105 and r > 115 and b > 115:
                px[x, y] = (r, g, b, 0)
            elif m > 38 and r > 75 and b > 75:
                t = max(0.0, min(1.0, (105.0 - m) / 67.0))
                na = int(a * t)
                cap = int(g + (r + b - 2 * g) * 0.16)
                px[x, y] = (min(r, cap), g, min(b, cap), na)
    # Second pass gentle magenta fringe despill on remaining semi/opaque pixels
    fringe_after = 0
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a > 20:
                m = min(r, b) - g
                if m > 50 and r > 110 and b > 110:
                    cap = int(g + (r + b - 2 * g) * 0.14)
                    nr, nb = min(r, cap), min(b, cap)
                    px[x, y] = (nr, g, nb, a)
                    if min(nr, nb) - g > 60 and nr > 120 and nb > 120:
                        fringe_after += 1
    return im, fringe_after


def chroma_key_green(im: Image.Image) -> Tuple[Image.Image, int]:
    im = im.convert("RGBA")
    w, h = im.size
    px = im.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            mx = max(r, b)
            gs = g - mx
            if gs > 110 and g > 135 and mx < 125:
                px[x, y] = (r, g, b, 0)
            elif gs > 48 and g > 92 and mx < 158:
                t = max(0.0, min(1.0, (110.0 - gs) / 62.0))
                na = int(a * t)
                cap = int(mx + (g - mx) * 0.20)
                px[x, y] = (r, min(g, cap), b, na)
    fringe_after = 0
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a > 20:
                mx = max(r, b)
                gs = g - mx
                if gs > 58 and g > 110 and mx < 140:
                    cap = int(mx + (g - mx) * 0.18)
                    ng = min(g, cap)
                    px[x, y] = (r, ng, b, a)
                    if ng - mx > 70 and ng > 125 and mx < 130:
                        fringe_after += 1
    return im, fringe_after


def measure_ref_height(ref_path: Path, default_h: float = 222.0) -> float:
    if not ref_path.exists():
        return default_h
    im = Image.open(ref_path).convert("RGBA")
    w, h = im.size
    px = im.load()
    y0, y1 = h, -1
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > 36:
                if y < y0:
                    y0 = y
                if y > y1:
                    y1 = y
    if y1 < y0:
        return default_h
    return float(y1 - y0 + 1)


def extract_frame_slices_cc(im: Image.Image, cols: int) -> List[Image.Image]:
    """
    Split a horizontal sprite strip into `cols` clean RGBA crops using 2D connected
    components (eliminating diagonal sword/spear/tail bleed across straight vertical cuts!).
    Falls back to min-alpha valley slicing if two characters touch.
    """
    from collections import deque

    w, h = im.size
    px = im.load()
    # Downsample mask? Keep step=1 so 1-2px magenta gaps between diagonal sword tips & neighbor shields stay cleanly severed!
    step = 1
    gw, gh = (w + step - 1) // step, (h + step - 1) // step
    visited = bytearray(gw * gh)

    # First check vertical cuts so we can cleanly separate if characters physically touch
    def alpha_at(gx: int, gy: int) -> bool:
        x0 = gx * step
        y0 = gy * step
        x1 = min(w, x0 + step)
        y1 = min(h, y0 + step)
        for yy in range(y0, y1):
            for xx in range(x0, x1):
                if px[xx, yy][3] > 32:
                    return True
        return False

    grid = bytearray(gw * gh)
    for gy in range(gh):
        row = gy * gw
        for gx in range(gw):
            if alpha_at(gx, gy):
                grid[row + gx] = 1

    comps = []  # (area, sum_x, gx0, gy0, gx1, gy1, pixels_list)
    for gy in range(gh):
        for gx in range(gw):
            idx = gy * gw + gx
            if not grid[idx] or visited[idx]:
                continue
            q = deque([(gx, gy)])
            visited[idx] = 1
            pts = []
            sx = 0
            x0 = x1 = gx
            y0 = y1 = gy
            while q:
                cx, cy = q.popleft()
                pts.append((cx, cy))
                sx += cx
                if cx < x0: x0 = cx
                if cx > x1: x1 = cx
                if cy < y0: y0 = cy
                if cy > y1: y1 = cy
                for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1),
                               (cx - 1, cy - 1), (cx + 1, cy - 1), (cx - 1, cy + 1), (cx + 1, cy + 1)):
                    if 0 <= nx < gw and 0 <= ny < gh:
                        nidx = ny * gw + nx
                        if grid[nidx] and not visited[nidx]:
                            visited[nidx] = 1
                            q.append((nx, ny))
            comps.append((len(pts), sx, x0, y0, x1, y1, pts))

    if len(comps) >= cols:
        # Check if top `cols` largest components are genuinely distinct bodies (not a tiny speck)
        by_area = sorted(comps, key=lambda c: c[0], reverse=True)
        largest = by_area[0][0]
        body_comps = by_area[:cols]
        if body_comps[-1][0] >= largest * 0.25:
            body_comps.sort(key=lambda c: c[1] / max(1, c[0]))
            centers = [(c[1] / max(1, c[0])) for c in body_comps]
            # Assign each component ONLY if it belongs to a body (main body or close accessory inside cell)
            # Drop tiny detached stray slivers (< 1.5% area) near the midpoint between two bodies!
            assigned = [list() for _ in range(cols)]
            for c in comps:
                area, sx, gx0, gy0, gx1, gy1, pts = c
                if c in body_comps:
                    bi = body_comps.index(c)
                    assigned[bi].append(c)
                else:
                    if area < max(6, int(largest * 0.002)):
                        continue
                    ccx = sx / max(1, area)
                    dists = [abs(ccx - mc) for mc in centers]
                    bi = min(range(cols), key=lambda k: dists[k])
                    # Only attach small detached pieces (like a floating plume tip/gem) if very close to body bbox
                    bx0, by0, bx1, by1 = body_comps[bi][2], body_comps[bi][3], body_comps[bi][4], body_comps[bi][5]
                    if gx1 >= bx0 - 10 and gx0 <= bx1 + 10 and gy1 >= by0 - 10 and gy0 <= by1 + 10:
                        assigned[bi].append(c)

            slices: List[Image.Image] = []
            for bi in range(cols):
                mask = Image.new("L", (w, h), 0)
                md = ImageDraw.Draw(mask)
                min_x, min_y, max_x, max_y = w, h, -1, -1
                for _, _, gx0, gy0, gx1, gy1, pts in assigned[bi]:
                    for cx, cy in pts:
                        rx0, ry0 = cx * step, cy * step
                        rx1, ry1 = min(w - 1, rx0 + step - 1), min(h - 1, ry0 + step - 1)
                        md.rectangle((rx0, ry0, rx1, ry1), fill=255)
                        if rx0 < min_x: min_x = rx0
                        if ry0 < min_y: min_y = ry0
                        if rx1 > max_x: max_x = rx1
                        if ry1 > max_y: max_y = ry1
                out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
                out.paste(im, (0, 0), mask)
                # Crop tight horizontally around this character only (zero neighbor pixels!)
                slices.append(out.crop((max(0, min_x - 2), 0, min(w, max_x + 3), h)))
            return slices

    cuts = find_strip_cuts(im, cols)
    slices_fb: List[Image.Image] = []
    for i in range(cols):
        sl = im.crop((cuts[i], 0, cuts[i + 1], h))
        sw, sh = sl.size
        spx = sl.load()
        sv = bytearray(sw * sh)
        scomps = []
        for gy in range(sh):
            for gx in range(sw):
                idx = gy * sw + gx
                if sv[idx] or spx[gx, gy][3] <= 32:
                    continue
                q = deque([(gx, gy)])
                sv[idx] = 1
                pts = []
                while q:
                    cx, cy = q.popleft()
                    pts.append((cx, cy))
                    for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1)):
                        if 0 <= nx < sw and 0 <= ny < sh:
                            ni = ny * sw + nx
                            if not sv[ni] and spx[nx, ny][3] > 32:
                                sv[ni] = 1
                                q.append((nx, ny))
                scomps.append(pts)
        if len(scomps) > 1:
            scomps.sort(key=len, reverse=True)
            main_len = len(scomps[0])
            for pts in scomps[1:]:
                if len(pts) < main_len * 0.04:
                    for cx, cy in pts:
                        spx[cx, cy] = (0, 0, 0, 0)
        slices_fb.append(sl)
    return slices_fb


def find_strip_cuts(im: Image.Image, cols: int) -> List[int]:
    w, h = im.size
    px = im.load()
    col_alpha = [0] * w
    for x in range(w):
        s = 0
        for y in range(h):
            if px[x, y][3] > 32:
                s += 1
        col_alpha[x] = s

    cuts = [0]
    window = max(8, int(w * 0.12))
    for i in range(1, cols):
        center = int(round(i * w / cols))
        lo = max(cuts[-1] + 16, center - window)
        hi = min(w - 16, center + window)
        best_x = center
        best_val = col_alpha[center]
        # Search for lowest alpha valley; prefer center-most column among ties / 0-alpha gaps
        zero_xs = [x for x in range(lo, hi + 1) if col_alpha[x] == 0]
        if zero_xs:
            # Find the middle of the longest contiguous zero-alpha run nearest center
            runs: List[Tuple[int, int]] = []
            rs = re = zero_xs[0]
            for x in zero_xs[1:]:
                if x == re + 1:
                    re = x
                else:
                    runs.append((rs, re))
                    rs = re = x
            runs.append((rs, re))
            # Pick widest run (breaking ties by proximity to expected center)
            best_run = max(runs, key=lambda r: ((r[1] - r[0] + 1), -abs((r[0] + r[1]) * 0.5 - center)))
            best_x = (best_run[0] + best_run[1]) // 2
        else:
            for x in range(lo, hi + 1):
                v = col_alpha[x]
                if v < best_val or (v == best_val and abs(x - center) < abs(best_x - center)):
                    best_val = v
                    best_x = x
        cuts.append(best_x)
    cuts.append(w)
    return cuts


def extract_frame_metrics(crop: Image.Image):
    w, h = crop.size
    px = crop.load()
    x0, y0, x1, y1 = w, h, -1, -1
    opaque = 0
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > 36:
                opaque += 1
                if x < x0:
                    x0 = x
                if x > x1:
                    x1 = x
                if y < y0:
                    y0 = y
                if y > y1:
                    y1 = y
    if x1 < x0 or y1 < y0:
        raise RuntimeError("Empty frame detected while slicing walk strip!")
    bw = x1 - x0 + 1
    bh = y1 - y0 + 1

    # Torso centroid (y in [20%..55%] of frame height) keeps torso rock-steady while legs swing!
    ty0 = y0 + int(bh * 0.20)
    ty1 = y0 + int(bh * 0.55)
    torso_xs = []
    for y in range(ty0, min(y1 + 1, ty1 + 1)):
        for x in range(x0, x1 + 1):
            if px[x, y][3] > 64:
                torso_xs.append(x)
    torso_cx = float(statistics.median(torso_xs)) if torso_xs else (x0 + x1) * 0.5
    bbox_cx = (x0 + x1) * 0.5
    # Blend torso median strongly so shoulders/helmet stay locked directly over cx=128
    anchor_cx = torso_cx * 0.80 + bbox_cx * 0.20

    tight = crop.crop((x0, y0, x1 + 1, y1 + 1))
    return tight, bw, bh, opaque, anchor_cx - x0


def build_row_cells(strip_path: Path, ref_path: Path, cols: int, cell: int, bg: str) -> List[Image.Image]:
    raw = Image.open(strip_path)
    keyed, fringe = chroma_key_green(raw) if bg == "green" else chroma_key_magenta(raw)
    slices = extract_frame_slices_cc(keyed, cols)
    print(f"[Row {strip_path.name}] size={keyed.size[0]}x{keyed.size[1]} bg={bg} FRINGE_PX_AFTER={fringe} cc_slices={len(slices)}")

    frames = []
    for i, slice_im in enumerate(slices):
        tight, bw, bh, opq, rel_cx = extract_frame_metrics(slice_im)
        print(f"  Frame {i}: slice_w={slice_im.size[0]} raw=({bw}x{bh}) opaque={opq} rel_cx={rel_cx:.1f}")
        frames.append((tight, bw, bh, rel_cx))

    ref_bh = measure_ref_height(ref_path, default_h=float(round(cell * 0.867)))
    med_bh = float(statistics.median([f[2] for f in frames]))
    max_bw = max(f[1] for f in frames)
    max_bh = max(f[2] for f in frames)

    scale = ref_bh / max(1.0, med_bh)
    max_w_fit = cell - 12
    max_h_fit = cell - 18
    if max_bw * scale > max_w_fit:
        scale = max_w_fit / float(max_bw)
    if max_bh * scale > max_h_fit:
        scale = max_h_fit / float(max_bh)

    foot_y = int(round(cell * (242.0 / 256.0)))
    target_cx = cell * 0.5
    print(f"  ref_bh={ref_bh:.1f} med_bh={med_bh:.1f} unified_scale={scale:.4f} foot_y={foot_y}")

    cells: List[Image.Image] = []
    for i, (tight, bw, bh, rel_cx) in enumerate(frames):
        nw = max(1, int(round(bw * scale)))
        nh = max(1, int(round(bh * scale)))
        res = tight.resize((nw, nh), Image.Resampling.LANCZOS)
        canvas = Image.new("RGBA", (cell, cell), (0, 0, 0, 0))
        px_off = max(4, min(cell - 4 - nw, int(round(target_cx - rel_cx * scale))))
        py_off = max(6, foot_y - nh)
        canvas.alpha_composite(res, (px_off, py_off))
        cells.append(canvas)
    return cells


def save_preview(sheet: Image.Image, cols: int, rows: int, cell: int, preview_path: Path) -> None:
    pw, ph = sheet.size
    prev = Image.new("RGBA", (pw, ph), (28, 34, 44, 255))
    draw = ImageDraw.Draw(prev)
    tile = 16
    for y in range(0, ph, tile):
        for x in range(0, pw, tile):
            if ((x // tile) + (y // tile)) % 2 == 0:
                draw.rectangle((x, y, x + tile - 1, y + tile - 1), fill=(38, 46, 58, 255))
    prev.alpha_composite(sheet)
    foot_y_rel = int(round(cell * (242.0 / 256.0)))
    for r in range(rows):
        ry = r * cell
        # Green foot baseline at y=242
        draw.line((0, ry + foot_y_rel, pw, ry + foot_y_rel), fill=(64, 230, 120, 180), width=1)
        draw.line((0, ry, pw, ry), fill=(180, 190, 210, 120), width=1)
        for c in range(cols):
            cx = c * cell
            # Faint torso center line at x=128
            draw.line((cx + cell // 2, ry, cx + cell // 2, ry + cell), fill=(100, 180, 255, 80), width=1)
            draw.line((cx, ry, cx, ry + cell), fill=(180, 190, 210, 120), width=1)
            draw.text((cx + 8, ry + 6), f"R{r} F{c}", fill=(255, 230, 120, 230))
    preview_path.parent.mkdir(parents=True, exist_ok=True)
    prev.convert("RGB").save(preview_path, "PNG")
    print(f"Saved preview -> {preview_path}")


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--rows", nargs="+", required=True, help="Row strip images in order (e.g. front back)")
    ap.add_argument("--refs", nargs="+", required=False, default=[], help="Matching idle ref PNGs for body height lock")
    ap.add_argument("--out", required=True, help="Output PNG sprite sheet path")
    ap.add_argument("--preview", required=False, default="", help="Optional preview PNG path")
    ap.add_argument("--bg", choices=["magenta", "green"], default="magenta")
    ap.add_argument("--cols", type=int, default=4)
    ap.add_argument("--cell", type=int, default=256)
    args = ap.parse_args()

    rows = len(args.rows)
    cols = args.cols
    cell = args.cell
    sheet = Image.new("RGBA", (cols * cell, rows * cell), (0, 0, 0, 0))

    for r_idx, row_str in enumerate(args.rows):
        strip_p = Path(row_str)
        ref_p = Path(args.refs[r_idx]) if r_idx < len(args.refs) else Path("__missing__")
        cells = build_row_cells(strip_p, ref_p, cols, cell, args.bg)
        for c_idx, cell_im in enumerate(cells):
            sheet.alpha_composite(cell_im, (c_idx * cell, r_idx * cell))

    out_p = Path(args.out)
    out_p.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(out_p, "PNG", optimize=True)
    print(f"Saved walk sprite sheet -> {out_p} ({sheet.size[0]}x{sheet.size[1]}, {cols}x{rows})")
    if args.preview:
        save_preview(sheet, cols, rows, cell, Path(args.preview))


if __name__ == "__main__":
    main()
