import { Viewport } from "pixi-viewport";
import { Rectangle } from "pixi.js";

/*
 * MAPFEEL1 (#373): drag with inertia, pinch, wheel, double tap and soft edges from pixi-viewport (MIT).
 * The Viewport is a headless gesture engine: it draws nothing. UI.view (x, y, w, h in world units)
 * stays the single source the game reads. The viewport writes UI.view on "moved" and "zoomed";
 * push() copies UI.view back when game code changed it (centerOn, zoom buttons, resize).
 *
 * rt (the Atlas bindings): UI, WORLD, onViewChange(), onMapTap(clientX, clientY), onMapGesture().
 */
const TAP_PX = 8, DOUBLE_MS = 300, DOUBLE_PX = 30, STEP = 1.8, EASE_MS = 150;

export function createMapViewport(app, host, rt) {
  const W = rt.WORLD;
  const cfg = {
    get view() { return rt.UI.view; }, world: { w: W.w, h: W.h }, limits: { minW: 140, maxW: W.w * 1.1 },
    onChange: () => rt.onViewChange?.(), onTap: (x, y) => rt.onMapTap?.(x, y), onGesture: () => rt.onMapGesture?.()
  };
  const ev = app.renderer.events;
  // pixi maps pointer positions with domElement.width, which a div does not have: map to host CSS pixels.
  ev.mapPositionToPoint = (pt, x, y) => {
    const r = host.getBoundingClientRect();
    pt.x = x - r.left;
    pt.y = y - r.top;
  };
  ev.setTargetElement(host);

  const vp = new Viewport({
    screenWidth: 1, screenHeight: 1, worldWidth: cfg.world.w, worldHeight: cfg.world.h,
    events: ev, threshold: TAP_PX, passiveWheel: false, ignoreWheelFromOtherElements: false,
    stopPropagation: false, allowPreserveDragOutside: true, forceHitArea: new Rectangle(-1e5, -1e5, 2e5, 2e5)
  });
  vp.drag({ wheel: false }).pinch().wheel({ percent: 0.18, smooth: 6 })
    .decelerate({ friction: 0.93, minSpeed: 0.02 })
    .bounce({ sides: "all", friction: 0.5, time: 150, underflow: "center" })
    .clampZoom({ minScale: 0.01, maxScale: 100 });
  app.stage.addChild(vp);

  let cw = 0, ch = 0, fromVp = false, lastTap = null;
  const seen = { x: NaN, y: NaN, w: NaN };
  const mark = () => { const v = cfg.view; seen.x = v.x; seen.y = v.y; seen.w = v.w; };
  const external = () => { const v = cfg.view; return v.x !== seen.x || v.y !== seen.y || v.w !== seen.w; };

  function pull() {
    if (!cw) return;
    if (external()) { push(cw, ch); return; }
    const v = cfg.view, sc = vp.scale.x;
    v.w = cw / sc; v.h = ch / sc; v.x = -vp.x / sc; v.y = -vp.y / sc;
    fromVp = true;
    try { cfg.onChange(); } finally { fromVp = false; }
    mark();
  }
  vp.on("moved", pull);
  vp.on("zoomed", pull);
  vp.on("drag-start", () => cfg.onGesture());
  vp.on("pinch-start", () => cfg.onGesture());

  function zoomAt(p) {
    const s = vp.scale.x, s2 = Math.min(s * STEP, cw / cfg.limits.minW);
    if (s2 <= s * 1.001) return;
    const wp = vp.toWorld(p), c = vp.center, k = s / s2;
    vp.animate({ time: EASE_MS, scale: s2, position: { x: wp.x + (c.x - wp.x) * k, y: wp.y + (c.y - wp.y) * k }, ease: "easeOutQuad", removeOnInterrupt: true });
  }

  vp.on("clicked", e => {
    if (external()) push(cw, ch);
    const t = performance.now(), p = e.screen;
    if (lastTap && t - lastTap.t < DOUBLE_MS && Math.hypot(p.x - lastTap.x, p.y - lastTap.y) < DOUBLE_PX) {
      lastTap = null;
      cfg.onTap(e.event.clientX, e.event.clientY);
      zoomAt(p);
      return;
    }
    lastTap = { t, x: p.x, y: p.y };
    cfg.onTap(e.event.clientX, e.event.clientY);
  });

  // Copy UI.view into the viewport when something other than a gesture changed it.
  function push(w, h) {
    if (w !== cw || h !== ch) {
      cw = w; ch = h;
      vp.resize(w, h, cfg.world.w, cfg.world.h);
      vp.clampZoom({ minScale: w / cfg.limits.maxW, maxScale: w / cfg.limits.minW });
    }
    if (fromVp) return;
    mark();
    const v = cfg.view, sc = w / v.w, px = -v.x * sc, py = -v.y * sc;
    if (Math.abs(vp.scale.x - sc) < 1e-6 && Math.abs(vp.x - px) < 0.01 && Math.abs(vp.y - py) < 0.01) return;
    vp.scale.set(sc);
    vp.position.set(px, py);
    vp.plugins.get("decelerate")?.reset();
    vp.plugins.remove("animate");
  }

  return { vp, push, destroy() { ev.setTargetElement(app.canvas); vp.destroy(); } };
}
