import { BitmapText, Container, Graphics } from "pixi.js";

export function createUnitBadges(layer) {
  const active = new Map();
  const spare = [];
  let index = 0;
  return {
    begin(groups) {
      index = 0;
      for (const [key, badge] of active) {
        if (groups.has(key)) continue;
        active.delete(key);
        badge.root.visible = false;
        spare.push(badge);
      }
    },
    place(key, entry, x, y, scale, fill, stroke) {
      let badge = active.get(key);
      let created = 0;
      if (!badge) {
        badge = spare.pop();
        if (!badge) {
          const root = new Container();
          const shape = new Graphics();
          const count = new BitmapText({
            text: "",
            style: { fontFamily: "system-ui, sans-serif", fontSize: 10.5, fontWeight: "700" }
          });
          count.anchor.set(0.5);
          root.addChild(shape, count);
          layer.addChild(root);
          badge = { root, shape, count };
          created++;
        }
        active.set(key, badge);
      }

      const { root, shape, count } = badge;
      root.visible = true;
      root.position.set(x, y);
      root.scale.set(scale);
      // Retain the same ordering as the hitboxes when units regroup.
      if (layer.children[index] !== root) layer.setChildIndex(root, index);
      index++;
      if (badge.naval !== entry.naval || badge.fill !== fill || badge.stroke !== stroke) {
        shape.clear();
        if (entry.naval) {
          shape.poly([-14, 2, 14, 2, 10, 8, -10, 8], true)
            .fill({ color: fill, alpha: 0.96 })
            .stroke({ width: 1.5, color: stroke, alpha: 0.95 });
          shape.rect(-5, -5, 10, 7).fill({ color: 0xf8f0dc, alpha: 0.95 });
        } else {
          shape.roundRect(-13, -9, 26, 18, 4)
            .fill({ color: fill, alpha: 0.96 })
            .stroke({ width: 1.6, color: stroke, alpha: 0.96 });
        }
        count.tint = entry.naval ? 0x141b26 : 0xffffff;
        count.position.set(0, entry.naval ? -1.5 : 0);
        Object.assign(badge, { naval: entry.naval, fill, stroke });
      }
      const text = String(entry.count);
      if (count.text !== text) count.text = text;
      return created;
    },
    size: () => active.size
  };
}

export function parseColorCss(c, fallback = "#ece4cf") {
  if (!c) return fallback;
  if (c.startsWith("#")) return c;
  return fallback;
}

