# Math calls audit (B514, 2026-12-21)

Command (run from the repo root):

```sh
grep -rn -E "Math\.(Pow|Exp|Log|Log10|Sqrt|Round|Floor|Ceiling|Cbrt|Tanh|Sin|Cos|Atan2?)\b" sim/LongCentury.Sim
```

Hits found: **58** (raw grep lines). Classification: **47 YES**, **11 NO**, **0 CHECK**.

YES means the result is written to game state or controls a branch or loop that writes game state (so a platform difference can change the seed-7 hash). NO means it is only a comment, formatted text, or an error message. CHECK marks an unresolved case (none here).

## YES counts per file

| File | YES |
|---|---:|
| `sim/LongCentury.Sim/Ai.cs` | 1 |
| `sim/LongCentury.Sim/Buildings.cs` | 3 |
| `sim/LongCentury.Sim/BuildingsFactories.cs` | 0 |
| `sim/LongCentury.Sim/Campaign.cs` | 1 |
| `sim/LongCentury.Sim/CivilWarCheck.cs` | 2 |
| `sim/LongCentury.Sim/EconCore.cs` | 1 |
| `sim/LongCentury.Sim/EconIncome.cs` | 1 |
| `sim/LongCentury.Sim/Events.Handlers.cs` | 3 |
| `sim/LongCentury.Sim/Events.cs` | 3 |
| `sim/LongCentury.Sim/Helpers.cs` | 3 |
| `sim/LongCentury.Sim/Investment.cs` | 4 |
| `sim/LongCentury.Sim/Js.cs` | 1 |
| `sim/LongCentury.Sim/JsMath.cs` | 1 |
| `sim/LongCentury.Sim/Military.cs` | 4 |
| `sim/LongCentury.Sim/MilitaryBattle.cs` | 1 |
| `sim/LongCentury.Sim/MilitaryBattleFeedback.cs` | 0 |
| `sim/LongCentury.Sim/MilitaryMobilization.cs` | 3 |
| `sim/LongCentury.Sim/MilitarySeaCombat.cs` | 1 |
| `sim/LongCentury.Sim/MilitaryTransport.cs` | 0 |
| `sim/LongCentury.Sim/ModernAi.cs` | 1 |
| `sim/LongCentury.Sim/NewGameBuild.cs` | 1 |
| `sim/LongCentury.Sim/Politics.cs` | 4 |
| `sim/LongCentury.Sim/PoliticsMonth.cs` | 0 |
| `sim/LongCentury.Sim/Projects.cs` | 0 |
| `sim/LongCentury.Sim/Research.cs` | 1 |
| `sim/LongCentury.Sim/TheatreEvaluation.cs` | 3 |
| `sim/LongCentury.Sim/TheatreNavalOrders.cs` | 1 |
| `sim/LongCentury.Sim/TheatreOrders.cs` | 2 |
| `sim/LongCentury.Sim/World.cs` | 1 |
| **Total** | **47** |

## Every grep hit

