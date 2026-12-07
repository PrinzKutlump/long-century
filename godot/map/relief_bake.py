"""Turn Natural Earth shaded relief into a land-only overlay for the map (GD4 relief).

Source: Natural Earth 1:50m Shaded Relief (public domain), e.g. SR_50M.tif, which is
plate carree (lon/lat). The map frame is Miller (bake_shapes.py), so this script
re-projects the relief into that frame. Run once by hand after bake_shapes.py; the
small output, godot/map/relief.png, is committed:

    python3 godot/map/bake_shapes.py
    python3 godot/map/relief_bake.py /path/to/SR_50M.tif

The overlay is RGBA at a quarter of the map's 4096 px width (512 px), about 0.7 MB, to keep the static budget.
Water is fully transparent (province 0 in the ID picture). Land shading is black for
shadow and white for light, with its strength taken from the shading's difference
from the flat tint that the source uses for land and sea.
"""

import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
OUT = HERE / "generated"
WIDTH = 512  # quarter of the 4096 px map frame: keeps the static budget (see PR text)
MAX_ALPHA = 0.45
FULL_SHADE = 40  # grey levels of difference that reach full strength
RADIUS = 6371.0088  # same Miller constants as bake_shapes.py
LAT_LIMIT = 85.0
IMPORT = """[remap]

importer="texture"
type="CompressedTexture2D"

[params]

compress/mode=0
compress/high_quality=false
mipmaps/generate=false
detect_3d/compress_to=0
process/fix_alpha_border=false
process/premult_alpha=false
process/size_limit=0
"""


def miller_y(lat_deg):
    phi = math.radians(lat_deg)
    return 1.25 * RADIUS * math.log(math.tan(math.pi / 4 + 0.4 * phi))


def main(source):
    ids = Image.open(OUT / "province_ids.png").convert("RGB")
    height = round(ids.height * WIDTH / ids.width)
    ids = ids.resize((WIDTH, height), Image.NEAREST)
    id_array = np.asarray(ids)
    ocean = (id_array[:, :, 0] == 0) & (id_array[:, :, 1] == 0)

    # Plate carree source, first reduced to 4096 x 2048 so sampling stays cheap.
    source_image = Image.open(source).convert("L").resize((4096, 2048), Image.LANCZOS)
    shading = np.asarray(source_image).astype(np.int16)

    # Each output pixel of the Miller frame, back to longitude and latitude.
    y_max = miller_y(LAT_LIMIT)
    x_max = RADIUS * math.pi
    rows = np.arange(height)
    cols = np.arange(WIDTH)
    lon = (cols + 0.5) / WIDTH * 360.0 - 180.0
    y_km = y_max - (rows + 0.5) / height * 2 * y_max
    lat = np.degrees(2 * (np.arctan(np.exp(y_km / (1.25 * RADIUS))) - math.pi / 4) / 0.4)
    src_x = np.clip(((lon + 180.0) / 360.0 * 4096).astype(int), 0, 4095)
    src_y = np.clip(((90.0 - lat) / 180.0 * 2048).astype(int), 0, 2047)
    sampled = shading[src_y[:, None], src_x[None, :]]

    # The flat tint shared by land and sea in the source is the most common grey level.
    flat = int(np.bincount(sampled.ravel()).argmax())
    difference = sampled - flat
    strength = np.minimum(1.0, np.abs(difference) / FULL_SHADE) * MAX_ALPHA
    level = np.where(difference > 0, 255, 0).astype(np.uint8)
    alpha = np.where(ocean | (strength < 0.01), 0, np.round(strength * 255)).astype(np.uint8)
    rgba = np.dstack([level, level, level, alpha])

    Image.fromarray(rgba, "RGBA").save(HERE / "relief.png", optimize=True)
    (OUT / "relief.png").write_bytes((HERE / "relief.png").read_bytes())
    (OUT / "relief.png.import").write_text(IMPORT)
    print(f"relief.png {WIDTH}x{height}, flat tint {flat}")


if __name__ == "__main__":
    main(sys.argv[1])
