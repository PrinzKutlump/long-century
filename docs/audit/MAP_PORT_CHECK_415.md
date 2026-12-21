# Port harbour check (MAP4c, B424)

Read-only check of the 16 port anchors flagged "port snapped to coast" in `data/geo/problem_spots_415.json`. No map data, shape or anchor is changed.

## Method
- Parse coastline polyline vertices (shape type 3) from Natural Earth `ne_10m_coastline.zip` using only the Python standard library.
- Read each port's anchor longitude, latitude and `anchor_place` from `data/geo/anchors.csv`.
- Measure the haversine distance in km to the nearest coastline vertex and flag ports over 30 km.

| id | anchor_place | distance_km |
|---|---|---:|
| ALG | Algiers | 2.4 |
| BOM | Bombay | 4.8 |
| CAT | Barcelona | 3.3 |
| FIN | Helsinki | 2.1 |
| GEN | Genoa | 0.5 |
| IST | Constantinople | 1.3 |
| MOZ | Lourenço Marques | 1.8 |
| MRS | Marseille | 1.4 |
| NAP | Naples | 0.7 |
| PEL | Nafplio | 0.4 |
| RWP | Rawalpindi | 1095.2 |
| SEN | Saint-Louis | 5.1 |
| TRB | Trebizond | 4.0 |
| UMB | Ancona | 2.2 |
| VBG | Viipuri | 1.7 |
| VEN | Venice | 1.3 |

## Ports more than 30 km from the coast

none

## Inland by design

- RWP (Rawalpindi): 1095.2 km; inland by design, not counted against the 30 km threshold
