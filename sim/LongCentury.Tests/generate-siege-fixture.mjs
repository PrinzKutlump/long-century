import { writeFileSync } from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const { fixtures } = loadTestEngine(`
  const army = (o, siege, types, extra = {}) => ({o, siege, loc:"LON", path:[], u:types.map(k => ({k})), ...extra});
  const country = n => ({n, war:[1]});
  function scenario(name, armies, extra = {}, months = 1) {
    G = {t:17, seed:7, player:"DEF", armies,
      prov:{LON:{id:"LON",n:"London",o:"DEF",ctl:"DEF",fort:2,un:95,pop:25, ...extra},
        MID:{id:"MID",o:"DEF",pop:975}},
      c:{DEF:country("Defenders"), ATK:country("Attackers")},
      wars:[{id:1,att:["ATK"],def:["DEF"],ws:0}], msgs:[]};
    G.plist = Object.values(G.prov);
    const snapshot = () => JSON.parse(JSON.stringify(G, (key, value) => key === "plist" ? undefined : value));
    const states = [snapshot()];
    for (let month = 0; month < months; month++) {
      if (month) G.t++;
      siegeTick();
      states.push(snapshot());
    }
    return {name, states};
  }
  globalThis.fixtures = [
    scenario("fortified-capture", [army("ATK",.8,["inf","art","eng"]),army("ATK",.95,["inf"])], {}, 4),
    scenario("contested", [army("ATK",.99,["art","eng"]),army("DEF",0,["inf"],{naval:1})]),
    scenario("retaken", [army("DEF",.99,["inf"])], {ctl:"ATK"}),
    scenario("rebels", [army("ATK",.99,["inf"],{reb:{vs:"DEF"}})]),
    scenario("ineligible", [army("ATK",.99,["inf"],{path:["MID"]}),army("ATK",.99,[]),army("ATK",.99,["art"],{naval:1})]),
    scenario("no-owner", [army("ATK",.99,["inf"])], {o:null}),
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

writeFileSync(new URL("./siege-fixture.json", import.meta.url), format(fixtures) + "\n");
