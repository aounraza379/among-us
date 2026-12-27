#!/usr/bin/env python3
"""Renders honest visual previews directly from themes/christmas/assets/*.png and skeld.json."""

from __future__ import annotations

import json
import random
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

REPO_ROOT = Path(__file__).resolve().parent.parent
ASSETS_DIR = REPO_ROOT / "themes" / "christmas" / "assets"
CONFIG_PATH = REPO_ROOT / "themes" / "christmas" / "skeld.json"
OUT_DIR = REPO_ROOT / "docs" / "previews"


def lerp_color(c1, c2, t):
    return tuple(int(round(a + (b - a) * t)) for a, b in zip(c1, c2))


def hex_to_rgb(h: str):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16))


def tint_rgb(orig, tint, strength):
    multiplied = (orig[0] * tint[0] / 255.0, orig[1] * tint[1] / 255.0, orig[2] * tint[2] / 255.0)
    return lerp_color(orig, multiplied, strength)


def draw_skeld_room_base(w: int, h: int, tint=None, strength: float = 0.0) -> Image.Image:
    """Draws a stylized Skeld Cafeteria floor, walls, and central table."""
    floor_col = (146, 155, 166)
    tile_line = (122, 130, 142)
    wall_top = (92, 102, 114)
    wall_face = (114, 124, 136)
    table_top = (165, 174, 186)
    table_rim = (72, 80, 92)
    outline = (27, 31, 42)

    if tint is not None and strength > 0:
        floor_col = tint_rgb(floor_col, tint, strength)
        tile_line = tint_rgb(tile_line, tint, strength)
        wall_top = tint_rgb(wall_top, tint, strength)
        wall_face = tint_rgb(wall_face, tint, strength)
        table_top = tint_rgb(table_top, tint, strength)
        table_rim = tint_rgb(table_rim, tint, strength)

    img = Image.new("RGBA", (w, h), (*floor_col, 255))
    d = ImageDraw.Draw(img)

    # Floor tiles grid
    step = 64
    for x in range(0, w, step):
        d.line([(x, 110), (x, h)], fill=(*tile_line, 255), width=2)
    for y in range(110, h, step):
        d.line([(0, y), (w, y)], fill=(*tile_line, 255), width=2)

    # Top wall trim & bevel
    d.rectangle([0, 0, w, 58], fill=(*wall_top, 255))
    d.rectangle([0, 58, w, 118], fill=(*wall_face, 255))
    d.line([(0, 58), (w, 58)], fill=(*outline, 255), width=4)
    d.line([(0, 118), (w, 118)], fill=(*outline, 255), width=5)

    # Cafeteria center emergency table
    cx, cy = w // 2, int(h * 0.57)
    rx, ry = 128, 92
    d.ellipse((cx - rx - 6, cy - ry + 14, cx + rx + 6, cy + ry + 26), fill=(24, 30, 44, 110))
    d.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=(*table_rim, 255), outline=(*outline, 255), width=5)
    d.ellipse((cx - rx + 14, cy - ry + 10, cx + rx - 14, cy + ry - 14), fill=(*table_top, 255), outline=(*outline, 255), width=3)
    # Emergency red button glass box (stays crisp un-tinted!)
    d.rounded_rectangle((cx - 32, cy - 26, cx + 32, cy + 16), radius=8, fill=(210, 232, 245, 255), outline=(*outline, 255), width=4)
    d.ellipse((cx - 16, cy - 16, cx + 16, cy + 6), fill=(224, 48, 58, 255), outline=(*outline, 255), width=3)
    return img


