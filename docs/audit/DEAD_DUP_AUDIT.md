# Dead and duplicate code audit (Phase 1, read-only)

Date: 21 Dec 2026 (main at `b3f98ba`). Ledger B300, ticket #1395, owner request #1281. Plan: [../HARDENING_PLAN.md](../HARDENING_PLAN.md).

Method: `python3` scanned `sim/LongCentury.Sim/**/*.cs` (88 files), `sim/LongCentury.Tests/**/*.cs` (64 files) and `godot/**/*.gd` (59 files).
Duplicate names were grouped across files; dead methods are non-private C# methods with no occurrence outside their declaration in production
(`sim/` or `godot/`) and no occurrence in tests; oversized files are over 600 lines in `sim/` or `godot/`. Reference counts are
text occurrences from `grep -rn "<Name>" sim/LongCentury.Sim sim/LongCentury.Tests godot` (declaration line included).

Status words: `Dead`, `Duplicate`, `Oversized`. Port labels: `Ported` (the C# code exists), `Partly`, `Missing`, `Dropped` (owner decision), `Unknown`. This pass is read-only; no file was deleted.

## Totals

| Measure | Number |
|---|---|
| Sim C# files scanned / test C# files / Godot GDScript files | 88 / 64 / 59 |
| Duplicate method-name groups found (all) | 48 |
| New duplicate helper groups in this report | 14 |
| Already-known duplicate helper names (inventory 2.5) | 16 |
| New dead methods (no production caller, no test) | 0 |
| Already-known dead/test-only methods (inventory 2.4) | 20 |
| New oversized files (>600 lines) | 0 |
| Already-known oversized files (inventory 2.6) | 2 (`Buildings.cs`, `Events.cs`; `Regional.cs` is now below 600) |

## New findings

### Duplicate helpers (new, not in inventory 2.5)

| Item (file:line) | What it is | Callers found (grep command/result) | Status | Port label |
|---|---|---|---|---|
| At (`Ai.cs:124, NationActions.cs:130, Projects.cs:252`) | list index helper in Ai/Projects; NationActions has a same-name metric helper | `grep -rn "At" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 30 hits (28 prod, 2 test) | Duplicate | Ported |
| ArmyStrength (`MilitaryMobilization.cs:271, TheatreOrders.cs:32`) | army strength helper in mobilisation and theatre orders | `grep -rn "ArmyStrength" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 17 hits (17 prod, 0 test) | Duplicate | Ported |
| Clamp (`EconIncome.cs:24, Helpers.cs:11`) | EconIncome wrapper that only forwards to Helpers.Clamp | `grep -rn "Clamp" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 69 hits (67 prod, 2 test) | Duplicate | Ported |
| Dormant (`Events.cs:39, History.FinalDecisions.cs:19`) | dormant-nation row lookup by display name | `grep -rn "Dormant" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 7 hits (7 prod, 0 test) | Duplicate | Ported |
| Find (`Events.cs:22, Politics.cs:16, War.cs:19`) | data-table row field lookup by key and name | `grep -rn "Find" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 12 hits (12 prod, 0 test) | Duplicate | Ported |
| FrontierLast (`Events.cs:46, History.FinalDecisions.cs:21`) | last FRONTIER_C set item | `grep -rn "FrontierLast" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 4 hits (4 prod, 0 test) | Duplicate | Ported |
| GreatPowers (`DiplomacyTreaties.cs:33, Events.HistoricalCards.cs:288`) | read G.gp list | `grep -rn "GreatPowers" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 13 hits (13 prod, 0 test) | Duplicate | Ported |
| KeyByLabel (`Events.cs:32, Politics.cs:26, War.cs:29`) | data-table key lookup by row display name | `grep -rn "KeyByLabel" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 24 hits (24 prod, 0 test) | Duplicate | Ported |
| Nation (`Events.cs:29, History.FinalDecisions.cs:17, Politics.cs:23, War.cs:26`) | nation tag lookup by display name from WORLD.nats | `grep -rn "Nation" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 98 hits (91 prod, 7 test) | Duplicate | Ported |
| NationTag (`Events.UnificationCards.cs:14, History.cs:34, NewGameBuild.cs:23, NewGameStart.cs:22, Regional.cs:14`) | nation tag lookup by display name (new H3d helper) | `grep -rn "NationTag" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 195 hits (195 prod, 0 test) | Duplicate | Ported |
| Object (`Canon.cs:177, Diplomacy.cs:11, GreatWar.cs:459`) | JsObject cast helper | `grep -rn "Object" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 72 hits (71 prod, 1 test) | Duplicate | Ported |
| Province (`Events.cs:30, Politics.cs:24, War.cs:27`) | province id lookup by display name from WORLD.provs | `grep -rn "Province" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 50 hits (48 prod, 2 test) | Duplicate | Ported |
| S (`Research.cs:16, Society.cs:18`) | Js.Str(o.Get(key)) helper | `grep -rn "S" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 87 hits (80 prod, 7 test) | Duplicate | Ported |
| SupplyLimit (`Military.cs:370, MilitaryMonthlySupply.cs:142`) | province supply capacity formula | `grep -rn "SupplyLimit" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 9 hits (9 prod, 0 test) | Duplicate | Ported |

Notes: same-name methods not counted as duplicate helpers because they are distinct operations or public entry points: `Add`, `Advice`, `Apply`, `Build`, `Dist`, `Evaluate`, `Ideology`, `Month`, `NewGame`, `Order`, `Pow`, `Rng`, `Roll`, `Run`, `Start`, `Table`; `Register*` are module initializers
(false positives for dead callers).

### Dead methods with no production caller and no test (new)

None new. The script found only `Register*` module-initializer methods (not dead) and the already-known `Events.Ev` and `Society.Households` below.

### Files over 600 lines (new)

None new. Only the already-known `sim/LongCentury.Sim/Buildings.cs` (925 lines) and `sim/LongCentury.Sim/Events.cs` (1021 lines) exceed 600 lines. `sim/LongCentury.Sim/Regional.cs` was 606 in inventory 2.6 and is now 591 lines (not oversized). No `godot/**/*.gd` file exceeds 600 lines.

## Already known (inventory 2.4, 2.5 and 2.6; not repeated as new)

### Already-known duplicate names

| Item (file:line) | What it is | Callers found (grep command/result) | Status | Port label |
|---|---|---|---|---|
| `Obj` (`Ai.cs:126, Campaign.cs:395, EconCore.cs:27, EconIncome.cs:23, Investment.cs:43, Research.cs:19, Society.cs:22`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "Obj" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 135 hits | Duplicate (already known) | Ported |
| `N` (`Ai.cs:125, Campaign.cs:394, Programmes.cs:254, Projects.cs:25, Research.cs:17, Society.cs:19`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "N" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 287 hits | Duplicate (already known) | Ported |
| `Num` (`Bonuses.cs:22, EconCore.cs:24, EconIncome.cs:21, Js.cs:14`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "Num" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 1409 hits | Duplicate (already known) | Ported |
| `Or0` (`EconCore.cs:25, EconIncome.cs:22, Js.cs:27`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "Or0" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 299 hits | Duplicate (already known) | Ported |
| `Nullish` (`Campaign.cs:391, EconCore.cs:26, Economy.cs:34`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "Nullish" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 14 hits | Duplicate (already known) | Ported |
| `Items` (`Ai.cs:127, Campaign.cs:396, Projects.cs:29, Research.cs:20`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "Items" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 72 hits | Duplicate (already known) | Ported |
| `Z` (`Programmes.cs:255, Research.cs:18, Society.cs:20`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "Z" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 73 hits | Duplicate (already known) | Ported |
| `Number` (`Canon.cs:70, Canon.cs:254, Diplomacy.cs:12`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "Number" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 159 hits | Duplicate (already known) | Ported |
| `List` (`Diplomacy.cs:10, GreatWar.cs:457, Js.cs:70, Society.cs:23`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "List" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 1626 hits | Duplicate (already known) | Ported |
| `Get` (`Investment.cs:39, Js.cs:68, JsObject.cs:51, Theatre.cs:23`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "Get" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 5030 hits | Duplicate (already known) | Ported |
| `BxAgg` (`Bonuses.cs:25, Buildings.cs:198`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "BxAgg" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 6 hits | Duplicate (already known) | Ported |
| `Owns` (`Events.cs:670, Regional.cs:336`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "Owns" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 25 hits | Duplicate (already known) | Ported |
| `IsWarship` (`MilitaryLand.cs:268, TheatreNavalStations.cs:23`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "IsWarship" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 15 hits | Duplicate (already known) | Ported |
| `WarSide` (`Events.cs:466, War.cs:66`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "WarSide" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 15 hits | Duplicate (already known) | Ported |
| `OwnedPops` (`History.cs:409, Money.cs:246`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "OwnedPops" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 12 hits | Duplicate (already known) | Ported |
| `Refuse` (`Commands.cs:205, DiplomacyOrders.cs:52, Programmes.cs:256`) | listed in PORT_AUDIT_INVENTORY 2.5 | `grep -rn "Refuse" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 40 hits | Duplicate (already known) | Ported |

### Already-known dead or test-only methods

| Item (file:line) | What it is | Callers found (grep command/result) | Status | Port label |
|---|---|---|---|---|
| `VoteOnLandRevenue` (`Politics.cs:73`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "VoteOnLandRevenue" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 9 hits (5 prod, 4 test) | test-only (already known) | Ported |
| `OrderLandMove` (`MilitaryLand.cs:87`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "OrderLandMove" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 5 hits (3 prod, 2 test) | test-only (already known) | Ported |
| `MoveLandArmies` (`MilitaryLand.cs:112`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "MoveLandArmies" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 9 hits (5 prod, 4 test) | test-only (already known) | Ported |
| `BldBestAll` (`Buildings.cs:365`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "BldBestAll" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 5 hits (3 prod, 2 test) | test-only (already known) | Ported |
| `ResearchStatus` (`ModernTables.cs:29`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "ResearchStatus" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 5 hits (3 prod, 2 test) | test-only (already known) | Ported |
| `CostStatus` (`ModernTables.cs:33`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "CostStatus" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 5 hits (3 prod, 2 test) | test-only (already known) | Ported |
| `CreditLimit` (`Money.cs:28`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "CreditLimit" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 5 hits (3 prod, 2 test) | test-only (already known) | Ported |
| `AdvanceStop` (`Campaign.cs:211`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "AdvanceStop" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 17 hits (9 prod, 8 test) | test-only (already known) | Ported |
| `BeginPunjabChallenge` (`Campaign.cs:229`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "BeginPunjabChallenge" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 3 hits (2 prod, 1 test) | test-only (already known) | Ported |
| `LandBattleTick` (`MilitaryBattle.cs:18`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "LandBattleTick" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 3 hits (2 prod, 1 test) | test-only (already known) | Ported |
| `ProposeCommercialTransit` (`DiplomacyTreaties.cs:186`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "ProposeCommercialTransit" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 9 hits (5 prod, 4 test) | test-only (already known) | Ported |
| `ListRegions` (`Theatre.cs:86`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "ListRegions" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 3 hits (2 prod, 1 test) | test-only (already known) | Ported |
| `Fronts` (`Theatre.cs:107`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "Fronts" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 5 hits (3 prod, 2 test) | test-only (already known) | Ported |
| `ComputeHash` (`Save.cs:40`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "ComputeHash" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 5 hits (3 prod, 2 test) | test-only (already known) | Ported |
| `NextDouble` (`Rng.cs:15`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "NextDouble" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 3 hits (2 prod, 1 test) | test-only (already known) | Ported |
| `SeaCheck` (`MilitaryTransport.cs:31`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "SeaCheck" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 3 hits (2 prod, 1 test) | test-only (already known) | Ported |
| `Ev` (`Events.cs:597`) | listed in PORT_AUDIT_INVENTORY 2.4; also PORT_GAP_SWEEP dead | `grep -rn "Ev" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 1 hits (1 prod, 0 test) | Dead (already known) | Ported |
| `SeedCash` (`Economy.cs:125`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "SeedCash" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 4 hits (3 prod, 1 test) | Dead (already known) | Ported |
| `StartLeaders` (`Military.cs:377`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "StartLeaders" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 4 hits (3 prod, 1 test) | Dead (already known) | Ported |
| `Households` (`Society.cs:575`) | listed in PORT_AUDIT_INVENTORY 2.4 | `grep -rn "Households" sim/LongCentury.Sim sim/LongCentury.Tests godot` -> 1 hits (1 prod, 0 test) | Dead (already known) | Ported |

### Already-known oversized files

| File (line) | What it is | Callers found (grep command/result) | Status | Port label |
|---|---|---|---|---|
| `sim/LongCentury.Sim/Buildings.cs:1` | 925 lines; listed in PORT_AUDIT_INVENTORY 2.6 | `wc -l sim/LongCentury.Sim/Buildings.cs` -> 925 | Oversized (already known) | Ported |
| `sim/LongCentury.Sim/Events.cs:1` | 1021 lines; listed in PORT_AUDIT_INVENTORY 2.6 | `wc -l sim/LongCentury.Sim/Events.cs` -> 1021 | Oversized (already known) | Ported |

## Proposed tickets (not filed)

- **Consolidate duplicate data/nation helpers**: move the shared `Find`, `KeyByLabel`, `Nation`, `Province`, `Dormant`, `FrontierLast`, `GreatPowers`, `Object`, `S`, `Clamp`, `At`, `SupplyLimit`, `ArmyStrength` and `NationTag` helpers
  into one shared helper class; keep one `NationTagsByName` lookup for the five H3d callers.
- **Address the two known oversized files**: `Buildings.cs` split is in ticket #1430 / PR #1606; `Events.cs` (now 1021 lines) still needs a split ticket or Size-approved plan.
- **Review the already-known dead and test-only methods** listed above (including `Events.Ev` and `Society.Households`) for deletion or a caller/test; no deletes were made here.

## Not checked

- C# and Godot behaviour of the duplicate helpers: not checked (this audit only finds same-name methods and counts references).
- Whether any dead/test-only method is reached through `Steps.Ported` names or reflection: not checked.
- Comments and string literals are included in the reference counts; line numbers are from this tree at `b3f98ba`.

