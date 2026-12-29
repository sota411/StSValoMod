#!/usr/bin/env python3
"""Slice raw_assets/ sprite sheets into StSValoMod/images/ and verify completeness."""
from __future__ import annotations

import collections
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageOps

ROOT = Path(__file__).resolve().parent.parent
RAW_DIR = ROOT / "raw_assets"
MOD_DIR = ROOT / "StSValoMod"
IMG_DIR = MOD_DIR / "images"
CARD_DIR = IMG_DIR / "card_portraits"
CARD_BIG_DIR = CARD_DIR / "big"
RELIC_DIR = IMG_DIR / "relics"
RELIC_BIG_DIR = RELIC_DIR / "big"
POWER_DIR = IMG_DIR / "powers"
POWER_BIG_DIR = POWER_DIR / "big"
CHARUI_DIR = IMG_DIR / "charui"


def ensure_dirs() -> None:
    for d in [CARD_DIR, CARD_BIG_DIR, RELIC_DIR, RELIC_BIG_DIR, POWER_DIR, POWER_BIG_DIR, CHARUI_DIR]:
        d.mkdir(parents=True, exist_ok=True)


def find_dark_bands(means: np.ndarray, threshold: float, max_gap: int = 2) -> list[tuple[int, int]]:
    idxs = np.where(means < threshold)[0]
    if len(idxs) == 0:
        return []
    bands: list[list[int]] = [[int(idxs[0]), int(idxs[0])]]
    for x in idxs[1:]:
        xi = int(x)
        if xi <= bands[-1][1] + max_gap:
            bands[-1][1] = xi
        else:
            bands.append([xi, xi])
    return [(a, b) for a, b in bands]


def find_grid_spans(arr: np.ndarray, count: int, axis: int, threshold: float = 48.0) -> list[tuple[int, int]]:
    """Return `count` interior (start, end) spans between dark grid dividers."""
    size = arr.shape[axis]
    other_axes = tuple(i for i in range(arr.ndim) if i != axis)
    means = arr.mean(axis=other_axes)
    bands = find_dark_bands(means, threshold=threshold, max_gap=3)

    # Pick the inner divider bands closest to expected k/count positions
    inner_mids: list[tuple[int, int]] = []
    for k in range(1, count):
        target = size * k / count
        best = min(
            (b for b in bands if abs((b[0] + b[1]) / 2 - target) < size * 0.12),
            key=lambda b: abs((b[0] + b[1]) / 2 - target),
            default=None,
        )
        if best is None:
            pos = int(round(target))
            inner_mids.append((pos - 2, pos + 2))
        else:
            inner_mids.append(best)

    # Outer edges
    start_edge = 0
    if bands and bands[0][0] <= 4:
        start_edge = bands[0][1] + 1
    end_edge = size
    if bands and bands[-1][1] >= size - 5:
        end_edge = bands[-1][0]

    margin = 3
    boundaries = [start_edge]
    for a, b in inner_mids:
        boundaries.append(a)
        boundaries.append(b + 1)
    boundaries.append(end_edge)

    spans: list[tuple[int, int]] = []
    for i in range(count):
        s = boundaries[2 * i] + margin
        e = boundaries[2 * i + 1] - margin
        spans.append((max(0, s), min(size, e)))
    return spans


def slice_card_sheet(path: Path, rows: int = 3, cols: int = 4, threshold: float = 48.0) -> dict[tuple[int, int], Image.Image]:
    im = Image.open(path).convert("RGB")
    arr = np.array(im)
    row_spans = find_grid_spans(arr, rows, axis=0, threshold=threshold)
    col_spans = find_grid_spans(arr, cols, axis=1, threshold=threshold)
    cells: dict[tuple[int, int], Image.Image] = {}
    for r, (y0, y1) in enumerate(row_spans):
        for c, (x0, x1) in enumerate(col_spans):
            cells[(r, c)] = im.crop((x0, y0, x1, y1))
    return cells


