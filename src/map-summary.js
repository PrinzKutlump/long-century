"use strict";

/* VM1 wire format. Province indexes follow WORLD.provs; country index 0 is unclaimed
   and 1 is the rebel controller. Keep the snapshot separate from saved game state. */
const MAP_COLUMNS = {
 owner: Uint16Array, controller: Uint16Array, colourKey: Uint32Array,
 unrest: Float64Array, militancy: Float64Array, population: Float64Array,
 industry: Float64Array, rail: Uint16Array, fort: Uint16Array, flags: Uint8Array
};
const MAP_COLUMN_KEYS = Object.keys(MAP_COLUMNS);
const MAP_COLONY = 1, MAP_COLONIZABLE = 2, MAP_WASTE = 4;

function mapDiplomacy(player, country) {
 if (!player) return 0;
 const tag = country.tag;
 if (player.tag === tag) return 1;
 if (hostile(player.tag, tag)) return 2;
 if (player.ally.includes(tag)) return 3;
 if (country.sphere === player.tag) return 4;
 const relation = player.rel[tag] || 0;
 return relation > 40 ? 5 : relation < -40 ? 6 : 0;
}

function mapMilitarySummary(tag, visible, friendlyTags) {
 const armies = [];
 const fleets = new Map();
 for (const a of G.armies) {
  if (!a.u.length || !(a.o === tag || visible.has(a.loc) || friendlyTags.has(a.o))) continue;
  const region = a.naval ? a.sr || SEAR_OF[a.loc] : null;
  const theatre = !a.naval && !a.reb ? a.th === "res" || REGION[a.th] ? a.th : REG_OF[a.loc] : null;
  armies.push({
   id: a.id, o: a.o, loc: a.loc, count: a.u.length, naval: !!a.naval, reb: !!a.reb,
   path: a.path.slice(0, 6), theatre, region
  });
  if (a.o !== tag || !a.naval || a.reb || !a.u.some(isWarship)) continue;
  const station = SEAREG[region] ? region : "nort";
  const fleet = fleets.get(station) || { station, loc: a.loc, count: 0, largest: 0, mission: G.ns?.[tag]?.[station]?.m || "port" };
  fleet.count += a.u.length;
  if (a.u.length > fleet.largest) {
   fleet.loc = a.loc;
   fleet.largest = a.u.length;
  }
  fleets.set(station, fleet);
 }
 const battles = (G.bt || []).map(b => ({ p: b.p, active: true }));
 const active = new Set(battles.map(b => b.p));
 for (const b of G.battles || []) {
  if (b.t === G.t - 1 && !active.has(b.p) && (visible.has(b.p) || b.w === tag || b.l === tag)) {
   battles.push({ p: b.p, active: false });
  }
 }
 return { armies, battles, fleets: [...fleets.values()] };
}

function mapFrontSummary(player) {
 const fronts = [], theatres = [];
 if (!player) return { fronts, theatres };
 const tag = player.tag, context = thCtx(player);
 const territory = new Map(), groups = new Map();
 for (const p of G.plist) {
  const region = REG_OF[p.id];
  if (p.ctl !== tag || p.waste || !REGION[region]) continue;
  if (!territory.has(region)) territory.set(region, []);
  territory.get(region).push(p.id);
 }
 // Match the theatre defaults applied by thSync without updating any army.
 context.all = context.all.map(a => a.th === "res" || REGION[a.th] ? a : { ...a, th: REG_OF[a.loc] });
 for (const a of context.all) {
  if (!REGION[a.th]) continue;
  if (!groups.has(a.th)) groups.set(a.th, []);
  groups.get(a.th).push(a.loc);
 }
 const rows = [];
 for (const region of new Set([...territory.keys(), ...groups.keys()])) {
  const provinces = territory.get(region) || [], contacts = new Map();
  if (context.enemies.size) {
   for (const from of new Set([...provinces, ...(groups.get(region) || [])])) {
    for (const to of ADJ[from] || []) {
     const p = P(to), enemyRegion = REG_OF[to];
     if (p.waste || !context.enemies.has(p.ctl) || !REGION[enemyRegion]) continue;
     if (!contacts.has(enemyRegion)) contacts.set(enemyRegion, []);
     contacts.get(enemyRegion).push([from, to, p.ctl]);
    }
   }
  }
  const own = thMine(context, region), count = own.n;
  if (count || contacts.size) rows.push({ region, provinces, contacts, own, count });
 }
 rows.sort((a, b) => Number(!!b.contacts.size) - Number(!!a.contacts.size) || b.count - a.count);
 for (const { region, provinces, contacts, own, count } of rows) {
  const order = G.th?.[tag]?.[region], stance = order?.st || "hold";
  theatres.push({ region, provinces, hub: thHub(tag, region), stance, needsOrders: !!contacts.size && count > 0 && !order?.set });
  for (const [enemyRegion, pairs] of contacts) {
   const enemy = pairs[0][2], enemyStance = G.th?.[enemy]?.[enemyRegion]?.st;
   const side = mapAttacking(stance) ? "us" : mapAttacking(enemyStance) ? "them" : "quiet";
   const strength = thTheirs(context, enemyRegion).b;
   const estimate = strength * (1 + (hash01(tag + region + enemyRegion + G.t) * 2 - 1) * thFog(own));
   fronts.push({
    region, side, borders: pairs.map(([from, to]) => [from, to]), count,
    enemyCount: strength > .05 ? "~" + Math.round(estimate) : "0"
   });
  }
 }
 return { fronts, theatres };
}

