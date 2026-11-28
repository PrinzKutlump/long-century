/* WOW7a #193: the scripted opening for a new game (ledger B62, docs/WOW_PLAN.md section 7).
   Four steps: the map zooms from the world to the capital; the chief minister offers one first order (road, factory or fort)
   and names the rival's likely reply; a bubble points at End day; the first month's summary carries the nation in its headline.
   UI only: progress lives in OPT ("opening" switch, "openingSeen"), never in G, so the simulation and saves are untouched.
   Skippable at every step; never on a loaded save; never in test browsers (navigator.webdriver). */
const OP = { step: 0, raf: 0 };

function opOn() { return typeof navigator !== "undefined" && !navigator.webdriver && OPT("opening", 1) !== 0 && !OPT("openingSeen", 0); }

function opClear() { cancelAnimationFrame(OP.raf); for (const id of ["opcard", "opbub"]) { const e = $("#" + id); if (e) e.remove(); } }

function opFinish() { OP.step = 0; opClear(); OPTS("openingSeen", 1); }

/* Step 1: ease the view from the whole world down to the capital in about 1.5 s. */
function opZoom() {
  const p = P(me().cap), end = Object.assign({}, UI.view), r = mapRect(), asp = r.height / Math.max(1, r.width);
  const w0 = WORLD.w * 1.05, t0 = performance.now(), D = 1500;
  const frame = now => {
    if (OP.step !== 1) return;
    const k = Math.min(1, (now - t0) / D), e = 1 - Math.pow(1 - k, 3), w = w0 * Math.pow(end.w / w0, e), f = .5 - .22 * e;
    UI.view.w = w; UI.view.h = w * asp; UI.view.x = p.x - w / 2; UI.view.y = p.y - UI.view.h * f; applyView();
    if (k < 1) OP.raf = requestAnimationFrame(frame); else opOffer();
  };
  OP.raf = requestAnimationFrame(frame);
}

function opRival() {
  const c = me(), L = G.rank.filter(t => G.c[t].alive && t !== c.tag), i = G.rank.indexOf(c.tag);
  return G.c[G.rank.slice(0, i).reverse().find(t => t !== c.tag && G.c[t].alive) || L[0]];
}

/* The three choices, each tested with the same checks the Works page uses, so a refused order is never offered. */
function opChoices() {
  const c = me(), cap = P(c.cap), rv = opRival().n, out = [];
  const rl = railCan(c, cap), fb = typeof bestFac === "function" ? bestFac(c) : null;
  let g = fb && fb.g; if (!g || !facCan(c, cap, g).ok) g = Object.keys(RECIPE).find(x => facCan(c, cap, x).ok);
  const fc = bldCan(c, cap, "fort");
  out.push({ id: "rail", n: "A road of iron", why: "A railway at " + cap.n + " lifts output and the supply limit.", ok: rl.ok, bad: rl.why,
    reply: rv + " will likely lay track of its own to keep pace.", cmd: { kind: "rail" } });
  out.push({ id: "factory", n: "A first factory", why: g ? "A " + (GOODS[g].n || g) + " works at " + cap.n + " turns raw goods into dearer ones." : "", ok: !!g, bad: "No factory can be built yet.",
    reply: rv + " will likely copy it and chase the same markets.", cmd: { kind: "factory", good: g } });
  out.push({ id: "fort", n: "A fortress", why: "Defenders at " + cap.n + " fight better and sieges last longer.", ok: fc.ok, bad: fc.why,
    reply: rv + " will likely note it and raise its own garrisons; relations cool a little.", cmd: { kind: "building", building: "fort" } });
  return out;
}

