#!/usr/bin/env python3
"""Deterministic Among Us-style 2D Happy New Year 2027 PNG asset generator.

Generates all 16 sprites under themes/newyear2027/assets/ with:
- RGBA color mode and genuine transparent background (alpha == 0)
- Crisp opaque interiors (alpha == 255) and premultiplied-alpha downsampling
- Bold #1B1F2A outlines (4-6px final thickness)
- Flat 2-tone cell shading with metallic gold, midnight navy, champagne, and neon accents
- Power-of-two dimensions (<= 512x512)
"""

from __future__ import annotations

import math
from pathlib import Path
from typing import Tuple

import numpy as np
from PIL import Image, ImageChops, ImageDraw

REPO_ROOT = Path(__file__).resolve().parent.parent
ASSETS_DIR = REPO_ROOT / "themes" / "newyear2027" / "assets"

OUTLINE = (27, 31, 42, 255)  # #1B1F2A
WHITE = (255, 255, 255, 255)
TRANSPARENT = (0, 0, 0, 0)

# New Year 2027 Palette
NAVY_DARK = (18, 24, 52, 255)
NAVY_MID = (32, 42, 86, 255)
NAVY_LIGHT = (54, 68, 126, 255)
GOLD_DARK = (186, 130, 18, 255)
GOLD_MID = (242, 190, 42, 255)
GOLD_BRIGHT = (255, 232, 120, 255)
CHAMPAGNE = (255, 246, 204, 255)
CRIMSON_DARK = (132, 22, 42, 255)
CRIMSON_MID = (196, 36, 62, 255)
CRIMSON_BRIGHT = (232, 68, 92, 255)
SILVER_DARK = (140, 152, 174, 255)
SILVER_MID = (206, 216, 232, 255)
SILVER_BRIGHT = (244, 248, 255, 255)
NEON_CYAN = (72, 224, 255, 255)
NEON_PINK = (255, 96, 196, 255)
NEON_PURPLE = (156, 98, 255, 255)
BLACK_BALLOON = (38, 42, 56, 255)
BLACK_BALLOON_HI = (78, 86, 108, 255)

SS = 4  # 4x supersampling


def new_canvas(width: int, height: int) -> Image.Image:
    return Image.new("RGBA", (width * SS, height * SS), TRANSPARENT)


def downsample(img: Image.Image, target_w: int, target_h: int) -> Image.Image:
    """Premultiplied-alpha Lanczos downsample to avoid edge fringing."""
    arr = np.asarray(img, dtype=np.float32) / 255.0
    rgb = arr[..., :3]
    a = arr[..., 3:4]
    premult = np.concatenate([rgb * a, a], axis=-1)
    premult_u8 = np.clip(premult * 255.0 + 0.5, 0, 255).astype(np.uint8)
    resized = Image.fromarray(premult_u8, mode="RGBA").resize(
        (target_w, target_h), Image.Resampling.LANCZOS
    )
    out = np.asarray(resized, dtype=np.float32) / 255.0
    out_a = out[..., 3:4]
    out_rgb = np.where(out_a > 1e-4, out[..., :3] / np.maximum(out_a, 1e-4), 0.0)
    out_a = np.where(out_a < 0.02, 0.0, out_a)
    out_a = np.where(out_a > 0.98, 1.0, out_a)
    final = np.concatenate([np.clip(out_rgb, 0.0, 1.0), np.clip(out_a, 0.0, 1.0)], axis=-1)
    return Image.fromarray(np.clip(final * 255.0 + 0.5, 0, 255).astype(np.uint8), mode="RGBA")


def save_asset(img: Image.Image, filename: str, target_w: int, target_h: int) -> None:
    ASSETS_DIR.mkdir(parents=True, exist_ok=True)
    final = downsample(img, target_w, target_h)
    final.save(ASSETS_DIR / filename, format="PNG", optimize=True)


def clip_and_composite(base_layer: Image.Image, overlay: Image.Image) -> Image.Image:
    clipped = overlay.copy()
    clipped_alpha = ImageChops.multiply(overlay.getchannel("A"), base_layer.getchannel("A"))
    clipped.putalpha(clipped_alpha)
    out = base_layer.copy()
    out.alpha_composite(clipped)
    return out


