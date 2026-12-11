"""Bake the existing world geometry into an unfiltered province-ID PNG."""

import csv
import json
import re
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
OUT = HERE / "generated"
WIDTH = 4096
UNOWNED_COLOUR = "#7d7a6e"
RELIEF_IMPORT = """[remap]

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


def main():
    world = json.loads((ROOT / "data/world/world.json").read_text())
    scale = WIDTH / world["w"]
    provinces = world["provs"]
    countries = {country["tag"]: country["col"] for country in world["nats"]}
    owner_ids = {tag: index for index, tag in enumerate(countries, 1)}
    # Unowned land gets its own palette slot after the nations, so it never shares
    # the ocean colour (owner 0 is the sea slot; bug #788).
    unowned = len(countries) + 1
    if unowned > 255 or len(provinces) > 65535:
        raise ValueError("Map exceeds the province or owner ID range")

    image = Image.new("RGB", (WIDTH, round(world["h"] * scale)))
    draw = ImageDraw.Draw(image)
    records = []
    fills = []
    edge_owners = {}
    for province_id, province in enumerate(provinces, 1):
        colour = (province_id & 255, province_id >> 8, 0)
        owner = owner_ids.get(province["o"], unowned)
        fill_rings = []
        seen = set()
        for ring in re.findall(r"M([^Z]+)Z", province["d"]):
            numbers = [float(number) for number in re.findall(r"-?\d+(?:\.\d+)?", ring)]
            values = [round(number * scale) for number in numbers]
            draw.polygon(list(zip(values[::2], values[1::2])), fill=colour)
            # Vector copy for the smooth map (GD4): world-scale points, two decimals.
            points = list(zip(numbers[::2], numbers[1::2]))
            fill_rings.append([round(v * scale, 1) for pt in points for v in pt])
            for start, end in zip(points, points[1:] + points[:1]):
                key = tuple(sorted([(round(start[0], 3), round(start[1], 3)), (round(end[0], 3), round(end[1], 3))]))
                if key not in seen:
                    seen.add(key)
                    edge_owners.setdefault(key, []).append((province_id, start, end))
        fills.append({"o": owner, "rings": fill_rings})
        records.append({
            "tag": province["id"],
            "owner": owner_ids.get(province["o"], unowned),
            "centre": [round(province[axis] * scale) for axis in ("x", "y")],
        })

    # Historical display anchors may sit outside the shape. Use the nearest
    # interior pixel so the test covers exactly what the player can select.
    pending = {}
    for province_id, record in enumerate(records, 1):
        x, y = record["centre"]
        if image.getpixel((x, y))[:2] != (province_id & 255, province_id >> 8):
            pending[province_id] = (x, y)
    nearest = {}
    if pending:
        for offset, (red, green, _) in enumerate(image.getdata()):
            province_id = red + 256 * green
            if province_id not in pending:
                continue
            x, y = offset % WIDTH, offset // WIDTH
            cx, cy = pending[province_id]
            distance = (x - cx) ** 2 + (y - cy) ** 2
            if province_id not in nearest or distance < nearest[province_id][0]:
                nearest[province_id] = (distance, x, y)
        if pending.keys() != nearest.keys():
            raise ValueError(f"Provinces without selectable pixels: {pending.keys() - nearest.keys()}")
        for province_id, (_, x, y) in nearest.items():
            records[province_id - 1]["centre"] = [x, y]

    # Shared borders rarely match vertex for vertex, so classify each segment from the
    # ID picture: look 2 px to either side of its midpoint (GD4).
    pixels = image.load()

    def province_beside(x, y):
        x, y = round(x), round(y)
        if not (0 <= x < WIDTH and 0 <= y < image.size[1]):
            return 0
        red, green, _ = pixels[x, y]
        return red + 256 * green

    edges = {"0": [], "1": [], "2": []}
    for key, sides in edge_owners.items():
        province_id, start, end = sides[0]
        sx, sy = start[0] * scale, start[1] * scale
        ex, ey = end[0] * scale, end[1] * scale
        mx, my = (sx + ex) / 2, (sy + ey) / 2
        length = max(((ex - sx) ** 2 + (ey - sy) ** 2) ** 0.5, 1e-6)
        nx, ny = -(ey - sy) / length * 2, (ex - sx) / length * 2
        # Polygon fills leave 1 px seams, so step out until a real neighbour shows up.
        other = 0
        for reach in (2, 3, 4, 6):
            for sign in (1, -1):
                found = province_beside(mx + sign * nx * reach / 2, my + sign * ny * reach / 2)
                if found not in (0, province_id):
                    other = found
                    break
            if other:
                break
        if other == 0:
            kind = "2"
        elif owner_ids.get(provinces[other - 1]["o"], unowned) != records[province_id - 1]["owner"]:
            kind = "1"
        else:
            kind = "0"
        edges[kind].extend([round(sx, 1), round(sy, 1), round(ex, 1), round(ey, 1)])

    # Labels (GD4): every province name at its centre, and each nation name at the
    # average of its provinces' centres. Names are map data, not screen text.
    labels = []
    for province_id, province in enumerate(provinces, 1):
        labels.append({"t": province["n"], "x": records[province_id - 1]["centre"][0],
                       "y": records[province_id - 1]["centre"][1], "k": 0})
    for nation in world["nats"]:
        tag = nation["tag"]
        owner_index = owner_ids[tag]
        own = [record["centre"] for record in records if record["owner"] == owner_index]
        if not own:
            continue
        # Name sits on the capital when the nation still holds it; scattered empires
        # would otherwise get a label in the middle of another continent.
        capital = next((record["centre"] for province, record in zip(provinces, records)
                        if province["id"] == nation.get("cap") and record["owner"] == owner_index), None)
        if capital is None:
            capital = [round(sum(c[0] for c in own) / len(own)), round(sum(c[1] for c in own) / len(own))]
        labels.append({"t": nation["n"], "x": capital[0], "y": capital[1], "k": 1})

    OUT.mkdir(exist_ok=True)
    (OUT / "vector.json").write_text(json.dumps({
        "palette": ["#18303a", *countries.values(), UNOWNED_COLOUR],
        "fills": fills,
        "edges": edges,
        "labels": labels,
    }, separators=(",", ":")))
    image.save(OUT / "province_ids.png")
    # IDs must stay byte-exact: no VRAM compression, no mipmaps, no sRGB fix-ups.
    (OUT / "province_ids.png.import").write_text(IMPORT)
    # Land relief overlay (GD4), committed as godot/map/relief.png by relief_bake.py.
    # Optional: the map runs without it.
    relief = HERE / "relief.png"
    if relief.exists():
        (OUT / "relief.png").write_bytes(relief.read_bytes())
        (OUT / "relief.png.import").write_text(RELIEF_IMPORT)
    (OUT / "province_index.json").write_text(json.dumps({
        "provinces": records,
        "palette": ["#18303a", *countries.values(), UNOWNED_COLOUR],
    }))
    # Land classes for the 1836 shapes (GIS2c, owner 6 Dec 2026): inhospitable land is not
    # colonizable and is tinted with its neighbour's colour. Keyed by shape id, not sim id.
    shapes = ROOT / "data/geo/provinces_1836_km.geojson"
    if shapes.exists():
        features = json.loads(shapes.read_text())["features"]
        # Owner per shape: each shape takes the owner of its sim province (map_to_sim.csv), so the
        # colonization tint (GD33) can key on shape ids while the sim stays on the 184 ids.
        sim_of = {}
        with open(ROOT / "data/geo/map_to_sim.csv", encoding="utf-8", newline="") as handle:
            for row in csv.DictReader(handle):
                sim_of[row["map_id"]] = row["sim_province_id"]
        owner_of = {p["id"]: p["o"] for p in world["provs"]}
        terrain = {}
        for f in features:
            shape_id = f["properties"]["id"]
            sim_id = sim_of.get(shape_id, "")
            terrain[shape_id] = {"terrain": f["properties"]["terrain"],
                                 "neighbour": f["properties"].get("neighbour_id", ""),
                                 "sim": sim_id,
                                 "owner": owner_of.get(sim_id, "")}
        (OUT / "terrain.json").write_text(json.dumps(terrain, sort_keys=True, separators=(",", ":")))


if __name__ == "__main__":
    main()
