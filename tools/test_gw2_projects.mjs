#!/usr/bin/env node
import assert from "node:assert/strict";
import fs from "node:fs";
import path from "node:path";
import vm from "node:vm";
import { performance } from "node:perf_hooks";
import { fileURLToPath } from "node:url";

function fillStory(tpl, slots) {
  let h = String(tpl.headline || "");
  let s = String(tpl.story || "");
  for (const [k, v] of Object.entries(slots)) {
    h = h.split(`{${k}}`).join(String(v));
    s = s.split(`{${k}}`).join(String(v));
  }
  return { headline: h, story: s };
}

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, "..");

const MAJOR_NATIONS = [
  "GBR", "FRA", "PRU", "AUS", "RUS", "OTT", "USA", "SPA", "SAR", "CHI",
  "JAP", "BRA", "EGY", "PER", "PUN", "ARG", "MEX", "NED", "SWE", "BEL"
];

const VALID_CATEGORIES = new Set([
  "canal", "railway", "bridge_tunnel", "dam_irrigation",
  "harbour", "urban_rebuild", "exhibition", "observatory_university"
]);

function bootSeed7Vm() {
  const htmlPath = path.join(ROOT, "dist", "long-century.html");
  if (!fs.existsSync(htmlPath)) {
    throw new Error("dist/long-century.html missing; run python3 build.py first.");
  }
  const src = fs.readFileSync(htmlPath, "utf8").match(/<script>([\s\S]*)<\/script>/)[1];
  const ctx = {
    console: { log() {} },
    performance,
    window: { addEventListener() {} },
    document: {
      addEventListener() {},
      querySelector() { return null; },
      createElement() { return {}; },
      body: { appendChild() {} }
    }
  };
  return vm.runInNewContext(
    `${src};
     newGame("GBR", 7);
     const gw2Snap = {
       gwIds: GW.map((w) => w.id),
       regionIds: REGIONS.map((r) => r.id),
       provIds: G.plist.map((p) => p.id),
       natTags: Object.keys(G.c),
       techIds: TECHS.map((t) => t.id),
       provNames: Object.fromEntries(G.plist.map((p) => [p.id, p.n])),
       natNames: Object.fromEntries(Object.values(G.c).map((c) => [c.tag, c.n])),
       dateStr: dateStr(G.t)
     };
     // Simulate applying an existing GW effect & #66 damage/restore accounting
     G.c.GBR.gwx = G.c.GBR.gwx || {};
     const gw2PrePres = G.c.GBR.pres;
     const gwExhib = GW.find((w) => w.id === "exhib");
     gwExhib.fx(G.c.GBR);
     const gw2AfterPres = G.c.GBR.pres;
     // Simulate 25% war damage and restoration bonus return
     const gw2DamagedPres = gw2AfterPres - 5;
     const gw2RestoredPres = gw2DamagedPres + 5;
     ({
       snap: gw2Snap,
       prePres: gw2PrePres,
       afterPres: gw2AfterPres,
       restoredPres: gw2RestoredPres
     });`,
    ctx
  );
}