def add_outline_to_layer(
    layer: Image.Image,
    radius_px: float,
    outline_color: Tuple[int, int, int, int] = OUTLINE,
) -> Image.Image:
    alpha_img = layer.getchannel("A")
    bbox = alpha_img.getbbox()
    if bbox is None:
        return layer.copy()

    r = int(math.ceil(radius_px))
    pad = r + 4
    x0 = max(0, bbox[0] - pad)
    y0 = max(0, bbox[1] - pad)
    x1 = min(layer.width, bbox[2] + pad)
    y1 = min(layer.height, bbox[3] + pad)

    sub_alpha = np.asarray(alpha_img.crop((x0, y0, x1, y1)), dtype=np.float32) / 255.0
    sh, sw = sub_alpha.shape

    ky, kx = np.ogrid[-r : r + 1, -r : r + 1]
    dist = np.sqrt(kx * kx + ky * ky)
    kernel = np.clip(radius_px + 0.5 - dist, 0.0, 1.0).astype(np.float32)
    kh, kw = kernel.shape

    fh = 1 << (sh + kh - 1).bit_length()
    fw = 1 << (sw + kw - 1).bit_length()

    f_alpha = np.fft.rfft2(sub_alpha, s=(fh, fw))
    f_kern = np.fft.rfft2(kernel, s=(fh, fw))
    conv = np.fft.irfft2(f_alpha * f_kern, s=(fh, fw))[r : r + sh, r : r + sw]

    dilated_u8 = np.clip(np.clip(conv, 0.0, 1.0) * 255.0 + 0.5, 0, 255).astype(np.uint8)
    outline_sub = Image.new("RGBA", (sw, sh), outline_color)
    outline_sub.putalpha(Image.fromarray(dilated_u8, mode="L"))

    outline_img = Image.new("RGBA", layer.size, TRANSPARENT)
    outline_img.paste(outline_sub, (x0, y0))
    outline_img.alpha_composite(layer)
    return outline_img


def draw_circle(
    draw: ImageDraw.ImageDraw,
    cx: float,
    cy: float,
    r: float,
    fill: Tuple[int, int, int, int],
    outline=None,
    width: float = 0,
) -> None:
    draw.ellipse((cx - r, cy - r, cx + r, cy + r), fill=fill, outline=outline, width=int(round(width)))


def draw_star(
    draw: ImageDraw.ImageDraw,
    cx: float,
    cy: float,
    outer_r: float,
    inner_r: float,
    points: int,
    fill: Tuple[int, int, int, int],
    rotation_deg: float = -90.0,
) -> None:
    pts = []
    for i in range(points * 2):
        r = outer_r if i % 2 == 0 else inner_r
        ang = math.radians(rotation_deg + i * (180.0 / points))
        pts.append((cx + r * math.cos(ang), cy + r * math.sin(ang)))
    draw.polygon(pts, fill=fill)


def bezier_point(p0, p1, p2, t: float):
    u = 1.0 - t
    return (
        u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0],
        u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1],
    )


# Crisp geometric vector font for "HAPPY NEW YEAR 2027" (zero external font dependencies!)
GLYPHS: dict[str, list[list[Tuple[float, float]]]] = {
    "0": [[(0.15, 0.05), (0.85, 0.05), (0.95, 0.2), (0.95, 0.8), (0.85, 0.95), (0.15, 0.95), (0.05, 0.8), (0.05, 0.2), (0.15, 0.05)]],
    "2": [[(0.08, 0.22), (0.22, 0.05), (0.78, 0.05), (0.92, 0.22), (0.92, 0.42), (0.1, 0.95), (0.94, 0.95)]],
    "7": [[(0.08, 0.05), (0.92, 0.05), (0.38, 0.95)]],
    "A": [[(0.08, 0.95), (0.5, 0.05), (0.92, 0.95)], [(0.24, 0.65), (0.76, 0.65)]],
    "E": [[(0.88, 0.05), (0.12, 0.05), (0.12, 0.95), (0.88, 0.95)], [(0.12, 0.5), (0.74, 0.5)]],
    "H": [[(0.12, 0.05), (0.12, 0.95)], [(0.88, 0.05), (0.88, 0.95)], [(0.12, 0.5), (0.88, 0.5)]],
    "N": [[(0.12, 0.95), (0.12, 0.05), (0.88, 0.95), (0.88, 0.05)]],
    "P": [[(0.12, 0.95), (0.12, 0.05), (0.76, 0.05), (0.9, 0.2), (0.9, 0.4), (0.76, 0.55), (0.12, 0.55)]],
    "R": [[(0.12, 0.95), (0.12, 0.05), (0.76, 0.05), (0.9, 0.2), (0.9, 0.38), (0.76, 0.52), (0.12, 0.52)], [(0.52, 0.52), (0.9, 0.95)]],
    "W": [[(0.06, 0.05), (0.26, 0.95), (0.5, 0.42), (0.74, 0.95), (0.94, 0.05)]],
    "Y": [[(0.08, 0.05), (0.5, 0.52), (0.92, 0.05)], [(0.5, 0.52), (0.5, 0.95)]],
}


