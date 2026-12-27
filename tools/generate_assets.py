#!/usr/bin/env python3
"""Deterministic Among Us-style 2D Christmas PNG asset generator.

Generates all 9 sprites under themes/christmas/assets/ with:
- RGBA color mode and genuine transparent background (alpha == 0)
- Crisp opaque interiors (alpha == 255) and premultiplied-alpha downsampling
- Bold #1B1F2A outlines (4-6px final thickness)
- Flat 2-tone cell shading with crisp highlight/shadow bands
- Power-of-two dimensions (<= 512x512)
"""

from __future__ import annotations

import math
from pathlib import Path
from typing import Iterable, Sequence, Tuple

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

REPO_ROOT = Path(__file__).resolve().parent.parent
ASSETS_DIR = REPO_ROOT / "themes" / "christmas" / "assets"

OUTLINE = (27, 31, 42, 255)  # #1B1F2A
WHITE = (255, 255, 255, 255)
TRANSPARENT = (0, 0, 0, 0)

SS = 4  # 4x supersampling for clean anti-aliased outlines and curves


def new_canvas(width: int, height: int) -> Image.Image:
    return Image.new("RGBA", (width * SS, height * SS), TRANSPARENT)


def downsample(img: Image.Image, target_w: int, target_h: int) -> Image.Image:
    """Premultiplied-alpha Lanczos downsample to avoid dark/light edge fringing."""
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
    # Snap near-zero alpha to 0 and near-opaque alpha to 255 for clean sprite edges
    out_a = np.where(out_a < 0.02, 0.0, out_a)
    out_a = np.where(out_a > 0.98, 1.0, out_a)
    final = np.concatenate([np.clip(out_rgb, 0.0, 1.0), np.clip(out_a, 0.0, 1.0)], axis=-1)
    return Image.fromarray(np.clip(final * 255.0 + 0.5, 0, 255).astype(np.uint8), mode="RGBA")


def save_asset(img: Image.Image, filename: str, target_w: int, target_h: int) -> None:
    ASSETS_DIR.mkdir(parents=True, exist_ok=True)
    final = downsample(img, target_w, target_h)
    out_path = ASSETS_DIR / filename
    final.save(out_path, format="PNG", optimize=True)


def clip_and_composite(base_layer: Image.Image, overlay: Image.Image) -> Image.Image:
    """Alpha-composite overlay onto base_layer, clipped strictly to base_layer's alpha."""
    clipped = overlay.copy()
    clipped_alpha = ImageChops.multiply(overlay.getchannel("A"), base_layer.getchannel("A"))
    clipped.putalpha(clipped_alpha)
    out = base_layer.copy()
    out.alpha_composite(clipped)
    return out


def add_outline_to_layer(layer: Image.Image, radius_px: float, outline_color: Tuple[int, int, int, int] = OUTLINE) -> Image.Image:
    """Create a crisp uniform thick circular dark outline behind an RGBA shape layer."""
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

    # Build circular disk kernel of radius_px
    ky, kx = np.ogrid[-r : r + 1, -r : r + 1]
    dist = np.sqrt(kx * kx + ky * ky)
    # Soft 1px edge on the disk kernel for smooth supersampled outline
    kernel = np.clip(radius_px + 0.5 - dist, 0.0, 1.0).astype(np.float32)
    kh, kw = kernel.shape

    fh = 1 << (sh + kh - 1).bit_length()
    fw = 1 << (sw + kw - 1).bit_length()

    f_alpha = np.fft.rfft2(sub_alpha, s=(fh, fw))
    f_kern = np.fft.rfft2(kernel, s=(fh, fw))
    conv = np.fft.irfft2(f_alpha * f_kern, s=(fh, fw))[r : r + sh, r : r + sw]

    dilated_sub = np.clip(conv, 0.0, 1.0)
    dilated_u8 = np.clip(dilated_sub * 255.0 + 0.5, 0, 255).astype(np.uint8)

    outline_sub = Image.new("RGBA", (sw, sh), outline_color)
    outline_sub.putalpha(Image.fromarray(dilated_u8, mode="L"))

    outline_img = Image.new("RGBA", layer.size, TRANSPARENT)
    outline_img.paste(outline_sub, (x0, y0))
    outline_img.alpha_composite(layer)
    return outline_img


def draw_circle(draw: ImageDraw.ImageDraw, cx: float, cy: float, r: float, fill: Tuple[int, int, int, int], outline=None, width: float = 0) -> None:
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
) -> list[Tuple[float, float]]:
    pts = []
    for i in range(points * 2):
        r = outer_r if i % 2 == 0 else inner_r
        ang = math.radians(rotation_deg + i * (180.0 / points))
        pts.append((cx + r * math.cos(ang), cy + r * math.sin(ang)))
    draw.polygon(pts, fill=fill)
    return pts


def draw_round_rect(
    draw: ImageDraw.ImageDraw,
    box: Tuple[float, float, float, float],
    radius: float,
    fill: Tuple[int, int, int, int],
    outline=None,
    width: float = 0,
) -> None:
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=int(round(width)))


def bezier_point(p0: Tuple[float, float], p1: Tuple[float, float], p2: Tuple[float, float], t: float) -> Tuple[float, float]:
    u = 1.0 - t
    return (
        u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0],
        u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1],
    )


