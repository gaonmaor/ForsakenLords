#!/usr/bin/env python3
"""
Wave-76 Automated Unit Sprite Normalization & Interior White-Pocket De-Keying (pure Pillow).
Processes all PNGs in Assets/Sprites/units/:
1. Saves untouched originals to scratch/unit_sprites_backup_w76/ (idempotent).
2. Removes un-keyed interior white background pockets (strictly near-white low-saturation pixels
   with soft edge alpha falloff, keeping bright warm ivory/gold/silver armor & white griffin feathers safe).
3. Normalizes canvas to 256x256 RGBA, anchors bottom of opaque feet at y=242, centers bottom-14%
   foot centroid horizontally at x=128, and aligns pose body height to each unit's canonical BASE sprite.
4. Gently luminance-matches overly darkened _back/_carry/_down frames toward their BASE sprite.
5. Renders before/after contact sheet in scratch/wave76_norm_compare.png for visual inspection.
"""
from collections import deque
import math
from pathlib import Path
import shutil
import statistics
from PIL import Image, ImageDraw

REPO = Path(r"c:\projects\ForsakenLords")
UNITS_DIR = REPO / "Assets" / "Sprites" / "units"
SCRATCH = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch")
BACKUP_DIR = SCRATCH / "unit_sprites_backup_w76"
OUT_SHEET = SCRATCH / "wave76_norm_compare.png"

SUFFIXES = [
    "_carry_ore_back", "_carry_ore", "_carry_timber_back", "_carry_timber",
    "_carry_gold_back", "_carry_gold", "_carry_wood_back", "_carry_wood",
    "_carry_back", "_carry", "_chop_up", "_mine_up", "_mine", "_build", "_action",
    "_gather", "_attack_back", "_attack", "_windup_back", "_windup",
    "_cast_back", "_cast", "_breath_back", "_breath", "_fly_down_back", "_fly_down",
    "_down_back", "_down", "_fired_back", "_fired", "_phase_back", "_phase",
    "_burrowed", "_back",
]

BASE_ALIASES = {
    "unit_berserker": "unit_ironbreaker",
    "unit_crossbowman": "unit_arbalest",
    "unit_warlock": "unit_pyromancer",
}

BRIGHT_WHITE_UNITS = {
    "unit_griffin", "unit_dawnstrider", "unit_templar", "unit_acolyte",
    "unit_neutral_bone_colossus", "unit_lt_stormrider", "hero_archmage",
}

SEVERE_POCKET_PREFIXES = (
    "unit_archer", "unit_spellbow", "hero_shadowstalker", "unit_ballista",
    "unit_trebuchet", "unit_lt_astral", "unit_champion_cast", "unit_xeno_mutalisk_down",
    "unit_xeno_ravager", "unit_warden_attack", "unit_arbalest", "unit_dragon",
)


def logical_base(stem: str) -> str:
    for suf in SUFFIXES:
        if stem.endswith(suf):
            b = stem[:-len(suf)]
            return BASE_ALIASES.get(b, b)
    return BASE_ALIASES.get(stem, stem)