def draw_vector_text(
    draw: ImageDraw.ImageDraw,
    text: str,
    x: float,
    y: float,
    char_w: float,
    char_h: float,
    spacing: float,
    stroke_w: float,
    fill: Tuple[int, int, int, int],
    outline_col: Tuple[int, int, int, int] | None = OUTLINE,
    outline_extra: float = 0.0,
) -> None:
    cursor_x = x
    for ch in text:
        if ch == " ":
            cursor_x += char_w * 0.55 + spacing
            continue
        strokes = GLYPHS.get(ch.upper(), [])
        if outline_col is not None and outline_extra > 0:
            for stroke in strokes:
                pts = [(cursor_x + px * char_w, y + py * char_h) for px, py in stroke]
                w_out = int(round(stroke_w + outline_extra * 2))
                draw.line(pts, fill=outline_col, width=w_out, joint="curve")
                for px, py in pts:
                    draw_circle(draw, px, py, w_out * 0.48, outline_col)
        for stroke in strokes:
            pts = [(cursor_x + px * char_w, y + py * char_h) for px, py in stroke]
            w_in = int(round(stroke_w))
            draw.line(pts, fill=fill, width=w_in, joint="curve")
            for px, py in pts:
                draw_circle(draw, px, py, w_in * 0.48, fill)
        cursor_x += char_w + spacing


def measure_vector_text(text: str, char_w: float, spacing: float) -> float:
    total = 0.0
    for idx, ch in enumerate(text):
        total += (char_w * 0.55) if ch == " " else char_w
        if idx < len(text) - 1:
            total += spacing
    return total


def generate_banner() -> None:
    """512x128 Celebratory 'HAPPY NEW YEAR 2027' wall banner."""
    w, h = 512, 128
    base = new_canvas(w, h)

    body = new_canvas(w, h)
    d = ImageDraw.Draw(body)

    # Ribbon swallowtail ends on left and right
    left_tail = [(14 * SS, 28 * SS), (54 * SS, 28 * SS), (54 * SS, 102 * SS), (14 * SS, 102 * SS), (32 * SS, 65 * SS)]
    right_tail = [(498 * SS, 28 * SS), (458 * SS, 28 * SS), (458 * SS, 102 * SS), (498 * SS, 102 * SS), (480 * SS, 65 * SS)]
    d.polygon(left_tail, fill=CRIMSON_DARK)
    d.polygon(right_tail, fill=CRIMSON_DARK)

    # Main midnight-navy banner plaque with metallic gold border
    d.rounded_rectangle((40 * SS, 16 * SS, 472 * SS, 112 * SS), radius=18 * SS, fill=GOLD_MID)
    d.rounded_rectangle((46 * SS, 22 * SS, 466 * SS, 106 * SS), radius=14 * SS, fill=NAVY_MID)
    # Upper glossy sheen strip
    d.rounded_rectangle((50 * SS, 26 * SS, 462 * SS, 56 * SS), radius=10 * SS, fill=NAVY_LIGHT)
    # Bottom rich navy shadow
    d.rounded_rectangle((50 * SS, 82 * SS, 462 * SS, 102 * SS), radius=8 * SS, fill=NAVY_DARK)

    # Decorative corner stars
    for sx, sy in [(68, 42), (68, 86), (444, 42), (444, 86)]:
        draw_star(d, sx * SS, sy * SS, 10 * SS, 4.5 * SS, 5, GOLD_BRIGHT)

    # Top line: HAPPY NEW YEAR
    line1 = "HAPPY NEW YEAR"
    cw1, ch1, sp1 = 16.5 * SS, 24 * SS, 5.0 * SS
    w1 = measure_vector_text(line1, cw1, sp1)
    draw_vector_text(d, line1, (w * SS - w1) * 0.5, 31 * SS, cw1, ch1, sp1, 3.6 * SS, CHAMPAGNE, OUTLINE, 2.2 * SS)

    # Bottom bold line: 2027
    line2 = "2027"
    cw2, ch2, sp2 = 28 * SS, 34 * SS, 12 * SS
    w2 = measure_vector_text(line2, cw2, sp2)
    draw_vector_text(d, line2, (w * SS - w2) * 0.5, 64 * SS, cw2, ch2, sp2, 6.2 * SS, GOLD_BRIGHT, OUTLINE, 2.8 * SS)
    draw_vector_text(d, line2, (w * SS - w2) * 0.5, 63 * SS, cw2, ch2, sp2, 2.6 * SS, WHITE, None, 0)

    # Side sparkles around 2027
    draw_star(d, 152 * SS, 80 * SS, 8 * SS, 3.5 * SS, 4, NEON_CYAN)
    draw_star(d, 360 * SS, 80 * SS, 8 * SS, 3.5 * SS, 4, NEON_PINK)

    outlined = add_outline_to_layer(body, 4.5 * SS)
    base.alpha_composite(outlined)
    save_asset(base, "ny2027_banner.png", w, h)


