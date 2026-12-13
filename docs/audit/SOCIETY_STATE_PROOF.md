# society.js and state.js counterparts in C# (GD41, #1346, ledger B277)

Read-only proof for the 14 names in `src/society.js` and the 7 in `src/state.js` that the port sweep matched by script only. No code changes.

| JavaScript (line) | Verdict | C# counterpart | Reason |
|---|---|---|---|
| `shiftType` (17) | Ported | `Society.Shift` (`sim/LongCentury.Sim/Society.cs:125`) | Moves people between pop types; `moveTo` is `Society.MoveTo` (`:100`). |
| `ideoTarget` (19) | Ported | `Society.Ideology` (`Society.cs:159`) | Builds the target ideology shares from the pop. |
| `litOf` (47) | Ported | `Society.Literacy` (`Society.cs:147`); new-game copy `NewGameBuild.LitOf` (`NewGameBuild.cs:314`) | Weighted literacy by province; the runtime and new-game copies agree. |
| `jobsMonth` (49) | Ported | `Society.Jobs` (`Society.cs:311`) | Provincial jobs and wages. |
| `facLvl` (66) | Ported | `Society.Levels` (`Society.cs:27`) | Sum of factory levels. |
| `soldiersWanted` (67) | Ported inlined | `Society.Jobs` (`Society.cs:380`) | The `_men * 1.08 * p.pop / stat.pop` formula is inlined in the jobs block. |
| `migrateIn` (69) | Ported | `Society.Migrate` (`Society.cs:390`) | Internal migration; `emigrate` is `Society.Emigrate` (`:421`). |
| `techCost` (88) | Ported | `Research.Cost` (`Research.cs:49`) | Cost from year, status and modifiers. |
| `techAvail` (89) | Ported | `Research.Available` (`Research.cs:56`) | Not owned and within the year window. |
| `pickTech` (90) | Ported | `Research.Pick` (`Research.cs:138`) | Weighted AI research pick. |
| `techReady` (100) | Ported | `Research.Ready` (`Research.cs:59`) | Prerequisites and year window. |
| `resChainOk` (102) | Ported | `Research.ChainOk` (`Research.cs:63`) | Queue prerequisites in order. |
| `provincialIndustryJobs` (121) | Ported inlined | `Society.Jobs` (`Society.cs:331`) | The craft/clerk shift block is inlined in jobs. |
| `provincialHouseholds` (132) | Ported | `Society.Households` (`Society.cs:470`) | Same population, workforce, vacancy and income fields. |
| `mkPop` (32) | Ported | `NewGameBuild.MkPop` (`NewGameBuild.cs:33`) | New-game pop record with the same fields and order. |
| `baseIdeo` (33) | Ported | `NewGameBuild.BaseIdeo` (`NewGameBuild.cs:41`) | Starting ideology weights. |
| `genPops` (35) | Ported | `NewGameBuild.GenPops` (`NewGameBuild.cs:68`) | New-game province pops. |
| `validateSaveVersion` (80) | Dropped on purpose | `Save.Deserialize` (`Save.cs:107`; schema/ruleset at `:152`) | Old saves are not imported (owner B123, `Save.cs` header), so this legacy version check is not a gap. |
| `startForces` (92) | Ported | `NewGameBuild.StartForces` (`NewGameBuild.cs:331`) | Starting armies and fleets. |
| `spreadForces` (105) | Ported | `NewGameBuild.SpreadForces` (`NewGameBuild.cs:349`) | Spreads the starting armies. |
| `ensureExt` (118) | Ported | `NewGameBuild.EnsureExt` (`NewGameBuild.cs:129`) | Extension defaults. |

## Counts

- Ported: 18
- Ported inlined: 2 (`soldiersWanted`, `provincialIndustryJobs`)
- Gap: 0
- Dropped on purpose: 1 (`validateSaveVersion`)

No Gap row exists, so there is no proposed ticket title from this proof.

## How checked

`python3 tools/fn.py <name>` for each JS body and `rg -n` in `sim/LongCentury.Sim` for the C# names. Line numbers are from this tree. No `src/` file was changed.
