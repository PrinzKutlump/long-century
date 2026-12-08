# DeepSeek run log

## 2026-12-08: #874, ledger B144 (commits 8e16c83, 81b2e45)

Moved the 1836-1936 research note and the 165-row transfer list into `gis1/`. Every row of both `gis1/transfers_1836_1936.csv` (165 rows) and `data/geo/transfers.csv` (252 province rows) now carries a source and a licence note. `data/geo/SOURCES.md` records the border licences (Natural Earth public domain, OpenHistoricalMap CC0, Cliopatria CC BY 4.0; CShapes excluded as GPL). The ticket's `geo/SOURCES.md` was read as `data/geo/SOURCES.md`, the only such file. No game code reads either transfers file.

Checks: CSV parses report 252 of 252 and 165 of 165 rows with source and licence; the 252 original rows differ only by the new licence column and the moved source path; `git diff HEAD~1 --check` clean; greps found no code reads. Unit tests not run: data only, no code changed. `coord audit` not run: no Python interpreter here.

First remaining risk: all rows are still marked unverified from memory; source-checking is the next step.