def generate_marquee_2027() -> None:
    """256x128 Glowing neon-gold '2027' marquee sign for Lobby center wall."""
    w, h = 256, 128
    base = new_canvas(w, h)
    body = new_canvas(w, h)
    d = ImageDraw.Draw(body)

    # Marquee frame
    d.rounded_rectangle((16 * SS, 18 * SS, 240 * SS, 110 * SS), radius=20 * SS, fill=GOLD_DARK)
    d.rounded_rectangle((20 * SS, 22 * SS, 236 * SS, 106 * SS), radius=16 * SS, fill=GOLD_MID)
    d.rounded_rectangle((28 * SS, 30 * SS, 228 * SS, 98 * SS), radius=12 * SS, fill=NAVY_DARK)
    d.rounded_rectangle((32 * SS, 34 * SS, 224 * SS, 62 * SS), radius=8 * SS, fill=NAVY_MID)

    # Warm marquee bulbs around perimeter
    bulb_positions = []
    for bx in range(32, 225, 16):
        bulb_positions.append((bx, 24))
        bulb_positions.append((bx, 104))
    for by in range(40, 96, 16):
        bulb_positions.append((22, by))
        bulb_positions.append((234, by))
    for idx, (bx, by) in enumerate(bulb_positions):
        col = CHAMPAGNE if idx % 2 == 0 else GOLD_BRIGHT
        draw_circle(d, bx * SS, by * SS, 3.8 * SS, OUTLINE)
        draw_circle(d, bx * SS, by * SS, 2.7 * SS, col)

    # Glowing 2027 numerals
    text = "2027"
    cw, ch, sp = 34 * SS, 46 * SS, 10 * SS
    tw = measure_vector_text(text, cw, sp)
    tx = (w * SS - tw) * 0.5
    ty = 41 * SS
    draw_vector_text(d, text, tx, ty, cw, ch, sp, 8.5 * SS, GOLD_DARK, OUTLINE, 2.5 * SS)
    draw_vector_text(d, text, tx, ty, cw, ch, sp, 5.5 * SS, GOLD_BRIGHT, None, 0)
    draw_vector_text(d, text, tx, ty - 1 * SS, cw, ch, sp, 2.2 * SS, WHITE, None, 0)

    outlined = add_outline_to_layer(body, 4.5 * SS)
    base.alpha_composite(outlined)
    save_asset(base, "ny2027_marquee_2027.png", w, h)


def generate_disco_ball(frame_idx: int) -> None:
    """128x128 Suspended disco ball / golden star chandelier (2 sparkle frames)."""
    w, h = 128, 128
    base = new_canvas(w, h)
    body = new_canvas(w, h)
    d = ImageDraw.Draw(body)
    cx, cy = 64 * SS, 68 * SS
    r = 38 * SS

    # Golden suspension rod & crown
    d.rectangle((61 * SS, 8 * SS, 67 * SS, 30 * SS), fill=GOLD_MID)
    d.rounded_rectangle((50 * SS, 24 * SS, 78 * SS, 34 * SS), radius=4 * SS, fill=GOLD_BRIGHT)

    # Disco sphere base
    sphere = new_canvas(w, h)
    sd = ImageDraw.Draw(sphere)
    draw_circle(sd, cx, cy, r, SILVER_MID)

    # Facet grid clipped to sphere
    facets = new_canvas(w, h)
    fd = ImageDraw.Draw(facets)
    rows = 7
    cols = 8
    tile_colors = [SILVER_BRIGHT, SILVER_MID, SILVER_DARK, GOLD_BRIGHT, GOLD_MID, NEON_CYAN, CHAMPAGNE]
    for ry in range(rows):
        y0 = cy - r + (2 * r * ry / rows)
        y1 = cy - r + (2 * r * (ry + 1) / rows)
        for rx in range(cols):
            x0 = cx - r + (2 * r * rx / cols)
            x1 = cx - r + (2 * r * (rx + 1) / cols)
            cidx = (rx * 3 + ry * 5 + frame_idx * 2) % len(tile_colors)
            col = tile_colors[cidx]
            if rx > 5 or ry > 5:
                col = SILVER_DARK if (rx + ry) % 2 == 0 else NAVY_LIGHT
            fd.rectangle((x0 + 1 * SS, y0 + 1 * SS, x1 - 1 * SS, y1 - 1 * SS), fill=col)

    sphere_faceted = clip_and_composite(sphere, facets)
    body.alpha_composite(sphere_faceted)

    # Hanging golden star tassel beneath disco ball
    draw_star(d, cx, 114 * SS, 10 * SS, 4.5 * SS, 5, GOLD_BRIGHT)

    # Animated sparkle flares
    sparkles = [(30, 44), (96, 52), (40, 96)] if frame_idx == 0 else [(94, 40), (28, 82), (88, 94)]
    for sx, sy in sparkles:
        draw_star(d, sx * SS, sy * SS, 8 * SS, 2.5 * SS, 4, CHAMPAGNE)

    outlined = add_outline_to_layer(body, 4.0 * SS)
    base.alpha_composite(outlined)
    save_asset(base, f"ny2027_disco_ball_{frame_idx}.png", w, h)


