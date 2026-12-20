# Test map audit: JS tests to C# and Godot counterparts (H1.1, #1394, B299)

Date: 21 Dec 2026 (main `fc0b3c4`). Read-only audit for `docs/audit/PORT_AUDIT_INVENTORY.md` section 4.
Scope: the 52 root `test_*.js` files (first 30 lines and purpose comments), 60 files under `sim/LongCentury.Tests/`
and 19 files under `godot/tests/`. No `src/`, `sim/`, `godot/`, `tools/state_*` or state hash changed;
seed-7 hash unchanged (`36ae90e0...fe07`).

Status words: **Ported** (a C# or Godot test covers the same behaviour), **Partly** (some behaviour or only a frozen
fixture covers it), **Missing** (no counterpart on main), **Dropped** (owner decision cited), **Unknown** (not checked).

## Counts

| Measure | Number | Evidence |
|---|---|---|
| JS test files at root | 52 | `ls test_*.js` |
| C# test files | 60 | `ls sim/LongCentury.Tests/*.cs` |
| Godot test files | 19 | `ls godot/tests/*.gd` |
| Ported | 14 | table below |
| Partly | 31 | table below |
| Missing | 4 | table below |
| Dropped (owner decision cited) | 3 | `CLAUDE.md:6-7` (B122/B123) and legacy save rule in `SaveTests.cs:9` |
| Unknown | 0 | all 52 JS files were classified from their first 30 lines; deeper behaviour parity is not checked |

## JS tests and counterparts

