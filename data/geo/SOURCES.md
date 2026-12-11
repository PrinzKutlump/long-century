# Sources for data/geo (GIS1c)

## Anchors (anchors.csv)
- Source: Natural Earth 10m populated places (`ne_10m_populated_places_simple`), public domain. Downloaded from the nvkelso/natural-earth-vector repository (GeoJSON, 7,342 features).
- Matching: by name (name, nameascii, namepar, namealt), with a list of modern names for historical capitals (for example Peking to Beijing, Constantinople to Istanbul). Where several features share a name, the one with the largest pop_max is used.
- Rule: a match is `verified_gazetteer` only when it lies within 150 km of the earlier estimate. Otherwise `conflict_kept_memory` (4 rows) or `unverified` (23 rows).
- Result: 388 of 415 verified against Natural Earth. The 388 show the place exists in the gazetteer and agree with the earlier estimate; they do not prove that each province's anchor is the right point for that province.
- GeoNames was not reachable from the build environment, so it is not used.

## Transfers (transfers.csv)
- Source for each row: the history summary in gis1/transfers_1836_1936.csv (PR #849). Those rows were written from memory of standard histories. No row has yet been checked against a cited history source, so every row is `unverified`.
- Licence for each row: `Project licence (LICENSE); original compilation, no third-party data copied`. The dated list is project-compiled research, not a copy of a licensed dataset. If a row is later checked against a cited history page, that page's licence goes in the row's `licence` note.
- Data only: no game code reads `transfers.csv`. GIS2b (#845, docs/MAP_REAL_GEOGRAPHY_PLAN.md) uses it as a reference; using it in play would be a rule change.
- Owner codes: 63 rows were UNMAPPED and are now filled from the to_state text. Codes that do not exist in plan.csv yet are marked in owner_code_note for the owner to confirm.

## Anchor update (second pass)
- Name aliases added (Canton to Guangzhou, Valencia to València, A Coruña to La Coruña, Arkhangelsk, Nafplio, Canea, Dessau, Burdwan, Khiva, Murzuk). Result: 390 verified, 3 conflicts, 22 unverified.
- Wikidata was not reachable from the build environment, so it was not used.

## Transfer sources located (not yet read; status: source_located)
These six high-impact rows have an encyclopedic or academic source located by search. The page content has not been read, so they are NOT marked verified.
- 1871 Alsace and Lorraine (ALS, LOR): https://en.wikipedia.org/wiki/Treaty_of_Frankfurt_(1871) ; https://www.britannica.com/event/Treaty-of-Frankfurt
- 1920 Transylvania and Banat to Romania (TRS, BNT): https://en.wikipedia.org/wiki/Treaty_of_Trianon ; https://www.britannica.com/event/Treaty-of-Trianon
- 1858 Amur left bank to Russia (TRZ): https://en.wikipedia.org/wiki/Treaty_of_Aigun ; https://en.wikipedia.org/wiki/Amur_Annexation
- 1886 Upper Burma annexed (AVA): https://en.wikipedia.org/wiki/Third_Anglo-Burmese_War ; https://www.britannica.com/event/Anglo-Burmese-Wars
- 1895 Taiwan to Japan (TAI): https://en.wikipedia.org/wiki/Treaty_of_Shimonoseki ; https://www.britannica.com/event/Treaty-of-Shimonoseki
- 1878 Berlin: Bosnia and Herzegovina occupation (BSN, HRZ), Nish (NIS): https://en.wikipedia.org/wiki/1878_Treaty_of_Berlin ; https://sourcebooks.web.fordham.edu/mod/1878berlin.asp

## Licence record for borders data (B144)
| Source | Licence | Use |
|---|---|---|
| Natural Earth (10m, 50m) | Public domain | Coastlines, admin-1 boundaries and populated places |
| OpenHistoricalMap | CC0 per the copyright page; some features carry CC BY or CC BY-SA tags | Historical boundaries, filtered by per-feature tag |
| Cliopatria (Seshat, Zenodo 13363121) | CC BY 4.0; credited in NOTICE.md | Polity boundaries for cross-checks |
| CShapes 2.0 | Excluded: the R package is GPL (>= 2), and the project bans GPL geodata | Not used |

The research note and the 165-row source list are kept in `gis1/` (B144). The per-province data form is `data/geo/transfers.csv`, the file GIS2b (#845) consumes.
