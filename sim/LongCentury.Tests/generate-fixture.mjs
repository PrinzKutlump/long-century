// Run from any directory with Node. Evaluate only the frozen RNG function.
import { readFileSync, writeFileSync } from 'node:fs';
import { runInNewContext } from 'node:vm';

const source = readFileSync(new URL('../../src/state.js', import.meta.url), 'utf8');
const rngSource = source.split('\n').find(line => line.startsWith('function rng()'));
if (!rngSource) throw new Error('Frozen RNG function not found');
const states = runInNewContext(
  `const G = { seed: 7 }; ${rngSource}; Array.from({ length: 1000 }, () => rng() * 4294967296)`,
  {},
  { timeout: 1000 },
);
writeFileSync(new URL('./seed7.txt', import.meta.url), Array.from({ length: 250 }, (_, row) => states.slice(row * 4, row * 4 + 4).join(' ')).join('\n') + '\n');