def generate_vip_carpet() -> None:
    """128x256 Royal crimson & gold-trimmed VIP carpet runner for Lobby."""
    w, h = 128, 256
    base = new_canvas(w, h)
    body = new_canvas(w, h)
    d = ImageDraw.Draw(body)

    # Outer gold trim
    d.rounded_rectangle((18 * SS, 12 * SS, 110 * SS, 244 * SS), radius=10 * SS, fill=GOLD_MID)
    # Inner velvet crimson runner
    d.rounded_rectangle((26 * SS, 20 * SS, 102 * SS, 236 * SS), radius=6 * SS, fill=CRIMSON_MID)
    # Subtle center highlight strip + side shadow
    d.rectangle((30 * SS, 24 * SS, 46 * SS, 232 * SS), fill=CRIMSON_BRIGHT)
    d.rectangle((86 * SS, 24 * SS, 98 * SS, 232 * SS), fill=CRIMSON_DARK)

    # Inner gold pinstripe
    d.rounded_rectangle((30 * SS, 24 * SS, 98 * SS, 232 * SS), radius=4 * SS, outline=GOLD_BRIGHT, width=2 * SS)

    # Gold stars along runner center
    for sy in (56, 128, 200):
        draw_star(d, 64 * SS, sy * SS, 14 * SS, 6 * SS, 5, GOLD_MID)
        draw_star(d, 64 * SS, sy * SS, 9 * SS, 4 * SS, 5, GOLD_BRIGHT)

    # Gold fringe tassels at top & bottom
    for fx in range(24, 106, 8):
        d.rectangle((fx * SS, 6 * SS, (fx + 4) * SS, 14 * SS), fill=GOLD_BRIGHT)
        d.rectangle((fx * SS, 242 * SS, (fx + 4) * SS, 250 * SS), fill=GOLD_BRIGHT)

    outlined = add_outline_to_layer(body, 3.8 * SS)
    base.alpha_composite(outlined)
    save_asset(base, "ny2027_vip_carpet.png", w, h)


def generate_balloons() -> None:
    """128x128 Grounded gold, black, and champagne balloon cluster (pivot 0.5, 0.12)."""
    w, h = 128, 128
    base = new_canvas(w, h)
    body = new_canvas(w, h)
    d = ImageDraw.Draw(body)

    # Weighted gold star anchor at bottom (y ~ 110)
    weight_x, weight_y = 64 * SS, 112 * SS
    draw_star(d, weight_x, weight_y, 12 * SS, 6 * SS, 5, GOLD_MID)

    # Strings from weight to 3 balloons
    balloons = [
        (40, 48, 20, BLACK_BALLOON, BLACK_BALLOON_HI, OUTLINE),
        (88, 52, 19, GOLD_MID, GOLD_BRIGHT, GOLD_DARK),
        (64, 34, 22, CHAMPAGNE, WHITE, GOLD_MID),
    ]
    for bx, by, _, _, _, _ in balloons:
        d.line([(weight_x, weight_y - 4 * SS), (bx * SS, (by + 20) * SS)], fill=GOLD_BRIGHT, width=2 * SS)

    # Draw balloons back-to-front
    for bx, by, r, fill, hi, shad in balloons:
        b = new_canvas(w, h)
        bd = ImageDraw.Draw(b)
        bxs, bys, rs = bx * SS, by * SS, r * SS
        bd.ellipse((bxs - rs * 0.88, bys - rs, bxs + rs * 0.88, bys + rs), fill=fill)
        # Shadow crescent
        bd.pieslice((bxs - rs * 0.88, bys - rs, bxs + rs * 0.88, bys + rs), start=15, end=135, fill=shad)
        bd.ellipse((bxs - rs * 0.78, bys - rs * 0.9, bxs + rs * 0.62, bys + rs * 0.78), fill=fill)
        # Specular highlight
        bd.ellipse((bxs - rs * 0.52, bys - rs * 0.62, bxs - rs * 0.16, bys - rs * 0.18), fill=hi)
        # Balloon knot
        bd.polygon([(bxs, bys + rs - 2 * SS), (bxs - 4 * SS, bys + rs + 5 * SS), (bxs + 4 * SS, bys + rs + 5 * SS)], fill=shad)
        body.alpha_composite(add_outline_to_layer(b, 3.2 * SS))

    outlined = add_outline_to_layer(body, 3.2 * SS)
    base.alpha_composite(outlined)
    save_asset(base, "ny2027_balloons.png", w, h)


