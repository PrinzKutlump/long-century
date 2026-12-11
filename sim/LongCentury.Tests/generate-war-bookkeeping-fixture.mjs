import {writeFileSync} from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const {fixture}=loadTestEngine(`
  const country=(tag,tr,alive=1)=>({tag,n:tag,tr,alive,war:[],truce:{},pres:10,stat:{inc:100}});
  const c={AAA:country("AAA",18),BBB:country("BBB",50),CCC:country("CCC",0),DDD:country("DDD",100,0)};
  const war={id:"w119",att:["AAA"],def:[],goal:{k:"humble",tag:"BBB"}};
  c.AAA.war.push(war.id);
  c.BBB.overlord="AAA";
  c.BBB.subjectAgreement={ruler:"AAA",until:12,share:.2};
  c.BBB.owes=[{to:"CCC",until:10,share:.8},{to:"CCC",until:10,share:.3},
    {to:"AAA",until:3,share:1},{to:"DDD",until:10,share:1}];
  G={t:3,c,wars:[war],armies:[],prov:{P:{id:"P",o:"BBB",ctl:"AAA"}},msgs:[],log:[]};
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
  globalThis.fixture={before,ids,after,afterPeace:snapshot()};
`);
writeFileSync(new URL("./war-bookkeeping-fixture.json",import.meta.url),JSON.stringify(fixture,null,2)+"\n");
