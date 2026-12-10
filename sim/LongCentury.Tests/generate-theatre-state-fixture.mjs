import { writeFileSync } from "node:fs";
import loadTestEngine from "../../load_test_engine.js";

const { fixture } = loadTestEngine(`
  buildAdj();
  const home=Object.keys(ADJ).find(id=>ADJ[id].some(n=>REG_OF[n]!==REG_OF[id]));
  const region=REG_OF[home];
  const border=ADJ[home].find(n=>REG_OF[n]!==region);
  const second=REGION[region].p.find(id=>id!==home);
  const place=(id,ctl,rail)=>({id,o:ctl,ctl,rail,fort:0,sea:0,pop:3000});
  const active={[home]:place(home,"HOM",0),[second]:place(second,"HOM",2),[border]:place(border,"FOE",0)};
  const mk=(extra={})=>({o:"HOM",loc:home,th:region,u:[{k:"inf",mob:1},{k:"cav"},{k:"art"}],...extra});
  G={t:42,c:{HOM:{cap:home,war:[1,2]},FOE:{war:[1,2]},ALLY:{war:[1]},PEACE:{war:[]}},
    armies:[mk({xf:{to:home}}),mk({naval:1}),mk({reb:{vs:"FOE"}}),mk({th:REG_OF[border],loc:border})],
    wars:[{id:1,att:["HOM","ALLY"],def:["FOE"]},{id:2,att:["FOE"],def:["HOM"]}],
    prov:Object.fromEntries(Object.keys(ADJ).map(id=>[id,active[id]||{id,waste:1}]))};
  G.plist=Object.values(G.prov);
  const before={t:G.t,c:G.c,armies:G.armies,wars:G.wars,prov:active};
  const missing=thGet("HOM",region,false)??null;
  const created=thGet("HOM",region,true);
  const expected={missing,created,state:G.th,counts:thBrig("HOM",region),hub:thHub("HOM",region),
    regions:thList("HOM"),foes:[...thFoes("HOM")],fronts:thFronts("HOM",region),peaceFronts:thFronts("PEACE",region)};
  globalThis.fixture={before,region,expected};
`);
writeFileSync(new URL("./theatre-state-fixture.json", import.meta.url), JSON.stringify(fixture,null,2) + "\n");