| JS test (file:line) | Status | C# / Godot counterpart (file:line) | Finding |
|---|---|---|---|
| `test_a3.js:2` | Partly | `EventsEngineTests.cs:10`, `EventsMonthTests.cs:11` | Card defaults and human-seat decisions covered; full seat-neutral renewal matrix not directly ported. |
| `test_a4.js:2` | Dropped | `SaveTests.cs:9` (`LegacyJsSave_IsRejected`) | JS save revision/legacy fixtures; owner dropped old-save compatibility (B123, `CLAUDE.md:6`). |
| `test_art_budget.js:2` | Dropped | none | Browser HTML/CSS/art size budget; JS/browser UI frozen (B122/B123, `CLAUDE.md:6-7`). |
| `test_aud1.js:2` | Partly | `BuildingsTests.cs:10`, `PoliticsTests.cs:7` | Fort, tax and great-work mechanics have unit tests; audit probes themselves are not ported. |
| `test_aud2.js:2` | Missing | none | Germany-before-1860 and reach probes (A10/A20) have no direct C# test; proposed ticket below. |
| `test_aud3.js:2` | Partly | `BuildingsTests.cs:10`, `EventsMonthTests.cs:11` | Same-rules/flags/event-count probes are not a single C# invariant test; pieces exist. |
| `test_aud4.js:3` | Partly | `WarDeclarationTests.cs:9`, `LandBattleTests.cs:10` | Ottoman war declaration and battle mechanics covered; exact EGY/GRE probe not ported. |
| `test_aud4_probes.js:2` | Partly | `MilitaryLandTests.cs:9`, `FreightTests.cs:16` | Factory/mine, sea route, randomness and reach probes: only underlying mechanics covered. |
| `test_autosave.js:2` | Partly | `SaveTests.cs:9` | SaveStore autosave/list/delete covered; JS browser-storage failure paths not ported. |
| `test_b1.js:2` | Ported | `FreightTests.cs:16` | Freight matching rules and V8 hypot covered. |
| `test_b3.js:1` | Partly | `BuildingsTests.cs:10`, `InvestmentTests.cs:17` | Building start/progress/effects covered; every great work finish path is not one test. |
| `test_commands.js:2` | Ported | `CommandTests.cs:9`, `CommandKindTests.cs:9`, `CommandBridgeTests.cs:7` | Actor-aware command, serial and routing covered. |
| `test_construction.js:2` | Ported | `BuildingsTests.cs:10`, `CommandTests.cs:9` | Payer limits, ledger and construction lifecycle covered. |
| `test_d0.js:1` | Partly | `InvestmentTests.cs:17`, `ModernAiTests.cs:16` | Factory-level range and method-research paths covered in pieces; no direct D0 test. |
| `test_d1.js:1` | Partly | `ClaimsCrisesTests.cs:9`, `WarDeclarationTests.cs:9` | Infamy/coalition/war bookkeeping partly covered; no one-to-one D1 test. |
| `test_d2.js:1` | Partly | `DiplomacyTreatiesTests.cs:11`, `DiplomacyOrdersTests.cs:11` | Guarantees and orders covered; full AI Great-Power guarantee behaviour not one test. |
| `test_d3.js:1` | Partly | `ReleaseOptionsTests.cs:15`, `DiplomacyOrdersTests.cs:11`, `ClaimsCrisesTests.cs:9` | Peace offers, release options and congresses covered separately; itemised deal matrix partly covered. |
| `test_d4.js:1` | Ported | `ClaimsCrisesTests.cs:9` | Crisis interception and resolutions match frozen reference. |
| `test_d5.js:1` | Partly | `HistoryEngineTests.cs:12`, `EventsMonthTests.cs:11`, `RegionalDispatchTests.cs:10` | All historical card option paths not one test; event engine and many dispatches covered. |
| `test_e4.js:1` | Partly | `FreightTests.cs:16` | Sphere trade preference has no dedicated C# test found; proposed ticket below. |
| `test_e5.js:1` | Partly | `BuildingsTests.cs:10`, `InvestmentTests.cs:17` | Factory method production/upgrade pieces covered; full method simulation not one test. |
| `test_e6.js:1` | Partly | `CreditTests.cs:9`, `MoneyTests.cs:8` | Credit/default covered; AI deficit borrow-pay-default loop not one test. |
| `test_export_data.js:2` | Partly | `StepTests.cs:11` | C# parse/write round-trip covered; JS export freshness tool needed until H4.2. |
| `test_fx1.js:3` | Missing | none on main; H2a #1424 in review | Level-0 phantom factory income and save/load `_im`; `ConservationTests.cs` proposed/being added under #1424/#1425. |
| `test_fx2.js:2` | Partly | `EndWarTests.cs:6`, `GreatWarExitTests.cs:10` | Long AI war endings covered in pieces; 36/48-month policy scenarios not one test. |
| `test_fx3.js:2` | Ported | `MoneyTests.cs:8` (`DefaultWithoutDebtIsBankruptcy`) | No-debt bankruptcy, desertion and credit lock covered. |
| `test_history.js:3` | Partly | `HistoryEngineTests.cs:12`, `EventsMonthTests.cs:11`, `RegionalDispatchTests.cs:10` | Deck, Perry, influenza, agenda and Punjab/July paths spread across tests; browser reload parts JS-only. |
| `test_m0.js:1` | Partly | `MilitaryTests.cs:8`, `MilitaryLandTests.cs:9` | Supply limit and strength pieces covered; six-month opening balance not one test. |
| `test_m1.js:1` | Partly | `SeaCombatTests.cs:10`, `NavalStationTests.cs:10`, `TransportTests.cs:10` | Naval power/landing pieces covered; full M1 scenario not one test. |
| `test_m2.js:1` | Partly | `TransportTests.cs:10`, `LandBattleTests.cs:10` | Sea crossing, landing and transport pieces covered; complete M2 scenario not one test. |
| `test_m3.js:1` | Ported | `LandBattleTests.cs:10`, `LandOperationsTests.cs:11`, `MilitaryLandTests.cs:9` | Land battle, orders and movement match frozen reference. |
| `test_m4.js:1` | Ported | `MilitaryMonthTests.cs:10`, `MilitaryTests.cs:8` | Army month, recruitment and battle phases covered. |
| `test_m5.js:1` | Partly | `CoastalSupplyTests.cs:10`, `MilitaryLandTests.cs:9` | Supply routes and shortage covered; full M5 scenario not one test. |
| `test_m6.js:1` | Ported | `MilitaryTests.cs:8` | Mobilisation waves, survivors and empty-army removal covered. |
| `test_map_geometry.js:2` | Dropped | none | PixiJS geometry asset vs SVG atlas; JS renderer retired for Godot (B122/B123, `CLAUDE.md:6-7`). |
| `test_modernise.js:2` | Ported | `ModernWestTests.cs:7`, `ModernTablesTests.cs:16`, `ModernAiTests.cs:16` | Modernisation gates, decisions, weights and monthly step covered. |
| `test_nation_brain.js:1` | Missing | none | `src/data/nation_brain.json` schema test has no C#/Godot counterpart found; proposed ticket below. |
| `test_observer.js:2` | Missing | none | Observer-neutral command/economy seat equivalence has no C# test found; proposed ticket below. |
| `test_programmes.js:1` | Ported | `ProgrammeAiTests.cs:8`, `CommandTests.cs:9` | Programme AI choice and order path covered; fixture registration path is test-local. |
| `test_rail_links.js:2` | Partly | `BuildingsTests.cs:10` | Rail build rules covered; map-gap/adjacency geometry assertions are JS/old-map only. |
| `test_repayall.js:2` | Ported | `CommandTests.cs:9`, `CommandBridgeTests.cs:7` | Repay-all serial, limit and refusal covered. |
| `test_research_balance.js:2` | Partly | `ModernAiTests.cs:16`, `SocietyTests.cs:8` | Research points formula and naval bias not one test; queue/log pieces covered. |
| `test_research_queue.js:2` | Ported | `SocietyTests.cs:8`, `CommandTests.cs:9` | Queue cap, cascade, retains unspent points and queue edits covered. |
| `test_save_resume.js:2` | Partly | `SaveTests.cs:9`; H4a `ResumeTests.cs` in PR #1568 | Save/load format covered; 100-check continuation harness is in review under #1433. |
| `test_save_resume_quick.js:3` | Partly | `SaveTests.cs:9`; H4a `ResumeTests.cs` in PR #1568 | JS stress-runner quick resume; C# side is the H4a harness in review. |
| `test_state_dump.js:2` | Partly | `ParityTests.cs:15`, `StepTests.cs:11` | C# core/full text and filters covered; JS dump tooling stays until H4.4. |
| `test_tanzimat.js:1` | Partly | `ModernWestTests.cs:7`, `ProgrammeAiTests.cs:8`, `RegionalDispatchTests.cs:10` | Programme and regional pieces covered; full Tanzimat AI/Egypt/Persia template path not one test. |
| `test_view_military.js:1` | Partly | `CampaignViewTests.cs:11`, `CommandBridgeTests.cs:7`, `military_sheet_test.gd:1` | View/military fields covered partly; test reads the JS-exported fixture only. |
| `test_w1.js:1` | Ported | `TheatreStateTests.cs:10`, `TheatreOrdersTests.cs:10`, `TheatreTransferTests.cs:10` | Regions, armies and transfers covered. |
| `test_w3.js:1` | Partly | `TheatreOrdersTests.cs:10`, `MilitaryLandTests.cs:9` | Stances and land battle covered; exact 1866 scenario not one test. |
| `test_w5.js:1` | Ported | `BlockadeTests.cs:10`, `NavalStationTests.cs:10`, `SeaCombatTests.cs:10` | Stations, blockade, patrol and transfers covered. |
| `test_works_planner.js:2` | Partly | `BuildingsTests.cs:10`, `works_board_test.gd:1`, `buildings_map_test.gd:1` | Building project rules covered; JS works planner screen test maps only partly. |

