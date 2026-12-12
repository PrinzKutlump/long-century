// GD7 (#740): monthly core-state dump from the frozen JS reference, for the Godot/C# lockstep parity check.
// Usage: node tools/state_dump.mjs <seed> <months> [--player TAG|AI] [--out DIR] [--start] [--hashes-only]
//  seed      positive integer (century.js uses 7)
//  months    months to simulate from 1 Jan 1836; one dump after each month
//  --player  nation the campaign is played as, default SWI (as century.js); AI = no player
//  --out     output folder, default /tmp/lc_state_dump/seed-<seed>
//  --start   also write month 0 (the state newGame makes, before any month runs)
//  --hashes-only  write only hashes.txt, not the JSON files (a 1200-month run is several GB of JSON)
//  --step NAME --at M  (GD9a #773) also write the full state just before and just after the first call of the month
//            Use --command-case KIND with --step execCommand to compare a specific order.
//            function NAME (for example econMonth) during month M: DIR/step-before.json, step-after.json and step.json
//            (name, month, arguments). Full state = the save fields plus the SAVE_SKIP caches and "ext", without plist.
// Writes DIR/month-NNNN.json (the canonical core state, spec in docs/PARITY.md) and DIR/hashes.txt in
// sha256sum format, so `cd DIR && sha256sum -c hashes.txt` verifies the files. Read-only: no game state is changed.
// Needs the Vite build (npx vite build) like century.js; LC_BUILD picks another bundle.
import { createHash } from "node:crypto";
import { mkdirSync, writeFileSync } from "node:fs";
import { createRequire } from "node:module";
import { join } from "node:path";
import { compileFunction } from "node:vm";

const require = createRequire(import.meta.url);
const { readBuiltSource } = require("./build_source.js");

export const sha256 = text => createHash("sha256").update(text).digest("hex");

// The canonical core text: exactly what century.js hashes as stateCoreHash.
// saveJSON() minus the modelRev field, parsed and re-serialised with every "ext" key dropped at any depth.
export function coreText(saveJsonText) {
 return JSON.stringify(JSON.parse(saveJsonText.replace(/"modelRev":[0-9]+,/, "")), (key, value) => key === "ext" ? undefined : value);
}

export function parseArgs(argv) {
 const options = { player: "SWI", out: null, start: false, hashesOnly: false, step: null, at: null, commandCase: null };
 const positional = [];
 for (let i = 0; i < argv.length; i++) {
  const arg = argv[i];
  if (arg === "--player") options.player = argv[++i];
  else if (arg === "--out") options.out = argv[++i];
  else if (arg === "--start") options.start = true;
  else if (arg === "--hashes-only") options.hashesOnly = true;
  else if (arg === "--step") options.step = argv[++i];
  else if (arg === "--at") options.at = argv[++i];
  else if (arg === "--command-case") options.commandCase = argv[++i];
  else if (arg.startsWith("--")) throw new Error("Unknown option: " + arg);
  else positional.push(arg);
 }
 const [seed = "7", months = "120"] = positional;
 if (!/^[1-9][0-9]*$/.test(seed)) throw new Error("Use a positive integer seed.");
 if (!/^[1-9][0-9]*$/.test(months)) throw new Error("Use a positive whole number of months.");
 if (!options.player) throw new Error("--player needs a nation tag or AI.");
 if (options.step !== null || options.at !== null) {
  if (!/^[A-Za-z_$][\w$]*$/.test(options.step || "")) throw new Error("--step needs a function name, for example econMonth.");
  if (!/^(0|[1-9][0-9]*)$/.test(options.at || "")) throw new Error("--at needs a month number (0 = January 1836).");
  if (+options.at >= +months) throw new Error("--at must be before the last month dumped.");
  options.at = +options.at;
 }
 if (options.commandCase !== null && (options.step !== "execCommand" || !["queueRemove", "queueMove", "repayall", "research", "researchQueue", "subject", "rail", "factory", "building", "queue", "reform", "programme"].includes(options.commandCase))) {
  throw new Error("--command-case expects a supported campaign order with --step execCommand.");
 }
 return { ...options, seed: +seed, months: +months, out: options.out || `/tmp/lc_state_dump/seed-${seed}` };
}

