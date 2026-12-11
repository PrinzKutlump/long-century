import {writeFileSync} from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const {fixture}=loadTestEngine(`
  const nation=(tag)=>({tag,n:tag,alive:1,civ:1,war:[],truce:{},rel:{},ally:[],guar:[],infamy:0,pres:15});
  const c={AAA:nation("AAA"),BBB:nation("BBB"),CCC:nation("CCC"),DDD:nation("DDD"),EEE:nation("EEE")};
  c.AAA.rel.BBB=5;
  c.BBB.ally.push("CCC");
  c.EEE.guar.push("BBB");
  c.AAA.infamy=28;
  G={t:3,seed:7,player:"DDD",c,wars:[],armies:[],prov:{},msgs:[],log:[],gp:["AAA","BBB","DDD"]};
  G.plist=[];
  const snapshot=()=>JSON.parse(JSON.stringify(G,(k,v)=>k==="plist"?undefined:v));
  const before=snapshot();
  coalMonth();
  const afterCoalition=snapshot();
  const invalid=declareWar("AAA","BBB",{k:"conquer"});
  const afterInvalid=snapshot();
  const war=declareWar("AAA","BBB",{k:"humble",cong:1});
  if(!war||!G.card)throw new Error("Expected a coalition prompt");
  const afterDeclaration=snapshot();
  c.BBB.alive=0;
  c.CCC.alive=0;
  c.EEE.alive=0;
  purgeWars();
  const afterPurge=snapshot();
  globalThis.fixture={before,afterCoalition,invalid,afterInvalid,war,afterDeclaration,afterPurge};
`);
function format(value,depth=0){
  const indent="  ".repeat(depth), compact=JSON.stringify(value);
  if(compact.length+indent.length<155||value===null||typeof value!=="object")return compact;
  const array=Array.isArray(value);
  const rows=Object.entries(value).map(([key,item])=>indent+"  "+(array?"":JSON.stringify(key)+": ")+format(item,depth+1));
  return (array?"[":"{")+"\n"+rows.join(",\n")+"\n"+indent+(array?"]":"}");
}
writeFileSync(new URL("./war-declaration-fixture.json",import.meta.url),format(fixture)+"\n");
