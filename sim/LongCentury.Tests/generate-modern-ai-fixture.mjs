// GD17d-2 (#1226, B242): answer key for the AI reform scoring (src/modern.js modEval, modPlan, modRevolt24, modRevoltIf,
// modAttackP, modPower; rpOf is src/society.js). Read-only: runs the frozen JS engine on hand-built states and writes
// modern-ai-fixture.json. Usage (from the repo root): node sim/LongCentury.Tests/generate-modern-ai-fixture.mjs
import { writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import loadTestEngine from "../../load_test_engine.js";

const out = join(dirname(fileURLToPath(import.meta.url)), "modern-ai-fixture.json");
const { fixtures } = loadTestEngine(`
  const prov=(id,o,x,y,pops,extra={})=>({id,o,ctl:o,x,y,pop:1000,pops,factories:[],uni:0,bx:{},...extra});
  const nation=(tag,n,extra={})=>({tag,n,alive:1,ally:[],tech:{},acc:["CHI1"],cul:"CHI1",stat:{N:{CLE:0},pop:0,lit:0,inc:0},reforms:{press:1},modRef:[],...extra});
  function scenario(name,milPop){
    const pops=[{t:"FAR",c:"CHI1",mil:milPop,n:milPop>1?300000:1000,REA:.4,LIB:.3,CON:.3,ANL:0,COM:0,FAS:0,SOC:0,id:{REA:.4}}];
    G={t:420,seed:7,gp:["GBR","RUS"],msgs:[],wars:[],armies:[],fleets:[],
      c:{CHI:nation("CHI","China",{cap:"PEK",modern:5,civ:0,ai:1,rp:300,stat:{N:{CLE:900},pop:50000,lit:.1,inc:40}}),
         GBR:nation("GBR","Britain",{cap:"LON",civ:1,modern:100,stat:{N:{CLE:0},pop:30000,lit:.5,inc:900}}),
         RUS:nation("RUS","Russia",{cap:"MOS",civ:1,modern:100,stat:{N:{CLE:0},pop:40000,lit:.3,inc:300}})},
      prov:{PEK:prov("PEK","CHI",800,300,pops,{pop:milPop>1?300000:1000}),LON:prov("LON","GBR",100,100,[]),MOS:prov("MOS","RUS",900,80,[])}};
    G.plist=Object.values(G.prov);
    const snapshot=()=>JSON.parse(JSON.stringify(G,(k,v)=>k==="plist"?undefined:v));
    const before=snapshot();
    const plan=modPlan(G.c.CHI).map(x=>({id:x.id,dRes:x.dRes,dTax:x.dTax,dDef:x.dDef,p0:x.p0,p1:x.p1,score:x.score}));
    return {name,before,plan,rpOf:rpOf(G.c.CHI),attack:modAttackP(G.c.CHI,G.c.CHI.modern),power:modPower(G.c.CHI)};
  }
  globalThis.fixtures=[scenario("no militant movement",1),scenario("militant movement",7)];
`);
writeFileSync(out, JSON.stringify(fixtures, null, 1) + "\n");
console.log("wrote", out, fixtures.length, "scenarios");
