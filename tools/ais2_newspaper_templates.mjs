import fs from "node:fs";
import path from "node:path";

export const VALID_KINDS = [
  "war",
  "peace",
  "treaty",
  "invention",
  "election",
  "disaster",
  "construction",
  "economy",
  "player_deeds"
];

export const REQUIRED_SLOTS = ["nation", "province", "leader", "number", "date"];

/** Deterministic 32-bit FNV-1a hash for offline template selection. */
export function fnv1a(str) {
  let h = 0x811c9dc5;
  for (let i = 0; i < str.length; i++) {
    h ^= str.charCodeAt(i);
    h = Math.imul(h, 0x01000193);
  }
  return h >>> 0;
}

export function loadNewspaperTemplates(rootDir = process.cwd()) {
  const filePath = path.join(rootDir, "data", "history", "newspaper_templates.json");
  const parsed = JSON.parse(fs.readFileSync(filePath, "utf8"));
  if (!parsed || !Array.isArray(parsed.templates)) {
    throw new Error("Invalid newspaper_templates.json format");
  }
  return parsed;
}

export function eraForYear(year) {
  if (year < 1848) return 1;
  if (year < 1871) return 2;
  if (year < 1914) return 3;
  return 4;
}

export function selectTemplate(templates, { kind, era = null, seedKey = "default" }) {
  const byKind = templates.filter((t) => t.kind === kind);
  if (!byKind.length) throw new Error(`No templates found for kind: ${kind}`);
  const matchingEra = era ? byKind.filter((t) => t.era === era || t.era === "all") : byKind;
  const pool = matchingEra.length ? matchingEra : byKind;
  const idx = fnv1a(`${kind}:${era ?? "any"}:${seedKey}`) % pool.length;
  return pool[idx];
}

export function fillTemplate(template, slots) {
  const replaceFn = (_, key) => {
    if (slots[key] === undefined || slots[key] === null || slots[key] === "") {
      throw new Error(`Missing value for slot {${key}} in template ${template.id}`);
    }
    return String(slots[key]);
  };
  return {
    id: template.id,
    kind: template.kind,
    era: template.era,
    register: template.register,
    headline: template.headline.replace(/\{([a-z0-9_]+)\}/g, replaceFn),
    story: template.story.replace(/\{([a-z0-9_]+)\}/g, replaceFn)
  };
}

function leaderTitle(nation) {
  if (!nation) return "the Cabinet";
  if (nation.gov === "abs") return `${nation.adj || nation.n} Court`;
  if (nation.gov === "dem" || nation.gov === "pres") return `${nation.adj || nation.n} Presidency`;
  if (nation.gov === "prol" || nation.gov === "fasc") return `${nation.adj || nation.n} Directorate`;
  return `${nation.adj || nation.n} Ministry`;
}

/**
 * Extracts deterministic slot payloads across all 9 kinds from a real game state snapshot.
 */
