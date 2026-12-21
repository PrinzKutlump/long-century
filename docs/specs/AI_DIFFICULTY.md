# Spec: difficulty setting and the hard-AI test (AI3a #1486, AI3b #1487)

Status: PROPOSAL for owner approval, 21 Dec 2026. Ledger B434. It sets how hard the AI plays, so nothing is built until the owner approves the PR.
Owner decisions in force: Q10 "hard difficulty gives the AI a longer evaluator horizon, no cheats" (19 Dec); the merged evaluator spec `docs/specs/AI_EVALUATOR_DECISIONS.md` (horizon: easy `short` 3 months, normal `medium` 12, hard `long` 60; only the horizon differs); rule 1.

## Change to the old ticket text
AI3a's old acceptance said "hard horizon is twice normal". The approved evaluator spec already fixes hard at 60 months (five times normal), so AI3a no longer sets a horizon number. It adds the setting itself (where the choice is stored and checked). The horizon numbers stay in `AiEvaluateSettings.cs` (AI2b #1445), the single place for them.

## AI3a: the difficulty setting
New file `sim/LongCentury.Sim/Difficulty.cs`, test `sim/LongCentury.Tests/DifficultyTests.cs` (both new). Needs AI2b merged (the test reads its horizon months).
- `Difficulty.Levels` = `easy`, `normal`, `hard`.
- `Difficulty.Get(State state)` reads `state.G["difficulty"]`; missing or unknown means `normal` (same as AI2b).
- `Difficulty.Set(State state, string level)` writes `state.G["difficulty"]`; an unknown level throws `ArgumentException` (no silent default when writing).
- No other file is edited. The Godot picker and the new-game screen call `Set` in a later UI ticket (not part of the 15).
- Tests: Get on a fresh state is `normal`; Set/Get round trip for the three levels; Set("insane") throws; the horizon months from `AiEvaluateSettings` are strictly increasing easy < normal < hard (3, 12, 60 per the spec); no hidden bonus: `Difficulty.cs` contains no reference to income, treasury, production or combat fields (test lists the public members: exactly Levels, Get, Set).
- Seed 7: unchanged (the setting is absent, so normal).

## AI3b: the hard win-rate test
New file `sim/LongCentury.Tests/AiDifficultyTests.cs`. Needs AI3a and AI2c (evaluator merged and pinned).
"Win" has no game-over rule yet, so the test measures progress: for the 8 nations with the highest `stat.inc` at month 0 (picked by data, not by tag), the average growth of `stat.inc` over 60 months with all nations AI-controlled and seed 7.
- Runs: the same seed three times with `Difficulty.Set` easy, normal, hard (use the runner `ParityTests` uses to step months). About 60 months x 3; expected under a minute. Mark the test with the same trait the slow tests use (the worker finds it in `ParityTests`); if there is none, add `[Trait("Tier","full")]`.
- Bands (proposed): `growth(hard) / growth(normal)` between 1.00 and 1.50; `growth(easy) / growth(normal)` between 0.70 and 1.00.
- If a band fails the worker does NOT tune a number to pass: they put the three growth values in the PR body and comment on the ticket; the planner retunes the weights or the band.
- Seed 7: unchanged (test only). Command: `dotnet test sim/LongCentury.Tests --filter "FullyQualifiedName~AiDifficultyTests"`.

## Owner choices (pros and cons)
- Hard is only a longer horizon (60 months). Pro: honest difficulty, same rules and no cheats, as decided. Con: the effect may be weak for budget choices that pay back quickly; the band test shows it.
- Win rate measured as income growth of the top 8. Pro: needs no new victory rules. Con: it is a proxy; a later game-end rule can replace it.
- Band 1.00 to 1.50 for hard. Pro: wide enough to pass on a first build. Con: hard may be only slightly harder; the band can be tightened after a first run.
