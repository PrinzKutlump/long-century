# Data use audit (Phase 1, read-only)

Date: 21 Dec 2026. Ledger B298, ticket #1393, owner request #1281, plan [../HARDENING_PLAN.md](../HARDENING_PLAN.md) section H1.1. Main at `fc0b3c4`. No code, data, tools or seed-7 hash changed; only this report is added.

Method: Python scanned every quoted table name in `sim/LongCentury.Sim/**/*.cs`, `sim/LongCentury.Tests/**/*.cs` and `godot/**/*.gd`,
then cross-checked `data/export/index.json` (93 table files, 28 constants), `$ref` entries in `data/export/*.json`, and the loaders
in `sim/LongCentury.Sim/Data.cs:58,68`. Equivalent grep commands: `grep -rnE '"NAME"' sim/LongCentury.Sim --include='*.cs'`,
`grep -rnE '"NAME"' sim/LongCentury.Tests --include='*.cs'`, `grep -rnE '"NAME"' godot --include='*.gd'`, and
`grep -n '\$ref' data/export/*.json` for each of the 93 table names. `Data.Load` (`Data.cs:55-70`) reads every table file and
`constants.json`; 'Used' below means production C# code names the table (line shown) or a used table `$ref`s it. Godot production
code has no direct `data/export` read; `godot/ui/nation_sheet.gd:125-126` matched `ECON`/`TRADE` only as translation categories and is
excluded. `godot/tests/dispatch_event_test.gd:35-36` reads `EVENTS` and `HISTORY_DISPATCHES` in tests. Files are
`data/export/<name>.json`; sizes are bytes. Not checked: JS `src/` use (frozen answer key), C# reflection or other dynamic table-name
construction, and whether an unused table is still wanted by a future ticket.

## Totals

- Files in `data/export/`: 95 (`93` table files + `constants.json` + `index.json`).
- Table files Used: **68** (production readers or used `$ref`), Unused: **25**, Only in tests: **0**.
- `constants.json`: Used in production for 12 of 28 keys; 1 key only in tests (MODEL_REV); 15 keys unreferenced (15 keys). `index.json`: Used (`Data.cs:58`).
- Labels for table files: Ported **68**, Partly **0**, Missing **25**, Dropped **0**, Unknown **0** (Only in tests would be Partly; none).
- Unused files total size: **11405 bytes** across 25 files; none deleted.

## 1. Table

Readers list all code references (sim, sim tests, godot tests) plus used `$ref` sources; rows split at `;` when long.

