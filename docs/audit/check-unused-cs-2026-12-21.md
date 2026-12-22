# C# methods and classes with no sim callers (21 Dec 2026)

Audit for the cleanup plan: declarations in `sim/LongCentury.Sim/*.cs` whose names have no callers in the C# simulation.

## Summary

| Item | Count |
|---|---:|
| Declarations scanned (classes / methods) | 1194 (165 / 1029) |
| UNUSED (zero references in `sim/`) | 3 |
| TEST-ONLY (referenced only from `sim/LongCentury.Tests/`) | 27 |
| CHECK (runtime, reflection or non-sim host use needs a look) | 23 |
| **Total flagged** | **53** |

## Results by file

Command used for the per-name counts: `grep -rw <name> sim/` with the declaration line at `sim/LongCentury.Sim/<file>:<line>` excluded.
The scan found 1194 declarations (165 classes, 1029 methods) and flagged 53. Flagged names all have one declaration (`dupdecl=1`).

### AiEvaluateSettings.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 89 | method | `IndexUnit` | 2 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### Bills.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 109 | method | `Decide` | 3 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### Buildings.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 365 | method | `BldBestAll` | 2 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### Campaign.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 211 | method | `AdvanceStop` | 8 | TEST-ONLY | tests under sim/LongCentury.Tests only |
| 229 | method | `BeginPunjabChallenge` | 1 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### CommandBridge.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 17 | method | `View` | 7 | CHECK | called from godot/app/CampaignHost.cs outside sim/ |

### Data.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 74 | method | `FindExportDir` | 2 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### Difficulty.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 7 | class | `Difficulty` | 11 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### DiplomacyRelease.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 14 | method | `ReleaseOptions` | 1 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### DiplomacyTreaties.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 186 | method | `ProposeCommercialTransit` | 4 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### Events.DomesticCards.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 14 | method | `RegisterDomesticCards` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |

### Events.HistoricalCards.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 14 | method | `RegisterHistoricalCards` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |

### Events.UnificationCards.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 27 | method | `RegisterUnificationCards` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |

### Events.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 475 | method | `Ev` | 0 | UNUSED | zero references |

### GameClock.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 7 | class | `GameClock` | 7 | CHECK | used from godot/app/CampaignHost.cs outside sim/ |
| 14 | method | `SetSpeed` | 4 | CHECK | used from godot/app/CampaignHost.cs outside sim/ |
| 21 | method | `Pause` | 3 | CHECK | used from godot/app/CampaignHost.cs outside sim/ |
| 23 | method | `Resume` | 6 | CHECK | used from godot/app/CampaignHost.cs outside sim/ |
| 25 | method | `TogglePause` | 1 | TEST-ONLY | tests under sim/LongCentury.Tests only |
| 28 | method | `MonthsDue` | 8 | CHECK | used from godot/app/CampaignHost.cs outside sim/ |

### GreatWar.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 19 | method | `RegisterEntryChoice` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |

### History.FinalDecisions.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 37 | method | `RegisterFinalDecisions` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |

### History.FinancialDecisions.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 12 | method | `RegisterFinancialDecisions` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |

### History.LateDecisions.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 13 | method | `RegisterLateDecisions` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |

### History.PoliticalDecisions.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 13 | method | `RegisterPoliticalDecisions` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |

### History.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 131 | method | `RegisterEarlyDecisions` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |
| 277 | method | `RegisterMidCenturyDecisions` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |

### MilitaryBattle.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 18 | method | `LandBattleTick` | 7 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### MilitaryLand.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 87 | method | `OrderLandMove` | 2 | TEST-ONLY | tests under sim/LongCentury.Tests only |
| 112 | method | `MoveLandArmies` | 4 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### MilitaryTransport.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 31 | method | `SeaCheck` | 3 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### ModernTables.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 29 | method | `ResearchStatus` | 2 | TEST-ONLY | tests under sim/LongCentury.Tests only |
| 33 | method | `CostStatus` | 2 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### Money.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 40 | method | `CreditLimit` | 2 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### Politics.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 73 | method | `VoteOnLandRevenue` | 4 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### Regional.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 29 | method | `RegisterCompanyActions` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |
| 48 | method | `RegisterBombayDispatches` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |
| 104 | method | `RegisterPunjabDispatches` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |
| 149 | method | `RegisterWichaleAndBrazilDispatches` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |
| 222 | method | `RegisterSiamAndPacificDispatches` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |
| 342 | method | `RegisterPersiaAndKoreaDispatches` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |
| 421 | method | `RegisterLateRegionalDispatches` | 0 | CHECK | called by the runtime through [ModuleInitializer], not by name |

### Rng.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 15 | method | `NextDouble` | 1 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### Save.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 40 | method | `ComputeHash` | 2 | TEST-ONLY | tests under sim/LongCentury.Tests only |
| 202 | method | `Autosave` | 1 | TEST-ONLY | tests under sim/LongCentury.Tests only |
| 204 | method | `LoadSlot` | 1 | TEST-ONLY | tests under sim/LongCentury.Tests only |
| 212 | method | `DeleteSlot` | 1 | TEST-ONLY | tests under sim/LongCentury.Tests only |
| 221 | method | `ListSlots` | 2 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### Society.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 161 | method | `PerHead` | 0 | UNUSED | zero references |
| 570 | method | `Households` | 0 | UNUSED | zero references |

### Theatre.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 86 | method | `ListRegions` | 1 | TEST-ONLY | tests under sim/LongCentury.Tests only |
| 107 | method | `Fronts` | 1 | TEST-ONLY | tests under sim/LongCentury.Tests only |

### ToleranceLaw.cs

| Line | Kind | Name | sim/ refs | Status | Note |
|---:|---|---|---:|---|---|
| 7 | class | `ToleranceLaw` | 6 | TEST-ONLY | tests under sim/LongCentury.Tests only |

## What is not checked

- The count is textual (`grep -rw`) and does not parse C#, so it cannot tell an overload, delegate reference, reflection lookup by computed string, or an attribute-only hook from a normal call.
- `[ModuleInitializer]` methods are marked CHECK because the runtime calls them without a name reference; they are not dead just because no caller names them.
- Non-sim callers were checked only by exact word (`git grep -nw` in `data/`, `tools/`, `godot/`, `.github/`, `tests/`, `testdata/`): no flagged name appears in `data/`; `CommandBridge.View` and `GameClock` members are used by `godot/app/CampaignHost.cs` and are CHECK.
- Generated/build folders (`bin/`, `obj/`) and serialized/runtime string lookups are not scanned; data-table column names are not C# method names and were not matched.
- Only declarations under `sim/LongCentury.Sim/` are in scope; `godot/`, `tools/` and tests were used only as reference sources.
