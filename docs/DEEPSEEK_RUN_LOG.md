# DeepSeek run log

## 2026-12-08: #874, ledger B144 (commits 8e16c83, 81b2e45, 3b08aaf)

Moved the 1836-1936 research note and the 165-row transfer list into `gis1/`. Every row of both `gis1/transfers_1836_1936.csv` (165 rows) and `data/geo/transfers.csv` (252 province rows) now has a source and a licence note; four rows with unquoted commas were quoted. `data/geo/SOURCES.md` records the border licences (Natural Earth public domain, OpenHistoricalMap CC0, Cliopatria CC BY 4.0; CShapes excluded as GPL). The ticket's `geo/SOURCES.md` was read as `data/geo/SOURCES.md`. No game code reads either transfers file.

Checks: CSV parses report 165 of 165 and 252 of 252 rows with source and licence and consistent column counts; the 252 original rows differ only by the licence column and moved source path; `git diff --check` clean; greps found no code reads. Unit tests not run: data only. `coord audit` not run: no Python interpreter here.

First remaining risk: rows remain unverified from memory; source-checking is the next step.