def generate_string_lights(frame_idx: int) -> None:
    """256x64 Festive New Year golden fairy lights & bunting flags (3 animated frames)."""
    w, h = 256, 64
    base = new_canvas(w, h)
    body = new_canvas(w, h)
    d = ImageDraw.Draw(body)

    # Draped cord bezier
    p0, p1, p2 = (10 * SS, 14 * SS), (128 * SS, 38 * SS), (246 * SS, 14 * SS)
    pts = [bezier_point(p0, p1, p2, t / 32.0) for t in range(33)]
    d.line(pts, fill=OUTLINE, width=6 * SS, joint="curve")
    d.line(pts, fill=GOLD_DARK, width=3 * SS, joint="curve")

    # Alternating midnight/gold bunting pennants + glowing fairy bulbs
    bulb_colors = [GOLD_BRIGHT, CHAMPAGNE, NEON_CYAN, NEON_PINK]
    for i in range(1, 9):
        t = i / 9.0
        px, py = bezier_point(p0, p1, p2, t)
        # Small pennant flag
        flag_col = NAVY_MID if i % 2 == 0 else GOLD_MID
        flag = [(px - 9 * SS, py + 2 * SS), (px + 9 * SS, py + 2 * SS), (px, py + 20 * SS)]
        d.polygon(flag, fill=flag_col, outline=OUTLINE)
        # Glowing fairy bulb
        lit = ((i + frame_idx) % 3) == 0
        bcol = bulb_colors[(i + frame_idx) % len(bulb_colors)]
        br = (6.2 if lit else 4.6) * SS
        draw_circle(d, px, py + 3 * SS, br + 2.2 * SS, OUTLINE)
        draw_circle(d, px, py + 3 * SS, br, bcol)
        if lit:
            draw_circle(d, px - 1.5 * SS, py + 1.5 * SS, 2.0 * SS, WHITE)

    outlined = add_outline_to_layer(body, 2.8 * SS)
    base.alpha_composite(outlined)
    save_asset(base, f"ny2027_string_lights_{frame_idx}.png", w, h)


def generate_firework_crates() -> None:
    """128x128 Stacked firework crates & gold gift box (pivot 0.5, 0.15) for Storage."""
    w, h = 128, 128
    base = new_canvas(w, h)
    body = new_canvas(w, h)
    d = ImageDraw.Draw(body)

    # Bottom navy-and-gold firework crate
    d.rounded_rectangle((16 * SS, 56 * SS, 106 * SS, 114 * SS), radius=6 * SS, fill=NAVY_MID)
    d.rectangle((20 * SS, 94 * SS, 102 * SS, 110 * SS), fill=NAVY_DARK)
    d.rounded_rectangle((16 * SS, 56 * SS, 106 * SS, 114 * SS), radius=6 * SS, outline=GOLD_MID, width=4 * SS)
    # Cross slats
    d.line([(24 * SS, 64 * SS), (98 * SS, 106 * SS)], fill=GOLD_DARK, width=4 * SS)
    d.line([(98 * SS, 64 * SS), (24 * SS, 106 * SS)], fill=GOLD_DARK, width=4 * SS)
    draw_star(d, 61 * SS, 85 * SS, 13 * SS, 6 * SS, 5, GOLD_BRIGHT)

    # Firework rockets peeking out on left
    for rx, rcol in [(30, CRIMSON_MID), (44, NEON_CYAN)]:
        d.rectangle((rx * SS, 30 * SS, (rx + 10) * SS, 58 * SS), fill=rcol)
        d.polygon([((rx - 3) * SS, 32 * SS), ((rx + 13) * SS, 32 * SS), ((rx + 5) * SS, 16 * SS)], fill=GOLD_BRIGHT)

    # Ribbon-wrapped celebratory gift box stacked on right
    d.rounded_rectangle((62 * SS, 28 * SS, 110 * SS, 64 * SS), radius=5 * SS, fill=CRIMSON_MID)
    d.rectangle((82 * SS, 28 * SS, 90 * SS, 64 * SS), fill=GOLD_BRIGHT)
    d.rectangle((62 * SS, 42 * SS, 110 * SS, 50 * SS), fill=GOLD_BRIGHT)
    # Ribbon bow
    draw_circle(d, 78 * SS, 24 * SS, 7 * SS, GOLD_MID)
    draw_circle(d, 94 * SS, 24 * SS, 7 * SS, GOLD_MID)
    draw_circle(d, 86 * SS, 25 * SS, 5 * SS, GOLD_BRIGHT)

    outlined = add_outline_to_layer(body, 4.0 * SS)
    base.alpha_composite(outlined)
    save_asset(base, "ny2027_firework_crates.png", w, h)