export function drawCanvas2DFallback(canvasEl, runtime, sc, animPhase) {
  if (!canvasEl || !runtime.G || !runtime.WORLD || !runtime.UI) return;
  const ctx = canvasEl.getContext("2d");
  if (!ctx) return;
  const G = runtime.G;
  const UI = runtime.UI;
  const WORLD = runtime.WORLD;
  const dpr = Math.min(window.devicePixelRatio || 1, 2);
  const v = UI.view;
  const dark = document.documentElement.dataset.theme === "dark" ||
    (!document.documentElement.dataset.theme && matchMedia?.("(prefers-color-scheme: dark)")?.matches);

  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  ctx.clearRect(0, 0, canvasEl.width / dpr, canvasEl.height / dpr);

  const invSc = 1 / Math.max(0.25, sc);
  const pulse = 0.5 + 0.5 * Math.sin(animPhase);
  const bmOn = typeof runtime.bmOn === "function" && runtime.bmOn();
  const bmSel = new Set(UI?.bm?.sel || []);
  const seen = typeof runtime.seenSet === "function" ? runtime.seenSet() : new Set();
  const meTag = G.player;

  ctx.save();
  ctx.scale(sc, sc);
  ctx.translate(-v.x, -v.y);

  // 1. Ocean cartographic graticule
  ctx.strokeStyle = dark ? "rgba(59, 77, 82, 0.3)" : "rgba(95, 118, 112, 0.25)";
  ctx.lineWidth = 0.7 * invSc;
  ctx.beginPath();
  for (let x = 0; x <= WORLD.w; x += 180) {
    ctx.moveTo(x, 0);
    ctx.lineTo(x, WORLD.h);
  }
  for (let y = 0; y <= WORLD.h; y += 140) {
    ctx.moveTo(0, y);
    ctx.lineTo(WORLD.w, y);
  }
  ctx.stroke();

  // 2. Province fills, borders, selection, occupation, build-mode
  for (const w of WORLD.provs) {
    const p = runtime.P(w.id);
    if (!p) continue;
    const rings = runtime.provPts ? runtime.provPts(w) : [];
    if (!rings.length) continue;
    ctx.beginPath();
    for (const pts of rings) {
      if (!pts.length) continue;
      ctx.moveTo(pts[0][0], pts[0][1]);
      for (let i = 1; i < pts.length; i++) ctx.lineTo(pts[i][0], pts[i][1]);
      ctx.closePath();
    }
    ctx.save();
    ctx.globalAlpha = bmOn && p.o !== meTag ? 0.42 : 1;
    ctx.fillStyle = parseColorCss(runtime.provColor(p));
    ctx.fill();
    ctx.restore();

    const isSel = UI.sel === p.id;
    const isBm = bmSel.has(p.id);
    const isOcc = !!p.ctl && p.ctl !== p.o;
    if (isOcc) {
      ctx.fillStyle = p.ctl === "REB" ? "rgba(30,30,30,0.22)" : (G.c[p.ctl]?.col || "#9c2a22") + "38";
      ctx.fill();
    }
    if (isBm) {
      ctx.fillStyle = "rgba(156, 42, 34, 0.32)";
      ctx.fill();
    } else if (isSel) {
      ctx.fillStyle = "rgba(246, 230, 184, 0.24)";
      ctx.fill();
    }

    ctx.strokeStyle = isBm || isSel ? (dark ? "#f2e5c7" : "#1f1409") : (dark ? "rgba(22,17,11,0.55)" : "rgba(54,40,22,0.48)");
    ctx.lineWidth = (isBm || isSel ? 2.2 : 0.65) * invSc;
    ctx.stroke();
  }

  // 3. Railways & factory/fort indicators
  const drawnPairs = new Set();
  ctx.strokeStyle = dark ? "rgba(146, 180, 216, 0.72)" : "rgba(36, 71, 107, 0.68)";
  ctx.lineWidth = 1.5 * invSc;
  ctx.beginPath();
  for (const p of G.plist) {
    if (!p.rail || p.rail <= 0) continue;
    for (const nid of runtime.ADJ?.[p.id] || []) {
      const key = p.id < nid ? p.id + "|" + nid : nid + "|" + p.id;
      if (drawnPairs.has(key)) continue;
      const q = runtime.P(nid);
      if (!q || !q.rail) continue;
      drawnPairs.add(key);
      ctx.moveTo(p.x, p.y);
      ctx.lineTo(q.x, q.y);
    }
  }
  ctx.stroke();

  for (const p of G.plist) {
    if (!p.o || p.waste) continue;
    const facLv = (p.factories || []).reduce((s, f) => s + (f.lv || 0), 0);
    if (facLv > 0) {
      ctx.fillStyle = "rgba(90, 61, 30, 0.82)";
      ctx.fillRect(p.x - 3.5, p.y + 4, 7, 4.5);
    }
    if ((p.fort || 0) > 0) {
      ctx.fillStyle = "rgba(106, 85, 53, 0.82)";
      ctx.fillRect(p.x + 5, p.y + 4, 5, 5);
    }
  }

  // 4. Marching army & navy dashed arrows
  for (const a of G.armies || []) {
    if (!a.u.length || !a.path?.length) continue;
    if (!(a.o === meTag || (G.c[a.o] && runtime.friendly?.(meTag, a.o)) || seen.has(a.loc))) continue;
    const pts = [a.loc].concat(a.path.slice(0, 6)).map(id => runtime.P(id)).filter(Boolean);
    if (pts.length < 2) continue;
    const colCss = a.reb ? "#222222" : G.c[a.o]?.col || "#9c2a22";
    ctx.save();
    ctx.strokeStyle = colCss;
    ctx.lineWidth = 2.5 * invSc;
    ctx.setLineDash([6 * invSc, 4 * invSc]);
    ctx.lineDashOffset = -animPhase * 6 * invSc;
    ctx.beginPath();
    ctx.moveTo(pts[0].x, pts[0].y);
    for (let i = 1; i < pts.length; i++) ctx.lineTo(pts[i].x, pts[i].y);
    ctx.stroke();
    ctx.restore();

    const last = pts[pts.length - 1];
    const prev = pts[pts.length - 2];
    const ang = Math.atan2(last.y - prev.y, last.x - prev.x);
    const hs = 7 * invSc;
    ctx.fillStyle = colCss;
    ctx.beginPath();
    ctx.moveTo(last.x, last.y);
    ctx.lineTo(last.x - Math.cos(ang - 0.5) * hs, last.y - Math.sin(ang - 0.5) * hs);
    ctx.lineTo(last.x - Math.cos(ang + 0.5) * hs, last.y - Math.sin(ang + 0.5) * hs);
    ctx.closePath();
    ctx.fill();
  }

  // 5. Active battles
  for (const b of G.bt || []) {
    const p = runtime.P(b.p);
    if (!p) continue;
    ctx.fillStyle = `rgba(192, 65, 58, ${(0.28 + pulse * 0.2).toFixed(2)})`;
    ctx.beginPath();
    ctx.arc(p.x, p.y - 16 * invSc, (9 + pulse * 4) * invSc, 0, Math.PI * 2);
    ctx.fill();
    ctx.fillStyle = "#9c2a22";
    ctx.strokeStyle = "#fff6e2";
    ctx.lineWidth = 1.5 * invSc;
    ctx.beginPath();
    ctx.arc(p.x, p.y - 16 * invSc, 6.2 * invSc, 0, Math.PI * 2);
    ctx.fill();
    ctx.stroke();
  }

  // 6. Unit & fleet tokens (world-drawn, screen-constant size, hit-tested)
  const hitMarkers = [];
  const tokenPlacements = [];
  const seenLocs = new Map();
  for (const a of G.armies || []) {
    if (!a.u.length) continue;
    if (!(a.o === meTag || (G.c[a.o] && runtime.friendly?.(meTag, a.o)) || seen.has(a.loc))) continue;
    const p = runtime.P(a.loc);
    if (!p) continue;
    const key = `${a.loc}|${a.o}|${a.naval ? "N" : "L"}`;
    let entry = seenLocs.get(key);
    if (!entry) {
      entry = {
        p,
        o: a.o,
        reb: !!a.reb,
        naval: !!a.naval,
        count: 0,
        moving: !!a.path?.length,
        th: a.th || null,
        ns: a.naval ? (a.sr || runtime.SEAR_OF?.[a.loc] || null) : null
      };
      seenLocs.set(key, entry);
    }
    entry.count += a.u.length;
  }

  const byProvCount = {};
  for (const entry of seenLocs.values()) {
    const idx = (byProvCount[entry.p.id] = (byProvCount[entry.p.id] || 0) + 1) - 1;
    const angle = idx * 2.1;
    const offsetR = idx === 0 ? 0 : 18 * invSc;
    const bob = entry.naval ? Math.sin(animPhase + entry.p.x) * 1.4 * invSc : (entry.moving ? Math.sin(animPhase * 2) * 1.3 * invSc : 0);
    const wx = entry.p.x + Math.cos(angle) * offsetR;
    const wy = entry.p.y + Math.sin(angle) * offsetR + (entry.naval ? 14 * invSc : -12 * invSc) + bob;

    const fillCss = entry.reb ? "#222222" : (G.c[entry.o]?.col || "#7e1928");
    const strokeCss = entry.o === meTag ? "#f6e6b8" : "#1d150a";

    ctx.save();
    ctx.translate(wx, wy);
    ctx.scale(invSc, invSc);
    if (entry.naval) {
      ctx.fillStyle = fillCss;
      ctx.strokeStyle = strokeCss;
      ctx.lineWidth = 1.5;
      ctx.beginPath();
      ctx.moveTo(-14, 2);
      ctx.lineTo(14, 2);
      ctx.lineTo(10, 8);
      ctx.lineTo(-10, 8);
      ctx.closePath();
      ctx.fill();
      ctx.stroke();
      ctx.fillStyle = "#f8f0dc";
      ctx.fillRect(-5, -5, 10, 7);
    } else {
      ctx.fillStyle = fillCss;
      ctx.strokeStyle = strokeCss;
      ctx.lineWidth = 1.6;
      ctx.beginPath();
      ctx.roundRect(-13, -9, 26, 18, 4);
      ctx.fill();
      ctx.stroke();
    }
    ctx.fillStyle = entry.naval ? "#141b26" : "#ffffff";
    ctx.font = "700 10.5px system-ui, -apple-system, sans-serif";
    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    ctx.fillText(String(entry.count), 0, entry.naval ? -1.5 : 0);
    ctx.restore();

    const sx = (wx - v.x) * sc;
    const sy = (wy - v.y) * sc;
    hitMarkers.push({
      x: sx,
      y: sy,
      r: 15,
      o: entry.o,
      pId: entry.p.id,
      naval: entry.naval,
      th: entry.th,
      ns: entry.ns
    });
    tokenPlacements.push([sx - 18, sy - 14, sx + 18, sy + 14]);
  }
  UI._mkbPixi = tokenPlacements;

  // 7. Zoom-tiered decluttered country & province labels
  const nat = v.w >= 580;
  const items = nat
    ? (typeof runtime.labelLayout === "function" ? runtime.labelLayout().map(o => ({ ...o })) : [])
    : (typeof runtime.provLabelItems === "function" ? runtime.provLabelItems() : []);
  items.sort((a, b) => b.pri - a.pri);
  const placed = tokenPlacements.slice();
  let count = 0;
  for (const it of items) {
    const px = Math.max(10, Math.min(15.5, sc * it.k));
    const text = (it.nm || "").length > 18 && !nat ? (it.ab || it.nm) : it.nm;
    const estW = text.length * px * 0.56 + 10;
    const estH = px * 1.35 + 6;
    const cx = (it.x - v.x) * sc;
    const cy = (it.y - v.y) * sc;
    const x0 = cx - estW / 2, x1 = cx + estW / 2, y0 = cy - estH / 2, y1 = cy + estH / 2;
    if (placed.some(q => x0 < q[2] && x1 > q[0] && y0 < q[3] && y1 > q[1])) continue;
    placed.push([x0, y0, x1, y1]);

    ctx.save();
    ctx.translate(it.x, it.y);
    ctx.scale(invSc, invSc);
    ctx.font = `${nat ? "700" : "600"} ${px.toFixed(1)}px ${nat ? "Georgia, serif" : "system-ui, -apple-system, sans-serif"}`;
    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    ctx.lineJoin = "round";
    ctx.lineWidth = 3.5;
    ctx.strokeStyle = dark ? "#141b26" : "#fbf5e6";
    ctx.fillStyle = dark ? "#f6eedc" : "#1d150a";
    ctx.strokeText(text, 0, 0);
    ctx.fillText(text, 0, 0);
    ctx.restore();

    if (++count >= (nat ? 42 : 55)) break;
  }

  ctx.restore();
  return hitMarkers;
}

// Trace only edges shared by provinces with different owners. Coastlines
// and same-owner borders retain the regular province stroke.
export function drawCountryBorders(graphics, provinces, ringsFor, ownerOf, color) {
  const edges = new Map();
  for (const province of provinces) {
    const owner = ownerOf(province.id);
    if (!owner) continue;
    for (const ring of ringsFor(province)) {
      for (let i = 0; i < ring.length; i++) {
        const a = ring[i], b = ring[(i + 1) % ring.length];
        const start = a.join(","), end = b.join(",");
        if (start === end) continue;
        const key = start < end ? start + "|" + end : end + "|" + start;
        const previous = edges.get(key);
        if (previous === undefined) edges.set(key, owner);
        else if (previous && previous !== owner) {
          graphics.moveTo(a[0], a[1]).lineTo(b[0], b[1]);
          edges.set(key, null);
        }
      }
    }
  }
  graphics.stroke({ width: 1.25, color, alpha: 0.78 });
}
