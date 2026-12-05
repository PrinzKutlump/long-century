"use strict";

const { runDist } = require("./a0_dist");

const seat = process.argv[2] || "SWI";
const seed = Number(process.argv[3] || 7);
if (!Number.isSafeInteger(seed) || seed < 1) throw new Error("Use a positive integer seed.");

const names = [
  "purgeWars", "econMonth", "socMonth", "researchMonth", "modMonth", "polMonth",
  "eventsMonth", "gwMonth", "decMonth", "diploMonth", "thMonth", "aiNavy",
  "aiMob", "aiRecruit", "aiBld", "armyMonth", "aiMonth", "progMonth", "acceptCultures",
  "histYear", "roundHouseholdState", "allocateLocalHouseholds", "moneyMonth", "investMonth",
  "bilateralOrders"
];
// Wrap the functions in the benchmark VM only. Nested measurements are inclusive.
const wrappers = names.map(name => `${name} = timed(${JSON.stringify(name)}, ${name});`).join("\n");
const harness = `
let sample = null;
const timed = (name, fn) => (...values) => {
  if (!sample) return fn(...values);
  const start = performance.now();
  try { return fn(...values); }
  finally { sample[name] = (sample[name] || 0) + performance.now() - start; }
};
${wrappers}
newGame(args.player, args.seed);
if (args.player && !G.c[args.player]?.alive) throw new Error("Unknown playable nation: " + args.player);
const years = [1880, 1910, 1936];
const rows = [];
while (G.t < 1200) {
  const month = G.t;
  const year = years.find(y => month >= (y - 1836) * 12 - 12 && month < (y - 1836) * 12);
  sample = year ? {} : null;
  const start = performance.now();
  if (G.card) cardDefault();
  if (args.player && G.c[args.player].alive) advanceCampaign(month);
  else monthTick();
  if (G.t !== month + 1) throw new Error("Month did not advance: " + dateStr(month));
  if (sample) rows.push({ year, month, ms: performance.now() - start, functions: sample });
}
return rows;
`;

const rows = runDist({ seed, player: seat, harness });
const years = [...new Set(rows.map(row => row.year))];
const windows = years.map(year => {
  const window = rows.filter(row => row.year === year);
  const totals = new Map();
  for (const row of window) {
    for (const [name, ms] of Object.entries(row.functions)) {
      totals.set(name, (totals.get(name) || 0) + ms);
    }
  }
  return {
    year,
    meanMs: window.reduce((sum, row) => sum + row.ms, 0) / window.length,
    slowest: window.reduce((value, row) => row.ms > value.ms ? row : value),
    functions: [...totals].sort((a, b) => b[1] - a[1]).slice(0, 10)
      .map(([name, total]) => [name, total / window.length])
  };
});
console.log(JSON.stringify({ node: process.version, seed, seat, windows }, null, 2));
