/* WOW2 #188: signature moments (B62, docs/WOW_PLAN.md section 3).
   Short scenes that mark the turns of the century: the first railway, war declared, a nation born and a great work opened.
   (The era scene is WOW1's era card.) Each is a banner over the map with a sound cue and a vibration, under 7 seconds,
   tap to skip, at most once per occasion. Settings → "Signature moments". */
const MOMENT_ICONS = {
  rail: '<path d="M6 30h36M10 30l3-12h22l3 12M16 18v-6h10v6M14 34a3 3 0 1 0 0 .1M34 34a3 3 0 1 0 0 .1M30 12h6v6"/>',
  war: '<path d="M10 38L34 14M14 10l24 24M30 10l8 8M10 30l8 8M24 24"/>',
  nation: '<path d="M12 40V8M12 10h24l-6 7 6 7H12"/>',
  great: '<path d="M8 38h32M12 38V20M20 38V20M28 38V20M36 38V20M8 20h32L24 9z"/>',
  battle: '<path d="M8 40l8-22 6 6 6-14 6 12 8-4v22zM14 40v-8M24 40v-12M34 40v-8"/>',
  famine: '<path d="M24 40V20M24 28c-6 0-9-4-9-9 6 0 9 4 9 9zM24 24c6 0 9-4 9-9-6 0-9 4-9 9zM14 40h20"/>',
  flood: '<path d="M6 30c5-6 9 6 14 0s9 6 14 0 6 3 8 0M6 38c5-6 9 6 14 0s9 6 14 0 6 3 8 0M24 8l-6 10h12z"/>'
};
const MOMENTS = { q: [], busy: false };

function moment(k, title, line, pid) {
  try { chronAdd(k, title, line); } catch (e) { /* the chronicle is decoration */ }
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
  const cue = { rail: "bell", war: "drum", nation: "victory", great: "bell", battle: "drum", famine: "bell", flood: "bell" }[m.k];
  if (cue && typeof SND !== "undefined") SND.play(cue);
  if (typeof haptic === "function") haptic(m.k === "war" || m.k === "battle" ? "war" : m.k === "rail" ? "tick" : "done");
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
    gw: new Set(Object.keys(G.gwDone || {})),
    msg0: G.msgs[0] || null,
    fam: G.famine ? G.famine.p + G.famine.until : ""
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
  momentWorld(s, pl);
}

/* WOW2b #188: scenes read from the month's new messages and the famine state; at most one of each kind per year (a battle: per foe per year). */
function momentWorld(s, pl) {
  const fresh = []; for (const m of G.msgs) { if (m === s.msg0) break; fresh.push(m); }
  const seen = MOMENTS.seen = MOMENTS.seen || {}, yr = yearOf(G.t);
  const once = key => { if (seen[key]) return false; seen[key] = 1; return true; };
  const find = nm => G.plist.map(id => P(id)).find(p => p && p.n === nm);
  for (const m of fresh.slice().reverse()) {
    const b = m.cat === "war" && /^Battle of (.+?), month \d+: .*against \d+ of (.+?)(, holding the ground|, attacking)\. Losses so far: (\d+)k ours, (\d+)k theirs/.exec(m.txt);
    if (b && once("b" + b[2] + yr)) {
      const won = +b[4] <= +b[5], p = find(b[1]);
      moment("battle", won ? "Victory at " + b[1] : "Defeat at " + b[1], `${b[4]}k of ours and ${b[5]}k of ${b[2]}'s men have fallen. ${won ? "The ground is held." : "The line gives way."}`, p && p.id);
    }
    if (/flood/i.test(m.txt) && once("f" + yr)) moment("flood", "The waters rise", m.txt.slice(0, 110), null);
    else if (/famine|blight/i.test(m.txt) && !/Famine grips/.test(m.txt) && once("m" + yr)) moment("famine", "Famine", m.txt.slice(0, 110), null);
  }
  if (G.famine && G.famine.p + G.famine.until !== s.fam && once("m" + yr)) moment("famine", "Famine", `Hunger grips ${P(G.famine.p).n}. The harvest has failed.`, G.famine.p);
}

function natName(c) { return c ? (typeof cName === "function" ? cName(c.tag) : (c.n || c.tag)) : ""; }

{ const em0 = endMonth; endMonth = function (...a) { const s = momentSnap(); const r = em0.apply(this, a); try { momentCheck(s); } catch (e) { /* scenes are decoration */ } return r; }; }

/* WOW10 #196 (part): "Your Long Century", a UI-only record of the best headlines, in localStorage per nation (never in G).
   Opens from the Cabinet page and by itself at 1936; "Share" draws a 1200x630 card and offers it as a PNG. */