| File | Table | Readers (file and line) or none | Status | Label |
|---|---|---|---|---|
| `AGENDA_FOCUS.json` | AGENDA_FOCUS | sim/LongCentury.Sim/Campaign.cs:287 | Used | Ported |
| `AGENDA_METRICS.json` | AGENDA_METRICS | sim/LongCentury.Sim/Campaign.cs:317 | Used | Ported |
| `AI_DEC.json` | AI_DEC | sim/LongCentury.Sim/History.AiDecisions.cs:17 | Used | Ported |
| `ARTISAN_GOODS.json` | ARTISAN_GOODS | sim/LongCentury.Sim/EconCore.cs:73; sim/LongCentury.Sim/EconIncome.cs:33; sim/LongCentury.Sim/Economy.cs:348 | Used | Ported |
| `A_TARGET.json` | A_TARGET | sim/LongCentury.Sim/Economy.cs:96 | Used | Ported |
| `BGRP.json` | BGRP | none | Unused | Missing |
| `BLD.json` | BLD | sim/LongCentury.Sim/Bonuses.cs:28; sim/LongCentury.Sim/Buildings.cs:13,47,54,104,192,206,341,368,435,445,447; sim/LongCentury.Sim/Commands.cs:114 | Used | Ported |
| `BLD.json` | BLD | sim/LongCentury.Sim/Projects.cs:37,44,228,287; sim/LongCentury.Tests/BuildingsTests.cs:162,236; sim/LongCentury.Tests/InvestmentTests.cs:38 | Used | Ported |
| `BUILD_COST.json` | BUILD_COST | none | Unused | Missing |
| `CITIZEN.json` | CITIZEN | none | Unused | Missing |
| `CMD_KINDS.json` | CMD_KINDS | none | Unused | Missing |
| `COMMAND_STALE.json` | COMMAND_STALE | none | Unused | Missing |
| `COMPANY_DISTRICTS.json` | COMPANY_DISTRICTS | sim/LongCentury.Sim/LandRevenue.cs:68,78; sim/LongCentury.Sim/Regional.cs:43 | Used | Ported |
| `CULG.json` | CULG | none | Unused | Missing |
| `DEC.json` | DEC | sim/LongCentury.Sim/Events.HistoricalCards.cs:163; sim/LongCentury.Sim/History.AiDecisions.cs:16; sim/LongCentury.Sim/PoliticsMonth.cs:13 | Used | Ported |
| `DORMANT.json` | DORMANT | sim/LongCentury.Sim/DiplomacyClaims.cs:29; sim/LongCentury.Sim/DiplomacyPeace.cs:22; sim/LongCentury.Sim/DiplomacySettlement.cs:231; sim/LongCentury.Sim/Events.cs:658 | Used | Ported |
| `DORMANT.json` | DORMANT | sim/LongCentury.Sim/Politics.cs:534; sim/LongCentury.Sim/PoliticsMonth.cs:89 | Used | Ported |
| `EARLY_COL.json` | EARLY_COL | sim/LongCentury.Sim/DiplomacyClaims.cs:107 | Used | Ported |
| `ECON.json` | ECON | sim/LongCentury.Sim/Ai.cs:93; sim/LongCentury.Sim/Investment.cs:79,162,346; sim/LongCentury.Sim/Projects.cs:121; sim/LongCentury.Sim/Society.cs:481 | Used | Ported |
| `EMIG_DEST.json` | EMIG_DEST | sim/LongCentury.Sim/Society.cs:530 | Used | Ported |
| `EVENTS.json` | EVENTS | godot/tests/dispatch_event_test.gd:35; sim/LongCentury.Sim/Events.cs:503,526; sim/LongCentury.Sim/History.cs:34,469,475; sim/LongCentury.Tests/EventsMonthTests.cs:67,157,239 | Used | Ported |
| `EVENTS.json` | EVENTS | sim/LongCentury.Tests/GreatWarOutbreakTests.cs:111; sim/LongCentury.Tests/HistoryEngineTests.cs:55,102,199,275,351,423,486; sim/LongCentury.Tests/RegionalCourtTests.cs:41 | Used | Ported |
| `EVENTS.json` | EVENTS | sim/LongCentury.Tests/RegionalDispatchTests.cs:27,110 | Used | Ported |
| `FIELDS.json` | FIELDS | none | Unused | Missing |
| `FREIGHT.json` | FREIGHT | none | Unused | Missing |
| `FRONTIER_C.json` | FRONTIER_C | sim/LongCentury.Sim/Society.cs:302 | Used | Ported |
| `GK.json` | GK | sim/LongCentury.Sim/DiplomacyTreaties.cs:189; sim/LongCentury.Sim/EconCore.cs:64; sim/LongCentury.Sim/Economy.cs:102,134,347; sim/LongCentury.Sim/Money.cs:145,237 | Used | Ported |
| `GK.json` | GK | sim/LongCentury.Sim/NewGameBuild.cs:274 | Used | Ported |
| `GOODS.json` | GOODS | sim/LongCentury.Sim/Buildings.cs:865; sim/LongCentury.Sim/Diplomacy.cs:17; sim/LongCentury.Sim/EconCore.cs:65; sim/LongCentury.Sim/Investment.cs:196,216,228,229 | Used | Ported |
| `GOODS.json` | GOODS | sim/LongCentury.Sim/MilitaryMobilization.cs:56; sim/LongCentury.Sim/Money.cs:143,234; sim/LongCentury.Sim/NewGameBuild.cs:271; sim/LongCentury.Sim/Projects.cs:254 | Used | Ported |
| `GOODS.json` | GOODS | sim/LongCentury.Sim/Society.cs:461 | Used | Ported |
| `GOOD_TECHS.json` | GOOD_TECHS | sim/LongCentury.Sim/Investment.cs:198 | Used | Ported |
| `GOVS.json` | GOVS | sim/LongCentury.Sim/Events.cs:216; sim/LongCentury.Sim/PoliticsMonth.cs:12 | Used | Ported |
| `GW.json` | GW | sim/LongCentury.Sim/Buildings.cs:541,691; sim/LongCentury.Sim/Commands.cs:234; sim/LongCentury.Tests/BuildingsTests.cs:294 | Used | Ported |
| `HISTORY_DISPATCHES.json` | HISTORY_DISPATCHES | godot/tests/dispatch_event_test.gd:36; sim/LongCentury.Sim/Regional.cs:528 | Used | Ported |
| `IDEOS.json` | IDEOS | sim/LongCentury.Sim/Politics.cs:44,142,280 | Used | Ported |
| `IK.json` | IK | sim/LongCentury.Sim/NewGameBuild.cs:61; sim/LongCentury.Sim/Politics.cs:43,77,304; sim/LongCentury.Sim/Society.cs:26 | Used | Ported |
| `IMPORT_POLICIES.json` | IMPORT_POLICIES | none | Unused | Missing |
| `INT_N.json` | INT_N | none | Unused | Missing |
| `LITM.json` | LITM | sim/LongCentury.Sim/NewGameBuild.cs:97; sim/LongCentury.Sim/Society.cs:42 | Used | Ported |
| `METH.json` | METH | sim/LongCentury.Sim/Projects.cs:60 | Used | Ported |
| `METHG.json` | METHG | sim/LongCentury.Sim/Projects.cs:59 | Used | Ported |
| `METH_TECH.json` | METH_TECH | sim/LongCentury.Sim/Research.cs:14 | Used | Ported |
| `MINE_GOODS.json` | MINE_GOODS | sim/LongCentury.Sim/Economy.cs:352; sim/LongCentury.Tests/StepTests.cs:28 | Used | Ported |
| `MIS.json` | MIS | none | Unused | Missing |
| `MISSIONS.json` | MISSIONS | none | Unused | Missing |
| `MOD_BY.json` | MOD_BY | sim/LongCentury.Sim/ModernTables.cs:26; sim/LongCentury.Sim/PoliticsMonth.cs:110,171 | Used | Ported |
| `MOD_INCL.json` | MOD_INCL | sim/LongCentury.Sim/ModernTables.cs:42 | Used | Ported |
| `MOD_REFORMS.json` | MOD_REFORMS | sim/LongCentury.Sim/ModernTables.cs:23 | Used | Ported |
| `MOD_START.json` | MOD_START | sim/LongCentury.Sim/Events.cs:219 | Used | Ported |
| `MONTHS.json` | MONTHS | none | Unused | Missing |
| `NEEDS.json` | NEEDS | sim/LongCentury.Sim/EconCore.cs:69; sim/LongCentury.Sim/EconIncome.cs:317; sim/LongCentury.Sim/Economy.cs:59,104 | Used | Ported |
| `PARTY_OF.json` | PARTY_OF | sim/LongCentury.Sim/Events.cs:215; sim/LongCentury.Sim/Politics.cs:13,442 | Used | Ported |
| `PILOT_GOODS.json` | PILOT_GOODS | sim/LongCentury.Sim/Economy.cs:197 | Used | Ported |
| `PIPE.json` | PIPE | none | Unused | Missing |
| `PRI_REC.json` | PRI_REC | sim/LongCentury.Sim/MilitaryMonthlySupply.cs:63 | Used | Ported |
| `PROGRAMMES.json` | PROGRAMMES | sim/LongCentury.Sim/ProgrammeMonth.cs:14; sim/LongCentury.Sim/Programmes.cs:28 | Used | Ported |
| `PTK.json` | PTK | sim/LongCentury.Sim/Investment.cs:257; sim/LongCentury.Sim/Society.cs:27 | Used | Ported |
| `PTYPES.json` | PTYPES | sim/LongCentury.Sim/Campaign.cs:359; sim/LongCentury.Sim/EconCore.cs:70; sim/LongCentury.Sim/EconIncome.cs:233,316,474; sim/LongCentury.Sim/Economy.cs:103,127 | Used | Ported |
| `PTYPES.json` | PTYPES | sim/LongCentury.Sim/Events.DomesticCards.cs:74; sim/LongCentury.Sim/Events.cs:700; sim/LongCentury.Sim/History.cs:407; sim/LongCentury.Sim/NewGameBuild.cs:98 | Used | Ported |
| `PTYPES.json` | PTYPES | sim/LongCentury.Sim/Politics.cs:78,171; sim/LongCentury.Sim/Society.cs:43 | Used | Ported |
| `RAIL_GAPS.json` | RAIL_GAPS | sim/LongCentury.Sim/World.cs:35 | Used | Ported |
| `RECIPE.json` | RECIPE | sim/LongCentury.Sim/Buildings.cs:867; sim/LongCentury.Sim/Commands.cs:102; sim/LongCentury.Sim/EconCore.cs:66; sim/LongCentury.Sim/EconIncome.cs:30; sim/LongCentury.Sim/Economy.cs:349 | Used | Ported |
| `RECIPE.json` | RECIPE | sim/LongCentury.Sim/Investment.cs:32,153,212 | Used | Ported |
| `REFORMS.json` | REFORMS | sim/LongCentury.Sim/Events.cs:182; sim/LongCentury.Sim/Politics.cs:240,391,438; sim/LongCentury.Sim/PoliticsMonth.cs:34; sim/LongCentury.Tests/PoliticsTests.cs:94 | Used | Ported |
| `REF_SIDE.json` | REF_SIDE | sim/LongCentury.Sim/Politics.cs:154 | Used | Ported |
| `REGION.json` | REGION | sim/LongCentury.Sim/Commands.cs:212; sim/LongCentury.Sim/MilitaryBattleFeedback.cs:31; sim/LongCentury.Sim/MilitarySiege.cs:58; sim/LongCentury.Sim/Theatre.cs:20 | Used | Ported |
| `REGIONS.json` | REGIONS | sim/LongCentury.Sim/Theatre.cs:13 | Used | Ported |
| `RGO_OUT.json` | RGO_OUT | sim/LongCentury.Sim/EconCore.cs:67; sim/LongCentury.Sim/Economy.cs:350 | Used | Ported |
| `RP_W.json` | RP_W | sim/LongCentury.Sim/Research.cs:26 | Used | Ported |
| `SAVE_OWN_ONLY.json` | SAVE_OWN_ONLY | none | Unused | Missing |
| `SAVE_SKIP.json` | SAVE_SKIP | none | Unused | Missing |
| `SEAREG.json` | SEAREG | sim/LongCentury.Sim/TheatreNavalStations.cs:22 | Used | Ported |
| `SEAREGS.json` | SEAREGS | sim/LongCentury.Sim/TheatreNavalStations.cs:13 | Used | Ported |
| `STANCES.json` | STANCES | none | Unused | Missing |
| `STEAMW.json` | STEAMW | sim/LongCentury.Sim/MilitaryMonthlySupply.cs:62 | Used | Ported |
| `STN.json` | STN | none | Unused | Missing |
| `SURN.json` | SURN | none | Unused | Missing |
| `TANZ_EGY.json` | TANZ_EGY | none | Unused | Missing |
| `TANZ_ID.json` | TANZ_ID | sim/LongCentury.Sim/MilitaryMonth.cs:173 | Used | Ported |
| `TANZ_ORTHODOX.json` | TANZ_ORTHODOX | sim/LongCentury.Sim/MilitaryMonth.cs:160 | Used | Ported |
| `TANZ_OTT.json` | TANZ_OTT | none | Unused | Missing |
| `TANZ_PATRON.json` | TANZ_PATRON | sim/LongCentury.Sim/MilitaryMonth.cs:158 | Used | Ported |
| `TANZ_PER.json` | TANZ_PER | none | Unused | Missing |
| `TECHS.json` | TECHS | sim/LongCentury.Sim/Buildings.cs:166,919; sim/LongCentury.Sim/Campaign.cs:37; sim/LongCentury.Sim/Events.cs:208; sim/LongCentury.Sim/Research.cs:13,140; sim/LongCentury.Sim/Techs.cs:24 | Used | Ported |
| `TERRAIN.json` | TERRAIN | sim/LongCentury.Sim/EconCore.cs:68; sim/LongCentury.Sim/Economy.cs:351; sim/LongCentury.Sim/Military.cs:372; sim/LongCentury.Sim/MilitaryBattle.cs:203 | Used | Ported |
| `TERRAIN.json` | TERRAIN | sim/LongCentury.Sim/MilitaryLand.cs:308; sim/LongCentury.Sim/MilitaryMonthlySupply.cs:64; sim/LongCentury.Sim/MilitarySeaCombat.cs:12; sim/LongCentury.Sim/TheatreEvaluation.cs:123 | Used | Ported |
| `TERR_IN.json` | TERR_IN | sim/LongCentury.Sim/MilitaryBattleFeedback.cs:113 | Used | Ported |
| `TRADE.json` | TRADE | sim/LongCentury.Sim/Ai.cs:34; sim/LongCentury.Sim/Politics.cs:17 | Used | Ported |
| `UNIFY.json` | UNIFY | sim/LongCentury.Sim/Events.cs:632,660; sim/LongCentury.Sim/History.AiDecisions.cs:135; sim/LongCentury.Sim/PoliticsMonth.cs:76 | Used | Ported |
| `UNIFY_OF.json` | UNIFY_OF | sim/LongCentury.Sim/DiplomacyClaims.cs:28,189; sim/LongCentury.Sim/DiplomacyCoalitions.cs:66; sim/LongCentury.Sim/DiplomacyMonth.cs:81; sim/LongCentury.Sim/DiplomacySettlement.cs:31 | Used | Ported |
| `UNITS.json` | UNITS | sim/LongCentury.Sim/Military.cs:106,143,188,209,343,365; sim/LongCentury.Sim/MilitaryBattle.cs:127; sim/LongCentury.Sim/MilitaryLand.cs:100 | Used | Ported |
| `UNITS.json` | UNITS | sim/LongCentury.Sim/MilitaryMobilization.cs:55,273; sim/LongCentury.Sim/Theatre.cs:48 | Used | Ported |
| `VOTEW.json` | VOTEW | sim/LongCentury.Sim/Politics.cs:46 | Used | Ported |
| `WARGOALS.json` | WARGOALS | sim/LongCentury.Sim/DiplomacyClaims.cs:165; sim/LongCentury.Sim/DiplomacyDeclaration.cs:23; sim/LongCentury.Sim/DiplomacyPeace.cs:13 | Used | Ported |
| `WORLD.json` | WORLD | sim/LongCentury.Sim/NewGameBuild.cs:169,477; sim/LongCentury.Sim/World.cs:33; sim/LongCentury.Tests/FreightTests.cs:23; sim/LongCentury.Tests/StepTests.cs:26 | Used | Ported |
| `WORLD_PROVINCES_1.json` | WORLD_PROVINCES_1 | data/export/WORLD.json:6; sim/LongCentury.Tests/StepTests.cs:27 | Used | Ported |
| `WORLD_PROVINCES_2.json` | WORLD_PROVINCES_2 | data/export/WORLD.json:99 | Used | Ported |
| `WORLD_PROVINCES_3.json` | WORLD_PROVINCES_3 | data/export/WORLD.json:195 | Used | Ported |
| `WORLD_PROVINCES_4.json` | WORLD_PROVINCES_4 | data/export/WORLD.json:291 | Used | Ported |
| `WORLD_PROVINCES_5.json` | WORLD_PROVINCES_5 | data/export/WORLD.json:381 | Used | Ported |
| `WORLD_PROVINCES_6.json` | WORLD_PROVINCES_6 | data/export/WORLD.json:471 | Used | Ported |
| `_SL.json` | _SL | none | Unused | Missing |
| `historicalAdvice.json` | historicalAdvice | none | Unused | Missing |
| `historicalEvents.json` | historicalEvents | none | Unused | Missing |
| `constants.json` | constants (28 keys) | sim/LongCentury.Sim/Data.cs:68; sim/LongCentury.Sim/Diplomacy.cs:22,67,80; sim/LongCentury.Sim/DiplomacyClaims.cs:205,211,219; sim/LongCentury.Sim/DiplomacyCoalitions.cs:65 | Used | Ported |
| `constants.json` | constants (28 keys) | sim/LongCentury.Sim/DiplomacyCongress.cs:19,55,185; sim/LongCentury.Sim/DiplomacyPeace.cs:150; sim/LongCentury.Sim/EconCore.cs:71; sim/LongCentury.Sim/EconIncome.cs:32 | Used | Ported |
| `constants.json` | constants (28 keys) | sim/LongCentury.Sim/Economy.cs:353; sim/LongCentury.Sim/LandRevenue.cs:71,95; sim/LongCentury.Sim/Military.cs:107,167,305,381,399; sim/LongCentury.Sim/MilitaryBattle.cs:239,347 | Used | Ported |
| `constants.json` | constants (28 keys) | sim/LongCentury.Sim/MilitaryMobilization.cs:37,157,193; sim/LongCentury.Sim/MilitaryMonth.cs:177; sim/LongCentury.Sim/NewGameBuild.cs:119 | Used | Ported |
| `index.json` | manifest | `sim/LongCentury.Sim/Data.cs:58` | Used | Ported |

