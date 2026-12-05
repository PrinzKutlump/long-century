"use strict";
/* ================= DAY CLOCK, first step (DAY1 #105, ledger B24 B38 B52 B53 B39) =================
 * The world now moves one day per press of End Day. The engine still settles economy, politics and war once a month
 * (monthTick), on the last day of the month; DAY2-DAY7 move each system onto the daily clock. G.dom is the day of the month.
 * Headless runs (century.js, tests) never set G.dom, so the simulation and its state hash are unchanged. */
const DAY_INTERVALS = [2000, 1000, 500, 250, 0];
const CLOCK_TEXT = {
  title: "Advance time",
  pause: "Pause",
  resume: "Resume time",
  paused: "Paused",
  speed: "Speed",
  rates: ["1 day per 2 seconds", "1 day per second", "2 days per second", "4 days per second", "As fast as possible"]
};
const daySpeed = () => {
  const speed = OPT("daySpeed", 3);
  return Number.isInteger(speed) && speed >= 1 && speed <= DAY_INTERVALS.length ? speed : 3;
};
const WEEKDAYS = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
const leapYear = y => (y % 4 === 0 && y % 100 !== 0) || y % 400 === 0;
const daysIn = t => [31, leapYear(yearOf(t)) ? 29 : 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31].at(monthOf(t));
const dayOfMonth = () => Math.min(Math.max(1, G.dom || 1), daysIn(G.t));
const weekdayOf = (t, d) => WEEKDAYS.at(new Date(Date.UTC(yearOf(t), monthOf(t), d)).getUTCDay());
const dayDateStr = (t, d) => `${weekdayOf(t, d)} ${d} ${MONTHS[monthOf(t)]} ${yearOf(t)}`;
const dayDateShort = (t, d) => `${d} ${MONTHS[monthOf(t)].slice(0, 3)} ${yearOf(t)}`;

/* One short, true line for the ticker each day, drawn from the player's own state (no rng: rule 7). */
function dailyItems() {
  const c = me(), d = dayOfMonth(), left = daysIn(G.t) - d, out = [];
  if (d === 1) out.push(`${MONTHS[monthOf(G.t)]} ${yearOf(G.t)} begins.`);
  if (left <= 3) out.push(left === 0 ? "The month's accounts close tonight." : `${left} day${left === 1 ? "" : "s"} until the month's accounts close.`);
  for (const w of G.wars || []) {
    const ours = w.att.includes(c.tag) ? w.def : w.def.includes(c.tag) ? w.att : null;
    if (!ours) continue;
    const days = Math.max(1, Math.round((G.t - (w.start || 0)) * 30.4 + d));
    out.push(`Day ${days} of the war with ${ours.map(t => G.c[t]?.n || t).join(" and ")}.`);
  }
  for (const a of G.armies || []) {
    if (a.o !== c.tag || a.reb || !a.path || !a.path.length) continue;
    const from = P(a.loc), to = P(a.path.at(-1));
    if (from && to) out.push(`Our ${a.naval ? "fleet" : "army"} at ${from.n} is under way to ${to.n}.`);
  }
  for (const id in c.gw || {}) {
    const w = typeof GW !== "undefined" ? GW.find(x => x.id === id) : null, g = c.gw[id];
    if (w && g) out.push(`Works on ${w.n}: ${g.left} month${g.left === 1 ? "" : "s"} to go.`);
  }
  if (!out.length) out.push(`${dayDateStr(G.t, d)}: a quiet day in ${c.n}.`);
  return out;
}
function dailyTicker() {
  const items = dailyItems(), n = G.t * 31 + dayOfMonth();
  const line = items.at(n % items.length);
  UI.daily = [`${dayDateShort(G.t, dayOfMonth())}: ${line}`, ...(UI.daily || [])].slice(0, 31);
  toast(line);
}

