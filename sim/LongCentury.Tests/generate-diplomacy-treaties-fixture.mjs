import {writeFileSync} from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const {fixture}=loadTestEngine(`
  const nation=(tag)=>({tag,n:tag,alive:1,civ:1,war:[],truce:{},rel:{},ally:[],guar:[],pres:75,tr:5000,stat:{inc:100}});
  const c={AAA:nation("AAA"),BBB:nation("BBB"),CCC:nation("CCC")};
  c.AAA.rel.BBB=70;
  c.BBB.rel.AAA=10;
  c.CCC.rel.BBB=-40;
  c.AAA.infPts=10;
  c.BBB.inf={AAA:50};
  G={t:3,seed:7,player:"AAA",c,wars:[],armies:[],prov:{},msgs:[],log:[],gp:["AAA","CCC"]};
  const snap=()=>JSON.parse(JSON.stringify(G));
  const before=snap(), checkpoints=[];
  const step=(name, invoke)=>{const result=invoke();checkpoints.push({name,result:result??null,state:snap()});};
  step("guarantee preview",()=>guarAsk(c.AAA,"BBB"));
  step("guarantee",()=>guarantee(c.AAA,"BBB"));
  step("facts",()=>dipFacts(c.AAA,"BBB"));
  step("withdraw",()=>revokeGuar(c.AAA,"BBB"));
  step("improve",()=>improveDo(c.AAA,"BBB"));
  step("influence preview",()=>influenceAsk(c.AAA,"BBB"));
  step("influence",()=>influenceDo(c.AAA,"BBB"));
  step("fiscal compact",()=>{c.BBB.overlord="AAA";return proposeSubjectAgreement(c.BBB,c.AAA,"fiscal");});
  step("failed release",()=>proposeSubjectAgreement(c.BBB,c.AAA,"release"));
  step("release",()=>{G.t=27;return proposeSubjectAgreement(c.BBB,c.AAA,"release");});
  step("transit",()=>proposeCommercialTransit(c.AAA,c.BBB,"grain"));
  step("early renewal",()=>proposeCommercialTransit(c.AAA,c.BBB,"grain",true));
  step("renew",()=>{G.t=40;return proposeCommercialTransit(c.AAA,c.BBB,"grain",true);});
  globalThis.fixture={before,checkpoints};
`);
function format(value,depth=0){
  const indent="  ".repeat(depth), compact=JSON.stringify(value);
  if(compact.length+indent.length<200||value===null||typeof value!=="object")return compact;
  const array=Array.isArray(value);
  const rows=Object.entries(value).map(([key,item])=>indent+"  "+(array?"":JSON.stringify(key)+": ")+format(item,depth+1));
  return (array?"[":"{")+"\n"+rows.join(",\n")+"\n"+indent+(array?"]":"}");
}
writeFileSync(new URL("./diplomacy-treaties-fixture.json",import.meta.url),format(fixture)+"\n");
