# Devlog Review: "Anatomy of a Grand Strategy Game" (squashfold)

Ticket: #791 · Ledger: B125 · Owner ask: #729 (5 Dec 2026)

Sources reviewed:
- **Devlog #1:** Charlie Prince (`squashfold`, May 2024) — *Anatomy of a Grand Strategy Game in Godot*
  (`https://medium.com/@squashfold/anatomy-of-a-grand-strategy-game-devlog-1-3962ba395ae4`)
- **Devlog #2:** Charlie Prince (`squashfold`, 2024) — *Converting a 2D scene to 3D in Godot*
  (`https://medium.com/@squashfold/converting-a-2d-scene-to-3d-in-godot-grand-strategy-devlog-2-b61fbe90d73d`)

---

## Summary of the Devlog

The two-part series documents building a grand strategy map foundation from scratch in Godot 4:

1. **Devlog #1 (Map Foundation & Data Model):**
   - Uses a colour-coded region map image where each province/region has a unique RGB colour.
   - Scans pixels to extract region shapes; a pixel is only counted if at least 4 of its 8 neighbours share the same colour, filtering out anti-aliased/blurry border pixels.
   - Organizes world data in a three-tier hierarchy (`region -> state -> country`) stored in JSON-style text files.
   - Includes a country view, a state view, and a built-in editor that lets you click a region to reassign it to another state and save/load JSON.
   - Does not cover economy, warfare, diplomacy, or AI.

2. **Devlog #2 (2D to 3D Map Conversion):**
   - Converts the 2D scene (`Node2D`) to a 3D scene (`Node3D`) in Godot 4.
   - Places the map texture on a `Sprite3D` and extrudes/builds interactive 3D region geometry and picking using `CSGPolygon3D` / `CollisionPolygon3D`.

---

## Ideas Evaluated for The Long Century

All gameplay or architectural ideas below are **proposals only** (no changes applied). Two ideas from this series were already approved by the owner on 6 Dec 2026 (#729): **#815 (MAPED1)** and **#816 (STATE1)**.

### 1. Three-tier map hierarchy (`province -> state -> nation`)
- **Affected system:** `map`, `economy`, `politics`
- **What it is:** Group individual provinces into multi-province states (with split-state ownership), and states into nations, matching Victoria 2/3.
- **Pro:** Enables state-level factories, buildings, administration, and realistic treaty/peace-conference splits instead of single-province-only handling.
- **Con:** Touches economy, population, and save/export schemas; requires careful migration so C# simulation parity is preserved.
- **Rough cost:** Medium–High (2–3 weeks after Gate 2 parity).
- **Status:** Owner picked on 6 Dec 2026 as **#816 (`STATE1`)**, scheduled after Godot parity.

### 2. In-engine developer map editor (paint owner/state, export CSV/JSON)
- **Affected system:** `map`, `UI`
- **What it is:** A dev-only Godot scene where clicking provinces reassigns their owner or state and exports clean `provinces.csv` / JSON data.
- **Pro:** Eliminates manual CSV/JSON editing errors when expanding from 184 to ~415 provinces (#862) or fixing historical borders.
- **Con:** Dev-only tool; must not ship in release builds or drift from the GIS pipeline (`gis1/`).
- **Rough cost:** Low–Medium (3–5 days).
- **Status:** Owner picked on 6 Dec 2026 as **#815 (`MAPED1`)**, scheduled after `GD4` (#737).

### 3. Neighbour-filtered pixel scan for province mask cleanup
- **Affected system:** `map`
- **What it is:** When baking province masks from raster images, reject stray anti-aliased edge pixels unless at least 4 of 8 neighbours match the region colour.
- **Pro:** Prevents 1-pixel speckles and false border adjacency along coastlines or hand-drawn borders.
- **Con:** Our Godot map already uses a deterministic 16-bit province-ID texture (`R + G*256` with `texelFetch`) and `gis1/` bake scripts, so this is only useful as an offline bake-time sanity check, not at runtime.
- **Rough cost:** Low (0.5–1 day in `godot/map/bake*.py`).
- **Status:** Open for owner choice.

### 4. Extruded 3D region meshes (`CSGPolygon3D` / `CollisionPolygon3D`) vs flat 2D/3D plane
- **Affected system:** `map`, `UI`
- **What it is:** Represent each province as an extruded 3D polygon with `CollisionPolygon3D` raycast picking instead of a flat textured plane with a province-ID shader.
- **Pro:** Gives true 3D terrain elevation steps and built-in Godot 3D raycast picking without custom shader math.
- **Con:** 400+ `CSGPolygon3D` nodes are much heavier on mobile GPUs (Galaxy A56 30–60 fps target) than a single-draw-call province-ID shader (`GD3` + `GD4` tilt camera).
- **Rough cost:** High (replaces `GD3` shader architecture; risks Gate 1 A56 performance budget).
- **Status:** Open for owner choice (not recommended over the existing `GD3` shader + tilted camera plan).

### 5. Distinct map modes ("Country view" vs "State view")
- **Affected system:** `UI`, `map`
- **What it is:** Dedicated quick-toggle map modes for Political (nations) and State/Region boundaries, with consistent colour-coding.
- **Pro:** Makes state-level management and peace-deal borders immediately readable on mobile screens.
- **Con:** Adds one more map-mode toggle button to the landscape HUD (`915x412` / `640x360` budget).
- **Rough cost:** Low (1–2 days once `GD4` and `STATE1` exist).
- **Status:** Open for owner choice.
