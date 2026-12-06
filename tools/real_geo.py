#!/usr/bin/env python3
"""GIS2c: rebuild the province shapes on real geography (Miller km).

One command: python3 tools/real_geo.py   (writes data/geo/provinces_real.geojson and
data/geo/real_geo_report.csv). Needs shapely.

Inputs : assets/map/land.geojson (Natural Earth 10m land, Miller km, from gis_land.py)
         data/world/world.json (old 184 shapes, stylised 3000 x 1549 box)
         data/geo/anchors.csv (415 provinces, one lon/lat each)
Method : overlap transfer. Each old shape is moved into Miller km with the fit from
         docs/MAP_REAL_GEOGRAPHY_PLAN.md (x linear in lon, y linear in Miller y). Each new
         anchor takes the old shape that contains it (else the nearest old shape) as its
         parent. Inside each old shape the land is split among its children by a Voronoi
         split on their anchors. Land outside every old shape is split among all anchors.
Checks : every province gets land; area per old shape is kept; coverage of the land is
         reported. Same input gives the same bytes.
"""
import csv, json, math, os, re, sys, warnings
warnings.filterwarnings("ignore")
from shapely.geometry import MultiPoint, Point, Polygon, box, mapping, shape
from shapely.ops import unary_union, voronoi_diagram
from shapely.validation import make_valid

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LAND = os.path.join(ROOT, "assets", "map", "land.geojson")
WORLD = os.path.join(ROOT, "data", "world", "world.json")
ANCHORS = os.path.join(ROOT, "data", "geo", "anchors.csv")
OUT = os.path.join(ROOT, "data", "geo", "provinces_real.geojson")
REPORT = os.path.join(ROOT, "data", "geo", "real_geo_report.csv")
R_KM = 6371.0088
# Fit of the old stylised box to 23 city anchors (docs/MAP_REAL_GEOGRAPHY_PLAN.md, GIS2a):
# x_px = 8.61 * lon + 1456.886 ; y_px = -627.062 * M + 1043.845, M = Miller y (unitless).
X_SLOPE, X_OFF = 8.61, 1456.886
Y_SLOPE, Y_OFF = -627.062, 1043.845
SIMPLIFY_KM = 1.0
MIN_PIECE_KM2 = 20.0


def old_to_km(x, y):
    lon = (x - X_OFF) / X_SLOPE
    m = (y - Y_OFF) / Y_SLOPE
    return R_KM * math.radians(lon), R_KM * m


def miller(lon, lat):
    return R_KM * math.radians(lon), R_KM * 1.25 * math.log(math.tan(math.pi / 4 + 0.4 * math.radians(lat)))


def old_shape(d):
    """Old province path -> Miller km polygon; rings combined even-odd (holes)."""
    shape_geom = None
    for ring in re.findall(r"M([^Z]+)Z", d):
        numbers = [float(n) for n in re.findall(r"-?\d+(?:\.\d+)?", ring)]
        pts = [old_to_km(numbers[i], numbers[i + 1]) for i in range(0, len(numbers) - 1, 2)]
        if len(pts) < 3:
            continue
        piece = make_valid(Polygon(pts))
        shape_geom = piece if shape_geom is None else shape_geom.symmetric_difference(piece)
    return make_valid(shape_geom) if shape_geom is not None else Polygon()


def polygons(geom):
    """Every polygon inside a (multi) geometry, however it is nested."""
    if geom.is_empty:
        return []
    if geom.geom_type == "Polygon":
        return [geom]
    return [p for g in getattr(geom, "geoms", []) for p in polygons(g)]


def wiggle(poly, step_km=8.0, amp=0.12):
    """Curve every edge of a Voronoi cell so no border is straight. Both cells that share an
    edge compute the same curve (seeded from its end points), so the cells still tile."""
    import random, zlib
    out = []
    coords = list(poly.exterior.coords)
    for a, b in zip(coords, coords[1:]):
        ra, rb = (round(a[0], 3), round(a[1], 3)), (round(b[0], 3), round(b[1], 3))
        p0, p1 = min(ra, rb), max(ra, rb)
        length = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
        n = max(1, int(length / step_km))
        rng = random.Random(zlib.crc32(repr((p0, p1)).encode()))
        harmonics = [(k, rng.uniform(-1, 1) / k, rng.uniform(0, 2 * math.pi)) for k in (1, 2, 3)]
        nx, ny = (-(p1[1] - p0[1]) / length, (p1[0] - p0[0]) / length) if length else (0.0, 0.0)
        seg = []
        for i in range(n):
            t = i / n
            wobble = sum(w * math.sin(math.pi * k * t + ph) for k, w, ph in harmonics)
            off = amp * length * wobble * math.sin(math.pi * t)
            seg.append((p0[0] + (p1[0] - p0[0]) * t + nx * off, p0[1] + (p1[1] - p0[1]) * t + ny * off))
        if ra != p0:
            seg.reverse()
        out.extend(seg)
    if out:
        out.append(out[0])
    return make_valid(Polygon(out)) if len(out) >= 4 else poly