def center_crop_ratio(im: Image.Image, target_w: int, target_h: int) -> Image.Image:
    w, h = im.size
    target_ratio = target_w / target_h
    cur_ratio = w / h
    if cur_ratio > target_ratio:
        new_w = int(round(h * target_ratio))
        left = (w - new_w) // 2
        im = im.crop((left, 0, left + new_w, h))
    else:
        new_h = int(round(w / target_ratio))
        top = (h - new_h) // 2
        im = im.crop((0, top, w, top + new_h))
    return im.resize((target_w, target_h), Image.Resampling.LANCZOS)


def zoom_crop(im: Image.Image, zoom: float = 1.25, shift_x: float = 0.0, shift_y: float = 0.0) -> Image.Image:
    w, h = im.size
    nw = w / zoom
    nh = h / zoom
    cx = w / 2 + shift_x * w
    cy = h / 2 + shift_y * h
    x0 = max(0, min(w - nw, cx - nw / 2))
    y0 = max(0, min(h - nh, cy - nh / 2))
    return im.crop((int(x0), int(y0), int(x0 + nw), int(y0 + nh)))


def tint_image(im: Image.Image, color: tuple[int, int, int], strength: float = 0.35) -> Image.Image:
    if im.mode == "RGBA":
        rgb = im.convert("RGB")
        alpha = im.split()[3]
    else:
        rgb = im.convert("RGB")
        alpha = None
    overlay = Image.new("RGB", rgb.size, color)
    blended = Image.blend(rgb, overlay, strength)
    if alpha is not None:
        blended = blended.convert("RGBA")
        blended.putalpha(alpha)
    return blended


def flood_fill_transparent(
    im: Image.Image,
    dist_hard: float = 28.0,
    dist_soft: float = 48.0,
    seed_mode: str = "borders",
) -> Image.Image:
    """Remove flat dark background via BFS flood-fill from outer borders, with soft edge ramp."""
    rgb = im.convert("RGB")
    arr = np.array(rgb, dtype=np.float32)
    h, w, _ = arr.shape

    # Sample average background color from the four corners
    corner_samples = np.array([arr[2, 2], arr[2, w - 3], arr[h - 3, 2], arr[h - 3, w - 3]], dtype=np.float32)
    bg = np.median(corner_samples, axis=0)

    dist = np.sqrt(np.sum((arr - bg) ** 2, axis=2))
    bg_mask = np.zeros((h, w), dtype=bool)
    visited = np.zeros((h, w), dtype=bool)
    q: collections.deque[tuple[int, int]] = collections.deque()

    if seed_mode == "borders":
        for x in range(w):
            for y in (0, h - 1):
                if dist[y, x] <= dist_soft and not visited[y, x]:
                    visited[y, x] = True
                    q.append((y, x))
        for y in range(h):
            for x in (0, w - 1):
                if dist[y, x] <= dist_soft and not visited[y, x]:
                    visited[y, x] = True
                    q.append((y, x))
    elif seed_mode == "top_sides":
        for x in range(w):
            if dist[0, x] <= dist_soft and not visited[0, x]:
                visited[0, x] = True
                q.append((0, x))
        for y in range(h):
            for x in (0, w - 1):
                if dist[y, x] <= dist_soft and not visited[y, x]:
                    visited[y, x] = True
                    q.append((y, x))
    else:
        for y, x in [(0, 0), (0, w - 1), (h - 1, 0), (h - 1, w - 1)]:
            visited[y, x] = True
            q.append((y, x))

    while q:
        cy, cx = q.popleft()
        bg_mask[cy, cx] = True
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not visited[ny, nx]:
                if dist[ny, nx] <= dist_soft:
                    visited[ny, nx] = True
                    q.append((ny, nx))

    alpha = np.full((h, w), 255.0, dtype=np.float32)
    hard_mask = bg_mask & (dist <= dist_hard)
    soft_mask = bg_mask & (dist > dist_hard)
    alpha[hard_mask] = 0.0
    if dist_soft > dist_hard:
        t = (dist[soft_mask] - dist_hard) / (dist_soft - dist_hard)
        alpha[soft_mask] = np.clip(t * 255.0, 0.0, 255.0)

    # Slight 1-pixel edge cleanup on alpha to prevent dark halo
    alpha_img = Image.fromarray(alpha.astype(np.uint8), mode="L").filter(ImageFilter.GaussianBlur(0.4))
    rgba = rgb.convert("RGBA")
    rgba.putalpha(alpha_img)
    return rgba


