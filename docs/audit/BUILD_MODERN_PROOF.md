# build.js, modern.js and politics.js counterparts in C# (GD43, #1348, ledger B279)

Read-only proof for the 9 names in `src/build.js`, the 5 in `src/modern.js` and `ideoOK`
in `src/politics.js` that the port sweep matched by script only. No code changes.

| JavaScript (line) | Verdict | C# counterpart | Reason | Proposed ticket (gap only) |
|---|---|---|---|---|
| `mkB` (15) | Ported | `Projects.Up` (`sim/LongCentury.Sim/Projects.cs:283`); data `data/export/BLD.json` | The 19 `mkB` definitions ship as BLD rows; defaults are `Buildings.Level` (`Buildings.cs:94`) and `Projects.BxUp` (`Projects.cs:295`). | — |
| `projProgress` (117) | Gap | none | No C# method computes `1 - left/cost`; the view exposes no project progress. | Port build/modern view helpers |
| `buildPercent` (119) | Gap | none | No C# formatter for the capped 0-99% label; `TheatreEvaluation.Percent` (`:284`) is another rule. | Port build/modern view helpers |
| `ownsAny` (120) | Ported inlined | `Buildings.GwOk`, local `Any` (`Buildings.cs:549`) | The any-owner test is a local function inside the great-work condition. | — |
| `gwNeed` (143) | Gap | none | `GwOk` re-checks the conditions, but `GwStart` only says "We do not meet the conditions."; the missing-work text is never built. | Port build/modern view helpers |
| `annexTarget` (216) | Ported inlined | `History.AiDecisions.AnnexSphereMember` (`History.AiDecisions.cs:113`) | The target search (alive, sphere, refuse, culture, relations, population) is the LINQ predicate. | — |
| `unifyCount` (217) | Ported inlined | `History.AiDecisions.FormDecisionUnion` (`History.AiDecisions.cs:140`) | Counts the UNIFY need provinces held directly or through a sphere. | — |
| `decState` (218) | Ported inlined | `History.AiDecisions.AiDecisionsMonth` (`History.AiDecisions.cs:31-33`) | Tag, once and year checks are separate guards; eligibility (`ok`) is the per-decision guard in `TryAiDecision`. | — |
| `takeDecision` (219) | Ported inlined | `History.AiDecisions.TryAiDecision` (`History.AiDecisions.cs:39`); `History.RecordDecision` (`History.cs:423`) | Effects, `decDone`, message, log and `popV` are in these two methods; no player decision command is wired yet. | — |
| `modUnitX` (26) | Ported inlined | `MilitaryBattle.BattleUnitStat` (`MilitaryBattle.cs:133`) | Infantry gets +10% with a1, artillery 0.75 until civilised or a2, otherwise 1. | — |
| `modMobX` (27) | Ported inlined | `MilitaryMobilization` rate (`MilitaryMobilization.cs:38`) | a3 gives the 1.2 factor; the same JS line's `modTradeX` is `Bonuses.ModTradeX` (`Bonuses.cs:79`). | — |
| `modEffect` (29) | Ported | `PoliticsMonth.ApplyModernisationEffect` (`PoliticsMonth.cs:150`) | d2 adds 10% tax collection, d3 adds 2 prestige. | — |
| `modReformOrder` (34) | Ported | `PoliticsMonth.ModernisationOrder` (`PoliticsMonth.cs:107`) | Checks `modCan` first, then spends points, appends `modRef`, raises `modern`, sets `modLast`, bumps and applies the effect. | — |
| `modTable` (50) | Gap | `ModernAi.Evaluate` / `Plan` (`ModernAi.cs:99`, `:117`) cover the score and pick | No C# builder for the Reform / Wait / Other-track rows or the assumption sentence; Godot has none either. | Port build/modern view helpers |
| `ideoOK` (10) | Ported inlined | `Politics.Votes` (`Politics.cs:67`) | An ideology is enabled when `IDEOS[k].y <= year`; the same test is in `Movements` (`Politics.cs:309`). | — |

## Counts

- Ported: 3 (`mkB`, `modEffect`, `modReformOrder`)
- Ported inlined: 8 (`ownsAny`, `annexTarget`, `unifyCount`, `decState`, `takeDecision`, `modUnitX`, `modMobX`, `ideoOK`)
- Gap: 4 (`projProgress`, `buildPercent`, `gwNeed`, `modTable`)
- Dropped on purpose: 0

All four Gap rows propose one follow-up ticket: "Port build/modern view helpers
(`projProgress`, `buildPercent`, `gwNeed`, `modTable`)". No ticket is filed by this PR and no
code changes.

## How checked

`python3 tools/fn.py <name>` for each JS body and `rg -n` in `sim/LongCentury.Sim` for the C#
names. Line numbers are from this tree. No `src/` file was changed, so the seed-7 state hash
is unchanged.