/* End Day replaces End Month: the last day of a month runs the monthly settlement, then day 1 of the next month. */
function endDay(expectedMonth = G.t) {
  if (G.card || expectedMonth !== G.t || !G.player || !me()?.alive) { endMonth(expectedMonth); return; }
  const d = dayOfMonth();
  if (d < daysIn(G.t)) { G.dom = d + 1; drawDayDate(); if (UI.dayHold > 0) UI.dayHold--; else dailyTicker(); return; }
  const t0 = G.t;
  endMonth(expectedMonth);
  /* the month's own news keeps the ticker for two days before daily lines return */
  if (G.t !== t0) { G.dom = 1; UI.dayHold = 2; drawDayDate(); }
}
ACT.end = d => endDay(d?.month === undefined ? G.t : Number(d.month));

/* The timer only advances through the same path as the manual End day button. */
setPlay = function (v) {
  if (v && G && G.card) { UI.cardHide = 0; drawCard(); toast("A decree awaits your seal."); v = 0; }
  if (v && (!G?.player || !me()?.alive || G.fin)) v = 0;
  UI.play = v; if (!v) UI.advanceTo = null; clearInterval(UI.timer);
  if (v) UI.timer = setInterval(() => { if (!document.hidden) endDay(); }, DAY_INTERVALS[daySpeed() - 1]);
  if (G && G.player) drawTop();
};
ACT.daypause = () => setPlay(UI.play ? 0 : 1);
ACT.dayspeed = d => {
  const speed = Number(d.s);
  if (!Number.isInteger(speed) || speed < 1 || speed > DAY_INTERVALS.length) return;
  OPTS("daySpeed", speed);
  closeModal();
  setPlay(1);
};
document.addEventListener("keydown", event => {
  if (event.code !== "Space" || event.repeat || event.defaultPrevented || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
  if (!G?.player || G.fin || !$("#modal")?.hidden || event.target.closest?.("a,button,input,textarea,select,[contenteditable],[role=button]")) return;
  event.preventDefault();
  ACT.daypause();
});

function dayDateControl() {
  return `<button class="when xp day-clock" type="button" data-a="daypause"><span class="month" id="hdr-date"></span>
    <span class="mbar" aria-hidden="true"><i></i></span></button>`;
}
function dayPlayControl() {
  const label = UI.play ? CLOCK_TEXT.pause : CLOCK_TEXT.title;
  return `<button class="hb ${UI.play ? "on" : ""}" data-a="play" aria-label="${label}" title="${label}">${UI.play ? "❚❚" : "»"}</button>`;
}
function drawDayDate() {
  const el = $("#hdr-date");
  if (!el) return;
  const d = dayOfMonth(), n = daysIn(G.t);
  const button = el.parentElement, status = UI.play ? `${CLOCK_TEXT.speed} ${daySpeed()}` : CLOCK_TEXT.paused;
  const action = UI.play ? CLOCK_TEXT.pause : CLOCK_TEXT.resume;
  el.textContent = `${dayDateShort(G.t, d)} · ${status}`;
  button.setAttribute("aria-label", `${dayDateStr(G.t, d)}, day ${d} of ${n}. ${status}. ${action}`);
  button.querySelector(".mbar i").style.width = `${Math.round(100 * d / n)}%`;
}

/* WOW8 #194: haptics. A light tick on End day, a warning buzz when a war starts, a double pulse when a building is
   finished, a heavy knock when a new era begins. Settings → Vibration. */
function haptic(k) {
  if (typeof OPT === "function" && !OPT("haptic", 1)) return;
  try {
    if (window.LC_HAPTIC) { window.LC_HAPTIC(k); return; }
    const pat = { tick: 8, war: [40, 60, 90], done: [18, 50, 18], era: 60 }[k];
    if (pat && navigator.vibrate) navigator.vibrate(pat);
  } catch (e) { /* vibration is optional */ }
}
{ const end0 = ACT.end; ACT.end = d => { haptic("tick"); return end0(d); }; }
{ const em0 = endMonth; endMonth = function (...a) {
    const pl = G && G.player && me(), wars = pl ? pl.war.length : 0, top = G && G.msgs.length ? G.msgs[0] : null;
    const r = em0.apply(this, a);
    if (pl && me() && me().war.length > wars) haptic("war");
    else if (G && G.msgs.length) for (const m of G.msgs) { if (m === top) break; if (m.cat === "economy" && / completed in /.test(m.txt)) { haptic("done"); break; } }
    return r; }; }

