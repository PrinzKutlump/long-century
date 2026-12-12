// GD17v (#1120, B208): write the campaign view answer key for the Godot screens, from the frozen JS engine.
// Read-only: loads the engine sources in a sandbox like tools/export_data.mjs, never changes src/. Usage:
//   node tools/export_view_fixture.mjs            write godot/tests/fixtures/campaign_view_seed7.json
//   node tools/export_view_fixture.mjs --check    exit 1 if the fixture differs from a fresh export
// The game plays seed 7 as nation SWI for 1200 months (the same month loop as test_export_data.js and
// tools/state_dump.mjs), then the view is read with the JS campaignView() from src/turn.js.
// Field list and JS source lines: docs/GODOT_VIEW_CONTRACT.md. GD17w (#1128) adds two read-only blocks:
// "nation" (a copy of the player's country object, the fields the economy, trade, research, politics,
// diplomacy and military screens read) and "units" (one summary per army or fleet in G.armies).
// GD17z (#1002, ledger B228): units also carry theatre, conscripts, station and general; the "military" block holds
// the recruitment queue (c.recq), mobilization (c.mob), theatre state (G.th) and the region map (REGIONS, REG_OF).
import { writeFileSync, readFileSync, mkdirSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { loadEngine } from "./export_data.mjs";

export const ROOT = join(dirname(fileURLToPath(import.meta.url)), "..");
export const FIXTURE = join(ROOT, "godot/tests/fixtures/campaign_view_seed7.json");
export const SEED = 7, PLAYER = "SWI", MONTH = 1200;

// Same month loop as test_export_data.js (century.js: cardDefault for a pending card, advanceCampaign for a living player).
const RUN = `api.view = (player, seed, months) => {
 newGame(player, seed);
 while (G.t < months) {
  if (G.card) cardDefault();
  const month = G.t;
  if (player && G.c[player].alive) advanceCampaign(month); else monthTick();
  if (G.t !== month + 1) throw new Error("Month did not advance: " + month);
 }
 const view = campaignView();
 const c = G.c[player];
 const plain = x => JSON.parse(JSON.stringify(x, (k, v) => typeof v === "number" && !Number.isFinite(v) ? String(v) : v));
 const kinds = u => { const k = {}; for (const x of u) k[x.k] = (k[x.k] || 0) + 1; return Object.fromEntries(Object.entries(k).sort()); };
 const units = G.armies.map(a => ({ id: a.id, owner: a.o, loc: a.loc, naval: !!a.naval, rebel: !!a.reb,
  count: a.u.length, kinds: kinds(a.u), strength: plain(a.u.reduce((t, x) => t + x.str, 0)), organisation: plain(a.u.reduce((t, x) => t + x.org, 0)),
  theatre: a.th || null, conscripts: a.u.filter(x => x.mob).length, station: a.sr ?? null,
  general: a.gen ? plain({ id: a.gen.id, n: a.gen.n, age: a.gen.age, atk: a.gen.atk, def: a.gen.def, mv: a.gen.mv }) : null }));
 const provinces = G.plist.map(p => {
  const byType = {};
  for (const q of p.pops || []) { const b = byType[q.t] || (byType[q.t] = { n: 0, inc: 0, cash: 0 }); b.n += q.n; b.inc += q.inc; b.cash += q.cash; }
  return { id: p.id, name: p.n, owner: p.o, controller: p.ctl, x: p.x, y: p.y, terrain: p.t, sea: !!p.sea,
   farm: p.farm, mine: p.mine, population: p.pop, culture: p.c, religion: p.mc, rail: p.rail, fort: p.fort, port: p.port,
   cores: p.core, unrest: p.un, occupation: p.occ, rebels: p.rebels, colony: p.col, waste: !!p.waste,
   factories: (p.factories || []).length, popGroups: byType };
 });
 const others = Object.keys(G.c).filter(t => t !== player && G.c[t] && G.c[t].alive);
 const world = { price: plain(G.price), wars: plain(G.wars), coalitions: plain(G.coal || {}) };
 const research = { pick: pickTech(c) || null, techs: plain(TECHS.map(t => ({ id: t.id, name: t.n, field: t.f, year: t.y, base: t.c, fx: t.fx,
  known: c.tech[t.id] != null, available: !!techAvail(c, t), cost: techCost(c, t) }))) };
 const politics = { upperHouse: plain(c.uh || upperHouse(c)), movements: plain(movements(c)), govElect: GOVS[c.gov].elect };
 const diplomacy = { casusBelli: plain(cbsOf(c)), facts: plain(Object.fromEntries(others.map(t => [t, dipFacts(c, t)]))) };
 // Fixed sites are the landmark or first named endpoint in the JS work definition.
 // National projects use the sponsor's capital because the JS state stores no build site.
 const workSites = {suez:"CAI", transcon:"STL", gotthard:"ZUR", kiel:"SLH", baghdad:"IST",
  transsib:"URA", panama:"BOG", mtcenis:"PIE", ring:"VIE", tokyo:"EDO", india:"CAL", brooklyn:"NYC",
  liberty:"NYC", cpr:"TOR", aswan:"ASW", nobel:"STO", hejaz:"DAM", cape:"CPT", austral:"SYD"};
 const marker = (id, owner, inProgress) => ({id, owner, inProgress, province: workSites[id] || G.c[owner]?.cap || null});
 const greatWorks = Object.entries(G.gwDone || {}).flatMap(([id, owners]) => owners.map(owner => marker(id, owner, false)));
 for (const [owner, nation] of Object.entries(G.c))
  for (const id of Object.keys(nation.gw || {})) greatWorks.push(marker(id, owner, true));
 const completedBuildings = Object.fromEntries(G.plist.flatMap(p => {
  const levels = {...p.bx};
  for (const kind of ["uni", "hosp", "irr", "minew"]) if (p[kind] > 0) levels[kind] = p[kind];
  const completed = Object.fromEntries(Object.entries(levels).filter(([, level]) => level > 0));
  return Object.keys(completed).length ? [[p.id, completed]] : [];
 }));
 const construction = { queue: plain(c.bq || []), ledger: plain(G.constructionLedger || {}),
  buildings: plain(Object.fromEntries(G.plist.filter(p => (p.build || []).length).map(p => [p.id, p.build]))),
  completedBuildings: plain(completedBuildings),
  greatWorks };
 const military = { recq: plain(c.recq || []), mobilization: plain(c.mob || null), theatres: plain(G.th || {}),
  regionOf: plain(REG_OF), regions: plain(REGIONS.map(r => ({ id: r.id, p: r.p }))) };
 return { view, nation: plain(c), units: plain(units), provinces: plain(provinces), world, research, politics, diplomacy, construction, military };
};`;

// The fixture text: the view as JSON, keys in the order the JS builds them, one trailing newline.
export function buildFixture(month = MONTH) {
 const { view, nation, units, provinces, world, research, politics, diplomacy, construction, military } = loadEngine(RUN).view(PLAYER, SEED, month);
 if (!view) throw new Error("campaignView() returned null: no player in the game");
 return JSON.stringify({ ...view, nation, units, provinces, world, research, politics, diplomacy, construction, military }, null, 1) + "\n";
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
 const text = buildFixture();
  if (process.argv.includes("--check")) {
    let old = null;
    try { old = readFileSync(FIXTURE, "utf8"); } catch {}
    const same = old === text;
    console.log(same ? "campaign_view_seed7.json matches the JS engine" : "campaign_view_seed7.json is stale");
    process.exit(same ? 0 : 1);
  }
  mkdirSync(dirname(FIXTURE), { recursive: true });
 writeFileSync(FIXTURE, text);
 console.log(`wrote ${FIXTURE.slice(ROOT.length + 1)}`);
}
