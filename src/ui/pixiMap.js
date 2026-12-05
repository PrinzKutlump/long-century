import { Application, Container, Graphics, Text } from "pixi.js"; import { createMapViewport } from "./pixiViewport.js"; import { loadAtlasGeometry, withGeometry } from "./atlasGeometry.js";
import { applyFills, buildStaticLayers, createFillLookup, toneOf } from "./pixiPalette.js";
import { createUnitBadges, drawCanvas2DFallback, parseColorCss } from "./pixiMapLayers.js";
import { fleetBadgePositions } from "./fleetBadgePositions.js";

function hexToInt(hex) {
  if (!hex || typeof hex !== "string") return 0xcccccc;
  const clean = hex.trim().replace(/^#/, "");
  if (clean.length === 3) {
    return parseInt([...clean].map(c => c + c).join(""), 16) || 0xcccccc;
  }
  return parseInt(clean.slice(0, 6), 16) || 0xcccccc;
}

function pointInRing(pts, x, y) {
  let inside = false;
  for (let i = 0, j = pts.length - 1; i < pts.length; j = i++) {
    const xi = pts[i][0], yi = pts[i][1];
    const xj = pts[j][0], yj = pts[j][1];
    const intersect = (yi > y) !== (yj > y) && x < ((xj - xi) * (y - yi)) / ((yj - yi) || 1e-9) + xi;
    if (intersect) inside = !inside;
  }
  return inside;
}

function pointInProv(w, x, y, provPts) {
  const rings = provPts(w);
  for (const pts of rings) {
    if (pointInRing(pts, x, y)) return true;
  }
  return false;
}

export function createPixiMapController() {
  let runtime;
  let hostEl = null;
  let canvasEl = null;
  let app = null;
  let usePixi = false;
  let initializing = null;
  let mounting = null;

  let worldRoot = null;
  let oceanGfx = null;
  let coastGfx = null, landLayer = null, borderGfx = null, staticDark = null, lastFillMs = 0;
  const landNodes = new Map();
  const fillOf = createFillLookup(parseColorCss, hexToInt);
  let overlayGfx = null;
  let railGfx = null;
  let moveGfx = null;
  let unitLayer = null;
  let labelLayer = null;

  let hitMarkers = []; // screen-space marker hitboxes { x, y, r, kind, id, label }
  let animPhase = 0;
  let animFrame = null;
  let lastPaint = null;
  let pendingDraw = false;
  let moving = false;
  let frameCount = 0;
  let frameTextCreated = 0;
  let labelCacheKey = "";
  let visibleLabels = 0;
  const labelNodes = [];
  let badges, fleetPosition;
  let fleetLabelKey = "";

  function ensureCanvas(host) {
    hostEl = host;
    if (!canvasEl) {
      canvasEl = document.createElement("canvas");
      canvasEl.setAttribute("data-testid", "atlas-canvas");
      canvasEl.className = "atlas-canvas";
      canvasEl.setAttribute("aria-label", "Interactive historical world atlas");
    }
    if (canvasEl.parentElement !== host) {
      host.prepend(canvasEl);
    }
    return canvasEl;
  }

  async function initRenderer(host) {
    ensureCanvas(host);
    if (app || usePixi) return true;
    if (initializing) return initializing;
    initializing = (async () => {
      await loadAtlasGeometry();
      const rect = host.getBoundingClientRect();
      const w = Math.max(320, Math.round(rect.width || 800));
      const h = Math.max(240, Math.round(rect.height || 600));
      try {
        const instance = new Application();
        await instance.init({
          canvas: canvasEl,
          width: w,
          height: h,
          backgroundAlpha: 0,
          antialias: true,
          autoDensity: true,
          resolution: Math.min(window.devicePixelRatio || 1, 2),
          preference: "webgl",
          autoStart: false
        });
        app = instance;
        worldRoot = new Container();
        oceanGfx = new Graphics();
        coastGfx = new Graphics();
        landLayer = new Container();
        borderGfx = new Graphics();
        overlayGfx = new Graphics();
        railGfx = new Graphics();
        moveGfx = new Graphics();
        unitLayer = new Container();
        labelLayer = new Container();
        badges = createUnitBadges(unitLayer);

        worldRoot.addChild(oceanGfx, coastGfx, landLayer, borderGfx, overlayGfx, railGfx, moveGfx, unitLayer, labelLayer);
        app.stage.addChild(worldRoot);
        usePixi = true;
        return true;
      } catch {
        usePixi = false;
        app = null;
        return false;
      }
    })();

    return initializing;
  }

  let viewportCtl = null, viewportHost = null;
  function ensureViewport() {
    if (!usePixi || !app || !hostEl || (viewportCtl && viewportHost === hostEl)) return;
    viewportCtl?.destroy();
    viewportHost = hostEl;
    const interactions = Object.create(runtime, {onMapTap: {value: tapPixiMap}});
    viewportCtl = createMapViewport(app, hostEl, interactions);
  }
  function mapVisible() {
    return !document.hidden && hostEl?.isConnected && canvasEl?.isConnected && runtime?.UI?.tab === "map";
  }

  function scheduleFrame() {
    if (animFrame === null && mapVisible()) animFrame = requestAnimationFrame(paintFrame);
  }

  function paintFrame(now) {
    animFrame = null;
    if (!mapVisible()) {
      lastPaint = null;
      return;
    }
    const elapsed = lastPaint === null ? 0 : now - lastPaint;
    if (pendingDraw || elapsed >= 90) {
      animPhase = (animPhase + Math.min(elapsed, 90) * 0.14 / 90) % (Math.PI * 2);
      lastPaint = now;
      pendingDraw = false;
      renderDynamicOverlayAndStage();
    }
    if (moving) scheduleFrame();
    else lastPaint = null;
  }

  function syncView() {
    pendingDraw = true;
    scheduleFrame();
  }

  document.addEventListener("visibilitychange", () => {
    if (mapVisible()) syncView();
  });

  function resizeToHost() {
    if (!hostEl || !canvasEl) return { w: 800, h: 600 };
    const r = hostEl.getBoundingClientRect();
    const w = Math.max(1, Math.round(r.width));
    const h = Math.max(1, Math.round(r.height));
    if (app && usePixi && (app.screen.width !== w || app.screen.height !== h)) {
      app.renderer.resize(w, h);
    } else if (!usePixi) {
      const dpr = Math.min(window.devicePixelRatio || 1, 2);
      if (canvasEl.width !== w * dpr || canvasEl.height !== h * dpr) {
        canvasEl.width = w * dpr;
        canvasEl.height = h * dpr;
      }
      canvasEl.style.width = w + "px";
      canvasEl.style.height = h + "px";
    }
    return { w, h };
  }

  function buildProvinceGeometry() {
    if (!usePixi || !overlayGfx || !railGfx) return;
    const G = runtime.G;
    const UI = runtime.UI;
    const WORLD = runtime.WORLD;
    if (!G || !WORLD) return;

    const dark = document.documentElement.dataset.theme === "dark" ||
      (!document.documentElement.dataset.theme && matchMedia?.("(prefers-color-scheme: dark)")?.matches);
    const tone = toneOf(dark);
    if (staticDark !== dark || !landNodes.size) {
      buildStaticLayers({ Graphics, WORLD, dark, ringsOf: (w) => (runtime.provPts ? runtime.provPts(w) : []), oceanGfx, coastGfx, landLayer, borderGfx, landNodes });
      staticDark = dark;
    }
    overlayGfx.clear();
    railGfx.clear();
    const bmOn = typeof runtime.bmOn === "function" && runtime.bmOn();
    const bmSel = new Set(UI?.bm?.sel || []);
    // Mode change: tint writes only (FE11). Meshes stay as built.
    lastFillMs = applyFills({ landNodes, WORLD, G, P: runtime.P, provColor: runtime.provColor, fillOf, bmOn });

    for (const w of WORLD.provs) {
      const p = runtime.P ? runtime.P(w.id) : G.prov?.[w.id];
      if (!p) continue;
      if (!(UI?.sel === p.id || (!!p.ctl && p.ctl !== p.o) || bmSel.has(p.id))) continue;
      const rings = runtime.provPts ? runtime.provPts(w) : [];
      // Occupied or selected or build-mode highlights
      const isSel = UI?.sel === p.id;
      const isOcc = !!p.ctl && p.ctl !== p.o;
      const isBm = bmSel.has(p.id);
      if (isSel || isOcc || isBm) {
        for (const pts of rings) if (pts.length >= 3) overlayGfx.poly(pts.flat(), true);
        if (isBm) {
          overlayGfx.fill({ color: 0x9c2a22, alpha: 0.35 });
          overlayGfx.stroke({ width: 2.2, color: 0x1d150a, alpha: 0.95 });
        } else if (isSel) {
          overlayGfx.fill({ color: 0xf6e6b8, alpha: 0.22 });
          overlayGfx.stroke({ width: 2.3, color: dark ? 0xf2e5c7 : 0x1f1409, alpha: 0.96 });
        } else if (isOcc) {
          const occCol = p.ctl === "REB" ? 0x1e1e1e : hexToInt(G.c[p.ctl]?.col || "#9c2a22");
          overlayGfx.fill({ color: occCol, alpha: 0.22 });
          overlayGfx.stroke({ width: 1.4, color: occCol, alpha: 0.85 });
        }
      }
    }

    // Railway lines & industrial markers
    const drawnPairs = new Set();
    for (const p of G.plist) {
      if (!p.rail || p.rail <= 0) continue;
      for (const nid of runtime.ADJ?.[p.id] || []) {
        const key = p.id < nid ? p.id + "|" + nid : nid + "|" + p.id;
        if (drawnPairs.has(key)) continue;
        const q = runtime.P(nid);
        if (!q || !q.rail) continue;
        drawnPairs.add(key);
        railGfx.moveTo(p.x, p.y).lineTo(q.x, q.y);
      }
    }
    railGfx.stroke({ width: 1.1, color: tone.rail, alpha: 0.4 }); // WOW1: railways drawn as fine dark lines, not bold blue

    // Little building/factory indicators on provinces with industry/forts
    for (const p of G.plist) {
      if (!p.o || p.waste) continue;
      const facLv = (p.factories || []).reduce((s, f) => s + (f.lv || 0), 0);
      if (facLv > 0) {
        railGfx.rect(p.x - 3.5, p.y + 4, 7, 4.5).fill({ color: 0x5a3d1e, alpha: 0.78 });
      }
      if ((p.fort || 0) > 0) {
        railGfx.poly([p.x + 5, p.y + 5, p.x + 8, p.y + 2, p.x + 11, p.y + 5, p.x + 11, p.y + 9, p.x + 5, p.y + 9], true)
          .fill({ color: 0x6a5535, alpha: 0.78 });
      }
    }
  }

  function renderDynamicOverlayAndStage() {
    const G = runtime.G;
    const UI = runtime.UI;
    const WORLD = runtime.WORLD;
    if (!G || !UI || !UI.view || !WORLD || !hostEl) return;

    const { w: cw, h: chh } = resizeToHost();
    ensureViewport(); viewportCtl?.push(cw, chh);
    const v = UI.view;
    const sc = cw / Math.max(1, v.w);

    frameCount++;
    frameTextCreated = 0;
    if (usePixi && app && worldRoot) {
      worldRoot.position.set(-v.x * sc, -v.y * sc);
      worldRoot.scale.set(sc, sc);
      drawDynamicMovesAndUnits(sc);
      updatePixiLabels(sc);
      app.render();
    } else {
      hitMarkers = drawCanvas2DFallback(canvasEl, runtime, sc, animPhase) || [];
      moving = true;
    }
  }
  function drawDynamicMovesAndUnits(sc) {
    if (!moveGfx || !unitLayer) return;
    const G = runtime.G;
    const UI = runtime.UI;
    const seen = typeof runtime.seenSet === "function" ? runtime.seenSet() : new Set();
    const meTag = G.player;

    moveGfx.clear();
    moving = false;
    hitMarkers = [];

    const invSc = 1 / Math.max(0.25, sc);
    const pulse = 0.5 + 0.5 * Math.sin(animPhase);

    // Marching army & navy arrows
    for (const a of G.armies || []) {
      if (!a.u.length || !a.path?.length) continue;
      if (!(a.o === meTag || (G.c[a.o] && runtime.friendly?.(meTag, a.o)) || seen.has(a.loc))) continue;
      const pts = [a.loc].concat(a.path.slice(0, 6)).map(id => runtime.P(id)).filter(Boolean);
      if (pts.length < 2) continue;
      moving = true;

      const colInt = a.reb ? 0x222222 : hexToInt(G.c[a.o]?.col || "#9c2a22");
      const last = pts[pts.length - 1];
      const prev = pts[pts.length - 2];
      const ang = Math.atan2(last.y - prev.y, last.x - prev.x);

      // Dashed / glowing march path
      for (let i = 0; i < pts.length - 1; i++) {
        const A = pts[i], B = pts[i + 1];
        const segLen = Math.hypot(B.x - A.x, B.y - A.y) || 1;
        const steps = Math.max(2, Math.floor(segLen / (8 * invSc)));
        for (let k = 0; k < steps; k += 2) {
          const t0 = Math.min(1, (k + (animPhase * 0.25) % 2) / steps);
          const t1 = Math.min(1, t0 + 0.55 / steps);
          if (t1 <= t0) continue;
          moveGfx.moveTo(A.x + (B.x - A.x) * t0, A.y + (B.y - A.y) * t0)
            .lineTo(A.x + (B.x - A.x) * t1, A.y + (B.y - A.y) * t1);
        }
      }
      moveGfx.stroke({ width: 2.6 * invSc, color: colInt, alpha: 0.92 });

      // Arrowhead
      const headSize = 7 * invSc;
      moveGfx.poly([
        last.x, last.y,
        last.x - Math.cos(ang - 0.5) * headSize, last.y - Math.sin(ang - 0.5) * headSize,
        last.x - Math.cos(ang + 0.5) * headSize, last.y - Math.sin(ang + 0.5) * headSize
      ], true).fill({ color: colInt, alpha: 0.95 });
    }

    // Active & recent battles with pulsing aura
    const btList = (G.bt || []).map(r => ({ p: r.p, active: true, m: r.m }));
    for (const b of btList) {
      const p = runtime.P(b.p);
      if (!p) continue;
      moving = true;
      const rPx = (9 + pulse * 4) * invSc;
      moveGfx.circle(p.x, p.y - 16 * invSc, rPx).fill({ color: 0xc0413a, alpha: 0.28 + pulse * 0.2 });
      moveGfx.circle(p.x, p.y - 16 * invSc, 6.5 * invSc)
        .fill({ color: 0x9c2a22, alpha: 0.98 })
        .stroke({ width: 1.5 * invSc, color: 0xfff6e2, alpha: 0.95 });
    }

    // Theatre / army tokens & naval fleet tokens (screen-scaled cleanly so they don't bloat or stack)
    const tokenPlacements = [];
    const seenLocs = new Map();

    // Group visible armies by province/sea zone & owner for crisp non-cluttered markers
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

    const byProvCount = {}, fleetsByPort = {}, fleetAnchors = [];
    for (const [key, entry] of seenLocs) {
      if (!entry.naval) continue;
      fleetPosition ??= fleetBadgePositions(runtime.WORLD, runtime.provPts, pointInRing);
      const slot = fleetsByPort[entry.p.id] ?? 0;
      fleetsByPort[entry.p.id] = slot + 1;
      entry.anchor = fleetPosition(entry.p, slot, invSc);
      if (!entry.anchor) seenLocs.delete(key);
    }
    badges.begin(seenLocs);
    for (const [key, entry] of seenLocs) {
      let wx, wy;
      if (entry.naval) {
        ({ x: wx, y: wy } = entry.anchor);
        fleetAnchors.push([wx, wy]);
      } else {
        const idx = (byProvCount[entry.p.id] = (byProvCount[entry.p.id] || 0) + 1) - 1;
        const angle = idx * 2.1;
        const offsetR = idx === 0 ? 0 : 18 * invSc;
        const bob = entry.moving ? Math.sin(animPhase * 2) * 1.3 * invSc : 0;
        wx = entry.p.x + Math.cos(angle) * offsetR;
        wy = entry.p.y + Math.sin(angle) * offsetR - 12 * invSc + bob;
      }

      const fillCol = entry.reb ? 0x222222 : hexToInt(G.c[entry.o]?.col || "#7e1928");
      const strokeCol = entry.o === meTag ? 0xf6e6b8 : 0x1d150a;
      frameTextCreated += badges.place(key, entry, wx, wy, invSc, fillCol, strokeCol);

      const sx = (wx - UI.view.x) * sc;
      const sy = (wy - UI.view.y) * sc;
      const rHit = entry.naval ? 22 : 15;
      hitMarkers.push({
        x: sx,
        y: sy,
        r: rHit,
        o: entry.o,
        pId: entry.p.id,
        naval: entry.naval,
        th: entry.th,
        ns: entry.ns
      });
      const padding = entry.naval ? 8 : 0;
      tokenPlacements.push([sx - 18 - padding, sy - 14 - padding, sx + 18 + padding, sy + 14 + padding]);
    }
    UI._mkbPixi = tokenPlacements;
    fleetLabelKey = fleetAnchors.join("|");
  }
  function updatePixiLabels(sc) {
    if (!labelLayer || !runtime.G || !runtime.UI) return;
    const UI = runtime.UI;
    const G = runtime.G;
    const nat = UI.view.w >= 580;
    const band = Math.round(Math.log(Math.max(0.1, sc)) / Math.log(1.18));
    const dark = document.documentElement.dataset.theme === "dark" ||
      (!document.documentElement.dataset.theme && matchMedia?.("(prefers-color-scheme: dark)")?.matches);
    const key = `${nat ? "N" : "P"}|${band}|${G.player || ""}|${dark}|${fleetLabelKey}`;

    const invSc = 1 / Math.max(0.25, sc);

    if (labelCacheKey !== key) {
      labelCacheKey = key;
      const previousVisible = visibleLabels;
      visibleLabels = 0;

      const items = nat
        ? (typeof runtime.labelLayout === "function" ? runtime.labelLayout().map(o => ({ ...o })) : [])
        : (typeof runtime.provLabelItems === "function" ? runtime.provLabelItems() : []);
      items.sort((a, b) => b.pri - a.pri);

      const placed = (UI._mkbPixi || []).slice();
      for (const it of items) {
        const px = Math.max(10, Math.min(15.5, sc * it.k));
        const text = (it.nm || "").length > 18 && !nat ? (it.ab || it.nm) : it.nm;
        const estW = text.length * px * 0.56 + 10;
        const estH = px * 1.35 + 6;
        const cx = (it.x - UI.view.x) * sc;
        const cy = (it.y - UI.view.y) * sc;

        // Avoid unit badges and already-placed labels cleanly
        const x0 = cx - estW / 2, x1 = cx + estW / 2, y0 = cy - estH / 2, y1 = cy + estH / 2;
        if (placed.some(q => x0 < q[2] && x1 > q[0] && y0 < q[3] && y1 > q[1])) continue;
        placed.push([x0, y0, x1, y1]);

        let txt = labelNodes[visibleLabels++];
        if (!txt) {
          txt = new Text({ text: "" });
          txt.anchor.set(0.5);
          labelLayer.addChild(txt);
          labelNodes.push(txt);
          frameTextCreated++;
        }
        if (txt.text !== text) txt.text = text;
        const styleKey = `${nat}|${dark}|${px}`;
        if (txt.atlasStyle !== styleKey) {
          txt.style = {
            fontFamily: nat ? "Georgia, serif" : "system-ui, -apple-system, sans-serif",
            fontSize: px,
            fontWeight: nat ? "700" : "600",
            fill: dark ? 0xf6eedc : 0x1d150a,
            stroke: { color: dark ? 0x141b26 : 0xfbf5e6, width: 3.5, join: "round" },
            letterSpacing: nat ? 1.1 : 0.2
          };
          txt.atlasStyle = styleKey;
        }
        txt.position.set(it.x, it.y);
        txt.visible = true;
        if (visibleLabels >= (nat ? 42 : 55)) break;
      }
      for (let i = visibleLabels; i < previousVisible; i++) labelNodes[i].visible = false;
    }
    for (let i = 0; i < visibleLabels; i++) labelNodes[i].scale.set(invSc, invSc);
  }
  function tapPixiMap(cx, cy) {
    if (!runtime.bmOn?.()) {
      const {left, top} = hostEl.getBoundingClientRect();
      const fleet = hitMarkers.find(m => m.naval && m.ns && m.o === runtime.G.player
        && Math.hypot(cx - left - m.x, cy - top - m.y) <= m.r);
      if (fleet) return runtime.navSheet(fleet.ns);
    }
    return runtime.onMapTap?.(cx, cy);
  }
  function pickAtScreen(cx, cy) {
    const r = hostEl?.getBoundingClientRect();
    const UI = runtime.UI;
    const WORLD = runtime.WORLD;
    if (!r || !UI?.view || !WORLD) return null;
    const lx = cx - r.left;
    const ly = cy - r.top;

    // First check unit/navy/theatre markers
    for (const m of hitMarkers) {
      if (Math.hypot(lx - m.x, ly - m.y) <= m.r) {
        if (m.th && runtime.ACT?.thsheet && m.o === runtime.G.player) {
          return { kind: "theatre", th: m.th, pId: m.pId };
        }
        if (m.naval && m.ns && runtime.navSheet && m.o === runtime.G.player) {
          return { kind: "navy", ns: m.ns, pId: m.pId };
        }
        return { kind: "province", pId: m.pId };
      }
    }

    const sc = r.width / Math.max(1, UI.view.w);
    const wx = UI.view.x + lx / sc;
    const wy = UI.view.y + ly / sc;

    // Exact polygon hit
    for (const w of WORLD.provs) {
      const b = typeof runtime.bbOf === "function" ? runtime.bbOf(w.id) : null;
      if (b && (wx < b[0] || wx > b[2] || wy < b[1] || wy > b[3])) continue;
      if (pointInProv(w, wx, wy, runtime.provPts)) {
        return { kind: "province", pId: w.id };
      }
    }

    // Nearest edge fallback within 20 screen px for tiny islands/cantons
    let bestId = null;
    let bestDist = 20 / sc;
    if (typeof runtime.edgeDist === "function") {
      for (const w of WORLD.provs) {
        const b = runtime.bbOf(w.id);
        if (wx < b[0] - bestDist || wx > b[2] + bestDist || wy < b[1] - bestDist || wy > b[3] + bestDist) continue;
        const d = runtime.edgeDist(w, wx, wy);
        if (d < bestDist) {
          bestDist = d;
          bestId = w.id;
        }
      }
    }
    return bestId ? { kind: "province", pId: bestId } : null;
  }

  return {
    mount(host, bindings) {
      runtime = withGeometry(bindings);
      ensureCanvas(host);
      if (!mounting) {
        mounting = initRenderer(host).then(ready => {
          if (!ready || !hostEl || canvasEl.parentElement !== hostEl) return false;
          buildProvinceGeometry();
          syncView();
          return true;
        }).finally(() => { mounting = null; });
      }
      return mounting;
    },
    unmount() {
      hostEl?.classList.remove("has-pixi");
      viewportCtl?.destroy(); viewportCtl = viewportHost = null;
      canvasEl?.remove();
      hostEl = null;
      if (animFrame !== null) cancelAnimationFrame(animFrame);
      animFrame = lastPaint = null;
    },
    redrawGeometry() {
      labelCacheKey = "";
      if (!hostEl) return;
      if (!usePixi && !initializing) {
        initRenderer(hostEl).then(() => {
          buildProvinceGeometry();
          syncView();
        });
        return;
      }
      buildProvinceGeometry();
      syncView();
    },
    syncView,
    frameStats: () => ({ fillMs: lastFillMs, frames: frameCount, textCreated: frameTextCreated, badges: badges?.size() || 0 }),
    invalidateLabels() {
      labelCacheKey = "";
      syncView();
    },
    pickAtScreen,
    isActive: () => !!hostEl?.classList.contains("has-pixi") && !!canvasEl?.isConnected
  };
}