def bezier_tangent(p0: Tuple[float, float], p1: Tuple[float, float], p2: Tuple[float, float], t: float) -> Tuple[float, float]:
    return (
        2 * (1 - t) * (p1[0] - p0[0]) + 2 * t * (p2[0] - p1[0]),
        2 * (1 - t) * (p1[1] - p0[1]) + 2 * t * (p2[1] - p1[1]),
    )


def generate_christmas_tree() -> None:
    """256x256 Among Us-style layered evergreen tree, pivot (0.5, 0.12) => base at y=225."""
    w, h = 256, 256
    base = new_canvas(w, h)
    # Build interior tree shapes first, then apply uniform thick dark outline!
    # Trunk at bottom base: y=195..232 in final coords (base line ~225)
    trunk = new_canvas(w, h)
    td = ImageDraw.Draw(trunk)
    tx0, ty0, tx1, ty1 = 104 * SS, 188 * SS, 152 * SS, 228 * SS
    draw_round_rect(td, (tx0, ty0, tx1, ty1), 10 * SS, (112, 68, 38, 255))
    # Shadow side (right/bottom)
    draw_round_rect(td, (130 * SS, ty0, tx1, ty1), 8 * SS, (78, 44, 22, 255))
    # Highlight stripe (left)
    draw_round_rect(td, (110 * SS, 194 * SS, 120 * SS, 222 * SS), 4 * SS, (148, 96, 58, 255))
    trunk_outlined = add_outline_to_layer(trunk, 5 * SS)
    base.alpha_composite(trunk_outlined)

    # Pine tiers (bottom to top), each a scalloped rounded evergreen silhouette
    tiers = [
        # (top_y, bot_y, top_half_w, bot_half_w, scallops)
        (134, 202, 46, 94, 5),
        (94, 156, 34, 76, 4),
        (58, 114, 22, 58, 3),
        (32, 78, 4, 40, 3),
    ]
    cx = 128 * SS
    dark_pine = (20, 92, 52, 255)
    mid_pine = (36, 146, 80, 255)
    bright_pine = (66, 190, 108, 255)

    for idx, (ty, by, tw, bw, scallops) in enumerate(tiers):
        tier = new_canvas(w, h)
        d = ImageDraw.Draw(tier)
        # Main rounded trapezoid/cone polygon
        ty_s, by_s = ty * SS, by * SS
        tw_s, bw_s = tw * SS, bw * SS
        poly = [
            (cx - tw_s, ty_s),
            (cx + tw_s, ty_s),
            (cx + bw_s, by_s - 10 * SS),
            (cx, by_s + 2 * SS),
            (cx - bw_s, by_s - 10 * SS),
        ]
        d.polygon(poly, fill=mid_pine)
        # Rounded scalloped lobes along the bottom edge for chunky Among Us style
        lobe_r = (bw_s * 2.0) / (scallops * 2.15)
        for i in range(scallops):
            frac = (i + 0.5) / scallops
            lx = (cx - bw_s + lobe_r * 0.65) + frac * (2 * bw_s - lobe_r * 1.3)
            ly = by_s - 10 * SS + (1.0 - abs(frac - 0.5) * 1.6) * 8 * SS
            draw_circle(d, lx, ly, lobe_r, mid_pine)
        if idx == len(tiers) - 1:
            draw_circle(d, cx, ty_s + 4 * SS, 7 * SS, mid_pine)

        # Clip cell-shaded shadow band (bottom/right) & highlight band (upper-left) using tier alpha
        mask = tier.getchannel("A")
        shade = new_canvas(w, h)
        sd = ImageDraw.Draw(shade)
        # Right/bottom shadow wedge
        sd.polygon(
            [
                (cx + tw_s * 0.1, ty_s - 10 * SS),
                (cx + bw_s + 20 * SS, ty_s),
                (cx + bw_s + 20 * SS, by_s + 25 * SS),
                (cx - bw_s - 20 * SS, by_s + 25 * SS),
                (cx - bw_s * 0.25, by_s - 4 * SS),
                (cx + tw_s * 0.35, ty_s + (by_s - ty_s) * 0.35),
            ],
            fill=dark_pine,
        )
        # Left/top crisp highlight band
        sd.polygon(
            [
                (cx - tw_s - 12 * SS, ty_s - 6 * SS),
                (cx + tw_s * 0.05, ty_s - 6 * SS),
                (cx - bw_s * 0.2, by_s - 18 * SS),
                (cx - bw_s - 12 * SS, by_s - 12 * SS),
            ],
            fill=bright_pine,
        )
        tier_shaded = clip_and_composite(tier, shade)

        # Garland ribbons on lower 3 tiers
        if idx < 3:
            garland = new_canvas(w, h)
            gd = ImageDraw.Draw(garland)
            p0 = (cx - bw_s * 0.72, ty_s + (by_s - ty_s) * 0.42)
            p1 = (cx, ty_s + (by_s - ty_s) * 0.82)
            p2 = (cx + bw_s * 0.75, ty_s + (by_s - ty_s) * 0.32)
            pts = [bezier_point(p0, p1, p2, t / 24.0) for t in range(25)]
            gd.line(pts, fill=OUTLINE, width=10 * SS, joint="curve")
            gd.line(pts, fill=(247, 198, 49, 255), width=6 * SS, joint="curve")
            # Highlight beads along garland
            for t_i in range(2, 23, 4):
                bx, by_pt = pts[t_i]
                draw_circle(gd, bx, by_pt - 1 * SS, 2.2 * SS, (255, 240, 165, 255))
            tier_shaded = clip_and_composite(tier_shaded, garland)

        tier_outlined = add_outline_to_layer(tier_shaded, 5 * SS)
        base.alpha_composite(tier_outlined)

    # Ornaments on top of tiers
    ornaments = [
        (104, 86, 7.5, (230, 57, 70, 255), (170, 30, 42, 255)),     # Red
        (146, 94, 7.5, (56, 189, 248, 255), (24, 128, 188, 255)),   # Cyan
        (88, 126, 8.5, (255, 209, 102, 255), (217, 155, 22, 255)),  # Gold
        (132, 134, 8.5, (230, 57, 70, 255), (170, 30, 42, 255)),    # Red
        (166, 128, 8.0, (255, 209, 102, 255), (217, 155, 22, 255)), # Gold
        (72, 174, 9.0, (56, 189, 248, 255), (24, 128, 188, 255)),   # Cyan
        (114, 180, 9.5, (255, 209, 102, 255), (217, 155, 22, 255)), # Gold
        (154, 172, 9.0, (230, 57, 70, 255), (170, 30, 42, 255)),    # Red
        (184, 178, 8.5, (56, 189, 248, 255), (24, 128, 188, 255)),  # Cyan
    ]
    orn_layer = new_canvas(w, h)
    od = ImageDraw.Draw(orn_layer)
    for ox, oy, r, col, shad in ornaments:
        ox_s, oy_s, r_s = ox * SS, oy * SS, r * SS
        draw_circle(od, ox_s, oy_s, r_s + 3.5 * SS, OUTLINE)
        draw_circle(od, ox_s, oy_s, r_s, col)
        # Crescent shadow
        od.pieslice((ox_s - r_s, oy_s - r_s, ox_s + r_s, oy_s + r_s), start=15, end=140, fill=shad)
        draw_circle(od, ox_s - r_s * 0.2, oy_s - r_s * 0.2, r_s * 0.72, col)
        # Glossy white highlight dot
        draw_circle(od, ox_s - r_s * 0.35, oy_s - r_s * 0.35, r_s * 0.26, WHITE)
    base.alpha_composite(orn_layer)

    # Gold star topper
    star = new_canvas(w, h)
    sd = ImageDraw.Draw(star)
    draw_star(sd, cx, 30 * SS, 20 * SS, 9 * SS, 5, (255, 214, 70, 255))
    # Shadow right half of star
    star_mask = star.getchannel("A")
    star_shade = new_canvas(w, h)
    ssd = ImageDraw.Draw(star_shade)
    ssd.rectangle((cx, 0, w * SS, 60 * SS), fill=(224, 154, 24, 255))
    star_shaded = clip_and_composite(star, star_shade)
    # Inner star highlight
    draw_star(ImageDraw.Draw(star_shaded), cx - 1.5 * SS, 29 * SS, 9 * SS, 4 * SS, 5, (255, 245, 180, 255))
    star_outlined = add_outline_to_layer(star_shaded, 4 * SS)
    base.alpha_composite(star_outlined)

    save_asset(base, "christmas_tree.png", w, h)