/* Step 2: the minister's card, in the coach-card style. */
function opOffer() {
  OP.step = 2; opClear();
  const ch = opChoices(), cap = P(me().cap);
  $("#app").insertAdjacentHTML("beforeend", `<aside id="opcard" class="coach" role="dialog" aria-label="The chief minister"><b>The chief minister</b>
   <p class="small">Your Excellency, ${esc(cap.n)} is ours to shape. One order first: where shall the treasury go?</p>
   <div class="opch">${ch.map(x => `<button class="btn sm opb" data-a="opgo" data-c="${x.id}" ${x.ok ? "" : "disabled"} aria-describedby="oprep"><b>${esc(x.n)}</b><small>${esc(x.ok ? x.why : x.bad || "")}</small></button>`).join("")}</div>
   <p class="small muted" id="oprep">Choose to see how the rival may reply.</p>
   <div class="row"><button class="btn sm" data-a="opskip">Skip intro</button></div></aside>`);
  OP.ch = ch;
  $("#opcard").addEventListener("pointerover", e => { const b = e.target.closest(".opb"); if (b) opReply(b.dataset.c); });
  $("#opcard").addEventListener("focusin", e => { const b = e.target.closest(".opb"); if (b) opReply(b.dataset.c); });
  const first = ch.find(x => x.ok); if (first) opReply(first.id);
}

function opReply(id) { const x = OP.ch.find(y => y.id === id), el = $("#oprep"); if (x && el) el.textContent = "The rival's likely reply: " + x.reply; }

/* Step 3: a bubble beside End day. */
function opBubble() {
  OP.step = 3; opClear();
  $("#app").insertAdjacentHTML("beforeend", `<div id="opbub" role="status"><span>Tap to let a day pass</span><button class="btn sm" data-a="opskip">Skip intro</button></div>`);
  opPlace();
}

function opPlace() {
  const b = $("#opbub"), e = document.querySelector("#hdr button.end");
  if (!b || !e) return;
  const r = e.getBoundingClientRect();
  b.style.top = Math.round(r.bottom + 10) + "px"; b.style.right = Math.max(6, Math.round(innerWidth - r.right - 6)) + "px";
  b.style.setProperty("--ar", Math.round(r.width / 2 + 6) + "px");
}

Object.assign(ACT, {
  opgo: d => {
    const x = (OP.ch || []).find(y => y.id === d.c); if (!x || !x.ok) return;
    const res = applyCampaignCommand({ ...issueCampaignCommand(), ...x.cmd, province: me().cap });
    if (!res.ok) { toast(res.why || res.txt || "That could not be ordered."); return; }
    toast(x.n + " ordered at " + P(me().cap).n + ".");
    try { render(); autosave(); } catch (e) { /* the order stands */ }
    opBubble();
  },
  opskip: () => { toast("Intro skipped. Settings can bring it back."); opFinish(); }
});

{ const f = ACT.pick; ACT.pick = (d, el) => {
  f(d, el);
  if (G && G.player && G.t === 0 && opOn() && !(G.dom > 1) && UI.tab === "map") { OP.step = 1; opClear(); opZoom(); }
}; }

{ const f = ACT.opt; ACT.opt = (d, el) => { if (d.k === "opening") OPTS("openingSeen", 0); return f(d, el); }; }

{ const f = ACT.end; ACT.end = (d, el) => { const r = f(d, el); if (OP.step === 3) { const b = $("#opbub"); if (b) b.querySelector("span").textContent = "A month is about thirty days. Keep tapping, or press play."; opPlace(); } return r; }; }

/* Step 4: the first month closes; its summary gets a newspaper headline with the nation's name. */
{ const f = endMonth; endMonth = function (...a) { const r = f.apply(this, a); if (OP.step === 3 && G.t > 0) { OP.step = 4; opClear(); setTimeout(() => { if (OP.step === 4) opFinish(); }, 400); } return r; }; }
{ const f = showSummary; showSummary = function (...a) {
  const r = f.apply(this, a);
  if (OP.step >= 3 && G.t > 0) { const h = $("#modal .msheet .sh-h"), c = me(); if (h) h.insertAdjacentHTML("afterend", `<div class="ophead"><b>${esc(c.n)} completes its first month</b></div>`); opFinish(); }
  return r;
}; }
window.addEventListener("resize", () => { if (OP.step === 3) opPlace(); });
