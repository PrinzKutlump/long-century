import { writeFileSync } from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const { fixtures } = loadTestEngine(`
  buildAdj();
  const start="MID", target="LON", region=REG_OF[start];
  const place=(id,x)=>({id,n:id,o:"HOM",ctl:"HOM",t:"p",rail:0,fort:0,pop:100,x,y:0});
  function scenario(name,dry,recruit=false){
    const active={[start]:place(start,0),[target]:place(target,10)};
    const army=mkArmy("HOM",start,{inf:2,cav:1},false);
    army.th=region;
    const country={tag:"HOM",cap:target,war:[],ally:[],tech:{},rdest:"res"};
    if(recruit) country.recq=[{k:"inf",pid:start,left:{}}];
    G={t:12,seed:7,player:"HOM",c:{HOM:country},armies:[army],msgs:[],wars:[],
      prov:Object.fromEntries(Object.keys(ADJ).map(id=>[id,active[id]||{id,waste:1,t:"p",rail:0,fort:0}]))};
    G.plist=Object.values(G.prov);
    const snapshot=()=>JSON.parse(JSON.stringify({...G,prov:active,nextArmyId:UID},(k,v)=>k==="plist"?undefined:v));
    const before=snapshot();
    const objectives=thObjs("HOM",region,"fall");
    const result=recruit?(recruitTick(country),null):thTransfer("HOM",region,"res",{inf:1},dry,target);
    return {name,region,target,dry,recruit,before,objectives,result,after:snapshot()};
  }
  globalThis.fixtures=[scenario("preview",true),scenario("split and march",false),scenario("route recruitment",false,true)];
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

writeFileSync(new URL("./theatre-transfer-fixture.json", import.meta.url), format(fixtures) + "\n");
