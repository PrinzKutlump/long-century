#!/usr/bin/env python3
"""MAP4d (B425): gate that every land pixel belongs to a province.

Loads Natural Earth 10m land from data/raw/geo/natural_earth/ne_10m_land.zip,
clips it to latitude -60..80, projects to Miller kilometres (R=6371.0088, same
formula as tools/gis_land.py and data/geo/provinces_1836_km.geojson), and
rasterises land and the union of the 415 province shapes on a 15 km grid.
Uncovered land is measured and connected uncovered regions over 5,000 km2 are
listed with their centre (lon, lat). Exits 1 when uncovered land is over 1%.
"""
import json
import math
import os
import struct
import sys
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LAND_ZIP = os.path.join(ROOT, "data", "raw", "geo", "natural_earth", "ne_10m_land.zip")
PROVINCES = os.path.join(ROOT, "data", "geo", "provinces_1836_km.geojson")
R_KM = 6371.0088
LAT_MIN, LAT_MAX = -60.0, 80.0
CELL_KM = 15.0
GAP_KM2 = 5000.0


def miller(lon, lat):
    x = R_KM * math.radians(lon)
    y = R_KM * 1.25 * math.log(math.tan(math.pi / 4 + 0.4 * math.radians(lat)))
    return x, y


def inverse_miller(x, y):
    lon = math.degrees(x / R_KM)
    lat = math.degrees((math.atan(math.exp(y / (R_KM * 1.25))) - math.pi / 4) / 0.4)
    return lon, lat


def grid_bounds():
    xmin, xmax = miller(-180.0, 0.0)[0], miller(180.0, 0.0)[0]
    ymin, ymax = miller(0.0, LAT_MIN)[1], miller(0.0, LAT_MAX)[1]
    cols = math.ceil((xmax - xmin) / CELL_KM)
    rows = math.ceil((ymax - ymin) / CELL_KM)
    return xmin, ymin, cols, rows


def clip_y(ring, ymin, ymax):
    for bound, above in ((ymin, True), (ymax, False)):
        if not ring:
            return []
        out = []
        px, py = ring[-1]
        pin = py >= bound if above else py <= bound
        for cx, cy in ring:
            cin = cy >= bound if above else cy <= bound
            if cin != pin:
                denominator = cy - py
                if denominator != 0:
                    t = (bound - py) / denominator
                    out.append((px + t * (cx - px), bound))
            if cin:
                out.append((cx, cy))
            px, py, pin = cx, cy, cin
        ring = out
    return ring


def load_land(path):
    with zipfile.ZipFile(path) as archive:
        data = archive.read("ne_10m_land.shp")
    ymin, ymax = miller(0.0, LAT_MIN)[1], miller(0.0, LAT_MAX)[1]
    polygons = []
    pos = 100
    size = len(data)
    while pos + 8 <= size:
        _, words = struct.unpack_from(">2i", data, pos)
        pos += 8
        end = pos + words * 2
        shape_type = struct.unpack_from("<i", data, pos)[0]
        if shape_type == 5:
            nparts, npoints = struct.unpack_from("<2i", data, pos + 36)
            parts = struct.unpack_from("<%di" % nparts, data, pos + 44)
            point_pos = pos + 44 + 4 * nparts
            coords = struct.unpack_from("<%dd" % (npoints * 2), data, point_pos)
            bounds = list(parts) + [npoints]
            rings = []
            for i in range(nparts):
                ring = []
                for j in range(bounds[i], bounds[i + 1]):
                    lon = coords[2 * j]
                    lat = coords[2 * j + 1]
                    if lat < LAT_MIN or lat > LAT_MAX:
                        clipped_lat = min(LAT_MAX, max(LAT_MIN, lat))
                        ring.append(miller(lon, clipped_lat))
                    else:
                        ring.append(miller(lon, lat))
                if ring and ring[0] != ring[-1]:
                    ring.append(ring[0])
                clipped = clip_y(ring, ymin, ymax)
                if len(clipped) >= 3:
                    rings.append(clipped)
            if rings:
                polygons.append(rings)
        pos = end
    return polygons


def load_provinces(path):
    with open(path, encoding="utf-8") as handle:
        doc = json.load(handle)
    polygons = []
    for feature in doc.get("features", []):
        geometry = feature.get("geometry") or {}
        kind = geometry.get("type")
        coords = geometry.get("coordinates") or []
        parts = coords if kind == "MultiPolygon" else [coords] if kind == "Polygon" else []
        for part in parts:
            rings = []
            for ring in part:
                points = [(float(p[0]), float(p[1])) for p in ring]
                if len(points) >= 3:
                    rings.append(points)
            if rings:
                polygons.append(rings)
    return polygons


