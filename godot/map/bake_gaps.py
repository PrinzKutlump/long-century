"""Fill owned land that the 415 shapes miss (owner, 23 Dec 2026).

The shape set leaves land with no shape although the simulation owns it (mainland Denmark, western
Belarus, most of Algeria and Libya, ...). Each Natural Earth region that is partly uncovered is given to a
shape in Europe (no unclaimed land in 1836): the owned shape that borders it most. Elsewhere every
uncovered pixel goes to the simulation province the old game's map draws there, when it has an owner, so
deserts follow the old map's large shapes, not modern district boxes. Unowned land stays pale. Drawing and tapping only: the simulation and the shape file are unchanged.
"""

import re

import numpy as np
from PIL import Image, ImageDraw

BOX = (-11.0, 36.0, 40.0, 70.0)  # west, south, east, north (degrees)
MIN_SHARE = 0.25  # share of a region that must be uncovered
MIN_PIXELS = 4
REACH = (2, 6, 14, 28)  # pixels to look around a region for an owned neighbour
GRID = 8  # pixels between the points where the old map's position is worked out
TILE = 384  # pixels; large areas are cut up so their outlines stay simple to fill
MIN_PATCH = 40  # pixels; smaller slivers between the two maps stay as they are
SIMPLIFY = 1.6  # pixels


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

    def picture(self, width, height, value_of):
        """value_of(sim id) for every new-map pixel, by where the old map's outlines fall there."""
        old_size = (3000, 1549)
        drawn = Image.new("I", old_size, 0)
        pen = ImageDraw.Draw(drawn)
        for sim, points in self.outlines:
            if len(points) > 2 and value_of(sim):
                pen.polygon(points, fill=value_of(sim))
        old = np.array(drawn, np.int32)
        # Where each grid point lands in the old map: affine plus the drift of the six nearest centres.
        ys, xs = np.mgrid[0:height:GRID, 0:width:GRID]
        grid = np.stack([xs.ravel() + GRID / 2, ys.ravel() + GRID / 2], 1)
        where = np.empty_like(grid)
        for start in range(0, len(grid), 20000):
            part = grid[start:start + 20000]
            away = ((part[:, None, :] - self.new[None, :, :]) ** 2).sum(2)
            near = np.argpartition(away, 6, axis=1)[:, :6]
            weight = 1.0 / (np.take_along_axis(away, near, 1) + 25.0)
            shift = (weight[:, :, None] * self.drift[near]).sum(1) / weight.sum(1)[:, None]
            where[start:start + 20000] = np.hstack([part, np.ones((len(part), 1))]) @ self.affine + shift
        # Back to full size: interpolate the old-map position between grid points, then look it up.
        full = []
        for axis in (0, 1):
            coarse = Image.fromarray(where[:, axis].reshape(xs.shape).astype(np.float32), "F")
            full.append(np.array(coarse.resize((xs.shape[1] * GRID, xs.shape[0] * GRID), Image.BILINEAR))[:height, :width])
        px = np.clip(full[0].astype(np.int32), 0, old_size[0] - 1)
        py = np.clip(full[1].astype(np.int32), 0, old_size[1] - 1)
        return old[py, px]


def _simplify(points, tolerance):
    """Douglas-Peucker on an open chain."""
    keep = np.zeros(len(points), bool)
    keep[0] = keep[-1] = True
    stack = [(0, len(points) - 1)]
    while stack:
        first, last = stack.pop()
        if last - first < 2:
            continue
        start, end = points[first], points[last]
        line = end - start
        length = np.hypot(*line)
        part = points[first + 1:last] - start
        away = np.hypot(*part.T) if length == 0 else np.abs(part[:, 0] * line[1] - part[:, 1] * line[0]) / length
        worst = int(np.argmax(away))
        if away[worst] > tolerance:
            middle = first + 1 + worst
            keep[middle] = True
            stack += [(first, middle), (middle, last)]
    return points[keep]


def trace(mask):
    """Outer outlines of a boolean picture as lists of pixel-corner points."""
    padded = np.pad(mask, 1)
    for _ in range(2):  # a diagonal touch would make an outline cross itself
        for dy, dx in ((0, 0), (0, 1)):
            a, b = padded[:-1, :-1], padded[1:, 1:]
            c, d = padded[:-1, 1:], padded[1:, :-1]
            c |= a & b & ~d & ~c
            a |= c & d & ~a & ~b
    inside = padded
    steps = {}
    # Directed pixel sides with the inside on the right: top, right, bottom, left.
    for (dy, dx), start, end in (((-1, 0), (0, 0), (1, 0)), ((0, 1), (1, 0), (1, 1)),
                                 ((1, 0), (1, 1), (0, 1)), ((0, -1), (0, 1), (0, 0))):
        side = inside & ~np.roll(inside, (-dy, -dx), (0, 1))
        for y, x in zip(*np.nonzero(side)):
            steps.setdefault((int(x) + start[0], int(y) + start[1]), []).append((int(x) + end[0], int(y) + end[1]))
    loops = []
    while steps:
        begin = next(iter(steps))
        loop, at = [], begin
        while at in steps:
            loop.append(at)
            following = steps[at].pop()
            if not steps[at]:
                del steps[at]
            at = following
        points = np.array(loop + [loop[0]], float) - 1.0  # undo the padding
        x, y = points[:, 0], points[:, 1]
        if np.dot(x[:-1], y[1:]) - np.dot(y[:-1], x[1:]) <= 0:
            continue  # a hole: whatever is inside it draws on top
        half = len(points) // 2
        ring = np.vstack([_simplify(points[:half + 1], SIMPLIFY)[:-1], _simplify(points[half:], SIMPLIFY)[:-1]])
        if len(ring) > 2:
            loops.append(ring)
    return loops