def generate_string_lights_frame(frame_idx: int) -> None:
    """256x128 curved swag wire with colorful bulbs, cycling lit group across frames 0,1,2."""
    w, h = 256, 128
    canvas = new_canvas(w, h)

    # Cat-like swag curve across 256x128
    p0 = (12 * SS, 26 * SS)
    p1 = (128 * SS, 76 * SS)
    p2 = (244 * SS, 26 * SS)

    wire_layer = new_canvas(w, h)
    wd = ImageDraw.Draw(wire_layer)
    wire_pts = [bezier_point(p0, p1, p2, i / 48.0) for i in range(49)]
    wd.line(wire_pts, fill=OUTLINE, width=6 * SS, joint="curve")
    # Subtle highlight along wire
    wd.line([(x, y - 1 * SS) for x, y in wire_pts], fill=(56, 65, 84, 255), width=2 * SS, joint="curve")
    canvas.alpha_composite(wire_layer)

    bulb_colors = [
        ((239, 68, 68), (153, 27, 27), (255, 160, 160)),     # Red
        ((34, 197, 94), (21, 128, 61), (167, 243, 208)),     # Green
        ((250, 204, 21), (180, 125, 10), (254, 249, 195)),   # Gold
        ((56, 189, 248), (14, 116, 175), (205, 240, 255)),   # Cyan
    ]

    num_bulbs = 7
    glow_layer = new_canvas(w, h)
    gd = ImageDraw.Draw(glow_layer)
    bulbs_layer = new_canvas(w, h)
    bd = ImageDraw.Draw(bulbs_layer)

    for i in range(num_bulbs):
        t = (i + 0.65) / (num_bulbs + 0.3)
        bx, by = bezier_point(p0, p1, p2, t)
        tx, ty = bezier_tangent(p0, p1, p2, t)
        # Normal pointing downward perpendicular to wire
        length = math.hypot(tx, ty)
        nx, ny = -ty / length, tx / length
        if ny < 0:
            nx, ny = -nx, -ny

        base_rgb, dim_rgb, bright_rgb = bulb_colors[i % len(bulb_colors)]
        is_lit = (i % 3) == frame_idx

        # Socket
        sx, sy = bx + nx * 6 * SS, by + ny * 6 * SS
        draw_round_rect(
            bd,
            (sx - 5.5 * SS, sy - 5 * SS, sx + 5.5 * SS, sy + 5 * SS),
            2.5 * SS,
            (58, 66, 86, 255),
            outline=OUTLINE,
            width=3.5 * SS,
        )

        # Bulb center
        cx, cy = bx + nx * 21 * SS, by + ny * 21 * SS
        rx, ry = 10.5 * SS, 14 * SS

        if is_lit:
            # Soft warm halo behind lit bulb
            draw_circle(gd, cx, cy, 26 * SS, (*base_rgb, 115))
            draw_circle(gd, cx, cy, 17 * SS, (*bright_rgb, 165))

        # Bulb body with thick outline
        fill_rgb = base_rgb if is_lit else dim_rgb
        bd.ellipse((cx - rx - 3.5 * SS, cy - ry - 3.5 * SS, cx + rx + 3.5 * SS, cy + ry + 3.5 * SS), fill=OUTLINE)
        bd.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=(*fill_rgb, 255))

        if is_lit:
            # Bright glowing core + white specular
            bd.ellipse((cx - rx * 0.65, cy - ry * 0.65, cx + rx * 0.55, cy + ry * 0.55), fill=(*bright_rgb, 255))
            bd.ellipse((cx - rx * 0.42, cy - ry * 0.52, cx - rx * 0.05, cy - ry * 0.12), fill=WHITE)
        else:
            # Cell-shaded crescent + small specular
            bd.pieslice((cx - rx, cy - ry, cx + rx, cy + ry), start=200, end=330, fill=(*base_rgb, 255))
            bd.ellipse((cx - rx * 0.42, cy - ry * 0.48, cx - rx * 0.16, cy - ry * 0.20), fill=(255, 255, 255, 190))

    glow_blurred = glow_layer.filter(ImageFilter.GaussianBlur(radius=5.5 * SS))
    canvas.alpha_composite(glow_blurred)
    canvas.alpha_composite(bulbs_layer)

    save_asset(canvas, f"string_lights_{frame_idx}.png", w, h)


