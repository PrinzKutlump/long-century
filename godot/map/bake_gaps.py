"""Fill owned land that the 415 shapes miss (owner, 23 Dec 2026).

The shape set leaves land with no shape although the simulation owns it (mainland Denmark, western
Belarus, most of Algeria and Libya, ...). Each Natural Earth region that is partly uncovered is given to a
shape: in Europe (no unclaimed land in 1836) the owned shape that borders it most; elsewhere the shape of
the simulation province that the old game's map draws there, when that province has an owner.
Unowned land stays pale. Drawing and tapping only: the simulation and the shape file are unchanged.
"""

import re

import numpy as np
from PIL import Image, ImageDraw

BOX = (-11.0, 36.0, 40.0, 70.0)  # west, south, east, north (degrees)
MIN_SHARE = 0.25  # share of a region that must be uncovered
MIN_PIXELS = 4
REACH = (2, 6, 14, 28)  # pixels to look around a region for an owned neighbour


def in_box(ring):
    lons = [p[0] for p in ring]
    lats = [p[1] for p in ring]
    return (BOX[0] <= sum(lons) / len(lons) <= BOX[2]) and (BOX[1] <= sum(lats) / len(lats) <= BOX[3])


class OldMap:
    """The old game's province outlines, reached from the new map through nearby matching centres."""

    def __init__(self, provinces, records):
        self.outlines = []  # (sim id, [(x, y), ...])
        for province in provinces:
            for part in province["d"].split("M")[1:]:
                numbers = [float(v) for v in re.findall(r"-?\d+(?:\.\d+)?", part)]
                self.outlines.append((province["id"], list(zip(numbers[0::2], numbers[1::2]))))
        centres = {p["id"]: (p["x"], p["y"]) for p in provinces}
        pairs = [(r["centre"], centres[r["sim"]]) for r in records if r["tag"] == r["sim"] and r["sim"] in centres]
        self.new = np.array([p[0] for p in pairs], float)
        old = np.array([p[1] for p in pairs], float)
        design = np.hstack([self.new, np.ones((len(pairs), 1))])
        self.affine = np.linalg.lstsq(design, old, rcond=None)[0]
        self.drift = old - design @ self.affine

    def sim_at(self, x, y):
        """The old map's province at a new-map pixel, or "" where it draws none."""
        away = np.hypot(self.new[:, 0] - x, self.new[:, 1] - y)
        near = np.argsort(away)[:6]
        weight = 1.0 / (away[near] ** 2 + 25.0)
        px, py = np.array([x, y, 1.0]) @ self.affine + (weight[:, None] * self.drift[near]).sum(0) / weight.sum()
        for sim, points in self.outlines:
            inside = False
            for (ax, ay), (bx, by) in zip(points, points[1:] + points[:1]):
                if (ay > py) != (by > py) and px < (bx - ax) * (py - ay) / (by - ay) + ax:
                    inside = not inside
            if inside:
                return sim
        return ""


def label_point(mask, seed):
    """A roomy point of the connected part of `mask` holding `seed` (else its largest part)."""
    small = mask[::2, ::2]
    seen = np.zeros_like(small)
    parts = []
    for start in zip(*np.nonzero(small)):
        if seen[start]:
            continue
        seen[start] = True
        stack, part = [start], []
        while stack:
            y, x = stack.pop()
            part.append((y, x))
            for ny, nx in ((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)):
                if 0 <= ny < small.shape[0] and 0 <= nx < small.shape[1] and small[ny, nx] and not seen[ny, nx]:
                    seen[ny, nx] = True
                    stack.append((ny, nx))
        parts.append(part)
    if not parts:
        return None
    home = (seed[1] // 2, seed[0] // 2)
    chosen = next((p for p in parts if home in p), max(parts, key=len))
    keep = np.zeros_like(small)
    ys, xs = np.array(chosen).T
    keep[ys, xs] = True
    # Peel the edge off until nothing is left; the last pixels are the farthest from any border.
    core = keep
    while True:
        inner = core.copy()
        inner[1:, :] &= core[:-1, :]
        inner[:-1, :] &= core[1:, :]
        inner[:, 1:] &= core[:, :-1]
        inner[:, :-1] &= core[:, 1:]
        inner[0, :] = inner[-1, :] = False
        if not inner.any():
            break
        core = inner
    ys, xs = np.nonzero(core)
    nearest = int(np.argmin((ys - ys.mean()) ** 2 + (xs - xs.mean()) ** 2))
    x, y = int(xs[nearest]) * 2, int(ys[nearest]) * 2
    return (x, y) if mask[y, x] else (int(xs[nearest]) * 2, int(ys[nearest]) * 2)


def fill_gaps(image, land, owned, project, old_map, shape_of_sim):
    """Paints uncovered pixels of `image` and returns [{"i": shape id, "r": flat ring}].

    land: lon/lat outer rings. owned(id): True when that shape has an owner. project(lon, lat) -> pixel.
    """
    pixels = np.array(image, dtype=np.uint8)
    ids = pixels[:, :, 0].astype(np.int32) + 256 * pixels[:, :, 1].astype(np.int32)
    original = ids.copy()
    height, width = ids.shape
    gaps = []
    for ring in land:
        points = [project(lon, lat) for lon, lat in ring]
        pad = REACH[-1] + 1
        left = max(0, int(min(p[0] for p in points)) - pad)
        top = max(0, int(min(p[1] for p in points)) - pad)
        right = min(width, int(max(p[0] for p in points)) + pad)
        bottom = min(height, int(max(p[1] for p in points)) + pad)
        stamp = Image.new("L", (right - left, bottom - top), 0)
        ImageDraw.Draw(stamp).polygon([(x - left, y - top) for x, y in points], fill=1)
        mask = np.array(stamp, dtype=bool)
        window = original[top:bottom, left:right]
        hole = mask & (window == 0)
        if hole.sum() < MIN_PIXELS or hole.sum() < MIN_SHARE * mask.sum():
            continue
        shape = 0
        if in_box(ring):
            for reach in REACH:
                grown = mask.copy()
                for _ in range(reach):
                    grown[1:, :] |= grown[:-1, :].copy()
                    grown[:-1, :] |= grown[1:, :].copy()
                    grown[:, 1:] |= grown[:, :-1].copy()
                    grown[:, :-1] |= grown[:, 1:].copy()
                near = window[grown & (window > 0)]
                counts = np.bincount(near) if near.size else []
                best = [i for i in np.argsort(counts)[::-1] if counts[i] and owned(int(i))]
                if best:
                    shape = int(best[0])
                    break
        else:
            ys, xs = np.nonzero(hole)
            middle = int(np.argmin((xs - xs.mean()) ** 2 + (ys - ys.mean()) ** 2))
            shape = shape_of_sim.get(old_map.sim_at(left + int(xs[middle]), top + int(ys[middle])), 0)
            if shape and not owned(shape):
                shape = 0
        if not shape:
            continue
        target = ids[top:bottom, left:right]
        target[mask & (target == 0)] = shape
        gaps.append({"i": shape, "r": [round(v, 1) for point in points for v in point]})
    painted = np.zeros_like(pixels)
    painted[:, :, 0] = ids & 255
    painted[:, :, 1] = ids >> 8
    image.paste(Image.fromarray(painted, "RGB"))
    return gaps
