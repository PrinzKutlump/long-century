"use strict";

const assert = require("node:assert/strict");
const { spawnSync } = require("node:child_process");
const { mkdtempSync, readFileSync, rmSync } = require("node:fs");
const { tmpdir } = require("node:os");
const { join } = require("node:path");
const { compileFunction } = require("node:vm");
const { readBuiltSource } = require("./tools/build_source");

const checkpoint = 12;
const continuation = 12;
const endMonth = checkpoint + continuation + 1;
const directory = mkdtempSync(join(tmpdir(), "lc-quick-resume-"));

try {
 const report = join(directory, "stress.json");
 const result = spawnSync(process.execPath, [join(__dirname, "tools/stress/run.js"),
  "--seed", "3", "--player", "SWI", "--resume", String(checkpoint), "--span", String(continuation),
  "--months", String(endMonth), "--out", report], { encoding: "utf8" });
 if (result.error) throw result.error;
 process.stdout.write(result.stdout);
 process.stderr.write(result.stderr);
 const { lastMonth, resume } = JSON.parse(readFileSync(report, "utf8"));
 assert.equal(result.status, 0, "Save/resume stress runner failed: " + JSON.stringify(resume));
 assert.equal(lastMonth, endMonth);
 assert.equal(resume.length, 1, "The save/resume checkpoint must run exactly once");
 assert.equal(resume[0].at, checkpoint);
 assert.equal(resume[0].span, continuation);
 assert.equal(resume[0].ok, true);
} finally {
 rmSync(directory, { recursive: true, force: true });
}

const bindings = {
 assert, performance, window: { addEventListener() {} },
 document: { addEventListener() {} }, localStorage: { getItem() {}, setItem() {} }
};
const nationProbe = `
 newGame("SWI", 7);
 const province = provsOf("GBR")[0];
 spawnNation("ZZZ", "Test nation", "Test", "#334455", province.c, "const", "LIB", [province.id], "GBR");
 const dormant = DORMANT.find(d => !d[6] && !G.c[d[0]]);
 assert.ok(dormant, "Expected a candidate for rebel independence");
 rebelWin(G.c.SWI, "N:" + dormant[5]);
 const tags = ["ZZZ", dormant[0]];
 for (const tag of tags) assert.equal(JSON.stringify(G.c[tag].ext), "{}", tag + " should start with extension state");
 G.c.ZZZ.ext.test = 12;
 unpack(pack());
 assert.equal(G.c.ZZZ.ext.test, 12, "Loading must preserve the new nation's data");
 assert.equal(JSON.stringify(G.c[dormant[0]].ext), "{}");
`;
compileFunction(readBuiltSource() + "\n;\n" + nationProbe, Object.keys(bindings))(...Object.values(bindings));
console.log("PASS nations formed by events and rebels keep extension state across save/load.");
