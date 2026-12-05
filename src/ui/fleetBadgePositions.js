// Fleet locations in the simulation are province IDs. The Atlas derives display positions
// from the same rings it draws, so map geometry updates also update the water points.
const SEARCH_STEP = 8;
const DIRECTIONS = Array.from({length: 36}, (_, i) => {
  const angle = i * 2 * Math.PI / 36;
  return [Math.cos(angle), Math.sin(angle)];
});

function distanceToSegment(x, y, a, b) {
  const dx = b[0] - a[0], dy = b[1] - a[1];
  const lengthSquared = dx * dx + dy * dy;
  const fraction = lengthSquared ? Math.max(0, Math.min(1, ((x - a[0]) * dx + (y - a[1]) * dy) / lengthSquared)) : 0;
  return Math.hypot(x - a[0] - fraction * dx, y - a[1] - fraction * dy);
}

export function fleetBadgePositions(world, ringsOf, pointInRing) {
  const rings = world.provs.flatMap(province => ringsOf(province).filter(ring => ring.length >= 3).map(ring => {
    const xs = ring.map(point => point[0]), ys = ring.map(point => point[1]);
    return {ring, left: Math.min(...xs), right: Math.max(...xs), top: Math.min(...ys), bottom: Math.max(...ys)};
  }));
  const byPort = new Map();

  function isWater(x, y, clearance) {
    if (x < clearance || y < clearance || x > world.w - clearance || y > world.h - clearance) return false;
    return !rings.some(({ring, left, right, top, bottom}) => {
      if (x < left - clearance || x > right + clearance || y < top - clearance || y > bottom + clearance) return false;
      if (pointInRing(ring, x, y)) return true;
      return ring.some((point, i) => distanceToSegment(x, y, point, ring[(i + 1) % ring.length]) < clearance);
    });
  }

  return function position(port, slot, inverseScale) {
    // Rounded tiers avoid computing new anchors during small zoom changes.
    const clearance = Math.ceil(20 * inverseScale / SEARCH_STEP) * SEARCH_STEP;
    const key = port.id + "|" + clearance;
    const positions = byPort.get(key) ?? [];
    if (slot < positions.length) return positions[slot];

    const withinSeparation = (x, y) => positions.some(point => point && Math.hypot(x - point.x, y - point.y) < 2 * clearance);
    const limit = Math.hypot(world.w, world.h);
    for (let radius = 0; radius <= limit; radius += SEARCH_STEP) {
      for (const [dx, dy] of DIRECTIONS) {
        const x = port.x + radius * dx, y = port.y + radius * dy;
        if (isWater(x, y, clearance) && !withinSeparation(x, y)) {
          const found = {x, y};
          positions[slot] = found;
          byPort.set(key, positions);
          return found;
        }
      }
    }
    // When the atlas has no suitable water, omit the badge instead of drawing it inland.
    positions[slot] = null;
    byPort.set(key, positions);
    return null;
  };
}
