# Phase timing: C# month at 1936, seed 7 (SPD0, ticket #1623, ledger B436)

One run of `PhaseTimingTests` on the seed-7 month 1200 checkpoint from `tools/port_speed_pc.sh` step 1
(JS core dump, 3 warm-up months, 24 timed months, months 1203-1226, Release build).
Measurement only: no game code changed; state hash unchanged, not run.

- Commit: c5fc9eb (base `main`; this PR adds only the test and this file)
- Box: DESKTOP-S7UK3VI, 12th Gen Intel Core i5-1245U, Windows 10 19045, .NET SDK 9.0.321
- Date: 21 Dec 2026
- Command:
  `LC_CAMPAIGN_1936=<checkpoint.json> dotnet test sim/LongCentury.Tests -c Release --filter "FullyQualifiedName~PhaseTimingTests" --logger "console;verbosity=detailed"`

```text
Seed 7 month timing, months 1203-1226: 24 samples, total median 208.02 ms, whole-month median 208.03 ms
Diplomacy.PurgeWars                 0.003 ms   0.0%
EconCore.Month                    115.239 ms  55.4%
Society.Month                      25.842 ms  12.4%
Research.Month                      0.500 ms   0.2%
RunPendingPort("modMonth")          0.043 ms   0.0%
Politics.Month                      0.328 ms   0.2%
Diplomacy.Month                     1.685 ms   0.8%
ApplyIndiaConcessions(state)        0.009 ms   0.0%
MilitaryPhase(state,               27.975 ms  13.4%
Ai.AiMonth(state,                   2.035 ms   1.0%
Events.EventsMonth                  0.046 ms   0.0%
Buildings.GwMonth                   0.123 ms   0.1%
History.AiDecisionsMonth            0.137 ms   0.1%
ProgrammeMonth.Run                  0.041 ms   0.0%
Society.AcceptCultures              2.155 ms   1.0%
Money.HistYear                      0.261 ms   0.1%
RoundHouseholdState                 3.840 ms   1.8%
state.G["t"] = month + 1.0          0.002 ms   0.0%
total                             208.025 ms 100.0%
```

All 18 pinned phases are printed. The conditional `Society.AcceptCultures` (month % 12 == 6) and
`Money.HistYear` (month % 12 == 0) are timed only in the months they run. Total median is within
0.01% of the whole-month median. The box is noisy: run-to-run medians move by about 10-15%.