const CHRON_W = { nation: 6, great: 5, war: 4, battle: 3, famine: 3, flood: 3, rail: 2 };
const chronKey = () => "lc_chron_" + (G && G.player);
function chronLoad() {
  try { const a = JSON.parse(localStorage.getItem(chronKey()) || "[]"); return Array.isArray(a) ? a.filter(x => x && x.t <= G.t) : []; } catch (e) { return []; }
}
function chronAdd(k, title, line) {
  if (!G || !G.player) return;
  const a = chronLoad(), s = line ? title + ". " + line : title;
  if (a.some(x => x.t === G.t && x.k === k && x.s === s)) return;
  a.push({ t: G.t, k, s }); if (a.length > 120) a.shift();
  try { localStorage.setItem(chronKey(), JSON.stringify(a)); } catch (e) { /* storage full or private mode */ }
}
function chronBest(a) { return a.slice().sort((x, y) => (CHRON_W[y.k] || 1) - (CHRON_W[x.k] || 1) || x.t - y.t).slice(0, 3).sort((x, y) => x.t - y.t); }
function chronCard() {
  if (!G || !G.player || !me()) return "";
  const n = chronLoad().length;
  return `<section class="card chroncard"><h2>Your century so far</h2><p class="small muted">${n ? n + " headlines kept from your reign." : "The headlines of your reign are kept here as they happen."}</p><button class="btn sm" data-a="lcchron">Read the chronicle</button></section>`;
}
function chronOpen(final) {
  const c = me(), a = chronLoad();
  const rows = a.length ? a.map(x => `<div class="lcl lcl-${x.k}"><span class="lcy">${esc(dateStr(x.t))}</span><span>${esc(x.s)}</span></div>`).join("") : `<p class="muted">Nothing worth the history books has happened yet.</p>`;
  openModal(`<div class="msheet lcchron" tabindex="-1"><div class="sh-h"><h2>Your Long Century</h2><button class="x" data-a="close" aria-label="Close">×</button></div>
  <div class="lchead"><span class="lcflag">${flagSVG(c.tag)}</span><div><b>${esc(natName(c))}</b><span>${yearOf(0)} to ${yearOf(G.t)}</span></div></div>
  <div class="lcscroll">${rows}</div>
  <div class="dfoot2">${final ? `<button class="btn" data-a="chronfull">The full account</button>` : ""}<button class="btn" data-a="close">${final ? "Keep playing" : "Close"}</button><button class="btn pri" data-a="lcshare">Share</button></div></div>`);
}
function chronDraw() {
  const c = me(), cv = document.createElement("canvas"); cv.width = 1200; cv.height = 630;
  const g = cv.getContext("2d"), best = chronBest(chronLoad());
  g.fillStyle = "#efe2c3"; g.fillRect(0, 0, 1200, 630);
  g.strokeStyle = "#6b4a1e"; g.lineWidth = 6; g.strokeRect(24, 24, 1152, 582); g.lineWidth = 2; g.strokeRect(36, 36, 1128, 558);
  g.fillStyle = "#2b1d0c"; g.textAlign = "center"; g.font = "700 72px Georgia, serif"; g.fillText("Your Long Century", 600, 130);
  g.font = "italic 38px Georgia, serif"; g.fillText(`${natName(c)}, ${yearOf(0)} to ${yearOf(G.t)}`, 600, 190);
  g.textAlign = "left"; g.font = "30px Georgia, serif";
  best.forEach((x, i) => { g.fillStyle = "#6b4a1e"; g.fillText(String(yearOf(x.t)), 80, 285 + i * 90); g.fillStyle = "#2b1d0c"; chronWrap(g, x.s, 190, 285 + i * 90, 900, 36); });
  if (!best.length) g.fillText("The story is only beginning.", 80, 285);
  g.fillStyle = "#6b4a1e"; g.font = "italic 26px Georgia, serif"; g.textAlign = "center"; g.fillText("The Long Century, a game of 1836 to 1936", 600, 575);
  return new Promise(res => {
    try {
      const fd = document.createElement("div"); fd.innerHTML = flagSVG(c.tag); let svg = new XMLSerializer().serializeToString(fd.firstElementChild); /* serializer adds the SVG namespace; no URL in our code */
      const im = new Image(); im.onload = () => { g.drawImage(im, 1030, 60, 100, 66); res(cv); }; im.onerror = () => res(cv);
      im.src = "data:image/svg+xml;charset=utf-8," + encodeURIComponent(svg);
    } catch (e) { res(cv); }
  });
}
function chronWrap(g, txt, x, y, w, lh) {
  let line = "", yy = y, n = 0;
  for (const word of txt.split(" ")) {
    const t = line ? line + " " + word : word;
    if (g.measureText(t).width > w && line) { if (++n >= 2) { g.fillText(line + "...", x, yy); return; } g.fillText(line, x, yy); line = word; yy += lh; } else line = t;
  }
  g.fillText(line, x, yy);
}
async function chronShare() {
  const cv = await chronDraw(); MOMENTS.lastCard = cv;
  const blob = await new Promise(r => cv.toBlob(r, "image/png"));
  if (!blob) return;
  const file = new File([blob], "your-long-century.png", { type: "image/png" });
  try { if (navigator.canShare && navigator.canShare({ files: [file] })) { await navigator.share({ files: [file], title: "Your Long Century" }); return; } } catch (e) { if (e && e.name === "AbortError") return; }
  const a = document.createElement("a"); a.href = URL.createObjectURL(blob); a.download = "your-long-century.png"; document.body.appendChild(a); a.click(); a.remove();
  setTimeout(() => URL.revokeObjectURL(a.href), 4000);
}
Object.assign(ACT, { lcchron: () => chronOpen(false), lcshare: () => { chronShare(); }, chronfull: () => { closeModal(); MOMENTS.skipChron = 1; showChronicle(true); MOMENTS.skipChron = 0; } });
{ const sc0 = showChronicle; showChronicle = function (final) { const r = sc0.apply(this, arguments); if (final && !MOMENTS.skipChron && !(typeof navigator !== "undefined" && navigator.webdriver) && me() && me().alive) chronOpen(true); return r; }; }
