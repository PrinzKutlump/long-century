# Real geography for the province map (GIS2, ledger B142)

**Owner decision (6 Dec 2026, decision card in thread 'Add finer coasts and rivers to map'):** move the province shapes onto real geography, so real 10m coasts and rivers fit exactly.

## 1. Why

- The 184 provinces in `data/world/world.json` are hand-drawn on a stylised projection. Fitting 23 real cities to their province centres gives a Miller fit with a mean error of 16 px and a worst of 44 px on the 3000 px world width (Oslo, Algiers, St Petersburg).
- Real coasts and rivers drawn over those shapes show gaps and overlaps, worst when zoomed in (the stress test goes to about 24x).
- The old shapes stay where they are for the JS reference (frozen, `src/` unchanged).

## 2. What changes and what does not

| Stays the same | Changes |
|---|---|
| Province ids, names, adjacency, owners, population, sea flags, every sim field in `world.json` | Province **shapes**: the polygons in the Godot map (ID picture, vector fills and borders) |
| Seed-7 state hash (`tools/state_dump.mjs`, pin in `docs/PARITY.md`) | Map frame: Miller km instead of the stylised 3000 x 1549 box |
| The JS game (frozen; answer key) | Province borders move, so some border lines and tap areas move too |
| Save format (no compatibility needed, B123) | Label anchors for provinces, from the new shapes |

Every GIS PR states its seed-7 hash before and after. Expected: unchanged in every PR, since no sim data changes. A change in the hash stops the PR until explained.

## 3. Method (overlap transfer)

1. **Anchors.** `data/geo/anchors.csv`: one row per province with its id, a lon/lat point inside its real area (main city of 1836), and the evidence. Claude drafts it; the owner reviews the list.
2. **Transfer.** Project each old province polygon with the fitted Miller transform. Cut the Natural Earth 10m land (clipped to lat -60..80) into pieces. Each piece goes to the province whose old shape covers most of it; a piece with no old cover goes to the nearest anchor. This keeps the historical borders roughly where they were, instead of plain Voronoi cells.
3. **Output.** `data/geo/provinces_real.geojson` in Miller km, with checks: every province is non-empty, all 1836 land is covered, islands listed, and a table of area change per province.
4. **Godot.** `godot/map/bake.py` reads the new shapes: it writes the ID picture (taps stay exact integers, 16-bit ids), `vector.json` and the label anchors. The fit-to-screen zoom is derived again from the new box.
5. **Coast and rivers.** After the shapes, the 10m coastline and the 10m rivers (`ne_10m_rivers_lake_centerlines`) are drawn as line layers, rivers under the labels. Both are Natural Earth (public domain), already in `data/raw/geo/natural_earth` (see `data/raw/geo/SOURCES.md`).

## 4. Phased PRs (one PR per phase, each `Refs B142`)

| Phase | Work | Game change | Done when |
|---|---|---|---|
| GIS2a | This plan, ledger row B142, ticket | none | coord and ledger checks pass |
| GIS2b | `data/geo/anchors.csv` for the 184 provinces with evidence | none | every province has one anchor inside its real area; owner reviews the list |
| GIS2c | `tools/real_geo.py`: overlap transfer and checks, writes `provinces_real.geojson` | none | rerun gives identical bytes; coverage and area checks pass |
| GIS2d | Owner checkpoint: before and after views of Europe, Italy, India, Africa and the Americas on a phone-size view | none | owner approves the shapes (decision card) |
| GIS2e | Godot bake reads the new shapes; map frame and zoom re-derived | visual only | seed-7 hash unchanged; tap probe passes for 184 provinces; memory within 80.25 MiB static (now about 60.7 MB) |
| GIS2f | 10m coastline as a line layer under the labels | visual only | owner's A56 check; frame time within the phone budget |
| GIS2g | 10m rivers as a line layer under the labels, major rivers only at closer zoom | visual only | same checks as GIS2f; APK size reported |

## 5. Scope note: 184 now, 400 later

The owner's words say "400+ province shapes". Today's map has 184. B135 keeps 400 playable provinces for 1.0. This plan redraws the 184 once, on real geography. The 400 are cut later with the same pipeline, so the 184 shapes are not drawn twice by hand.

## 6. Licence and sources

- Natural Earth (public domain): 10m land, lakes, coastline, rivers and lake centerlines. Already recorded in `data/raw/geo/SOURCES.md`.
- Anchor evidence: the main city of each province in 1836; source per row in `anchors.csv`.
- `docs/ASSETS.md` gets a row for each new generated file in GIS2c and GIS2f/g.

## 7. Risks

- Small provinces may get no land after the transfer; the checks in GIS2c catch them.
- Islands and enclaves (Britain, Ireland, Sicily, Crimea, Suez) need explicit rules, listed in GIS2c.
- Tap areas move with the shapes; tap probes must run again in GIS2e.
