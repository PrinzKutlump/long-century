"""Bake the 415 real-geography 1836 shapes into the map the Godot game reads (GIS2f).

Writes godot/map/generated/, the folder map.gd reads, so the 415 shapes replace the old
184-province frame on the map. The simulation is NOT changed here: it stays on the 184 sim
provinces until the sim split (GIS2d, after owner approval). Each shape takes the owner of
its sim province through data/geo/map_to_sim.csv, so taps and owners keep working.

Outputs:
- province_ids.png (+ .import): lossless ID picture, pixel id = R + G * 256, shape index 1..415,
  ocean 0. Read with integer texelFetch-style decoding only.
- vector.json: smooth outlines of every shape, empty land and lakes; each border once with the two
  labels beside it (0 sea, 1..415 shape, 416 empty land); name labels; the gap pieces (bake_gaps.py).
- province_index.json: per shape tag, owner slot, centre pixel, sim id and terrain.
- terrain.json: terrain class per shape for the colonization tint (GIS2c, GD33).

relief.png is copied from godot/map/relief.png when present; relief_bake.py makes it for this frame.

Frame: Miller projection in km (R = 6371.0088), full world width mapped to WIDTH px.
"""

import csv
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

import bake_partition
from bake_gaps import OldMap, fill_gaps, label_points

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
OUT = HERE / "generated"
SHAPES = ROOT / "data/geo/provinces_1836_km.geojson"
MAP_TO_SIM = ROOT / "data/geo/map_to_sim.csv"
WORLD = ROOT / "data/world/world.json"
RADIUS = 6371.0088
WIDTH = 4096
PART_MIN = 2500  # pixels; a separate part this large gets the nation name too
NAME_REACH = 110  # pixels around a capital that a nation name may sit in
LAT_LIMIT = 85.0  # Miller frame top and bottom, degrees
UNOWNED_COLOUR = "#46515a"
SEA_COLOUR = "#17242f"
# All land (Natural Earth, public domain). Land with no shape is drawn as empty ground, not sea.
# Drawing only: no IDs, no sim data.
LAND = ROOT / "data/geo/boundaries/ne_10m_admin1_simplified.geojson"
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

    def project(lon, lat):
        return to_px(RADIUS * math.radians(lon), miller_y(max(-LAT_LIMIT, min(LAT_LIMIT, lat))))

    land = [polygon[0] for feature in json.loads(LAND.read_text(encoding="utf-8"))["features"]
            if feature["properties"].get("adm0_a3") != "ATA" for polygon in polygons_of(feature["geometry"])]
    first = np.asarray(image, dtype=np.uint8)
    first_ids = first[:, :, 0].astype(np.int32) + 256 * first[:, :, 1].astype(np.int32)
    by_sim = {}
    for index, record in enumerate(records, 1):
        ys, xs = np.nonzero(first_ids == index)
        if len(xs):
            record["centre"] = [int(xs.mean()), int(ys.mean())]
        best = by_sim.get(record["sim"])
        if best is None or record["tag"] == record["sim"] or (
                records[best - 1]["tag"] != record["sim"] and record["area"] > records[best - 1]["area"]):
            by_sim[record["sim"]] = index
    old_map = OldMap(world["provs"], records)
    gaps = fill_gaps(image, land, lambda i: records[i - 1]["owner"] != unowned, project, old_map, by_sim)

    ids = np.asarray(image, dtype=np.uint8)
    ids = ids[:, :, 0].astype(np.int32) + 256 * ids[:, :, 1].astype(np.int32)
    empty = len(features) + 1  # the label for land with no shape, in the drawing only
    land_px = [[project(lon, lat) for lon, lat in ring] for ring in land]
    shapes = [(index, [list(zip(ring[0::2], ring[1::2])) for ring in fill["rings"]])
              for index, fill in enumerate(fills, 1)]
    tracing = bake_partition.compose((WIDTH, HEIGHT), shapes, land_px, ids, empty)
    edges, rings = bake_partition.build(tracing)
    # Taps, names and the tint read the same tiling that is drawn.
    ids = tracing[1::bake_partition.SCALE, 1::bake_partition.SCALE].astype(np.int32)
    ids[ids == empty] = 0
    painted = np.zeros((HEIGHT, WIDTH, 3), np.uint8)
    painted[:, :, 0] = ids & 255
    painted[:, :, 1] = ids >> 8
    image = Image.fromarray(painted, "RGB")
    for index, (fill, record) in enumerate(zip(fills, records), 1):
        fill["rings"] = [bake_partition.flat(ring) for ring in rings.get(index, [])]
        record["area"] = sum(ring_area(ring.tolist()) for ring in rings.get(index, []))
        ys, xs = np.nonzero(ids == index)
        if not len(xs):
            raise ValueError("Shape %s has no pixels" % record["tag"])
        nearest = int(np.argmin((xs - xs.mean()) ** 2 + (ys - ys.mean()) ** 2))
        record["centre"] = [int(xs[nearest]), int(ys[nearest])]

    # Labels: every shape name at its centre; each nation name on its capital's shape when
    # the nation still holds it, else on its largest shape.
    owner_table = np.array([0] + [record["owner"] for record in records], np.uint8)
    owners_by_pixel = owner_table[ids]
    labels = [{"t": record["name"], "x": record["centre"][0], "y": record["centre"][1], "k": 0, "a": record["area"]}
              for record in records]
    for nation in world["nats"]:
        owner_index = owner_ids[nation["tag"]]
        own = [record for record in records if record["owner"] == owner_index]
        if not own:
            continue
        capital = next((record for record in own if record["sim"] == nation.get("cap")), None)
        anchor = capital or max(own, key=lambda record: record["area"])
        owner = owner_ids[nation["tag"]]
        mine = owners_by_pixel == owner
        area = sum(record["area"] for record in own)
        for x, y in label_points(mine, anchor["centre"], NAME_REACH, PART_MIN):
            labels.append({"t": nation["n"], "x": x, "y": y, "k": 1, "g": nation["tag"], "a": area})

    # Raw nation colours; map/look.gd turns them into what the player sees.
    palette = [SEA_COLOUR, *countries.values(), UNOWNED_COLOUR]
    OUT.mkdir(exist_ok=True)
    (OUT / "vector.json").write_text(json.dumps({
        "palette": palette, "fills": fills, "gaps": gaps, "labels": labels,
        "empty": [bake_partition.flat(ring) for ring in rings.get(empty, [])],
        "water": [bake_partition.flat(ring) for ring in rings.get(bake_partition.SEA, [])],
        "edges": [[left, right, bake_partition.flat(line)] for left, right, line in edges],
    }, separators=(",", ":")))
    image.save(OUT / "province_ids.png")
    # IDs must stay byte-exact: no VRAM compression, no mipmaps, no sRGB fix-ups.
    (OUT / "province_ids.png.import").write_text(IMPORT)
    # Land relief on this frame, made by relief_bake.py (GD4). Optional: no file, no overlay.
    relief = Path(__file__).resolve().parent / "relief.png"
    if relief.exists():
        (OUT / "relief.png").write_bytes(relief.read_bytes())
        (OUT / "relief.png.import").write_text(IMPORT)
    (OUT / "province_index.json").write_text(json.dumps({
        "provinces": [{key: record[key] for key in
                       ("tag", "name", "owner", "owner_tag", "sim", "terrain", "centre")}
                      for record in records],
        "palette": palette,
        "owner_tags": ["", *countries.keys(), ""],
        # Where "go to the capital" lands: a shape of the capital's sim province.
        "capitals": {nation["tag"]: records[by_sim[nation["cap"]] - 1]["centre"]
                     for nation in world["nats"] if nation.get("cap") in by_sim},
    }, separators=(",", ":")))
    terrain = {record["tag"]: {"terrain": record["terrain"], "neighbour": record["neighbour"],
                               "sim": record["sim"], "owner": record["owner_tag"]}
               for record in records}
    (OUT / "terrain.json").write_text(json.dumps(terrain, sort_keys=True, separators=(",", ":")))
    print(f"shapes={len(features)} size={WIDTH}x{HEIGHT} empty=0 "
          f"no_sim={sum(1 for r in records if not r['sim'])} "
          f"lines={len(edges)} segments={sum(len(line) - 1 for _, _, line in edges)}")


if __name__ == "__main__":
    main()
