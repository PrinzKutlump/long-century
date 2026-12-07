"use strict";
// Calibration harness (read-only): replays century.js's loop for an AI-only world and writes per-war and
// per-snapshot data as JSON. It does not change the engine. Usage: node tools/cal_harness.js <seed> <out.json>
const fs = require("node:fs"), vm = require("node:vm");
const { createHash } = require("node:crypto");
const { basename } = require("node:path");
const { readBuiltSource } = require("./build_source");
const seed = +(process.argv[2] || 7), out = process.argv[3] || `/tmp/cal_seed_${seed}.json`;
const source = readBuiltSource();
const build = {
 file: basename(process.env.LC_BUILD || "lc-app-bundle.js"),
 sha256: createHash("sha256").update(source).digest("hex"),
 node: process.version
};
const nodes = new Map();
const context = {
 console: { log() {} }, performance, digest: () => "", memory: () => 0, writeSave() {}, saveAt: new Set(), emit: json => fs.writeFileSync(out, json),
 args: { seed, player: null }, build, window: { addEventListener() {} },
 document: { addEventListener() {}, querySelector: s => nodes.get(s), createElement: () => ({}), body: { appendChild: n => nodes.set("#" + n.id, n) } }
};
const harness = `
 newGame(null, args.seed);
 const calRec = { seed: args.seed, build, wars: [], destroyed: [], formed: [], renamed: [], snaps: {}, britishIndia: {}, gpByYear: {} };
 // Fixed geography of the calibration map, independent of province ownership.
 const calRegions = {
  "Europe": "LON MID SCO IRE PAR LYO BDX MRS LOR MAD CAT AND GLC LIS HOL BRU BER RHN SIL KON PSN HNV DRE MUN STU COP SLH VIE BOH HUN TRS GAL LOM CRO ZUR PIE TUS ROM NAP PAL STO NOR FIN SPB MOS UKR MSK WAR KAZ ODE IST SOF SAL BSN SRB BUC ATH",
  "Middle East": "TIF SMY ANK ERZ BAG DAM MEC CAI ASW TEH SHI MUS YEM RIY RUB",
  "South Asia": "KAB CAL DEL MDR BOM NAG HYD CEY ASM LAH MUL PES SND NEP AVA",
  "East Asia": "PEK MUK JIN NAN WUH CHG CAN FUZ KUN XIA URU LHA ULA SEO EDO OSA KYU TOH TNK SGN BKK MLY BOR MNL SUM JAV",
  "Americas": "QUE TOR JAM HAV NEN NYC RIC NOL CIN STL MEX CHH SFO YUC TEX GUA HAI BOG CCS QUI LIM LPZ SCL BUE COR ASU MVD RIO BAH POA BLM ORG PLN RUP PAT GRL ARC AMI",
  "Africa": "CPT ALG LUA MOZ TRP KHA TUN MOR ZAN SEN GLD LAG CGO KEN MOG SAH SAE KAL SOK NAT TRV ADD TAN",
  "Other": "SYD WAU NZL AUI URA OMS IRK ORE BKH SIN"
 };
 const calRegionByProvince = new Map(Object.entries(calRegions)
  .flatMap(([region, ids]) => ids.split(" ").map(id => [id, region])));
 const calRegion = province => calRegionByProvince.get(province) || "Unmapped";
 const calCapital = tag => G.c[tag]?.cap;
 const CAL_SNAP = { 168: 1850, 528: 1880, 936: 1914 };
 const calLive = () => Object.keys(G.c).filter(t => G.c[t].alive);
 let calKnown = new Set(calLive());
 const calNames = Object.fromEntries(calLive().map(t => [t, G.c[t].n]));
 const calOrig = declareWar, calWars = [];
 const calState = tag => !!(G.c[tag]?.alive && !G.c[tag].overlord);
 const calRecordWar = (w, att, def) => {
  const province = P(w.goal?.prov);
  calWars.push({
   w, t: w.start ?? G.t, att, def, gp: (G.gp || []).slice(), goal: w.goal?.k,
   independent: calState(att) && calState(def) && !(province && !province.o),
   region: calRegion(province?.id || calCapital(w.goal?.tag) || calCapital(def))
  });
 };
 for (const w of G.wars) calRecordWar(w, w.att[0], w.def[0]);
 declareWar = function (...a) {
  const before = G.wars.length, w = calOrig(...a);
  if (w && G.wars.length > before) calRecordWar(w, a[0], a[1]);
  return w;
 };
 const lossByTag = new Map();
 let lossCause = null;
 const withLossCause = (original, cause) => function (...args) {
  const previous = lossCause;
  lossCause = typeof cause === "function" ? cause(args) : cause;
  try { return original.apply(this, args); }
  finally { lossCause = previous; }
 };
 const originalTransfer = transferProv;
 transferProv = function (province, ...args) {
  const tag = province.o, alive = G.c[tag]?.alive;
  const result = originalTransfer.call(this, province, ...args);
  if (alive && !G.c[tag]?.alive) {
   lossByTag.set(tag, {cause: lossCause || "unattributed", region: calRegion(province.id)});
  }
  return result;
 };
 endWar = withLossCause(endWar, ([war]) => war.civil ? "rebellion" : war.goal?.k === "annex" ? "annexation" : "conquest");
 annexAll = withLossCause(annexAll, () => lossCause || "annexation");
 takeProv = withLossCause(takeProv, ([, , war]) => war?.civil ? "rebellion" : lossCause || "conquest");
 plebisciteDo = withLossCause(plebisciteDo, "plebiscite");
 formNation = withLossCause(formNation, "unification");
 unify = withLossCause(unify, "unification");
 rebelWin = withLossCause(rebelWin, "rebellion");
 const calSnap = year => {
  const o = {};
  for (const tag of calLive()) {
   const c = G.c[tag], ps = provsOf(tag);
   let units = 0, steel = 0, iron = 0;
   for (const a of G.armies) if (a.o === tag && !a.naval && !a.reb) units += a.u.length;
   for (const p of ps) { for (const f of p.factories || []) if (f.g === "steel") steel += f._out || 0; if (p.mine === "iron") iron += (p._out && p._out.mine) || 0; }
   o[tag] = { n: c.n, civ: !!c.civ, units, steel: steel * 12, iron: iron * 12, pop: popOf(tag) };
  }
  const india = new Set(G.plist.filter(p =>
   p.o === "GBR" && calRegion(p.id) === "South Asia" && p.id !== "KAB" && p.id !== "CEY"
  ).map(p => p.id));
  const units = G.armies.filter(a => a.o === "GBR" && !a.naval && !a.reb && india.has(a.loc))
   .reduce((sum, a) => sum + a.u.length, 0);
  const pop = [...india].reduce((sum, id) => sum + P(id).pop, 0);
  if (o.GBR) {
   o.GBR.pop -= pop;
   o.GBR.units -= units;
  }
  calRec.britishIndia[year] = {pop, units, provinces: [...india]};
  return o;
 };
 while (G.t < 1200) {
  lossByTag.clear();
  const before = new Map(calLive().map(t => [t, calCapital(t)]));
  monthTick();
  const now = new Set(calLive());
  for (const [t, capital] of before) if (!now.has(t)) {
   const loss = lossByTag.get(t) || {cause: "unattributed", region: calRegion(capital)};
   calRec.destroyed.push({t: G.t, tag: t, ...loss});
  }
  for (const t of now) {
   const region = calRegion(calCapital(t));
   if (!calKnown.has(t)) {
    calRec.formed.push({t: G.t, tag: t, region});
    calKnown.add(t);
   }
   if (calNames[t] && calNames[t] !== G.c[t].n) {
    calRec.renamed.push({t: G.t, tag: t, from: calNames[t], to: G.c[t].n, region});
   }
   calNames[t] = G.c[t].n;
  }
  if (CAL_SNAP[G.t]) calRec.snaps[CAL_SNAP[G.t]] = calSnap(CAL_SNAP[G.t]);
  if (G.t % 12 === 0) calRec.gpByYear[yearOf(G.t)] = (G.gp || []).slice();
 }
 calRec.wars = calWars.map(x => ({ t: x.t, att: x.att, def: x.def, goal: x.goal,
  kind: x.w.civil ? "intra-state" : x.independent ? "inter-state" : "extra-state",
  region: x.region, gp: x.gp, sideA: x.w.att.slice(), sideD: x.w.def.slice() }));
 calRec.formedFlags = Object.values(G.c).filter(c => c.formed).map(c => ({ tag: c.tag, formed: c.formed, alive: c.alive }));
 emit(JSON.stringify(calRec));
`;
const bindings = context;
vm.compileFunction(source + "\n" + harness, Object.keys(bindings))(...Object.values(bindings));
