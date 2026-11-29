"use strict";
/* FX3 (#100): a nation with no debt left to wipe gets no free reset of its empty treasury.
 * Unpaid soldiers desert, prestige falls, credit shuts for two years. A nation with debt defaults as before. */
const ctx = require("./load_test_engine")('\n;globalThis.API={newGame,getG:()=>G,defaultDebt};');
const A = ctx.API, assert = require("node:assert/strict");
A.newGame(null, 7);
const G = A.getG();
const tag = G.gp[0], c = G.c[tag];
const units = () => G.armies.filter(a => a.o === tag).flatMap(a => a.u);
assert.ok(units().length > 0, "nation has units");

// 1. no debt: penalties, treasury back to zero, no reset for free
c.debt = 0; c.tr = -5000; c.insol = 6; c.pres = 50;
const str0 = units().reduce((s, u) => s + u.str, 0), t0 = G.t;
A.defaultDebt(c, false);
assert.equal(c.tr, 0, "treasury brought to zero");
assert.equal(c.pres, 46, "prestige falls by 4");
assert.ok(Math.abs(units().reduce((s, u) => s + u.str, 0) - str0 * 0.8) < 1e-9, "every unit loses a fifth of its strength");
assert.ok(c.noBorrow >= t0 + 24, "credit shut for 24 months");
assert.equal(c.bankN, 1, "bankruptcy counted");
assert.equal(c.insol, 0, "insolvency counter reset");

// 2. with debt: the old default (debt wiped, 120 months shut, prestige -15), no desertion
c.debt = 40000; c.tr = -100; c.pres = 50;
const str1 = units().reduce((s, u) => s + u.str, 0);
A.defaultDebt(c, false);
assert.equal(c.debt, 0, "debt wiped");
assert.equal(c.pres, 35, "prestige falls by 15");
assert.equal(units().reduce((s, u) => s + u.str, 0), str1, "no desertion on a debt default");
assert.ok(c.noBorrow >= G.t + 120, "credit shut for ten years");
console.log("FX3 bankruptcy: 8 checks passed");
