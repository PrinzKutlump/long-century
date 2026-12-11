import { writeFileSync } from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const { fixture } = loadTestEngine(`
  buildAdj();
  UID=1;
  const home="MID", target="LON", fallback=ADJ[home].find(id=>id!==target);
  const region=REG_OF[home];
  const place=(id,owner,ctl,sea=0)=>({id,n:id,o:owner,ctl,t:"p",rail:0,fort:0,sea,pop:100,
    x:0,y:0,pops:[{t:"SOL",n:15}],un:3});
  const active={
    [home]:place(home,"HOM","HOM"),
    [target]:place(target,"FOE","FOE",1),
    [fallback]:place(fallback,"HOM","REB")
  };
  const country=(tag,cap)=>({tag,cap,n:tag,war:[1],ally:[],civ:1,tech:{},alive:1,
    stat:{pop:100,N:{}},fill:{arms:.4,ammo:.6,canned:.7,timber:.5},sp:{mil:.6},we:1});
  const leader=(n,atk,age=40)=>({n,atk,def:0,age});
  const countries={HOM:country("HOM",home),FOE:country("FOE",target)};
  countries.HOM.leaders=[leader("Assigned",3,60)];
  countries.HOM.recq=[{k:"inf",pid:home,left:{}}];
  const army=mkArmy("HOM",home,{inf:5},false);
  army.u[0].str=.5;
  army.u[0].org=.5;
  army.gen=leader("Replaced",0);
  const reserves=mkArmy("HOM",home,{cav:1},false);
  reserves.th="res";
  reserves.xf="res";
  const enemy=mkArmy("FOE",target,{inf:1},false);
  enemy.u[0].org=0;
  enemy.u[0].str=.1;
  const fleet=mkArmy("HOM",target,{frig:1},true);
  G={t:30,seed:7,player:"HOM",c:countries,armies:[army,reserves,enemy,fleet],
    wars:[{id:1,att:["HOM"],def:["FOE"],ws:0,goal:{prov:target}}],msgs:[],battles:[],
    prov:Object.fromEntries(Object.keys(ADJ).map(id=>[id,active[id]||{id,waste:1,t:"p",rail:0,fort:0,pop:0,x:0,y:0}])),
    th:{HOM:{[region]:{st:"attack",ob:target,it:1,pr:2,t0:30,gen:"g1"}}},
    thr:{HOM:{expired:{t:5},fresh:{t:6}}}};
  G.plist=Object.values(G.prov);
  const snapshot=()=>JSON.parse(JSON.stringify({...G,prov:active,nextArmyId:UID},(k,v)=>k==="plist"?undefined:v));
  const before=snapshot(), checkpoints=[];
  for(const [step,run] of [["thSync",thSync],["thMonth",thMonth],["armyMonth",armyMonth],["armyMonth",armyMonth]]) {
    if(checkpoints.length===3) G.t++;
    run();
    checkpoints.push({step,state:snapshot()});
  }
  if (!G.battles.length || active[fallback].ctl!=="HOM" || countries.HOM.recq.length || G.thr.HOM.expired)
    throw new Error("Military fixture did not reach its intended transitions: "+JSON.stringify(checkpoints.map(c=>({
      step:c.step,armies:c.state.armies,battles:c.state.battles,thr:c.state.thr
    }))));
  const phase=JSON.parse(JSON.stringify(before));
  phase.c.HOM.rel={FOE:-40};
  phase.c.FOE.rel={HOM:-40};
  G=JSON.parse(JSON.stringify(phase));
  UID=G.nextArmyId;
  delete G.nextArmyId;
  const phaseProvinces=G.prov;
  G.prov=Object.fromEntries(Object.keys(ADJ).map(id=>[id,phaseProvinces[id]||{id,waste:1,t:"p",rail:0,fort:0,pop:0,x:0,y:0}]));
  G.plist=Object.values(G.prov);
  for(const tag in G.c){
    const c=G.c[tag];
    if(!c.alive)continue;
    let r=0;
    for(const t in c.rel)if(c.rel[t]<-30&&G.c[t].alive)
      r=Math.max(r,sum(G.armies.filter(a=>a.o===t&&!a.naval&&!a.reb),strength));
    c.rivalStr=r;
  }
  thMonth();
  armyMonth();
  const phaseAfter=JSON.parse(JSON.stringify({...G,prov:phaseProvinces,nextArmyId:UID},(k,v)=>k==="plist"?undefined:v));
  globalThis.fixture={before,checkpoints,phase,phaseAfter};
`);

function format(value, depth = 0) {
  const indent = "  ".repeat(depth);
  const compact = JSON.stringify(value);
  if (compact.length + indent.length < 160 || value === null || typeof value !== "object") return compact;
  const isArray = Array.isArray(value);
  const rows = Object.entries(value).map(([key, child]) =>
    indent + "  " + (isArray ? "" : JSON.stringify(key) + ": ") + format(child, depth + 1));
  return (isArray ? "[" : "{") + "\n" + rows.join(",\n") + "\n" + indent + (isArray ? "]" : "}");
}
writeFileSync(new URL("./military-month-initial.json", import.meta.url), format(fixture.before) + "\n");
for (const [index, checkpoint] of fixture.checkpoints.entries())
  writeFileSync(new URL(`./military-month-step-${index+1}.json`, import.meta.url), format(checkpoint) + "\n");
writeFileSync(new URL("./military-phase-initial.json", import.meta.url), format(fixture.phase) + "\n");
writeFileSync(new URL("./military-phase-after.json", import.meta.url), format(fixture.phaseAfter) + "\n");
