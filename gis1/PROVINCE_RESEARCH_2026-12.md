# Province research, 1836-1936 (GIS1)

Status: research draft. Owner set the count to 415 on 6 Dec 2026 (after a first choice of 400 on the decision card, then changed: do not cut Europe or the Americas). Ledger row B143 (was GIS1 in drafts).

## 1. Final count

**415 provinces**: the current 400 plus 15 added in East and South-East Asia, by population. Owner change on 6 Dec 2026: Europe and the Americas are not cut.

| Region | Now (data/provinces/plan.csv) | Confirmed | Change | Reason |
|---|---|---|---|---|
| Europe | 150 | 150 | 0 | 23% of 1836 population, 37% of provinces. Kept dense for play. |
| East and South-East Asia | 55 | 70 | +15 | 49% of population, 14% of provinces. Largest under-count. |
| Americas | 60 | 60 | 0 | 4.5% of population, 15% of provinces. Kept per owner. |
| South Asia | 50 | 50 | 0 | 14% of population, 12.5% of provinces. Already close. |
| Ottoman lands and Middle East | 45 | 45 | 0 | 3.7% of population; strategic weight kept. |
| Africa | 25 | 25 | 0 | 4.5% of population; sparse interior kept per brief. |
| Russia in Asia and Central Asia | 15 | 15 | 0 | 1% of population; sparse Siberia kept per brief. |
| **Total** | **400** | **415** | **+15** | |

The 15 additions are **not yet made** in `plan.csv`. Splitting East Asia into 15 more provinces needs the full list. That is ticket GIS1b.

## 2. Sizing rule (to check)

- Measured input: 1836 population per province in `plan.csv`.
- Region share of provinces should follow region share of population, with floors for importance and geography (Europe density, Siberia and Africa sparseness).
- Economy share is **not yet sourced**. It will be added as a weight in the full list. Until then the rule uses population plus manual judgement.

## 3. Historical borders: sources and licences

| Source | Licence (checked 6 Dec 2026) | Use here |
|---|---|---|
| Natural Earth (10m, 50m) | Public domain | Coastlines, admin-1 boundaries, already in `data/raw/geo/natural_earth` |
| OpenHistoricalMap | CC0 public-domain dedication, per [openhistoricalmap.org/copyright](https://openhistoricalmap.org/copyright). Some features carry CC BY or CC BY-SA tags. | Historical boundaries. Filter by per-feature licence tag. |
| Cliopatria (Seshat, Zenodo 13363121) | CC BY 4.0 ([record](https://zenodo.org/records/13363121)). Must be credited in NOTICE.md. | Polity boundaries 3400 BCE to 2024 CE, for cross-checks |
| CShapes 2.0 | **Excluded.** The cshapes R package is GPL (>= 2) per [CRAN](https://cran.csiro.au/web/packages/cshapes/index.html); the data licence is not stated separately. | Not used. Project rule bans GPL geodata. |

Notes:
- The project rule in CLAUDE.md names OpenHistoricalMap as CC0. That matches the copyright page, but the per-feature tags are mixed, so each imported feature must be checked.
- Cliopatria needs a NOTICE.md entry before any file from it is committed.

## 4. Transfers 1836-1936

`gis1/transfers_1836_1936.csv` lists 165 dated transfers: annexations, wars, purchases, unifications, independence, mandates and protectorates. Each row has `plan_ids` (where the plan has the province), a confidence (high, medium), a `check_note`, a `source` note, and a `licence` note.

Known limits:
- Dates and parties are from memory of standard histories, not re-checked against a source for each row. Medium-confidence rows need a source before they feed the game.
- Several rows touch provinces not in the plan (Hawaii, Hong Kong, Kuril Islands, Western Thrace, Memel, Saar, Dodecanese). These are listed in section 6.

The per-province data form is `data/geo/transfers.csv`; GIS2b (#845, [MAP_REAL_GEOGRAPHY_PLAN.md](../docs/MAP_REAL_GEOGRAPHY_PLAN.md)) consumes it. Each row there carries a `source` and a `licence` note. Both transfers files are data only: no game code reads them.

## 5. Audit of the current plan (issues to fix in the next ticket)

Owner 1836 values that look wrong:
- **ARC** (Canadian Arctic and Alaska): UNADMINISTERED. Russian America was RUS until 1867.
- **BCN** (British Columbia): UNADMINISTERED. Acceptable for 1836, but the 1858 colony and 1871 Canada entry should be dated in the transfers file.
- **TRZ** (Amur) and **VLD** (Primorye): RUS. Left-bank Amur and Ussuri were Chinese until 1858 and 1860.
- **NIS** (Nish): SER. Was Ottoman until 1878.
- **PGO** (Lower Burma): BUR. Arakan and Tenasserim were British from 1826.
- **OUD** (Oudh), **NAG** (Nagpur), **BRR** (Berar): GBR. These were princely states in 1836. Owner rule needed: British-controlled or princely owner.
- **MLY** (Malaya): GBR. Kedah, Kelantan, Terengganu, Perlis were Siamese until 1909.
- **CHP** (Araucania): CHL. Mapuche-held until 1881-83.
- **SCL** (Central and Northern Chile): CHL. Atacama was Bolivian until 1884 and 1904.
- **KYU** (Ryukyu): JAP. Ryukyu Kingdom until 1879.
- **ARM** (Eastern Armenia and Kars): RUS. Kars was Ottoman until 1878.
- **KHS** (Khorasan): PER, with Herat ceded 1863. Check whether Herat is in KHS or KAB.
- **JMU / KAS** (Jammu and Kashmir): plan shows PUN. Kashmir was sold to Gulab Singh in 1846, so the owner should be Jammu and Kashmir.
- **HUN, DUN, SLO** and similar: fine as AUS in 1836.
- **JAM** "West Indies & Puerto Rico" owned by GBR. Puerto Rico was Spanish. Split or fix owner.

Missing owners:
- **No German overseas colony owner.** Kamerun, Togo, German South West Africa (KAL), German East Africa (KEN) and New Guinea are not in the plan as German. The plan uses UNADMINISTERED or other owners instead. Proposed: add GER as an owner from 1884 onward (owner to confirm).
- **Eritrea** and **Italian Somaliland** (MOG) are not separate. Italy holds both from 1880s.
- **Orange Free State** is folded into TRV.

## 6. Candidate additions (not in plan)

Each is an owner decision because each adds a province and the count is 415 (any addition or swap changes it):
- Hawaii (1898 annexed); Samoa, Fiji, Tonga, Papua (Pacific)
- Liberia (independent throughout)
- Hong Kong (British 1842 and 1860)
- Kuril Islands and Sakhalin (1875, 1905)
- Western Thrace (Greece 1919-23)
- Memel, Saar, Dodecanese (transfers in 1919-35)
- Rhodesia (BSAC from 1890)
- Sarawak and Brunei
- Mauritius, Ionian Islands, Gibraltar, Malta (small British holdings)
- Kuwait, Bahrain, Qatar, Trucial states (British protectorates)

Candidate additions would replace existing provinces. They are listed here, not added.

## 7. Next steps

1. Owner review of this note.
2. Ticket GIS1b: add 15 provinces in East and South-East Asia to `plan.csv` (total 415) and fix the audit items in section 5.
3. Source-check the medium-confidence transfers and move them to high or drop them.
4. Add the Cliopatria entry to NOTICE.md before using its data.
5. GIS2 (#845) consumes the final `plan.csv`.
