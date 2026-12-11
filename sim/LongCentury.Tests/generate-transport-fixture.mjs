import { writeFileSync } from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const { fixtures } = loadTestEngine(`
  buildAdj();
  fillLanes();
  const start = "LON";
  const destination = SEAADJ[start].find(([id])=>!ADJ[start].includes(id))[0];
  const kind = Object.keys(UNITS).find(k=>UNITS[k].cap);
  const gun = Object.keys(UNITS).find(k=>!UNITS[k].land&&UNITS[k].a>0);
  const country = () => ({tech:{},ally:[],war:[1]});
  const place = (id,o) => ({id,n:id,t:"p",sea:1,o,ctl:o,rail:0,fort:0});
  const land = (id, loc = start) => ({id,o:"HOME",loc,path:[],dig:2,hold:1,siege:0,u:[{k:"inf",str:1,org:1}]});
  const fleet = (id, path=[], strength=1, type=kind) => ({
    id,o:"HOME",naval:1,loc:start,path,hold:0,eta:50,u:[{k:type,str:strength,org:1}]
  });
  function scenario(name,armies,owner,target=destination) {
    const active={[start]:place(start,"HOME"),[destination]:place(destination,owner)};
    const provinces=Object.fromEntries(Object.keys(ADJ).map(id=>[id,active[id]||{t:"p",rail:0,fort:0,waste:true}]));
    G={t:17,player:"HOME",seed:7,armies,prov:provinces,c:{HOME:country(),FOE:country()},wars:[{id:1,att:["HOME"],def:["FOE"]}],msgs:[]};
    const snapshot = () => JSON.parse(JSON.stringify({...G,prov:active}));
    const before=snapshot(), army=armies[0], check=seaCheck(army,target), capacity=transports("HOME");
    const ok=orderMove(army,target), ordered=snapshot(), months=[];
    if(ok) for(let i=0;i<20&&army.path.length;i++) {moveTick();months.push(snapshot());}
    if(ok&&army.loc!==target) throw new Error("Fixture did not arrive: "+name);
    return {name,target,before,check,capacity,ok,ordered,months};
  }
  globalThis.fixtures=[
    scenario("hostile landing", [land(1),fleet(2)], "FOE"),
    scenario("friendly landing", [land(1),fleet(2)], "HOME"),
    scenario("fleet sail", [fleet(1,[],1,gun)], "FOE"),
    scenario("reserved capacity", [land(1),fleet(2),{...land(3),tr:{p:start,n:UNITS[kind].cap}}],"FOE"),
    scenario("moving transport", [land(1),fleet(2,[destination])],"FOE"),
    scenario("damaged transport", [land(1),fleet(2,[],.01)],"FOE"),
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

for (const fixture of fixtures) {
  const file = fixture.name.replaceAll(" ", "-");
  writeFileSync(new URL(`./transport-${file}.json`, import.meta.url), format(fixture) + "\n");
}
