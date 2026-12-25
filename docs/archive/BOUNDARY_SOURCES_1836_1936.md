# Boundary sources for the 415 provinces (GIS1d)

## Result
No license-clean source with true 1836–1936 borders could be downloaded from the build environment. Natural Earth 10m admin-1 (public domain) is on main as data. Its boundaries are modern, so every region below is an **approximation**, not historical borders.

## Per region
| Region (count) | Source that comes closest | True historical borders? |
|---|---|---|
| Americas (60) | Natural Earth admin-1 (US states, Canadian provinces, Mexican states, Brazilian states, Argentine provinces) | Partly. US states from 1836 are close; Canadian, Mexican and South American units differ. |
| Europe (150) | Natural Earth admin-1 | No. Germany, Austria-Hungary, Ottoman Balkans and Russian governorates differ from modern units. |
| East and South-East Asia (70) | Natural Earth admin-1 (Japanese prefectures, Chinese provinces, Indonesian provinces, Vietnamese provinces) | Partly. Japanese prefectures from about 1888 are close; Chinese, Korean and Siamese units are approximate. |
| South Asia (50) | Natural Earth admin-1 (Indian states, Pakistani provinces, Nepal) | No. Presidencies and princely states of 1836 are not modern states. |
| Ottoman lands and Middle East (45) | Natural Earth admin-1 (Turkish provinces, Iraqi, Iranian, Saudi units) | Approximate. |
| Africa (25) | Natural Earth admin-1 (modern African states) | No. Colonial and pre-colonial boundaries differ. |
| Russia in Asia and Central Asia (15) | Natural Earth admin-1 (Russian oblasts, Kazakh and Central Asian regions) | No. Governorates of 1836 differ. |

## What would make it true
- **Cliopatria** (CC BY 4.0, credit in NOTICE.md) or **OpenHistoricalMap** (CC0): both would give historical borders. Both are blocked from here. The owner or the project can upload the Cliopatria zip to `/mnt/project-files/`, as was done for the Natural Earth file before. That route is the one to use.
- Historical Basemaps (GPL) stays excluded.

## Notes for the map thread
- The file is in `data/geo/boundaries/ne_10m_admin1_simplified.geojson`: 4,596 features, properties `name`, `name_en`, `adm0_a3`, `admin`, `adm1_code`, `iso_3166_2`, `type_en`, `area_sqkm`.
- Geometry is simplified to about 1 km (tolerance 0.01°). It is not a full-resolution copy.