def trim_and_pad_square(im: Image.Image, out_size: int, pad_ratio: float = 0.06, align_bottom: bool = False) -> Image.Image:
    bbox = im.getbbox()
    if bbox:
        im = im.crop(bbox)
    w, h = im.size
    inner = int(round(out_size * (1.0 - 2 * pad_ratio)))
    scale = min(inner / max(w, 1), inner / max(h, 1))
    nw = max(1, int(round(w * scale)))
    nh = max(1, int(round(h * scale)))
    resized = im.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (out_size, out_size), (0, 0, 0, 0))
    px = (out_size - nw) // 2
    py = out_size - nh - int(round(out_size * pad_ratio)) if align_bottom else (out_size - nh) // 2
    canvas.alpha_composite(resized, (px, py))
    return canvas


def fit_canvas_bottom(im: Image.Image, out_w: int, out_h: int, pad_x: int = 8, pad_top: int = 6) -> Image.Image:
    bbox = im.getbbox()
    if bbox:
        im = im.crop(bbox)
    w, h = im.size
    scale = min((out_w - 2 * pad_x) / max(w, 1), (out_h - pad_top) / max(h, 1))
    nw = max(1, int(round(w * scale)))
    nh = max(1, int(round(h * scale)))
    resized = im.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (out_w, out_h), (0, 0, 0, 0))
    px = (out_w - nw) // 2
    py = out_h - nh
    canvas.alpha_composite(resized, (px, py))
    return canvas


def make_outline(im: Image.Image, size: int) -> Image.Image:
    """Create a white silhouette outline icon matching BaseLib/StS2 relic_outline style."""
    alpha = im.split()[3]
    # Slightly dilate alpha via MaxFilter and blur slightly for smooth halo
    dilated = alpha.filter(ImageFilter.MaxFilter(5))
    inner = alpha.filter(ImageFilter.MinFilter(3))
    ring = np.clip(np.array(dilated, dtype=np.int16) - np.array(inner, dtype=np.int16), 0, 255).astype(np.uint8)
    outline_alpha = Image.fromarray(ring, mode="L").filter(ImageFilter.GaussianBlur(0.8))
    outline = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    outline.putalpha(outline_alpha)
    return outline


