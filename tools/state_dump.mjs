// GD7 (#740): monthly core-state dump from the frozen JS reference, for the Godot/C# lockstep parity check.
// Usage: node tools/state_dump.mjs <seed> <months> [--player TAG|AI] [--out DIR] [--start] [--hashes-only]
//  seed      positive integer (century.js uses 7)
//  months    months to simulate from 1 Jan 1836; one dump after each month
//  --player  nation the campaign is played as, default SWI (as century.js); AI = no player
//  --out     output folder, default /tmp/lc_state_dump/seed-<seed>
//  --start   also write month 0 (the state newGame makes, before any month runs)
//  --hashes-only  write only hashes.txt, not the JSON files (a 1200-month run is several GB of JSON)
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
 const options = { player: "SWI", out: null, start: false, hashesOnly: false };
 const positional = [];
 for (let i = 0; i < argv.length; i++) {
  const arg = argv[i];
  if (arg === "--player") options.player = argv[++i];
  else if (arg === "--out") options.out = argv[++i];
  else if (arg === "--start") options.start = true;
  else if (arg === "--hashes-only") options.hashesOnly = true;
  else if (arg.startsWith("--")) throw new Error("Unknown option: " + arg);
  else positional.push(arg);
 }
 const [seed = "7", months = "120"] = positional;
 if (!/^[1-9][0-9]*$/.test(seed)) throw new Error("Use a positive integer seed.");
 if (!/^[1-9][0-9]*$/.test(months)) throw new Error("Use a positive whole number of months.");
 if (!options.player) throw new Error("--player needs a nation tag or AI.");
 return { ...options, seed: +seed, months: +months, out: options.out || `/tmp/lc_state_dump/seed-${seed}` };
}

// Runs the game in a vm like century.js and calls onMonth(month, saveJsonText) after each month (and month 0 if start).
// The month loop is century.js's: cardDefault() for a pending card, advanceCampaign for a living player, else monthTick.
export function runDump({ seed, months, player, start }, onMonth) {
 const harness = `
  newGame(args.player, args.seed);
  if (args.player && !G.c[args.player]?.alive) throw new Error("Unknown playable nation: " + args.player);
  if (args.start) onMonth(G.t, saveJSON());
  const end = G.t + args.months;
  while (G.t < end) {
   if (G.card) cardDefault();
   const month = G.t;
   if (args.player && G.c[args.player].alive) advanceCampaign(month);
   else monthTick();
   if (G.t !== month + 1) throw new Error("Month did not advance: " + dateStr(month));
   onMonth(G.t, saveJSON());
  }
 `;
 const document = { addEventListener() {}, querySelector: () => undefined, createElement: () => ({}), body: { appendChild() {} } };
 const bindings = { console: { log() {} }, performance, window: { addEventListener() {} }, document, PROFILE: false, onMonth,
  args: { seed, months, start, player: player === "AI" ? null : player } };
 compileFunction(readBuiltSource() + "\n" + harness, Object.keys(bindings))(...Object.values(bindings));
}

export function main(argv) {
 const options = parseArgs(argv);
 mkdirSync(options.out, { recursive: true });
 const lines = [];
 let last = null;
 runDump(options, (month, saveJsonText) => {
  const name = `month-${String(month).padStart(4, "0")}.json`;
  const text = coreText(saveJsonText);
  const hash = sha256(text);
  if (!options.hashesOnly) writeFileSync(join(options.out, name), text);
  lines.push(`${hash}  ${name}`);
  last = { month, hash };
 });
 writeFileSync(join(options.out, "hashes.txt"), lines.join("\n") + "\n");
 console.log(`state_dump seed ${options.seed} ${options.player}: ${lines.length} months to month ${last.month}; ` +
  `last core hash ${last.hash}; ${options.hashesOnly ? "hashes only" : "dumps"} in ${options.out}`);
 return last;
}

if (import.meta.url === `file://${process.argv[1]}`) main(process.argv.slice(2));
