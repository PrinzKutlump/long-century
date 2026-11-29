#!/usr/bin/env node
/**
 * AIS1 (#125): Historical Research Assistant with Google Search grounding and offline fallback.
 *
 * - Build-time / server-side helper only; never imported by simulation or game UI (engine-files.json, src/ui*.js).
 * - Online mode: uses @google/genai ("gemini-4-hydrogen") with { googleSearch: {} } grounding.
 * - Offline mode / fallback: searches data/history/quotes_and_facts.json and data/history/milestones.csv
 *   with zero network calls whenever offline=true, GEMINI_API_KEY is absent, or network is unreachable.
 */
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const DEFAULT_ROOT = path.resolve(__dirname, "..");

function parseCsvLine(line) {
  const out = [];
  let cur = "";
  let inQuotes = false;
  for (let i = 0; i < line.length; i++) {
    const ch = line[i];
    if (ch === "\"") {
      if (inQuotes && line[i + 1] === "\"") {
        cur += "\"";
        i++;
      } else {
        inQuotes = !inQuotes;
      }
    } else if (ch === "," && !inQuotes) {
      out.push(cur);
      cur = "";
    } else {
      cur += ch;
    }
  }
  out.push(cur);
  return out;
}

export function loadOfflineCorpus(rootDir = DEFAULT_ROOT) {
  const qfPath = path.join(rootDir, "data", "history", "quotes_and_facts.json");
  const msPath = path.join(rootDir, "data", "history", "milestones.csv");

  const quotesAndFacts = fs.existsSync(qfPath)
    ? JSON.parse(fs.readFileSync(qfPath, "utf8"))
    : { quotes: [], facts: [] };

  const milestones = [];
  if (fs.existsSync(msPath)) {
    const lines = fs.readFileSync(msPath, "utf8").split(/\r?\n/).filter(Boolean);
    if (lines.length > 1) {
      const headers = parseCsvLine(lines[0]);
      for (let i = 1; i < lines.length; i++) {
        const cols = parseCsvLine(lines[i]);
        const row = {};
        for (let j = 0; j < headers.length; j++) {
          row[headers[j]] = cols[j] ?? "";
        }
        milestones.push({
          id: row.id,
          kind: "milestone",
          title: row.name,
          text: row.short_note,
          year: Number(row.real_year) || null,
          month: Number(row.real_month) || null,
          region: row.nation_or_region || "World",
          source_url: row.source_url || "",
          checked: true
        });
      }
    }
  }

  return {
    quotes: (quotesAndFacts.quotes || []).map((q) => ({ ...q, kind: "quote" })),
    facts: (quotesAndFacts.facts || []).map((f) => ({ ...f, kind: "fact" })),
    milestones
  };
}

export function searchOfflineCorpus(
  query,
  { kind = "all", region = "", limit = 8, rootDir = DEFAULT_ROOT } = {}
) {
  const corpus = loadOfflineCorpus(rootDir);
  let pool = [];
  if (kind === "quote" || kind === "quotes") pool = corpus.quotes;
  else if (kind === "fact" || kind === "facts") pool = corpus.facts;
  else if (kind === "milestone" || kind === "milestones") pool = corpus.milestones;
  else pool = [...corpus.quotes, ...corpus.facts, ...corpus.milestones];

  const normRegion = (region || "").trim().toLowerCase();
  if (normRegion) {
    pool = pool.filter((item) => (item.region || "").toLowerCase().includes(normRegion));
  }

  const terms = String(query || "")
    .toLowerCase()
    .split(/[^a-z0-9]+/)
    .filter((t) => t.length >= 2);

  if (terms.length === 0) {
    return pool.slice(0, limit);
  }

  const scored = [];
  for (const item of pool) {
    const haystack = [
      item.title,
      item.text,
      item.author,
      item.work,
      item.region,
      String(item.year || ""),
      ...(Array.isArray(item.tags) ? item.tags : [])
    ]
      .filter(Boolean)
      .join(" ")
      .toLowerCase();

    let score = 0;
    for (const term of terms) {
      if (haystack.includes(term)) score += 1;
    }
    if (score > 0) {
      scored.push({ item, score });
    }
  }

  scored.sort((a, b) => b.score - a.score || (a.item.year || 0) - (b.item.year || 0));
  return scored.slice(0, limit).map((s) => s.item);
}

