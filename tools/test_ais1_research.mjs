#!/usr/bin/env node
import assert from "node:assert/strict";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import {
  loadOfflineCorpus,
  researchHistoricalTopic,
  searchOfflineCorpus
} from "./ais1_research_assistant.mjs";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, "..");

async function run() {
  // 1. Dataset checks (#125 acceptance: 50 quotes pre-1929 + 50 facts with source_url & checked field)
  const corpus = loadOfflineCorpus(ROOT);
  assert.equal(corpus.quotes.length, 50, `Expected 50 quotes, got ${corpus.quotes.length}`);
  assert.equal(corpus.facts.length, 50, `Expected 50 facts, got ${corpus.facts.length}`);
  assert.ok(corpus.milestones.length >= 40, "Expected milestones.csv rows loaded");

  const seenIds = new Set();
  for (const q of corpus.quotes) {
    assert.ok(q.id && !seenIds.has(q.id), `Duplicate or empty quote id: ${q.id}`);
    seenIds.add(q.id);
    assert.ok(q.text && q.author && q.work, `Incomplete quote ${q.id}`);
    assert.ok(Number.isInteger(q.year) && q.year < 1929, `Quote ${q.id} year ${q.year} must be < 1929`);
    assert.match(q.source_url, /^https:\/\//, `Quote ${q.id} missing https source_url`);
    assert.equal(typeof q.checked, "boolean"); if (q.checked) assert.ok(q.review, `Quote ${q.id} is checked but has no review note`);
  }

  for (const f of corpus.facts) {
    assert.ok(f.id && !seenIds.has(f.id), `Duplicate or empty fact id: ${f.id}`);
    seenIds.add(f.id);
    assert.ok(f.title && f.text, `Incomplete fact ${f.id}`);
    assert.ok(Number.isInteger(f.year) && f.year >= 1836 && f.year <= 1936, `Fact ${f.id} year ${f.year} out of 1836-1936`);
    assert.match(f.source_url, /^https:\/\//, `Fact ${f.id} missing https source_url`);
    assert.equal(typeof f.checked, "boolean"); if (f.checked) assert.ok(f.review, `Fact ${f.id} is checked but has no review note`);
  }

  // 2. Offline corpus search works with zero network
  const railMatches = searchOfflineCorpus("railway", { rootDir: ROOT });
  assert.ok(railMatches.length >= 3, "Expected at least 3 offline railway matches");
  assert.ok(railMatches.every((m) => m.source_url), "Every offline match must carry source_url");

  // 3. Explicit offline mode
  const offlineRes = await researchHistoricalTopic({
    query: "Ottoman constitution",
    offline: true,
    rootDir: ROOT
  });
  assert.equal(offlineRes.mode, "offline-corpus");
  assert.equal(offlineRes.offlineFallback, true);
  assert.ok(offlineRes.items.length >= 1, "Expected offline match for Ottoman constitution");

  // 4. Simulated network outage automatically falls back to offline corpus without crashing
  const netFailRes = await researchHistoricalTopic({
    query: "Suez Canal",
    apiKey: "test-key",
    rootDir: ROOT,
    clientFactory: () => ({
      models: {
        generateContent: async () => {
          const err = new Error("fetch failed: ENOTFOUND generativelanguage.googleapis.com");
          err.code = "ENOTFOUND";
          throw err;
        }
      }
    })
  });
  assert.equal(netFailRes.mode, "offline-corpus");
  assert.equal(netFailRes.offlineFallback, true);
  assert.ok(netFailRes.reason.includes("network-unavailable"));
  assert.ok(netFailRes.items.length >= 1, "Expected offline Suez Canal fallback match");

  // 5. Online mocked Google Search grounding extraction
  const onlineRes = await researchHistoricalTopic({
    query: "Treaty of Lahore 1846",
    apiKey: "test-key",
    rootDir: ROOT,
    clientFactory: () => ({
      models: {
        generateContent: async (params) => {
          assert.equal(params.model, "gemini-4-hydrogen");
          assert.deepEqual(params.config.tools, [{ googleSearch: {} }]);
          return {
            text: "Treaty of Lahore signed on 9 March 1846 after the First Anglo-Sikh War.",
            candidates: [
              {
                groundingMetadata: {
                  groundingChunks: [
                    { web: { uri: "https://en.wikipedia.org/wiki/Treaty_of_Lahore", title: "Treaty of Lahore" } }
                  ]
                }
              }
            ]
          };
        }
      }
    })
  });
  assert.equal(onlineRes.mode, "google-search-grounded");
  assert.equal(onlineRes.offlineFallback, false);
  assert.equal(onlineRes.checked, false);
  assert.equal(onlineRes.groundingSources.length, 1);

  // 6. Verify no engine or UI file calls Gemini or imports the assistant
  const engineFiles = JSON.parse(fs.readFileSync(path.join(ROOT, "engine-files.json"), "utf8"));
  for (const f of engineFiles) {
    const content = fs.readFileSync(path.join(ROOT, "src", f), "utf8");
    assert.ok(!content.includes("@google/genai"), `Engine file src/${f} must not import @google/genai`);
    assert.ok(!content.includes("ais1_research_assistant"), `Engine file src/${f} must not import assistant`);
  }

  console.log("PASS test_ais1_research: 50 quotes (<1929), 50 facts (1836-1936), offline & Search grounding checks passed.");
}

run().catch((err) => {
  console.error("FAIL", err);
  process.exit(1);
});
