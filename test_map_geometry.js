"use strict";
// MAPDATA1 #144: the PixiJS geometry asset must hold exactly the shapes the SVG Atlas draws from world.js.
const fs = require("node:fs");
const vm = require("node:vm");
const path = require("node:path");
let failed = 0;
const ok = (c, msg) => { console.log((c ? "ok   " : "FAIL ") + msg); if (!c) failed++; };
const files = JSON.parse(fs.readFileSync(path.join(__dirname, "engine-files.json"), "utf8")).filter(f => /^world(?:-provinces-\d+)?\.js$/.test(f));
const src = files.map(f => fs.readFileSync(path.join(__dirname, "src", f), "utf8")).join("\n");
const provs = vm.runInNewContext(src + "\nWORLD.provs", {});
const file = path.join(__dirname, "src/ui/mapGeometry.json");
const asset = JSON.parse(fs.readFileSync(file, "utf8"));
// Same parse as ui5.js provPts (the SVG Atlas hit-test and draw source).
const svgPts = w => { const out = []; for (const m of w.d.match(/M[^MZ]*/g) || []) { const n = m.match(/-?\d+(?:\.\d+)?/g).map(Number), pts = []; for (let i = 0; i + 1 < n.length; i += 2) pts.push([n[i], n[i + 1]]); if (pts.length > 1) out.push(pts); } return out; };
const toPts = ring => { const pts = []; for (let i = 0; i < ring.length; i += 2) pts.push([ring[i], ring[i + 1]]); return pts; };
ok(Object.keys(asset).length === provs.length, `asset has ${Object.keys(asset).length} provinces, world.js has ${provs.length}`);
let bad = 0;
for (const w of provs) { const a = (asset[w.id] || []).map(toPts); if (JSON.stringify(a) !== JSON.stringify(svgPts(w))) { bad++; if (bad < 3) console.log("  mismatch " + w.id); } }
ok(bad === 0, "every province: asset rings equal the SVG path points");
const bytes = fs.statSync(file).size;
ok(bytes < 60000, `asset size ${bytes} bytes (limit 60000)`);
process.exit(failed ? 1 : 0);
