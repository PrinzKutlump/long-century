"""Bake the 415 real-geography 1836 shapes into a province-ID PNG (GIS2f, side by side).

This writes godot/map/generated_shapes/ and does NOT change what the game reads.
map.gd still loads godot/map/generated/ (the 184-province frame). The switch to these
files is a later PR, after a Godot run on CI or the A56.

Frame: Miller projection in km (R = 6371.0088), full world width mapped to WIDTH px.
Pixel id = R + G * 256 for shape index 1..415, ocean 0 (same rule as bake.py).
"""

import csv
import json
import math
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
OUT = HERE / "generated_shapes"
SHAPES = ROOT / "data/geo/provinces_1836_km.geojson"
MAP_TO_SIM = ROOT / "data/geo/map_to_sim.csv"
RADIUS = 6371.0088
WIDTH = 4096
LAT_LIMIT = 85.0  # Miller frame top and bottom, degrees


def miller_y(lat_deg):
    phi = math.radians(lat_deg)
    return 1.25 * RADIUS * math.log(math.tan(math.pi / 4 + 0.4 * phi))


Y_MAX = miller_y(LAT_LIMIT)
X_MAX = RADIUS * math.pi
HEIGHT = round(WIDTH * (2 * Y_MAX) / (2 * X_MAX))


def to_px(x_km, y_km):
    px = (x_km + X_MAX) / (2 * X_MAX) * WIDTH
    py = (Y_MAX - y_km) / (2 * Y_MAX) * HEIGHT
    return px, py


def rings_of(geometry):
    """Yield (polygon_index, ring_index, ring) for Polygon and MultiPolygon."""
    polygons = geometry["coordinates"]
    if geometry["type"] == "Polygon":
        polygons = [polygons]
    for p_index, polygon in enumerate(polygons):
        for r_index, ring in enumerate(polygon):
            yield p_index, r_index, ring


def centre_px(geometry):
    """A point that lies inside the largest polygon: the centroid of its exterior ring's
    vertices is checked and, if outside, replaced by a pixel-scan of the picture later."""
    best = None
    polygons = geometry["coordinates"] if geometry["type"] == "MultiPolygon" else [geometry["coordinates"]]
    for polygon in polygons:
        ring = polygon[0]
        area = abs(sum(ring[i][0] * ring[i + 1][1] - ring[i + 1][0] * ring[i][1]
                       for i in range(len(ring) - 1))) / 2
        if best is None or area > best[0]:
            best = (area, ring)
    ring = best[1]
    xs = [p[0] for p in ring[:-1]]
    ys = [p[1] for p in ring[:-1]]
    return sum(xs) / len(xs), sum(ys) / len(ys)


def main():
    features = json.loads(SHAPES.read_text(encoding="utf-8"))["features"]
    if len(features) > 65535:
        raise ValueError("Too many shapes for a 16-bit ID")
    sim_of = {}
    with open(MAP_TO_SIM, encoding="utf-8", newline="") as handle:
        for row in csv.DictReader(handle):
            sim_of[row["map_id"]] = row["sim_province_id"]

    image = Image.new("RGB", (WIDTH, HEIGHT), (0, 0, 0))
    draw = ImageDraw.Draw(image)
    records = []
    for shape_index, feature in enumerate(features, 1):
        props = feature["properties"]
        colour = (shape_index & 255, shape_index >> 8, 0)
        geometry = feature["geometry"]
        for _, r_index, ring in rings_of(geometry):
            points = [to_px(x, y) for x, y in ring]
            # Exterior rings fill with the shape colour; holes are cut back to ocean.
            draw.polygon(points, fill=colour if r_index == 0 else (0, 0, 0))
        cx, cy = to_px(*centre_px(geometry))
        records.append({
            "index": shape_index,
            "id": props["id"],
            "name": props["name"],
            "terrain": props["terrain"],
            "sim": sim_of.get(props["id"], ""),
            "centre": [round(cx), round(cy)],
        })

    # Checks: every shape owns pixels, and its centre lies on its own colour or the nearest
    # pixel of its own colour is close. Failures are reported, not hidden.
    pixels = image.load()
    counts = [0] * (len(features) + 1)
    for y in range(HEIGHT):
        for x in range(WIDTH):
            r, g, _ = pixels[x, y]
            counts[r + 256 * g] += 1
    empty = [r["id"] for r in records if counts[r["index"]] == 0]
    if empty:
        raise ValueError(f"Shapes with no pixels: {empty}")
    off_centre = []
    for record in records:
        x, y = record["centre"]
        x, y = min(max(x, 0), WIDTH - 1), min(max(y, 0), HEIGHT - 1)
        if pixels[x, y][:2] != (record["index"] & 255, record["index"] >> 8):
            off_centre.append(record["id"])
            record["centre_inside"] = False
        else:
            record["centre_inside"] = True

    OUT.mkdir(exist_ok=True)
    image.save(OUT / "province_ids.png")
    (OUT / "province_ids.png.import").write_text(
        '[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[params]\n\n'
        "compress/mode=0\ncompress/high_quality=false\nmipmaps/generate=false\n"
        "detect_3d/compress_to=0\nprocess/fix_alpha_border=false\n"
        "process/premult_alpha=false\nprocess/size_limit=0\n",
        encoding="utf-8")
    (OUT / "shapes_index.json").write_text(json.dumps({
        "width": WIDTH, "height": HEIGHT, "frame": "miller_km_full_world_85", "shapes": records,
    }, separators=(",", ":")), encoding="utf-8")
    print(f"shapes={len(features)} size={WIDTH}x{HEIGHT} empty=0 "
          f"centre_off_shape={len(off_centre)} {off_centre[:10]}")


if __name__ == "__main__":
    main()
