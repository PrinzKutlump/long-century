import { writeFileSync } from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const { fixtures } = loadTestEngine(`
  buildAdj();
  fillLanes();
  const ship=Object.keys(UNITS).find(k=>!UNITS[k].land&&UNITS[k].a>0);
  const transport=Object.keys(UNITS).find(k=>UNITS[k].cap);
  const fleet=(o,loc,str=1,k=ship,extra={})=>({o,loc,naval:1,path:[],u:[{k,str,org:1}],...extra});
  const port=(id,pop,extra={})=>({id,o:"DEF",ctl:"DEF",sea:1,pop,...extra});
  const country=(n,war,extra={})=>({n,war,alive:1,ally:[],tech:{},...extra});
  function scenario(name,player,armies,ports,prior,arrival=false){
    G={t:17,seed:7,player,armies,prov:Object.fromEntries(ports.map(p=>[p.id,p])),
      c:{DEF:country("Defenders",[1,2]),ATK:country("Attackers",[1]),FOE:country("Enemy",[2]),DEAD:country("Dead",[],{alive:0})},
      wars:[{id:1,att:["ATK"],def:["DEF"],ws:0},{id:2,att:["FOE"],def:["DEF"],ws:0}],msgs:[]};
    if(prior!=null)G.c.DEF.blk={share:prior,by:"ATK"};
    G.plist=Object.values(G.prov);
    const snapshot=()=>JSON.parse(JSON.stringify(G,(key,value)=>key==="plist"?undefined:value));
    const before=snapshot();
    if(arrival){moveTick();battleTick();}
    blockadeMonth();
    return {name,before,after:snapshot(),arrival};
  }
  globalThis.fixtures=[
    scenario("strongest fleet and occupied port", "DEF",
      [fleet("ATK","LON",.5),fleet("FOE","LON"),fleet("ATK","MID")],
      [port("LON",70),port("MID",30,{ctl:"ATK"}),port("SCO",90,{waste:1})]),
    scenario("friendly protection and moving fleet", "DEF",
      [fleet("ATK","LON"),fleet("DEF","LON"),fleet("FOE","MID",1,ship,{path:["LON"]})],[port("LON",70),port("MID",30)],.7),
    scenario("transport and rebels excluded", "DEF",
      [fleet("ATK","LON",1,transport),fleet("FOE","LON",1,ship,{reb:{vs:"DEF"}})],[port("LON",100)]),
    scenario("player blocks enemy", "ATK", [fleet("ATK","LON")],[port("LON",100)]),
    scenario("zero strength blockade", "DEF", [fleet("ATK","LON",0)],[port("LON",100)]),
    scenario("arriving fleet starts blockade", "ATK",
      [fleet("ATK",SEAADJ.LON[0][0],1,ship,{path:["LON"],eta:1})],
      [port("LON",100)],null,true),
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

writeFileSync(new URL("./blockade-fixture.json", import.meta.url), format(fixtures) + "\n");
