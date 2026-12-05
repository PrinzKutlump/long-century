"use strict";
/* CLOCK1a probe: each "Pause the clock when" switch changes what advanceStop returns, and each major-event signal is detected. Needs `npx vite build`. */
const assert = require("node:assert/strict");
const vm = require("node:vm");
const { readBuiltSource } = require("./build_source");
const context = vm.createContext({
 console, assert, performance, setInterval: () => 1, clearInterval: () => {}, window: { addEventListener() {} },
 document: { addEventListener() {}, querySelector: () => null, createElement: () => ({}), body: { appendChild() {} } }
});
vm.runInContext(readBuiltSource(), context);
vm.runInContext(`
newGame("JAP", 7);
const quiet = () => ({ stop: null, newWars: [] });
const base = { war: true, default: true, projects: true, report: true, major: true };
const st = { t: 5, defaultAt: 5, projectDone: true, reportDone: true, major: "x" };
const sn = { t: 4, defaultAt: undefined };
const probes = [
 ["stopWar", "war", () => ({ stop: null, newWars: [{}] }), {}],
 ["stopDefault", "default", quiet, {}],
 ["stopProjects", "projects", quiet, {}],
 ["stopReport", "report", quiet, {}],
 ["stopMajor", "major", quiet, {}]
];
for (const [key, flag, mk] of probes) {
 const only = {}; for (const f of Object.keys(base)) only[f] = f === flag;
 const state = { ...st }; if (flag !== "default") state.defaultAt = -1; if (flag !== "projects") state.projectDone = false; if (flag !== "report") state.reportDone = false; if (flag !== "major") state.major = null;
 const on = advanceStop(sn, mk(), state, only);
 only[flag] = false;
 const off = advanceStop(sn, mk(), state, only);
 assert.ok(on, key + " on must stop"); assert.equal(off, null, key + " off must not stop");
 console.log("PASS: " + key + " on -> '" + on + "', off -> no stop");
}
const c = me(), tag = c.tag, m0 = () => majorSnap();
assert.equal(majorEvent(m0()), null);
let m = m0(); c.gov = c.gov === "abs" ? "const" : "abs"; assert.match(majorEvent(m), /government/); c.gov = m.gov;
m = m0(); c.ideo = c.ideo === "LIB" ? "CON" : "LIB"; assert.match(majorEvent(m), /government/); c.ideo = m.ideo;
const gp = G.gp.find(t => t !== tag), other = Object.keys(G.c).find(t => t !== tag && t !== gp && G.c[t].alive);
m = m0(); G.wars.push({ id: 99991, att: [gp], def: [other] }); assert.match(majorEvent(m), /declared war/);
m = m0(); G.wars = G.wars.filter(w => w.id !== 99991); assert.match(majorEvent(m), /peace/);
m = m0(); G.c[other].alive = false; assert.match(majorEvent(m), /annexed/); G.c[other].alive = true;
m = m0(); m.alive.delete(other); assert.match(majorEvent(m), /appeared/);
m = m0(); G.gwDone = { ...(G.gwDone || {}), probe: 1 }; assert.match(majorEvent(m), /great work/); delete G.gwDone.probe;
m = m0(); m.rail = false; const p = provsOf(tag)[0], r0 = p.rail; p.rail = 1; assert.match(majorEvent(m), /railway/); p.rail = r0;
m = m0(); m.era = "xx"; assert.match(majorEvent(m), /era/);
console.log("PASS: all four major-event groups detected (government/ruler, great power war and peace, nation born/annexed, great work, first railway, era)");
`, context);
