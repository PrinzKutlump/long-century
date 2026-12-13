import {writeFileSync} from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const {fixture} = loadTestEngine(`
  const country=tag=>({tag,n:tag,tr:100,alive:1,war:["w1"],truce:{},pres:10,stat:{inc:100},
    rel:{},ally:[],sphere:null,overlord:null,reforms:{},we:0});
  const base=(t,ws)=>{
    const c={AAA:country("AAA"),BBB:country("BBB")};
    c.AAA.war=["w1"];c.BBB.war=["w1"];
    const war={id:"w1",att:["AAA"],def:["BBB"],goal:{k:"humble",tag:"BBB"},ws,start:0};
    G={t,player:"AAA",c,wars:[war],armies:[],prov:{},msgs:[],log:[]};
    G.plist=[];
    return war;
  };
  const snapshot=()=>JSON.parse(JSON.stringify(G,(k,v)=>k==="plist"?undefined:v));
  const run=(t,ws)=>{base(t,ws);const before=snapshot();
    const answer=peaceOffer(G.wars[0],"white");return {before,answer,after:snapshot()};};
  globalThis.fixture={success:run(30,0),refuse:run(20,-30)};
`);

writeFileSync(new URL("./peace-offer-command-fixture.json", import.meta.url), JSON.stringify(fixture, null, 2) + "\n");
