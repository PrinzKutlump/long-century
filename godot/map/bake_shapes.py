"""Bake the 415 real-geography 1836 shapes into the map the Godot game reads (GIS2f).

Writes godot/map/generated/, the folder map.gd reads, so the 415 shapes replace the old
184-province frame on the map. The simulation is NOT changed here: it stays on the 184 sim
provinces until the sim split (GIS2d, after owner approval). Each shape takes the owner of
its sim province through data/geo/map_to_sim.csv, so taps and owners keep working.

Outputs:
- overview.png (+ .import): owner fills and borders at half width, shown below 3x zoom.
- province_ids.png (+ .import): lossless ID picture, pixel id = R + G * 256, shape index 1..415,
  ocean 0. Read with integer texelFetch-style decoding only.
- vector.json: smooth fills (outer rings), classified borders (0 province line, 1 nation
  border, 2 coast) and labels, as bake.py wrote them for the 184 frame.
- province_index.json: per shape tag, owner slot, centre pixel, sim id and terrain.
- terrain.json: terrain class per shape for the colonization tint (GIS2c, GD33).

Not written: relief.png. The relief overlay is 184-frame data and would be stretched wrong
on the new frame; it returns after relief_bake.py is re-run on this frame (needs SR_50M).

Frame: Miller projection in km (R = 6371.0088), full world width mapped to WIDTH px.
"""

import csv
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
OUT = HERE / "generated"
SHAPES = ROOT / "data/geo/provinces_1836_km.geojson"
MAP_TO_SIM = ROOT / "data/geo/map_to_sim.csv"
WORLD = ROOT / "data/world/world.json"
RADIUS = 6371.0088
WIDTH = 4096
LAT_LIMIT = 85.0  # Miller frame top and bottom, degrees
UNOWNED_COLOUR = "#7d7a6e"
REACH = (2, 3, 4, 6)  # pixels to look past a border before calling it coast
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


Y_MAX = miller_y(LAT_LIMIT)
X_MAX = RADIUS * math.pi
HEIGHT = round(WIDTH * (2 * Y_MAX) / (2 * X_MAX))


def to_px(x_km, y_km):
    return ((x_km + X_MAX) / (2 * X_MAX) * WIDTH, (Y_MAX - y_km) / (2 * Y_MAX) * HEIGHT)


def polygons_of(geometry):
    polygons = geometry["coordinates"]
    return [polygons] if geometry["type"] == "Polygon" else polygons


def ring_area(points):
    """Shoelace area in pixels squared, used to pick the largest shape of a nation."""
    total = 0.0
    for (x1, y1), (x2, y2) in zip(points, points[1:] + points[:1]):
        total += x1 * y2 - x2 * y1
    return abs(total) / 2