def draw_gift_box(
    canvas: Image.Image,
    x0: float,
    y0: float,
    x1: float,
    y1: float,
    box_base: Tuple[int, int, int, int],
    box_shadow: Tuple[int, int, int, int],
    ribbon_base: Tuple[int, int, int, int],
    ribbon_shadow: Tuple[int, int, int, int],
) -> None:
    layer = new_canvas(128, 128)
    d = ImageDraw.Draw(layer)
    x0_s, y0_s, x1_s, y1_s = x0 * SS, y0 * SS, x1 * SS, y1 * SS
    bw = x1_s - x0_s
    bh = y1_s - y0_s
    lid_h = max(10 * SS, bh * 0.26)
    cx = (x0_s + x1_s) * 0.5
    rib_w = max(7 * SS, bw * 0.20)

    # Box body (clipped to rounded body mask for clean corners)
    body = new_canvas(128, 128)
    bd = ImageDraw.Draw(body)
    draw_round_rect(bd, (x0_s + 2 * SS, y0_s + lid_h * 0.7, x1_s - 2 * SS, y1_s), 5 * SS, box_base)
    body_mask = body.getchannel("A")
    body_shade = new_canvas(128, 128)
    bsd = ImageDraw.Draw(body_shade)
    bsd.rectangle((cx + bw * 0.12, y0_s + lid_h * 0.7, x1_s - 2 * SS, y1_s), fill=box_shadow)
    bsd.rectangle((x0_s + 2 * SS, y0_s + lid_h * 0.7, x1_s - 2 * SS, y0_s + lid_h * 1.18), fill=box_shadow)
    bsd.rectangle((cx - rib_w * 0.5, y0_s + lid_h * 0.7, cx + rib_w * 0.5, y1_s), fill=ribbon_base)
    bsd.rectangle((cx - rib_w * 0.5, y0_s + lid_h * 0.7, cx + rib_w * 0.5, y0_s + lid_h * 1.15), fill=ribbon_shadow)
    body = clip_and_composite(body, body_shade)
    layer.alpha_composite(body)

    # Lid (clipped to rounded lid mask)
    lid = new_canvas(128, 128)
    ld = ImageDraw.Draw(lid)
    draw_round_rect(ld, (x0_s, y0_s, x1_s, y0_s + lid_h), 4.5 * SS, box_base)
    lid_shade = new_canvas(128, 128)
    lsd = ImageDraw.Draw(lid_shade)
    lsd.rectangle((cx + bw * 0.14, y0_s, x1_s, y0_s + lid_h), fill=box_shadow)
    lsd.rectangle((cx - rib_w * 0.5, y0_s, cx + rib_w * 0.5, y0_s + lid_h), fill=ribbon_base)
    lid = clip_and_composite(lid, lid_shade)
    layer.alpha_composite(lid)

    # Outline separator under lid
    d.line((x0_s, y0_s + lid_h, x1_s, y0_s + lid_h), fill=OUTLINE, width=int(round(3.5 * SS)))

    # Bow loops on top of lid (plush cell-shaded oval loops)
    bow_y = y0_s - 2 * SS
    d.ellipse((cx - rib_w * 1.45, bow_y - 7 * SS, cx - 1 * SS, bow_y + 4 * SS), fill=ribbon_base, outline=OUTLINE, width=int(round(2.5 * SS)))
    d.ellipse((cx + 1 * SS, bow_y - 7 * SS, cx + rib_w * 1.45, bow_y + 4 * SS), fill=ribbon_shadow, outline=OUTLINE, width=int(round(2.5 * SS)))
    draw_circle(d, cx, bow_y - 0.5 * SS, 3.8 * SS, ribbon_base, outline=OUTLINE, width=int(round(2.5 * SS)))

    outlined = add_outline_to_layer(layer, 4 * SS)
    canvas.alpha_composite(outlined)


