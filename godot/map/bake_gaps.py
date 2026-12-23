"""Fill holes in the 415 shapes in Europe (owner, 23 Dec 2026).

The shape set leaves parts of Europe with no shape at all (mainland Denmark, western Belarus, parts of
the middle Rhine), so they drew as unowned ground although Europe had no unclaimed land in 1836.
Each Natural Earth region that is partly uncovered is given to the owned shape that borders it most.
Drawing and tapping only: the simulation and the shape file are unchanged.
"""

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


def fill_gaps(image, land, owned, project):
    """Paints uncovered pixels of `image` and returns [{"i": shape id, "r": flat ring}].

    land: lon/lat outer rings. owned(id): True when that shape has an owner. project(lon, lat) -> pixel.
    """
    pixels = np.array(image, dtype=np.uint8)
    ids = pixels[:, :, 0].astype(np.int32) + 256 * pixels[:, :, 1].astype(np.int32)
    original = ids.copy()
    height, width = ids.shape
    gaps = []
    for ring in land:
        if not in_box(ring):
            continue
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
    painted = np.zeros_like(pixels)
    painted[:, :, 0] = ids & 255
    painted[:, :, 1] = ids >> 8
    image.paste(Image.fromarray(painted, "RGB"))
    return gaps
