# Spec: which AI decisions use the game-theory evaluator (#1341, #1444 AI2a, #1445 AI2b, #1446 AI2c)

Status: PROPOSAL for owner approval, 21 Dec 2026. Ledger B432. It changes how every AI nation plays, so nothing is built until the owner approves the PR.
Owner decisions in force: Q1 "building and budget decisions use the evaluator first" (19 Dec), #1341 approved (20 Dec), Q10 "hard difficulty gives the AI a longer evaluator horizon, no cheats" (19 Dec), rule 1 (same rules for every nation).

## The list
| decision | in 1.0 now | where it lives today | ticket |
|---|---|---|---|
| Budget: tax shares, spending shares, tariff step | YES | `Ai.AiBudget` (Ai.cs 16 to 71) | #1341 |
| Building choice: which building in which province | YES | `Buildings.AiBld` (Buildings.cs, from line 417) | AI2a #1444 |
| Research pick | LATER, needs a new owner yes | `Research.Pick` | not ticketed |
| Bill proposals (after POL3c) | LATER | not built | not ticketed |
| Borrowing and bond issue (after FIN2) | LATER | not built | not ticketed |
| War, peace, alliances | NOT in 1.0 (diplomacy has its own scoring) | Diplomacy*.cs | none |
| Army and navy orders, events, great works, rail, factories | NOT (rules stay as they are) | Theatre*.cs, Events*.cs, `AiBuild` rail and factory branches | none |

Rail and factory branches inside `AiBuild` keep their rules; only the ordinary building choice (`AiBld`) goes through the evaluator.

## Shared setting (AI2b #1445, now the first ticket in the chain)
New file `sim/LongCentury.Sim/AiEvaluateSettings.cs`, test `sim/LongCentury.Tests/AiEvaluateSettingsTests.cs`.
- `Horizon(state)`: reads `state.G["difficulty"]` (missing means normal): easy gives `short`, normal gives `medium`, hard gives `long`. Months per key for effects: short 3, medium 12, long 60. No hidden bonuses: only the horizon changes (Q10).
- `Weights(govId)`: one table by government type (`GOVS` ids), identical for every nation of that type: order money, welfare, legitimacy, autonomy, prestige.
| gov | money | welfare | legitimacy | autonomy | prestige |
|---|---|---|---|---|---|
| abs | 1.0 | 0.4 | 1.2 | 1.0 | 0.8 |
| const | 1.0 | 0.7 | 1.0 | 0.8 | 0.8 |
| dem | 1.0 | 1.2 | 0.9 | 0.6 | 0.6 |
| pres | 1.0 | 0.6 | 1.0 | 0.9 | 1.0 |
| prol | 0.8 | 1.0 | 0.8 | 1.0 | 0.8 |
| fasc | 0.8 | 0.3 | 0.8 | 1.0 | 1.4 |
- Effect units: one unit of money is one year of the nation's income (`stat.inc x 12`); welfare, legitimacy, autonomy and prestige are index points divided by 100. This keeps the five metrics comparable.
- Test: horizon for the three difficulties; weights exist for every `GOVS` id; unknown difficulty acts as normal.

## Budget (#1341) candidate moves
Adapter in new file `sim/LongCentury.Sim/AiEvaluateBudget.cs`; `Ai.AiBudget` calls it (edit only from line 16 to the end of that method). Candidates are the steps `AiBudget` already takes: tax class 0, 1, 2 up or down one `step`; spending `edu`, `adm`, `mil` up or down one `step`; tariff up or down 0.01; and `wait` (always present, wins ties). Legal means inside today's limits (tax caps .45, .5, .65; spending floors .3, .4, .35; tariff between the trade-policy minimum and maximum). At most 17 actions. The voluntary default stays a separate dice roll, outside the evaluator. No replies (no counterparty).
Effects per horizon `H` months, in the units above (constants in `AiEvaluateSettings.cs`, tuning, not owner choices):
- Tax class up by s: money +s x yield-base x H; legitimacy -0.5 x s x 100 / 100; welfare -0.3 x s. Down is the mirror image.
- Spending class up by s: money -s x spend-base x H; edu raises welfare +0.4 x s, adm raises autonomy +0.3 x s, mil raises prestige +0.2 x s. Down is the mirror image.
- Tariff up by 0.01: money +0.01 x trade-base x H; welfare -0.1 x 0.01 x 100 / 100; prestige 0.
Test cases (fixtures, since the evaluator is not meant to copy the old rule exactly): (1) empty treasury and deficit: pick raises income or cuts spending; (2) big surplus: pick cuts a tax or raises edu; (3) deep debt with high mil: pick lowers mil; (4) balanced: `wait`.

## Building (AI2a #1444) candidate moves
Adapter in new file `sim/LongCentury.Sim/AiEvaluateBuild.cs`; `Buildings.AiBld` calls it in place of the weighted-random best-score pick (edit only `AiBld`). Needs the Buildings split (#1430, H3d2) merged first, because both edit `Buildings.cs`. Shortlist: every `(province, building)` that `BldCan` allows and whose net `BldPay` is above 0 and whose cost is at most 25% of the treasury (today's filter), sorted by `BldPay.score`, top 64. Effects at horizon H: money = `net x H - BldMoney(cost)` (in year-of-income units); welfare = jobs added x 0.01 x H / 12; prestige = the building's prestige if it has one; the rest 0. The existing 30% chance gate and the naval-building branch stay as they are, so build speed does not change by accident.
Test: with fixed state the evaluator picks the highest money-plus-welfare option at long horizon and a faster payback at short horizon.

## Seed pin (AI2c #1446)
Files: `tools/state_core_hash.txt`, `tools/state_hash.txt` only. After #1341 and AI2a are merged, run seed 7 for 1200 months, write the new hashes and the reason in the PR body. Test: `dotnet test sim/LongCentury.Tests --filter "FullyQualifiedName~ParityTests"`.

## Order
AI2b #1445 first, then #1341 and (after H3d2 #1430 merged) AI2a #1444 in parallel, then AI2c #1446.

## Owner choices (pros and cons)
- Only budget and buildings in 1.0 (proposed, per Q1). Pro: small, testable, easy to roll back. Con: AI wars and research stay old-style.
- Easy short, normal medium, hard long horizon. Pro: honest difficulty with no cheating. Con: players may not notice the difference at first.
- Weights by government type. Pro: nations differ through data, not tags. Con: six rows decide the AI's character; they are cheap to retune.
