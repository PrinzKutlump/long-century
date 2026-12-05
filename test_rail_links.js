"use strict";
const assert = require("node:assert/strict");
const vm = require("node:vm");
const { readBuiltSource } = require("./tools/build_source");
const loadTestEngine = require("./load_test_engine");
const geometry = require("./src/ui/mapGeometry.json");

const { WORLD, ADJ, RAIL_ADJ, RAIL_NO_LAND, P, railCan, execCommand, G } = loadTestEngine(`
 newGame(null, 7);
 Object.assign(globalThis, { WORLD, ADJ, RAIL_ADJ, RAIL_NO_LAND, P, railCan, execCommand, G });
`);

const rings = Object.values(geometry).flat().map(ring => {
 const xs = ring.filter((_, i) => i % 2 === 0);
 const ys = ring.filter((_, i) => i % 2 === 1);
 return { ring, left: Math.min(...xs), right: Math.max(...xs), top: Math.min(...ys), bottom: Math.max(...ys) };
});
const cross = (ax, ay, bx, by) => ax * by - ay * bx;

function contains({ ring, left, right, top, bottom }, x, y) {
 if (x < left || x > right || y < top || y > bottom) return false;
 let inside = false;
 for (let i = 0, j = ring.length - 2; i < ring.length; j = i, i += 2) {
  const [ax, ay, bx, by] = [ring[j], ring[j + 1], ring[i], ring[i + 1]];
  if (cross(bx - ax, by - ay, x - ax, y - ay) === 0
      && x >= Math.min(ax, bx) && x <= Math.max(ax, bx)
      && y >= Math.min(ay, by) && y <= Math.max(ay, by)) return true;
  if ((ay > y) !== (by > y) && x < ax + (bx - ax) * (y - ay) / (by - ay)) inside = !inside;
 }
 return inside;
}

function leavesLand(p, q) {
 const dx = q.x - p.x, dy = q.y - p.y;
 const candidates = rings.filter(r => r.left <= Math.max(p.x, q.x) && r.right >= Math.min(p.x, q.x)
  && r.top <= Math.max(p.y, q.y) && r.bottom >= Math.min(p.y, q.y));
 const cuts = [0, 1];
 for (const { ring } of candidates) {
  for (let i = 0, j = ring.length - 2; i < ring.length; j = i, i += 2) {
   const ex = ring[i] - ring[j], ey = ring[i + 1] - ring[j + 1];
   const ox = ring[j] - p.x, oy = ring[j + 1] - p.y;
   const determinant = cross(dx, dy, ex, ey);
   if (determinant === 0) {
    if (cross(ox, oy, dx, dy) !== 0) continue;
    const lengthSquared = dx * dx + dy * dy;
    for (const [x, y] of [[ox, oy], [ox + ex, oy + ey]]) {
     const t = (x * dx + y * dy) / lengthSquared;
     if (t > 0 && t < 1) cuts.push(t);
    }
    continue;
   }
   const t = cross(ox, oy, ex, ey) / determinant;
   const u = cross(ox, oy, dx, dy) / determinant;
   if (u >= 0 && u <= 1 && t > 0 && t < 1) cuts.push(t);
  }
 }
 // Between successive polygon boundaries, one interior point classifies the whole interval.
 cuts.sort((a, b) => a - b);
 return cuts.slice(1).some((end, i) => {
  const start = cuts[i];
  if ((end - start) * Math.hypot(dx, dy) < 1e-7) return false;
  const t = (start + end) / 2;
  return !candidates.some(r => contains(r, p.x + t * dx, p.y + t * dy));
 });
}

const provinces = Object.fromEntries(WORLD.provs.map(p => [p.id, p]));
const results = new Map();
const listed = new Set();
for (const p of WORLD.provs) {
 assert.equal(ADJ[p.id].join(" "), p.adj.join(" "), `movement adjacency for ${p.id}`);
 for (const id of RAIL_ADJ[p.id]) assert.ok(p.adj.includes(id), `unexpected rail link ${p.id} -> ${id}`);
 for (const id of p.adj) {
  const pair = [p.id, id].sort().join("|");
  if (!results.has(pair)) results.set(pair, leavesLand(p, provinces[id]));
  const crosses = results.get(pair);
  if (!listed.has(pair)) {
   console.log(pair, crosses ? "blocked by map gap" : "land");
   listed.add(pair);
  }
  assert.equal(RAIL_ADJ[p.id].includes(id), !crosses, `${p.id} -> ${id}: check rail data against province shapes`);
 }
}

// Pin reported Caspian crossings and representative sea gaps.
for (const pair of ["BKH|TIF", "ORE|TIF", "TEH|TIF", "ERZ|ODE", "ASW|MEC", "ALG|AND", "FIN|STO"]) {
 assert.equal(results.get(pair), true, `known crossing ${pair}`);
}
const tif = P("TIF"), country = G.c[tif.o];
assert.ok(railCan(country, tif).ok, "local rail upgrade in the Caucasus");
assert.deepEqual(railCan(country, tif, "ORE"), { ok: false, why: RAIL_NO_LAND });
assert.deepEqual(execCommand(country.tag, { kind: "rail", province: "TIF", target: "ORE" }, { auto: true }),
 { ok: false, why: RAIL_NO_LAND });
assert.equal(tif.build.length, 0, "rejected crossing leaves no construction order");
const ore = P("ORE");
assert.ok(railCan(G.c[ore.o], ore, "OMS").ok, "inland link from the Kazakh Steppe to Western Siberia");

vm.runInNewContext(readBuiltSource() + `
 newGame("RUS", 7);
 const c = G.c[P("TIF").o];
 P("ORE").o = P("ORE").ctl = c.tag;
 const route = bmRoute(c, "TIF", "ORE");
 assert.ok(route.ok && route.path.length > 2, "Build mode routes around the Caspian");
 assert.ok(route.path.slice(1).every((id, i) => RAIL_ADJ[route.path[i]].includes(id)));
 assert.ok(!atlasPixiBindings.ADJ.TIF.includes("ORE"), "Atlas suppresses the Caspian crossing");
 assert.ok(atlasPixiBindings.ADJ.ORE.includes("OMS"), "Atlas retains the inland link");
`, { assert, window: { addEventListener() {} }, document: { addEventListener() {} } });

const blocked = [...results.values()].filter(Boolean).length;
console.log(`PASS ${results.size} rail candidates checked, ${blocked} gap crossings blocked`);
