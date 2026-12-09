import { writeFileSync } from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const { fixture } = loadTestEngine(`
  buildAdj();
  const target = Object.keys(ADJ).find(id => ADJ[id].length >= 2), [home, fallback] = ADJ[target];
  const province = (id,o) => ({id,n:id,o,ctl:o,t:"p",rail:0,fort:0,un:3,pop:100,pops:[{t:"SOL",n:15}]});
  const active = {[home]:province(home,"ATK"),[target]:province(target,"DEF"),[fallback]:province(fallback,"DEF")};
  const provinces = Object.fromEntries(Object.keys(ADJ).map(id => [id,active[id]||{id,t:"p",rail:0,fort:0,waste:true}]));
  const country = n => ({n,civ:1,ally:[],war:[1],tech:{},we:0,stat:{pop:100}});
  const army = (o,loc,units) => ({o,loc,path:[],hold:0,dig:0,siege:0,u:units});
  const attacker = army("ATK",home,Array.from({length:5},()=>({k:"inf",str:1,org:1})));
  const defender = army("DEF",target,[{k:"inf",str:.1,org:0}]);
  G = {prov:provinces,t:17,seed:7,player:"ATK",c:{ATK:country("Attackers"),DEF:country("Defenders")},
    armies:[attacker,defender],wars:[{id:1,att:["ATK"],def:["DEF"],ws:0}],msgs:[],battles:[]};
  G.plist = Object.values(provinces);
  const snapshot = () => JSON.parse(JSON.stringify({...G,prov:active}, (key,value)=>key==="plist"?undefined:value));
  const initial = snapshot();
  if (!orderMove(attacker,target)) throw new Error("Expected an eligible land order");
  const ordered = snapshot();
  const months = [];
  for(let month=0;month<8;month++){
    if(month)G.t++;
    for(const a of G.armies) {a._fought=0; a._lost=0; a.bt=0;}
    moveTick();
    battleTick();
    siegeTick();
    const landAt = {};
    for(const a of G.armies) if(a.u.length&&!a.reb) (landAt[a.loc]=landAt[a.loc]||[]).push(a.o);
    _SL={landAt,navAt:{},navP:{},c:{}};
    months.push({state:snapshot(),hops:G.armies.map(a=>{const s=supplyLine(a);return s.ok?s.hops:null;})});
    if(active[target].ctl==="ATK") break;
  }
  if(active[target].ctl!=="ATK"||defender.loc!==fallback||G.battles.length!==1)
    throw new Error(JSON.stringify({fallback, armies:G.armies, battles:G.battles, ctl:active[target].ctl}));
  globalThis.fixture = {target,initial,ordered,months};
`);
function format(value, depth = 0) {
  const indent = "  ".repeat(depth);
  const compact = JSON.stringify(value);
  if (compact.length + indent.length < 110 || value === null || typeof value !== "object") return compact;
  const isArray = Array.isArray(value);
  const rows = Object.entries(value).map(([key, child]) =>
    indent + "  " + (isArray ? "" : JSON.stringify(key) + ": ") + format(child, depth + 1));
  return (isArray ? "[" : "{") + "\n" + rows.join(",\n") + "\n" + indent + (isArray ? "]" : "}");
}

writeFileSync(new URL("./land-operations-fixture.json", import.meta.url), format(fixture) + "\n");
