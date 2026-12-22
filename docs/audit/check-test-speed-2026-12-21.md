# C# test speed audit, 21 Dec 2026 (AUDIT-TESTSPEED, ticket #1818, ledger B514)

## Summary

Command: `dotnet test sim/LongCentury.Tests/LongCentury.Tests.csproj --logger "console;verbosity=detailed"`
(SDK 9.0.321, Debug net9.0, Windows). Started 09:47:47 PKT; stopped 09:58:43 PKT (10 m 56 s wall clock)
because the ticket says stop after 10 minutes and record the partial result.

- Partial result: 603 tests passed, 0 failed, 0 skipped; 109 test classes appeared.
- Sum of the reported per-test durations: 1432.223 s (23 m 52.2 s). This exceeds wall clock because xUnit runs test
  collections in parallel.
- Top 20 classes below sum to 1416.3 s (98.9% of the completed test duration).
- The run did not reach its final VSTest summary; remaining tests and classes are unknown.
- Last completed test line: `Passed LongCentury.Tests.ResumeBroadTests.SecondCaseResumesHundredChecksWithoutDivergence [7 m 5 s]`.

## Slowest 20 test classes

Time is the sum of the durations VSTest printed for that class's completed tests. File and line are the class declaration.

| Rank | Class | File:line | Total | Tests | Slowest completed test |
|---:|---|---|---:|---:|---|
| 1 | LongCentury.Tests.ResumeBroadTests | sim/LongCentury.Tests/ResumeBroadTests.cs:8 | 425.0 s | 1 | SecondCaseResumesHundredChecksWithoutDivergence (7 m 5 s) |
| 2 | LongCentury.Tests.ResumeTests | sim/LongCentury.Tests/ResumeTests.cs:11 | 423.0 s | 1 | HarnessReportsDivergencesAndRunsOneHundredChecks (7 m 3 s) |
| 3 | LongCentury.Tests.ResumeSeedMatrixTests | sim/LongCentury.Tests/ResumeSeedMatrixTests.cs:7 | 160.0 s | 5 | ResumeHarnessKeepsStateOnSeedMatrix (1 m 7 s) |
| 4 | LongCentury.Tests.ConservationSeedMatrixTests | sim/LongCentury.Tests/ConservationSeedMatrixTests.cs:10 | 90.0 s | 3 | ConservationHoldsForTwentyFourMonths (40 s) |
| 5 | LongCentury.Tests.DiplomacyPeaceTests | sim/LongCentury.Tests/DiplomacyPeaceTests.cs:10 | 68.0 s | 9 | OfferPeaceWhiteDealConcedeAndUnknownKinds (28 s) |
| 6 | LongCentury.Tests.ProgrammesTests | sim/LongCentury.Tests/ProgrammesTests.cs:9 | 44.0 s | 9 | OrderWinPaysCostsUpdatesSupportMomentumAndPhase (7 s) |
| 7 | LongCentury.Tests.EconIncomeTests | sim/LongCentury.Tests/EconIncomeTests.cs:11 | 39.0 s | 6 | RunTreasuryBorrowsWhenTreasuryGoesNegative (8 s) |
| 8 | LongCentury.Tests.TurnOrderMonthTests | sim/LongCentury.Tests/TurnOrderMonthTests.cs:12 | 39.0 s | 3 | ConditionalCallsRunExactlyInTheirMonthsOverTwelveMonths (22 s) |
| 9 | LongCentury.Tests.ClockTests | sim/LongCentury.Tests/ClockTests.cs:9 | 36.0 s | 7 | AutoAdvancePlaysTwelveMonthsAndStopsOncePerCard (36 s) |
| 10 | LongCentury.Tests.MilitaryBattleFeedbackTests | sim/LongCentury.Tests/MilitaryBattleFeedbackTests.cs:11 | 23.0 s | 6 | NoteLandBattleUpdatesFrontsLossesAndWhy (9 s) |
| 11 | LongCentury.Tests.ConservationTests | sim/LongCentury.Tests/ConservationTests.cs:10 | 19.0 s | 2 | LevelZeroFactoriesPayNoPhantomIncomeForGbrAndChina (11 s) |
| 12 | LongCentury.Tests.EventStopTests | sim/LongCentury.Tests/EventStopTests.cs:9 | 15.0 s | 2 | AdvanceWaitsForTheCardChoice (9 s) |
| 13 | LongCentury.Tests.NewGameMonthZeroTests | sim/LongCentury.Tests/NewGameMonthZeroTests.cs:8 | 13.0 s | 2 | NewGameMatchesTheJsMonthZeroDump (7 s) |
| 14 | LongCentury.Tests.NoNationTagsTests | sim/LongCentury.Tests/NoNationTagsTests.cs:23 | 9.0 s | 1 | NoNationTagLiteralSitsInAComparison (9 s) |
| 15 | LongCentury.Tests.PopGroupsTests | sim/LongCentury.Tests/PopGroupsTests.cs:9 | 5.0 s | 4 | CapturedCopyEqualsJsObjectForEveryProvince (5 s) |
| 16 | LongCentury.Tests.MilitaryMonthTests | sim/LongCentury.Tests/MilitaryMonthTests.cs:10 | 2.1 s | 3 | TheatreAndArmyMonthsMatchFrozenReference (1 s) |
| 17 | LongCentury.Tests.ParityTests | sim/LongCentury.Tests/ParityTests.cs:15 | 2.0 s | 7 | NumbersMatchJavaScriptAnswerKey (2 s) |
| 18 | LongCentury.Tests.StepTests | sim/LongCentury.Tests/StepTests.cs:11 | 2.0 s | 3 | EveryExportTableRoundTrips (2 s) |
| 19 | LongCentury.Tests.CommandTests | sim/LongCentury.Tests/CommandTests.cs:9 | 1.1 s | 13 | AnotherActorUsesItsOwnSerialAndRepaysOnlyWhatItCanAfford (1 s) |
| 20 | LongCentury.Tests.TheatreTransferTests | sim/LongCentury.Tests/TheatreTransferTests.cs:10 | 1.0 s | 1 | TheatreTransfersAndRecruitmentMatchFrozenReference (1 s) |

## Seed-7 hash pins

None of the top 20 classes reads or asserts `tools/state_core_hash_cs.txt` or `sim/LongCentury.Tests/native-pins.txt`.
`NativeHashPinTests` is the class that owns that pin and it did not complete before the stop, so it has no time here.
Top-20 classes that use seed 7 data without touching the hash pin: ResumeBroadTests (rank 1, seed 7 GBR/CHI cases),
ResumeTests (rank 2, default seed 7), ResumeSeedMatrixTests (rank 3, one seed 7 GBR pair), TurnOrderMonthTests (rank 8,
seed 7 phase order), ParityTests (rank 17, seed 7 canonical-writer fixtures), StepTests (rank 18, seed 7 save-filter
fixtures) and CommandTests (rank 19, sets seed 7 for RNG).

## Not checked

- Tests and classes after the 10-minute stop, including the final VSTest total and any failures, are not known.
- VSTest detailed output gives per-test times, not per-class totals; class totals above are sums of per-test durations.
  Because test collections run in parallel, those sums are not wall-clock class times.
- Only Debug net9.0 on Windows with SDK 9.0.321 is measured; Release, the Godot suite and other SDKs/runtimes are not.
- Other agent test builds were running on the same machine during this run, so contention may have inflated timings.
- The seed-7 hash itself was not computed or checked here; this is a timing audit only.
