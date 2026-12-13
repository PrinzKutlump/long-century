# Reach proof: C# methods with no production caller (§2.4)

GD45 (#1350, Ledger B281). Read-only audit of the 20 methods listed in
`docs/audit/PORT_AUDIT_INVENTORY.md` §2.4. No code change.

## Search terms and scope

- `Steps.Ported`: the dictionary in `sim/LongCentury.Sim/Steps.cs` and every
  `Steps.Ported[...] = ...` assignment (Bonuses, EconCore, Economy, Freight, Investment,
  LandRevenue, ModernMonth, Money, Turn).
- Reflection: `GetMethod`, `MethodInfo`, `.Invoke(`, `nameof(`.
- Bare method name of each entry in every `.cs`, `.gd`, `.js`, `.mjs`, `.py`, `.json`,
  `.csproj` and `.yml` under `sim/`, `godot/`, `tools/` and `src/`, excluding `.git`,
  `bin`, `obj`, `node_modules`, `dist`, `.godot`, `docs/` and `.github/`.
- Tests are the `sim/LongCentury.Tests/` tree.

No reflection is used for any of these names: the only `Invoke` calls are delegate
invocations (`JulyCard`, event builders, `Westernise`, `CompanyLahore`) and the only
`nameof` is in an `ArgumentOutOfRangeException` in `Campaign.cs`. None of the 20 names is
a key in `Steps.Ported` or appears in a `Steps.Ported` lambda.

| Method | File:line | Verdict | Evidence |
|---|---|---|---|
| `Politics.VoteOnLandRevenue` | `Politics.cs:23` | test-only | `PoliticsTests.cs:35,40,43,48` |
| `MilitaryLand.OrderLandMove` | `MilitaryLand.cs:87` | test-only | `LandOperationsTests.cs:22`, `MilitaryLandTests.cs:34` |
| `MilitaryLand.MoveLandArmies` | `MilitaryLand.cs:112` | test-only | `LandOperationsTests.cs:35`, `MilitaryLandTests.cs:40,47,50` |
| `Buildings.BldBestAll` | `Buildings.cs:365` | test-only | `BuildingsTests.cs:253-254` |
| `ModernTables.ResearchStatus` | `ModernTables.cs:29` | test-only | `ModernTablesTests.cs:53,55` |
| `ModernTables.CostStatus` | `ModernTables.cs:33` | test-only | `ModernTablesTests.cs:54,56` |
| `Money.CreditLimit` | `Money.cs:28` | test-only | `MoneyTests.cs:23,25` |
| `Campaign.AdvanceStop` | `Campaign.cs:202` | test-only | `AiCampaignTests.cs:185-198` |
| `Campaign.BeginPunjabChallenge` | `Campaign.cs:220` | test-only | `AiCampaignTests.cs:217` |
| `MilitaryBattle.LandBattleTick` | `MilitaryBattle.cs:18` | test-only | `LandOperationsTests.cs:36` |
| `DiplomacyTreaties.ProposeCommercialTransit` | `DiplomacyTreaties.cs:186` | test-only | `DiplomacyTreatiesTests.cs:44,46`, `DiplomacyOrdersTests.cs:137,142` |
| `Theatre.ListRegions` | `Theatre.cs:86` | test-only | `TheatreStateTests.cs:32` |
| `Theatre.Fronts` | `Theatre.cs:107` | test-only | `TheatreStateTests.cs:33` |
| `Save.ComputeHash` | `Save.cs:40` | test-only | `SaveTests.cs:40,49` |
| `Rng.NextDouble` | `Rng.cs:15` | test-only | `RngTests.cs:21` |
| `MilitaryTransport.SeaCheck` | `MilitaryTransport.cs:31` | test-only | `TransportTests.cs:28` |
| `Economy.SeedCash` | `Economy.cs:125` | reached | `NewGameBuild.cs:185` (the new-game builder; `State.NewGame` entry; NG4 wires Godot) |
| `Military.StartLeaders` | `Military.cs:377` | reached | `NewGameBuild.cs:180` (same path) |
| `Events.Ev` | `Events.cs:503` | dead | no caller in code or tests (matches the sweep) |
| `Society.Households` | `Society.cs:470` | dead | no caller in code or tests |

## Counts

- Reached: 2 (`Economy.SeedCash`, `Military.StartLeaders`).
- Test-only: 16.
- Dead: 2 (`Events.Ev`, `Society.Households`).

The inventory's "neither" bucket for `SeedCash` and `StartLeaders` is resolved: NG3
(#1292) gave both a production caller in `NewGameBuild.NewGame`. That entry point is
currently reached from tests only; NG4 (#1322) wires the Godot New game button to it.

## Dead candidates for the owner

- `Events.Ev` (`Events.cs:503`) — already flagged by the sweep.
- `Society.Households` (`Society.cs:470`) — newly confirmed.

Deleting either needs its own ticket; this PR changes no code.
