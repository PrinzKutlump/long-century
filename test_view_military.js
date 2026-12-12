// GD17z (#1002, B228): the view fixture carries the military fields the Godot military sheet reads.
// Reads the committed fixture only; `node tools/export_view_fixture.mjs --check` proves it matches the JS engine.
import { readFileSync } from "node:fs";
import assert from "node:assert/strict";

const fx = JSON.parse(readFileSync(new URL("godot/tests/fixtures/campaign_view_seed7.json", import.meta.url), "utf8"));
const m = fx.military;
assert.ok(m, "military block present");
assert.ok(Array.isArray(m.recq), "recq is an array (c.recq, possibly empty)");
assert.ok(m.mobilization === null || typeof m.mobilization === "object", "mobilization is object or null");
assert.equal(typeof m.theatres, "object", "theatres (G.th) is an object");
assert.ok(Array.isArray(m.regions) && m.regions.length > 0, "regions from REGIONS");
assert.equal(typeof m.regionOf, "object", "regionOf (REG_OF) is an object");
for (const r of m.regions) for (const id of r.p) assert.equal(m.regionOf[id], r.id, `province ${id} maps to region ${r.id}`);

assert.ok(fx.units.length > 0, "units present");
for (const u of fx.units) {
  for (const k of ["theatre", "conscripts", "station", "general"]) assert.ok(k in u, `unit ${u.id} has ${k}`);
  assert.equal(typeof u.conscripts, "number");
  if (u.theatre !== null && !u.naval) assert.ok(m.regions.some(r => r.id === u.theatre), `army ${u.id} theatre ${u.theatre} is a region`);
}
console.log("test_view_military: ok");
