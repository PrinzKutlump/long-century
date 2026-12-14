# Port speed check: C# vs JS, 1936 campaign month (14 Dec 2026)

Ticket #1407 (ledger B306; the ticket names B305, which PR #1408 uses). Measurement only: no game code changed. Owner rule: the C# month must be within 2.0x of the JS month on the same box.

**Verdict: the speed gate is not met on this run.** C# is about 2.04x JS for the month alone and about 2.10x with the campaign view. Both are just above 2.0x. The top cost centres are listed below. No game code was changed, as the ticket requires.

## Method
- Box: 4 vCPUs, one shared container, load average 1.0 to 1.3 during the runs (`/proc/loadavg`). Same job for every run, JS and C# alternating.
- Commit: `main` at 16674a0 (after #1406), plus a measurement-only branch with no game files changed.
- Start: seed 7, the campaign month 1200 (1 Jan 1936) from a fresh JS run (`newGame("SWI", 7)`, then the century loop). The core-state hash at month 1200 is `b6c8020c…79c2a9`, the pinned value.
- Warm-up: 5 months, not measured. Measured: 24 months (1205 to 1228) per run.
- JS side: `advanceCampaign` plus `cardDefault`, timed per month with `performance.now()`, the same loop as `tools/stress/run.js`. Built with `node build.mjs`, Node v22.23.5.
- C# side: `Turn.AdvanceCampaign` from the same checkpoint, timed per month with `Stopwatch`. "With view" also calls `CampaignView.FromState` inside the timed span. .NET SDK 10.0.116, targeting net9.0 with `DOTNET_ROLL_FORWARD=Major`, Release build.
- Three runs per side, alternating in one job. Harnesses were throwaway (kept outside the repo).

## Results (ms per month, 1936, seed 7)

| Side | Run medians (3 runs) | Median of run medians | Pooled median (72 samples) | Pooled p90 | Pooled max |
|---|---|---|---|---|---|
| JS month | 52.65, 46.34, 52.45 | 52.45 | 50.65 | 89.41 | 103.26 |
| C# month only | 105.11, 107.26, 112.10 | 107.26 | 105.09 | 201.97 | 380.88 |
| C# with view | 109.93, 112.16, 105.59 | 109.93 | 107.69 | 195.61 | 422.90 |

Ratios:
- Month only: 107.26 / 52.45 = **2.04x** (pooled 2.07x)
- With view: 109.93 / 52.45 = **2.10x** (pooled 2.13x)

Spread: the C# runs vary a lot (p90 about 200 ms, a few months above 350 ms). The JS spread is small. The medians are the reliable figures. The earlier numbers in PR 1400 and 1401 (0.97x and 1.05x month only, 1.32x with view) came from different boxes and are not comparable.

## Top five cost centres (C# month, profiled)
Sampling profile with `dotnet-trace` on the with-view run. Inclusive share of the advance time (about 4.47 s over the 29 months, warm-up included).

1. **EconCore.Month**: 2,460 ms, 55%. Includes EconCore.Run (1,317 ms) and EconIncome.Run (846 ms).
2. **Military phase** (`Turn.MilitaryPhase`): 692 ms, 15%. Includes Theatre.Month (237 ms) and Military.ArmyMonth (186 ms).
3. **Society.Month**: 558 ms, 12%.
4. **Freight matching** (`FreightMatch.FreightMonth`, inside EconCore): 433 ms, 10%. Mostly `FreightMatch.Match` and `Freight.FreightTree`.
5. **Diplomacy.Month**: 271 ms, 6%. Mostly `Diplomacy.RankPowers` and `PowerScore`.

A cross-cutting cost also shows up: `JsObject.set_Item` at 949 ms inclusive (about 21%). It is called from many of the places above, so it is not a separate fix on its own.

## Seed-7 hash
- Before: month-1200 core hash `b6c8020cf905a53c48aa9d69e213f1a5f767de76244d7afe73e054eeed79c2a9` (checkpoint file hash of the JS dump, the pinned value).
- After: same. This PR changes no game code, so the hash is unchanged by construction.

## Next steps (for the owner to decide)
- The gap is about 0.04x to 0.10x over the gate. The EconCore and freight costs above are the first places to look for the next speed PR.
- The ratio should be re-measured on a quieter box (for example the owner's PC) before any decision, because the C# tail is noisy.
