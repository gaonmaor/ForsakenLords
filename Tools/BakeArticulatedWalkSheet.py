#!/usr/bin/env python3
"""
Zero-morph 2-bone articulated limb walk-cycle sprite-sheet baker.
Converts an existing 256x256 hand-painted Front + Back unit sprite pair into a
true 4-frame x 2-direction (1024x512) Warcraft-2 style walk sprite sheet with:
  - Foot-anchored tapered leg-corridor segmentation (protects cloaks, capes, shields, bows & tails!)
  - Soft-feathered 2-bone thigh/shin knee-bend articulation (zero hip/knee tearing!)
  - Exact opposite-phase 4-frame walk cycle (Contact L -> Pass L -> Contact R -> Pass R)
  - Consistent torso X-alignment & locked y=242 foot baseline
  - Zero character morphing!

Usage:
  python Tools/BakeArticulatedWalkSheet.py \
      --front Assets/Sprites/units/unit_peasant.png \
      --back  Assets/Sprites/units/unit_peasant_back.png \
      --out   Assets/Sprites/sheets/walk_peasant.png \
      --preview scratch/preview_walk_peasant.png \
      [--hip-frac 0.65] [--stride-deg 19] [--lift-px 14] [--leg-halfw 0.20] \
      [--front-mode biped|beast] [--back-mode biped|beast]
"""
import argparse
import math
import statistics
import sys
from pathlib import Path
from typing import Tuple
from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).resolve().parent))
from BuildWalkSpriteSheet import save_preview  # reuse exact preview renderer


def clamp01(v: float) -> float:
    return 0.0 if v < 0.0 else (1.0 if v > 1.0 else v)


def smoothstep(edge0: float, edge1: float, x: float) -> float:
    if abs(edge1 - edge0) < 1e-6:
        return 1.0 if x >= edge1 else 0.0
    t = clamp01((x - edge0) / (edge1 - edge0))
    return t * t * (3.0 - 2.0 * t)


def rotate_point(pt: Tuple[float, float], center: Tuple[float, float], deg_ccw: float) -> Tuple[float, float]:
    # In image coords (Y down), math CCW rotation visually rotates a downward vector (0,+1) toward +X (right)
    # when we apply inverse mapping of PIL rotate(+deg) which rotates image CCW (so (0,+1) goes toward +X!).
    rad = math.radians(deg_ccw)
    c, s = math.cos(rad), math.sin(rad)
    dx = pt[0] - center[0]
    dy = pt[1] - center[1]
    return (center[0] + dx * c + dy * s, center[1] - dx * s + dy * c)


def affine_transform_part(im: Image.Image, pivot: Tuple[float, float], deg_ccw: float, dst_pivot: Tuple[float, float]) -> Image.Image:
    """
    Map src pixel around `pivot`, rotated by `deg_ccw` (positive swings downward leg RIGHT/+X),
    and placed at `dst_pivot` using exact inverse affine transform + premultiplied-safe bicubic sampling.
    """
    rad = math.radians(deg_ccw)
    c, s = math.cos(rad), math.sin(rad)
    px, py = pivot
    dx, dy = dst_pivot
    # Forward: (u,v) -> (dx + (u-px)*c + (v-py)*s, dy - (u-px)*s + (v-py)*c)
    # Inverse: (x,y) -> (px + (x-dx)*c - (y-dy)*s, py + (x-dx)*s + (y-dy)*c)
    a = c
    b = -s
    cf = px - dx * c + dy * s
    d = s
    e = c
    ff = py - dx * s - dy * c

    # Premultiply RGB by alpha to eliminate dark/white halo fringing on bicubic resampling!
    w, h = im.size
    src_px = im.load()
    pre = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    pre_px = pre.load()
    for y in range(h):
        for x in range(w):
            r, g, b_, al = src_px[x, y]
            if al > 0:
                f = al / 255.0
                pre_px[x, y] = (int(r * f), int(g * f), int(b_ * f), al)

    warped = pre.transform((w, h), Image.Transform.AFFINE, (a, b, cf, d, e, ff), resample=Image.Resampling.BICUBIC)
    wp = warped.load()
    for y in range(h):
        for x in range(w):
            r, g, b_, al = wp[x, y]
            if al > 0:
                inv = 255.0 / al
                wp[x, y] = (min(255, int(r * inv)), min(255, int(g * inv)), min(255, int(b_ * inv)), al)
    return warped


