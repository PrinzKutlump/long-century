// Export the frozen JavaScript flag artwork for Godot.
// Run with node tools/export_flags.mjs, or add --check to verify tracked exports.
import { mkdirSync, readdirSync, readFileSync, writeFileSync } from "node:fs";
import { runInNewContext } from "node:vm";

const root = new URL("../", import.meta.url);
const output = new URL("godot/art/flags/", root);
const read = (path) => readFileSync(new URL(path, root), "utf8");
const { nats } = JSON.parse(read("data/export/WORLD.json"));
const dormant = JSON.parse(read("data/export/DORMANT.json"));
const countries = Object.fromEntries(dormant.map(([tag, , , col]) => [tag, { col }]));
for (const { tag, col } of nats) countries[tag] = { col };

const { tags, render } = runInNewContext(
  read("src/flags.js") + "\n;({ tags: Object.keys(FLAGS), render: flagSVG })",
  { G: { c: countries } },
  { filename: "src/flags.js", timeout: 1000 },
);
const allTags = [...new Set([...Object.keys(countries), ...tags])].sort();
const expected = new Map();
for (const tag of allTags) {
  if (!/^[A-Z0-9]{3}$/.test(tag)) throw new Error(`Invalid flag tag: ${tag}`);
  const markup = render(tag);
  const shapes = markup.slice(markup.indexOf(">") + 1, -"</svg>".length);
  if (!shapes || !markup.endsWith("</svg>")) throw new Error(`Invalid flag markup: ${tag}`);
  const svgHeader = '<svg xmlns="http://www.w3.org/2000/svg" width="120" height="80" viewBox="0 0 30 20">';
  expected.set(`${tag}.svg`, `${svgHeader}\n  ${shapes.replaceAll("><", ">\n  <")}\n</svg>\n`);
}

const check = process.argv.includes("--check");
if (!check) mkdirSync(output, { recursive: true });
const files = new Set(readdirSync(output));
const problems = [...files].filter((name) => name.endsWith(".svg") && !expected.has(name));
for (const [name, svg] of expected) {
  const file = new URL(name, output);
  if (!check) writeFileSync(file, svg);
  else if (!files.has(name) || readFileSync(file, "utf8") !== svg) problems.push(name);
}
if (problems.length) throw new Error(`Unexpected or stale flag exports: ${problems.join(", ")}`);
console.log(`${check ? "Verified" : "Exported"} ${expected.size} flags (${tags.length} drawn, ${allTags.length - tags.length} colour fallback).`);
