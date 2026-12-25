// GD6 (#739): first wrote the game's data tables from the retired JS engine. data/game is now hand-edited and this
// tool never writes it (#1637). Read-only: loads the engine sources in a sandbox. Usage:
//   node tools/export_data.mjs --check    exit 0 if data/game still equals what the JS engine holds, 3 if not
// CI uses that to decide whether the JS engine can still be the answer key for the C# parity steps.
// JSON conventions (also in data/game/README.md):
//   {"$set":[...]}  a JavaScript Set          {"$map":[[k,v],...]}  a Map
//   {"$num":"Infinity"|"-Infinity"|"NaN"}       {"$undef":1}  undefined inside an array
//   {"$fn":"<source>"}  a function (rule code, ported by hand; kept for reference)
//   {"$ref":"TABLE/key/0/key"}  the same object as at that path (first place it appears, tables in engine order)
import { createRequire } from "node:module";
import { readFileSync, readdirSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const require = createRequire(import.meta.url);
export const ROOT = join(dirname(fileURLToPath(import.meta.url)), "..");
export const OUT = join(ROOT, "data/game");
const FILES = require(join(ROOT, "engine-files.json"));
const { readEngineFile } = require(join(ROOT, "scripts/transpile-engine.cjs"));

// Top-level names that are game state, caches or counters, not data tables.
export const SKIP = {
 G: "the game state itself (GD7 dumps it every month)",
 ADJ: "adjacency cache, built by newGame from WORLD",
 _FG: "freight graph cache, built during play",
 TECH_FX: "WeakMap cache of tech effects",
 UID: "id counter, part of the game state"
};

// Every top-level const/let/var in engine order: [{name, file}]
export function engineNames() {
 const out = [];
 for (const file of FILES) {
  const text = readEngineFile(ROOT, file);
  for (const m of text.matchAll(/^(?:const|let|var)\s+([A-Za-z_$][\w$]*)\s*=/gm)) out.push({ name: m[1], file });
 }
 return out;
}

// Load a fresh engine; `body` runs inside its scope with `api` (names, tables) available.
export function loadEngine(body = "") {
 const loadTestEngine = require(join(ROOT, "load_test_engine.js"));
 const names = engineNames().map(n => n.name);
 const grab = names.map(n => `try{api.tables[${JSON.stringify(n)}]=${n};}catch(e){}`).join("\n");
 const scope = loadTestEngine(`const api=globalThis.api={tables:{}};\n${grab}\n${body}`);
 return scope.api;
}

const isTable = v => v !== null && typeof v === "object";

// Encode one table; `seen` maps object -> path for $ref across all tables.
function encode(value, path, seen) {
 if (typeof value === "function") return { $fn: value.toString() };
 if (typeof value === "number" && !Number.isFinite(value)) return { $num: String(value) };
 if (value === undefined) return { $undef: 1 };
 if (!isTable(value)) return value;
 if (seen.has(value)) return { $ref: seen.get(value) };
 seen.set(value, path);
 if (value instanceof Set) return { $set: [...value].map((v, i) => encode(v, `${path}/$set/${i}`, seen)) };
 if (value instanceof Map) return { $map: [...value].map(([k, v], i) => [k, encode(v, `${path}/$map/${i}`, seen)]) };
 if (Array.isArray(value)) return value.map((v, i) => encode(v, `${path}/${i}`, seen));
 const out = {};
 for (const key of Object.keys(value)) out[key] = encode(value[key], `${path}/${key}`, seen);
 return out;
}

// Build {files: {name: text}, manifest} from a loaded engine.
export function buildExport(api = loadEngine()) {
 const seen = new Map(), files = {}, constants = {}, tables = [];
 for (const { name, file } of engineNames()) {
  if (name in SKIP || !(name in api.tables)) continue;
  const value = api.tables[name];
  if (typeof value === "function") continue;
  if (!isTable(value)) { constants[name] = encode(value, name, seen); tables.push({ name, file, kind: "constant" }); continue; }
  const kind = value instanceof Set ? "set" : value instanceof Map ? "map" : Array.isArray(value) ? "array" : "object";
  files[`${name}.json`] = JSON.stringify(encode(value, name, seen), null, 1) + "\n";
  tables.push({ name, file, kind, out: `${name}.json` });
 }
 files["constants.json"] = JSON.stringify(constants, null, 1) + "\n";
 const manifest = { ticket: "GD6 #739", engineFiles: FILES, skipped: SKIP, tables };
 files["index.json"] = JSON.stringify(manifest, null, 1) + "\n";
 return { files, manifest };
}

// Decode a table back into JavaScript. Functions come from `live` (same path), because code is ported by hand.
function decode(json, live, path, made, top) {
 if (!isTable(json)) return json;
 if (Array.isArray(json)) {
  const arr = path === top.path ? top.live : [];
  made.set(path, arr);
  const items = json.map((v, i) => decode(v, live?.[i], `${path}/${i}`, made, top));
  arr.splice(0, arr.length, ...items);
  return arr;
 }
 if ("$fn" in json) {
  if (typeof live !== "function") throw new Error(`${path}: no live function to restore`);
  return live;
 }
 if ("$num" in json) return Number(json.$num);
 if ("$undef" in json) return undefined;
 if ("$ref" in json) {
  if (!made.has(json.$ref)) throw new Error(`${path}: $ref ${json.$ref} not decoded yet`);
  return made.get(json.$ref);
 }
 const target = path === top.path ? top.live : null;
 if ("$set" in json) {
  const set = target || new Set();
  made.set(path, set);
  const liveItems = live instanceof Set ? [...live] : [];
  const items = json.$set.map((v, i) => decode(v, liveItems[i], `${path}/$set/${i}`, made, top));
  set.clear();
  for (const v of items) set.add(v);
  return set;
 }
 if ("$map" in json) {
  const map = target || new Map();
  made.set(path, map);
  const items = json.$map.map(([k, v], i) => [k, decode(v, live instanceof Map ? live.get(k) : undefined, `${path}/$map/${i}`, made, top)]);
  map.clear();
  for (const [k, v] of items) map.set(k, v);
  return map;
 }
 const obj = target || {};
 made.set(path, obj);
 const entries = Object.keys(json).map(k => [k, decode(json[k], live?.[k], `${path}/${k}`, made, top)]);
 if (target) for (const k of Object.keys(target)) delete target[k];
 for (const [k, v] of entries) obj[k] = v;
 return obj;
}

// Replace every exported table of a loaded engine, in place, with the contents read from `dir`.
export function importInto(api, dir = OUT) {
 const manifest = JSON.parse(readFileSync(join(dir, "index.json"), "utf8"));
 const made = new Map();
 let count = 0;
 for (const t of manifest.tables) {
  if (t.kind === "constant") continue;
  const live = api.tables[t.name];
  const json = JSON.parse(readFileSync(join(dir, t.out), "utf8"));
  decode(json, live, t.name, made, { path: t.name, live });
  count++;
 }
 const constants = JSON.parse(readFileSync(join(dir, "constants.json"), "utf8"));
 for (const [name, v] of Object.entries(constants)) {
  const back = decode(v, undefined, name, made, { path: null });
  if (!Object.is(back, api.tables[name])) throw new Error(`constant ${name} does not round-trip`);
 }
 return count;
}

export function checkExport(dir = OUT) {
 const { files } = buildExport();
 const differ = [];
 for (const [f, text] of Object.entries(files)) {
  let old = null;
  try { old = readFileSync(join(dir, f), "utf8"); } catch {}
  if (old !== text) differ.push(f);
 }
 for (const f of readdirSync(dir)) if (f.endsWith(".json") && !(f in files)) differ.push(f);
 return differ;
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
 if (!process.argv.includes("--check")) {
  console.log("data/game is edited by hand; this tool no longer writes it. Use --check to compare.");
  process.exit(2);
 }
 const differ = checkExport();
 console.log(differ.length ? `data/game differs from the JS engine: ${differ.join(", ")}` : "data/game matches the JS engine");
 process.exit(differ.length ? 3 : 0);
}
