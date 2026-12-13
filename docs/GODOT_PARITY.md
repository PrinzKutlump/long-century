# Godot port parity record

Purpose: record where each port row that has no JavaScript probe was checked against the frozen JS
answer key, and what the result was. This is the parity line required before a port row is marked
done. Split from the GD29 parity audit (#762); ticket #1208 covers B154, B174, B179 and B181 and
adds the lines for B177, B222 and B229.

Reference run: seed 7, player `SWI`, frozen JS. The committed pins are
`tools/state_core_hash.txt` (`b6c8020c…`) and `tools/state_hash.txt` (`36ae90e0…`). The UI answer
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
  0 failures. One confirmation sends five school orders; materials are £6,345.97 at fixture prices;
  the 25% warning, queue undo and the "estimate, not a price" wording are covered (PR #1158).
- **B222.** The same headless test now covers the live path: school priced from the view, every
  order through ExecCommand, the rail technology cap and foreign-province refusals, live
  construction rows and the Works summary. GDScript UI only; seed-7 hashes are unchanged (PR #1206).
- **B229.** Month 1 contains `G.agenda`, `G.cabinetBase` and the three goals, matching the JS
  `advanceCampaign`. The first full-dump difference is `c.GBR.fill.tobacco`
  (`0.9200844631272266` JS vs `0.9200844631272264` C#), a 1-ULP economy value that also appears with
  `main`'s old harness and is not a field this row writes (PR #1205). A follow-up parity ticket is
  needed for that economy arithmetic.

## Not covered here

- B222 and B229 are still `unverified` in the ledger. This file is the parity line they need; a
  separate ledger PR marks them done.
- The month-120 full-state equality gate remains #998 (GD17c) while the C# campaign view is wired.
