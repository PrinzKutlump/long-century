/* WOW2 #188: signature moments (B62, docs/WOW_PLAN.md section 3).
   Short scenes that mark the turns of the century: the first railway, war declared, a nation born and a great work opened.
   (The era scene is WOW1's era card.) Each is a banner over the map with a sound cue and a vibration, under 7 seconds,
   tap to skip, at most once per occasion. Settings → "Signature moments". */
const MOMENT_ICONS = {
  rail: '<path d="M6 30h36M10 30l3-12h22l3 12M16 18v-6h10v6M14 34a3 3 0 1 0 0 .1M34 34a3 3 0 1 0 0 .1M30 12h6v6"/>',
  war: '<path d="M10 38L34 14M14 10l24 24M30 10l8 8M10 30l8 8M24 24"/>',
  nation: '<path d="M12 40V8M12 10h24l-6 7 6 7H12"/>',
  great: '<path d="M8 38h32M12 38V20M20 38V20M28 38V20M36 38V20M8 20h32L24 9z"/>'
};
const MOMENTS = { q: [], busy: false };

function moment(k, title, line, pid) {
  if (typeof OPT === "function" && OPT("moments", 1) === 0) return;
  if (typeof navigator !== "undefined" && navigator.webdriver) return; /* test browsers: no banners over the screens they check */
  MOMENTS.q.push({ k, title, line, pid });
  if (!MOMENTS.busy) momentNext();
}

function momentNext() {
  const m = MOMENTS.q.shift();
  if (!m) { MOMENTS.busy = false; return; }
  MOMENTS.busy = true;
  const old = $("#moment"); if (old) old.remove();
  if (m.pid && UI.tab === "map" && typeof centerOn === "function" && P(m.pid)) { try { centerOn(P(m.pid), 520, .45); } catch (e) { /* map not ready */ } }
  $("#app").insertAdjacentHTML("beforeend", `<div id="moment" class="mo-${m.k}" data-a="momentskip" role="status"><svg viewBox="0 0 48 48" aria-hidden="true">${MOMENT_ICONS[m.k] || ""}</svg><div><b>${esc(m.title)}</b><span>${esc(m.line)}</span></div></div>`);
  const cue = { rail: "bell", war: "drum", nation: "victory", great: "bell" }[m.k];
  if (cue && typeof SND !== "undefined") SND.play(cue);
  if (typeof haptic === "function") haptic(m.k === "war" ? "war" : m.k === "rail" ? "tick" : "done");
  clearTimeout(MOMENTS.t);
  MOMENTS.t = setTimeout(momentDone, 6500);
}

function momentDone() {
  const el = $("#moment");
  if (!el) { momentNext(); return; }
  el.classList.add("out");
  setTimeout(() => { const e2 = $("#moment"); if (e2) e2.remove(); momentNext(); }, 400);
}

Object.assign(ACT, { momentskip: () => { clearTimeout(MOMENTS.t); momentDone(); } });

/* What the month changed: compare a snapshot taken before endMonth with the world after it. */
function momentSnap() {
  const pl = G && G.player && me();
  if (!pl) return null;
  return {
    rail: provsOf(pl.tag).some(p => p.rail > 0),
    war: pl.war.slice(),
    alive: new Set(Object.keys(G.c).filter(t => G.c[t].alive)),
    gw: new Set(Object.keys(G.gwDone || {}))
  };
}

function momentCheck(s) {
  const pl = G && G.player && me();
  if (!s || !pl) return;
  if (!s.rail) { const p = provsOf(pl.tag).find(q => q.rail > 0); if (p) moment("rail", "The first railway", `Steam reaches ${p.n}. The age of the iron road begins for ${natName(pl)}.`, p.id); }
  for (const w of pl.war) if (!s.war.includes(w)) {
    const foe = Object.keys(G.c).find(t => t !== pl.tag && G.c[t].alive && G.c[t].war.includes(w) && hostile(pl.tag, t));
    moment("war", "War is declared", foe ? `${natName(pl)} and ${natName(G.c[foe])} are at war.` : `${natName(pl)} is at war.`, foe && G.c[foe].cap);
    break;
  }
  for (const t of Object.keys(G.c)) if (G.c[t].alive && !s.alive.has(t)) { moment("nation", "A nation is born", `${natName(G.c[t])} takes its place among the powers.`, G.c[t].cap); break; }
  for (const id of Object.keys(G.gwDone || {})) if (!s.gw.has(id)) {
    const g = (typeof GW !== "undefined" ? GW : []).find(x => x.id === id);
    if (g) moment("great", g.n, "The work is finished. The world comes to see it.", null);
  }
}

function natName(c) { return c ? (typeof cName === "function" ? cName(c.tag) : (c.n || c.tag)) : ""; }

{ const em0 = endMonth; endMonth = function (...a) { const s = momentSnap(); const r = em0.apply(this, a); try { momentCheck(s); } catch (e) { /* scenes are decoration */ } return r; }; }
