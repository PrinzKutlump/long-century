# War-end deal builder map (DP3, #1296, ledger B262)

Read-only audit of the JavaScript deal builder in `src/diplo.js` against the C# port. No code changes.

| JavaScript function | JavaScript line | C# counterpart | Result |
|---|---|---|---|
| `dealMenu` | `src/diplo.js:143` | `Diplomacy.PeaceTerms` — `sim/LongCentury.Sim/DiplomacyPeace.cs:63` | mapped |
| `dealVerdict` | `src/diplo.js:152` | `Diplomacy.JudgePeaceDeal` — `sim/LongCentury.Sim/DiplomacyPeace.cs:99` | mapped |
| `applyDeal` | `src/diplo.js:156` | `Diplomacy.ApplyPeaceDeal` — `sim/LongCentury.Sim/DiplomacyPeace.cs:116` | mapped |

`PeaceTerms` builds the `release` rows through `Diplomacy.ReleaseTerms` (`sim/LongCentury.Sim/DiplomacyPeace.cs:25`), the C# side of the JavaScript `releaseOptions` (`src/diplo.js:139`).

`ApplyPeaceDeal` uses `TakeProvince` (`sim/LongCentury.Sim/DiplomacySettlement.cs:38`) and `EndWar` (`sim/LongCentury.Sim/DiplomacySettlement.cs:151`). Those are shared helpers, not separate deal builders.

## Gaps

None of the three JavaScript functions is missing a C# counterpart. No follow-up code ticket is needed from this audit.

## How checked

- `python3 tools/fn.py dealMenu` -> `src/diplo.js:143`
- `python3 tools/fn.py dealVerdict` -> `src/diplo.js:152`
- `python3 tools/fn.py applyDeal` -> `src/diplo.js:156`
- `rg -n "PeaceTerms|JudgePeaceDeal|ApplyPeaceDeal" sim/LongCentury.Sim/DiplomacyPeace.cs` -> lines 63, 99 and 116.
