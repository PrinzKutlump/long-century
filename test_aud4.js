"use strict";

const assert = require("node:assert/strict");
const loadEngine = require("./load_test_engine");
const { game } = loadEngine(
  "globalThis.game = { newGame, declareWar, monthTick, P, mkArmy, fight, state: () => G };"
);

for (const [defender, province] of [["EGY", "CAI"], ["GRE", "ATH"]]) {
  game.newGame("OTT", 7);
  const state = game.state();
  const warCount = state.wars.length;
  assert.equal(game.declareWar("OTT", defender, { k: "invalid", p: province }), null);
  assert.equal(game.declareWar("OTT", defender, { k: "conquest", p: "missing" }), null);
  assert.equal(state.wars.length, warCount);

  const war = game.declareWar("OTT", defender, { k: "conquest", p: province });
  assert.ok(war, "Ottoman declaration against " + defender);
  assert.equal(war.goal.k, "conquer");
  assert.equal(war.goal.prov, province);
  assert.equal(war.goal.tag, defender);

  const attacker = game.mkArmy("OTT", province, { inf: 4 }, false);
  const garrison = game.mkArmy(defender, province, { inf: 4 }, false);
  game.fight(game.P(province), [attacker], [garrison], false);
  assert.ok(state.battles.some(battle => battle.p === province));
  for (let month = 0; month < 12; month++) game.monthTick();
  assert.equal(state.t, 12);
  console.log("A20 " + defender + ": declared war, fought at " + province + ", advanced 12 months");
}
