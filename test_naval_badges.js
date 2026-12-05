"use strict";
// NAVBUG1 #379. Run after building the Vite app.
const assert = require("node:assert/strict");
const engine = require("./load_test_engine")("\n;globalThis.API={newGame,getG:()=>G,WORLD,P};").API;
const asset = require("./src/ui/mapGeometry.json");
const geometry = new Map(Object.entries(asset).map(([id, rings]) => [
 id, rings.map(ring => Array.from({length: ring.length / 2}, (_, i) => [ring[2 * i], ring[2 * i + 1]]))
]));
const inside = (ring, x, y) => {
 let odd = false;
 for (let i = 0, j = ring.length - 1; i < ring.length; j = i++) {
  const [ax, ay] = ring[j], [bx, by] = ring[i];
  if ((ay > y) !== (by > y) && x < ax + (y - ay) * (bx - ax) / (by - ay)) odd = !odd;
 }
 return odd;
};

(async () => {
 const {fleetBadgePositions} = await import("./src/ui/fleetBadgePositions.js");
 const {WORLD, P} = engine;
 engine.newGame(null, 7);
 const fleets = engine.getG().armies.filter(a => a.naval && a.u.length);
 const ports = new Set(fleets.map(fleet => fleet.loc));
 const owners = new Set(fleets.map(fleet => fleet.o));
 const rings = [...geometry.values()].flat();
 const locate = fleetBadgePositions(WORLD, province => geometry.get(province.id) || [], inside);
 assert(fleets.length > 0 && ports.size > 1 && owners.size > 1);
 for (const inverseScale of [0.5, 1, 2, 4]) {
  const byPort = new Map();
  for (const fleet of fleets) {
   const slot = byPort.get(fleet.loc) || 0;
   byPort.set(fleet.loc, slot + 1);
   const port = P(fleet.loc);
   const anchor = locate(port, slot, inverseScale);
   assert(anchor, `No water anchor for ${fleet.o} at ${port.n}`);
   for (const dx of [-15, 0, 15]) for (const dy of [-11, 0, 11]) {
    const x = anchor.x + dx * inverseScale, y = anchor.y + dy * inverseScale;
    assert(x > 0 && y > 0 && x < WORLD.w && y < WORLD.h, `Off-map at ${port.n}`);
    assert(!rings.some(ring => inside(ring, x, y)), `Badge overlaps land at ${port.n}`);
   }
  }
 }
 const [first, second] = [...ports].map(P);
 assert.notDeepEqual(locate(first, 0, 2), locate(second, 0, 2), "Badge follows a changed port");
 assert.notDeepEqual(locate(first, 0, 2), locate(first, 1, 2), "Two fleets at one port use separate water points");
 console.log(`PASS ${fleets.length} fleets, ${owners.size} nations, ${ports.size} ports at four scales; movement and shared port.`);
})().catch(error => { console.error(error); process.exitCode = 1; });
