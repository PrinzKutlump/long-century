# Map fill plan: empty land and the 415 shapes (20 Dec 2026)

Owner pressed "Add big blank regions" on the 415-map decision card. Review inputs: map-review-415 (NOTE-map-review-415.md, problem-spots.json). Ledger rows B422 to B426.

**Count change.** The province count goes from 415 to **428** (415 plus 13 filler provinces below). Every place that quotes 415 must change in the same work (see "Where 415 is quoted"). This is a sim change, so it stays with the existing sim tickets (#1440 to #1443), which move to 428.

## 1. Filler provinces (B422)

About 39% of land has no province. These 13 rows fill the largest gaps. Anchor points are rough; B422 checks each one with `geo/checks/check_anchors_on_land.py` and moves it onto land if needed. Extents are for the planner's description; the real shape comes from the cut in B423 and the gate in B425.

| id | Name | Rough extent | Anchor (lon, lat) | Terrain |
|---|---|---|---|---|
| NCA | Northern Canada (Nunavut and Arctic islands) | north of about 60N, west of Hudson Bay | -95, 68 | inhospitable |
| WCA | Western Canada North (NWT, Yukon) | 60N to 70N, west of 105W | -125, 64 | inhospitable |
| ALA | Alaska | the state of Alaska | -152, 64 | inhospitable |
| NAU | Northern Australia (Top End, Kimberley) | north of about 22S | 131, -16 | colonizable |
| CAU | Central and Western Australia (desert) | south of 22S, outside existing AUI and WAU | 133, -25 | inhospitable |
| WSA | Western Sahara and Mauritania | west of 5W, north of 18N | -10, 24 | inhospitable |
| CSA | Central Sahara (Algeria south, Niger north) | 5W to 15E, 18N to 25N | 8, 22 | inhospitable |
| LSA | Libyan and Egyptian Desert | 15E to 30E, 20N to 30N | 25, 25 | inhospitable |
| CAF | Central African Republic and southern Chad | 14E to 24E, 4N to 11N | 19, 7 | colonizable |
| DRC | Congo basin | 12E to 30E, 4S to 4N | 23, -2 | colonizable |
| ANG | Angola interior | 12E to 24E, 18S to 6S | 18, -12 | colonizable |
| ZAM | Zambia and Zimbabwe interior | 24E to 33E, 22S to 8S | 27, -15 | colonizable |
| NAJ | Najd and central Arabia | Arabian plateau, 40E to 52E, 18N to 30N | 45, 25 | inhospitable |

Rules:
- `owner_1836` in `data/geo/anchors.csv` is `UNOWNED` for all 13. The owner decides who holds them later.
- Each row gets a line in `data/geo/map_to_sim.csv` with `rule` = `filler, own id` and `approximate` = `True`.
- Ids are checked against existing rows first. If one is taken, the ticket picks the next free three-letter code and names it in the PR.
- RUB (Rub' al Khali) already exists. It is not added again, but B423 may widen it if the gate shows a gap.

## 2. Problem spots (B423, after B422)

From problem-spots.json:
- **MOG (Horn of Africa, 99 km2):** enlarge to at least 1,000 km2 on land around Somalia and the Ogaden. The fix goes in `data/geo/provinces_1836_km.geojson`.
- **CRT (Crete), PAL (Sicily), ORG (Oregon Country):** the anchor falls outside the shape. Move the anchor inside its own shape. Edit `data/geo/anchors.csv`.
- **Small but not wrong:** ADE (555 km2) and KEN (702 km2). Listed only; no change.
- **Modern admin areas (ADE, AUI, BCN, KAL, KEN, MIN, NAT, SAE, SAH, TRV, MOG):** listed only; owner decides for 1.0.
- **Fallback shapes (BAD, PFZ):** listed only.

## 3. Port harbours (B424)

About 16 port anchors were snapped to the coast (ALG, BOM, CAT, FIN, GEN, IST, MOZ, MRS, NAP, PEL, RWP, SEN, TRB, UMB, VBG, VEN, per problem-spots.json). B424 is read-only: a script reports each one's distance to the sea and to the Natural Earth harbour point. Fixes become follow-up tickets after the owner reads the report.

## 4. Coverage gate (B425)

A new script `tools/check_land_coverage.py` checks that land (Natural Earth 10m land, Miller km, lat -60 to 80) is covered by a province. It reports the uncovered share and any gap above 5,000 km2. It fails above 1% uncovered. Today it fails (about 39%); it must pass after B422 and B423.

## 5. Review and owner checkpoint (B426)

After B422 to B425 are merged, B426 re-renders the seven review pictures (world, Europe, Middle East, India, East Asia, Africa, Americas) plus a coverage result, into `docs/audit/map-fill-review/`. The owner approves the shapes on a decision card. Until then the sim tickets wait.

## 6. Existing map tickets (folded)

| Ticket | Action |
|---|---|
| #1440 MAP2a, 415 sim rows | Count becomes 428. Waits for B426 owner approval. Stays `paused:port-first`. |
| #1441 MAP2b, population and terrain rows | Folded into #1440 scope. Closes with #1440. |
| #1442 MAP2c, id mapping check | Checks 428 ids against `data/geo/map_to_sim.csv`. Waits for #1440. |
| #1443 MAP2d, seed pin | Waits for #1440 and the owner's yes to the sim change. |
| #1491 to #1493 MAP3a to c, map modes | Scope unchanged. Waits for B426. |

## 7. Where 415 is quoted (change to 428 in the sim-split PR)

- `godot/map/README.md`, `godot/map/bake_shapes.py`, `godot/map/land.gd`, `godot/map/overview.gdshader` (comments and text)
- `godot/tests/fixtures/campaign_view_seed7.json` (fixture; regenerate, do not hand-edit)
- `data/geo/SOURCES.md`, `docs/MAP_REAL_GEOGRAPHY_PLAN.md`, `docs/RECONCILE_184_TO_415.md`
- `sim/LongCentury.Tests/PoliticsTests.cs` (check the 415 is a province count, not a number in a test value)
- Seed-7 pin file and state hash files (change only in the sim-split PR, with the owner's yes)

## 8. Holds

- No game code changes in B422 to B426. They touch data, tools and docs only.
- Nothing in B422 to B426 moves the seed-7 hash.
- The sim split (#1440) and its pin (#1443) move the hash. Those PRs name the new pin and the owner's approval.