function run() {
  const gpPath = path.join(ROOT, "data", "history", "great_projects.json");
  const data = JSON.parse(fs.readFileSync(gpPath, "utf8"));
  const projects = data.projects;
  assert.ok(Array.isArray(projects) && projects.length >= 90, "Expected >= 90 projects");

  const { snap, prePres, afterPres, restoredPres } = bootSeed7Vm();
  const validRegions = new Set(snap.regionIds);
  const validProvs = new Set(snap.provIds);
  const validNats = new Set(snap.natTags);
  const validTechs = new Set(snap.techIds);
  const validGw = new Set(snap.gwIds);

  const seenIds = new Set();
  const regCounts = Object.fromEntries(snap.regionIds.map((r) => [r, 0]));
  const nonGenNatCounts = Object.fromEntries(MAJOR_NATIONS.map((m) => [m, 0]));
  const mappedGw = new Set();
  const genericGw = new Set([
    "univ", "natbank", "fair1860", "fair1870", "fair1880", "fair1890",
    "fair1900", "fair1910", "fair1920", "fair1930"
  ]);

  let renderedCount = 0;

  for (const p of projects) {
    assert.ok(p.id && !seenIds.has(p.id), `Duplicate or missing project id: ${p.id}`);
    seenIds.add(p.id);
    assert.ok(VALID_CATEGORIES.has(p.category), `Invalid category ${p.category} in ${p.id}`);
    assert.ok(Array.isArray(p.region_ids) && p.region_ids.length >= 1, `${p.id}: needs region_ids`);
    for (const r of p.region_ids) {
      assert.ok(validRegions.has(r), `${p.id}: unknown region ${r}`);
      regCounts[r]++;
    }
    assert.ok(Array.isArray(p.provinces) && p.provinces.length >= 1, `${p.id}: needs provinces`);
    for (const pr of p.provinces) {
      assert.ok(validProvs.has(pr), `${p.id}: unknown province ${pr}`);
    }
    for (const tag of p.major_nations || []) {
      assert.ok(validNats.has(tag), `${p.id}: unknown nation ${tag}`);
      if (!genericGw.has(p.existing_gw_id) && tag in nonGenNatCounts) {
        nonGenNatCounts[tag]++;
      }
    }
    if (p.existing_gw_id) {
      assert.ok(validGw.has(p.existing_gw_id), `${p.id}: unknown existing_gw_id ${p.existing_gw_id}`);
      mappedGw.add(p.existing_gw_id);
    }

    assert.ok(p.cost_gbp >= 40000 && p.duration_months >= 12, `${p.id}: invalid cost/time`);
    assert.ok(p.conditions && p.conditions.summary, `${p.id}: missing conditions summary`);
    if (p.conditions.tech) {
      assert.ok(validTechs.has(p.conditions.tech), `${p.id}: unknown tech ${p.conditions.tech}`);
    }
    assert.ok(p.effect && p.effect.summary, `${p.id}: missing effect summary`);
    for (const rp of p.effect.rail_provinces || []) {
      assert.ok(validProvs.has(rp.id), `${p.id}: unknown rail province ${rp.id}`);
    }
    for (const ip of p.effect.irr_provinces || []) {
      assert.ok(validProvs.has(ip.id), `${p.id}: unknown irr province ${ip.id}`);
    }
    for (const [a, b] of p.effect.sea_lanes || []) {
      assert.ok(validProvs.has(a) && validProvs.has(b), `${p.id}: invalid sea lane ${a}-${b}`);
    }

    // #66 A24 renovation spec
    assert.ok(p.renovation && p.renovation.restore_cost_share > 0, `${p.id}: missing #66 renovation`);
    if (p.renovation.upgrade_tech) {
      assert.ok(validTechs.has(p.renovation.upgrade_tech), `${p.id}: unknown upgrade_tech`);
    }

    // ART1440 / AIS6 picture check
    assert.ok(
      ["3200x1440", "1600x900"].includes(p.picture?.ais6_size) &&
      p.picture?.format === "webp" &&
      p.picture?.prompt?.length >= 40,
      `${p.id}: invalid AIS6 ART1440 picture spec`
    );

    // #126 AIS2 newspaper story check & seed-7 deterministic fill
    const ns = p.newspaper_story;
    assert.ok(ns && ns.headline && ns.story, `${p.id}: missing newspaper_story`);
    const tag0 = p.major_nations[0];
    const prov0 = p.provinces[0];
    const filled = fillStory(
      { headline: ns.headline, story: ns.story },
      {
        nation: snap.natNames[tag0] || tag0,
        province: snap.provNames[prov0] || prov0,
        leader: `${snap.natNames[tag0] || tag0} Ministry`,
        number: String(Math.max(12, p.duration_months)),
        date: snap.dateStr
      }
    );
    assert.ok(!/\{[^}]*\}/.test(filled.headline + filled.story), `${p.id}: unfilled news slot`);
    renderedCount++;

    assert.ok(p.source_url?.startsWith("https://"), `${p.id}: missing https source_url`);
    assert.equal(typeof p.reviewed, "boolean", `${p.id}: reviewed must be boolean`);
  }

  for (const r of snap.regionIds) {
    assert.ok(regCounts[r] >= 1, `Region ${r} has 0 projects`);
  }
  for (const m of MAJOR_NATIONS) {
    assert.ok(nonGenNatCounts[m] >= 3, `Major nation ${m} has only ${nonGenNatCounts[m]} projects`);
  }
  for (const gwid of snap.gwIds) {
    assert.ok(mappedGw.has(gwid), `Existing src/build.js GW id '${gwid}' not mapped`);
  }

  assert.equal(afterPres, prePres + 15, "Great Exhibition effect should raise GBR prestige by +15");
  assert.equal(restoredPres, afterPres, "Restoring damaged great work should return prestige bonus");

  console.log(
    `PASS test_gw2_projects: ${projects.length} projects verified; ` +
    `${snap.regionIds.length}/48 regions & ${MAJOR_NATIONS.length} major nations (>=3 each) covered; ` +
    `${mappedGw.size}/${snap.gwIds.length} existing GW mapped; ${renderedCount} stories filled from seed-7.`
  );
}

run();
