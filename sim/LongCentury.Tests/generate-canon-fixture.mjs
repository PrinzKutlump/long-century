// GD8 (#741): answer key for Canon.Number. Each line: the double's 64 bits in hex, then JSON.stringify of it.
// Deterministic: edge cases, then numbers drawn with a fixed xorshift32 seed. Run with Node from any directory.
import { writeFileSync } from 'node:fs';

const view = new DataView(new ArrayBuffer(8));
const bits = x => { view.setFloat64(0, x); return view.getBigUint64(0).toString(16).padStart(16, '0'); };
const edge = [0, -0, 1, -1, 0.1, 0.5, 1 / 3, 2 / 3, 123.45, 18234.5, 18234.25, 1e-6, 1e-7, 9.99e-7, 1.5e-7, 0.000001234,
  1e20, 1e21, 1.5e21, 123456789012345680000, 1e15, 1e16, 2 ** 53, 2 ** 53 + 2, 5e-324, 1.7976931348623157e308,
  2.2250738585072014e-308, 0.49999999999999994, 100, 1e2, 4294967296, 3835194077, -1e-7, -1.5e21, 1e-300, 1e300];
let s = 7;
const rng = () => { s ^= s << 13; s >>>= 0; s ^= s >>> 17; s ^= s << 5; s >>>= 0; return s; };
const drawn = [];
for (let i = 0; i < 1500; i++) {
  view.setUint32(0, rng()); view.setUint32(4, rng());
  const x = view.getFloat64(0);
  if (Number.isFinite(x)) drawn.push(x);
}
// Game-like magnitudes too: money, populations, shares.
for (let i = 0; i < 1500; i++) drawn.push((rng() / 4294967296) * 10 ** ((rng() % 30) - 12) * (rng() % 2 ? 1 : -1));
const lines = [...edge, ...drawn].map(x => `${bits(x)} ${JSON.stringify(x)}`);
writeFileSync(new URL('./canon-numbers.txt', import.meta.url), lines.join('\n') + '\n');