def strip_white_pockets(im: Image.Image) -> Image.Image:
    """
    Remove trapped flat pure-white background pockets (e.g., between arm & torso or behind cape)
    while preserving metallic specular highlights and bone teeth!
    Uses flood-fill-style region criteria: connected cluster >= 12 px of near-white (r,g,b >= 232, sat <= 18).
    """
    from collections import deque
    w, h = im.size
    px = im.load()
    visited = bytearray(w * h)

    def is_white(r: int, g: int, b: int, a: int) -> bool:
        return a > 120 and r >= 238 and g >= 238 and b >= 238 and (max(r, g, b) - min(r, g, b)) <= 14

    for y in range(h):
        for x in range(w):
            idx = y * w + x
            if visited[idx] or not is_white(*px[x, y]):
                continue
            q = deque([(x, y)])
            visited[idx] = 1
            pts = []
            while q:
                cx, cy = q.popleft()
                pts.append((cx, cy))
                for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1)):
                    if 0 <= nx < w and 0 <= ny < h:
                        ni = ny * w + nx
                        if not visited[ni] and is_white(*px[nx, ny]):
                            visited[ni] = 1
                            q.append((nx, ny))
            if len(pts) >= 24:
                # Erase trapped white pocket + gently soften its 1px AA halo
                pset = set(pts)
                for cx, cy in pts:
                    px[cx, cy] = (0, 0, 0, 0)
                for cx, cy in pts:
                    for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1)):
                        if 0 <= nx < w and 0 <= ny < h and (nx, ny) not in pset:
                            r, g, b, a = px[nx, ny]
                            if a > 0 and r >= 200 and g >= 200 and b >= 200 and (max(r, g, b) - min(r, g, b)) <= 24:
                                px[nx, ny] = (r, g, b, int(a * 0.25))
    return im


def measure_bounds(im: Image.Image) -> Tuple[int, int, int, int, float]:
    w, h = im.size
    px = im.load()
    x0, y0, x1, y1 = w, h, -1, -1
    for y in range(h):
        for x in range(w):
            if px[x, y][3] > 36:
                if x < x0: x0 = x
                if x > x1: x1 = x
                if y < y0: y0 = y
                if y > y1: y1 = y
    if x1 < x0 or y1 < y0:
        raise RuntimeError("Empty input sprite!")
    bh = y1 - y0 + 1
    ty0 = y0 + int(bh * 0.22)
    ty1 = y0 + int(bh * 0.54)
    txs = [x for y in range(ty0, min(y1 + 1, ty1 + 1)) for x in range(x0, x1 + 1) if px[x, y][3] > 64]
    torso_cx = float(statistics.median(txs)) if txs else (x0 + x1) * 0.5
    return x0, y0, x1, y1, torso_cx


