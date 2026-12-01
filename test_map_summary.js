"use strict";
const assert = require("node:assert/strict");
const fs = require("node:fs");
const vm = require("node:vm");
const { readBuiltSource } = require("./tools/build_source");

const classic = vm.createContext({
 assert, console, performance,
 setTimeout: () => 0,
 window: { addEventListener() {} },
 document: { addEventListener() {} },
 localStorage: { getItem() {}, setItem() {} }
});
vm.runInContext(readBuiltSource(), classic);
vm.runInContext(`
 newGame("MEX", 7);
 WP = Object.fromEntries(WORLD.provs.map(p => [p.id, p]));
 const prior = pack();
 const before = captureMapSummary();
 assert.ok(before.fronts.length, "Mexico's starting war should have a front");
 assert.ok(before.armies.length);
 assert.equal(before.columns.owner.constructor.name, "Uint16Array");
 assert.equal(before.columns.controller.constructor.name, "Uint16Array");
 assert.equal(before.columns.colourKey.constructor.name, "Uint32Array");
 assert.equal(before.columns.unrest.constructor.name, "Float64Array");
 const initial = makeMapUpdate(before, null);
 receiveAtlasUpdate(initial.update);
 assert.equal(prior, pack(), "summary rendering must not touch the campaign");
 const noChange = makeMapUpdate(captureMapSummary(), before).update;
 assert.equal(noChange.indices.length, 0);
 assert.equal(noChange.armies, undefined);
 assert.equal(noChange.fronts, undefined);
 const provinceIndex = WORLD.provs.findIndex(p => p.id === "TEX");
 G.prov.TEX.ctl = "MEX";
 G.prov.TEX.un = 34;
 const next = captureMapSummary();
 const changed = makeMapUpdate(next, before).update;
 assert.deepEqual(Array.from(changed.indices), [provinceIndex]);
 assert.ok(Object.hasOwn(changed, "fronts"));
 receiveAtlasUpdate(changed);
 G = null;
 UI.mode = "mil";
 assert.equal(atlasProvince("TEX").ctl, "MEX");
 assert.equal(atlasProvince("TEX").un, 34);
 assert.match(provColor(atlasProvince("TEX")), /^#[0-9a-f]{6}$/);
 assert.ok(labelLayout().length);
 assert.ok(provLabelItems().length);
`, classic);

const messages = [];
const worker = vm.createContext({
 performance,
 self: { postMessage: (msg, transfer) => messages.push(structuredClone(msg, { transfer })) }
});
vm.runInContext(fs.readFileSync("dist/sim-worker.js", "utf8"), worker);
const request = data => {
 worker.self.onmessage({ data });
 const result = messages.shift();
 assert.ok(result?.ok, result?.error);
 return result;
};
const start = request({ id: 1, type: "newGame", tag: "MEX", seed: 7 });
assert.ok(start.mapUpdate.full);
assert.ok(start.mapUpdate.columns.owner instanceof Uint16Array);
const next = request({ id: 2, type: "advance", expectedMonth: 0 });
assert.equal(next.mapUpdate.full, false);
assert.equal(next.mapUpdate.month, 1);
assert.ok(next.mapUpdate.indices instanceof Uint16Array);
assert.ok(next.mapUpdate.indices.length <= start.mapUpdate.columns.owner.length);
const reset = request({ id: 3, type: "sync", stateJson: start.stateJson });
assert.ok(reset.mapUpdate.full);
assert.equal(reset.mapUpdate.month, 0);
worker.self.onmessage({ data: { id: 4, type: "mapTransferProbe" } });
assert.equal(messages.length, 101);
for (const [index, message] of messages.slice(0, -1).entries()) {
 assert.equal(message.id, 4);
 assert.equal(message.ok, true);
 assert.ok(Number.isFinite(message.sentAt));
 assert.equal(message.mapUpdate.full, false);
 assert.equal(message.mapUpdate.month, index + 6);
 assert.ok(message.mapUpdate.indices instanceof Uint16Array);
 assert.equal(Object.hasOwn(message, "stateJson"), false);
}
assert.equal(messages.at(-1).probeComplete, true);
console.log("PASS typed map snapshots, sparse updates, front changes, snapshot-only map reads and transferable worker updates.");
