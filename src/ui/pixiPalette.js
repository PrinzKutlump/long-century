// FE11: palette for the PixiJS map. Land is white geometry tinted from a colour lookup, so a map-mode change
// is one tint write per province (no mesh rebuild). Sea tone, parchment land and coast water-lining live here.
export const PARCHMENT = 0xece4cf;
const TONES = {
  light: { sea: 0xb9cdc9, grid: 0x8ea4a0, border: 0x362816, coast: 0x5f8286, rail: 0x3a2a18 },
  dark: { sea: 0x1f3036, grid: 0x3b4d52, border: 0x16110b, coast: 0x4a6a70, rail: 0xc9b48a }
};
export const toneOf = (dark) => (dark ? TONES.dark : TONES.light);

// Colour lookup: css string from provColor -> int. Cached, so a mode switch costs a Map hit per province.
export function createFillLookup(parseCss, toInt) {
  const cache = new Map();
  return (css) => {
    let v = cache.get(css);
    if (v === undefined) { v = toInt(parseCss(css || "#ece4cf")); cache.set(css, v); }
    return v;
  };
}

// Coast water-lining: wide faint strokes under the land; the land fill hides the inland half of each stroke.
export const COAST_LINES = [
  { width: 7, alpha: 0.10 },
  { width: 4.2, alpha: 0.16 },
  { width: 2, alpha: 0.28 }
];

export function drawSea(g, world, dark) {
  g.rect(-2000, -2000, world.w + 4000, world.h + 4000).fill({ color: toneOf(dark).sea });
  const grid = toneOf(dark).grid;
  for (let x = 0; x <= world.w; x += 180) g.moveTo(x, 0).lineTo(x, world.h);
  for (let y = 0; y <= world.h; y += 140) g.moveTo(0, y).lineTo(world.w, y);
  g.stroke({ width: 0.7, color: grid, alpha: 0.28 });
}

export function drawCoastLining(g, ringsList, dark) {
  const color = toneOf(dark).coast;
  for (const { width, alpha } of COAST_LINES) {
    for (const rings of ringsList) for (const flat of rings) g.poly(flat, true);
    g.stroke({ width, color, alpha, join: "round" });
  }
}

// Static layers: sea, one white Graphics per province (tinted later), one border Graphics, coast lining.
export function buildStaticLayers({ Graphics, WORLD, dark, ringsOf, oceanGfx, coastGfx, landLayer, borderGfx, landNodes }) {
  for (const n of landNodes.values()) n.destroy();
  landNodes.clear(); oceanGfx.clear();
  drawSea(oceanGfx, WORLD, dark);
  landLayer.removeChildren();
  borderGfx.clear();
  coastGfx.clear();
  const all = [];
  for (const w of WORLD.provs) {
    const flats = ringsOf(w).filter((pts) => pts.length >= 3).map((pts) => pts.flat());
    if (!flats.length) continue;
    const g = new Graphics();
    for (const flat of flats) g.poly(flat, true);
    g.fill({ color: 0xffffff });
    landLayer.addChild(g);
    landNodes.set(w.id, g);
    for (const flat of flats) borderGfx.poly(flat, true);
    all.push(flats);
  }
  borderGfx.stroke({ width: 0.65, color: toneOf(dark).border, alpha: 0.5 });
  drawCoastLining(coastGfx, all, dark);
}

// Mode change: tint and alpha writes only. Returns milliseconds spent.
export function applyFills({ landNodes, WORLD, G, P, provColor, fillOf, bmOn }) {
  const t0 = performance.now();
  for (const w of WORLD.provs) {
    const p = P ? P(w.id) : G.prov?.[w.id];
    const node = landNodes.get(w.id);
    if (!p || !node) continue;
    node.tint = fillOf(provColor ? provColor(p) : "#ece4cf");
    node.alpha = bmOn && p.o !== G.player ? 0.42 : 1;
  }
  return performance.now() - t0;
}