def segment_legs(im: Image.Image, hip_frac: float, leg_halfw: float, mode: str,
                 override_feet: Tuple[float, float] = None, exclude_right_x: int = 9999, exclude_left_x: int = -1):
    w, h = im.size
    px = im.load()
    x0, y0, x1, y1, torso_cx = measure_bounds(im)
    bw = x1 - x0 + 1
    bh = y1 - y0 + 1
    hip_y = int(round(y0 + bh * hip_frac))
    knee_y = int(round(hip_y + (y1 - hip_y) * 0.48))

    # Detect left & right boot centers strictly from the lowest 20% foot band (excludes cloaks/shields/tails!)
    foot_band_y0 = max(hip_y + 4, int(round(y1 - bh * 0.20)))
    if override_feet is not None:
        foot_lx, foot_rx = override_feet
        split_x = int(round((foot_lx + foot_rx) * 0.5))
    else:
        # Find minimum-alpha vertical split gap near torso_cx (for beasts/quadrupeds, search wider across whole lower body!)
        search_hw = int(round(bw * (0.30 if mode in ("beast", "quadruped") else 0.24)))
        s_lo = max(x0 + 8, exclude_left_x + 4, int(round(torso_cx - search_hw)))
        s_hi = min(x1 - 8, exclude_right_x - 4, int(round(torso_cx + search_hw)))
        col_sums = []
        for x in range(s_lo, s_hi + 1):
            s = 0
            for y in range(max(hip_y + 6, y0), y1 + 1):
                if px[x, y][3] > 48:
                    s += 1
            col_sums.append((s, abs(x - torso_cx), x))
        split_x = min(col_sums)[2] if col_sums else int(round(torso_cx))

        lxs = [x for y in range(foot_band_y0, y1 + 1) for x in range(max(x0, exclude_left_x), split_x) if px[x, y][3] > 64]
        rxs = [x for y in range(foot_band_y0, y1 + 1) for x in range(split_x, min(x1 + 1, exclude_right_x)) if px[x, y][3] > 64]
        foot_lx = float(statistics.median(lxs)) if lxs else max(x0 + 8, torso_cx - bw * 0.16)
        foot_rx = float(statistics.median(rxs)) if rxs else min(x1 - 8, torso_cx + bw * 0.16)

    # For wide crouching beasts & quadrupeds, anchor hips straighter above each leg cluster
    if mode in ("beast", "quadruped"):
        hip_lx = foot_lx * 0.72 + (torso_cx - bw * 0.12) * 0.28
        hip_rx = foot_rx * 0.72 + (torso_cx + bw * 0.12) * 0.28
    else:
        hip_lx = torso_cx - max(10.0, bw * 0.085)
        hip_rx = torso_cx + max(10.0, bw * 0.085)
        # Keep hip slightly pulled toward respective foot when legs are wide apart
        hip_lx = hip_lx * 0.65 + foot_lx * 0.35
        hip_rx = hip_rx * 0.65 + foot_rx * 0.35

    knee_lx = hip_lx * 0.45 + foot_lx * 0.55
    knee_rx = hip_rx * 0.45 + foot_rx * 0.55

    # Tapered corridor half-width: narrower at hip (avoids belt/cloak), wider at boot (captures entire shoe/talon)
    base_hw = max(16.0, bw * leg_halfw)
    leg_l = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    leg_r = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    body = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    pl, pr, pb = leg_l.load(), leg_r.load(), body.load()

    for y in range(h):
        if y < hip_y - 6:
            for x in range(w):
                pb[x, y] = px[x, y]
            continue

        t = clamp01((y - hip_y) / max(1.0, float(y1 - hip_y)))
        cl_x = hip_lx + (foot_lx - hip_lx) * t
        cr_x = hip_rx + (foot_rx - hip_rx) * t
        # Slightly wider around boot/foot at bottom (t -> 1), tighter near hip (t -> 0)
        hw = base_hw * (0.76 + 0.46 * t)
        # Vertical fade-in for legs at hip_y-6..hip_y+2
        leg_in = smoothstep(hip_y - 6.0, hip_y + 2.0, float(y))
        # Body mask stays solid ON TOP through hip_y+2..hip_y+9 so tunic/tassets cover the rotating thigh!
        body_keep = 1.0 - smoothstep(hip_y + 2.0, hip_y + 9.0, float(y))

        for x in range(w):
            r, g, b_, al = px[x, y]
            if al == 0:
                continue
            dl = abs(x - cl_x)
            dr = abs(x - cr_x)
            allowed = (x >= exclude_left_x and x <= exclude_right_x)
            # Soft corridor edges preserve cloaks/tails/weapons outside the legs on the upper body!
            in_l = ((1.0 - smoothstep(hw * 0.78, hw * 1.04, dl)) if x < split_x + 4 else 0.0) if allowed else 0.0
            in_r = ((1.0 - smoothstep(hw * 0.78, hw * 1.04, dr)) if x >= split_x - 4 else 0.0) if allowed else 0.0
            # Clean ownership split across split_x
            if in_l > 0.0 and in_r > 0.0:
                if dl <= dr:
                    in_r = 0.0
                else:
                    in_l = 0.0

            if in_l > 0.01:
                la = int(round(al * leg_in * in_l))
                if la > 0:
                    pl[x, y] = (r, g, b_, la)
            if in_r > 0.01:
                ra = int(round(al * leg_in * in_r))
                if ra > 0:
                    pr[x, y] = (r, g, b_, ra)

            leg_cov = max(in_l, in_r)
            ba_f = (1.0 - leg_cov) + leg_cov * body_keep
            ba = int(round(al * clamp01(ba_f)))
            if ba > 0:
                pb[x, y] = (r, g, b_, ba)

    meta = {
        "hip_l": (hip_lx, float(hip_y)),
        "hip_r": (hip_rx, float(hip_y)),
        "knee_l": (knee_lx, float(knee_y)),
        "knee_r": (knee_rx, float(knee_y)),
        "torso_cx": torso_cx,
        "y1": y1,
        "hip_y": hip_y,
        "knee_y": knee_y,
        "split_x": split_x,
        "foot_lx": foot_lx,
        "foot_rx": foot_rx,
    }
    return body, leg_l, leg_r, meta


