"use strict";

const { writeFileSync } = require("node:fs");
const { join } = require("node:path");
const loadTestEngine = require("../load_test_engine.js");

const w = { money: 1, welfare: 1, legitimacy: 1, autonomy: 1, prestige: 1 };
const reply = (id, rivalMoney, actorWelfare) => ({
  id, legal: true, rival: { short: { money: rivalMoney } }, actor: { short: { welfare: actorWelfare } },
});
const actions65 = Array.from({ length: 65 }, (_, i) => ({ id: "a" + (i + 1), legal: true }));
const replies17 = Array.from({ length: 17 }, (_, i) => ({ id: "r" + (i + 1), legal: true }));

const cases = [
  { name: "short horizon", horizon: "short", weights: w, actions: [
    { id: "b", legal: true, effects: { short: { money: 2 } } },
    { id: "a", legal: true, effects: { short: { money: 1 } } },
  ] },
  { name: "medium horizon flips the pick", horizon: "medium", weights: w, actions: [
    { id: "b", legal: true, effects: { short: { money: 2 }, medium: { money: 0.5 } } },
    { id: "a", legal: true, effects: { short: { money: 1 }, medium: { money: 3 } } },
  ] },
  { name: "long horizon with rival weights", horizon: "long", weights: w,
    rivalWeights: { money: 2, welfare: 1, legitimacy: 0, autonomy: 0, prestige: 0 }, actions: [
      { id: "a", legal: true, effects: { long: { prestige: 1 } }, replies: [
        reply("x", 1, 2),
        reply("y", 3, 4),
      ] },
    ] },
  { name: "wait wins the tie", horizon: "short", weights: w, actions: [
    { id: "aa", legal: true, effects: { short: { money: 0 } } },
  ] },
  { name: "counterparty reply choice", horizon: "short", weights: w, actions: [
    { id: "a", legal: true, effects: { short: { money: 1 } }, replies: [
      reply("x", 1, 2),
      reply("y", 3, 9),
      reply("z", 3, 4),
    ] },
  ] },
  { name: "runner up gains a tie with a lower id", horizon: "short", weights: w, actions: [
    { id: "b", legal: true, effects: { short: { money: 2 } } },
    { id: "a", legal: true, effects: { short: { money: 1 } } },
  ] },
  { name: "runner up loses a tie with a higher id", horizon: "short", weights: w, actions: [
    { id: "a", legal: true, effects: { short: { money: 2 } } },
    { id: "b", legal: true, effects: { short: { money: 1 } } },
  ] },
  { name: "illegal actions are skipped", horizon: "short", weights: w, actions: [
    { id: "a", legal: false },
    { id: "", legal: false, effects: { short: { money: 9 } } },
    { id: "b", legal: true, effects: { short: { money: 1 } } },
  ] },
  { name: "error: bad horizon", horizon: "week", weights: w, actions: [] },
  { name: "error: too many actions", horizon: "short", weights: w, actions: actions65 },
  { name: "error: too many replies", horizon: "short", weights: w,
    actions: [{ id: "a", legal: true, replies: replies17 }] },
  { name: "error: duplicate id", horizon: "short", weights: w, actions: [
    { id: "a", legal: true }, { id: "a", legal: true },
  ] },
  { name: "error: empty id", horizon: "short", weights: w, actions: [{ id: "", legal: true }] },
  { name: "error: non-finite weight", horizon: "short", weights: { money: "NaN" },
    actions: [{ id: "a", legal: true, effects: { short: { money: 1 } } }] },
];

const source = `
  const cases = ${JSON.stringify(cases)};
  globalThis.fixture = cases.map(c => {
    const base = { name: c.name, horizon: c.horizon, weights: c.weights,
      rivalWeights: c.rivalWeights ?? null, actions: c.actions };
    const options = { horizon: c.horizon, weights: c.weights };
    if (c.rivalWeights) options.rivalWeights = c.rivalWeights;
    try { return { ...base, result: evaluateNationActions(c.actions, options) }; }
    catch (e) { return { ...base, error: { name: e.name, message: e.message } }; }
  });
`;

const { fixture } = loadTestEngine(source);
writeFileSync(join(__dirname, "../sim/LongCentury.Tests/Fixtures/nation_actions.json"),
  JSON.stringify(fixture, null, 1) + "\n");
console.log(`wrote ${fixture.length} cases`);
