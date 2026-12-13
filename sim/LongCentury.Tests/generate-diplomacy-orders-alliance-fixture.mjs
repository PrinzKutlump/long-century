import {writeFileSync} from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const {fixture} = loadTestEngine(`
  const country=(tag,rel)=>({tag,n:tag,alive:1,war:[],ally:[],rel,guar:[],sphere:null,
    overlord:null,pres:50});
  const base=(allied=false)=>{
    const aaa=country("AAA",{BBB:allied?10:70}),bbb=country("BBB",{AAA:allied?10:70});
    if(allied){aaa.ally=["BBB"];bbb.ally=["AAA"];}
    G={t:10,player:"AAA",c:{AAA:aaa,BBB:bbb},wars:[],prov:{},msgs:[],log:[],gp:[]};
    G.plist=[];
  };
  const snapshot=()=>JSON.parse(JSON.stringify(G,(k,v)=>k==="plist"?undefined:v));
  const run=(fn,allied=false)=>{base(allied);const before=snapshot();
    const answer=fn(G.c.AAA,"BBB");return {before,answer,after:snapshot()};};
  globalThis.fixture={
    allyAsk:run(allyAsk),
    ally:run(allyDo),
    unally:run(unallyDo,true),
    guarAsk:run(guarAsk),
    guaranteeCan:run(guaranteeCan),
    guarantee:run(guarantee),
  };
`);

// Wrap the answer key at safe token boundaries so no line is over 300 characters.
const text = JSON.stringify(fixture);
let out = "", line = "", inString = false, escaped = false;
for (const ch of text) {
  line += ch;
  if (inString) {
    if (escaped) escaped = false;
    else if (ch === "\\") escaped = true;
    else if (ch === '"') inString = false;
    continue;
  }
  if (ch === '"') inString = true;
  if (line.length >= 240 && (ch === "," || ch === "{" || ch === "[")) {
    out += line + "\n";
    line = "";
  }
}
out += line + "\n";
writeFileSync(new URL("./diplomacy-orders-alliance-fixture.json", import.meta.url), out);
