# Sources for data/geo (GIS1c)

## Anchors (anchors.csv)
- Source: Natural Earth 10m populated places (`ne_10m_populated_places_simple`), public domain. Downloaded from the nvkelso/natural-earth-vector repository (GeoJSON, 7,342 features).
- Matching: by name (name, nameascii, namepar, namealt), with a list of modern names for historical capitals (for example Peking to Beijing, Constantinople to Istanbul). Where several features share a name, the one with the largest pop_max is used.
- Rule: a match is `verified_gazetteer` only when it lies within 150 km of the earlier estimate. Otherwise `conflict_kept_memory` (4 rows) or `unverified` (23 rows).
- Result: 388 of 415 verified against Natural Earth. The 388 show the place exists in the gazetteer and agree with the earlier estimate; they do not prove that each province's anchor is the right point for that province.
- GeoNames was not reachable from the build environment, so it is not used.

## Transfers (transfers.csv)
- Source for each row: the history summary in data/provinces/transfers_1836_1936.csv (PR #849). Those rows were written from memory of standard histories. No row has yet been checked against a cited history source, so every row is `unverified`.
- Owner codes: 63 rows were UNMAPPED and are now filled from the to_state text. Codes that do not exist in plan.csv yet are marked in owner_code_note for the owner to confirm.
