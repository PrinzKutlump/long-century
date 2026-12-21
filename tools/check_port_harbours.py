"""MAP4c (#1544, B424): read-only harbour distance check for the 16 snapped ports.

Reads data/geo/problem_spots_415.json, data/geo/anchors.csv and Natural Earth ne_10m_coastline.zip,
prints one row per listed port (id, anchor_place, distance km), and writes docs/audit/MAP_PORT_CHECK_415.md.
Changes no map data.
"""
import csv
import json
import math
import struct
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SPOTS = ROOT / "data/geo/problem_spots_415.json"
ANCHORS = ROOT / "data/geo/anchors.csv"
COAST = ROOT / "data/raw/geo/natural_earth/ne_10m_coastline.zip"
REPORT = ROOT / "docs/audit/MAP_PORT_CHECK_415.md"
INLAND = {"RWP"}
THRESHOLD_KM = 30.0
EARTH_KM = 6371.0


def coast_vertices():
    with zipfile.ZipFile(COAST) as archive:
        shp_name = next(name for name in archive.namelist() if name.lower().endswith(".shp"))
        data = archive.read(shp_name)
    vertices = []
    offset = 100
    while offset + 8 <= len(data):
        _, words = struct.unpack_from(">ii", data, offset)
        offset += 8
        length = words * 2
        if length < 4 or offset + length > len(data):
            break
        record = data[offset:offset + length]
        offset += length
        shape = struct.unpack_from("<i", record, 0)[0]
        if shape != 3 or len(record) < 44:
            continue
        parts, points = struct.unpack_from("<ii", record, 36)
        points_offset = 44 + 4 * parts
        if points < 0 or len(record) < points_offset + 16 * points:
            continue
        for index in range(points):
            x, y = struct.unpack_from("<dd", record, points_offset + 16 * index)
            vertices.append((x, y))
    return vertices


def haversine_km(lon1, lat1, lon2, lat2):
    p1 = math.radians(lat1)
    p2 = math.radians(lat2)
    dp = math.radians(lat2 - lat1)
    dl = math.radians(lon2 - lon1)
    a = math.sin(dp / 2) ** 2 + math.cos(p1) * math.cos(p2) * math.sin(dl / 2) ** 2
    return 2 * EARTH_KM * math.asin(min(1.0, math.sqrt(a)))


def nearest_coast_km(lon, lat, vertices):
    best = math.inf
    for vlon, vlat in vertices:
        if abs(vlat - lat) <= 2.0 and abs(vlon - lon) <= 2.0:
            distance = haversine_km(lon, lat, vlon, vlat)
            if distance < best:
                best = distance
    if best == math.inf:
        for vlon, vlat in vertices:
            distance = haversine_km(lon, lat, vlon, vlat)
            if distance < best:
                best = distance
    return best


def load_rows(vertices):
    spots = json.loads(SPOTS.read_text(encoding="utf-8"))
    port_ids = sorted(pid for pid, notes in spots.items()
                      if any("port snapped to coast" in note for note in notes))
    anchors = {row["id"]: row for row in csv.DictReader(ANCHORS.open(encoding="utf-8"))}
    rows = []
    for pid in port_ids:
        anchor = anchors[pid]
        lon = float(anchor["lon"])
        lat = float(anchor["lat"])
        distance = nearest_coast_km(lon, lat, vertices)
        rows.append((pid, anchor["anchor_place"], distance))
    return rows


def write_report(rows):
    lines = [
        "# Port harbour check (MAP4c, B424)",
        "",
        "Read-only check of the 16 port anchors flagged \"port snapped to coast\" in "
        "`data/geo/problem_spots_415.json`. No map data, shape or anchor is changed.",
        "",
        "## Method",
        "- Parse coastline polyline vertices (shape type 3) from Natural Earth "
        "`ne_10m_coastline.zip` using only the Python standard library.",
        "- Read each port's anchor longitude, latitude and `anchor_place` from `data/geo/anchors.csv`.",
        "- Measure the haversine distance in km to the nearest coastline vertex and flag ports over 30 km.",
        "",
        "| id | anchor_place | distance_km |",
        "|---|---|---:|",
    ]
    for pid, place, distance in rows:
        lines.append(f"| {pid} | {place} | {distance:.1f} |")
    lines.extend(["", "## Ports more than 30 km from the coast", ""])
    far = [(pid, place, distance) for pid, place, distance in rows
           if pid not in INLAND and distance > THRESHOLD_KM]
    if far:
        for pid, place, distance in far:
            lines.append(f"- {pid} ({place}): {distance:.1f} km")
    else:
        lines.append("none")
    lines.extend(["", "## Inland by design", ""])
    for pid, place, distance in rows:
        if pid in INLAND:
            lines.append(f"- {pid} ({place}): {distance:.1f} km; inland by design, not counted against the 30 km threshold")
    if not any(pid in INLAND for pid, _, _ in rows):
        lines.append("none")
    lines.append("")
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text("\n".join(lines), encoding="utf-8", newline="\n")


def main():
    vertices = coast_vertices()
    rows = load_rows(vertices)
    write_report(rows)
    for pid, place, distance in rows:
        print(f"{pid}\t{place}\t{distance:.1f}")


if __name__ == "__main__":
    main()
