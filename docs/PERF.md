# PF1 late-game performance

PF1 profiles the simulation as shipped at commit `05f1a27`. Reproduce with the same Node version and host
load for before/after comparisons.

```sh
python3 build.py
node tools/profile_month.js SWI 7
node tools/profile_month.js JAP 11
```

The profiler advances one live campaign per run. It samples the twelve completed months leading up to
January 1880, 1910 and 1936. Function times are inclusive and totals for repeatedly called functions are
summed within each month. Economy sub-phases can also appear in the `econMonth` row. The profiler times
synchronous simulation only. Rendering, save compression and device performance are measured separately.

## Seed 7, Switzerland

Node v24.22.3 on a shared Intel Xeon Platinum 8370C sandbox. Use these wall-clock samples to rank
investigation targets. The nightly Node 22 run measures the release budget separately.

| Rank | Ending January 1880, ms/month | Ending January 1910, ms/month | Ending January 1936, ms/month |
| --- | --- | --- | --- |
| 1 | `econMonth` 71.49 | `econMonth` 124.50 | `econMonth` 99.35 |
| 2 | `modMonth` 17.19 | `modMonth` 16.75 | `socMonth` 14.45 |
| 3 | `socMonth` 10.55 | `socMonth` 13.79 | `modMonth` 11.95 |
| 4 | `thMonth` 6.81 | `thMonth` 8.09 | `thMonth` 5.42 |
| 5 | `armyMonth` 5.31 | `armyMonth` 6.27 | `investMonth` 4.95 |
| 6 | `investMonth` 4.38 | `investMonth` 5.84 | `armyMonth` 4.93 |
| 7 | `diploMonth` 3.91 | `aiNavy` 3.31 | `roundHouseholdState` 2.88 |
| 8 | `polMonth` 3.10 | `diploMonth` 3.11 | `aiNavy` 2.85 |
| 9 | `aiNavy` 2.86 | `roundHouseholdState` 2.78 | `diploMonth` 2.64 |
| 10 | `aiBld` 2.04 | `polMonth` 2.02 | `polMonth` 2.45 |
| Whole month mean | 129.65 | 186.98 | 152.18 |
| Slowest month | 263.46 | 340.35 | 267.04 |

The economy was the largest measured phase in each window (55–67% of total mean time). In the slowest
sampled month, April 1909, its time was 256.48 ms out of 340.35 ms. The instrumented `investMonth` sub-
phase accounted for about 4–6 ms on average, so profile the remaining economy work before choosing a
specific inner loop.

Modernization and population updates took the next-largest share. `modMonth` repeatedly plans and checks
reforms for eligible countries. `socMonth` scans provinces for each living country before walking its
population groups. These are code paths to test for repeated work. The timing wrappers do not break them
down further.

## Follow-ups

- **PF2** — Profile the unallocated economy time and test caches for repeated economy and modernization
  work. Measure one change at a time against a baseline on the same host. Target 1926–1935 Node p95 ≤ 110
  ms across the SWI, JAP and FRA stress seats. Keep seed-7 state identical for refactors and require zero
  save/resume divergences.
- **PF3** — If PF2 leaves p95 above 90 ms, test whether merging equivalent small population groups
  reduces the monthly cost. Target Node p95 ≤ 90 ms on the same seats. Verify population totals,
  calibration bands and zero save/resume divergences.

## Nightly and device checks

The nightly Node check runs seed 7 as Switzerland and reports the 1926–1935 mean month time, an estimated
day time (month time divided by the mean number of calendar days per month for that decade), and the
slowest save sampled at the decade checkpoints. It fails above 130 ms/month, an estimated 4 ms/day or 300
ms for a sampled save. The daily estimate describes the monthly model's cost spread across its calendar
days. Measure actual day ticks when DAY lands. The existing 4× throttled Chromium run reports its own
month time and save size.

The A56 month time still needs a device reading using the #364 overlay. Desktop Chromium throttling
measures a different runtime and workload.
