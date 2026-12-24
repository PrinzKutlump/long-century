"""Terrain under the map's colours (look "Living terrain", owner card 24 Dec 2026). Called by bake_shapes.py.

Sources, both Natural Earth 1:50m (public domain), plate carree, in data/raw/geo/natural_earth/:
ne1_50m.webp (Natural Earth I colour, reduced to 2048x1024) and sr_50m.webp (shaded relief).

Writes two pictures on the map's Miller frame; map/fill.gdshader and map/sea.gdshader colour them:
- ground.png 2048 wide: RGB the natural colour of the land (spread a little past the coasts), A the
  mountain light and shadow, stored as factor / 1.4. One picture, so land needs one texture read.
- sea.png    1024 wide, three masks: R shallows, G coast glow, B grain and land shadow (factor / 1.2).
"""

import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

RAW = Path(__file__).resolve().parents[2] / "data" / "raw" / "geo" / "natural_earth"
SHADE_STRENGTH = 1.9
GROUND_WIDTH = 2048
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


def sample(source, width, height, x_max, y_max, radius):
    """Reads a lon/lat picture at every pixel of a width x height Miller frame."""
    lon = (np.arange(width) + 0.5) / width * 2 * x_max - x_max
    lon = np.degrees(lon / radius)
    y = y_max - (np.arange(height) + 0.5) / height * 2 * y_max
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


def save(out, name, values):
    Image.fromarray(np.clip(values, 0, 255).astype(np.uint8)).save(out / name)
    (out / (name + ".import")).write_text(IMPORT)


def bake(out, land, x_max, y_max, radius):
    """land is a bool array of the map frame, True where the drawn tiling has land."""
    Image.MAX_IMAGE_PIXELS = None
    height, width = land.shape

    def shrunk(wide):
        tall = round(height * wide / width)
        mask = Image.fromarray(land.astype(np.uint8) * 255).resize((wide, tall), Image.BOX)
        return np.asarray(mask, np.float32) / 255

    small = shrunk(GROUND_WIDTH)
    # Reduce the sources to about the output's detail first, so sampling them does not speckle.
    relief = Image.open(RAW / "sr_50m.webp").convert("L").resize((GROUND_WIDTH * 2, GROUND_WIDTH), Image.LANCZOS)
    shade = sample(np.asarray(relief), GROUND_WIDTH, small.shape[0], x_max, y_max, radius)
    factor = shade / max(float(np.median(shade[small > 0.5])), 1.0)
    factor = np.clip(1 + (factor - 1) * SHADE_STRENGTH, 0.55, 1.4)

    natural = np.asarray(Image.open(RAW / "ne1_50m.webp").convert("RGB"))
    ground = sample(natural, GROUND_WIDTH, small.shape[0], x_max, y_max, radius)
    weight = blur(small, 6)[..., None]
    spread = np.dstack([blur(ground[..., i] / 255 * small, 6) for i in range(3)]) * 255
    spread = spread / np.maximum(weight, 1 / 255)
    ground = np.where(small[..., None] > 0.99, ground, np.where(weight > 0.02, spread, ground))
    save(out, "ground.png", np.dstack([ground, factor / 1.4 * 255]))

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
