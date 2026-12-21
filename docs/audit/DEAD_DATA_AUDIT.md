# Dead data and dead art audit (JR8, #1641)

Read-only audit, 21 Dec 2026. No file deleted. "Readers" = number of files under sim/, godot/, tools/ or src/ whose text names the file's basename (a rough count: a reader that builds the path from a folder name is missed, so 0 is not proof of no use).

Verdict key: **Delete** = no reader found and it can be rebuilt. **Keep** = a reader or a build step needs it. **Owner** = licence, source data, or part of the 428-province map decision.

## data/ and gis1/

| File | Size | Readers | Verdict |
|---|---|---|---|
| data/derived/cow_summary.json | 8 KB | 2 | Keep |
| data/geo/anchors.csv | 80 KB | 3 | Keep |
| data/geo/boundaries/cliopatria_1836_polities.geojson | 940 KB | 0 | Owner (428-map source) |
| data/geo/boundaries/ne_10m_admin1_simplified.geojson | 7.9 MB | 0 | Delete (rebuildable from raw Natural Earth) |
| data/geo/boundaries/provinces_1836_cliopatria.geojson | 13.3 MB | 1 | Owner (map source) |
| data/geo/land_classes.csv | 20 KB | 1 | Keep |
| data/geo/map_to_sim.csv | 24 KB | 3 | Keep |
| data/geo/problem_spots_415.json | 4 KB | 1 | Keep |
| data/geo/provinces_1836_km.geojson | 3.9 MB | 6 | Keep |
| data/geo/reconcile_184_to_415.csv | 8 KB | 0 | Delete (one-off reconciliation) |
| data/geo/shapes_1836_report.csv | 44 KB | 2 | Keep |
| data/geo/sim_gap_table.csv | 4 KB | 0 | Delete (one-off report) |
| data/geo/transfers.csv | 76 KB | 0 | Owner (also in gis1) |
| data/history/great_projects.json | 308 KB | 1 | Keep |
| data/history/milestones.csv | 16 KB | 2 | Keep |
| data/history/newspaper_templates.json | 180 KB | 1 | Keep |
| data/history/quotes_and_facts.json | 60 KB | 1 | Keep |
| data/provinces/census.csv | 260 KB | 0 | Owner (428-map data) |
| data/provinces/europe.csv | 44 KB | 1 | Keep |
| data/provinces/plan.csv | 116 KB | 9 | Keep |
| data/provinces/sasia-namerica.csv | 24 KB | 1 | Keep |
| data/raw/geo/natural_earth/ne2_50m_sr.webp | 2.0 MB | 0 | Delete (image copy; source zip kept) |
| data/raw/geo/natural_earth/sr_50m.webp | 2.0 MB | 0 | Delete (image copy) |
| data/raw/geo/natural_earth/ne_10m_rivers_lake_centerlines.zip | 2.0 MB | 0 | Owner (rivers, needed for coast/river work) |
| data/raw/geo/natural_earth/ne_10m_coastline.zip | 3.0 MB | 1 | Keep |
| data/raw/geo/natural_earth/ne_10m_lakes.zip | 2.3 MB | 1 | Keep |
| data/raw/geo/natural_earth/ne_10m_land.zip | 3.2 MB | 2 | Keep |
| data/raw/maddison/mpd2023_web.xlsx | 4.8 MB | 0 | Owner (source data; licence check) |
| gis1/PROVINCE_RESEARCH_2026-12.md | 8 KB | 0 | Owner (research note) |
| gis1/transfers_1836_1936.csv | 48 KB | 0 | Owner (research data) |

Delete candidates: 7.9 + 2.0 + 2.0 + 0.008 + 0.004 MB, about 11.9 MB. Owner-decides rows: about 27 MB.

## art/, assets/, public/, android/ (summary)

- art/: 14 files, 1 MB, 305 readers (path strings used by the game). Keep.
- assets/: 5 files, 1 MB, 11 readers. Keep.
- public/: 20 files, 1 MB, 218 readers. Keep.
- android/: 55 files, 1 MB, 3 readers. Keep (Android project).
- geo/ (top level): folder not present. Nothing to audit.

A per-file table for art/ and android/ was not made: the counts above show they are in use.

## Next

Owner decides the rows marked Owner. Delete candidates can go in one PR after the owner says yes. Plan: docs/PLAN_JS_RETIREMENT.md. Ledger: B454.