// Runs the game in a vm like century.js and calls onMonth(month, saveJsonText) after each month (and month 0 if start).
// The month loop is century.js's: cardDefault() for a pending card, advanceCampaign for a living player, else monthTick.
export function runDump({ seed, months, player, start, step = null, at = null, commandCase = null }, onMonth, onStep = () => {}) {
 // The wrapper only reads the state (JSON.stringify), so the game plays exactly as without it.
 const wrap = step ? `
  if (typeof ${step} !== "function") throw new Error("Not a function: ${step}");
  { const original = ${step}; let done = false;
    const full = () => JSON.stringify({...G,nextArmyId:UID,saveSchema:SAVE_SCHEMA,ruleset:SAVE_RULESET}, (k, v) => k === "plist" ? undefined : v);
    ${step} = function (...stepArgs) {
     if (done || G.t !== args.at) return original.apply(this, stepArgs);
     done = true;
     onStep("before", full(), stepArgs);
     const result = original.apply(this, stepArgs);
     onStep("after", full(), stepArgs);
     return result;
    }; }` : "";
 const harness = `${wrap}
  newGame(args.player, args.seed);
  if (args.player && !G.c[args.player]?.alive) throw new Error("Unknown playable nation: " + args.player);
  if (args.start) onMonth(G.t, saveJSON());
  const end = G.t + args.months;
  while (G.t < end) {
   if (G.card) cardDefault();
   const month = G.t;
   if (args.commandCase && month === args.at) {
    const country = G.c[G.player];
    if (!country?.alive) throw new Error("A command case needs a living player.");
    const order = { ...issueCampaignCommand(G.player), kind: args.commandCase };
    if (order.kind === "repayall") {
     country.debt = 24.5;
     country.tr = 9.5;
    } else if (order.kind === "research" || order.kind === "researchQueue") {
     order.tech = TECHS.find(tech => !country.tech[tech.id] && techReady(country, tech.id, [])).id;
     order.op = "add";
     country.res = null;
     country.resQ = [];
    } else if (order.kind === "subject") {
     const subject = Object.values(G.c).find(other => other.alive && other.tag !== country.tag);
     subject.overlord = country.tag;
     subject.rel[country.tag] = 100;
     subject.tr = Math.max(0, subject.tr);
     subject.war = [];
     country.war = [];
     order.target = subject.tag;
     order.term = "compact";
    } else if (order.kind === "programme") {
     const definition = Object.values(PROGRAMMES)[0];
     country.prog = {[definition.id]: {phase:0,start:month,momentum:50,support:{...definition.groups},
      flags:{},stall:0,done:"",hist:[]}};
     country.war = [];
     country.we = 0;
     country.tr = 1e9;
     country.rp = 1000;
     order.id = definition.id;
     order.choice = definition.phases[0].choices[0].id;
    } else if (order.kind === "reform") {
     country.civ = false;
     country.modRef = [];
     country.modLast = null;
     country.rp = 1000;
     order.reform = "d2";
    } else if (["rail", "factory", "building", "queue"].includes(order.kind)) {
     country.tr = 1e9;
     const provinces = G.plist.filter(p => p.o === country.tag && p.ctl === country.tag);
     if (order.kind === "rail") {
      const province = provinces[0];
      province.rail = 0;
      province.build = province.build.filter(project => project.k !== "rail");
      country.tech.rail1 = 1;
      order.province = province.id;
     } else {
      if (order.kind === "factory") country.fill = Object.fromEntries(Object.keys(GOODS).map(good => [good, 1]));
      const keys = Object.keys(order.kind === "factory" ? RECIPE : BLD);
      const checks = order.kind === "factory" ? facCan : bldCan;
      const province = provinces.find(p => keys.some(key => checks(country, p, key).ok));
      order.province = province.id;
      order[order.kind === "factory" ? "good" : "building"] = keys.find(key => checks(country, province, key).ok);
     }
    } else {
     country.bq = [
      { id: 1, p: country.cap, b: "school" },
      { id: 2, p: country.cap, b: "port" },
     ];
     order.id = 1;
     order.direction = 1;
    }
    const result = execCommand(G.player, order);
    if (!result.ok) throw new Error(result.why);
   }
   if (args.player && G.c[args.player].alive) advanceCampaign(month);
   else monthTick();
   if (G.t !== month + 1) throw new Error("Month did not advance: " + dateStr(month));
   onMonth(G.t, saveJSON());
  }
 `;
 const document = { addEventListener() {}, querySelector: () => undefined, createElement: () => ({}), body: { appendChild() {} } };
 const bindings = { console: { log() {} }, performance, window: { addEventListener() {} }, document, PROFILE: false, onMonth,
  onStep, args: { seed, months, start, at, commandCase, player: player === "AI" ? null : player } };
 compileFunction(readBuiltSource() + "\n" + harness, Object.keys(bindings))(...Object.values(bindings));
}

export function main(argv) {
 const options = parseArgs(argv);
 mkdirSync(options.out, { recursive: true });
 const lines = [];
 let last = null, stepped = 0;
 const onStep = (when, text, stepArgs) => {
  writeFileSync(join(options.out, `step-${when}.json`), text);
  if (when === "after") writeFileSync(join(options.out, "step.json"), JSON.stringify({ name: options.step, month: options.at, args: stepArgs }));
  stepped++;
 };
 runDump(options, (month, saveJsonText) => {
  const name = `month-${String(month).padStart(4, "0")}.json`;
  const text = coreText(saveJsonText);
  const hash = sha256(text);
  if (!options.hashesOnly) writeFileSync(join(options.out, name), text);
  lines.push(`${hash}  ${name}`);
  last = { month, hash };
 }, onStep);
 if (options.step && stepped !== 2) throw new Error(`${options.step} was not called in month ${options.at}`);
 writeFileSync(join(options.out, "hashes.txt"), lines.join("\n") + "\n");
 console.log(`state_dump seed ${options.seed} ${options.player}: ${lines.length} months to month ${last.month}; ` +
  `last core hash ${last.hash}; ${options.hashesOnly ? "hashes only" : "dumps"} in ${options.out}`);
 return last;
}

if (import.meta.url === `file://${process.argv[1]}`) main(process.argv.slice(2));
