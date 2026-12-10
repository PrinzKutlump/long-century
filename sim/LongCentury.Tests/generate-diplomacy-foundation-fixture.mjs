import { writeFileSync } from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const { fixture } = loadTestEngine(`
  const country=(tag,pres,civ,alive=1)=>({tag,n:tag,pres,civ,alive,tech:{},tr:1400,ally:[],war:[],rel:{}});
  const c={AAA:country("AAA",10.5,1),BBB:country("BBB",10.5,1),CCC:country("CCC",99,0),DDD:country("DDD",350,1,0)};
  for(let i=0;i<15;i++)c["A"+i]=country("A"+i,-i,1);
  c.AAA.rel={BBB:48.5,CCC:-40};
  c.BBB.rel={AAA:48,CCC:-41};
  c.AAA.war=[1];
  c.CCC.war=[1];
  G={t:3,c,armies:[{o:"AAA",u:[{k:"inf",str:.8,org:.9}]}],msgs:[],
    prov:{A:{o:"AAA",factories:[{lv:2,g:"steel"},{lv:1,g:"steel",_out:0}]}}};
  G.plist=Object.values(G.prov);
  const snapshot=()=>JSON.parse(JSON.stringify(G,(key,value)=>key==="plist"?undefined:value));
  const before=snapshot(), checkpoints=[];
  const step=(name, invoke)=>{const result=invoke();checkpoints.push({name,result:result??null,state:snapshot()});};
  step("rankPowers",rankPowers);
  step("at-war",()=>improveAsk(c.AAA,"CCC"));
  step("alliance-refused",()=>allyAsk(c.AAA,"BBB"));
  step("preview",()=>improveAsk(c.AAA,"BBB"));
  step("improve",()=>improveDo(c.AAA,"BBB"));
  step("too-expensive",()=>improveDo(c.AAA,"BBB"));
  step("alliance-preview",()=>allyAsk(c.AAA,"BBB"));
  step("ally",()=>allyDo(c.AAA,"BBB"));
  step("already-allied",()=>allyDo(c.AAA,"BBB"));
  step("unally",()=>unallyDo(c.AAA,"BBB"));
  globalThis.fixture={before,checkpoints};
`);
function format(value, depth=0) {
  const indent="  ".repeat(depth), compact=JSON.stringify(value);
  if(compact.length+indent.length<195 || value===null || typeof value!=="object")return compact;
  const array=Array.isArray(value);
  const rows=Object.entries(value).map(([key,item])=>indent+"  "+(array?"":JSON.stringify(key)+": ")+format(item,depth+1));
  return (array?"[":"{")+"\n"+rows.join(",\n")+"\n"+indent+(array?"]":"}");
}
writeFileSync(new URL("./diplomacy-foundation-fixture.json",import.meta.url),format(fixture)+"\n");
