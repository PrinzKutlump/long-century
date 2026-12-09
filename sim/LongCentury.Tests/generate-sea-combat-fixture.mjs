import { writeFileSync } from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const { fixtures } = loadTestEngine(`
  buildAdj();
  fillLanes();
  const origin="LON", [target]=SEAADJ[origin][0];
  const ship=Object.keys(UNITS).find(k=>!UNITS[k].land&&UNITS[k].a>0);
  const transport=Object.keys(UNITS).find(k=>UNITS[k].cap);
  const unit=(k=ship,str=1,org=1)=>({k,str,org});
  const fleet=(o,loc,u,extra={})=>({o,loc,u,naval:1,path:[],hold:0,eta:2,...extra});
  const place=(id,o,port)=>({id,n:id,o,ctl:o,port,sea:1,pop:100,t:"p",pops:[{t:"SOL",n:100}]});
  const country=n=>({n,ally:[],war:[1],tech:{},we:0,stat:{pop:100}});
  function scenario(name,step,armies,exit=true,seed=7){
    const active={[origin]:place(origin,"HOM",1),[target]:place(target,"FOE",3)};
    if(!exit)active[target].waste=true;
    G={t:17,seed,player:"HOM",armies,prov:Object.fromEntries(Object.keys(ADJ).map(id=>[id,active[id]||{waste:true}])),
      c:{HOM:country("Home"),FOE:country("Enemy")},wars:[{id:1,att:["HOM"],def:["FOE"],ws:0}],msgs:[]};
    G.plist=Object.values(G.prov);
    const snapshot=()=>JSON.parse(JSON.stringify({...G,prov:active},(key,value)=>key==="plist"?undefined:value));
    const before=snapshot();
    (step==="battleTick"?battleTick:moveTick)();
    if(!G.battles?.length)throw new Error("Expected a naval battle: "+name);
    return {name,step,before,after:snapshot()};
  }
  globalThis.fixtures=[
    scenario("retreat to port","battleTick",[fleet("HOM",origin,[unit(),unit(transport)]),fleet("FOE",origin,[unit(ship,.7,.3)])]),
    scenario("blocked retreat","battleTick",[fleet("HOM",origin,[unit()]),fleet("FOE",origin,[unit(ship,.7,.3)])],false),
    scenario("stationary patrol","moveTick",[fleet("HOM",origin,[unit(ship,.3,.2)],{path:[target]}),fleet("FOE",target,[unit()],{ms:"patrol"})]),
    scenario("opposite lane","moveTick",[fleet("HOM",origin,[unit()],{path:[target]}),fleet("FOE",target,[unit()],{path:[origin]})]),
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

writeFileSync(new URL("./sea-combat-fixture.json", import.meta.url), format(fixtures) + "\n");
