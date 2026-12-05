#!/usr/bin/env python3
"""GIS1a: Natural Earth 10m land minus lakes -> Miller projection -> simplified land mask.

One command: python3 tools/gis_land.py   (writes assets/map/land.geojson)
Input : data/raw/geo/natural_earth/ne_10m_land.zip, ne_10m_lakes.zip (public domain)
Output: assets/map/land.geojson, one Polygon per feature, sorted, coordinates in Miller
        kilometres (x east, y north, origin lon 0 lat 0, sphere radius 6371.0088 km),
        rounded to 0.1 km. Same input gives the same bytes. Presentation data only.
"""
import hashlib, json, math, os, sys, warnings
warnings.filterwarnings("ignore", category=DeprecationWarning)
import geopandas as gpd
from shapely.geometry import MultiPolygon, Polygon, box
from shapely.ops import transform

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "data", "raw", "geo", "natural_earth")
OUT = os.path.join(ROOT, "assets", "map", "land.geojson")
R_KM = 6371.0088
LAT_MIN, LAT_MAX = -60.0, 80.0  # same clip as data/raw/geo/SOURCES.md
TOL_KM = 6.0         # Douglas-Peucker tolerance in projected km
MIN_AREA_KM2 = 150.0  # drop islets smaller than this
MIN_LAKE_KM2 = 2500.0  # only lakes this large are cut out of the land
DEC = 1               # decimals kept (0.1 km)


def miller(lon, lat):
    x = R_KM * math.radians(lon)
    y = R_KM * 1.25 * math.log(math.tan(math.pi / 4 + 0.4 * math.radians(lat)))
    return x, y


def project(geom):
    return transform(lambda xs, ys, zs=None: tuple(zip(*[miller(x, y) for x, y in zip(xs, ys)])), geom)


def load(name):
    gdf = gpd.read_file("zip://" + os.path.join(SRC, name))
    return gdf.clip(box(-180, LAT_MIN, 180, LAT_MAX)).geometry.make_valid()


def polys(g):
    if isinstance(g, Polygon):
        return [g]
    if isinstance(g, MultiPolygon):
        return list(g.geoms)
    return [p for s in getattr(g, "geoms", []) for p in polys(s)]


def ring(r):
    return [[round(x, DEC), round(y, DEC)] for x, y in r.coords]


def main():
    for n in ("ne_10m_land.zip", "ne_10m_lakes.zip"):
        if not os.path.exists(os.path.join(SRC, n)):
            sys.exit("missing input " + os.path.join(SRC, n))
    land = [project(g) for g in load("ne_10m_land.zip")]
    lakes = [g for g in (project(g) for g in load("ne_10m_lakes.zip")) if g.area >= MIN_LAKE_KM2]
    from shapely.ops import unary_union
    mask = unary_union(land)
    if lakes:
        mask = mask.difference(unary_union(lakes))
    out = []
    for p in polys(mask):
        if p.area < MIN_AREA_KM2:
            continue
        s = p.simplify(TOL_KM, preserve_topology=True)
        for q in polys(s):
            if q.area < MIN_AREA_KM2 or q.is_empty:
                continue
            q = Polygon(q.exterior, [h for h in q.interiors if Polygon(h).area >= MIN_AREA_KM2])
            out.append(q)
    out.sort(key=lambda q: (-round(q.area, 1), q.exterior.coords[0]))
    feats = [{"type": "Feature", "properties": {"id": i, "area_km2": round(q.area)},
              "geometry": {"type": "Polygon", "coordinates": [ring(q.exterior)] + [ring(h) for h in q.interiors]}}
             for i, q in enumerate(out)]
    doc = {"type": "FeatureCollection", "name": "land",
           "crs_note": "Miller cylindrical, km, sphere R=6371.0088, origin lon0 lat0, y north; lat -60..80",
           "features": feats}
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    data = (json.dumps(doc, separators=(",", ":")) + "\n").encode("utf-8")
    with open(OUT, "wb") as f:
        f.write(data)
    print(f"wrote {os.path.relpath(OUT, ROOT)}: {len(data)} bytes ({len(data) / 1024:.1f} KB), "
          f"{len(feats)} features, sha256 {hashlib.sha256(data).hexdigest()}")
    if len(data) >= 1024 * 1024:
        sys.exit("FAIL: over 1 MB; raise TOL_KM or MIN_AREA_KM2")


if __name__ == "__main__":
    main()
