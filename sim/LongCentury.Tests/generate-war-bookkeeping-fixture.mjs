import {writeFileSync} from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const {fixture}=loadTestEngine(`
  const country=(tag,tr,alive=1)=>({tag,n:tag,tr,alive,war:[],truce:{},pres:10,stat:{inc:100}});
  const c={AAA:country("AAA",18),BBB:country("BBB",50),CCC:country("CCC",0),DDD:country("DDD",100,0)};
  const war={id:"w119",att:["AAA"],def:[],goal:{k:"humble",tag:"BBB"},ws:90,start:0};
  c.AAA.war.push(war.id);
  c.BBB.overlord="AAA";
  c.BBB.subjectAgreement={ruler:"AAA",until:12,share:.2};
  c.BBB.owes=[{to:"CCC",until:10,share:.8},{to:"CCC",until:10,share:.3},
    {to:"AAA",until:3,share:1},{to:"DDD",until:10,share:1}];
  G={t:3,player:"AAA",c,wars:[war],armies:[],prov:{P:{id:"P",o:"BBB",ctl:"AAA",n:"Test",pop:100,pops:[]}},msgs:[],log:[]};
  G.plist=Object.values(G.prov);
  const snapshot=()=>JSON.parse(JSON.stringify(G,(k,v)=>k==="plist"?undefined:v));
  const before=snapshot();
  const ids=[nextWarId(),nextWarId()];
  joinWar(war,"BBB",2);
  joinWar(war,"BBB",1);
  joinWar(war,"DDD",2);
  joinWar(war,"missing",1);
  owesMonth();
  const after=snapshot();
  endWar(war,"att");
  const afterPeace=snapshot();
  G=JSON.parse(JSON.stringify(after));
  G.plist=Object.values(G.prov);
  const live=G.wars[0], keys=["reps","hum"];
  const menu=dealMenu(live,1), verdict=dealVerdict(live,1,keys), offer=peaceOffer(live,"deal",keys);
  const afterDeal=snapshot();
  G=JSON.parse(JSON.stringify(after));
  G.plist=Object.values(G.prov);
  G.t=24;
  G.c.AAA.we=75;
  G.c.BBB.we=80;
  G.wars[0].ws=0;
  G.wars[0].stalemate=4;
  const monthStart=snapshot(), months=[];
  for(const month of [24,24,25]){
    G.t=month;
    peaceMonth();
    months.push(snapshot());
  }
  globalThis.fixture={before,ids,after,afterPeace,menu,verdict,offer,afterDeal,monthStart,months};
`);
const {monthStart,months,...bookkeeping}=fixture;
writeFileSync(new URL("./war-bookkeeping-fixture.json",import.meta.url),JSON.stringify(bookkeeping,null,2)+"\n");
writeFileSync(new URL("./peace-month-fixture.json",import.meta.url),JSON.stringify({monthStart,months},null,2)+"\n");
