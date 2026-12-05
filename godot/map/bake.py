"""Bake the existing world geometry into an unfiltered province-ID PNG."""

import json
import re
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).resolve().parent / "generated"
WIDTH = 4096


def main():
    world = json.loads((ROOT / "data/world/world.json").read_text())
    scale = WIDTH / world["w"]
    provinces = world["provs"]
    countries = {country["tag"]: country["col"] for country in world["nats"]}
    owner_ids = {tag: index for index, tag in enumerate(countries, 1)}
    if len(owner_ids) > 255 or len(provinces) > 65535:
        raise ValueError("Map exceeds the province or owner ID range")

    image = Image.new("RGB", (WIDTH, round(world["h"] * scale)))
    draw = ImageDraw.Draw(image)
    records = []
    for province_id, province in enumerate(provinces, 1):
        colour = (province_id & 255, province_id >> 8, 0)
        for ring in re.findall(r"M([^Z]+)Z", province["d"]):
            values = [round(float(number) * scale) for number in re.findall(r"-?\d+(?:\.\d+)?", ring)]
            draw.polygon(list(zip(values[::2], values[1::2])), fill=colour)
        records.append({
            "tag": province["id"],
            "owner": owner_ids.get(province["o"], 0),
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

    OUT.mkdir(exist_ok=True)
    image.save(OUT / "province_ids.png")
    (OUT / "province_index.json").write_text(json.dumps({
        "provinces": records,
        "palette": ["#18303a", *countries.values()],
    }))


if __name__ == "__main__":
    main()
