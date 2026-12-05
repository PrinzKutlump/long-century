#!/usr/bin/env node
import assert from "node:assert/strict";
import fs from "node:fs";
import path from "node:path";
import vm from "node:vm";
import { performance } from "node:perf_hooks";
import { fileURLToPath } from "node:url";
import {
  REQUIRED_SLOTS,
  VALID_KINDS,
  extractSeed7FeedItems,
  fillTemplate,
  loadNewspaperTemplates,
  selectTemplate
} from "./ais2_newspaper_templates.mjs";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, "..");

function runSeed7Simulation(months = 120) {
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
     newGame("SWI", 7);
     for (let i = 0; i < ${months}; i++) {
       if (G.card) cardDefault();
       advanceCampaign(G.t);
     }
     const provinces = {};
     for (const p of G.plist) provinces[p.id] = { id: p.id, n: p.n, o: p.o };
     ({ G, provinces, yearOfFn: yearOf, dateStrFn: dateStr });`,
    ctx
  );
}

function run() {
  const data = loadNewspaperTemplates(ROOT);
  const templates = data.templates;

  // 1. Validate 300-template library (#126 acceptance)
  assert.equal(templates.length, 300, `Expected 300 templates, got ${templates.length}`);
  const seenIds = new Set();
  const seenHeadlines = new Set();
  const kindCounts = Object.fromEntries(VALID_KINDS.map((k) => [k, 0]));

  for (const t of templates) {
    assert.ok(t.id && !seenIds.has(t.id), `Duplicate or missing template id: ${t.id}`);
    seenIds.add(t.id);
    assert.ok(VALID_KINDS.includes(t.kind), `Unexpected kind ${t.kind} in ${t.id}`);
    kindCounts[t.kind]++;
    assert.ok([1, 2, 3, 4, "all"].includes(t.era), `Invalid era ${t.era} in ${t.id}`);
    assert.ok(t.headline && !seenHeadlines.has(t.headline), `Duplicate or empty headline in ${t.id}`);
    seenHeadlines.add(t.headline);
    assert.ok(t.story && t.story.length >= 40, `Story too short in ${t.id}`);
    for (const s of REQUIRED_SLOTS) {
      assert.ok(
        t.headline.includes(`{${s}}`) || t.story.includes(`{${s}}`),
        `Template ${t.id} missing required slot {${s}}`
      );
    }
    assert.equal(typeof t.reviewed, "boolean", `reviewed must be boolean in ${t.id}`);
  }

  for (const k of VALID_KINDS) {
    assert.ok(kindCounts[k] >= 30, `Kind ${k} has only ${kindCounts[k]} templates`);
  }

  // 2. Run a real seed-7 simulation and fill >= 20 templates offline & deterministically
  const snap = runSeed7Simulation(120);
  const feedItems = extractSeed7FeedItems(snap, 3);
  assert.ok(feedItems.length >= 20, `Expected >= 20 seed-7 items, got ${feedItems.length}`);

  const renderedA = feedItems.map((item) => {
    const tpl = selectTemplate(templates, item);
    return fillTemplate(tpl, item.slots);
  });
  const renderedB = feedItems.map((item) => {
    const tpl = selectTemplate(templates, item);
    return fillTemplate(tpl, item.slots);
  });
  assert.deepEqual(renderedA, renderedB, "Template selection and filling must be deterministic");

  for (const r of renderedA) {
    assert.ok(!/\{[^}]*\}/.test(r.headline), `Unfilled slot in headline (${r.id}): ${r.headline}`);
    assert.ok(!/\{[^}]*\}/.test(r.story), `Unfilled slot in story (${r.id}): ${r.story}`);
  }

  // 3. Verify zero engine/UI files import Gemini or ais2_newspaper_templates
  const engineFiles = JSON.parse(fs.readFileSync(path.join(ROOT, "engine-files.json"), "utf8"));
  for (const f of engineFiles) {
    const code = fs.readFileSync(path.join(ROOT, "src", f), "utf8");
    assert.ok(!code.includes("@google/genai"), `src/${f} must not call Gemini`);
    assert.ok(!code.includes("ais2_newspaper_templates"), `src/${f} must stay decoupled`);
  }

  console.log(`PASS test_ais2_templates: ${templates.length} templates verified across ${VALID_KINDS.length} kinds; ${renderedA.length} filled deterministically from seed-7 (${snap.dateStrFn(snap.G.t)}).`);
  for (const sample of renderedA.slice(0, 3)) {
    console.log(`  [${sample.kind}/${sample.id}] ${sample.headline} -- ${sample.story}`);
  }
}

run();
