"""Turns the shapes into one clean tiling of the map (B613): every point is one province, empty land or sea.

The shapes, the land outline and the filled gaps are painted into one picture at twice the map size.
Each border in that picture is traced once and smoothed once, so neighbours share the exact same line:
no cracks, no double coasts and no pixel steps. Drawing only; taps still use the ID picture.
"""

import numpy as np
from PIL import Image, ImageDraw

SCALE = 2  # tracing picture pixels per map pixel
SEA = 0
GROW = 6  # tracing pixels a province spreads into bare land, which closes hairline cracks
SIMPLIFY = 2.2  # tracing pixels a smoothed line may leave the picture by
THIN = 0.35  # second pass: drops points that add nothing after smoothing
SPECK = 30  # tracing pixels; smaller outlines are noise
POND = 24.0  # map px squared; a smaller patch of water inside one area is a stray mark, not a lake
SLIVER = 1.4  # map px; a closed water shape thinner than this on average is a crack, not a lake


def compose(size, shapes, land, filled_ids, empty):
    """The label picture. shapes: [(id, [outer rings in map px])]; land: rings in map px;
    filled_ids: the map-size ID array after the gaps were filled; empty: the label for bare land."""
    width, height = size[0] * SCALE, size[1] * SCALE
    picture = Image.new("I", (width, height), SEA)
    draw = ImageDraw.Draw(picture)
    for ring in land:
        # The outline closes the slivers between neighbouring regions, which were simplified one by one.
        draw.polygon([(x * SCALE, y * SCALE) for x, y in ring], fill=empty, outline=empty, width=3)
    for number, rings in shapes:
        for ring in rings:
            draw.polygon([(x * SCALE, y * SCALE) for x, y in ring], fill=number)
    labels = np.array(picture, dtype=np.int16)
    big = np.repeat(np.repeat(filled_ids.astype(np.int16), SCALE, 0), SCALE, 1)
    bare = (labels == empty) & (big > 0)
    labels[bare] = big[bare]
    for _ in range(GROW):
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            moved = np.roll(labels, (dy, dx), (0, 1))
            take = (labels == empty) & (moved != SEA) & (moved != empty)
            labels[take] = moved[take]
    return _no_diagonals(labels)


def _no_diagonals(labels):
    """Two areas may not touch only at a corner, or an outline would have two ways on."""
    for _ in range(12):
        a, b = labels[:-1, :-1], labels[:-1, 1:]
        c, d = labels[1:, :-1], labels[1:, 1:]
        first = (a == d) & (b != a) & (c != a)
        second = (b == c) & (a != b) & (d != b)
        if not first.any() and not second.any():
            break
        ys, xs = np.nonzero(first)
        labels[ys, xs + 1] = labels[ys, xs]
        ys, xs = np.nonzero((labels[:-1, 1:] == labels[1:, :-1]) & (labels[:-1, :-1] != labels[:-1, 1:])
                            & (labels[1:, 1:] != labels[:-1, 1:]))
        labels[ys, xs] = labels[ys, xs + 1]
    return labels


def _unit_edges(labels):
    """Every pixel side between two labels, as (from, to, left, right) with corner numbers."""
    padded = np.pad(labels, 1)
    row = padded.shape[1] + 1
    ys, xs = np.nonzero(padded[:, 1:] != padded[:, :-1])  # upright sides, heading down
    upright = (ys * row + xs + 1, (ys + 1) * row + xs + 1, padded[ys, xs + 1], padded[ys, xs])
    ys, xs = np.nonzero(padded[1:, :] != padded[:-1, :])  # level sides, heading right
    level = ((ys + 1) * row + xs, (ys + 1) * row + xs + 1, padded[ys, xs], padded[ys + 1, xs])
    return [np.concatenate(pair).tolist() for pair in zip(upright, level)], row


