# DeepSeek run log

## 2026-12-08: #874, ledger B144 (commit 8e16c83)

Moved the 1836-1936 research note and the 165-row transfer list into `gis1/`. `data/geo/transfers.csv` (252 province rows, 12 columns) now carries a source and a licence note on every row, and `data/geo/SOURCES.md` records the border licences (Natural Earth public domain, OpenHistoricalMap CC0, Cliopatria CC BY 4.0; CShapes excluded as GPL). The ticket's `geo/SOURCES.md` was read as `data/geo/SOURCES.md`, the only such file. No game code references either transfers file.

Checks: CSV parse reports 252 of 252 rows with source and licence; `git diff HEAD~1 --check` clean; greps found no code reads. Unit tests not run: data only, no code changed. `coord audit` not run: no Python interpreter on this machine.

First remaining risk: all 252 rows are still marked unverified from memory; source-checking is the next step.
