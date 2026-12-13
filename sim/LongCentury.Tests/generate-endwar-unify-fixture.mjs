import {writeFileSync} from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const {fixture} = loadTestEngine(`
  const country=(tag,alive=1)=>({tag,n:tag,tr:100,alive,war:[],truce:{},pres:10,stat:{inc:100},
    rel:{},ally:[],sphere:null,overlord:null,reforms:{}});
  const base=()=>{
    const c={AAA:country("AAA"),BBB:country("BBB"),HAN:country("HAN"),SAX:country("SAX"),
      BAV:country("BAV"),WUR:country("WUR")};
    const prov={H1:{id:"H1",o:"HAN",ctl:"HAN",n:"Hanover",pop:100,pops:[],core:["HAN"],build:[]}};
    const war={id:"w1",att:["AAA"],def:["BBB"],goal:{k:"humble",tag:"BBB"},ws:100,start:0};
    c.AAA.war.push("w1");c.BBB.war.push("w1");
    G={t:10,player:"AAA",c,wars:[war],armies:[],prov,msgs:[],log:[],unif:{}};
    G.plist=Object.values(G.prov);
    return war;
  };
  const snapshot=()=>JSON.parse(JSON.stringify(G,(k,v)=>k==="plist"?undefined:v));
  const run=(setup,winner)=>{const w=base();setup(w);const before=snapshot();endWar(G.wars[0],winner);
    return {before,after:snapshot()};};
  globalThis.fixture={
    unifyWin:run(w=>{w.unify="ITA";},"att"),
    germanWin:run(w=>{w.german=1;},"att"),
    defenderWin:run(w=>{w.unify="ITA";w.german=1;},"def"),
    annexUnify:run(w=>{w.goal={k:"annex",tag:"BBB"};w.unify="ITA";},"att"),
  };
`);

writeFileSync(new URL("./endwar-unify-fixture.json", import.meta.url), JSON.stringify(fixture, null, 2) + "\n");