export function extractSeed7FeedItems(snapshot, perKind = 3) {
  const { G, provinces, yearOfFn, dateStrFn } = snapshot;
  const nations = Object.values(G.c).filter((c) => c && c.alive);
  const byPower = [...nations].sort((a, b) => (b.pres || 0) - (a.pres || 0));
  const items = [];
  const capName = (c) => provinces[c.cap]?.n || c.n;

  for (let i = 0; i < perKind; i++) {
    const nWar = byPower[i % byPower.length];
    const logWar = G.msgs.find((m) => m.cat === "war") || G.log[i];
    const monthWar = logWar ? logWar.t : G.t;
    items.push({
      kind: "war",
      era: eraForYear(yearOfFn(monthWar)),
      seedKey: `seed7:war:${i}:${monthWar}`,
      slots: {
        nation: nWar.n,
        province: capName(nWar),
        leader: leaderTitle(nWar),
        number: Math.max(4, Math.round((nWar.stat?.N?.SOL || 120) / 10)),
        date: dateStrFn(monthWar)
      }
    });

    const nPeace = byPower[(i + 1) % byPower.length];
    const mPeace = G.msgs.find((m) => m.cat === "diplomacy") || G.log[i + 1] || { t: G.t };
    items.push({
      kind: "peace",
      era: eraForYear(yearOfFn(mPeace.t)),
      seedKey: `seed7:peace:${i}:${mPeace.t}`,
      slots: {
        nation: nPeace.n,
        province: capName(nPeace),
        leader: leaderTitle(nPeace),
        number: Math.max(12, Math.round((nPeace.pres || 15) * 3)),
        date: dateStrFn(mPeace.t)
      }
    });

    const nTreaty = byPower[(i + 2) % byPower.length];
    const tMonth = Math.max(1, G.t - (i + 2) * 3);
    items.push({
      kind: "treaty",
      era: eraForYear(yearOfFn(tMonth)),
      seedKey: `seed7:treaty:${i}:${tMonth}`,
      slots: {
        nation: nTreaty.n,
        province: capName(nTreaty),
        leader: leaderTitle(nTreaty),
        number: Math.max(6, 5 + (nTreaty.ally?.length || 1) * 4),
        date: dateStrFn(tMonth)
      }
    });

    const nInv = byPower[(i + 3) % byPower.length];
    const invTechCount = Object.keys(nInv.tech || {}).filter((k) => nInv.tech[k]).length;
    const invMonth = Math.max(1, G.t - (i + 1) * 4);
    items.push({
      kind: "invention",
      era: eraForYear(yearOfFn(invMonth)),
      seedKey: `seed7:invention:${i}:${invMonth}`,
      slots: {
        nation: nInv.n,
        province: capName(nInv),
        leader: leaderTitle(nInv),
        number: Math.max(15, invTechCount * 5 + 20),
        date: dateStrFn(invMonth)
      }
    });

    const electNations = nations.filter((c) => c.gov === "const" || c.gov === "dem");
    const nEl = (electNations.length ? electNations : byPower)[i % (electNations.length || byPower.length)];
    const elMonth = Math.max(1, G.t - (i + 3) * 2);
    items.push({
      kind: "election",
      era: eraForYear(yearOfFn(elMonth)),
      seedKey: `seed7:election:${i}:${elMonth}`,
      slots: {
        nation: nEl.n,
        province: capName(nEl),
        leader: leaderTitle(nEl),
        number: Math.max(45, 52 + i * 7),
        date: dateStrFn(elMonth)
      }
    });

    const nDis = byPower[(i + 4) % byPower.length];
    const disProv = Object.values(provinces).find((p) => p.o === nDis.tag) || provinces[nDis.cap];
    const disMonth = Math.max(1, G.t - (i + 4) * 3);
    items.push({
      kind: "disaster",
      era: eraForYear(yearOfFn(disMonth)),
      seedKey: `seed7:disaster:${i}:${disMonth}`,
      slots: {
        nation: nDis.n,
        province: disProv?.n || capName(nDis),
        leader: leaderTitle(nDis),
        number: Math.max(8, 12 + i * 9),
        date: dateStrFn(disMonth)
      }
    });

    const nCon = byPower[(i + 5) % byPower.length];
    const mCon = G.msgs.find((m) => m.cat === "economy") || { t: Math.max(1, G.t - i * 5) };
    items.push({
      kind: "construction",
      era: eraForYear(yearOfFn(mCon.t)),
      seedKey: `seed7:construction:${i}:${mCon.t}`,
      slots: {
        nation: nCon.n,
        province: capName(nCon),
        leader: leaderTitle(nCon),
        number: Math.max(25, 40 + i * 18),
        date: dateStrFn(mCon.t)
      }
    });

    const nEc = byPower[(i + 6) % byPower.length];
    const ecNum = Math.max(5, Math.round(Math.abs(nEc.stat?.inc || 120) / 100));
    items.push({
      kind: "economy",
      era: eraForYear(yearOfFn(G.t - i * 2)),
      seedKey: `seed7:economy:${i}:${G.t}`,
      slots: {
        nation: nEc.n,
        province: capName(nEc),
        leader: leaderTitle(nEc),
        number: ecNum,
        date: dateStrFn(Math.max(1, G.t - i * 2))
      }
    });

    const player = G.c[G.player || "SWI"] || byPower[0];
    const plMonth = Math.max(1, G.t - i * 6);
    items.push({
      kind: "player_deeds",
      era: eraForYear(yearOfFn(plMonth)),
      seedKey: `seed7:player_deeds:${i}:${plMonth}`,
      slots: {
        nation: player.n,
        province: capName(player),
        leader: leaderTitle(player),
        number: Math.max(5, Math.round((player.pres || 12) + i * 4)),
        date: dateStrFn(plMonth)
      }
    });
  }
  return items;
}
