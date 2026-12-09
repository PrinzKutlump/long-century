// Run from the repository root with Node 22. The engine source is loaded unchanged.
import { writeFileSync } from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const { fixtures } = loadTestEngine(`
  const unit = (k, str = 1, org = 1) => ({k, str, org});
  const army = (id, o, u, extra = {}) => ({id, o, u, loc:"LON", path:["MID"], ...extra});
  const province = (id, o, ctl, t, fort) => ({id, o, ctl, t, fort, n:id, pops:[{t:"SOL",n:100}]});
  const country = (tag, n) => ({tag, n, civ:1, ally:[], war:[1], tech:{}, we:0, stat:{pop:3500}});
  const makeState = (armies, back, seed = 7) => ({
    t:17, seed, player:"ATK",
    armies,
    prov:{LON:province("LON","DEF","DEF","p",2), MID:province("MID","DEF",back,"p",0)},
    c:{ATK:country("ATK","Attackers"), DEF:country("DEF","Defenders")},
    wars:[{id:1, att:["ATK"], def:["DEF"], ws:0}],
    msgs:[], battles:[]
  });
  const snapshot = () => JSON.parse(JSON.stringify(G, (key, value) => key === "plist" ? undefined : value));
  function run(name, state, months) {
    G = state;
    G.plist = Object.values(G.prov);
    const before = snapshot(), checkpoints = [];
    for (let month = 0; month < months; ++month) {
      if (month) ++G.t;
      battleTick();
      checkpoints.push(snapshot());
    }
    return {name, before, checkpoints};
  }
  buildAdj();
  const coalition = makeState([
    army(1,"ATK",[unit("inf",.06)]),
    army(2,"NEU",[unit("inf",.06)]),
    army(3,"ALY",[unit("art",.06)]),
    army(4,"DEF",[unit("inf",.06)]),
    army(5,"DEF",[unit("inf",.06)],{naval:1}),
  ], "DEF");
  coalition.c.NEU = {...country("NEU","Neutral"), war:[]};
  coalition.c.ALY = country("ALY","Co-belligerent");
  coalition.wars[0].att.push("ALY");
  globalThis.fixtures = [
    run("coalition-and-neutral", coalition, 1),
    run("four-month-battle", makeState([
      army(1,"DEF",[unit("inf",.08),unit("art",.08)],{dig:2,it:1.1,gen:{n:"Defender",def:2}}),
      army(2,"ATK",[unit("inf",.08),unit("cav",.08),unit("art",.08)],{lnd:1,gen:{n:"Attacker",atk:1}}),
    ], "ATK"), 4),
    run("pursuit-and-blocked-retreat", makeState([
      army(1,"ATK",[unit("inf",.04,0),unit("cav",.20,.01)]),
      army(2,"DEF",[unit("cav"),unit("inf"),unit("art")],{dig:3}),
    ], "DEF"), 1),
    run("tie-and-retreat", makeState([
      army(1,"ATK",[unit("inf",0,0)]),
      army(2,"DEF",[unit("inf",0,0)]),
    ], "ATK"), 1),
    run("only-empty-opponent", makeState([
      army(1,"ATK",[unit("inf")]),
      army(2,"DEF",[]),
    ], "DEF"), 1),
  ];
`);
function format(value, depth = 0) {
  const indent = "  ".repeat(depth);
  const compact = JSON.stringify(value);
  if (compact.length + indent.length < 110 || value === null || typeof value !== "object") return compact;
  const isArray = Array.isArray(value);
  const rows = Object.entries(value).map(([key, child]) =>
    indent + "  " + (isArray ? "" : JSON.stringify(key) + ": ") + format(child, depth + 1));
  return (isArray ? "[" : "{") + "\n" + rows.join(",\n") + "\n" + indent + (isArray ? "]" : "}");
}

for (const { name, before, checkpoints } of fixtures) {
  const content = format([before, ...checkpoints]);
  writeFileSync(new URL(`./land-battle-${name}.json`, import.meta.url), content + "\n");
}
