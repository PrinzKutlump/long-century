// Province shapes from the mapGeometry.json asset (MAPDATA1 #144). Loaded once, lazily, on first Pixi mount.
let cache = null, loading = null;
const toPts = (ring) => { const pts = []; for (let i = 0; i < ring.length; i += 2) pts.push([ring[i], ring[i + 1]]); return pts; };
export function loadAtlasGeometry() {
  return loading ??= import("./mapGeometry.json").then(({ default: paths }) => {
    cache = new Map(Object.entries(paths).map(([id, rings]) => [id, rings.map(toPts)]));
    return cache;
  }).catch(() => { loading = null; return null; });
}
export const getRings = (id) => cache?.get(id) ?? null;
export function getBBox(id) {
  const rings = getRings(id); if (!rings) return null;
  let x0 = Infinity, y0 = Infinity, x1 = -Infinity, y1 = -Infinity;
  for (const ring of rings) for (const [x, y] of ring) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return { x0, y0, x1, y1 };
}
export function getCentroid(id) { const b = getBBox(id); return b && [(b.x0 + b.x1) / 2, (b.y0 + b.y1) / 2]; }
// Bindings whose provPts reads the asset and falls back to the SVG path parse if it is not loaded.
export function withGeometry(bindings) {
  const fallback = (w) => bindings.provPts ? bindings.provPts(w) : [];
  return Object.create(bindings, { provPts: { value: (w) => getRings(w.id) ?? fallback(w) } });
}