| File | Line | Call | Function | Stored in state? | Note |
|---|---:|---|---|---|---|
| `sim/LongCentury.Sim/Ai.cs` | 80 | `Math.Floor` | `AiBuild` | YES | build-slot cap gates AI building orders |
| `sim/LongCentury.Sim/Buildings.cs` | 81 | `Math.Floor` | `BuildSlots` | YES | returned slot count used by construction orders |
| `sim/LongCentury.Sim/Buildings.cs` | 399 | `Math.Floor` | `NavBld` | YES | coal threshold gates a naval building |
| `sim/LongCentury.Sim/Buildings.cs` | 424 | `Math.Floor` | `AiBld` | YES | building-count cap gates AI building orders |
| `sim/LongCentury.Sim/BuildingsFactories.cs` | 56 | `Math.Floor` | `ToFixed2` | NO | formats only the failure message text |
| `sim/LongCentury.Sim/Campaign.cs` | 304 | `Math.Floor` | `MetricValue` | YES | factories agenda metric feeds goal/progress objects |
| `sim/LongCentury.Sim/CivilWarCheck.cs` | 45 | `Math.Ceiling` | `Start` | YES | rebel army loop count |
| `sim/LongCentury.Sim/CivilWarCheck.cs` | 47 | `Math.Floor` | `Start` | YES | rebel army loop count |
| `sim/LongCentury.Sim/EconCore.cs` | 117 | `Math.Pow` | `Run` | YES | PE power factor feeds farm/mine output stored in provinces |
| `sim/LongCentury.Sim/EconIncome.cs` | 179 | `Math.Exp` | `Run` | YES | artisan weight stored in province artW |
| `sim/LongCentury.Sim/Events.cs` | 220 | `Math.Ceiling` | `Mutiny` | YES | rebel unit count |
| `sim/LongCentury.Sim/Events.cs` | 221 | `Math.Ceiling` | `Mutiny` | YES | rebel unit count |
| `sim/LongCentury.Sim/Events.cs` | 312 | `Math.Floor` | `MkNation` | YES | election month stored on the new nation |
| `sim/LongCentury.Sim/Events.Handlers.cs` | 222 | `Math.Round` | `CivilWar` | YES | share count chooses breakaway provinces |
| `sim/LongCentury.Sim/Events.Handlers.cs` | 225 | `Math.Floor` | `CivilWar` | YES | RNG pick chooses a breakaway province |
| `sim/LongCentury.Sim/Events.Handlers.cs` | 236 | `Math.Ceiling` | `CivilWar` | YES | half count partitions given provinces |
| `sim/LongCentury.Sim/Helpers.cs` | 25 | `Math.Round` | `(comment)` | NO | comment only: warns against Math.Round |
| `sim/LongCentury.Sim/Helpers.cs` | 31 | `Math.Floor` | `Round` | YES | rounded value used throughout state arithmetic |
| `sim/LongCentury.Sim/Helpers.cs` | 50 | `Math.Floor` | `Pick` | YES | RNG floored pick selects a state item |
| `sim/LongCentury.Sim/Helpers.cs` | 58 | `Math.Floor` | `YearOf` | YES | year feeds date gates and report fields |
| `sim/LongCentury.Sim/Investment.cs` | 80 | `Math.Floor` | `InvestMonth` | YES | slot count feeds investment/building state |
| `sim/LongCentury.Sim/Investment.cs` | 176 | `Math.Floor` | `TryUpgrade` | YES | gate for a factory upgrade |
| `sim/LongCentury.Sim/Investment.cs` | 297 | `Math.Sqrt` | `LitCap` | YES | literacy cap feeds factory/investment state |
| `sim/LongCentury.Sim/Investment.cs` | 373 | `Math.Floor` | `ForeignInvest` | YES | gate for a foreign investment |
| `sim/LongCentury.Sim/Js.cs` | 54 | `Math.Pow` | `(comment)` | NO | XML comment mentions JsMath.Pow; matched as Math.Pow substring |
| `sim/LongCentury.Sim/Js.cs` | 55 | `Math.Pow` | `Pow` | YES | wrapper for JsMath.Pow; returned to economy callers |
| `sim/LongCentury.Sim/JsMath.cs` | 8 | `Math.Pow` | `(comment)` | NO | file comment mentions Math.pow/JsMath.Pow |
| `sim/LongCentury.Sim/JsMath.cs` | 137 | `Math.Sqrt` | `Pow` | YES | sqrt fast path returns into JsMath.Pow callers |
| `sim/LongCentury.Sim/JsMath.cs` | 275 | `Math.Exp` | `(comment)` | NO | XML comment mentions Math.exp/JsMath.Exp |
| `sim/LongCentury.Sim/Military.cs` | 401 | `Math.Sqrt` | `LeaderMonth` | YES | lead value stored on the country |
| `sim/LongCentury.Sim/Military.cs` | 404 | `Math.Ceiling` | `LeaderMonth` | YES | branch gates a new general |
| `sim/LongCentury.Sim/Military.cs` | 480 | `Math.Floor` | `RollGeneral` | YES | random general stat stored |
| `sim/LongCentury.Sim/Military.cs` | 495 | `Math.Floor` | `RollGeneral` | YES | general age stored |
| `sim/LongCentury.Sim/MilitaryBattle.cs` | 181 | `Math.Floor` | `LandFire` | YES | damage multiplier feeds battle state |
| `sim/LongCentury.Sim/MilitaryBattleFeedback.cs` | 143 | `Math.Floor` | `BattleRatio` | NO | returns formatted ratio text |
| `sim/LongCentury.Sim/MilitaryMobilization.cs` | 47 | `Math.Floor` | `MobilizationPlan` | YES | mobilization count used by the plan |
| `sim/LongCentury.Sim/MilitaryMobilization.cs` | 164 | `Math.Ceiling` | `RaiseMobilizedUnits` | YES | target count raises or removes pops |
| `sim/LongCentury.Sim/MilitaryMobilization.cs` | 172 | `Math.Floor` | `RaiseMobilizedUnits` | YES | count cap for raised units |
| `sim/LongCentury.Sim/MilitarySeaCombat.cs` | 45 | `Math.Floor` | `NavalFire` | YES | damage multiplier feeds battle state |
| `sim/LongCentury.Sim/MilitaryTransport.cs` | 57 | `Math.Floor` | `SeaCheck` | NO | text field only |
| `sim/LongCentury.Sim/MilitaryTransport.cs` | 113 | `Math.Floor` | `PrepareMovementLeg` | NO | display error string only |
| `sim/LongCentury.Sim/ModernAi.cs` | 46 | `Math.Sqrt` | `Power` | YES | distance comparison chooses a rival for AI decisions |
| `sim/LongCentury.Sim/NewGameBuild.cs` | 466 | `Math.Floor` | `SpreadForces` | YES | initial force distribution count stored |
| `sim/LongCentury.Sim/Politics.cs` | 246 | `Math.Ceiling` | `FranchiseConcession` | YES | cost stored in returned concession object |
| `sim/LongCentury.Sim/Politics.cs` | 399 | `Math.Ceiling` | `Uprisings` | YES | uprising loop count changes state |
| `sim/LongCentury.Sim/Politics.cs` | 401 | `Math.Floor` | `Uprisings` | YES | uprising loop count changes state |
| `sim/LongCentury.Sim/Politics.cs` | 504 | `Math.Floor` | `NewBreakawayNation` | YES | election month stored on new nation |
| `sim/LongCentury.Sim/PoliticsMonth.cs` | 125 | `Math.Floor` | `ModernisationOrder` | NO | refusal message text only |
| `sim/LongCentury.Sim/Projects.cs` | 252 | `Math.Floor` | `At` | NO | index check used only for a modernisation message name |
| `sim/LongCentury.Sim/Research.cs` | 43 | `Math.Log10` | `Points` | YES | research point total feeds research state |
| `sim/LongCentury.Sim/TheatreEvaluation.cs` | 67 | `Math.Sqrt` | `Calculate` | YES | scale feeds AI theatre evaluation |
| `sim/LongCentury.Sim/TheatreEvaluation.cs` | 389 | `Math.Floor` | `ApplyAiStances` | YES | inf/cav counts stored in stance orders |
| `sim/LongCentury.Sim/TheatreEvaluation.cs` | 390 | `Math.Floor` | `ApplyAiStances` | YES | art count stored in stance orders |
| `sim/LongCentury.Sim/TheatreNavalOrders.cs` | 240 | `Math.Ceiling` | `ApplyAiStations` | YES | committed fleet count feeds naval orders |
| `sim/LongCentury.Sim/TheatreOrders.cs` | 266 | `Math.Ceiling` | `RunOrders` | YES | keep count splits units into orders |
| `sim/LongCentury.Sim/TheatreOrders.cs` | 307 | `Math.Floor` | `RunOrders` | YES | capacity feeds province movement orders |
| `sim/LongCentury.Sim/World.cs` | 86 | `Math.Sqrt` | `(comment)` | NO | comment only about Hypot |
| `sim/LongCentury.Sim/World.cs` | 104 | `Math.Sqrt` | `Hypot` | YES | distance helper feeds AI/unit movement decisions |

## Not checked, and why

- The regex matches `Math.*` anywhere in the line, including inside `JsMath.Pow`, `JsMath.Exp` and `JsMath.Log10`, and inside comments; those hits are listed and marked NO or handled as the wrapper/fast path above.
- Only files under `sim/LongCentury.Sim` were scanned, because that is the scope of the ticket command. Tests, `tools/`, GDScript, docs, the JS reference and `.github/` were not scanned.
- The audit is by source inspection (call site, function, and whether the value flows to state); it does not run the two platforms or compare their libm bit-for-bit, and it does not prove that every YES path is reached on seed 7.
- `MathF.*`, arithmetic operators, and other .NET math APIs outside the regex were not checked because the ticket names only the pattern above.
