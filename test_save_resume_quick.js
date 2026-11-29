"use strict";

const assert = require("node:assert/strict");
const { spawnSync } = require("node:child_process");
const { mkdtempSync, readFileSync, rmSync } = require("node:fs");
const { tmpdir } = require("node:os");
const { join } = require("node:path");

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