def strip_white_pockets(im: Image.Image, stem: str, base: str) -> tuple[Image.Image, int]:
    im = im.convert("RGBA")
    w, h = im.size
    px = im.load()

    if stem.startswith(SEVERE_POCKET_PREFIXES):
        a_thr, mn_thr, sat_thr, min_blob = 160, 224, 22, 10
        severe = True
    elif base in BRIGHT_WHITE_UNITS:
        a_thr, mn_thr, sat_thr, min_blob = 230, 249, 5, 65
        severe = False
    else:
        a_thr, mn_thr, sat_thr, min_blob = 200, 241, 10, 65
        severe = False

    def is_white(x: int, y: int) -> bool:
        r, g, b, a = px[x, y]
        if a <= a_thr:
            return False
        mx = max(r, g, b)
        mn = min(r, g, b)
        return mn >= mn_thr and (mx - mn) <= sat_thr

    visited = bytearray(w * h)
    removed = []
    for y0 in range(h):
        for x0 in range(w):
            idx0 = y0 * w + x0
            if visited[idx0] or not is_white(x0, y0):
                continue
            q = deque([(x0, y0)])
            visited[idx0] = 1
            comp = []
            touches_trans = False
            while q:
                cx, cy = q.popleft()
                comp.append((cx, cy))
                for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                    nx, ny = cx + dx, cy + dy
                    if nx < 0 or nx >= w or ny < 0 or ny >= h:
                        touches_trans = True
                        continue
                    if px[nx, ny][3] < 40:
                        touches_trans = True
                    ni = ny * w + nx
                    if not visited[ni] and is_white(nx, ny):
                        visited[ni] = 1
                        q.append((nx, ny))
            if len(comp) >= min_blob and (touches_trans or severe):
                removed.extend(comp)

    if removed:
        rem_set = set(removed)
        for cx, cy in removed:
            r, g, b, _ = px[cx, cy]
            px[cx, cy] = (r, g, b, 0)
        # Soften 1px bright fringe around stripped pockets
        for cx, cy in removed:
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                nx, ny = cx + dx, cy + dy
                if 0 <= nx < w and 0 <= ny < h and (nx, ny) not in rem_set:
                    r, g, b, a = px[nx, ny]
                    if a > 20 and min(r, g, b) >= 225 and (max(r, g, b) - min(r, g, b)) <= 18:
                        px[nx, ny] = (r, g, b, int(a * 0.30))
    return im, len(removed)


def measure_stats(im: Image.Image):
    w, h = im.size
    px = im.load()
    x0, y0, x1, y1 = w, h, -1, -1
    lum_sum = 0.0
    lum_cnt = 0
    opaque_pts = []
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a > 36:
                if x < x0: x0 = x
                if x > x1: x1 = x
                if y < y0: y0 = y
                if y > y1: y1 = y
                opaque_pts.append((x, y))
                if a > 60:
                    lum_sum += 0.299 * r + 0.587 * g + 0.114 * b
                    lum_cnt += 1
    if x1 < x0 or y1 < y0:
        return None
    bw = x1 - x0 + 1
    bh = y1 - y0 + 1
    foot_band = max(y0, (y1 + 1) - max(6, int(bh * 0.14)))
    fx = [x for x, y in opaque_pts if y >= foot_band]
    foot_cx = float(statistics.median(fx)) if fx else (x0 + x1) * 0.5
    mean_lum = lum_sum / max(1, lum_cnt)
    return (x0, y0, x1 + 1, y1 + 1, bw, bh, foot_cx, mean_lum)


