#!/usr/bin/env python3
"""GIS2c v3: province shapes from the 1836 boundaries (Cliopatria outlines, PR #864).

One command: python3 tools/shapes_1836.py  -> data/geo/provinces_1836_km.geojson and
data/geo/shapes_1836_report.csv (method, approximate flag, area) and the review PNG.
Input : data/geo/boundaries/provinces_1836_cliopatria.geojson (lon/lat, WGS84)
Output: Miller km (R = 6371.0088), same frame as assets/map/land.geojson.
Approximate: any province whose inner split is not a historical line (method is not
'single_polity'), plus the modern admin-1 units. Same input gives the same bytes.
"""
import csv, json, math, os
from shapely.geometry import Polygon, MultiPolygon, mapping, shape
from shapely.ops import unary_union
from shapely.validation import make_valid

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "data", "geo", "boundaries", "provinces_1836_cliopatria.geojson")
OUT = os.path.join(ROOT, "data", "geo", "provinces_1836_km.geojson")
REPORT = os.path.join(ROOT, "data", "geo", "shapes_1836_report.csv")
R_KM = 6371.0088
MIN_KM2 = 20.0


def miller(x, y):
    return R_KM * math.radians(x), R_KM * 1.25 * math.log(math.tan(math.pi / 4 + 0.4 * math.radians(y)))


def project(geom):
    polys = [geom] if geom.geom_type == "Polygon" else list(geom.geoms)
    out = []
    for p in polys:
        ext = [miller(*c) for c in p.exterior.coords]
        holes = [[miller(*c) for c in r.coords] for r in p.interiors]
        out.append(make_valid(Polygon(ext, holes)))
    return unary_union(out)


# Terrain class (owner, 6 Dec 2026): inhospitable land is not a province for colonisation; it is
# drawn in the colour of its neighbour. Proposed for owner review; the list is data, not rules.
INHOSPITABLE = {
    "Canadian Arctic & Alaska": "proposed: Arctic tundra",
    "Greenland": "proposed: ice sheet",
    "The Libyan Desert": "proposed: hyper-arid desert",
    "The Western Sahara": "proposed: desert",
    "Yakutsk": "proposed: permafrost, very cold",
    "The Empty Quarter": "proposed: hyper-arid sand desert (Rub al Khali)",
}
# Empty land is not a province (owner, 6 Dec 2026). The Sahara is dropped from the map shapes; its
# sim id (SAH) stays in the sim until the sim split decision.
EMPTY_DROPPED = {"SAH"}

# The Kalahari & SWA is proposed colonizable (semi-arid, settled by Germany from 1884).


def approximate(method):
    return method != "single_polity"


def neighbours(features):
    """Each inhospitable province takes the colour of the colonizable province with the longest
    shared border; if it has none within 1 km, the nearest colonizable province."""
    shapes = {f["properties"]["id"]: shape(f["geometry"]) for f in features}
    ok = [k for k, f in zip(shapes, features) if f["properties"]["terrain"] == "colonizable"]
    out = {}
    for f in features:
        pid = f["properties"]["id"]
        if f["properties"]["terrain"] != "inhospitable":
            continue
        g = shapes[pid].buffer(1.0)
        touching = [(shapes[o].intersection(g).area, o) for o in ok if shapes[o].intersects(g)]
        out[pid] = max(touching)[1] if touching else min((shapes[o].distance(shapes[pid]), o) for o in ok)[1]
    return out


def main():
    data = json.load(open(SRC, encoding="utf-8"))
    features, report = [], []
    for f in sorted(data["features"], key=lambda x: x["properties"]["id"]):
        props = f["properties"]
        if props["id"] in EMPTY_DROPPED:
            continue
        geom = project(shape(f["geometry"])).simplify(2.0, preserve_topology=True)
        geom = unary_union([p for p in (geom.geoms if hasattr(geom, "geoms") else [geom])
                            if p.geom_type == "Polygon" and p.area >= MIN_KM2]) if not geom.is_empty else geom
        approx = approximate(props["method"])
        terrain = "inhospitable" if props["name"] in INHOSPITABLE else "colonizable"
        features.append({"type": "Feature",
                         "properties": {"id": props["id"], "name": props["name"],
                                        "polity_1836": props["polity_1836"], "method": props["method"],
                                        "approximate": approx, "terrain": terrain,
                                        "terrain_note": INHOSPITABLE.get(props["name"], ""),
                                        "area_km2": round(geom.area)},
                         "geometry": mapping(geom)})
        report.append([props["id"], props["name"], props["polity_1836"], props["method"],
                       "yes" if approx else "no", terrain, round(geom.area)])
    nb = neighbours(features)
    for f in features:
        if f["properties"]["id"] in nb:
            f["properties"]["neighbour_id"] = nb[f["properties"]["id"]]
    with open(OUT, "w", encoding="utf-8") as fh:
        json.dump({"type": "FeatureCollection", "crs_note": "Miller km, R=6371.0088",
                   "features": features}, fh, separators=(",", ":"))
    with open(REPORT, "w", encoding="utf-8", newline="") as fh:
        w = csv.writer(fh)
        w.writerow(["id", "name", "polity_1836", "method", "approximate", "terrain", "area_km2"])
        w.writerows(report)
    print(f"features {len(features)}, approximate {sum(1 for r in report if r[4] == 'yes')}")


if __name__ == "__main__":
    main()
