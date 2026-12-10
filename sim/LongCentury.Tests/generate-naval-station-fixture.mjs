import { writeFileSync } from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const { fixtures } = loadTestEngine(`
  buildAdj();
  fillLanes();
  const ship=Object.keys(UNITS).find(k=>!UNITS[k].land&&UNITS[k].a>0);
  const transport=Object.keys(UNITS).find(k=>UNITS[k].cap);
  const place=(id,tag,pop,x)=>({id,n:id,o:tag,ctl:tag,t:"p",sea:1,pop,x,y:0,port:2,rail:0,fort:0});
  function scenario(name, action, options={}){
    UID=1;
    const active={LON:place("LON","HOM",90,0),COP:place("COP","FOE",120,30),PAR:place("PAR","FOE",150,40)};
    const fleet=mkArmy("HOM",options.unmapped?"HNV":"LON",{[ship]:3},true);
    if(options.region)fleet.sr=options.region;
    if(options.mixed)fleet.u.push({k:transport,str:1,org:1});
    const home={tag:"HOM",cap:"LON",war:[1],ally:[],tech:{},ai:options.ai??0};
    if(options.unmapped){active.HNV=place("HNV","HOM",100,20);home.cap="HNV";home.war=[];}
    G={t:20,seed:7,player:"HOM",c:{HOM:home,FOE:{tag:"FOE",cap:"COP",war:[1],ally:[],tech:{}}},
      armies:[fleet],wars:[{id:1,att:["HOM"],def:["FOE"]}],msgs:[],
      prov:Object.fromEntries(Object.keys(ADJ).map(id=>[id,active[id]||{id,waste:1,t:"p",rail:0,fort:0}]))};
    G.plist=Object.values(G.prov);
    if(options.mission)G.ns={HOM:{balt:{m:options.mission,tg:"FOE"}}};
    const snapshot=()=>JSON.parse(JSON.stringify({...G,prov:active,nextArmyId:UID},(k,v)=>k==="plist"?undefined:v));
    const before=snapshot();
    const result=action==="dry"?nsTransfer("HOM","nort","balt",1,true):
      action==="transfer"?nsTransfer("HOM","nort","balt",1,false):(navRun(home),null);
    return {name,action,before,result,after:snapshot()};
  }
  globalThis.fixtures=[
    scenario("preview fleet transfer","dry"),
    scenario("split fleet transfer","transfer"),
    scenario("blockade mission","run",{region:"balt",mission:"blockade"}),
    scenario("AI assignment and transport separation","run",{ai:1,mixed:true}),
    scenario("AI at an unmapped naval base","run",{ai:1,unmapped:true}),
  ];
`);
function format(value, depth = 0) {
  const indent = "  ".repeat(depth);
  const compact = JSON.stringify(value);
  if (compact.length + indent.length < 150 || value === null || typeof value !== "object") return compact;
  const isArray = Array.isArray(value);
  const rows = Object.entries(value).map(([key, child]) =>
    indent + "  " + (isArray ? "" : JSON.stringify(key) + ": ") + format(child, depth + 1));
  return (isArray ? "[" : "{") + "\n" + rows.join(",\n") + "\n" + indent + (isArray ? "]" : "}");
}

writeFileSync(new URL("./naval-station-fixture.json", import.meta.url), format(fixtures) + "\n");
