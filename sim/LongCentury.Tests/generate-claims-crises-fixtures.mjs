import {writeFileSync} from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const {fixtures}=loadTestEngine(`
  buildAdj();
  fillLanes();
  const country=(tag)=>({tag,n:tag,alive:1,civ:1,cul:"test",tech:{},war:[],truce:{},
    rel:{},ally:[],guar:[],infamy:0,pres:20,tr:5000,stat:{inc:100}});
  const p=(id,o,f,core)=>({id,n:id,o,ctl:o,f,core,pop:100,t:"p",c:"foreign",pops:[{n:100,c:"foreign",cash:3}]});
  const snap=()=>JSON.parse(JSON.stringify(G,(key,value)=>key==="plist"?undefined:value));
  const own=country("GBR"), rival=country("FOE");
  const provinces={LON:p("LON","GBR","",["GBR"]),MID:p("MID",null,"U",[]),SCO:p("SCO","FOE","",["GBR"])};
  G={t:3,seed:7,player:"GBR",c:{GBR:own,FOE:rival},wars:[],armies:[],prov:provinces,msgs:[],log:[],gp:[]};
  G.plist=Object.values(provinces);
  const claimsBefore=snap(), initialClaims=cbsOf(own), request=fabricate(own,"FOE","SCO");
  const afterClaim=snap(), order=colonize(own,provinces.MID);
  const afterOrder=snap();
  for(let i=0;i<18;i++)colonizeMonth();
  const afterColony=snap();
  const claims={before:claimsBefore,initialClaims,request,afterClaim,order,afterOrder,afterColony};

  const diplomatic=()=> {
    const c={AAA:country("AAA"),BBB:country("BBB")};
    c.AAA.rel.BBB=5;
    c.BBB.rel.AAA=5;
    G={t:10,seed:7,player:"AAA",c,wars:[],armies:[],prov:{},msgs:[],log:[],gp:["AAA","BBB"]};
    G.plist=[];
  };
  diplomatic();
  const congressBefore=snap();
  const declaration=declareWar("AAA","BBB",{k:"humble"});
  if(declaration||!G.card)throw new Error("A congress should interrupt the declaration");
  const afterOpen=snap();
  crisisResolve(G.card.ctx,"down",2);
  const afterDown=snap();
  diplomatic();
  declareWar("AAA","BBB",{k:"humble"});
  const card=G.card;
  G.card=null;
  crisisResolve(card.ctx,"fight",1);
  const afterFight=snap();
  globalThis.fixtures={claims,congress:{before:congressBefore,afterOpen,afterDown,afterFight}};
`);
function format(value,depth=0){
  const indent="  ".repeat(depth), compact=JSON.stringify(value);
  if(compact.length+indent.length<160||value===null||typeof value!=="object")return compact;
  const array=Array.isArray(value);
  const rows=Object.entries(value).map(([key,item])=>indent+"  "+(array?"":JSON.stringify(key)+": ")+format(item,depth+1));
  return (array?"[":"{")+"\n"+rows.join(",\n")+"\n"+indent+(array?"]":"}");
}
for(const [name,fixture] of Object.entries(fixtures))
  writeFileSync(new URL(`./diplomacy-${name}-fixture.json`,import.meta.url),format(fixture)+"\n");
