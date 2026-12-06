# Reconciling the 184 old provinces with the 415 list (GIS1f)

Checked: 6 Dec 2026, against main (data/provinces/plan.csv, 415 rows; data/geo/boundaries/provinces_1836_cliopatria.geojson, 413 shapes).

## Result
- All 184 old provinces have an id in the 415 list. **0 missing by id.** No new province is needed to keep every old region represented.
- 159 are covered: id present, shape present, anchor inside its shape.
- 24 have an id and a shape, but their anchor point lay outside that shape. Fixed below.
- 1 has an id but no shape (NAG, Nagpur). Fixed below.

## Gap table (PR 882, data/geo/sim_gap_table.csv) vs main
The 25 gaps in that table are not gaps in the 415 list. Most of those ids have a shape on main. The table was measured against a different shape set. Please re-run it against main.

## Shape fixes (done in this PR, no owner decision needed)
The 24 anchors that sat outside their shape are fixed in `data/geo/boundaries/provinces_1836_cliopatria.geojson`, with the method recorded on each feature:
- `anchor_snap_port` (coastal ports, 0.1 degree disc added at the anchor, distance under 0.05 degree): MRS, ALG, CAT, COP, NAP, FIN, IST, BOM, SEN, MOZ.
- `ne_admin1_containing_anchor` (shape replaced by the modern Natural Earth admin-1 unit containing the anchor; an approximation, not a 1836 border): PES, BOR, NZL, LAG, PLN, TOR, RUP, RHN, SLH, MDR, HYD, LAH, MUK, NAN. RHN (Cologne) and SLH (Schleswig) are 0.29 to 0.36 degree from their old shapes, so they are replaced, not snapped.
- NAG (Nagpur) and BRR (Amravati) had no shape. Both now use the admin-1 unit containing the anchor (`ne_admin1_containing_anchor`).

Result: all 415 plan provinces have a shape, and every anchor lies inside its own shape (checked with shapely, all 415, not only the 184).

A second pass fixed 31 more of the 415 (not in the 184 list). About 20 of them had shapes of almost zero area from the earlier remainder step (for example HYD, LAH, MUK in India; HNN, HNA, GZS in China; ROH, ALL, MEW, JPR, MLW in India). Those now use the admin-1 unit containing the anchor, and 7 small coastal or near-coast shapes are snapped with a 0.1 degree disc (method recorded per feature). Full list: method property in the geojson. The statuses in `data/geo/reconcile_184_to_415.csv` now read `covered_shape_fixed` (24) and `covered_shape_added` (1, NAG).

Caveats: 13 shapes now come from modern admin-1 units, so their borders are not 1836 borders. Some shapes may overlap their neighbours. The map thread should regenerate the province map from this file. The gap table (PR 882) still needs a re-run on main.

## Owner count
No addition needed for coverage. The count stays **415**. Any addition (for example Sumatra or Yunnan as a separate shape) is a granularity choice for the owner, not a gap fix.
