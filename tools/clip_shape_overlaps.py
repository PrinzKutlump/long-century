"""Clip overlaps between the 1836 province shapes (GIS2f, owner "Clip overlaps", 7 Dec 2026).

Rule: every point that lies in two or more shapes goes to the shape whose anchor is nearest
to that point (anchors from data/geo/anchors.csv, projected to Miller km). Each shape gives
up the parts where some other overlapping shape has a nearer anchor, so the nearest one
always keeps the point and no land is lost.

Reads and rewrites data/geo/provinces_1836_km.geojson and data/geo/shapes_1836_report.csv.
Writes the before copy to /tmp for the review picture.
Run with: python3 -I tools/clip_shape_overlaps.py
"""

import csv
import json
import math
import shutil
from pathlib import Path

from shapely.geometry import MultiPolygon, Polygon, mapping, shape
from shapely.geometry.base import BaseGeometry
from shapely.validation import make_valid

ROOT = Path(__file__).resolve().parents[1]
GEO = ROOT / "data/geo"
SHAPES = GEO / "provinces_1836_km.geojson"
BEFORE = Path("/tmp/provinces_1836_km.before.geojson")
REPORT = GEO / "shapes_1836_report.csv"
ANCHORS = GEO / "anchors.csv"
RADIUS = 6371.0088
MIN_OVERLAP_KM2 = 1.0  # ignore slivers below this
HALF_PLANE_KM = 1e5


def miller(lon, lat):
    phi = math.radians(lat)
    return RADIUS * math.radians(lon), 1.25 * RADIUS * math.log(math.tan(math.pi / 4 + 0.4 * phi))


def half_plane_closer_to(anchor_j, anchor_i):
    """Polygon of points nearer to anchor_j than to anchor_i (perpendicular bisector)."""
    (xi, yi), (xj, yj) = anchor_i, anchor_j
    dx, dy = xj - xi, yj - yi
    length = math.hypot(dx, dy)
    ux, uy = dx / length, dy / length
    mx, my = (xi + xj) / 2, (yi + yj) / 2
    tx, ty = -uy, ux
    L = HALF_PLANE_KM
    return Polygon([
        (mx + tx * L, my + ty * L),
        (mx + tx * L + ux * L, my + ty * L + uy * L),
        (mx - tx * L + ux * L, my - ty * L + uy * L),
        (mx - tx * L, my - ty * L),
    ])


def clean(geom):
    if geom.is_empty:
        return geom
    if not geom.is_valid:
        geom = make_valid(geom)
    # Keep only polygonal parts; drop slivers below the threshold.
    parts = []
    polys = [geom] if isinstance(geom, Polygon) else [g for g in getattr(geom, "geoms", []) if isinstance(g, Polygon)]
    for poly in polys:
        if poly.area >= MIN_OVERLAP_KM2:
            parts.append(poly)
    if not parts:
        return Polygon()
    return parts[0] if len(parts) == 1 else MultiPolygon(parts)


def main():
    features = json.loads(SHAPES.read_text(encoding="utf-8"))["features"]
    shutil.copyfile(SHAPES, BEFORE)
    anchors = {}
    with ANCHORS.open(encoding="utf-8", newline="") as handle:
        for row in csv.DictReader(handle):
            anchors[row["id"]] = miller(float(row["lon"]), float(row["lat"]))
    ids = [f["properties"]["id"] for f in features]
    missing = [i for i in ids if i not in anchors]
    if missing:
        raise SystemExit(f"No anchor for shapes: {missing}")

    geoms = {f["properties"]["id"]: shape(f["geometry"]) for f in features}
    bounds = {i: geoms[i].bounds for i in ids}
    before_area = {i: geoms[i].area for i in ids}
    clipped_total = 0.0

    new_geoms = {}
    for i in ids:
        keep = geoms[i]
        for j in ids:
            if i == j:
                continue
            bi, bj = bounds[i], bounds[j]
            if bi[2] < bj[0] or bj[2] < bi[0] or bi[3] < bj[1] or bj[3] < bi[1]:
                continue
            overlap = geoms[i].intersection(geoms[j])
            if overlap.is_empty or overlap.area < MIN_OVERLAP_KM2:
                continue
            if anchors[i] == anchors[j]:
                # Same anchor point: no nearest rule. The earlier shape in the file keeps it.
                if ids.index(j) < ids.index(i):
                    keep = keep.difference(overlap)
                continue
            # Points of the overlap closer to j than to i go to j.
            give_up = overlap.intersection(half_plane_closer_to(anchors[j], anchors[i]))
            if give_up.is_empty:
                continue
            clipped_total += give_up.area
            keep = keep.difference(give_up)
        new_geoms[i] = clean(keep)

    # Check: no two shapes overlap by more than the threshold after clipping.
    remaining = []
    for a in range(len(ids)):
        for b in range(a + 1, len(ids)):
            i, j = ids[a], ids[b]
            inter = new_geoms[i].intersection(new_geoms[j]).area
            if inter >= MIN_OVERLAP_KM2:
                remaining.append((i, j, round(inter, 1)))
    lost = []
    for i in ids:
        if new_geoms[i].is_empty:
            lost.append(i)

    out_features = []
    rows = []
    for feature in features:
        props = dict(feature["properties"])
        shape_id = props["id"]
        geom = new_geoms[shape_id]
        props["area_km2"] = round(geom.area)
        out_features.append({"type": "Feature", "properties": props, "geometry": mapping(geom)})
        rows.append({k: props.get(k, "") for k in ("id", "name", "polity_1836", "method", "approximate",
                                                  "terrain", "area_km2")})
    doc = json.loads(SHAPES.read_text(encoding="utf-8"))
    doc["features"] = out_features
    SHAPES.write_text(json.dumps(doc, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    with REPORT.open("w", encoding="utf-8", newline="") as handle:
        writer = csv.DictWriter(handle, fieldnames=list(rows[0].keys()))
        writer.writeheader()
        writer.writerows(rows)

    print(f"shapes={len(ids)} clipped_km2={round(clipped_total)} "
          f"area_before={round(sum(before_area.values()))} area_after={round(sum(g.area for g in new_geoms.values()))}")
    print(f"empty_after={lost}")
    print(f"pairs_still_overlapping={len(remaining)} {remaining[:10]}")


if __name__ == "__main__":
    main()