def normalize_sprite(im: Image.Image, target_bh: float, target_lum: float | None, stem: str, base: str) -> tuple[Image.Image, int]:
    im, rem = strip_white_pockets(im, stem, base)
    st = measure_stats(im)
    if st is None:
        return im, rem
    x0, y0, x1, y1, bw, bh, foot_cx, lum = st

    if target_lum is not None and lum > 15.0 and lum < target_lum * 0.78:
        gain = min(1.42, (target_lum * 0.88) / lum)
        px = im.load()
        for y in range(y0, y1):
            for x in range(x0, x1):
                r, g, b, a = px[x, y]
                if a > 0:
                    px[x, y] = (
                        min(255, int(r * gain)),
                        min(255, int(g * gain)),
                        min(255, int(b * gain)),
                        a,
                    )

    crop = im.crop((x0, y0, x1, y1))
    foot_cx_local = foot_cx - x0

    if stem.endswith("_burrowed"):
        desired_bh = min(176.0, max(120.0, target_bh * 0.68))
    elif stem.endswith("_down") or stem.endswith("_down_back"):
        desired_bh = target_bh * 0.96
    else:
        desired_bh = target_bh

    scale = desired_bh / max(1.0, float(bh))
    if bw * scale > 242.0:
        scale = 242.0 / bw
    if bh * scale > 236.0:
        scale = 236.0 / bh

    nw = max(1, int(round(bw * scale)))
    nh = max(1, int(round(bh * scale)))
    resized = crop.resize((nw, nh), Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    px_off = int(round(128.0 - foot_cx_local * scale))
    px_off = max(4, min(252 - nw, px_off))
    py_off = max(6, 242 - nh)
    canvas.alpha_composite(resized, (px_off, py_off))
    return canvas, rem


def main() -> None:
    files = sorted(UNITS_DIR.glob("*.png"))
    print(f"Found {len(files)} unit PNGs.")

    BACKUP_DIR.mkdir(parents=True, exist_ok=True)
    for f in files:
        dst = BACKUP_DIR / f.name
        if not dst.exists():
            shutil.copy2(f, dst)

    base_metrics: dict[str, tuple[float, float]] = {}
    for f in files:
        stem = f.stem
        base = logical_base(stem)
        if stem == base:
            im, _ = strip_white_pockets(Image.open(BACKUP_DIR / f.name), stem, base)
            st = measure_stats(im)
            if st is not None:
                t_bh = min(226.0, max(196.0, float(st[5]) * (222.0 / max(200.0, float(st[5])))))
                base_metrics[base] = (t_bh, st[7])

    for f in files:
        base = logical_base(f.stem)
        if base not in base_metrics:
            st = measure_stats(Image.open(BACKUP_DIR / f.name).convert("RGBA"))
            if st is not None:
                base_metrics[base] = (220.0, st[7])

    total_removed = 0
    pocket_hits = []
    for f in files:
        stem = f.stem
        base = logical_base(stem)
        t_bh, t_lum = base_metrics[base]
        src_im = Image.open(BACKUP_DIR / f.name)
        is_variant = stem != base and not stem.endswith("_burrowed")
        norm_im, rem = normalize_sprite(src_im, t_bh, t_lum if is_variant else None, stem, base)
        norm_im.save(f, "PNG", optimize=True)
        if rem > 100:
            pocket_hits.append((f.name, rem))
        total_removed += rem

    print(f"Normalized {len(files)} sprites -> 256x256 (feet y=242, cx=128). Removed {total_removed} interior white-pocket px across {len(pocket_hits)} files:")
    for name, rem in sorted(pocket_hits, key=lambda x: -x[1])[:20]:
        print(f"  - {name}: -{rem} px")

    sample_names = [
        "unit_archer_attack.png", "unit_spellbow.png", "unit_ballista.png", "unit_ballista_back.png",
        "unit_trebuchet.png", "unit_dragon.png", "unit_dragon_fly_down.png", "unit_dragon_back.png",
        "unit_griffin.png", "unit_griffin_attack.png", "unit_ironbreaker.png", "unit_ironbreaker_attack.png",
        "unit_lt_astral_attack.png", "hero_shadowstalker.png", "unit_xeno_drone_carry.png", "unit_xeno_mutalisk_down.png",
    ]
    cw, ch = 128, 128
    cols = 4
    rows = math.ceil(len(sample_names) / cols)
    sheet = Image.new("RGBA", (cols * (cw * 2 + 8), rows * (ch + 20)), (28, 32, 42, 255))
    draw = ImageDraw.Draw(sheet)
    for i, nm in enumerate(sample_names):
        p_bef = BACKUP_DIR / nm
        p_aft = UNITS_DIR / nm
        if not p_bef.exists() or not p_aft.exists():
            continue
        r_i, c_i = divmod(i, cols)
        ox = c_i * (cw * 2 + 8)
        oy = r_i * (ch + 20)
        b_im = Image.open(p_bef).convert("RGBA").resize((cw, ch), Image.Resampling.LANCZOS)
        a_im = Image.open(p_aft).convert("RGBA").resize((cw, ch), Image.Resampling.LANCZOS)
        for dx in (0, cw + 4):
            draw.rectangle([ox + dx, oy + 16, ox + dx + cw, oy + 16 + ch], fill=(54, 62, 74, 255))
        sheet.alpha_composite(b_im, (ox, oy + 16))
        sheet.alpha_composite(a_im, (ox + cw + 4, oy + 16))
        fy = oy + 16 + int(ch * (242.0 / 256.0))
        draw.line([ox, fy, ox + cw * 2 + 4, fy], fill=(255, 80, 80, 200), width=1)
        draw.text((ox + 2, oy + 2), f"{nm[:-4]} (B|A)", fill=(235, 220, 165, 255))
    sheet.save(OUT_SHEET, "PNG")
    print(f"Wrote compare sheet -> {OUT_SHEET}")


if __name__ == "__main__":
    main()
