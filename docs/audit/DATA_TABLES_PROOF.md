# Data tables proof: what C# loads from `data/export` (GD46, #1358, ledger B283)

Read-only audit for `docs/audit/PORT_AUDIT_INVENTORY.md` section 4 (GD6, #739). It settles, per table, whether the
C# simulation reads the exported value, deliberately leaves it to the C# side, or has no reader at all. No code
change, no ticket filed, so the seed-7 state hash is unchanged.

## The loader: one path, everything

`data/export` holds 96 files: 93 table JSON files, `index.json`, `constants.json` and `README.md` (95 JSON).
The C# project embeds every `*.json` (`sim/LongCentury.Sim/LongCentury.Sim.csproj`), and `Data.Load` decodes every
table listed in `index.json` (`Data.cs:60-67`) and every value of `constants.json` (`Data.cs:68-69`); `Tables` exposes
the result (`Js.cs:61-71`). The loader never chooses: all 121 index entries (93 tables and 28 constants) are decoded
at startup, in the file build and the embedded build alike.

The real question is therefore whether any C# code **reads** the decoded value. The verdicts below mean:

| Verdict | Meaning |
|---|---|
| Loaded | C# reads it, directly by name or through an object decoded from a parent table (`$ref`). The reader is cited. |
| Ignored on purpose | Decoded, deliberately not read: JS display text, the JS save codec, a derived list or a map of JS functions the C# port owns itself. |
| Unused | Decoded, but nothing in either engine reads it: dead export. |
| Gap | JS game logic reads it; C# needs the same value but reads no table, so the value is copied into C# or missing. A proposed ticket title is given. |

## Counts

| Verdict | Tables (93) | Constants (28) | All (121) |
|---|---|---|---|
| Loaded | 71 | 12 | 83 |
| Ignored on purpose | 14 | 4 | 18 |
| Unused | 3 | 1 | 4 |
| Gap | 5 | 11 | 16 |
| **Total** | **93** | **28** | **121** |

Loaded includes the six `WORLD_PROVINCES_*` files, whose province objects C# reaches through `WORLD.provs`, and the
three `TANZ_*` aliases, which are `$ref` pointers to entries already in `PROGRAMMES`.

## One row per table

Index order (`data/export/index.json`), which is engine order.

| Table | Kind | JS source | Verdict | C# reader, or reason |
|---|---|---|---|---|
| `WORLD_PROVINCES_1` | array | `world-provinces-1.js` | Loaded | `World.cs:33` (via `WORLD.provs`) |
| `WORLD_PROVINCES_2` | array | `world-provinces-2.js` | Loaded | `World.cs:33` (via `WORLD.provs`) |
| `WORLD_PROVINCES_3` | array | `world-provinces-3.js` | Loaded | `World.cs:33` (via `WORLD.provs`) |
| `WORLD_PROVINCES_4` | array | `world-provinces-4.js` | Loaded | `World.cs:33` (via `WORLD.provs`) |
| `WORLD_PROVINCES_5` | array | `world-provinces-5.js` | Loaded | `World.cs:33` (via `WORLD.provs`) |
| `WORLD_PROVINCES_6` | array | `world-provinces-6.js` | Loaded | `World.cs:33` (via `WORLD.provs`) |
| `RAIL_GAPS` | set | `world.js` | Loaded | `World.cs:35` |
| `WORLD` | object | `world.js` | Loaded | `World.cs:33` |
| `GOODS` | object | `defs.js` | Loaded | `Buildings.cs:865` |
| `GK` | array | `defs.js` | Loaded | `DiplomacyTreaties.cs:189` |
| `RECIPE` | object | `defs.js` | Loaded | `Buildings.cs:867` |
| `FAC_IN` | constant | `defs.js` | Loaded | `EconIncome.cs:30` |
| `ARTISAN_GOODS` | array | `defs.js` | Loaded | `EconCore.cs:73` |
| `RGO_OUT` | object | `defs.js` | Loaded | `EconCore.cs:67` |
| `MINE_GOODS` | set | `defs.js` | Loaded | `Economy.cs:352` |
| `TERRAIN` | object | `defs.js` | Loaded | `EconCore.cs:68` |
| `PTYPES` | object | `defs.js` | Loaded | `Campaign.cs:359` |
| `PTK` | array | `defs.js` | Loaded | `Investment.cs:257` |
| `NEEDS` | array | `defs.js` | Loaded | `EconCore.cs:69` |
| `IDEOS` | object | `defs.js` | Loaded | `Politics.cs:44` |
| `IK` | array | `defs.js` | Loaded | `NewGameBuild.cs:61` |
| `GOVS` | object | `defs.js` | Loaded | `Events.cs:216` |
| `ECON` | object | `defs.js` | Loaded | `Ai.cs:93` |
| `TRADE` | object | `defs.js` | Loaded | `Ai.cs:34` |
| `CITIZEN` | object | `defs.js` | Unused | Defined at `defs.js:44`, never read by `src/` or `sim/`; citizenship unrest uses its own weights (`Society.cs:297`). |
| `PARTY_OF` | object | `defs.js` | Loaded | `Events.cs:215` |
| `REFORMS` | array | `defs.js` | Loaded | `Events.cs:182` |
| `UNITS` | object | `defs.js` | Loaded | `Military.cs:106` |
| `TECHS` | array | `defs.js` | Loaded | `Buildings.cs:166` |
| `REGIONS` | array | `defs.js` | Loaded | `Theatre.cs:13` |
| `REGION` | object | `defs.js` | Loaded | `Theatre.cs:20` |
| `SEAREGS` | array | `defs.js` | Loaded | `TheatreNavalStations.cs:13` |
| `SEAREG` | object | `defs.js` | Loaded | `TheatreNavalStations.cs:22` |
| `PRI_REC` | array | `defs.js` | Loaded | `MilitaryMonthlySupply.cs:63` |
| `FIELDS` | object | `defs.js` | Ignored on purpose | UI label map (`ui4.js:80-82`); no simulation value. |
| `WARGOALS` | object | `defs.js` | Loaded | `DiplomacyClaims.cs:165` |
| `DAYS` | constant | `defs.js` | Unused | Defined at `defs.js:182`, never read by `src/`; the day estimate uses its own number (`ui_day.js:23`). |
| `SURN` | object | `defs.js` | Gap | JS: mil.js:206; C# copy: `Military.cs:18-38`. Ticket: GD46c: read SURN and CULG for leader names instead of the copies in Military.cs. |
| `CULG` | object | `defs.js` | Gap | JS: mil.js:206; C# copy: `Military.cs:40-94`. Ticket: GD46c: read SURN and CULG for leader names instead of the copies in Military.cs. |
| `MODEL_REV` | constant | `state.js` | Ignored on purpose | JS save codec revision (`state.js:3,77-87`); `State.cs:14` writes its own. |
| `MONTHS` | array | `state.js` | Ignored on purpose | Month names for display (`state.js:12`, `ui5.js:497`); `Helpers.cs:63` has the names for messages. |
| `LITM` | object | `state.js` | Loaded | `NewGameBuild.cs:97` |
| `SAVE_SKIP` | set | `state.js` | Ignored on purpose | JS save codec (`state.js:69-88`); the C# save owns its skip set (`State.cs:19-24`). |
| `SAVE_OWN_ONLY` | set | `state.js` | Ignored on purpose | JS save codec (`state.js:74-88`); `State.cs:27` owns the same set. |
| `SAVE_SCHEMA` | constant | `state.js` | Ignored on purpose | JS save codec (`state.js:75-81`); `State.cs:15` writes its own schema number. |
| `SAVE_RULESET` | constant | `state.js` | Ignored on purpose | JS save codec (`state.js:76-81`); `State.cs:16` writes its own ruleset string. |
| `RAILK` | constant | `econ.js` | Loaded | `EconCore.cs:71` |
| `GOOD_TECHS` | object | `econ.js` | Loaded | `Investment.cs:198` |
| `IMPORT_POLICIES` | array | `econ.js` | Ignored on purpose | UI list and validation (`ui3.js:123,245`); the sim only reads the chosen string (`EconCore.cs:38`). |
| `CREDIT_MONTHS` | constant | `econ.js` | Gap | JS: econ.js:214-215; C# copy: `Money.cs:14` (60). Ticket: GD46a: read the eleven exported rule constants instead of the C# copies. |
| `BUILD_COST` | object | `econ.js` | Gap | JS: econ.js:231-232; C# copy: `Projects.cs:16-21`. Ticket: GD46b: read BUILD_COST and FREIGHT instead of the copies in Projects.cs and Freight.cs. |
| `METHG` | object | `econ.js` | Loaded | `Projects.cs:59` |
| `METH` | object | `econ.js` | Loaded | `Projects.cs:60` |
| `METH_TECH` | set | `econ.js` | Loaded | `Research.cs:14` |
| `PIPE` | object | `econ.js` | Unused | Runtime cache reset each month (`econ.js:255,286`); the export is `{}`. |
| `FAC_LIT` | constant | `econ.js` | Gap | JS: econ.js:336; C# copy: `Investment.cs:16` (.04). Ticket: GD46a: read the eleven exported rule constants instead of the C# copies. |
| `A_TARGET` | array | `econ.js` | Loaded | `Economy.cs:96` |
| `PILOT_GOODS` | array | `econ.js` | Loaded | `Economy.cs:197` |
| `FREIGHT` | object | `freight.js` | Gap | JS: freight.js:5; C# copy: `Freight.cs:15-17`. Ticket: GD46b: read BUILD_COST and FREIGHT instead of the copies in Projects.cs and Freight.cs. |
| `EMIG_DEST` | array | `society.js` | Loaded | `Society.cs:425` |
| `FRONTIER_C` | set | `society.js` | Loaded | `Society.cs:267` |
| `RP_W` | object | `society.js` | Loaded | `Research.cs:26` |
| `RES_QMAX` | constant | `society.js` | Gap | JS: society.js:97,105; turn.js:197; C# copy: `Research.cs:11` (5). Ticket: GD46a: read the eleven exported rule constants instead of the C# copies. |
| `CLERK_LITERACY` | constant | `society.js` | Gap | JS: society.js:120; C# copy: `Society.cs:12` (.25). Ticket: GD46a: read the eleven exported rule constants instead of the C# copies. |
| `MOD_REFORMS` | array | `modern.js` | Loaded | `ModernTables.cs:23` |
| `MOD_BY` | object | `modern.js` | Loaded | `ModernTables.cs:26` |
| `MOD_GAP` | constant | `modern.js` | Gap | JS: modern.js:14,32; C# copy: `ModernTables.cs:14` (6). Ticket: GD46a: read the eleven exported rule constants instead of the C# copies. |
| `MOD_START` | object | `modern.js` | Loaded | `Events.cs:219` |
| `MOD_INCL` | object | `modern.js` | Loaded | `ModernTables.cs:42` |
| `MOD_INF` | constant | `modern.js` | Gap | JS: modern.js:25-26; C# copy: `MilitaryBattle.cs:142`; `MilitaryMobilization.cs:284`. Ticket: GD46a: read the eleven exported rule constants instead of the C# copies. |
| `DORMANT` | array | `politics.js` | Loaded | `DiplomacyClaims.cs:29` |
| `VOTEW` | array | `politics.js` | Loaded | `Politics.cs:46` |
| `REF_SIDE` | object | `politics.js` | Loaded | `Politics.cs:154` |
| `UNIFY` | object | `politics.js` | Loaded | `Events.cs:632` |
| `MEN` | constant | `mil.js` | Loaded | `Military.cs:107` |
| `_SL` | object | `mil.js` | Unused | Runtime supply cache (`mil.js:49,150`); the export holds empty maps. |
| `ELIG` | constant | `mil.js` | Gap | JS: mil.js:94; C# copy: `MilitaryBattle.cs:16` (.1). Ticket: GD46a: read the eleven exported rule constants instead of the C# copies. |
| `STEAMW` | array | `mil.js` | Loaded | `MilitaryMonthlySupply.cs:62` |
| `GEN_AT` | constant | `mil.js` | Loaded | `Military.cs:381` |
| `STANCES` | array | `theatre.js` | Ignored on purpose | Stance labels for the theatre UI (`ui6.js:255`); the sim uses literal stance keys (`Commands.cs:207`). |
| `STN` | object | `theatre.js` | Ignored on purpose | Stance label index for the theatre UI (`ui6.js:267`); the keys are literals in both engines. |
| `INT_N` | array | `theatre.js` | Ignored on purpose | Intensity labels for the theatre UI (`ui6.js:236,268`). |
| `TERR_IN` | object | `theatre.js` | Loaded | `MilitaryBattleFeedback.cs:113` |
| `MISSIONS` | array | `theatre.js` | Ignored on purpose | Mission labels for the naval UI (`ui6.js:317`); the sim uses literal mission keys (`TheatreNavalOrders.cs:57,97,140`). |
| `MIS` | object | `theatre.js` | Ignored on purpose | Mission label index for the naval UI (`ui6.js:324-326`); the keys are literals in both engines. |
| `IND_K` | constant | `diplo.js` | Loaded | `Diplomacy.cs:22` |
| `COAL_AT` | constant | `diplo.js` | Loaded | `DiplomacyClaims.cs:205` |
| `EV_MARGIN` | constant | `diplo.js` | Loaded | `DiplomacyClaims.cs:219` |
| `REPS_SHARE` | constant | `diplo.js` | Loaded | `DiplomacyCongress.cs:185` |
| `UNIFY_OF` | object | `diplo.js` | Loaded | `DiplomacyClaims.cs:28` |
| `EARLY_COL` | array | `diplo.js` | Loaded | `DiplomacyClaims.cs:107` |
| `CONG_P` | constant | `diplo.js` | Loaded | `DiplomacyCongress.cs:19` |
| `IMPROVE_COST` | constant | `diplo.js` | Loaded | `Diplomacy.cs:67` |
| `EVENTS` | array | `events.js` | Loaded | `Events.cs:503` |
| `HISTORY_DISPATCHES` | array | `history.js` | Loaded | `Regional.cs:528` |
| `historicalAdvice` | object | `history.js` | Ignored on purpose | Map of JS functions (`history.js:5,35`); C# ports the logic by hand (`History.cs:21`). |
| `historicalEvents` | array | `regional.js` | Ignored on purpose | Derived sort of `EVENTS` at load (`regional.js:132-133`); C# registers dispatches in `History*.cs`. |
| `COMPANY_DISTRICTS` | array | `regional.js` | Loaded | `LandRevenue.cs:68` |
| `COMPANY_TRANSFER` | constant | `regional.js` | Loaded | `LandRevenue.cs:71` |
| `JULY_EXIT_WEAR` | constant | `greatwar.js` | Gap | JS: greatwar.js:68,189; C# copy: `GreatWar.cs:14` (65). Ticket: GD46a: read the eleven exported rule constants instead of the C# copies. |
| `BLD` | object | `build.js` | Loaded | `Bonuses.cs:28` |
| `BGRP` | object | `build.js` | Ignored on purpose | UI building-group labels (`ui6.js:16,130`). |
| `PC` | constant | `build.js` | Gap | JS: build.js:74,76; C# copy: `Buildings.cs:250` (10). Ticket: GD46a: read the eleven exported rule constants instead of the C# copies. |
| `RAIL_NO_LAND` | constant | `build.js` | Ignored on purpose | Refusal text (`build.js:108-110`); `Buildings.cs:162` writes the same text. |
| `GW` | array | `build.js` | Loaded | `Buildings.cs:541` |
| `DEC` | array | `build.js` | Loaded | `Events.HistoricalCards.cs:163` |
| `AI_DEC` | object | `build.js` | Loaded | `History.AiDecisions.cs:17` |
| `AGENDA_FOCUS` | object | `campaign.js` | Loaded | `Campaign.cs:287` |
| `AGENDA_METRICS` | object | `campaign.js` | Loaded | `Campaign.cs:317` |
| `PUNJAB_CHALLENGE_MONTHS` | constant | `campaign.js` | Gap | JS: campaign.js:138; C# copy: `Campaign.cs:17` (180). Ticket: GD46a: read the eleven exported rule constants instead of the C# copies. |
| `PROGRAMMES` | object | `programmes.js` | Loaded | `ProgrammeMonth.cs:14` |
| `PROG_EV_MARGIN` | constant | `programmes.js` | Gap | JS: programmes.js:7,53; C# copy: `Programmes.cs:100` (5). Ticket: GD46a: read the eleven exported rule constants instead of the C# copies. |
| `TANZ_SECESSION_NEED` | constant | `prog_tanzimat.js` | Loaded | `MilitaryMonth.cs:177` |
| `TANZ_ID` | object | `prog_tanzimat.js` | Loaded | `MilitaryMonth.cs:173` |
| `TANZ_ORTHODOX` | array | `prog_tanzimat.js` | Loaded | `MilitaryMonth.cs:160` |
| `TANZ_PATRON` | object | `prog_tanzimat.js` | Loaded | `MilitaryMonth.cs:158` |
| `TANZ_OTT` | object | `prog_tanzimat.js` | Loaded | `ProgrammeMonth.cs:14` (via `PROGRAMMES`; file is a `$ref` alias) |
| `TANZ_EGY` | object | `prog_tanzimat.js` | Loaded | `ProgrammeMonth.cs:14` (via `PROGRAMMES`; file is a `$ref` alias) |
| `TANZ_PER` | object | `prog_tanzimat.js` | Loaded | `ProgrammeMonth.cs:14` (via `PROGRAMMES`; file is a `$ref` alias) |
| `CMD_KINDS` | object | `turn.js` | Gap | JS: turn.js:87,119; C# copy: `Commands.cs:39-40`. Ticket: GD46d: read the CMD_KINDS aliases in Commands.cs. |
| `COMMAND_STALE` | object | `turn.js` | Ignored on purpose | Refusal text for stale orders (`turn.js:112-118`); `Commands.cs:21,26` writes the same text. |

## Gaps and proposed tickets

Sixteen entries are read by JS game logic but have no C# table reader. The C# value is a copy, so the two engines can
drift without a failing test. Four tickets would close them; none is filed here.

| Gap | JS read | C# copy today | Proposed ticket |
|---|---|---|---|
| `SURN` | mil.js:206 | `Military.cs:18-38` | GD46c: read SURN and CULG for leader names instead of the copies in Military.cs |
| `CULG` | mil.js:206 | `Military.cs:40-60` | GD46c: read SURN and CULG for leader names instead of the copies in Military.cs |
| `CREDIT_MONTHS` | econ.js:214-215 | `Money.cs:14` (60) | GD46a: read the eleven exported rule constants instead of the C# copies |
| `BUILD_COST` | econ.js:231-232 | `Projects.cs:16-21` | GD46b: read BUILD_COST and FREIGHT instead of the copies in Projects.cs and Freight.cs |
| `FAC_LIT` | econ.js:336 | `Investment.cs:16` (.04) | GD46a: read the eleven exported rule constants instead of the C# copies |
| `FREIGHT` | freight.js:5 | `Freight.cs:15-17` | GD46b: read BUILD_COST and FREIGHT instead of the copies in Projects.cs and Freight.cs |
| `RES_QMAX` | society.js:97,105; turn.js:197 | `Research.cs:11` (5) | GD46a: read the eleven exported rule constants instead of the C# copies |
| `CLERK_LITERACY` | society.js:120 | `Society.cs:12` (.25) | GD46a: read the eleven exported rule constants instead of the C# copies |
| `MOD_GAP` | modern.js:14,32 | `ModernTables.cs:14` (6) | GD46a: read the eleven exported rule constants instead of the C# copies |
| `MOD_INF` | modern.js:25-26 | `MilitaryBattle.cs:142`; `MilitaryMobilization.cs:284` | GD46a: read the eleven exported rule constants instead of the C# copies |
| `ELIG` | mil.js:94 | `MilitaryBattle.cs:16` (.1) | GD46a: read the eleven exported rule constants instead of the C# copies |
| `JULY_EXIT_WEAR` | greatwar.js:68,189 | `GreatWar.cs:14` (65) | GD46a: read the eleven exported rule constants instead of the C# copies |
| `PC` | build.js:74,76 | `Buildings.cs:250` (10) | GD46a: read the eleven exported rule constants instead of the C# copies |
| `PUNJAB_CHALLENGE_MONTHS` | campaign.js:138 | `Campaign.cs:17` (180) | GD46a: read the eleven exported rule constants instead of the C# copies |
| `PROG_EV_MARGIN` | programmes.js:7,53 | `Programmes.cs:100` (5) | GD46a: read the eleven exported rule constants instead of the C# copies |
| `CMD_KINDS` | turn.js:87,119 | `Commands.cs:39-40` | GD46d: read the CMD_KINDS aliases in Commands.cs |

## How checked

- Parsed `index.json` (name, kind, source JS file) and `constants.json`; counted 93 tables and 28 constants.
- Searched `sim/**/*.cs` for `Tables.Get`, `Tables.List`, `Tables.Data`, `Projects.Row`, `Society.Table`, and direct
  `data[...]` reads; read every reader cited above. `$ref` entries were followed to their parent table.
- Read the JS use in `src/*.js` before calling a table display-only, a save-codec table or a gap.

## Not checked

- Behaviour equality of each C# copy with the current export; the seed-7 parity run is the behavioural check.
- The Godot UI's own display strings (months, import-policy labels and the like); this audit covers the C# simulation.
- `index.json`, `constants.json` and `README.md` are the manifest, the constant bundle and the format note, not game
  tables. Their 28 constants are listed individually above.

## Notes for the inventory

`docs/audit/PORT_AUDIT_INVENTORY.md` section 4 can now replace "Which tables C# loads vs ignores: not checked" with this
document. The four gap tickets above are the follow-up; the 18 ignored entries and 4 unused entries need no port work.
