// NB1 acceptance: schema of src/data/nation_brain.json (data only; no engine hash change).
const d=require('./src/data/nation_brain.json'); let bad=[];
const V=new Set(d.goal_vocabulary), tags=new Set(d.nations.map(n=>n.tag));
if(tags.size!==d.nations.length) bad.push('duplicate tag');
for(const n of d.nations){
  if(!/^[A-Z]{3}$/.test(n.tag)) bad.push(n.tag+' tag');
  if(!n.goals.length) bad.push(n.tag+' no goals');
  for(const g of n.goals){ if(!V.has(g.goal)) bad.push(n.tag+' goal '+g.goal); if(!(g.weight>=0&&g.weight<=10)) bad.push(n.tag+' weight'); if(g.from_year>g.to_year) bad.push(n.tag+' years'); }
  for(const r of [...n.rivals,...n.friends]) if(!tags.has(r)) bad.push(n.tag+' unknown ref '+r);
  for(const k of Object.keys(n.temper)) if(!(n.temper[k]>=0&&n.temper[k]<=1)) bad.push(n.tag+' temper '+k);
}
if(d.nations.length<22) bad.push('fewer than 22 nations');
console.log(bad.length?'FAIL '+bad.join('; '):'ok '+d.nations.length+' nations');
process.exit(bad.length?1:0);
