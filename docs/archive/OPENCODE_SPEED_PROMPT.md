# OpenCode prompt: speed tickets (SPD, ticket chain of #1402)

Read this with the ticket. The ticket wins where they differ. Owner 21 Dec 2026: hardening and speed are priority; game output must not change.

## Baseline (21 Dec 2026, one run, docs/audit/PHASE_TIMING.md, SPD0 #1623)
Whole C# month median 208 ms at 1936, seed 7. Share of the month by phase:
- EconCore.Month 55.4% (115 ms): tickets SPD1 #1624 (EconCore.cs), SPD2 #1625 (EconIncome.cs), SPD7 #1630 (Investment.cs)
- MilitaryPhase 13.4% (28 ms): SPD4 #1627 (MilitaryMonthlySupply.cs), SPD5 #1628 (MilitaryMonth.cs), SPD9 #1632 (TheatreMonth.cs)
- Society.Month 12.4% (26 ms): SPD3 #1626 (Society.cs)
- RoundHouseholdState 1.8%: SPD6 #1629 (Turn.cs)
- FreightMatch (inside the economy phases): SPD8 #1631 (FreightMatch.cs)
- Everything else is under 2% each.
JS month on the same box was about 63 ms, so the C# month is about 3.3x JS. The 1.0x goal (#1402) is far off; see "What is not in these tickets" below.

## Rules that replace the old JS-parity gate
The JS parity tool fails at month 1 on main (owner closed gate H5 with the new C# behaviour), so do NOT use `tools/parity.py` as a gate. Use these two checks instead:
1. Hash pin: build the month-1200 C# dump and compare its core hash with `tools/state_core_hash_cs.txt` (seed 7, SWI, `0d32ec48...`):
   `dotnet run --project sim/LongCentury.Dump -- --from <month-0000.json> --months 1200 --out DIR`
   (month-0000.json: the JS month-0 dump from `node tools/state_dump.mjs 7 1200 ...`, see docs/PARITY.md.)
2. Regression check over 400 months: run the same command with `--months 400` on main and on your branch (same box, same month-0 file) and `diff -r` the two output folders. They must be identical. This proves the change does not alter output.
Use Node 22 and .NET 10 SDK with `DOTNET_ROLL_FORWARD=Major` (docs/PARITY.md, run rule).

## Speed floor and phase targets
- Per ticket: the change is kept only if its named phase median is at least 5% lower than main on 5 alternating runs (main, branch, main, branch ...), same box. The box moves 10 to 15% between runs, so use the median of 5, not 3.
- Under 5%: revert, post the numbers on #1402, close the PR. A negative result is valid.
- Phase targets (combined over the tickets of one phase, not one ticket): EconCore.Month minus 20%, MilitaryPhase minus 20%, Society.Month minus 20%. Each ticket still needs its own 5%.
- Method: hoist repeated reads into locals, reuse or pre-size collections, one function group per PR. Do not change key insertion order, rounding, or floating-point operation order.

## Ready order
All SPD tickets start from main (SPD0 #1623 is merged, PR 1710). They touch different files, so they can run in parallel:
- Ready now: SPD1 #1624, SPD2 #1625, SPD3 #1626, SPD4 #1627, SPD5 #1628, SPD7 #1630, SPD8 #1631.
- Blocked: SPD6 #1629 until DEM3b #1467 and FIN3b #1485 merge (both in Turn.cs area). SPD9 #1632 until FIN2c #1481 merges.
- If two tickets touch the same function, the second one rebases on the first and re-measures.

## What is not in these tickets
- JsObject dictionary access is about 27% of self time. A typed-storage change would be the real lever for 1.0x. It changes data layout (not game output), so it needs a separate planner ticket and an owner decision before work starts.
- Helpers.ProvsOf already has the owner index (B414), so there is no ticket for it.

## Pre-push checklist
- Branch `t/<id>-spd-<slug>`, PR body has `Closes #<ticket>`, `Ledger: <id>`, `Agent: opencode`.
- Hash pin matches, 400-month diff is empty, the test class for the touched file passes (`dotnet test sim/LongCentury.Tests --filter "FullyQualifiedName~<Class>"`).
- Before and after medians of the named phase, 5 runs each, in the PR body.
- No line over 300 characters, file under 600 lines. Never push to main.