function mapAttacking(stance) {
 return stance === "attack" || stance === "probe";
}

function captureMapSummary() {
 const player = G.c[G.player], tag = player?.tag || null;
 const countries = [null, { tag: "REB", colour: "#222222" }];
 const indexes = new Map([["REB", 1]]);
 for (const c of Object.values(G.c)) {
  indexes.set(c.tag, countries.length);
  countries.push({ tag: c.tag, name: c.n, colour: c.col, capital: c.cap || null, alive: !!c.alive, diplomacy: mapDiplomacy(player, c) });
 }
 const visible = new Set(), friendlyTags = new Set(countries.filter(c => c && friendly(tag, c.tag)).map(c => c.tag));
 const columns = Object.fromEntries(Object.entries(MAP_COLUMNS).map(([key, Type]) => [key, new Type(WORLD.provs.length)]));
 for (let i = 0; i < WORLD.provs.length; i++) {
  const p = G.prov[WORLD.provs[i].id];
  const owner = indexes.get(p.o) || 0;
  columns.owner[i] = owner;
  columns.controller[i] = indexes.get(p.ctl) || 0;
  columns.colourKey[i] = parseInt(countries[owner]?.colour?.slice(1) || "ece4cf", 16);
  columns.unrest[i] = p.un;
  columns.population[i] = p.pop;
  columns.industry[i] = sum(p.factories, f => f.lv);
  columns.rail[i] = p.rail;
  columns.fort[i] = p.fort;
  columns.flags[i] = (p.col === 0 ? MAP_COLONY : 0) | (p.colz ? MAP_COLONIZABLE : 0) | (p.waste ? MAP_WASTE : 0);
  let people = 0, agitation = 0;
  for (const pop of p.pops) {
   people += pop.n;
   agitation += pop.mil * pop.n;
  }
  columns.militancy[i] = people ? agitation / people : 0;
  if (friendlyTags.has(p.ctl)) {
   visible.add(p.id);
   for (const neighbour of ADJ[p.id]) visible.add(neighbour);
  }
 }
 return {
  month: G.t, player: tag, countries, columns,
  ...mapMilitarySummary(tag, visible, friendlyTags), ...mapFrontSummary(player)
 };
}

const MAP_LISTS = ["countries", "armies", "fronts", "theatres", "fleets", "battles"];

/* Full snapshots copy the transfer buffers. Later ticks send changed rows and only
   lists whose contents changed. Transfer never detaches the worker's comparison state. */
function makeMapUpdate(current, previous) {
 const { month, player, columns } = current;
 const update = { version: 1, month, player, full: !previous, columns: {} };
 const buffers = [];
 let indices;
 if (previous) {
  const changed = [];
  for (let i = 0; i < columns.owner.length; i++) {
   if (MAP_COLUMN_KEYS.some(key => columns[key][i] !== previous.columns[key][i])) changed.push(i);
  }
  indices = Uint16Array.from(changed);
  update.indices = indices;
  buffers.push(indices.buffer);
 }
 for (const key of MAP_COLUMN_KEYS) {
  const values = columns[key];
  const entries = indices ? indices.length : values.length;
  if (!entries) continue;
  const payload = indices ? values.constructor.from(indices, index => values[index]) : values.slice();
  update.columns[key] = payload;
  buffers.push(payload.buffer);
 }
 for (const key of MAP_LISTS) {
  if (!previous || JSON.stringify(current[key]) !== JSON.stringify(previous[key])) update[key] = current[key];
 }
 return { update, buffers };
}

function applyMapUpdate(previous, update) {
 if (update.version !== 1 || (!update.full && !previous)) throw new Error("Map summary requires a full snapshot");
 if (update.full) {
  const { month, player, columns } = update;
  const snapshot = { month, player, columns };
  for (const name of MAP_LISTS) snapshot[name] = update[name];
  return snapshot;
 }
 for (const key of Object.keys(update.columns)) {
  const values = update.columns[key];
  const target = previous.columns[key];
  for (let i = 0; i < update.indices.length; i++) target[update.indices[i]] = values[i];
 }
 Object.assign(previous, { month: update.month, player: update.player });
 for (const name of MAP_LISTS) if (Object.hasOwn(update, name)) previous[name] = update[name];
 return previous;
}