def articulate_leg(leg_im: Image.Image, hip_pt: Tuple[float, float], knee_pt: Tuple[float, float],
                   thigh_deg: float, shin_deg: float, lift_y: float, shift_x: float) -> Image.Image:
    w, h = leg_im.size
    ky = knee_pt[1]
    src = leg_im.load()
    thigh = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    shin = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    tp, sp = thigh.load(), shin.load()
    for y in range(h):
        # 10px soft overlap around knee joint guarantees zero gap during knee bend!
        w_shin = smoothstep(ky - 5.0, ky + 5.0, float(y))
        w_thigh = 1.0 - smoothstep(ky - 3.0, ky + 7.0, float(y))
        for x in range(w):
            r, g, b_, al = src[x, y]
            if al == 0:
                continue
            ta = int(round(al * w_thigh))
            sa = int(round(al * w_shin))
            if ta > 0:
                tp[x, y] = (r, g, b_, ta)
            if sa > 0:
                sp[x, y] = (r, g, b_, sa)

    dst_hip = (hip_pt[0] + shift_x, hip_pt[1] + lift_y)
    thigh_w = affine_transform_part(thigh, hip_pt, thigh_deg, dst_hip)
    dst_knee = rotate_point(knee_pt, hip_pt, thigh_deg)
    dst_knee = (dst_knee[0] + shift_x, dst_knee[1] + lift_y)
    shin_w = affine_transform_part(shin, knee_pt, thigh_deg + shin_deg, dst_knee)

    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.alpha_composite(thigh_w)
    out.alpha_composite(shin_w)
    return out


