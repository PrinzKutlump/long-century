"""Turn Natural Earth shaded relief into a land-only overlay for the map (GD4 relief).

Source: Natural Earth 1:50m Shaded Relief (public domain), e.g. SR_50M.tif.
Run once by hand; the small output, godot/map/relief.png, is committed:

    python3 godot/map/relief_bake.py /path/to/SR_50M.tif

The overlay is RGBA at half the map's 4096 px width (2048 px), so it costs about 8.7 MB.
Water is fully transparent (province 0 in the ID picture). Land shading is black for
shadow and white for light, with its strength taken from the shading's difference
from the flat tint that the source uses for land and sea.
"""

import json
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
WIDTH = 2048
MAX_ALPHA = 0.45
FULL_SHADE = 40  # grey levels of difference that reach full strength


def main(source):
    shading = Image.open(source).convert("L")
    # Same aspect as the game map (data/world/world.json), so the overlay lines up with it.
    world = json.loads((ROOT / "data/world/world.json").read_text())
    height = round(WIDTH * world["h"] / world["w"])
    shading = shading.resize((WIDTH, height), Image.LANCZOS)

    ids = Image.open(HERE / "generated" / "province_ids.png").convert("RGB")
    ids = ids.resize((WIDTH, height), Image.NEAREST)

    # The flat tint shared by land and sea in the source is the most common grey level.
    histogram = shading.histogram()
    flat = max(range(256), key=lambda level: histogram[level])

    out = Image.new("RGBA", (WIDTH, height), (0, 0, 0, 0))
    shade_pixels = shading.load()
    id_pixels = ids.load()
    out_pixels = out.load()
    for y in range(height):
        for x in range(WIDTH):
            red, green, _ = id_pixels[x, y]
            if red == 0 and green == 0:
                continue  # ocean
            difference = shade_pixels[x, y] - flat
            strength = min(1.0, abs(difference) / FULL_SHADE) * MAX_ALPHA
            if strength < 0.01:
                continue
            level = 255 if difference > 0 else 0
            out_pixels[x, y] = (level, level, level, round(strength * 255))
    out.save(HERE / "relief.png", optimize=True)
    print(f"relief.png {WIDTH}x{height}, flat tint {flat}")


if __name__ == "__main__":
    main(sys.argv[1])