def _parts(mask):
    """Connected parts of a half-size picture of `mask`, as lists of (y, x)."""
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
    return parts


def _roomy(part):
    """The full-size pixel of a part that is farthest from its edge."""
    ys, xs = np.array(part).T
    top, left = ys.min() - 1, xs.min() - 1
    core = np.zeros((ys.max() - top + 2, xs.max() - left + 2), bool)
    core[ys - top, xs - left] = True
    while True:  # peel the edge off until nothing is left
        inner = core.copy()
        inner[1:, :] &= core[:-1, :]
        inner[:-1, :] &= core[1:, :]
        inner[:, 1:] &= core[:, :-1]
        inner[:, :-1] &= core[:, 1:]
        if not inner.any():
            break
        core = inner
    ys, xs = np.nonzero(core)
    nearest = int(np.argmin((ys - ys.mean()) ** 2 + (xs - xs.mean()) ** 2))
    return int(xs[nearest] + left) * 2, int(ys[nearest] + top) * 2


def label_points(mask, seed, reach, min_pixels):
    """Where a nation's name may go: near its capital first, then each other large separate part."""
    hx, hy = seed
    near = np.zeros_like(mask)
    near[max(0, hy - reach):hy + reach, max(0, hx - reach):hx + reach] = True
    home = (hy // 2, hx // 2)
    local = _parts(mask & near)
    if not local:
        return [seed]
    points = [_roomy(next((p for p in local if home in p), max(local, key=len)))]
    for part in _parts(mask):
        if len(part) * 4 >= min_pixels and (points[0][1] // 2, points[0][0] // 2) not in part:
            points.append(_roomy(part))
    return points


def fill_gaps(image, land, owned, project, old_map, shape_of_sim):
    """Paints uncovered pixels of `image` and returns [{"i": shape id, "r": flat ring}].

    land: lon/lat outer rings. owned(id): True when that shape has an owner. project(lon, lat) -> pixel.
    """
    pixels = np.array(image, dtype=np.uint8)
    ids = pixels[:, :, 0].astype(np.int32) + 256 * pixels[:, :, 1].astype(np.int32)
    original = ids.copy()
    height, width = ids.shape
    gaps = []
    all_land = Image.new("L", (width, height), 0)
    europe = Image.new("L", (width, height), 0)
    for ring in land:
        points = [project(lon, lat) for lon, lat in ring]
        ImageDraw.Draw(all_land).polygon(points, fill=1)
        if not in_box(ring):
            continue
        ImageDraw.Draw(europe).polygon(points, fill=1)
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
        if not shape:
            continue
        target = ids[top:bottom, left:right]
        target[mask & (target == 0)] = shape
        gaps.append({"i": shape, "r": [round(v, 1) for point in points for v in point]})

    def value_of(sim):
        shape = shape_of_sim.get(sim, 0)
        return shape if shape and owned(shape) else 0

    drawn = old_map.picture(width, height, value_of)
    wanted = np.where((np.array(all_land) > 0) & (np.array(europe) == 0) & (ids == 0), drawn, 0)
    for shape in np.unique(wanted[wanted > 0]):
        mask = wanted == shape
        ys, xs = np.nonzero(mask)
        for top in range(ys.min(), ys.max() + 1, TILE):
            for left in range(xs.min(), xs.max() + 1, TILE):
                tile = mask[top:top + TILE, left:left + TILE]
                if tile.sum() < MIN_PATCH:
                    continue
                for ring in trace(tile):
                    stamp = Image.new("L", (tile.shape[1], tile.shape[0]), 0)
                    ImageDraw.Draw(stamp).polygon([tuple(p) for p in ring], fill=1)
                    if np.array(stamp).sum() < MIN_PATCH:
                        continue
                    ids[top:top + tile.shape[0], left:left + tile.shape[1]][tile & (np.array(stamp) > 0)] = shape
                    ring = ring + (left, top)
                    gaps.append({"i": int(shape), "r": [round(float(v), 1) for point in ring for v in point]})
    painted = np.zeros_like(pixels)
    painted[:, :, 0] = ids & 255
    painted[:, :, 1] = ids >> 8
    image.paste(Image.fromarray(painted, "RGB"))
    return gaps