def bake_row(sprite_path: Path, hip_frac: float, stride_deg: float, lift_px: float,
             leg_halfw: float, mode: str, facing_back: bool, strip_white: bool = True,
             override_feet: Tuple[float, float] = None, exclude_left_x: int = -1, exclude_right_x: int = 9999) -> list:
    im = Image.open(sprite_path).convert("RGBA")
    if strip_white:
        im = strip_white_pockets(im)
    w, h = im.size
    if mode == "serpent":
        # Zero-tear slithering cobra/serpent cycle: smooth horizontal coil wave + subtle torso bob!
        x0, y0, x1, y1, torso_cx = measure_bounds(im)
        base_dy = 242 - y1
        print(f"[Row {sprite_path.name}] mode=serpent y1={y1} torso_cx={torso_cx:.1f}")
        cells = []
        for fi in range(4):
            phase = fi * (math.pi * 0.5)
            frame = Image.new("RGBA", (w, h), (0, 0, 0, 0))
            src_px = im.load()
            dst_px = frame.load()
            bob_y = math.sin(phase * 2.0) * 1.6
            for y in range(h):
                t = clamp01((y - (y0 + (y1 - y0) * 0.42)) / max(1.0, (y1 - y0) * 0.58))
                wave_x = math.sin(phase + t * math.pi * 1.8) * (7.5 * t * t)
                sy = int(round(y - bob_y))
                if 0 <= sy < h:
                    for x in range(w):
                        sx = int(round(x - wave_x))
                        if 0 <= sx < w:
                            p = src_px[sx, sy]
                            if p[3] > 0:
                                dst_px[x, y] = p
            cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
            cell.alpha_composite(frame, (0, int(round(base_dy))))
            cells.append(cell)
        return cells
    body, leg_l, leg_r, m = segment_legs(im, hip_frac, leg_halfw, mode,
                                         override_feet=override_feet, exclude_left_x=exclude_left_x, exclude_right_x=exclude_right_x)
    print(f"[Row {sprite_path.name}] mode={mode} hip_y={m['hip_y']} knee_y={m['knee_y']} "
          f"split_x={m['split_x']} feet=({m['foot_lx']:.1f},{m['foot_rx']:.1f}) torso_cx={m['torso_cx']:.1f}")

    # Sign convention: positive deg swings leg RIGHT (+X), negative deg swings leg LEFT (-X).
    # Negative shin_deg bends knee back-left when moving right; positive bends forward-right.
    # Back-3/4 uses slightly gentler swing so receding/approaching boots read naturally.
    s = stride_deg * (0.85 if facing_back else 1.0)
    lp = lift_px * (0.88 if facing_back else 1.0)
    sh = 6.0 if facing_back else 8.0

    # (name, (L_thigh, L_shin, L_lift, L_shift), (R_thigh, R_shin, R_lift, R_shift), body_y, body_rot, front_leg)
    if mode == "quadruped":
        # Authentic 4-frame horse/beast gallop: Left = rear/hind legs, Right = front/forelegs
        poses = [
            ("Extend", (-s, +10.0, -3.0, -sh), (+s, -6.0, -2.0, +sh), 0.0, -1.8, "R"),
            ("Land",   (+s * 0.65, -24.0, -lp, +4.0), (+2.0, 0.0, 0.0, +1.0), +1.0, +1.5, "R"),
            ("Gather", (-2.0, 0.0, 0.0, -1.0), (-s * 0.65, -26.0, -lp, -4.0), -2.5, +1.2, "L"),
            ("Reach",  (-s * 0.85, +12.0, -2.0, -sh * 0.7), (+s * 0.75, -16.0, -lp * 0.55, +sh * 0.6), -1.0, -1.4, "R"),
        ]
    else:
        poses = [
            ("ContactL", (+s, -4.0, 0.0, +sh), (-s, +14.0, -4.0, -sh), +1.0, -2.0, "L"),
            ("PassL",    (+2.0, 0.0, 0.0, +1.0), (+10.0, -32.0, -lp, +3.0), -3.0, 0.0, "L"),
            ("ContactR", (-s, +14.0, -4.0, -sh), (+s, -4.0, 0.0, +sh), +1.0, +2.0, "R"),
            ("PassR",    (+10.0, -32.0, -lp, +3.0), (+2.0, 0.0, 0.0, +1.0), -3.0, 0.0, "R"),
        ]

    # Measure original baseline foot Y for locking all frames smoothly to y=242
    orig_foot_y = m["y1"]
    target_foot_y = 242
    base_dy = target_foot_y - orig_foot_y

    cells = []
    for name, lp_t, rp_t, body_y, body_rot, front_leg in poses:
        l_out = articulate_leg(leg_l, m["hip_l"], m["knee_l"], *lp_t)
        r_out = articulate_leg(leg_r, m["hip_r"], m["knee_r"], *rp_t)
        torso_pivot = (m["torso_cx"], float(m["hip_y"]))
        dst_torso = (m["torso_cx"], float(m["hip_y"]) + body_y)
        b_out = affine_transform_part(body, torso_pivot, body_rot, dst_torso)

        frame = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        if front_leg == "L":
            frame.alpha_composite(r_out)
            frame.alpha_composite(l_out)
        else:
            frame.alpha_composite(l_out)
            frame.alpha_composite(r_out)
        frame.alpha_composite(b_out)

        # Keep every frame aligned to target_foot_y=242 cleanly (preserve passing pose lift on body)
        cell = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
        f_px = frame.load()
        fy1 = -1
        for y in range(h - 1, -1, -1):
            if any(f_px[x, y][3] > 36 for x in range(w)):
                fy1 = y
                break
        if fy1 < 0:
            raise RuntimeError(f"Empty baked frame {name}!")
        # Anchor lowest planted pixel near target_foot_y, capping upward shift on pass pose so head stays natural
        shift_y = base_dy if "Pass" in name else (target_foot_y - fy1)
        # Ensure nothing clips below y=254
        if fy1 + shift_y > 253:
            shift_y = 253 - fy1
        cell.alpha_composite(frame, (0, int(round(shift_y))))
        cells.append(cell)
    return cells


