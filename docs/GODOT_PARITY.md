# Godot port parity record

Purpose: record where each port row that has no JavaScript probe was checked against the frozen JS
answer key, and what the result was. This is the parity line required before a port row is marked
done. Split from the GD29 parity audit (#762); ticket #1208 covers B154, B174, B179 and B181 and
adds the lines for B177, B222 and B229; ticket #1074 (GD29a) adds the A rows and B2-B92.

Reference run: seed 7, player `SWI`, frozen JS. The committed pins are
`tools/state_core_hash.txt` (`b6c8020c...`) and `tools/state_hash.txt` (`36ae90e0...`). The UI answer
key is `godot/tests/fixtures/campaign_view_seed7.json`, written by `tools/export_view_fixture.mjs`
from the JS engine at seed 7, nation SWI, month 1200 (contract: `docs/GODOT_VIEW_CONTRACT.md`).

| Row | Port | Seed-7 month checked | Result |
|---|---|---|---|
| B154 | GD17a ExecCommand (#996) | 12 (orders), 36 (programme) | matches |
| B174 | GD15d July Crisis (#1187, #1057) | 942 (July 1914), 1200 (hash) | matches; first full-dump difference was elsewhere |
| B177 | GD16a buildings (#1063) | 12 and 120 (`bxAgg`), month-1200 hash | matches |
| B179 | GD19a province sheet (#1065) | 1200 (view fixture) | matches |
| B181 | GD22a build mode (#1067) | 1200 (view fixture) | matches |
| B222 | GD22b live build mode (#1173) | 1200 (view fixture) | matches |
| B229 | GD17b-2 monthly advance (#1199) | 1 (agenda), 1200 (hash) | agenda matches; first difference is a separate economy float |

## Evidence and first differences

- **B154.** The four-PR ExecCommand stack (#1185, #1192, #1193, #1194) landed all twelve order
  kinds. The final tree `cd9d207` passed 13 focused .NET 9 tests, and every order kind matched the
  frozen JS state at seed 7; programme orders matched at month 36, their first eligible phase.
  Reproduce with `python3 tools/parity.py --step execCommand --seed 7 --at 12`.
- **B174.** PR #1187 ran eight focused outbreak, alignment and card cases. At merge time the
  120-month dump first differed at month 1 on `t` because the C# turn loop was not on `main` yet
  (#1186 has since landed). The July Crisis itself falls at month 942, after that window. The
  month-1200 hash is unchanged: `5f1d27d0e67661b526a9b0bb4e2e76d7046702dc304939eeb546db5fda7df189`.
- **B177.** All `src/build.js` functions have a C# port (PR #1211 lists them). `BuildingsTests` has
  23 cases, and the CI quick job's `bxAgg` step matches the JS at months 12 and 120. No seed-7
  change: the row only records a bookkeeping mark-done.
- **B179.** `godot --headless --path godot --script res://tests/province_sheet_test.gd` reports
  0 failures. People, Unrest, Farms, Mines, Railway and Fort match the JS sheet for `LON` in the
  month-1200 fixture; the layout test passes at 915x412 and 640x360, 100% and 125% text (PR #1165).
- **B181.** `godot --headless --path godot --script res://tests/build_mode_test.gd` reports
  0 failures. One confirmation sends five school orders; materials are GBP 6,345.97 at fixture
  prices; the 25% warning, queue undo and the "estimate, not a price" wording are covered (PR #1158).
- **B222.** The same headless test now covers the live path: school priced from the view, every
  order through ExecCommand, the rail technology cap and foreign-province refusals, live
  construction rows and the Works summary. GDScript UI only; seed-7 hashes are unchanged (PR #1206).
- **B229.** Month 1 contains `G.agenda`, `G.cabinetBase` and the three goals, matching the JS
  `advanceCampaign`. The first full-dump difference is `c.GBR.fill.tobacco`
  (`0.9200844631272266` JS vs `0.9200844631272264` C#), a 1-ULP economy value that also appears with
  `main`'s old harness and is not a field this row writes (PR #1205). A follow-up parity ticket is
  needed for that economy arithmetic.

## GD29a: done A rows and B2-B92 (38 rows)

Checked 13 Dec 2026 against the Godot port on `main` and the frozen JS answer key. Each game row
names the merged Godot or C# probe. The B16-B92 decision rows are project process, not game
features, so their evidence is the named document; no Godot runtime probe applies. Ledger status is
unchanged in this ticket.

| Row | Feature | Godot probe or process evidence | Result |
|---|---|---|---|
| A1 | Month turns and decisions | C# `Turn.Month`; `parity --step monthTick --at 12`; `campaign_host_test.gd` | matches |
| A2 | Settings cheat, +100M | `godot/tests/cheat_test.gd` (GD24c) | matches |
| A4 | Build railways | `Buildings.RailCan`/`Projects.StartRail`; `build_mode_test.gd` rail cap | matches |
| A6 | Trade, extraction, industry | `EconCore.Month`; `econMonth` step at months 12 and 120; `economy_sheet_test.gd` | matches |
| A8 | Buttons do not jump the page | Native sheets; `layout_test.gd` at 915x412 and 640x360 | matches |
| A12 | Repay all loans | `CommandTests` repayall cases (seed 7, month 12) | matches |
| A15 | Red Sea fleet via Suez | `Buildings.AddLane` (GD16a, #1105) | matches |
| A22 | Forts stop at max level | `Buildings.BldCan`; `BuildingsTests` | matches |
| A31 | Autosave and save slots | GD25 `godot/ui/save_menu.gd`; C# `SaveTests` | matches |
| B2 | Theatre command, inf/cav/art | `military_sheet_test.gd` theatre rows and stance orders | matches |
| B3 | Flags for every nation | `godot/art/flags` (78 SVGs) | matches |
| B4 | Punjab 1836 flag | `godot/art/flags/PUN.svg` | matches |
| B9 | ~90 events plus chronicle | `dispatch_event_test.gd` (104 events, 79 dispatches); `guide_news_ledger_test.gd` | matches |
| B11 | Naval war, blockade, supply | C# `SeaCombatTests`, `NavalStationTests` | matches |
| B12 | Mobilisation and generals | `military_sheet_test.gd` mobilization rows; `MilitaryMonthTests` | matches |
| B51 | Cheat in test builds only | `godot/tests/cheat_test.gd`; `LC_TEST_BUILD` gate | matches |
| B16 | Ledger process | `docs/COORDINATION.md` section 2 | n/a (process) |
| B17 | Branch protection and CI | `docs/COORDINATION.md` section 7; `.github/workflows/quick.yml` | n/a (process) |
| B19 | Free-licence assets only | `docs/ASSETS.md`; `tools/assets_check.py` | n/a (process) |
| B21 | Agent roles | `CLAUDE.md` Direction and roles | n/a (process) |
| B23 | One coordination system | `docs/COORDINATION.md` | n/a (process) |
| B26 | Plan streamlined | `docs/PLAN_1_0.md` | n/a (process) |
| B42 | AI-made art allowed | `docs/ASSETS.md` | n/a (process) |
| B44 | Director's review | `docs/AUDIT_2026-11-28.md` | n/a (process) |
| B46 | Re-plan for the new scope | `docs/PLAN_1_0.md`; `docs/GODOT_PLAN.md` | n/a (process) |
| B54 | Task assignments | `docs/PLAN_1_0.md` section 2 | n/a (process) |
| B58 | Plan v3 approval | `docs/PLAN_1_0.md` status line | n/a (process) |
| B63 | SIL font licence | `docs/ASSETS.md` | n/a (process) |
| B64 | Owner download list | `docs/ASSETS.md` | n/a (process) |
| B65 | Codex setup | `docs/CODEX_START.md`; `AGENTS.md` | n/a (process) |
| B69 | Audit recommendations | `docs/AUDIT_2026-11-28.md` | n/a (process) |
| B70 | Save size relaxed | `docs/PLAN_1_0.md` | n/a (process) |
| B73 | Agent automation | `docs/COORDINATION.md`; `.github/workflows/` | n/a (process) |
| B74 | M0 retrospective | `docs/retro/M0_RETRO.md` | n/a (process) |
| B78 | Owner test routine | `docs/OWNER_TEST.md` | n/a (process) |
| B80 | M1 build roles | `docs/PLAN_1_0.md` section 2 (historical) | n/a (process) |
| B91 | Direction review | `docs/retro/DIRECTION_2026-12-04.md` | n/a (process) |
| B92 | Blender skills assessment | `docs/ASSETS.md`; Blender notes | n/a (process) |

## Not covered here

- The ledger `probe` fields stay as the JS anchors: `tools/ledger.py --check` validates them
  against `src/*.js`. The Godot probe for each row is the table above.
- B222 and B229 are still `unverified` in the ledger. This file is the parity line they need; a
  separate ledger PR marks them done.
- The month-120 full-state equality gate remains #998 (GD17c) while the C# campaign view is wired.
- GD29b (#1075) covers the done rows with ids B100 and above.
