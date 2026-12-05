// Generate the presentation asset from the current province geometry source.
import { readFileSync, writeFileSync } from "node:fs";
import vm from "node:vm";

const root = new URL("../", import.meta.url);
const read = (path) => readFileSync(new URL(path, root), "utf8");
const files = JSON.parse(read("engine-files.json")).filter((file) => /^world(?:-provinces-\d+)?\.js$/.test(file));
const source = files.map((file) => read(`src/${file}`)).join("\n");
const provinces = vm.runInNewContext(source + "\nWORLD.provs", {});

const entries = provinces.map(({ id, d }) => {
  const rings = (d.match(/M[^MZ]*/g) || []).map((ring) =>
    ring.match(/-?\d+(?:\.\d+)?/g).map(Number)).filter((ring) => ring.length >= 4);
  const lines = rings.map((ring) => {
    const groups = [];
    for (let index = 0; index < ring.length; index += 28) groups.push(ring.slice(index, index + 28).join(","));
    return "[" + groups.join(",\n") + "]";
  });
  return JSON.stringify(id) + ":[" + lines.join(",\n") + "]";
});
const json = "{\n" + entries.join(",\n") + "\n}\n";
const target = new URL("src/ui/mapGeometry.json", root);
if (process.argv.includes("--check")) {
  if (readFileSync(target, "utf8") !== json) throw new Error("Regenerate map geometry with node tools/map_geometry.mjs");
} else writeFileSync(target, json);
console.log(`${provinces.length} province shapes, ${Buffer.byteLength(json)} bytes`);
