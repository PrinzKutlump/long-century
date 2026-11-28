"use strict";
/* FX2 (#99): long AI wars end. Near even after 36 months: white peace. Attacker ahead but short of the goal:
 * it takes what its score buys, never the war goal. July wars get 48 months. A human principal is left alone. */
const ctx = require("./load_test_engine")('\n;globalThis.API={newGame,getG:()=>G,declareWar,peaceMonth,P,provsOf};');
const A = ctx.API, assert = require("node:assert/strict");
A.newGame(null, 7);
const G = A.getG();
const clean = () => { for (const t in G.c) { G.c[t].war = []; G.c[t].truce = {}; } G.wars = []; G.card = null; };
const war = (ws, age, extra) => {
  clean(); G.c.FRA.ai = true; G.c.BAV.ai = true;
  const prov = A.provsOf("BAV")[0].id;
  const w = A.declareWar("FRA", "BAV", { k: "conquer", tag: "BAV", prov });
  assert.ok(w, "war declared");
  Object.assign(w, { ws, start: G.t - age, stalemate: 0 }, extra || {});
  G.c.FRA.we = 0; G.c.BAV.we = 0;
  return { w, prov };
};
const alive = w => G.wars.includes(w);

// 1. near even, 37 months: white peace, borders unchanged
let { w, prov } = war(5, 37);
A.peaceMonth();
assert.equal(alive(w), false, "near-even war ends after 36 months");
assert.equal(A.P(prov).o, "BAV", "white peace keeps the old borders");

// 2. near even, 30 months: still fighting
({ w } = war(5, 30));
A.peaceMonth();
assert.equal(alive(w), true, "a 30-month war is not cut short");

// 3. attacker ahead (score 25, the goal needs 30), 37 months: ends without the war goal
({ w, prov } = war(25, 37));
A.peaceMonth();
assert.equal(alive(w), false, "attacker-ahead war settles after 36 months");
assert.equal(A.P(prov).o, "BAV", "the war goal province is not handed over by a settlement");

// 4. July war at 40 months, near even: continues until 48
({ w } = war(5, 40, { july: true }));
A.peaceMonth();
assert.equal(alive(w), true, "July war runs past 36 months");
w.start = G.t - 49; A.peaceMonth();
assert.equal(alive(w), false, "July war ends after 48 months");

// 5. human principal: no automatic peace
({ w } = war(5, 70));
G.player = "FRA"; G.c.FRA.ai = false;
A.peaceMonth();
assert.equal(alive(w), true, "a human principal makes peace by hand");
console.log("FX2 long-war peace: 5 checks passed");
