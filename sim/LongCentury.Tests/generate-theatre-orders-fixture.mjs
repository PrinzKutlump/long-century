import { writeFileSync } from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const { fixtures } = loadTestEngine(`
  buildAdj();
  const start="MID", target="LON", region=REG_OF[start];
  const province=(id,owner,x)=>({id,n:id,o:owner,ctl:owner,t:"p",rail:0,fort:0,sea:0,pop:100,x,y:0});
  function scenario(stance, enemyCount, includeEvaluation){
    const active={[start]:province(start,"HOM",0),[target]:province(target,"FOE",10)};
    UID=1;
    const army=mkArmy("HOM",start,{inf:5},false);
    army.th=region;
    const enemy=mkArmy("FOE",target,{inf:enemyCount},false);
    const country={tag:"HOM",cap:start,war:[1],ally:[],tech:{},ai:1};
    G={t:12,seed:7,player:"HOM",c:{HOM:country,FOE:{tag:"FOE",cap:target,war:[1],ally:[],tech:{}}},
      armies:[army,enemy],wars:[{id:1,att:["HOM"],def:["FOE"],goal:{prov:target}}],msgs:[],
      prov:Object.fromEntries(Object.keys(ADJ).map(id=>[id,active[id]||{id,waste:1,t:"p",rail:0,fort:0,pop:0,x:0,y:0}])),
      th:{HOM:{[region]:{st:stance,ob:target,it:1,pr:2,t0:12}}}};
    G.plist=Object.values(G.prov);
    const snapshot=()=>JSON.parse(JSON.stringify({...G,prov:active,nextArmyId:UID},(k,v)=>k==="plist"?undefined:v));
    const before=snapshot();
    theatreOrders("HOM",region);
    const after=snapshot();
    const evaluation=includeEvaluation?thEval(thCtx(country),region):null;
    const advice=includeEvaluation?thAdvice(thCtx(country),region):null;
    if(advice)delete advice.E;
    if(includeEvaluation)aiStances(country,thCtx(country));
    return {stance,region,before,after,evaluation,advice,afterStances:includeEvaluation?snapshot():null};
  }
  globalThis.fixtures=[scenario("attack",1,true),scenario("probe",30,false),scenario("dig",1,false)];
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

writeFileSync(new URL("./theatre-orders-fixture.json", import.meta.url), format(fixtures) + "\n");