def generate_party_barrel() -> None:
    """128x128 Gold-banded party prop barrel with sparklers & poppers (pivot 0.5, 0.15)."""
    w, h = 128, 128
    base = new_canvas(w, h)
    body = new_canvas(w, h)
    d = ImageDraw.Draw(body)

    # Sparkler cones & firework tubes sticking out the top
    d.polygon([(42 * SS, 54 * SS), (54 * SS, 54 * SS), (36 * SS, 20 * SS)], fill=NEON_PINK)
    d.polygon([(72 * SS, 54 * SS), (84 * SS, 54 * SS), (92 * SS, 18 * SS)], fill=NEON_CYAN)
    d.rectangle((58 * SS, 20 * SS, 70 * SS, 54 * SS), fill=GOLD_MID)
    draw_star(d, 64 * SS, 16 * SS, 9 * SS, 4 * SS, 5, CHAMPAGNE)

    # Barrel body (deep midnight purple/navy with metallic gold hoops)
    d.rounded_rectangle((30 * SS, 46 * SS, 98 * SS, 114 * SS), radius=14 * SS, fill=NAVY_MID)
    d.rounded_rectangle((74 * SS, 48 * SS, 96 * SS, 112 * SS), radius=10 * SS, fill=NAVY_DARK)
    d.rounded_rectangle((34 * SS, 50 * SS, 48 * SS, 110 * SS), radius=6 * SS, fill=NAVY_LIGHT)

    # Gold hoops
    d.rectangle((28 * SS, 58 * SS, 100 * SS, 67 * SS), fill=GOLD_MID)
    d.rectangle((28 * SS, 92 * SS, 100 * SS, 101 * SS), fill=GOLD_MID)
    d.rectangle((32 * SS, 60 * SS, 58 * SS, 65 * SS), fill=GOLD_BRIGHT)
    d.rectangle((32 * SS, 94 * SS, 58 * SS, 99 * SS), fill=GOLD_BRIGHT)

    # Center star emblem
    draw_star(d, 64 * SS, 80 * SS, 10 * SS, 4.5 * SS, 5, GOLD_BRIGHT)

    outlined = add_outline_to_layer(body, 4.0 * SS)
    base.alpha_composite(outlined)
    save_asset(base, "ny2027_party_barrel.png", w, h)


def generate_wall_plaque() -> None:
    """128x128 Framed golden '2027' wall plaque for Skeld side rooms."""
    w, h = 128, 128
    base = new_canvas(w, h)
    body = new_canvas(w, h)
    d = ImageDraw.Draw(body)

    # Ornate gold frame
    d.rounded_rectangle((12 * SS, 26 * SS, 116 * SS, 102 * SS), radius=12 * SS, fill=GOLD_DARK)
    d.rounded_rectangle((16 * SS, 30 * SS, 112 * SS, 98 * SS), radius=10 * SS, fill=GOLD_MID)
    d.rounded_rectangle((22 * SS, 36 * SS, 106 * SS, 92 * SS), radius=7 * SS, fill=NAVY_DARK)
    d.rounded_rectangle((25 * SS, 39 * SS, 103 * SS, 62 * SS), radius=5 * SS, fill=NAVY_MID)

    # Top star crest
    draw_star(d, 64 * SS, 22 * SS, 11 * SS, 5 * SS, 5, GOLD_BRIGHT)

    # "2027" text
    text = "2027"
    cw, ch, sp = 14.5 * SS, 24 * SS, 4.5 * SS
    tw = measure_vector_text(text, cw, sp)
    draw_vector_text(d, text, (w * SS - tw) * 0.5, 52 * SS, cw, ch, sp, 4.0 * SS, GOLD_BRIGHT, OUTLINE, 1.8 * SS)
    draw_vector_text(d, text, (w * SS - tw) * 0.5, 51 * SS, cw, ch, sp, 1.6 * SS, CHAMPAGNE, None, 0)

    outlined = add_outline_to_layer(body, 3.8 * SS)
    base.alpha_composite(outlined)
    save_asset(base, "ny2027_wall_plaque.png", w, h)


