// Answer key for JsMath.Pow (GD9d #777): Math.pow as the reference Node computes it, one "x y result" line per case.
// Run: node sim/LongCentury.Tests/generate-pow-fixture.mjs > sim/LongCentury.Tests/pow-cases.txt
let s = 7;
const rnd = () => { s ^= s << 13; s ^= s >>> 17; s ^= s << 5; return (s >>> 0) / 4294967296; };
const out = [];
const str = v => (Object.is(v, -0) ? "-0" : String(v));
const add = (x, y) => out.push(`${str(x)} ${str(y)} ${str(Math.pow(x, y))}`);
for (let t = 0; t <= 1200; t += 3) for (const civT of [0, 100, 555]) add((t - civT) / 840, 3);   // civRamp's cubes
for (let i = 0; i < 1500; i++) add(rnd() * 10, (rnd() - .5) * 10);
for (let i = 0; i < 500; i++) add((rnd() - .5) * 1e6, Math.floor((rnd() - .5) * 12));
for (let i = 0; i < 200; i++) add(rnd() * 1e-300, rnd() * 3);
for (const [x, y] of [[0, 0], [-0, -3], [-8, 1 / 3], [2, 1024], [2, -1075], [1, Infinity], [-1, Infinity], [NaN, 0], [0.5, -Infinity], [-2, 3], [-2, 0.5], [10, 308], [1.0000001, 1e10]]) add(x, y);
process.stdout.write(out.join("\n") + "\n");
