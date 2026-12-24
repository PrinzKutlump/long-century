"""Terrain under the map's colours (look "Living terrain", owner card 24 Dec 2026). Called by bake_shapes.py.

Sources, both Natural Earth 1:50m (public domain), plate carree, in data/raw/geo/natural_earth/:
ne1_50m.webp (Natural Earth I colour, reduced to 2048x1024) and sr_50m.webp (shaded relief).

Writes three pictures on the map's Miller frame; map/fill.gdshader and map/sea.gdshader colour them:
- shade.png  grey, 8192 wide (twice the map): mountain light and shadow, stored as factor / 1.4, and
  compressed on the graphics chip (half a byte a pixel) so it stays sharp up close within memory.
- ground.png 2048 wide: the natural colour of the land, spread a little past the coasts.
- sea.png    1024 wide, three masks: R shallows, G coast glow, B grain and land shadow (factor / 1.2).
"""

import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

RAW = Path(__file__).resolve().parents[2] / "data" / "raw" / "geo" / "natural_earth"
SHADE_STRENGTH = 1.9
GROUND_WIDTH = 2048
SHADE_SIZE = (8192, 5336)  # both divisible by 4, as the compression needs
STRIP = 512  # rows resampled at a time, to keep the bake's memory low
SEA_WIDTH = 1024
IMPORT = """[remap]

importer="texture"
type="CompressedTexture2D"

[params]

compress/mode=0
compress/high_quality=false
mipmaps/generate=true
detect_3d/compress_to=0
process/fix_alpha_border=false
process/premult_alpha=false
process/size_limit=0
"""
PACKED = IMPORT.replace("compress/mode=0", "compress/mode=2")


def sample(source, width, height, x_max, y_max, radius, rows=None):
    """Reads a lon/lat picture at the pixels of a width x height Miller frame (only `rows` if given)."""
    lon = (np.arange(width) + 0.5) / width * 2 * x_max - x_max
    lon = np.degrees(lon / radius)
    rows = np.arange(height) if rows is None else rows
    y = y_max - (rows + 0.5) / height * 2 * y_max
    lat = np.degrees(2.5 * (np.arctan(np.exp(y / (1.25 * radius))) - math.pi / 4))
    u = np.clip((lon + 180) / 360 * source.shape[1] - 0.5, 0, source.shape[1] - 1.001)
    v = np.clip((90 - lat) / 180 * source.shape[0] - 0.5, 0, source.shape[0] - 1.001)
    u0, v0 = u.astype(int), v.astype(int)
    fu = (u - u0).astype(np.float32)[None, :]
    fv = (v - v0).astype(np.float32)[:, None]
    if source.ndim == 3:
        fu, fv = fu[..., None], fv[..., None]

    def at(dv, du):
        return source[np.ix_(v0 + dv, u0 + du)].astype(np.float32)

    top = at(0, 0) * (1 - fu) + at(0, 1) * fu
    bottom = at(1, 0) * (1 - fu) + at(1, 1) * fu
    return top * (1 - fv) + bottom * fv


def blur(values, radius):
    image = Image.fromarray(np.clip(values * 255, 0, 255).astype(np.uint8))
    return np.asarray(image.filter(ImageFilter.GaussianBlur(radius)), np.float32) / 255


def save(out, name, values, settings=IMPORT):
    Image.fromarray(np.clip(values, 0, 255).astype(np.uint8)).save(out / name)
    (out / (name + ".import")).write_text(settings)


def bake(out, land, x_max, y_max, radius):
    """land is a bool array of the map frame, True where the drawn tiling has land."""
    Image.MAX_IMAGE_PIXELS = None
    height, width = land.shape

    def shrunk(wide):
        tall = round(height * wide / width)
        mask = Image.fromarray(land.astype(np.uint8) * 255).resize((wide, tall), Image.BOX)
        return np.asarray(mask, np.float32) / 255

    small = shrunk(GROUND_WIDTH)
    relief = np.asarray(Image.open(RAW / "sr_50m.webp").convert("L"))
    wide, tall = SHADE_SIZE
    shade = np.empty((tall, wide), np.uint8)
    # The flat grey the source uses for level ground: light and shadow are measured from it.
    flat = float(np.median(sample(relief, GROUND_WIDTH, small.shape[0], x_max, y_max, radius)[small > 0.5]))
    for top in range(0, tall, STRIP):
        rows = np.arange(top, min(top + STRIP, tall))
        factor = sample(relief, wide, tall, x_max, y_max, radius, rows) / max(flat, 1.0)
        shade[rows] = (np.clip(1 + (factor - 1) * SHADE_STRENGTH, 0.55, 1.4) / 1.4 * 255).astype(np.uint8)
    crisp = Image.fromarray(shade).filter(ImageFilter.UnsharpMask(radius=2, percent=70, threshold=2))
    save(out, "shade.png", np.asarray(crisp), PACKED)

    natural = np.asarray(Image.open(RAW / "ne1_50m.webp").convert("RGB"))
    ground = sample(natural, GROUND_WIDTH, small.shape[0], x_max, y_max, radius)
    weight = blur(small, 6)[..., None]
    spread = np.dstack([blur(ground[..., i] / 255 * small, 6) for i in range(3)]) * 255
    spread = spread / np.maximum(weight, 1 / 255)
    ground = np.where(small[..., None] > 0.99, ground, np.where(weight > 0.02, spread, ground))
    save(out, "ground.png", ground)

    sea = shrunk(SEA_WIDTH)
    scale = SEA_WIDTH / width
    shallows = np.clip(blur(sea, 11 * scale) * 1.5, 0, 1) ** 1.3
    glow = np.clip(blur(sea, 3 * scale) * (1 - sea) * 1.1 - 0.08, 0, 1)
    soft = Image.fromarray((np.random.default_rng(3).random((26, 40)) * 255).astype(np.uint8))
    soft = np.asarray(soft.resize((SEA_WIDTH, sea.shape[0]), Image.BICUBIC), np.float32) / 255 - 0.5
    # No grain at the edges, so the map's border does not show against the plain deep colour beside it.
    ramp = np.clip(np.minimum(np.arange(SEA_WIDTH), np.arange(SEA_WIDTH)[::-1]) / 60, 0, 1)[None, :]
    rise = np.clip(np.minimum(np.arange(sea.shape[0]), np.arange(sea.shape[0])[::-1]) / 60, 0, 1)[:, None]
    soft = soft * ramp * rise
    cast = np.roll(sea, (round(5 * scale), round(3 * scale)), (0, 1))
    shadow = blur(cast, 3 * scale) * (1 - sea)
    grain = (1 + soft * 0.12) * (1 - shadow * 0.45)
    save(out, "sea.png", np.dstack([shallows * 255, glow * 255, grain / 1.2 * 255]))