def rasterize(polygons, xmin, ymin, cell, cols, rows):
    mask = bytearray(cols * rows)
    ones = bytes([1]) * cols
    for rings in polygons:
        row_edges = {}
        for ring in rings:
            n = len(ring)
            for i in range(n):
                x1, y1 = ring[i]
                x2, y2 = ring[(i + 1) % n]
                if y1 == y2:
                    continue
                ylo, yhi = (y1, y2) if y1 < y2 else (y2, y1)
                r0 = math.ceil((ylo - ymin) / cell - 0.5)
                r1 = math.floor((yhi - ymin) / cell - 0.5 - 1e-12)
                if r1 < r0:
                    continue
                r0 = max(0, r0)
                r1 = min(rows - 1, r1)
                slope = (x2 - x1) / (y2 - y1)
                for r in range(r0, r1 + 1):
                    yc = ymin + (r + 0.5) * cell
                    row_edges.setdefault(r, []).append(x1 + (yc - y1) * slope)
        for r, xs in row_edges.items():
            if len(xs) < 2:
                continue
            xs.sort()
            base = r * cols
            for k in range(0, len(xs) - 1, 2):
                i0 = math.ceil((xs[k] - xmin) / cell - 0.5)
                i1 = math.ceil((xs[k + 1] - xmin) / cell - 0.5)
                i0 = max(0, i0)
                i1 = min(cols, i1)
                if i1 > i0:
                    mask[base + i0:base + i1] = ones[:i1 - i0]
    return mask


def uncovered_regions(land, provinces, xmin, ymin, cell, cols, rows):
    uncovered = bytearray(cols * rows)
    land_cells = 0
    uncovered_cells = 0
    for idx, value in enumerate(land):
        if value:
            land_cells += 1
            if not provinces[idx]:
                uncovered[idx] = 1
                uncovered_cells += 1
    regions = []
    for start in range(len(uncovered)):
        if not uncovered[start]:
            continue
        stack = [start]
        uncovered[start] = 0
        count = 0
        sx = sy = 0.0
        while stack:
            cur = stack.pop()
            cr, cc = divmod(cur, cols)
            count += 1
            sx += xmin + (cc + 0.5) * cell
            sy += ymin + (cr + 0.5) * cell
            if cc > 0 and uncovered[cur - 1]:
                uncovered[cur - 1] = 0
                stack.append(cur - 1)
            if cc + 1 < cols and uncovered[cur + 1]:
                uncovered[cur + 1] = 0
                stack.append(cur + 1)
            if cr > 0 and uncovered[cur - cols]:
                uncovered[cur - cols] = 0
                stack.append(cur - cols)
            if cr + 1 < rows and uncovered[cur + cols]:
                uncovered[cur + cols] = 0
                stack.append(cur + cols)
        area = count * cell * cell
        if area > GAP_KM2:
            regions.append((area, sx / count, sy / count))
    regions.sort(key=lambda item: -item[0])
    land_area = land_cells * cell * cell
    uncovered_area = uncovered_cells * cell * cell
    share = uncovered_area / land_area if land_area else 0.0
    return land_area, uncovered_area, share, regions


def real_run():
    if not os.path.exists(LAND_ZIP):
        sys.exit("missing input " + LAND_ZIP)
    if not os.path.exists(PROVINCES):
        sys.exit("missing input " + PROVINCES)
    xmin, ymin, cols, rows = grid_bounds()
    land_polys = load_land(LAND_ZIP)
    province_polys = load_provinces(PROVINCES)
    land = rasterize(land_polys, xmin, ymin, CELL_KM, cols, rows)
    provinces = rasterize(province_polys, xmin, ymin, CELL_KM, cols, rows)
    land_area, uncovered_area, share, regions = uncovered_regions(
        land, provinces, xmin, ymin, CELL_KM, cols, rows)
    print(f"uncovered {uncovered_area:,.0f} km2 ({share * 100:.2f}% of {land_area:,.0f} land km2); "
          f"{len(regions)} gap(s) over {GAP_KM2:.0f} km2")
    for number, (area, x, y) in enumerate(regions, 1):
        lon, lat = inverse_miller(x, y)
        print(f"gap {number}: {area:,.0f} km2 centre {lon:.2f}, {lat:.2f}")
    return 1 if share > 0.01 else 0


def selftest():
    xmin = ymin = 0.0
    cell = 10.0
    cols = rows = 40
    land_polys = [[[(0.0, 0.0), (400.0, 0.0), (400.0, 400.0), (0.0, 400.0), (0.0, 0.0)]]]
    outer = [(0.0, 0.0), (400.0, 0.0), (400.0, 400.0), (0.0, 400.0), (0.0, 0.0)]
    hole = [(150.0, 150.0), (150.0, 250.0), (250.0, 250.0), (250.0, 150.0), (150.0, 150.0)]
    province_polys = [[outer, hole]]
    land = rasterize(land_polys, xmin, ymin, cell, cols, rows)
    provinces = rasterize(province_polys, xmin, ymin, cell, cols, rows)
    land_area, uncovered_area, share, regions = uncovered_regions(
        land, provinces, xmin, ymin, cell, cols, rows)
    ok = (abs(land_area - 160000.0) < 1e-6 and abs(uncovered_area - 10000.0) < 1e-6 and
          len(regions) == 1 and abs(regions[0][0] - 10000.0) < 1e-6)
    if ok:
        area, x, y = regions[0]
        print(f"selftest ok: square 400 km with 100 km hole -> uncovered {uncovered_area:,.0f} km2 "
              f"({share * 100:.2f}%), hole {area:,.0f} km2 at {x:.0f}, {y:.0f}")
        return 0
    print(f"selftest FAIL: land={land_area} uncovered={uncovered_area} regions={len(regions)}")
    return 1


def main():
    if "--selftest" in sys.argv[1:]:
        return selftest()
    return real_run()


if __name__ == "__main__":
    sys.exit(main())
