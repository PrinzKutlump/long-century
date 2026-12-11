"""Bake the colonization tint table for the Godot map (GD33, B146).

Run after bake_shapes.py. Reads godot/map/generated/ and writes tint.json there:
for each inhospitable shape (the six Arctic, desert and ice shapes), the named neighbour from
terrain.json, the length of its shared border with each colonizable shape in pixels, and the
centre of every colonizable shape (used only if the named and border rules both fail).

The tint itself is chosen at run time by tint.gd, from the owners that exist then. This file
stores geography only, so the same bake gives the same table every time.

Rule (owner chose option A, neighbour colour, in PR 873): the inhospitable shape takes the
owner colour of, in order: 1. its named neighbour, if that is colonizable; 2. the colonizable
neighbour with the longest shared border (ties to the lower tag); 3. the nearest colonizable
shape centre.
"""

import json
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
OUT = HERE / "generated"


def main():
    index = json.loads((OUT / "province_index.json").read_text(encoding="utf-8"))["provinces"]
    terrain = json.loads((OUT / "terrain.json").read_text(encoding="utf-8"))
    tags = [record["tag"] for record in index]  # pixel id = position + 1
    kind = {record["tag"]: record["terrain"] for record in index}
    centres = {record["tag"]: record["centre"] for record in index}
    colonizable = {tag: centres[tag] for tag in tags if kind[tag] == "colonizable"}

    pixels = np.asarray(Image.open(OUT / "province_ids.png").convert("RGB"), dtype=np.int64)
    ids = pixels[..., 0] + 256 * pixels[..., 1]

    # Count each touching pair of shapes once, horizontal and vertical, ignoring ocean (id 0).
    pairs = []
    for a, b in ((ids[:, :-1], ids[:, 1:]), (ids[:-1, :], ids[1:, :])):
        mask = (a != b) & (a > 0) & (b > 0)
        low = np.minimum(a[mask], b[mask])
        high = np.maximum(a[mask], b[mask])
        pairs.append(low * 65536 + high)
    keys, counts = np.unique(np.concatenate(pairs), return_counts=True)

    borders = {tag: {} for tag, value in kind.items() if value == "inhospitable"}
    for key, count in zip(keys.tolist(), counts.tolist()):
        low, high = key // 65536, key % 65536
        if not (1 <= low <= len(tags) and 1 <= high <= len(tags)):
            continue
        tag_low, tag_high = tags[low - 1], tags[high - 1]
        for shape, other in ((tag_low, tag_high), (tag_high, tag_low)):
            if shape in borders and kind[other] == "colonizable":
                borders[shape][other] = borders[shape].get(other, 0) + count

    shapes = {}
    for tag in sorted(borders):
        named = terrain.get(tag, {}).get("neighbour", "")
        shapes[tag] = {
            "named": named,
            "named_ok": named in colonizable,
            "borders": {other: borders[tag][other] for other in sorted(borders[tag])},
            "centre": centres[tag],
        }
    table = {"version": 1, "shapes": shapes, "colonizable": colonizable}
    (OUT / "tint.json").write_text(json.dumps(table, sort_keys=True, separators=(",", ":")),
                                   encoding="utf-8")
    no_named = [tag for tag, shape in shapes.items() if not shape["named_ok"]]
    no_border = [tag for tag, shape in shapes.items() if not shape["borders"]]
    print(f"tint shapes={len(shapes)} named_ok={len(shapes) - len(no_named)} "
          f"named_missing={no_named} no_border={no_border}")


if __name__ == "__main__":
    main()
