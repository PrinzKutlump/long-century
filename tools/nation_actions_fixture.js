// GD33 (#1333, B273): answer key for the C# port of evaluateNationActions (src/ai.js).
// Read-only: loads src/ai.js in a sandbox, runs the function on hand-built cases (every horizon, a tie that goes to
// wait, a counterparty reply choice, runner-up reversals, the boundaries and every error case) and writes
// sim/LongCentury.Tests/Fixtures/nation_actions.json. Non-finite numbers are written as the strings "NaN", "Infinity"
// and "-Infinity" (JSON cannot hold them); the C# test reads them back.
// Usage (from the repo root): node tools/nation_actions_fixture.js
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");

const root = path.join(__dirname, "..");
const source = fs.readFileSync(path.join(root, "src/ai.js"), "utf8");
const evaluate = vm.runInNewContext(source + "\nevaluateNationActions");
const out = path.join(root, "sim/LongCentury.Tests/Fixtures/nation_actions.json");

const H = ["short", "medium", "long"];
const eff = (obj) => obj; // readability: effects are plain objects keyed by horizon, then metric
const actionsFor = (n) => Array.from({ length: n }, (_, i) => ({
  id: "a" + String(i).padStart(3, "0"), legal: true, effects: { short: { money: i % 7 } },
}));
const replies = (n) => Array.from({ length: n }, (_, i) => ({
  id: "r" + String(i).padStart(2, "0"), legal: true, rival: { short: { money: (i * 37) % 11 } },
}));

