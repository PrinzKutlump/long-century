"use strict";
/* GD6 (#739): the exported data tables are complete, current and lossless.
 * 1. data/export/ matches a fresh export of the engine (no stale or missing file).
 * 2. Every data table the engine declares is exported or named in SKIP.
 * 3. Round trip: an engine whose tables were replaced, in place, by the JSON files plays seed 7 for 12 months
 *    to the same core state hash as the untouched engine. */
const { createHash } = require("node:crypto");

const SEED = 7, PLAYER = "SWI", MONTHS = 12;
let failed = 0;
const check = (ok, text) => { if (ok) console.log("ok   " + text); else { failed++; console.log("FAIL " + text); } };

// Same core hash as century.js stateCoreHash: save JSON without modelRev and without "ext".
const RUN = `api.run = (player, seed, months) => {
 newGame(player, seed);
 while (G.t < months) {
  if (G.card) cardDefault();
  const month = G.t;
  if (player && G.c[player].alive) advanceCampaign(month); else monthTick();
  if (G.t !== month + 1) throw new Error("Month did not advance: " + month);
 }
 const text = saveJSON().replace(/"modelRev":[0-9]+,/, "");
 return JSON.stringify(JSON.parse(text), (k, v) => k === "ext" ? undefined : v);
};`;
const digest = text => createHash("sha256").update(text).digest("hex");

(async () => {
 const X = await import("./tools/export_data.mjs");

 const stale = X.checkExport();
 check(stale.length === 0, `data/export matches a fresh export${stale.length ? ": stale " + stale.join(", ") : ""}`);

 const plain = X.loadEngine(RUN);
 const index = require("./data/export/index.json");
 const listed = new Set(index.tables.map(t => t.name));
 const missing = Object.entries(plain.tables)
  .filter(([name, v]) => typeof v !== "function" && !listed.has(name) && !(name in X.SKIP)).map(([name]) => name);
 check(missing.length === 0, `every engine table is exported or skipped${missing.length ? ": missing " + missing.join(", ") : ""}`);

 const t0 = Date.now();
 const before = digest(plain.run(PLAYER, SEED, MONTHS));
 const loaded = X.loadEngine(RUN);
 const count = X.importInto(loaded);
 check(count === index.tables.filter(t => t.kind !== "constant").length, `re-imported ${count} tables from JSON`);
 const after = digest(loaded.run(PLAYER, SEED, MONTHS));
 console.log(`seed ${SEED} ${PLAYER} month ${MONTHS} core hash: engine ${before.slice(0, 16)}, from JSON ${after.slice(0, 16)}`);
 check(before === after, "round trip keeps the seed-7 core hash at month 12");
 console.log(`${Date.now() - t0} ms`);
 if (failed) { console.log(`${failed} failed`); process.exit(1); }
 console.log("all passed");
})().catch(e => { console.error(e); process.exit(1); });