def chains(labels):
    """Borders between junctions as (left, right, points in map px), each traced once."""
    (starts, ends, lefts, rights), row = _unit_edges(labels)
    at = {}
    for index, (a, b) in enumerate(zip(starts, ends)):
        at.setdefault(a, []).append(index)
        at.setdefault(b, []).append(index)
    used = bytearray(len(starts))

    def walk(corner, index):
        left, right = lefts[index], rights[index]
        if starts[index] != corner:
            left, right = right, left
        points = [corner]
        while True:
            used[index] = 1
            corner = ends[index] if starts[index] == corner else starts[index]
            points.append(corner)
            here = at[corner]
            if len(here) != 2:
                break
            index = here[1] if here[0] == index else here[0]
            if used[index]:
                break
        keys = np.array(points)
        # Corner numbers back to map pixels (the padding shifts everything by one tracing pixel).
        return left, right, np.stack([keys % row - 1, keys // row - 1], 1).astype(float) / SCALE

    result = []
    for corner, here in at.items():
        if len(here) != 2:
            result += [walk(corner, index) for index in here if not used[index]]
    for index in range(len(starts)):  # loops with no junction: islands and lakes
        if not used[index]:
            result.append(walk(starts[index], index))
    return result


def _simplify(points, tolerance):
    keep = np.zeros(len(points), bool)
    keep[0] = keep[-1] = True
    stack = [(0, len(points) - 1)]
    while stack:
        first, last = stack.pop()
        if last - first < 2:
            continue
        start = points[first]
        line = points[last] - start
        length = np.hypot(*line)
        part = points[first + 1:last] - start
        away = np.hypot(*part.T) if length == 0 else np.abs(part[:, 0] * line[1] - part[:, 1] * line[0]) / length
        worst = int(np.argmax(away))
        if away[worst] > tolerance:
            middle = first + 1 + worst
            keep[middle] = True
            stack += [(first, middle), (middle, last)]
    return points[keep]


def smooth(points, tolerance=SIMPLIFY):
    """Rounds off the pixel steps. The two ends stay put, so junctions still meet."""
    closed = bool((points[0] == points[-1]).all())
    if closed:
        half = len(points) // 2
        line = np.vstack([_simplify(points[:half + 1], tolerance / SCALE)[:-1], _simplify(points[half:], tolerance / SCALE)])
    else:
        line = _simplify(points, tolerance / SCALE)
    if len(line) < (4 if closed else 3):
        return line
    for _ in range(2):  # Chaikin corner cutting
        near = line[:-1] * 0.75 + line[1:] * 0.25
        far = line[:-1] * 0.25 + line[1:] * 0.75
        cut = np.empty((len(near) * 2, 2))
        cut[0::2], cut[1::2] = near, far
        line = np.vstack([cut, cut[:1]]) if closed else np.vstack([line[:1], cut[1:-1], line[-1:]])
    if closed:
        half = len(line) // 2
        return np.vstack([_simplify(line[:half + 1], THIN / SCALE)[:-1], _simplify(line[half:], THIN / SCALE)])
    return _simplify(line, THIN / SCALE)


def _area(points):
    x, y = points[:, 0], points[:, 1]
    return float(np.dot(x[:-1], y[1:]) - np.dot(y[:-1], x[1:])) / 2


def _stray_water(left, right, line):
    """A closed outline around a speck or crack of water lying inside one area."""
    if SEA not in (left, right) or left == right or not (line[0] == line[-1]).all():
        return False
    water = line if left == SEA else line[::-1]
    size = -_area(water)  # positive when the water is inside the outline
    around = float(np.hypot(*np.diff(line, axis=0).T).sum())
    return 0 <= size and (size < POND or 2 * size < SLIVER * around)


def _side(a, b, c):
    value = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    return (value > 1e-9) - (value < -1e-9)


def _within(a, b, c):
    return min(a[0], b[0]) <= c[0] <= max(a[0], b[0]) and min(a[1], b[1]) <= c[1] <= max(a[1], b[1])


def _meet(a, b, c, d):
    """Whether two segments cross or touch anywhere but at a shared end."""
    if a in (c, d) or b in (c, d):
        return False
    one, two = _side(a, b, c), _side(a, b, d)
    three, four = _side(c, d, a), _side(c, d, b)
    if one * two < 0 and three * four < 0:
        return True
    return (one == 0 and _within(a, b, c)) or (two == 0 and _within(a, b, d)) \
        or (three == 0 and _within(c, d, a)) or (four == 0 and _within(c, d, b))


def _tangled(lines):
    """Numbers of the lines that cross or touch a line (or themselves) away from a junction."""
    cells = {}
    bad = set()
    for number, line in enumerate(lines):
        points = [tuple(point) for point in np.round(line, 2).tolist()]
        for a, b in zip(points, points[1:]):
            for x in range(int(min(a[0], b[0]) // 4), int(max(a[0], b[0]) // 4) + 1):
                for y in range(int(min(a[1], b[1]) // 4), int(max(a[1], b[1]) // 4) + 1):
                    cell = cells.setdefault((x, y), [])
                    for other, c, d in cell:
                        if _meet(a, b, c, d):
                            bad.update((number, other))
                    cell.append((number, a, b))
    return bad


def untangled(raw):
    """Smooths every line; one that would cross another is smoothed less, down to the pixel path."""
    levels = [0] * len(raw)
    tolerances = (SIMPLIFY, 0.9)
    lines = [smooth(points) for points in raw]
    while True:
        worse = [number for number in _tangled(lines) if levels[number] < len(tolerances)]
        if not worse:
            return lines
        for number in worse:
            levels[number] += 1
            level = levels[number]
            lines[number] = smooth(raw[number], tolerances[level]) if level < len(tolerances) else raw[number]


def build(labels):
    """Returns (edges, rings): edges are (a, b, points); rings are {label: [outer outlines]}.

    Holes are left out: whatever is inside one is a smaller outline drawn on top. Sea outlines
    are lakes and inland water.
    """
    edges = []
    sides = {}
    traced = chains(labels)
    for (left, right, _), line in zip(traced, untangled([points for _, _, points in traced])):
        if _stray_water(left, right, line):
            continue  # the area around it is drawn as one outline, which already covers it
        edges.append((left, right, line))
        sides.setdefault(left, []).append(line)
        sides.setdefault(right, []).append(line[::-1])
    frame_x, frame_y = labels.shape[1] / SCALE, labels.shape[0] / SCALE
    rings = {}
    for label, lines in sides.items():
        onward = {}
        for line in lines:
            onward.setdefault(line[0].tobytes(), []).append(line)
        while onward:
            key = next(iter(onward))
            parts = []
            while key in onward:
                line = onward[key].pop()
                if not onward[key]:
                    del onward[key]
                parts.append(line[:-1])
                key = line[-1].tobytes()
            ring = np.vstack(parts + [parts[0][:1]])
            # The label is on the left of its lines, which makes an outer outline's area negative.
            if len(ring) < 4 or -_area(ring) < SPECK / (SCALE * SCALE):
                continue
            if label == SEA and (ring.min() <= 0 or ring[:, 0].max() >= frame_x or ring[:, 1].max() >= frame_y):
                continue
            rings.setdefault(label, []).append(ring[:-1])
    return edges, rings


def flat(points):
    return [round(float(v), 2) for point in points for v in point]