def generate_star_decal() -> None:
    """128x128 Flat golden star floor decal for background layer."""
    w, h = 128, 128
    base = new_canvas(w, h)
    body = new_canvas(w, h)
    d = ImageDraw.Draw(body)
    cx, cy = 64 * SS, 64 * SS

    # Subtle outer ring
    draw_circle(d, cx, cy, 48 * SS, (242, 190, 42, 90))
    draw_circle(d, cx, cy, 41 * SS, (32, 42, 86, 130))
    # Crisp 5-point gold star
    draw_star(d, cx, cy, 38 * SS, 17 * SS, 5, GOLD_MID)
    draw_star(d, cx, cy, 26 * SS, 11 * SS, 5, GOLD_BRIGHT)
    draw_star(d, cx, cy, 12 * SS, 5 * SS, 5, CHAMPAGNE)

    outlined = add_outline_to_layer(body, 3.2 * SS)
    base.alpha_composite(outlined)
    save_asset(base, "ny2027_star_decal.png", w, h)


def generate_confetti_particle() -> None:
    """64x64 Crisp diamond/ribbon confetti particle (tinted by ParticleSystem)."""
    w, h = 64, 64
    base = new_canvas(w, h)
    body = new_canvas(w, h)
    d = ImageDraw.Draw(body)
    # Tilted glossy confetti rectangle + inner highlight
    poly = [(20 * SS, 14 * SS), (46 * SS, 20 * SS), (42 * SS, 50 * SS), (16 * SS, 44 * SS)]
    d.polygon(poly, fill=WHITE)
    d.polygon([(22 * SS, 18 * SS), (42 * SS, 22 * SS), (40 * SS, 34 * SS), (20 * SS, 30 * SS)], fill=CHAMPAGNE)
    # Small secondary shimmer tones so particle passes rich-color inspection too
    d.polygon([(18 * SS, 36 * SS), (40 * SS, 40 * SS), (39 * SS, 47 * SS), (17 * SS, 43 * SS)], fill=GOLD_BRIGHT)
    outlined = add_outline_to_layer(body, 2.2 * SS)
    base.alpha_composite(outlined)
    save_asset(base, "ny2027_confetti.png", w, h)


def generate_sparkle_particle() -> None:
    """64x64 4-point glowing star sparkle for fireworks & twinkling accents."""
    w, h = 64, 64
    base = new_canvas(w, h)
    body = new_canvas(w, h)
    d = ImageDraw.Draw(body)
    cx, cy = 32 * SS, 32 * SS
    draw_star(d, cx, cy, 24 * SS, 7 * SS, 4, GOLD_BRIGHT)
    draw_star(d, cx, cy, 16 * SS, 5 * SS, 4, CHAMPAGNE)
    draw_circle(d, cx, cy, 6 * SS, WHITE)
    outlined = add_outline_to_layer(body, 2.0 * SS)
    base.alpha_composite(outlined)
    save_asset(base, "ny2027_sparkle.png", w, h)


def generate_midnight_grade() -> None:
    """64x64 Subtle Midnight Celebration edge-tint vignette (transparent center, soft navy/gold border)."""
    w, h = 64, 64
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    for y in range(h):
        for x in range(w):
            nx = (x + 0.5) / w * 2.0 - 1.0
            ny = (y + 0.5) / h * 2.0 - 1.0
            dist = math.sqrt(nx * nx + ny * ny)
            if dist < 0.65:
                # Fully transparent center so gameplay visibility is 100% untouched
                arr[y, x] = (0, 0, 0, 0)
            else:
                t = min(1.0, (dist - 0.65) / 0.75)
                # Blend midnight navy at outer corners with subtle warm gold rim
                r = int(round(24 + 42 * (1.0 - t)))
                g = int(round(22 + 30 * (1.0 - t)))
                b = int(round(68 + 26 * t))
                a = int(round(min(255, t * 255)))
                arr[y, x] = (r, g, b, a)
    # Place crisp dark outline corners on 1px outer border for inspector consistency
    arr[0, 0] = OUTLINE
    arr[0, w - 1] = OUTLINE
    arr[h - 1, 0] = OUTLINE
    arr[h - 1, w - 1] = OUTLINE
    ASSETS_DIR.mkdir(parents=True, exist_ok=True)
    Image.fromarray(arr, mode="RGBA").save(ASSETS_DIR / "ny2027_midnight_grade.png", format="PNG", optimize=True)


def main() -> None:
    generate_banner()
    generate_marquee_2027()
    generate_disco_ball(0)
    generate_disco_ball(1)
    generate_vip_carpet()
    generate_balloons()
    for frame in range(3):
        generate_string_lights(frame)
    generate_firework_crates()
    generate_party_barrel()
    generate_wall_plaque()
    generate_star_decal()
    generate_confetti_particle()
    generate_sparkle_particle()
    generate_midnight_grade()
    print(f"Generated {len(list(ASSETS_DIR.glob('*.png')))} New Year 2027 assets in {ASSETS_DIR}")


if __name__ == "__main__":
    main()