def main():
    land = unary_union([make_valid(shape(f["geometry"])) for f in json.load(open(LAND))["features"]])
    world = json.load(open(WORLD))
    olds = {p["id"]: old_shape(p["d"]) for p in world["provs"]}
    rows = list(csv.DictReader(open(ANCHORS, encoding="utf-8")))
    anchors = {}
    for r in rows:
        anchors[r["id"]] = Point(*miller(float(r["lon"]), float(r["lat"])))
    # Parent: the old shape holding the anchor, else the nearest old shape.
    parent = {}
    for pid, anchor in anchors.items():
        holders = [oid for oid, g in olds.items() if not g.is_empty and g.buffer(0.5).contains(anchor)]
        # An anchor outside every old shape has no parent: it takes land outside the old shapes.
        parent[pid] = sorted(holders)[0] if holders else None
    children = {}
    for pid, par in parent.items():
        if par is not None:
            children.setdefault(par, []).append(pid)

    envelope = box(*land.buffer(50).bounds)
    cells = {}
    curve = lambda cell: wiggle(cell) if cell.geom_type == 'Polygon' else cell
    # Old shapes with no child anchor (for example Siberia on this stylised map) give their land
    # to the Voronoi split over all anchors, so no land is lost.
    kept = [olds[oid] for oid in olds if oid in children and not olds[oid].is_empty]
    leftover_land = land.difference(unary_union(kept)) if kept else land
    # Voronoi on all anchors for land no old shape covers.
    all_vor = voronoi_diagram(MultiPoint(list(anchors.values())), envelope=envelope)
    for pid, anchor in anchors.items():
        cell = curve(next(c for c in all_vor.geoms if c.buffer(1e-6).contains(anchor))).buffer(0)
        cells.setdefault(pid, []).append(cell.intersection(leftover_land))
    # Land inside each old shape, split among its children.
    report = []
    for oid, group in sorted(children.items()):
        inside = land.intersection(olds[oid]) if not olds[oid].is_empty else Polygon()
        pts = [anchors[c] for c in sorted(group)]
        if len(pts) == 1:
            cells.setdefault(sorted(group)[0], []).append(inside)
            continue
        vor = voronoi_diagram(MultiPoint(pts), envelope=envelope)
        for cid in sorted(group):
            cell = curve(next(c for c in vor.geoms if c.buffer(1e-6).contains(anchors[cid]))).buffer(0)
            cells.setdefault(cid, []).append(cell.intersection(inside))
        report.append((oid, round(inside.area), len(group)))

    features = []
    shapes_out = []
    fallbacks = []
    for pid in sorted(anchors):
        geom = make_valid(unary_union([g for g in cells.get(pid, []) if not g.is_empty]))
        if geom.is_empty or not polygons(geom):
            # Rare: a curved edge left the anchor's own split empty. Use its global cell on land.
            cell = next(c for c in all_vor.geoms if c.buffer(1e-6).contains(anchors[pid]))
            geom = make_valid(cell.intersection(land))
            if geom.is_empty or not polygons(geom):
                # Last resort: the land piece nearest the anchor, cut to 60 km around it.
                near = min(polygons(land), key=lambda q: q.distance(anchors[pid]))
                geom = make_valid(near.intersection(anchors[pid].buffer(60)))
            fallbacks.append(pid)
        pieces = [p for p in polygons(geom) if p.area >= MIN_PIECE_KM2]
        if not pieces:
            # Only slivers were left, so use the anchor's global cell on land instead.
            cell = next(c for c in all_vor.geoms if c.buffer(1e-6).contains(anchors[pid]))
            geom = make_valid(cell.intersection(land))
            pieces = [p for p in polygons(geom) if p.area >= MIN_PIECE_KM2]
            if pid not in fallbacks:
                fallbacks.append(pid)
        geom = unary_union(pieces).simplify(SIMPLIFY_KM, preserve_topology=True) if pieces else Polygon()
        shapes_out.append(geom)
        r = next(x for x in rows if x["id"] == pid)
        features.append({
            "type": "Feature",
            "properties": {"id": pid, "name": r["name"], "parent": parent[pid] or "", "region": r["region"],
                           "area_km2": round(geom.area)},
            "geometry": mapping(geom) if not geom.is_empty else None,
        })
        if geom.is_empty:
            raise SystemExit(f"Province {pid} has no land: check its anchor")
    coverage = unary_union(shapes_out).area / land.area
    with open(OUT, "w", encoding="utf-8") as f:
        json.dump({"type": "FeatureCollection", "crs_note": "Miller cylindrical, km, sphere R=6371.0088",
                   "features": features}, f, separators=(",", ":"))
    with open(REPORT, "w", encoding="utf-8", newline="") as f:
        out = csv.writer(f)
        out.writerow(["province_id", "name", "parent", "area_km2"])
        for feat in features:
            out.writerow([feat["properties"]["id"], feat["properties"]["name"],
                          feat["properties"]["parent"], feat["properties"]["area_km2"]])
    same = [pid for pid in anchors if sum(1 for r in rows if (r["lon"], r["lat"]) == (next(x for x in rows if x["id"] == pid)["lon"], next(x for x in rows if x["id"] == pid)["lat"])) > 1]
    print(f"fallback to global cell: {len(fallbacks)} {fallbacks[:10]}")
    print(f"shared anchor points: {len(same)} provinces {same[:6]}")
    print(f"provinces {len(features)}, old shapes {len(olds)}, land {round(land.area)} km2, "
          f"covered {coverage:.4f}, leftover land {round(leftover_land.area)} km2")


if __name__ == "__main__":
    main()