def parse_pair(val: str):
    if not val:
        return None
    parts = val.split(",")
    if len(parts) != 2:
        raise ValueError(f"Expected 'xL,xR', got {val}")
    return (float(parts[0]), float(parts[1]))


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--front", required=True)
    ap.add_argument("--back", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--preview", default="")
    ap.add_argument("--hip-frac", type=float, default=0.67)
    ap.add_argument("--front-hip-frac", type=float, default=0.0)
    ap.add_argument("--back-hip-frac", type=float, default=0.0)
    ap.add_argument("--stride-deg", type=float, default=16.0)
    ap.add_argument("--lift-px", type=float, default=12.0)
    ap.add_argument("--leg-halfw", type=float, default=0.17)
    ap.add_argument("--front-mode", choices=["biped", "beast", "quadruped", "serpent"], default="biped")
    ap.add_argument("--back-mode", choices=["biped", "beast", "quadruped", "serpent"], default="biped")
    ap.add_argument("--front-feet", default="", help="Override xL,xR boot centers for front row")
    ap.add_argument("--back-feet", default="", help="Override xL,xR boot centers for back row")
    ap.add_argument("--front-excl-left", type=int, default=-1)
    ap.add_argument("--front-excl-right", type=int, default=9999)
    ap.add_argument("--back-excl-left", type=int, default=-1)
    ap.add_argument("--back-excl-right", type=int, default=9999)
    ap.add_argument("--no-strip-white", action="store_true")
    args = ap.parse_args()

    fh = args.front_hip_frac if args.front_hip_frac > 0 else args.hip_frac
    bh = args.back_hip_frac if args.back_hip_frac > 0 else args.hip_frac
    front_cells = bake_row(Path(args.front), fh, args.stride_deg, args.lift_px, args.leg_halfw, args.front_mode, False,
                           strip_white=not args.no_strip_white,
                           override_feet=parse_pair(args.front_feet), exclude_left_x=args.front_excl_left, exclude_right_x=args.front_excl_right)
    back_cells = bake_row(Path(args.back), bh, args.stride_deg, args.lift_px, args.leg_halfw, args.back_mode, True,
                          strip_white=not args.no_strip_white,
                          override_feet=parse_pair(args.back_feet), exclude_left_x=args.back_excl_left, exclude_right_x=args.back_excl_right)

    sheet = Image.new("RGBA", (1024, 512), (0, 0, 0, 0))
    for c_idx, cim in enumerate(front_cells):
        sheet.alpha_composite(cim, (c_idx * 256, 0))
    for c_idx, cim in enumerate(back_cells):
        sheet.alpha_composite(cim, (c_idx * 256, 256))

    out_p = Path(args.out)
    out_p.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(out_p, "PNG", optimize=True)
    print(f"Saved articulated walk sheet -> {out_p} (1024x512, 4x2)")
    if args.preview:
        save_preview(sheet, 4, 2, 256, Path(args.preview))


if __name__ == "__main__":
    main()