def generate_wrapped_presents() -> None:
    """128x128 trio of stacked/grouped cell-shaded gift boxes."""
    w, h = 128, 128
    canvas = new_canvas(w, h)

    # Back-left green box with red ribbon
    draw_gift_box(
        canvas,
        14, 34, 66, 102,
        (36, 164, 92, 255), (22, 114, 62, 255),
        (230, 57, 70, 255), (175, 32, 44, 255),
    )
    # Back-right red box with gold ribbon
    draw_gift_box(
        canvas,
        56, 48, 114, 106,
        (230, 57, 70, 255), (176, 33, 45, 255),
        (251, 191, 36, 255), (209, 145, 18, 255),
    )
    # Front-center small blue box with silver/white ribbon
    draw_gift_box(
        canvas,
        36, 70, 82, 112,
        (59, 130, 246, 255), (30, 80, 195, 255),
        (241, 245, 249, 255), (186, 198, 214, 255),
    )

    save_asset(canvas, "wrapped_presents.png", w, h)


def generate_wreath() -> None:
    """128x128 circular evergreen wreath with transparent center hole, red bow & berries."""
    w, h = 128, 128
    canvas = new_canvas(w, h)
    cx, cy = 64 * SS, 64 * SS

    ring = new_canvas(w, h)
    rd = ImageDraw.Draw(ring)

    # Scalloped leafy ring around radius 37*SS with thick donut body
    num_leaves = 18
    for i in range(num_leaves):
        ang = math.radians(i * (360.0 / num_leaves))
        lx = cx + 36 * SS * math.cos(ang)
        ly = cy + 36 * SS * math.sin(ang)
        # Alternate shadow and base green leaves
        col = (24, 114, 62, 255) if i % 2 == 0 else (38, 160, 88, 255)
        draw_circle(rd, lx, ly, 15.5 * SS, col)

    # Highlight ring on upper-left arc
    for i in range(num_leaves):
        ang_deg = i * (360.0 / num_leaves)
        if 185 <= ang_deg <= 325:
            ang = math.radians(ang_deg)
            lx = cx + 35 * SS * math.cos(ang)
            ly = cy + 35 * SS * math.sin(ang)
            draw_circle(rd, lx - 2 * SS, ly - 2 * SS, 9 * SS, (72, 200, 118, 255))

    # Carve genuine transparent inner hole (radius 21*SS)
    hole_mask = Image.new("L", ring.size, 255)
    hd = ImageDraw.Draw(hole_mask)
    hd.ellipse((cx - 21 * SS, cy - 21 * SS, cx + 21 * SS, cy + 21 * SS), fill=0)
    ring_alpha = Image.composite(ring.getchannel("A"), Image.new("L", ring.size, 0), hole_mask)
    ring.putalpha(ring_alpha)

    ring_outlined = add_outline_to_layer(ring, 4 * SS)
    canvas.alpha_composite(ring_outlined)

    # Red holly berries clustered around ring
    berries = [35, 90, 145, 215, 325]
    berry_layer = new_canvas(w, h)
    bd = ImageDraw.Draw(berry_layer)
    for deg in berries:
        ang = math.radians(deg)
        bx = cx + 36 * SS * math.cos(ang)
        by = cy + 36 * SS * math.sin(ang)
        for dx, dy in [(-4 * SS, -2 * SS), (4 * SS, -1 * SS), (0, 4 * SS)]:
            draw_circle(bd, bx + dx, by + dy, 4.2 * SS, OUTLINE)
            draw_circle(bd, bx + dx, by + dy, 2.7 * SS, (230, 50, 66, 255))
            draw_circle(bd, bx + dx - 0.8 * SS, by + dy - 0.8 * SS, 0.9 * SS, WHITE)
    canvas.alpha_composite(berry_layer)

    # Red velvet bow at top-center
    bow = new_canvas(w, h)
    bwd = ImageDraw.Draw(bow)
    by = 25 * SS
    # Ribbon tails
    bwd.polygon([(cx - 4 * SS, by), (cx - 18 * SS, by + 22 * SS), (cx - 8 * SS, by + 18 * SS)], fill=(185, 32, 46, 255))
    bwd.polygon([(cx + 4 * SS, by), (cx + 18 * SS, by + 22 * SS), (cx + 8 * SS, by + 18 * SS)], fill=(185, 32, 46, 255))
    # Left & right loops
    bwd.ellipse((cx - 24 * SS, by - 11 * SS, cx - 2 * SS, by + 8 * SS), fill=(230, 55, 70, 255))
    bwd.ellipse((cx + 2 * SS, by - 11 * SS, cx + 24 * SS, by + 8 * SS), fill=(210, 42, 58, 255))
    # Highlight inside loops
    bwd.ellipse((cx - 20 * SS, by - 7 * SS, cx - 8 * SS, by + 1 * SS), fill=(255, 115, 128, 255))
    # Center knot
    draw_circle(bwd, cx, by, 7 * SS, (235, 62, 76, 255))
    bow_outlined = add_outline_to_layer(bow, 3.5 * SS)
    canvas.alpha_composite(bow_outlined)

    save_asset(canvas, "wreath.png", w, h)


