# Reconciling the 184 old provinces with the 415 list (GIS1f)

Checked: 6 Dec 2026, against main (data/provinces/plan.csv, 415 rows; data/geo/boundaries/provinces_1836_cliopatria.geojson, 413 shapes).

## Result
- All 184 old provinces have an id in the 415 list. **0 missing by id.** No new province is needed to keep every old region represented.
- 159 are covered: id present, shape present, anchor inside its shape.
- 24 have an id and a shape, but their anchor point lies outside that shape (the shape is still drawn). Most are coastal port anchors, which sit just outside a shape by construction. The ones worth a look are listed below.
- 1 has an id but no shape (NAG, Nagpur).

## Gap table (PR 882, data/geo/sim_gap_table.csv) vs main
The 25 gaps in that table are not gaps in the 415 list. Most of those ids have a shape on main. The table was measured against a different shape set. Please re-run it against main.

## Shape issues to check (anchor outside own shape)
Inland or likely real: PES (Peshawar), BOR (Pontianak, Borneo), SEN (Senegambia), LAG (Lagos), MOZ (Maputo), PLN (Great Plains), TOR (Toronto), RUP (Fort Garry), NZL (Auckland), HYD (Hyderabad), MDR (Madras), BOM (Bombay), LAH (Lahore), MUK (Mukden), NAN (Nanking), FIN (Helsinki), SLH (Schleswig), RHN (Rhineland), CAT (Barcelona), and 5 coastal ports (MRS, ALG, COP, NAP, IST).

## Owner count
No addition needed for coverage. The count stays **415**. Any addition (for example Sumatra or Yunnan as a separate shape) is a granularity choice for the owner, not a gap fix.