## JS-only tests (need no port)

- `test_art_budget.js:2`: checks the JS HTML/CSS UI and inline size budget; browser UI retired (`CLAUDE.md:6-7`).
- `test_map_geometry.js:2`: checks `src/ui/mapGeometry.json` against the old SVG/Pixi map; Godot uses its own map
  picker test (`godot/map/check.gd`, not checked here).
- `test_export_data.js:2`: checks the JS `data/export` generator freshness; keep as tooling until H4.2, C# data
  round-trip is `StepTests.cs:11`.
- `test_state_dump.js:2`: checks the JS dump tool layout/determinism; keep as parity tooling until H4.4.
- `test_view_military.js:1`: reads the committed JS-exported view fixture; the Godot/C# consumers are tested in
  `CampaignViewTests.cs:11` and `military_sheet_test.gd:1`.
- `test_save_resume_quick.js:3`: runs the JS stress runner; the C# continuation harness replaces it under #1433.

## Proposed tickets (not filed)

1. Port the AUD2/AUD4 audit probes: Germany-not-before-1860 and Egypt/Libya/Greece reach checks.
2. Add a C# test for sphere trade preference and the AI guarantee/backers checks (test_e4, part of test_d2).
3. Add a C# test for `nation_brain.json` schema and observer-seat neutrality (test_nation_brain, test_observer).
4. Port the remaining historical-event audit probes (test_history) and the full Tanzimat template path.
5. Port the full war-end policies for long AI wars (`test_fx2` 36/48-month cases).
6. Map the JS works planner screen behaviour to a Godot screen test after the sheet audit follow-ups.

## Not checked

- Full run of any JS or C# test; only file names, headers and first 30 lines of JS tests were read, plus C# test
  method names in the index. Behavioural equality is owned by the parity audit (#762).
- Godot test bodies were not read beyond their names and entry functions; `godot/map/check.gd` not checked.
- Coverage of conditions hidden after line 30 of each JS test is not checked.

## How checked

`glob`/list on `test_*.js`, `sim/LongCentury.Tests/*.cs` and `godot/tests/*.gd`; `rg -n` for class and test method
names; `Get-Content -TotalCount 30` on JS tests, plus short ranges for unclear headers. `python tools/ledger.py
--check` -> `ledger ok`. No test was run because no code changed.