def make_energy_orb(size: int) -> Image.Image:
    """Draw a clean glowing cyan wind orb for StSValoMod energy icon."""
    ss = 4
    s = size * ss
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    cx = cy = s // 2
    r_outer = int(s * 0.44)
    # Soft outer glow
    for step in range(8, 0, -1):
        r = int(r_outer + step * (s * 0.015))
        a = int(18 * (9 - step) / 8)
        draw.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(56, 189, 248, a))
    # Main rim & core
    draw.ellipse((cx - r_outer, cy - r_outer, cx + r_outer, cy + r_outer), fill=(15, 36, 56, 255), outline=(125, 211, 252, 255), width=max(2, s // 22))
    r_mid = int(s * 0.34)
    draw.ellipse((cx - r_mid, cy - r_mid, cx + r_mid, cy + r_mid), fill=(14, 165, 233, 255))
    # Inner bright wind core
    r_core = int(s * 0.22)
    draw.ellipse((cx - r_core, cy - r_core, cx + r_core, cy + r_core), fill=(186, 230, 253, 255))
    # Stylized swirling arcs
    arc_box = (cx - int(s * 0.30), cy - int(s * 0.30), cx + int(s * 0.30), cy + int(s * 0.30))
    draw.arc(arc_box, start=200, end=330, fill=(255, 255, 255, 240), width=max(2, s // 18))
    draw.arc(arc_box, start=20, end=140, fill=(224, 242, 254, 210), width=max(2, s // 22))
    return img.resize((size, size), Image.Resampling.LANCZOS)


def make_buy_card_from_icon(icon_rgba: Image.Image, bg_color: tuple[int, int, int], glow_color: tuple[int, int, int], mirror: bool = False) -> Image.Image:
    w, h = 500, 380
    base = Image.new("RGBA", (w, h), (*bg_color, 255))
    # Radial glow behind icon
    yy, xx = np.mgrid[0:h, 0:w]
    dist = np.sqrt(((xx - w / 2) / (w * 0.45)) ** 2 + ((yy - h / 2) / (h * 0.50)) ** 2)
    glow = np.clip(1.0 - dist, 0.0, 1.0) ** 1.8
    glow_layer = np.zeros((h, w, 4), dtype=np.uint8)
    glow_layer[..., 0] = glow_color[0]
    glow_layer[..., 1] = glow_color[1]
    glow_layer[..., 2] = glow_color[2]
    glow_layer[..., 3] = (glow * 145).astype(np.uint8)
    base.alpha_composite(Image.fromarray(glow_layer, mode="RGBA"))

    src = ImageOps.mirror(icon_rgba) if mirror else icon_rgba
    bbox = src.getbbox()
    if bbox:
        src = src.crop(bbox)
    scale = min(w * 0.78 / max(src.width, 1), h * 0.78 / max(src.height, 1))
    sw = max(1, int(round(src.width * scale)))
    sh = max(1, int(round(src.height * scale)))
    resized = src.resize((sw, sh), Image.Resampling.LANCZOS)
    base.alpha_composite(resized, ((w - sw) // 2, (h - sh) // 2))
    return base.convert("RGB")


def save_card(slug: str, im: Image.Image) -> None:
    big = center_crop_ratio(im.convert("RGB"), 500, 380)
    big.save(CARD_BIG_DIR / f"{slug}.png", "PNG")
    small = big.resize((250, 190), Image.Resampling.LANCZOS)
    small.save(CARD_DIR / f"{slug}.png", "PNG")


def save_relic(slug: str, im_rgba: Image.Image) -> None:
    big = trim_and_pad_square(im_rgba, 256, pad_ratio=0.06)
    big.save(RELIC_BIG_DIR / f"{slug}.png", "PNG")
    small = big.resize((128, 128), Image.Resampling.LANCZOS)
    small.save(RELIC_DIR / f"{slug}.png", "PNG")
    outline = make_outline(small, 128)
    outline.save(RELIC_DIR / f"{slug}_outline.png", "PNG")


def save_power(slug: str, im_rgba: Image.Image) -> None:
    big = trim_and_pad_square(im_rgba, 256, pad_ratio=0.05)
    big.save(POWER_BIG_DIR / f"{slug}.png", "PNG")
    small = big.resize((64, 64), Image.Resampling.LANCZOS)
    small.save(POWER_DIR / f"{slug}.png", "PNG")


def slice_icons_sheet(path: Path) -> dict[tuple[int, int], Image.Image]:
    """Slice 4x4 icons sheet cleanly using equal quadrants (icons sit in wide dark gutters)."""
    im = Image.open(path).convert("RGB")
    w, h = im.size
    cw, ch = w / 4.0, h / 4.0
    cells: dict[tuple[int, int], Image.Image] = {}
    for r in range(4):
        for c in range(4):
            # Add tiny inner margin to avoid touching adjacent cell divider pixels
            x0 = int(round(c * cw)) + 6
            y0 = int(round(r * ch)) + 6
            x1 = int(round((c + 1) * cw)) - 6
            y1 = int(round((r + 1) * ch)) - 6
            cell = im.crop((x0, y0, x1, y1))
            rgba = flood_fill_transparent(cell, dist_hard=24.0, dist_soft=44.0, seed_mode="borders")
            cells[(r, c)] = rgba
    return cells


def slice_expansion() -> None:
    # Dashes skip draft portraits replaced by the two character sheets.
    sheets = [
        (3, 4, """
            suppressing_shot - delayed_kunai -
            crossfire_sweep quick_reload mist_screen tactical_spend
            follow_through_blade - thick_smoke thrifty_mindset
        """),
        (3, 4, """
            twin_fang - wind_cut blade_toss
            - - credit_spike airborne_reload
            shatter_shot - blade_barrage -
        """),
        (3, 4, """
            - long_range_sight - -
            - - gale_momentum focus_sight
            veil_of_mist - piercing_round wind_echo
        """),
        (3, 4, """
            executioners_edge - full_buy_blitz -
            - knife_tempest zero_delay -
            - - bounty_contract heavy_impact
        """),
        (2, 3, """
            - - -
            final_spark - operator_shot
        """),
        (2, 2, """
            buy_eco_card buy_sheriff_card
            buy_vandal_card buy_operator_card
        """),
        (3, 4, """
            breach_strike stepping_up focused_aim high_ground_shot
            smoke_feint entry_signal silent_glide ult_focus
            vandal_burst tailwind_prep gale_push sharp_recovery
        """),
        (3, 4, """
            spare_blade_stance gale_flurry cloud_cover deadly_precision
            storm_dive perfect_angle drop_the_guard all_or_nothing
            breach_tempo phantom_step storm_ascension gale_overdrive
        """),
    ]
    for number, (rows, cols, names) in enumerate(sheets, start=1):
        cells = slice_card_sheet(RAW_DIR / f"expansion_{number}.png", rows, cols, threshold=24)
        for slug, cell in zip(names.split(), cells.values(), strict=True):
            if slug == "-":
                continue
            # Most faces on the square character sheets are near the top edge.
            if number in (7, 8) and slug not in {
                "focused_aim", "gale_flurry", "storm_dive", "perfect_angle", "gale_overdrive"
            }:
                cell = cell.crop((0, 0, cell.width, round(cell.width * 380 / 500)))
            save_card(slug, cell)

    icons = Image.open(RAW_DIR / "expansion_icons.png")
    if icons.size != (1448, 1086) or icons.mode != "RGBA":
        raise ValueError("Expected a 1448x1086 RGBA expansion icon sheet")
    # Transparent gutters on this sheet sit slightly above the nominal row boundaries.
    xs = (0, 362, 716, 1075, icons.width)
    ys = (0, 356, 704, icons.height)
    names = (
        "galewalkers_crest", "delayed_kunai_power", "spare_blade_power", "gale_momentum_power",
        "focus_sight_power", "veil_of_mist_power", "all_or_nothing_power", "bounty_contract_power",
        "heavy_impact_power", "breach_tempo_power", "phantom_step_power", "storm_ascension_power",
    )
    for index, slug in enumerate(names):
        row, col = divmod(index, 4)
        icon = icons.crop((xs[col], ys[row], xs[col + 1], ys[row + 1]))
        if index == 0:
            save_relic(slug, icon)
        else:
            save_power(slug, icon)


def main() -> None:
    ensure_dirs()

    # 1. Character portrait & UI sprites
    jett_raw = Image.open(RAW_DIR / "jett_character.png").convert("RGB")
    jett_rgba = flood_fill_transparent(jett_raw, dist_hard=5.0, dist_soft=14.0, seed_mode="top_sides")

    # Combat, rest site, and merchant sprites (must have distinct paths so BaseLib NodeFactory does not overwrite registrations)
    jett_combat = fit_canvas_bottom(jett_rgba, 260, 280, pad_x=8, pad_top=6)
    jett_combat.save(CHARUI_DIR / "jett_combat.png", "PNG")
    jett_combat.save(CHARUI_DIR / "jett_rest_site.png", "PNG")
    jett_combat.save(CHARUI_DIR / "jett_merchant.png", "PNG")

    # The two vertical selection portraits are standalone assets.
    # Character icon & map marker (transparent head/shoulders crop)
    icon_crop = zoom_crop(jett_rgba, zoom=1.45, shift_x=-0.08, shift_y=-0.16)
    char_icon = trim_and_pad_square(icon_crop, 64, pad_ratio=0.04)
    char_icon.save(CHARUI_DIR / "character_icon_jett.png", "PNG")
    char_icon.save(CHARUI_DIR / "map_marker_jett.png", "PNG")

    # Energy orb icons
    make_energy_orb(48).save(CHARUI_DIR / "big_energy.png", "PNG")
    make_energy_orb(24).save(CHARUI_DIR / "text_energy.png", "PNG")

    # Mod image (256x256)
    mod_img = Image.new("RGBA", (256, 256), (14, 24, 38, 255))
    mod_fg = zoom_crop(jett_rgba, zoom=1.05)
    mod_fg = trim_and_pad_square(mod_fg, 256, pad_ratio=0.02, align_bottom=True)
    mod_img.alpha_composite(mod_fg)
    mod_img.convert("RGB").save(MOD_DIR / "mod_image.png", "PNG")

    # 2. Slice card & icon sheets
    s1 = slice_card_sheet(RAW_DIR / "cards_sheet_1.png")
    s2 = slice_card_sheet(RAW_DIR / "cards_sheet_2.png")
    s3 = slice_card_sheet(RAW_DIR / "cards_sheet_3.png")
    icons = slice_icons_sheet(RAW_DIR / "icons_sheet.png")

    # Composite smoke_and_dash = Cloudburst smoke blended with Tailwind dash
    smoke_dash = Image.blend(
        center_crop_ratio(s1[(0, 1)], 500, 380),
        center_crop_ratio(s1[(0, 0)], 500, 380),
        0.52,
    )

    card_art: dict[str, Image.Image] = {
        # Basic (4)
        "jett_strike": s2[(2, 2)],
        "jett_defend": s2[(2, 3)],
        "tailwind": s1[(0, 0)],
        "cloudburst": s1[(0, 1)],
        # Tokens (Operator Shot is on the expansion sheet)
        "kunai": s2[(0, 0)],
        "blade_storm": s2[(0, 1)],
        # Common (12)
        "updraft": s1[(0, 2)],
        "quick_kunai": s2[(0, 2)],
        "jump_peek": s3[(0, 0)],
        "dash_in": s3[(0, 1)],
        "curve_smoke": tint_image(ImageOps.mirror(s1[(0, 1)]), (56, 189, 248), 0.18),
        "flick_shot": s3[(0, 2)],
        "aerial_slash": s2[(2, 0)],
        "knife_pouch": s2[(0, 3)],
        "drift": s1[(0, 3)],
        "jiggle_peek": s1[(1, 3)],
        "burst_tap": s3[(0, 3)],
        "ult_orb_pickup": s3[(2, 2)],
        # Uncommon (13)
        "fan_the_blades": s2[(1, 0)],
        "honed_blades": s2[(1, 1)],
        "wind_riding": s1[(1, 0)],
        "headshot_angle": s3[(1, 0)],
        "smoke_and_dash": smoke_dash,
        "reposition": s1[(1, 2)],
        "eco_hunter": s3[(1, 3)],
        "gale_force": s2[(2, 1)],
        "slipstream": s1[(2, 1)],
        "break_the_line": s3[(1, 2)],
        "marshal_quickscope": s3[(1, 1)],
        "second_wind": s1[(2, 0)],
        "kunai_rain": s2[(1, 2)],
        # Rare (7)
        "ace_clutch": s3[(2, 0)],
        "eye_of_the_storm": s1[(1, 1)],
        "radiant_reflex": s1[(2, 2)],
        "unlimited_blades": s2[(1, 3)],
        "jett_diff": s3[(2, 1)],
        "sky_high": s1[(2, 3)],
        "buy_for_team": s3[(2, 3)],
        # Fallback
        "card": s1[(1, 1)],
    }

    for slug, img in card_art.items():
        save_card(slug, img)

    # 3. Relics (5)
    relic_art: dict[str, Image.Image] = {
        "windwalkers_crest": icons[(0, 0)],
        "spare_kunai_holster": icons[(0, 1)],
        "updraft_boots": icons[(0, 2)],
        "radiant_gun_buddy": icons[(0, 3)],
        "unleashed_gale": icons[(1, 0)],
    }
    for slug, img in relic_art.items():
        save_relic(slug, img)

    # 4. Powers (20)
    rifle = icons[(3, 2)]
    power_art: dict[str, Image.Image] = {
        "airborne_power": icons[(1, 1)],
        "ult_charge_power": icons[(1, 2)],
        "duelist_entry_power": icons[(1, 3)],
        "blade_storm_stance_power": icons[(2, 0)],
        "honed_blades_power": icons[(2, 1)],
        "wind_riding_power": icons[(2, 2)],
        "slipstream_power": icons[(2, 3)],
        "eye_of_the_storm_power": icons[(3, 0)],
        "jett_diff_power": icons[(3, 1)],
        "drift_turn_power": icons[(3, 3)],
        # Derived distinct power icons
        "valo_economy_power": icons[(0, 3)],
        "tailwind_boost_power": tint_image(icons[(1, 3)], (186, 230, 253), 0.30),
        "temp_attack_bonus_power": tint_image(icons[(3, 1)], (251, 146, 60), 0.32),
        "kunai_turn_bonus_power": tint_image(icons[(2, 1)], (250, 204, 21), 0.28),
        # 6 weapon powers
        "eco_weapon_power": tint_image(rifle, (74, 222, 128), 0.28),
        "sheriff_weapon_power": tint_image(rifle, (251, 191, 36), 0.30),
        "spectre_weapon_power": tint_image(rifle, (56, 189, 248), 0.28),
        "vandal_weapon_power": tint_image(rifle, (249, 115, 22), 0.34),
        "phantom_weapon_power": tint_image(ImageOps.mirror(rifle), (168, 85, 247), 0.34),
        "operator_weapon_power": tint_image(rifle, (59, 130, 246), 0.34),
    }
    for slug, img in power_art.items():
        save_power(slug, img)

    # Also update fallback power.png and relic.png so nothing falls back to blank template art
    save_power("power", icons[(1, 1)])
    save_relic("relic", icons[(0, 0)])

    slice_expansion()
    for slug in ("skyveil", "celestial_blade_dance"):
        with Image.open(RAW_DIR / f"{slug}.png") as art:
            save_card(slug, art)

    # 5. Completeness assertions against localization keys
    def loc_slugs(kind: str) -> set[str]:
        data = json.loads((MOD_DIR / "localization" / "eng" / f"{kind}.json").read_text(encoding="utf-8"))
        return {k.split(".")[0].replace("STSVALOMOD-", "").lower() for k in data}

    expected_cards = loc_slugs("cards") - {"buy_menu"}
    expected_relics = loc_slugs("relics")
    expected_powers = loc_slugs("powers")

    missing: list[str] = []
    for slug in sorted(expected_cards):
        for p in (CARD_DIR / f"{slug}.png", CARD_BIG_DIR / f"{slug}.png"):
            if not p.exists():
                missing.append(str(p))
    for slug in sorted(expected_relics):
        for p in (RELIC_DIR / f"{slug}.png", RELIC_DIR / f"{slug}_outline.png", RELIC_BIG_DIR / f"{slug}.png"):
            if not p.exists():
                missing.append(str(p))
    for slug in sorted(expected_powers):
        for p in (POWER_DIR / f"{slug}.png", POWER_BIG_DIR / f"{slug}.png"):
            if not p.exists():
                missing.append(str(p))
    for p in (
        CHARUI_DIR / "jett_combat.png",
        CHARUI_DIR / "jett_rest_site.png",
        CHARUI_DIR / "jett_merchant.png",
        CHARUI_DIR / "char_select_jett.png",
        CHARUI_DIR / "char_select_jett_locked.png",
        CHARUI_DIR / "character_icon_jett.png",
        CHARUI_DIR / "map_marker_jett.png",
        CHARUI_DIR / "big_energy.png",
        CHARUI_DIR / "text_energy.png",
        MOD_DIR / "mod_image.png",
    ):
        if not p.exists():
            missing.append(str(p))

    if missing:
        raise SystemExit(f"Missing generated assets:\n" + "\n".join(missing))

    print(
        f"OK: sliced {len(expected_cards)} cards (+fallback), {len(expected_relics)} relics (+outlines), "
        f"{len(expected_powers)} powers, and 8 UI/mod images."
    )


if __name__ == "__main__":
    main()
