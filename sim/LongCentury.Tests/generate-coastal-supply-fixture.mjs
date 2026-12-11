import { writeFileSync } from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const { fixtures } = loadTestEngine(`
  buildAdj();
  fillLanes();
  const port = Object.keys(SEAADJ).find(id => SEAADJ[id].length && ADJ[id].length);
  const inland = ADJ[port][0];
  const remote = SEAADJ[port][0][0];
  const ship = Object.keys(UNITS).find(k => !UNITS[k].land && UNITS[k].a > 0);
  const transport = Object.keys(UNITS).find(k => !UNITS[k].land && !UNITS[k].a && UNITS[k].cap);
  const fleet = (o, loc, k, count=1, path=[]) => ({
    o, loc, path, naval:1, u:Array.from({length:count},()=>({k,str:1,org:1}))
  });
  const country = (ally,war) => ({ally,war,tech:{}});
  const nationMap = {HOM:country(["ALLY"],[1]),FOE:country([],[1]),ALLY:country([],[])};
  const army = loc => ({o:"HOM",loc,path:[],u:[{k:"inf"}]});
  function scenario(name, start, fleets, controller="FOE", extras=[]) {
    const active = {[port]:{o:"FOE",ctl:"FOE",sea:1}, [inland]:{o:"FOE",ctl:controller}};
    const forces = [army(start),...fleets,...extras];
    const wars = [{id:1,att:["HOM"],def:["FOE"]}];
    G = {prov:Object.fromEntries(Object.keys(ADJ).map(id => [id, active[id]||{waste:true}])),c:nationMap,armies:forces,wars};
    const landAt={}, navAt={}, navP={};
    for(const a of G.armies) if(a.u.length&&!a.reb) {
      if(a.naval) {
        if(a.u.some(isWarship)&&!a.path.length)(navAt[a.loc]=navAt[a.loc]||[]).push(a.o);
        if(!(a.o in navP))navP[a.o]=navalPower(a.o);
      } else (landAt[a.loc]=landAt[a.loc]||[]).push(a.o);
    }
    _SL={landAt,navAt,navP,c:{}};
    const {ok,hops} = supplyLine(forces[0]);
    return {name,active,forces,c:nationMap,wars,expected:ok?hops:null};
  }
  globalThis.fixtures = [
    scenario("coastal landing",port,[]),
    scenario("inland march to coast",inland,[]),
    scenario("friendly land route preferred",port,[],"HOM"),
    scenario("hostile stationary warship",port,[fleet("FOE",port,ship)]),
    scenario("hostile transport does not close port",port,[fleet("FOE",port,transport)]),
    scenario("moving warship does not close port",port,[fleet("FOE",port,ship,1,[remote])]),
    scenario("hostile sea power cuts supply",port,[fleet("FOE",remote,ship,10)]),
    scenario("allied sea power supports supply",port,[fleet("FOE",remote,ship,10),fleet("ALLY",remote,ship,10)]),
    scenario("hostile land army blocks access",inland,[],"FOE",[{...army(port),o:"FOE"}]),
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

writeFileSync(new URL("./coastal-supply-fixture.json", import.meta.url), format(fixtures) + "\n");