def generate_snowdrift() -> None:
    """256x128 rounded cell-shaded floor snowbank with pale blue shadow rim and flat bottom."""
    w, h = 256, 128
    snow = new_canvas(w, h)
    d = ImageDraw.Draw(snow)

    # Twin-mound snowbank silhouette with flat bottom at y=112
    # Main rounded mounds
    d.ellipse((18 * SS, 52 * SS, 148 * SS, 134 * SS), fill=(238, 247, 255, 255))
    d.ellipse((104 * SS, 62 * SS, 238 * SS, 134 * SS), fill=(238, 247, 255, 255))
    d.ellipse((62 * SS, 42 * SS, 186 * SS, 130 * SS), fill=(238, 247, 255, 255))
    # Flatten bottom below y=110
    d.rectangle((0, 110 * SS, w * SS, h * SS), fill=TRANSPARENT)
    # Soft rounded bottom corners
    draw_round_rect(d, (20 * SS, 94 * SS, 236 * SS, 112 * SS), 9 * SS, (238, 247, 255, 255))

    mask = snow.getchannel("A")
    shade = new_canvas(w, h)
    sd = ImageDraw.Draw(shade)
    # Pale blue shadow rim along bottom/lower curve, then crisp white upper highlight
    sd.rectangle((0, 92 * SS, w * SS, h * SS), fill=(176, 214, 242, 255))
    sd.ellipse((136 * SS, 68 * SS, 246 * SS, 124 * SS), fill=(176, 214, 242, 255))
    sd.ellipse((32 * SS, 48 * SS, 136 * SS, 92 * SS), fill=WHITE)
    sd.ellipse((74 * SS, 42 * SS, 174 * SS, 88 * SS), fill=WHITE)
    sd.ellipse((120 * SS, 62 * SS, 224 * SS, 96 * SS), fill=WHITE)

    snow_shaded = clip_and_composite(snow, shade)
    outlined = add_outline_to_layer(snow_shaded, 5 * SS)
    save_asset(outlined, "snowdrift.png", w, h)


def generate_icicles() -> None:
    """256x128 top snow ledge with hanging jagged cell-shaded icy blue/white icicles."""
    w, h = 256, 128
    ice = new_canvas(w, h)
    d = ImageDraw.Draw(ice)

    # Hanging icicle spikes: (center_x, half_width, tip_y)
    spikes = [
        (28, 12, 74),
        (50, 9, 54),
        (74, 14, 96),
        (98, 10, 62),
        (124, 15, 112),
        (150, 11, 70),
        (174, 14, 94),
        (198, 10, 58),
        (222, 13, 82),
    ]
    ice_base = (182, 230, 252, 255)
    ice_shadow = (112, 196, 242, 255)
    ice_bright = (242, 250, 255, 255)

    for cx, hw, tip_y in spikes:
        cx_s, hw_s, tip_s = cx * SS, hw * SS, tip_y * SS
        top_y = 24 * SS
        d.polygon(
            [
                (cx_s - hw_s, top_y),
                (cx_s + hw_s, top_y),
                (cx_s + 2 * SS, tip_s),
                (cx_s - 2 * SS, tip_s),
            ],
            fill=ice_base,
        )
        # Right half shadow band
        d.polygon(
            [
                (cx_s, top_y),
                (cx_s + hw_s, top_y),
                (cx_s + 2 * SS, tip_s),
                (cx_s, tip_s),
            ],
            fill=ice_shadow,
        )
        # Crisp left glint stripe
        d.polygon(
            [
                (cx_s - hw_s * 0.55, top_y + 4 * SS),
                (cx_s - hw_s * 0.15, top_y + 4 * SS),
                (cx_s - 1 * SS, tip_s - 8 * SS),
            ],
            fill=ice_bright,
        )
        draw_circle(d, cx_s, tip_s - 1 * SS, 2.2 * SS, ice_base)

    # Top snow cap ledge spanning x=12..244, y=10..30
    draw_round_rect(d, (12 * SS, 10 * SS, 244 * SS, 32 * SS), 10 * SS, (238, 248, 255, 255))
    draw_round_rect(d, (16 * SS, 12 * SS, 240 * SS, 22 * SS), 6 * SS, WHITE)

    outlined = add_outline_to_layer(ice, 4.5 * SS)
    save_asset(outlined, "icicles.png", w, h)