const cases = [
  { name: "short horizon: reply choice beats wait", horizon: "short",
    weights: { money: 1, autonomy: 1 }, rivalWeights: { money: 1 },
    actions: [
      { id: "unaffordable", legal: false, effects: { short: { money: 200 } } },
      { id: "rail", legal: true, effects: { short: { money: -3 }, long: { money: 10 } } },
      { id: "treaty", legal: true, effects: { short: { autonomy: 6 }, long: { autonomy: 1 } }, replies: [
        { id: "accept", legal: true, rival: { short: { money: 1 } } },
        { id: "counter", legal: true, rival: { short: { money: 3 } }, actor: { short: { autonomy: -2 } } },
        { id: "illegal", legal: false, rival: { short: { money: 99 } } }] },
    ] },
  { name: "long horizon: rail wins", horizon: "long", weights: { money: 1, autonomy: 1 }, rivalWeights: { money: 1 },
    actions: [
      { id: "rail", legal: true, effects: { short: { money: -3 }, long: { money: 10 } } },
      { id: "treaty", legal: true, effects: { short: { autonomy: 6 }, long: { autonomy: 1 } } }] },
  { name: "medium horizon: welfare and prestige", horizon: "medium",
    weights: { welfare: 2, prestige: 0.5, money: 0.25 }, rivalWeights: { welfare: -1 },
    actions: [
      { id: "schools", legal: true, effects: { medium: { welfare: 3, money: -1 } }, replies: [
        { id: "protest", legal: true, rival: { medium: { welfare: 2 } }, actor: { medium: { welfare: -1 } } },
        { id: "quiet", legal: true, rival: { medium: { welfare: -4 } }, actor: { medium: { prestige: 2 } } }] },
      { id: "parade", legal: true, effects: { medium: { prestige: 5 } } }] },
  { name: "tie goes to wait", horizon: "short", weights: {}, rivalWeights: {},
    actions: [{ id: "tie", legal: true }] },
  { name: "tie between two actions: wait wins, runner-up is the other action", horizon: "short",
    weights: { money: 1 }, rivalWeights: { money: 1 },
    actions: [
      { id: "beta", legal: true, effects: { short: { money: 2 } } },
      { id: "alpha", legal: true, effects: { short: { money: 2 } } }] },
  { name: "runner-up is wait with reversal winsTie true", horizon: "short", weights: { money: 1 }, rivalWeights: { money: 1 },
    actions: [{ id: "gain", legal: true, effects: { short: { money: 4 } } }] },
  { name: "negative only: wait is pick", horizon: "medium", weights: { money: 1 }, rivalWeights: { money: 1 },
    actions: [{ id: "cost", legal: true, effects: { medium: { money: -4 } } }] },
  { name: "no actions", horizon: "long", weights: { money: 1 }, rivalWeights: { money: 1 }, actions: [] },
  { name: "rivalWeights defaults to weights", horizon: "short", weights: { money: 1 },
    actions: [{ id: "deal", legal: true, replies: [
      { id: "x", legal: true, rival: { short: { money: 5 } }, actor: { short: { money: 1 } } },
      { id: "y", legal: true, rival: { short: { money: -5 } }, actor: { short: { money: 9 } } }] }] },
  { name: "reply order: equal rival scores fall back to reply id", horizon: "short", weights: { money: 1 }, rivalWeights: { money: 1 },
    actions: [{ id: "deal", legal: true, replies: [
      { id: "zed", legal: true, rival: { short: { money: 2 } }, actor: { short: { money: 1 } } },
      { id: "ann", legal: true, rival: { short: { money: 2 } }, actor: { short: { money: 5 } } }] }] },
  { name: "wait id in an action is a duplicate", horizon: "short", weights: {}, rivalWeights: {},
    actions: [{ id: "wait", legal: true }] },
  { name: "illegal action with bad id is skipped", horizon: "short", weights: { money: 1 }, rivalWeights: { money: 1 },
    actions: [{ id: "", legal: false }, { id: "ok", legal: true, effects: { short: { money: 1 } } }] },
  { name: "64 actions is allowed", horizon: "short", weights: { money: 1 }, rivalWeights: { money: 1 },
    actions: actionsFor(64) },
  { name: "16 counterparty replies is allowed", horizon: "short", weights: { money: 1 }, rivalWeights: { money: 1 },
    actions: [{ id: "deal", legal: true, replies: replies(16) }] },
  { name: "NaN in weights is ignored when nothing is scored", horizon: "short", weights: { money: NaN }, rivalWeights: { money: NaN },
    actions: [] },
  // error cases: each must throw the same kind and message as the JS
  { name: "error: bad horizon", horizon: "daily", weights: { money: 1 }, rivalWeights: { money: 1 }, actions: [] },
  { name: "error: 65 actions", horizon: "short", weights: { money: 1 }, rivalWeights: { money: 1 }, actions: actionsFor(65) },
  { name: "error: 17 counterparty replies", horizon: "short", weights: { money: 1 }, rivalWeights: { money: 1 },
    actions: [{ id: "deal", legal: true, replies: replies(17) }] },
  { name: "error: duplicate action id", horizon: "short", weights: { money: 1 }, rivalWeights: { money: 1 },
    actions: [{ id: "x", legal: true }, { id: "x", legal: true }] },
  { name: "error: empty action id", horizon: "short", weights: { money: 1 }, rivalWeights: { money: 1 },
    actions: [{ id: "", legal: true }] },
  { name: "error: NaN effect", horizon: "short", weights: { money: 1 }, rivalWeights: { money: 1 },
    actions: [{ id: "rail", legal: true, effects: { short: { money: NaN } } }] },
  { name: "error: Infinity effect", horizon: "short", weights: { money: 1 }, rivalWeights: { money: 1 },
    actions: [{ id: "rail", legal: true, effects: { short: { money: Infinity } } }] },
  { name: "error: NaN weight with a scored action", horizon: "short", weights: { money: NaN }, rivalWeights: { money: 1 },
    actions: [{ id: "rail", legal: true, effects: { short: { money: 1 } } }] },
];

const plain = (v) => JSON.parse(JSON.stringify(v, (k, x) => (typeof x === "number" && !Number.isFinite(x) ? String(x) : x)));

const fixtures = cases.map(({ name, ...input }) => {
  const entry = { name, input: plain({ ...input, weights: input.weights, rivalWeights: input.rivalWeights }) };
  try {
    const result = evaluate(input.actions, { horizon: input.horizon, weights: input.weights, rivalWeights: input.rivalWeights });
    entry.expect = plain({
      horizon: result.horizon,
      pick: result.pick.id,
      runnerUp: result.runnerUp ? result.runnerUp.id : null,
      reversal: result.reversal,
      options: result.options.map((o) => ({
        id: o.id,
        payoffs: Object.fromEntries(H.map((h) => [h, { score: o.payoffs[h].score, reply: o.payoffs[h].reply, effects: o.payoffs[h].effects }])),
      })),
    });
  } catch (err) {
    entry.throws = { kind: err.name, message: err.message };
  }
  return entry;
});

fs.writeFileSync(out, JSON.stringify(fixtures, null, 1) + "\n");
console.log("wrote", path.relative(root, out), fixtures.length, "cases");
