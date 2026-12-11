import {writeFileSync} from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const {fixture}=loadTestEngine(`
  buildAdj();
  const country=(tag)=>({tag,n:tag,alive:1,civ:1,tech:{},war:[],truce:{},rel:{},
    ally:[],guar:[],infamy:0,pres:20,tr:500,stat:{inc:100}});
  const c={AAA:country("AAA"),BBB:country("BBB"),CCC:country("CCC")};
  c.AAA.infamy=28;
  c.AAA.rel.BBB=45;
  c.AAA.fab=[{t:"BBB",prov:"MID",left:6}];
  c.BBB.rel.AAA=20;
  c.BBB.owes=[{to:"CCC",until:14,share:.25}];
  c.CCC.overlord="BBB";
  c.CCC.subjectAgreement={ruler:"BBB",until:14,share:.02};
  c.CCC.inf={BBB:20};
  G={t:12,seed:7,player:"AAA",c,wars:[],armies:[],msgs:[],log:[],
    prov:{MID:{id:"MID",o:"BBB",ctl:"BBB",pop:100,factories:[]},
      LON:{id:"LON",n:"London",o:null,pop:100,factories:[],pops:[{cash:5}],colz:{tag:"CCC",left:1}}}};
  G.plist=Object.values(G.prov);
  const snapshot=()=>JSON.parse(JSON.stringify(G,(key,value)=>key==="plist"?undefined:value));
  const before=snapshot(), months=[];
  for(const t of [12,13,14]){G.t=t;diploMonth();months.push(snapshot());}
  globalThis.fixture={before,months};
`);
function format(value,depth=0){
  const indent="  ".repeat(depth), compact=JSON.stringify(value);
  if(compact.length+indent.length<180||value===null||typeof value!=="object")return compact;
  const array=Array.isArray(value);
  const rows=Object.entries(value).map(([key,item])=>indent+"  "+(array?"":JSON.stringify(key)+": ")+format(item,depth+1));
  return (array?"[":"{")+"\n"+rows.join(",\n")+"\n"+indent+(array?"]":"}");
}
writeFileSync(new URL("./diplomacy-month-fixture.json",import.meta.url),format(fixture)+"\n");