def generate_snowflake() -> None:
    """64x64 crisp 6-pointed stylized Among Us-style snowflake."""
    w, h = 64, 64
    flake = new_canvas(w, h)
    d = ImageDraw.Draw(flake)
    cx, cy = 32 * SS, 32 * SS

    # 6 arms with chevron branches
    for i in range(6):
        ang = math.radians(i * 60.0 - 90.0)
        ux, uy = math.cos(ang), math.sin(ang)
        px, py = -uy, ux

        ex, ey = cx + ux * 23 * SS, cy + uy * 23 * SS
        d.line([(cx, cy), (ex, ey)], fill=(235, 248, 255, 255), width=int(round(4.5 * SS)))
        draw_circle(d, ex, ey, 2.4 * SS, WHITE)

        # Chevron V-branches at r=13*SS
        bx, by = cx + ux * 13 * SS, cy + uy * 13 * SS
        for side in (-1, 1):
            tip_x = bx + (ux * 5.5 + px * side * 6.5) * SS
            tip_y = by + (uy * 5.5 + py * side * 6.5) * SS
            d.line([(bx, by), (tip_x, tip_y)], fill=(190, 232, 255, 255), width=int(round(3.5 * SS)))
            draw_circle(d, tip_x, tip_y, 1.8 * SS, WHITE)

    # Center hex hub
    draw_circle(d, cx, cy, 5.5 * SS, WHITE)
    draw_circle(d, cx, cy, 2.5 * SS, (182, 230, 252, 255))

    outlined = add_outline_to_layer(flake, 3 * SS)
    save_asset(outlined, "snowflake.png", w, h)


def generate_garland() -> None:
    """256x128 festive evergreen swag garland with gold ribbon, red berries, and thick outline."""
    w, h = 256, 128
    canvas = new_canvas(w, h)

    p0 = (16 * SS, 30 * SS)
    p1 = (128 * SS, 92 * SS)
    p2 = (240 * SS, 30 * SS)

    boughs = new_canvas(w, h)
    bd = ImageDraw.Draw(boughs)
    steps = 22
    for i in range(steps + 1):
        t = i / steps
        gx, gy = bezier_point(p0, p1, p2, t)
        r = (16.5 + 3.5 * math.sin(t * math.pi)) * SS
        col = (24, 114, 62, 255) if i % 2 == 0 else (38, 158, 86, 255)
        draw_circle(bd, gx, gy, r, col)
        # Upper-left bright pine highlight tuft
        draw_circle(bd, gx - 3 * SS, gy - 4 * SS, r * 0.52, (72, 198, 116, 255))

    boughs_outlined = add_outline_to_layer(boughs, 4.5 * SS)
    canvas.alpha_composite(boughs_outlined)

    # Gold satin ribbon weaving along the swag
    ribbon = new_canvas(w, h)
    rd = ImageDraw.Draw(ribbon)
    pts = [bezier_point(p0, p1, p2, i / 36.0) for i in range(37)]
    wave_pts = [(x, y + math.sin(i * 0.75) * 7 * SS) for i, (x, y) in enumerate(pts)]
    rd.line(wave_pts, fill=OUTLINE, width=10 * SS, joint="curve")
    rd.line(wave_pts, fill=(247, 198, 49, 255), width=6 * SS, joint="curve")
    rd.line([(x, y - 1.5 * SS) for x, y in wave_pts], fill=(255, 240, 165, 255), width=2 * SS, joint="curve")
    canvas.alpha_composite(ribbon)

    # Red holly berries + bows at ends & center
    orn = new_canvas(w, h)
    od = ImageDraw.Draw(orn)
    for frac in (0.2, 0.38, 0.62, 0.8):
        bx, by = bezier_point(p0, p1, p2, frac)
        for dx, dy in [(-4 * SS, -2 * SS), (4 * SS, -1 * SS), (0, 4 * SS)]:
            draw_circle(od, bx + dx, by + dy, 4.2 * SS, OUTLINE)
            draw_circle(od, bx + dx, by + dy, 2.7 * SS, (230, 50, 66, 255))
            draw_circle(od, bx + dx - 0.8 * SS, by + dy - 0.8 * SS, 0.9 * SS, WHITE)
    canvas.alpha_composite(orn)

    # Center red velvet bow
    bow = new_canvas(w, h)
    bwd = ImageDraw.Draw(bow)
    cx, cy = bezier_point(p0, p1, p2, 0.5)
    bwd.polygon([(cx - 3 * SS, cy), (cx - 16 * SS, cy + 20 * SS), (cx - 7 * SS, cy + 16 * SS)], fill=(185, 32, 46, 255))
    bwd.polygon([(cx + 3 * SS, cy), (cx + 16 * SS, cy + 20 * SS), (cx + 7 * SS, cy + 16 * SS)], fill=(185, 32, 46, 255))
    bwd.ellipse((cx - 21 * SS, cy - 10 * SS, cx - 2 * SS, cy + 7 * SS), fill=(230, 55, 70, 255))
    bwd.ellipse((cx + 2 * SS, cy - 10 * SS, cx + 21 * SS, cy + 7 * SS), fill=(210, 42, 58, 255))
    bwd.ellipse((cx - 17 * SS, cy - 6 * SS, cx - 7 * SS, cy + 1 * SS), fill=(255, 115, 128, 255))
    draw_circle(bwd, cx, cy, 6.5 * SS, (235, 62, 76, 255))
    canvas.alpha_composite(add_outline_to_layer(bow, 3.5 * SS))

    save_asset(canvas, "garland.png", w, h)