function isNetworkOrOfflineError(err) {
  const msg = String(err?.message || err || "").toLowerCase();
  const code = String(err?.code || err?.cause?.code || "").toUpperCase();
  return (
    ["ENOTFOUND", "EAI_AGAIN", "ECONNREFUSED", "ETIMEDOUT", "ENETUNREACH", "EHOSTUNREACH"].includes(code) ||
    /fetch failed|network|offline|enotfound|eai_again|econnrefused|etimedout|socket hang up/.test(msg)
  );
}

export async function researchHistoricalTopic({
  query,
  kind = "all",
  region = "",
  limit = 8,
  offline = false,
  allowOfflineFallback = true,
  rootDir = DEFAULT_ROOT,
  apiKey = process.env.GEMINI_API_KEY,
  clientFactory = null
} = {}) {
  const cleanQuery = String(query || "").trim();
  if (!cleanQuery) {
    throw new Error("A historical research query is required.");
  }

  const runOffline = (reason) => {
    const items = searchOfflineCorpus(cleanQuery, { kind, region, limit, rootDir });
    return {
      query: cleanQuery,
      mode: "offline-corpus",
      offlineFallback: true,
      reason,
      groundingSources: items
        .filter((x) => x.source_url)
        .map((x) => ({ title: x.title || x.work || x.id, uri: x.source_url })),
      items
    };
  };

  if (offline) {
    return runOffline("offline-requested");
  }

  if (!apiKey) {
    if (allowOfflineFallback) {
      return runOffline("missing-api-key-offline-fallback");
    }
    throw new Error("GEMINI_API_KEY is not configured.");
  }

  try {
    let ai;
    if (clientFactory) {
      ai = clientFactory(apiKey);
    } else {
      const { GoogleGenAI } = await import("@google/genai");
      ai = new GoogleGenAI({
        apiKey,
        httpOptions: { headers: { "User-Agent": "aistudio-build" } }
      });
    }

    const quoteConstraint =
      kind === "quote" || kind === "quotes"
        ? "Return only quotes published strictly before 1929 (year <= 1928)."
        : "Any quote included must be published strictly before 1929 (year <= 1928); historical facts may cover 1836-1936.";

    const prompt = [
      "You are the historical research assistant for The Long Century (1836-1936).",
      quoteConstraint,
      region ? `Focus region/nation: ${region}.` : "",
      `Research topic: ${cleanQuery}`,
      "Provide concise historical facts, pre-1929 quotes, or event brief notes grounded in verifiable sources."
    ]
      .filter(Boolean)
      .join("\n");

    const response = await ai.models.generateContent({
      model: "gemini-4-hydrogen",
      contents: prompt,
      config: {
        tools: [{ googleSearch: {} }]
      }
    });

    const chunks = response.candidates?.[0]?.groundingMetadata?.groundingChunks || [];
    const groundingSources = chunks
      .filter((c) => c?.web?.uri)
      .map((c) => ({ title: c.web.title || c.web.uri, uri: c.web.uri }));

    return {
      query: cleanQuery,
      mode: "google-search-grounded",
      offlineFallback: false,
      summary: response.text || "",
      groundingSources,
      checked: false,
      offlineMatches: searchOfflineCorpus(cleanQuery, { kind, region, limit: 4, rootDir })
    };
  } catch (err) {
    if (allowOfflineFallback && isNetworkOrOfflineError(err)) {
      return runOffline(`network-unavailable: ${err.message || err}`);
    }
    throw err;
  }
}

async function main() {
  const args = process.argv.slice(2);
  let query = "";
  let kind = "all";
  let region = "";
  let offline = false;
  let limit = 6;

  for (let i = 0; i < args.length; i++) {
    const a = args[i];
    if (a === "--offline") offline = true;
    else if (a === "--kind" && args[i + 1]) kind = args[++i];
    else if (a === "--region" && args[i + 1]) region = args[++i];
    else if (a === "--limit" && args[i + 1]) limit = Number(args[++i]) || 6;
    else if (!a.startsWith("-")) query = query ? `${query} ${a}` : a;
  }

  if (!query) {
    console.error("Usage: node tools/ais1_research_assistant.mjs [--offline] [--kind quote|fact|milestone|all] [--region NAME] <query>");
    process.exit(2);
  }

  const result = await researchHistoricalTopic({ query, kind, region, limit, offline });
  console.log(JSON.stringify(result, null, 2));
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main().catch((err) => {
    console.error(err?.message || err);
    process.exit(1);
  });
}
