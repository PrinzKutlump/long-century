/* WOW8b #194: motion. Rolling numbers, grow-in for new map items, short slides for pages and pop-ups.
   Off when Settings -> Animations is off, under prefers-reduced-motion, and in automated browsers (navigator.webdriver). */
const motionOn = () => {
  try {
    if (typeof OPT === "function" && OPT("anim", 1) === 0) return false;
    if (navigator.webdriver) return false;
    return !(window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches);
  } catch (e) { return false; }
};
const motionSync = () => typeof document !== "undefined" && document.documentElement && document.documentElement.classList.toggle("anim-on", motionOn());

/* Count the text of an element from one number to another over `ms`. Never longer than 500 ms; input is never blocked. */
const ROLL = { last: {}, raf: {}, run: {} };
function rollNum(el, key, to, fmt, ms) {
  let r = ROLL.run[key];
  if (ROLL.raf[key]) { cancelAnimationFrame(ROLL.raf[key]); ROLL.raf[key] = 0; }
  const from = ROLL.last[key]; ROLL.last[key] = to;
  if (r && r.to === to && performance.now() - r.t0 < r.dur) { /* redraw during a roll: carry on in the new element */ }
  else if (!el || from === undefined || from === to || !motionOn()) { delete ROLL.run[key]; return; }
  else r = ROLL.run[key] = { from, to, t0: performance.now(), dur: Math.min(ms || 400, 500) };
  if (!el) return;
  const step = now => {
    const k = Math.min(1, (now - r.t0) / r.dur), e = 1 - Math.pow(1 - k, 3);
    el.textContent = fmt(k >= 1 ? to : Math.round(r.from + (to - r.from) * e));
    if (k < 1) ROLL.raf[key] = requestAnimationFrame(step); else { ROLL.raf[key] = 0; delete ROLL.run[key]; }
  };
  el.textContent = fmt(Math.round(r.from + (to - r.from) * (1 - Math.pow(1 - Math.min(1, (performance.now() - r.t0) / r.dur), 3))));
  ROLL.raf[key] = requestAnimationFrame(step);
}
{
  const base = drawTop;
  drawTop = function () {
    base.apply(this, arguments);
    motionSync();
    if (!G || !G.player) return;
    const c = me(), N = (c.stat && c.stat.N) || {}, bs = document.querySelectorAll("#stats > button > b");
    rollNum(document.querySelector("#hdr .st"), "tr-h", Math.round(c.tr), moneyS);
    rollNum(bs[0], "tr-t", Math.round(c.tr), moneyS);
    rollNum(bs[2], "pres", Math.round(c.pres), String);
    rollNum(bs[4], "army", Math.round(N.SOL || 0), v => ppl(v));
  };
}

/* New things on the map scale in once. Keys are remembered so redraws do not replay it. */
const SEEN = new Set();
function growWatch() {
  const svg = document.getElementById("svg");
  if (!svg || svg._grow) return;
  svg._grow = new MutationObserver(list => {
    if (!motionOn()) return;
    for (const m of list) for (const n of m.addedNodes) {
      if (n.nodeType !== 1 || !n.dataset) continue;
      const k = n.dataset.th ? "t" + n.dataset.th : n.dataset.ns ? "n" + n.dataset.ns : n.dataset.cr ? "c" + n.dataset.cr : "";
      if (!k || SEEN.has(k)) continue;
      SEEN.add(k); n.classList.add("grow");
      setTimeout(() => n.classList.remove("grow"), 340);
    }
  });
  for (const id of ["units", "bmcr"]) { const g = document.getElementById(id); if (g) { svg._grow.observe(g, { childList: true }); for (const n of g.children) { const d = n.dataset || {}; const k = d.th ? "t" + d.th : d.ns ? "n" + d.ns : d.cr ? "c" + d.cr : ""; if (k) SEEN.add(k); } } }
}
{
  const bm = buildMap;
  buildMap = function () { const r = bm.apply(this, arguments); growWatch(); return r; };
}

/* Pages slide in from the right, pop-ups rise from the bottom (CSS), re-triggered on each open. */
{
  const t0 = ACT.tab;
  ACT.tab = function (d) {
    const r = t0.apply(this, arguments), pg = document.getElementById("page");
    if (pg && motionOn()) { pg.classList.remove("pgin"); void pg.offsetWidth; pg.classList.add("pgin"); setTimeout(() => pg.classList.remove("pgin"), 300); }
    return r;
  };
}
if (typeof document !== "undefined") document.addEventListener("click", e => { if (e.target.closest && e.target.closest('[data-k="anim"]')) setTimeout(motionSync, 0); });
motionSync();