## 2. Unused files (delete or keep, not deleted)

| File | Table | Size (bytes) | Source | Proposal | Label |
|---|---|---|---|---|---|
| `BGRP.json` | BGRP | 85 | `build.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `BUILD_COST.json` | BUILD_COST | 60 | `econ.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `CITIZEN.json` | CITIZEN | 177 | `defs.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `CMD_KINDS.json` | CMD_KINDS | 364 | `turn.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `COMMAND_STALE.json` | COMMAND_STALE | 77 | `turn.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `CULG.json` | CULG | 1004 | `defs.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `FIELDS.json` | FIELDS | 103 | `defs.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `FREIGHT.json` | FREIGHT | 186 | `freight.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `IMPORT_POLICIES.json` | IMPORT_POLICIES | 49 | `econ.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `INT_N.json` | INT_N | 44 | `theatre.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `MIS.json` | MIS | 219 | `theatre.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `MISSIONS.json` | MISSIONS | 746 | `theatre.js` | delete (no reader in C# or Godot; drop from export manifest if approved); only $ref from unused MIS.json | Missing |
| `MONTHS.json` | MONTHS | 151 | `state.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `PIPE.json` | PIPE | 4 | `econ.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `SAVE_OWN_ONLY.json` | SAVE_OWN_ONLY | 53 | `state.js` | keep (save-filter parity reference, docs/PARITY.md:29-30) | Missing |
| `SAVE_SKIP.json` | SAVE_SKIP | 262 | `state.js` | keep (save-filter parity reference, docs/PARITY.md:29-30) | Missing |
| `STANCES.json` | STANCES | 725 | `theatre.js` | delete (no reader in C# or Godot; drop from export manifest if approved); only $ref from unused STN.json | Missing |
| `STN.json` | STN | 247 | `theatre.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `SURN.json` | SURN | 3855 | `defs.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `TANZ_EGY.json` | TANZ_EGY | 42 | `prog_tanzimat.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `TANZ_OTT.json` | TANZ_OTT | 38 | `prog_tanzimat.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `TANZ_PER.json` | TANZ_PER | 42 | `prog_tanzimat.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `_SL.json` | _SL | 61 | `mil.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `historicalAdvice.json` | historicalAdvice | 342 | `history.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |
| `historicalEvents.json` | historicalEvents | 2469 | `regional.js` | delete (no reader in C# or Godot; drop from export manifest if approved) | Missing |

## 3. Findings and proposed tickets (not filed)

- **Unused table files**: the 25 files in section 2 are read by neither production C# nor Godot; proposed delete for 23 and keep for `SAVE_SKIP.json`/`SAVE_OWN_ONLY.json` (parity reference). No data deleted here.
- **Unused constants**: `constants.json` is Used, but 15 of its 28 keys have no reader: `DAYS`, `SAVE_SCHEMA`, `SAVE_RULESET`,
  `CREDIT_MONTHS`, `FAC_LIT`, `RES_QMAX`, `CLERK_LITERACY`, `MOD_GAP`, `MOD_INF`, `ELIG`, `JULY_EXIT_WEAR`, `PC`,
  `RAIL_NO_LAND`, `PUNJAB_CHALLENGE_MONTHS`, `PROG_EV_MARGIN`. Proposed keep the file, review those keys in the same follow-up
  as the unused-table cleanup.
- **constants.json `MODEL_REV`**: only read in tests (not production); no fix proposed, parity metadata.
- **Not checked**: JS reference readers, direct Godot production reads (none found), dynamic table-name construction, and future-ticket demand for the unused tables.
