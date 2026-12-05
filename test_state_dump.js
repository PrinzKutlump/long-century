"use strict";
// GD7 (#740): tools/state_dump.mjs writes one canonical core dump per month plus sha256sum-style hashes,
// the same run twice gives the same bytes, and the text follows docs/PARITY.md. Needs the Vite build.
// The month-1200 pin (about 2 minutes) runs only with LC_FULL=1.
const assert = require("node:assert/strict");
const { createHash } = require("node:crypto");
const { mkdtempSync, readFileSync, readdirSync, rmSync } = require("node:fs");
const { tmpdir } = require("node:os");
const { join } = require("node:path");

(async () => {
 const dump = await import("./tools/state_dump.mjs");
 const directory = mkdtempSync(join(tmpdir(), "lc-state-dump-"));
 try {
  // canonical text: modelRev and every "ext" go, key order and number format are JSON.stringify's
  assert.equal(dump.coreText('{"v":1,"modelRev":42,"b":{"ext":{"x":1},"y":-0,"z":1e-7},"ext":3,"c":"é"}'), '{"v":1,"b":{"y":0,"z":1e-7},"c":"é"}');
  assert.equal(dump.coreText('{"k":{"b":1,"10":2,"2":3}}'), '{"k":{"2":3,"10":2,"b":1}}');
  assert.throws(() => dump.parseArgs(["0", "5"]), /positive integer seed/);
  assert.throws(() => dump.parseArgs(["7", "5", "--nope"]), /Unknown option/);

  const months = 3;
  const first = join(directory, "a"), second = join(directory, "b");
  const lastA = dump.main(["7", String(months), "--out", first, "--start"]);
  const lastB = dump.main(["7", String(months), "--out", second, "--start"]);
  assert.equal(lastA.month, months);
  const names = readdirSync(first).filter(name => name.endsWith(".json")).sort();
  assert.deepEqual(names, ["month-0000.json", "month-0001.json", "month-0002.json", "month-0003.json"]);
  const hashes = readFileSync(join(first, "hashes.txt"), "utf8").trim().split("\n");
  assert.equal(hashes.length, months + 1);
  for (const line of hashes) {
   const [hash, name] = line.split("  ");
   const text = readFileSync(join(first, name), "utf8");
   assert.equal(createHash("sha256").update(text).digest("hex"), hash, name + " hash");
   assert.equal(readFileSync(join(second, name), "utf8"), text, name + " differs between two runs");
   assert.ok(!/"ext":|"modelRev":|\n/.test(text), name + " is not canonical");
   assert.equal(JSON.parse(text).t, Number(name.slice(6, 10)), name + " month");
  }
  assert.equal(lastA.hash, lastB.hash);
  assert.notEqual(hashes[0].split(" ")[0], hashes[1].split(" ")[0], "a month must change the state");

  // GD9a (#773): --step writes the full state around one function call and changes nothing in the game.
  const stepped = join(directory, "step");
  const lastStep = dump.main(["7", String(months), "--start", "--step", "roundHouseholdState", "--at", "2", "--hashes-only", "--out", stepped]);
  assert.equal(lastStep.hash, lastA.hash, "wrapping a step must not change the game");
  assert.deepEqual(JSON.parse(readFileSync(join(stepped, "step.json"), "utf8")), { name: "roundHouseholdState", month: 2, args: [] });
  const before = readFileSync(join(stepped, "step-before.json"), "utf8"), after = readFileSync(join(stepped, "step-after.json"), "utf8");
  assert.ok(!/"plist":/.test(before) && /"_popD":/.test(before), "full state keeps caches, not plist");
  assert.notEqual(before, after, "the step must change the state");
  assert.throws(() => dump.parseArgs(["7", "3", "--step", "bad-name", "--at", "1"]), /function name/);
  assert.throws(() => dump.parseArgs(["7", "3", "--step", "econMonth", "--at", "3"]), /before the last month/);

  if (process.env.LC_FULL === "1") {
   const pin = readFileSync(join(__dirname, "tools/state_core_hash.txt"), "utf8").trim();
   assert.equal(dump.main(["7", "1200", "--hashes-only", "--out", join(directory, "full")]).hash, pin, "month 1200 must equal the pinned stateCoreHash");
  }
  console.log("test_state_dump: ok" + (process.env.LC_FULL === "1" ? " (month 1200 matches the pin)" : ""));
 } finally {
  rmSync(directory, { recursive: true, force: true });
 }
})().catch(error => { console.error(error); process.exitCode = 1; });
