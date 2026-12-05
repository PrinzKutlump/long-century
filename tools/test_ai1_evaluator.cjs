const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");

const source = fs.readFileSync(path.join(__dirname, "../src/ai.js"), "utf8");
const evaluate = vm.runInNewContext(source + "\nevaluateNationActions");
const actions = [
  { id: "unaffordable", legal: false, effects: { short: { money: 200 } } },
  { id: "rail", legal: true, effects: { short: { money: -3 }, long: { money: 10 } } },
  {
    id: "treaty",
    legal: true,
    effects: { short: { autonomy: 6 }, long: { autonomy: 1 } },
    replies: [
      { id: "accept", legal: true, rival: { short: { money: 1 } } },
      { id: "counter", legal: true, rival: { short: { money: 3 } }, actor: { short: { autonomy: -2 } } },
      { id: "illegal", legal: false, rival: { short: { money: 99 } } }
    ]
  }
];
const input = JSON.stringify(actions);
const state = { horizon: "short", weights: { money: 1, autonomy: 1 }, rivalWeights: { money: 1 } };
const adviser = evaluate(actions, state);
const ai = evaluate(actions, state);
assert.deepEqual(ai, adviser);
assert.equal(adviser.pick.id, "treaty");
assert.equal(adviser.pick.payoffs.short.reply, "counter");
assert.equal(adviser.pick.payoffs.short.score, 4);
assert.equal(adviser.runnerUp.id, "wait");
assert.equal(adviser.reversal.utilityGainToTie, 4);
assert.equal(adviser.reversal.winsTie, true);
assert.equal(evaluate(actions, { ...state, horizon: "long" }).pick.id, "rail");
assert.equal(evaluate([{ id: "tie", legal: true }], state).pick.id, "wait");
assert.equal(evaluate([], state).runnerUp, null);
assert.equal(JSON.stringify(actions), input);
assert.throws(() => evaluate([{ id: "rail", legal: true, effects: { short: { money: NaN } } }], state), /finite/);
console.log("AI1 fixture passed");