def generate_frost_patch() -> None:
    """256x128 Among Us-style icy frost/snow floor patch with crisp shading and crystal glints."""
    w, h = 256, 128
    patch = new_canvas(w, h)
    d = ImageDraw.Draw(patch)

    # Organic multi-lobe floor frost silhouette
    base_ice = (222, 242, 255, 255)
    d.ellipse((18 * SS, 34 * SS, 140 * SS, 108 * SS), fill=base_ice)
    d.ellipse((86 * SS, 22 * SS, 210 * SS, 102 * SS), fill=base_ice)
    d.ellipse((142 * SS, 42 * SS, 238 * SS, 106 * SS), fill=base_ice)
    d.ellipse((46 * SS, 50 * SS, 182 * SS, 114 * SS), fill=base_ice)

    shade = new_canvas(w, h)
    sd = ImageDraw.Draw(shade)
    # Cool icy shadow rim on lower-right
    sd.ellipse((62 * SS, 66 * SS, 242 * SS, 122 * SS), fill=(168, 214, 244, 255))
    # Bright snow highlights on upper-left
    sd.ellipse((32 * SS, 40 * SS, 124 * SS, 76 * SS), fill=(246, 252, 255, 255))
    sd.ellipse((100 * SS, 28 * SS, 184 * SS, 66 * SS), fill=WHITE)
    sd.ellipse((158 * SS, 48 * SS, 218 * SS, 74 * SS), fill=(244, 251, 255, 255))
    # Crisp ice crystal sparkle diamonds
    for sx, sy, sr in [(74, 62, 7), (146, 54, 8), (192, 74, 6)]:
        draw_star(sd, sx * SS, sy * SS, sr * SS, sr * 0.35 * SS, 4, (132, 198, 240, 255), rotation_deg=0.0)
        draw_star(sd, (sx - 1) * SS, (sy - 1) * SS, sr * 0.55 * SS, sr * 0.2 * SS, 4, WHITE, rotation_deg=0.0)

    patch_shaded = clip_and_composite(patch, shade)
    outlined = add_outline_to_layer(patch_shaded, 3.5 * SS, OUTLINE)
    save_asset(outlined, "frost_patch.png", w, h)


def generate_ground_shadow() -> None:
    """128x64 soft elliptical 2D contact shadow for grounding standing props on the floor."""
    w, h = 128, 64
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    nx = (xx - (w - 1) * 0.5) / (w * 0.44)
    ny = (yy - (h - 1) * 0.5) / (h * 0.38)
    r = np.sqrt(nx * nx + ny * ny)
    alpha = np.clip(1.0 - r, 0.0, 1.0) ** 1.8 * 0.46
    alpha = np.where(r >= 1.0, 0.0, alpha)

    arr = np.zeros((h, w, 4), dtype=np.uint8)
    arr[..., 0] = 14
    arr[..., 1] = 20
    arr[..., 2] = 36
    arr[..., 3] = np.clip(alpha * 255.0 + 0.5, 0, 255).astype(np.uint8)
    ASSETS_DIR.mkdir(parents=True, exist_ok=True)
    Image.fromarray(arr, mode="RGBA").save(ASSETS_DIR / "ground_shadow.png", format="PNG", optimize=True)


def generate_warm_glow() -> None:
    """128x128 soft warm golden radial 2D light halo for trees, wreaths, and string lights."""
    w, h = 128, 128
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    nx = (xx - (w - 1) * 0.5) / (w * 0.48)
    ny = (yy - (h - 1) * 0.5) / (h * 0.48)
    r = np.sqrt(nx * nx + ny * ny)
    falloff = np.clip(1.0 - r, 0.0, 1.0) ** 2.1
    alpha = np.where(r >= 1.0, 0.0, falloff * 0.52)

    # Warm gold core fading to festive amber
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    arr[..., 0] = 255
    arr[..., 1] = np.clip(235 - r * 55, 160, 255).astype(np.uint8)
    arr[..., 2] = np.clip(165 - r * 95, 55, 200).astype(np.uint8)
    arr[..., 3] = np.clip(alpha * 255.0 + 0.5, 0, 255).astype(np.uint8)
    ASSETS_DIR.mkdir(parents=True, exist_ok=True)
    Image.fromarray(arr, mode="RGBA").save(ASSETS_DIR / "warm_glow.png", format="PNG", optimize=True)


def main() -> None:
    generate_christmas_tree()
    for frame in range(3):
        generate_string_lights_frame(frame)
    generate_wrapped_presents()
    generate_wreath()
    generate_snowdrift()
    generate_icicles()
    generate_snowflake()
    generate_garland()
    generate_frost_patch()
    generate_ground_shadow()
    generate_warm_glow()
    print(f"Generated 13 PNG assets in {ASSETS_DIR}")


if __name__ == "__main__":
    main()
