# Real geography for the province map (GIS2, ledger B142)

**Owner decisions (6 Dec 2026, thread 'Add finer coasts and rivers to map'):**
1. Move the province shapes onto real geography, so real 10m coasts and rivers fit exactly.
2. "415 now", then (6 Dec, 13:11 UTC) "Don't decrease Europe and America provinces. Increase the total number to balance": the count is **415**: Europe 150, Americas 60, East and South-East Asia 70, the rest unchanged. The current 184 are kept as the base; no Europe or Americas province is removed.

## 1. Why

- The 184 provinces in `data/world/world.json` are hand-drawn on a stylised projection. Fitting 23 real cities to their province centres gives a Miller fit with a mean error of 16 px and a worst of 44 px on the 3000 px world width (Oslo, Algiers, St Petersburg).
- Real coasts and rivers drawn over those shapes show gaps and overlaps, worst when zoomed in (the stress test goes to about 24x).
- The old shapes stay where they are for the JS reference (frozen, `src/` unchanged).

## 2. What changes and what does not

The 415 count is a game change, not only a map change. B135 set 400 playable provinces for 1.0; the owner raised that to 415 on 6 Dec (B143). Today the sim has 184. So the province list the sim uses has to grow too. That changes sim data, moves the seed-7 hash, and changes how the game plays (more provinces, new neighbours, new population splits). **That part needs the owner's sign-off before it is built** (see section 6).

| Stays the same | Changes |
|---|---|
| The JS game (frozen; answer key), `src/` unchanged | Province **shapes** in the Godot map (ID picture, vector fills and borders) |
| Save format (no compatibility needed, B123) | Map frame: Miller km instead of the stylised 3000 x 1549 box |
| Seed-7 state hash, **until the owner approves the 415 sim split** | Province borders move, so border lines and tap areas move too |

Phases GIS2b-c (geometry only) keep the seed-7 hash unchanged. The hash moves only in the phase where the sim gets the 415 list, and that PR must name the new pin and the owner approval.

## 3. Method (overlap transfer)

1. **Province list and anchors.** `data/geo/anchors.csv`: one row per province (415) with its id, name, a lon/lat point inside its real area, and the evidence. Input is the historical province research (separate thread, asked by the coordinator): 1836 provinces and their borders, and the transfers of 1836-1936. Claude drafts the table; the owner reviews it.
2. **Transfer.** Project each old province polygon with the fitted Miller transform. Cut the Natural Earth 10m land (clipped to lat -60..80) into pieces. Each piece goes to the province whose old shape covers most of it; a piece with no old cover goes to the nearest anchor. Where the research gives a historical border that the old shapes miss, the research line wins. This keeps the historical borders where they were, rather than plain Voronoi cells.
3. **Output.** `data/geo/provinces_real.geojson` in Miller km, with checks: every province is non-empty, all 1836 land is covered, islands listed, and a table of area change per province.
4. **Godot.** `godot/map/bake.py` reads the new shapes: it writes the ID picture (taps stay exact integers, 16-bit ids), `vector.json` and the label anchors. The fit-to-screen zoom is derived again from the new box.
5. **Coast and rivers.** After the shapes, the 10m coastline and the 10m rivers (`ne_10m_rivers_lake_centerlines`) are drawn as line layers, rivers under the labels. Both are Natural Earth (public domain), already in `data/raw/geo/natural_earth` (see `data/raw/geo/SOURCES.md`).

## 4. Ownership over time (transfers)

The research gives who owned each province in each year from 1836 to 1936. Storing it must not change game rules by accident:

- `data/geo/transfers.csv`: one row per change: province id, year, from-owner, to-owner, the event, and a source. Rows are data only.
- No game code reads `transfers.csv` in GIS2. It is a reference for the map and the historical checks.
- Using it in the game (for example, a province changes hands on a historical date) is a rule change. It needs a ticket and the owner's yes first.
- A check in GIS2c: every transfer row names a province that exists in the list, and the owner on each side matches the year's shape.

## 5. Phased PRs (one PR per phase, each `Refs B142`)

| Phase | Work | Game change | Done when |
|---|---|---|---|
| GIS2a | This plan, ledger row B142, ticket #845, sub-ticket #847 | none | coord and ledger checks pass |
| GIS2b | Province list and `data/geo/anchors.csv` for the 415 provinces (Europe 150, Americas 60, East and South-East Asia 70), from the research thread, with evidence; `data/geo/transfers.csv` | none | every province has an anchor inside its real area; owner reviews the list |
| GIS2c | `tools/real_geo.py`: overlap transfer and checks, writes `provinces_real.geojson` | none | rerun gives identical bytes; coverage and area checks pass |
| GIS2d | Sim split: the 415 list in the sim data (`world.json` grows), so the sim and the map use the same ids | **game change** | owner approves the list and the rule change (decision card); new seed-7 pin written in the PR; eight-seed comparison from the `seeds` workflow |
| GIS2e | Owner checkpoint: before and after views of Europe, Italy, India, Africa and the Americas on a phone-size view | none | owner approves the shapes (decision card) |
| GIS2f | Godot bake reads the new shapes; map frame and zoom re-derived | visual only | tap probe passes for all 415; memory within 80.25 MiB static (now about 60.7 MB, will rise with 415; report it) |
| GIS2g | 10m coastline as a line layer under the labels | visual only | owner's A56 check; frame time within the phone budget |
| GIS2h | 10m rivers as a line layer under the labels, major rivers only at closer zoom | visual only | same checks as GIS2g; APK size reported |

## 6. Decisions for the owner

- **Sim split (GIS2d): decided 6 Dec 2026, "Yes, after shapes are approved".** The sim grows from 184 to 415 provinces only after the owner approves the shapes (GIS2e). Population, trade, rail and combat change, and the seed-7 hash moves; that PR names the new pin and the eight-seed comparison.
- **Transfers in the game:** not part of GIS2. Later ticket, owner's yes first.

## 7. Licence and sources

- Natural Earth (public domain): 10m land, lakes, coastline, rivers and lake centerlines. Already recorded in `data/raw/geo/SOURCES.md`.
- Historical borders and transfers: the research thread's sources, one per row in `anchors.csv` and `transfers.csv`. Cliopatria (CC BY 4.0) or OpenHistoricalMap (CC0) only; never GPL data.
- `docs/ASSETS.md` gets a row for each new generated file.

## 8. Risks

- Small provinces may get no land after the transfer; the checks in GIS2c catch them.
- Islands and enclaves (Britain, Ireland, Sicily, Crimea, Suez) need explicit rules, listed in GIS2c.
- Tap areas move with the shapes; tap probes must run again in GIS2f.
- More provinces means more memory for the ID picture and vector; 4096 px width may need a check at 415.