def composite_centered(canvas: Image.Image, sprite: Image.Image, x: int, y: int, scale: float = 1.0, alpha_mult: float = 1.0):
    nw = max(1, int(round(sprite.width * scale)))
    nh = max(1, int(round(sprite.height * scale)))
    resized = sprite.resize((nw, nh), Image.Resampling.LANCZOS)
    if alpha_mult < 0.999:
        r, g, b, a = resized.split()
        a = a.point(lambda p: int(round(p * alpha_mult)))
        resized = Image.merge("RGBA", (r, g, b, a))
    canvas.alpha_composite(resized, (x - nw // 2, y - nh // 2))


def render_cafeteria_preview():
    cfg = json.loads(CONFIG_PATH.read_text(encoding="utf-8"))
    atm = cfg.get("atmosphere", {})
    tint = hex_to_rgb(atm.get("mapTintHex", "#CFE4FF"))
    strength = float(atm.get("mapTintStrength", 0.42))
    glow_alpha = float(atm.get("glowIntensity", 0.78))

    sprites = {p.name: Image.open(p).convert("RGBA") for p in ASSETS_DIR.glob("*.png")}

    w, h = 1280, 720
    # Left half = Original Grey Skeld (for direct comparison), Right 70% = Winter Christmas Skeld
    winter = draw_skeld_room_base(w, h, tint=tint, strength=strength)

    # Background frost patches & snowdrift
    composite_centered(winter, sprites["frost_patch.png"], 240, 560, scale=1.05, alpha_mult=0.92)
    composite_centered(winter, sprites["frost_patch.png"], 980, 440, scale=0.95, alpha_mult=0.90)
    composite_centered(winter, sprites["snowdrift.png"], 1040, 610, scale=0.95)

    # Wall garlands, string lights, wreath, icicles + warm glows behind lights
    for lx in (350, 910):
        composite_centered(winter, sprites["warm_glow.png"], lx, 118, scale=2.6, alpha_mult=glow_alpha)
        composite_centered(winter, sprites["string_lights_0.png"], lx, 112, scale=1.05)

    composite_centered(winter, sprites["garland.png"], 135, 114, scale=0.95)
    composite_centered(winter, sprites["garland.png"], 1145, 114, scale=0.95)
    composite_centered(winter, sprites["icicles.png"], 750, 128, scale=0.92)
    composite_centered(winter, sprites["warm_glow.png"], 640, 112, scale=1.8, alpha_mult=glow_alpha * 0.75)
    composite_centered(winter, sprites["wreath.png"], 640, 110, scale=0.92)

    # Standing YSort props with contact shadows + warm tree glow
    tree_x, tree_y = 220, 295
    composite_centered(winter, sprites["ground_shadow.png"], tree_x, tree_y + 108, scale=1.95)
    composite_centered(winter, sprites["warm_glow.png"], tree_x, tree_y - 10, scale=2.7, alpha_mult=glow_alpha)
    composite_centered(winter, sprites["christmas_tree.png"], tree_x, tree_y, scale=1.12)

    pres_x, pres_y = 355, 365
    composite_centered(winter, sprites["ground_shadow.png"], pres_x, pres_y + 44, scale=1.18)
    composite_centered(winter, sprites["wrapped_presents.png"], pres_x, pres_y, scale=0.95)

    # Second tree & presents on right side for cozy balance preview
    pres2_x, pres2_y = 1045, 330
    composite_centered(winter, sprites["ground_shadow.png"], pres2_x, pres2_y + 42, scale=1.12)
    composite_centered(winter, sprites["wrapped_presents.png"], pres2_x, pres2_y, scale=0.88)

    # Falling snow particles (using our actual snowflake.png)
    rng = random.Random(2026)
    flake = sprites["snowflake.png"]
    for _ in range(42):
        fx = rng.randint(20, w - 20)
        fy = rng.randint(20, h - 20)
        fscale = rng.uniform(0.22, 0.48)
        composite_centered(winter, flake, fx, fy, scale=fscale, alpha_mult=0.85)

    # Before/After comparison strip on left 22% so user can immediately see color-grading difference
    original = draw_skeld_room_base(w, h, tint=None, strength=0.0)
    split_x = 270
    # Wait: keep full themed view clean; instead create a side-by-side banner at bottom!
    # Actually let's overlay a clean "BEFORE (Original Grey)" inset at bottom-left corner so main room isn't cut!
    inset_w, inset_h = 280, 158
    inset = original.resize((inset_w, inset_h), Image.Resampling.LANCZOS)
    d = ImageDraw.Draw(winter)
    ix, iy = 24, h - inset_h - 24
    d.rounded_rectangle((ix - 4, iy - 28, ix + inset_w + 4, iy + inset_h + 4), radius=10, fill=(20, 26, 38, 225), outline=(210, 230, 255, 255), width=2)
    winter.paste(inset, (ix, iy))
    d.text((ix + 10, iy - 22), "Original Skeld (Unmodded Grey)", fill=(220, 230, 245, 255))

    # Top-right subtle badge
    d.rounded_rectangle((w - 390, 14, w - 16, 48), radius=8, fill=(20, 26, 38, 210), outline=(207, 228, 255, 220), width=2)
    d.text((w - 376, 24), "AmongUsChristmasTheme v1.1 - Cafeteria Preview", fill=(235, 245, 255, 255))

    OUT_DIR.mkdir(parents=True, exist_ok=True)
    out_path = OUT_DIR / "skeld_cafeteria_preview.png"
    winter.save(out_path, format="PNG", optimize=True)
    print(f"Saved {out_path}")


def render_asset_showcase():
    items = [
        ("christmas_tree.png", "Christmas Tree (256x256)"),
        ("wrapped_presents.png", "Wrapped Presents (128x128)"),
        ("wreath.png", "Wreath (128x128)"),
        ("string_lights_0.png", "String Lights (3-frame anim)"),
        ("garland.png", "Pine Garland (256x128)"),
        ("icicles.png", "Icicles (256x128)"),
        ("snowdrift.png", "Snowdrift (256x128)"),
        ("frost_patch.png", "Frost Floor Patch (256x128)"),
        ("snowflake.png", "Snowflake Particle (64x64)"),
    ]
    cols, rows = 3, 3
    cell_w, cell_h = 340, 230
    canvas = Image.new("RGBA", (cols * cell_w + 40, rows * cell_h + 70), (24, 31, 46, 255))
    d = ImageDraw.Draw(canvas)
    d.text((28, 22), "AmongUsChristmasTheme v1.1 - Actual Generated Sprites (themes/christmas/assets/)", fill=(235, 244, 255, 255))

    for idx, (fname, label) in enumerate(items):
        r, c = divmod(idx, cols)
        x0 = 20 + c * cell_w
        y0 = 56 + r * cell_h
        d.rounded_rectangle((x0 + 8, y0 + 8, x0 + cell_w - 8, y0 + cell_h - 8), radius=12, fill=(38, 48, 68, 255), outline=(74, 92, 122, 255), width=2)
        sp = Image.open(ASSETS_DIR / fname).convert("RGBA")
        scale = min((cell_w - 60) / sp.width, (cell_h - 70) / sp.height, 1.35)
        composite_centered(canvas, sp, x0 + cell_w // 2, y0 + cell_h // 2 - 12, scale=scale)
        d.text((x0 + 22, y0 + cell_h - 32), label, fill=(215, 228, 245, 255))

    OUT_DIR.mkdir(parents=True, exist_ok=True)
    out_path = OUT_DIR / "christmas_assets_showcase.png"
    canvas.save(out_path, format="PNG", optimize=True)
    print(f"Saved {out_path}")


if __name__ == "__main__":
    render_cafeteria_preview()
    render_asset_showcase()