def main():
    features = json.loads(SHAPES.read_text(encoding="utf-8"))["features"]
    if len(features) > 65535:
        raise ValueError("Too many shapes for a 16-bit ID")
    world = json.loads(WORLD.read_text(encoding="utf-8"))
    countries = {nation["tag"]: nation["col"] for nation in world["nats"]}
    owner_ids = {tag: index for index, tag in enumerate(countries, 1)}
    unowned = len(countries) + 1
    if unowned > 255:
        raise ValueError("Map exceeds the owner ID range")
    owner_of_sim = {province["id"]: province["o"] for province in world["provs"]}
    sim_of = {}
    with open(MAP_TO_SIM, encoding="utf-8", newline="") as handle:
        for row in csv.DictReader(handle):
            sim_of[row["map_id"]] = row["sim_province_id"]

    image = Image.new("RGB", (WIDTH, HEIGHT), (0, 0, 0))
    draw = ImageDraw.Draw(image)
    records = []
    fills = []
    segments = []  # (shape index, start, end) for every exterior-ring edge
    for index, feature in enumerate(features, 1):
        props = feature["properties"]
        colour = (index & 255, index >> 8, 0)
        outer = []
        for polygon in polygons_of(feature["geometry"]):
            for r_index, ring in enumerate(polygon):
                points = [to_px(x, y) for x, y in ring]
                # Exterior rings take the shape colour; holes are cut back to ocean.
                draw.polygon(points, fill=colour if r_index == 0 else (0, 0, 0))
                if r_index == 0:
                    outer.append(points)
                    segments.extend((index, a, b) for a, b in zip(points, points[1:] + points[:1]))
        sim = sim_of.get(props["id"], "")
        owner_tag = owner_of_sim.get(sim, "") or ""
        owner = owner_ids.get(owner_tag, unowned)
        fills.append({"o": owner, "rings": [
            [round(v, 1) for point in points for v in point] for points in outer]})
        records.append({
            "tag": props["id"],
            "name": props["name"],
            "owner": owner,
            "owner_tag": owner_tag,
            "sim": sim,
            "terrain": props["terrain"],
            "neighbour": props.get("neighbour_id", ""),
            "area": sum(ring_area(points) for points in outer),
            "centre": [0, 0],
        })

    # Pixel id picture as integers: id = R + 256 * G. Used for centres and border sides.
    pixels = np.asarray(image, dtype=np.uint8)
    ids = pixels[:, :, 0].astype(np.int32) + 256 * pixels[:, :, 1].astype(np.int32)
    counts = np.bincount(ids.ravel(), minlength=len(features) + 1)
    empty = [records[i - 1]["tag"] for i in range(1, len(features) + 1) if counts[i] == 0]
    if empty:
        raise ValueError(f"Shapes with no pixels: {empty}")

    # Each centre is the own pixel nearest the shape's centroid, so every shape is tappable.
    for index, record in enumerate(records, 1):
        ys, xs = np.nonzero(ids == index)
        cx, cy = xs.mean(), ys.mean()
        nearest = int(np.argmin((xs - cx) ** 2 + (ys - cy) ** 2))
        record["centre"] = [int(xs[nearest]), int(ys[nearest])]

    def province_beside(x, y):
        x, y = round(x), round(y)
        if not (0 <= x < WIDTH and 0 <= y < HEIGHT):
            return 0
        return int(ids[y, x])

    # Borders: classify each segment from the ID picture, 2 to 6 px either side of its
    # midpoint (GD4). Segments are drawn once, keyed by their rounded ends.
    edges = {"0": [], "1": [], "2": []}
    seen = set()
    for index, (sx, sy), (ex, ey) in segments:
        key = tuple(sorted([(round(sx, 1), round(sy, 1)), (round(ex, 1), round(ey, 1))]))
        if key in seen:
            continue
        seen.add(key)
        length = max(((ex - sx) ** 2 + (ey - sy) ** 2) ** 0.5, 1e-6)
        nx, ny = -(ey - sy) / length * 2, (ex - sx) / length * 2
        mx, my = (sx + ex) / 2, (sy + ey) / 2
        other = 0
        for reach in REACH:
            for sign in (1, -1):
                found = province_beside(mx + sign * nx * reach / 2, my + sign * ny * reach / 2)
                if found not in (0, index):
                    other = found
                    break
            if other:
                break
        if other == 0:
            kind = "2"
        elif records[other - 1]["owner"] != records[index - 1]["owner"]:
            kind = "1"
        else:
            kind = "0"
        edges[kind].extend([round(sx, 1), round(sy, 1), round(ex, 1), round(ey, 1)])

    # Labels: every shape name at its centre; each nation name on its capital's shape when
    # the nation still holds it, else on its largest shape.
    labels = [{"t": record["name"], "x": record["centre"][0], "y": record["centre"][1], "k": 0}
              for record in records]
    for nation in world["nats"]:
        owner_index = owner_ids[nation["tag"]]
        own = [record for record in records if record["owner"] == owner_index]
        if not own:
            continue
        capital = next((record for record in own if record["sim"] == nation.get("cap")), None)
        anchor = capital or max(own, key=lambda record: record["area"])
        labels.append({"t": nation["n"], "x": anchor["centre"][0], "y": anchor["centre"][1], "k": 1})

    palette = ["#18303a", *countries.values(), UNOWNED_COLOUR]
    OUT.mkdir(exist_ok=True)
    (OUT / "vector.json").write_text(json.dumps({
        "palette": palette, "fills": fills, "edges": edges, "labels": labels,
    }, separators=(",", ":")))
    image.save(OUT / "province_ids.png")
    # IDs must stay byte-exact: no VRAM compression, no mipmaps, no sRGB fix-ups.
    (OUT / "province_ids.png.import").write_text(IMPORT)
    # Overview picture (CI frame-time fix, owner choice 7 Dec 2026): owner fills, then nation
    # borders and coasts, drawn once at half width. Shown below 3x zoom; vector land takes over above it.
    # Owner colours are baked in, so an ownership change needs a rebake (noted in godot/map/README.md).
    overview = Image.new("RGBA", (WIDTH // 2, HEIGHT // 2), (0, 0, 0, 0))
    overview_draw = ImageDraw.Draw(overview)
    for fill in fills:
        colour = tuple(int(palette[fill["o"]][i:i + 2], 16) for i in (1, 3, 5)) + (255,)
        for ring in fill["rings"]:
            overview_draw.polygon([(ring[i] / 2, ring[i + 1] / 2) for i in range(0, len(ring), 2)], fill=colour)
    for kind, colour in (("2", (26, 23, 18, 204)), ("1", (26, 23, 18, 230))):
        flat = edges[kind]
        for index in range(0, len(flat), 4):
            overview_draw.line([(flat[index] / 2, flat[index + 1] / 2),
                                (flat[index + 2] / 2, flat[index + 3] / 2)], fill=colour, width=1)
    overview.save(OUT / "overview.png")
    (OUT / "overview.png.import").write_text(IMPORT)
    (OUT / "province_index.json").write_text(json.dumps({
        "provinces": [{key: record[key] for key in
                       ("tag", "name", "owner", "owner_tag", "sim", "terrain", "centre")}
                      for record in records],
        "palette": palette,
    }, separators=(",", ":")))
    terrain = {record["tag"]: {"terrain": record["terrain"], "neighbour": record["neighbour"],
                               "sim": record["sim"], "owner": record["owner_tag"]}
               for record in records}
    (OUT / "terrain.json").write_text(json.dumps(terrain, sort_keys=True, separators=(",", ":")))
    print(f"shapes={len(features)} size={WIDTH}x{HEIGHT} empty=0 "
          f"no_sim={sum(1 for r in records if not r['sim'])} "
          f"borders(0/1/2)={[len(v) // 4 for v in edges.values()]}")


if __name__ == "__main__":
    main()
