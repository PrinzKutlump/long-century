# Godot port parity record

Purpose: record where each port row that has no JavaScript probe was checked against the frozen JS
answer key, and what the result was. This is the parity line required before a port row is marked
done. Split from the GD29 parity audit (#762); ticket #1208 covers B154, B174, B179 and B181 and
adds the lines for B177, B222 and B229; ticket #1074 (GD29a) adds the A rows and B2-B92; ticket
#1075 (GD29b) adds the B100 and later rows.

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

## GD29b: done B100 and later (121 rows)

Checked 14 Dec 2026 against the Godot port on `main` (`5616198`) and the frozen JS answer key. Each
game row names the merged Godot, C# or parity probe. The B100+ process and bookkeeping rows are
project work; their evidence is the named document, workflow or issue, so no Godot runtime probe
applies. The probe is the named merged test or check; this audit recorded it from `main` and did
not rerun every test here. Ledger status is unchanged in this ticket.

### Game and port rows

| Row | Feature | Probe (Godot or C#) | Result |
|---|---|---|---|
| B154 | Player and AI orders through ExecCommand | B154 row above; `parity --step execCommand` at months 12 and 36 | matches |
| B155 | Monthly turn order in Turn.cs | `TurnTests`; full-campaign parity | matches |
| B157 | Economy sheet | `godot/tests/economy_sheet_test.gd` | matches |
| B158 | Trade and research sheets | `godot/tests/trade_research_sheet_test.gd` | matches |
| B159 | Politics and diplomacy sheets | `godot/tests/politics_diplomacy_sheet_test.gd` | matches |
| B161 | Dispatch and event card screens | `godot/tests/dispatch_event_test.gd` (dispatch.gd, event_card.gd) | matches |
| B162 | Guide, news and ledger pages | `godot/tests/guide_news_ledger_test.gd` | matches |
| B169 | Event cards on ten AI events | `godot/tests/dispatch_event_test.gd`; `EventsMonthTests` | matches |
| B171 | Regional court and Company actions | `RegionalCourtTests` | matches |
| B173 | Regional dispatch batch 3 and overrides | `RegionalDispatchTests` | matches |
| B174 | July Crisis outbreak | B174 row above; `GreatWarOutbreakTests` | matches |
| B175 | Great War exits | `GreatWarExitTests` | matches |
| B176 | Great War month and conferences | `GreatWarExitTests`; `GreatWarConferenceTests` | matches |
| B177 | Buildings | B177 row above; `BuildingsTests`; `bxAgg` at months 12 and 120 | matches |
| B178 | AI budget and campaign | `AiCampaignTests` | matches |
| B179 | Province sheet and tooltips | B179 row above; `godot/tests/province_sheet_test.gd` | matches |
| B180 | Nation sheet | `godot/tests/nation_sheet_test.gd` | matches |
| B181 | Build mode | B181 row above; `godot/tests/build_mode_test.gd` | matches |
| B183 | Nation flags in Godot | `godot/art/flags` (78 SVGs) | matches |
| B184 | Title screen and settings | `godot/tests/title_settings_test.gd` | matches |
| B186 | Armies and fleets on the map | `godot/tests/units_test.gd` | matches |
| B187 | Buildings on the map | `godot/tests/buildings_map_test.gd` | matches |
| B191 | Lahore dispatches | `RegionalDispatchTests` Punjab cases | matches |
| B192 | Bombay and Independent Finances | `RegionalDispatchTests` Bombay and India 1858 cases | matches |
| B193 | Wichale and Brazil dispatches | `RegionalDispatchTests` Wichale and Brazil cases | matches |
| B194 | Siam and Pacific dispatches | `RegionalDispatchTests` Siam and Pacific cases | matches |
| B208 | View contract and answer-key fixture | `node tools/export_view_fixture.mjs --check` | matches |
| B209 | Fixture economy, politics, military and units | Fixture check; `CampaignViewTests` | matches |
| B212 | EventsMonth list-mutation fix | `EventsMonthTests` | matches |
| B215 | Fixture provinces block | Fixture check | matches |
| B220 | Live units on the map and GPU timing | `godot/tests/units_test.gd` pieces and optional benchmark | matches |
| B221 | Live event and dispatch wiring | `godot/tests/dispatch_event_test.gd` live card | matches |
| B222 | Live build commands and Works page | B222 row above; `godot/tests/build_mode_test.gd` live path | matches |
| B223 | World prices, research previews, live routing | `godot/tests/trade_research_sheet_test.gd` | matches |
| B224 | Global diplomacy data and stance routing | `godot/tests/politics_diplomacy_sheet_test.gd`; `DiplomacyViewTests` | matches |
| B225 | Shell navigation, live news, battles and ranking | `godot/tests/guide_news_ledger_test.gd` | matches |
| B226 | Fixture world, research, politics, diplomacy, construction | Fixture check | matches |
| B228 | Fixture military and units blocks | Fixture check; `node test_view_military.js` | matches |
| B229 | Monthly turn after #1194 | B229 row above; `TurnTests` | matches |
| B230 | Live military sheet orders | `godot/tests/military_sheet_test.gd` | matches |
| B231 | Live works board and map scenarios | `godot/tests/works_board_test.gd` | matches |
| B232 | Live nation sheet aims, ranking and budget | `godot/tests/nation_sheet_test.gd` | matches |
| B233 | Fixture-backed command bridge | `CommandBridgeTests` | matches |
| B234 | Turn.cs advance follow-up | `TurnTests` | matches |
| B241 | Reforms table, costs and status | `ModernTablesTests` | matches |
| B242 | AI reform scoring and picking | `ModernAiTests` | matches |
| B243 | Monthly AI reform decision | `ModernAiTests` | matches |
| B244 | Westernising card path | `ModernWestTests` | matches |
| B248 | AI programme choice | `ProgrammeAiTests` | matches |
| B251 | Replay parity at month 309 | Seed-7 parity to month 310 | matches |
| B253 | Recruit, theatre, works and nation order kinds | `CommandKindTests` | matches |
| B255 | EndWar unification and German war steps | `EndWarTests`; `parity --step endWar` | matches |
| B256 | Test-build cheat command | `CommandKindTests`; `godot/tests/cheat_test.gd` | matches |
| B257 | Westernising branch in the AI month | `ModernWestTests`; seed-7 parity past month 404 | matches |
| B258 | Production campaign host and Settings cheat | `godot/tests/campaign_host_test.gd` | matches |
| B261 | New game month 0 in C# | `NewGameBuildTests`; `NewGameMonthZeroTests`; `new_game_host_test.gd` | matches |
| B264 | Month 641 Wichale advice parity | `WichaleAdviceTests` | matches |
| B265 | Wichale advice in C# | `WichaleAdviceTests`; seed-7 parity past month 641 | matches |
| B267 | No `indiaConcessionEnabled` key | Seed-7 parity to month 1200 | matches |
| B270 | Diplomacy stances routed to C# | `godot/tests/politics_diplomacy_sheet_test.gd` stances | matches |
| B271 | CampaignView diplomacy block | `godot/tests/politics_diplomacy_sheet_test.gd`; `DiplomacyViewTests` | matches |

### Process and bookkeeping rows

| Row | What it is | Evidence | Result |
|---|---|---|---|
| B102 | Shared agent rules | `docs/CLAUDE.md`; `AGENTS.md`; `GEMINI.md` | n/a (process) |
| B103 | Gemini automatic PR review | `.github/workflows/gemini-review.yml` | n/a (process) |
| B104 | Claude owns map and look briefs | `docs/MAP_LOOK_ORDER.md`; `docs/MASTER_PLAN.md` | n/a (process) |
| B105 | Figma atlas map frame, superseded | Superseded by the Godot map (GD3, GD4); no probe applies | n/a (superseded) |
| B113 | Agent model routing and schedules | `docs/AGENT_OPS.md` sections 6 to 9 | n/a (process) |
| B116 | AI Studio instruction set | `docs/AI_STUDIO.md` | n/a (process) |
| B117 | Claim commands under concurrency | `.github/workflows/coord.yml` | n/a (process) |
| B124 | Fewer wasted tokens and CI runs | `.github/workflows/android.yml`, `night.yml`, `gemini-review.yml` | n/a (process) |
| B125 | Devlog review | Issue #729; rows B137 and B138 | n/a (process) |
| B136 | Old JS build limits for Godot | `docs/GODOT_PLAN.md` province and speed limits | n/a (process) |
| B141 | Claude and Codex standing prompts | `docs/CLAUDE_PROMPT.md`; `docs/CODEX_PROMPT.md` | n/a (process) |
| B144 | Province research and border sources | `docs/BOUNDARY_SOURCES_1836_1936.md` | n/a (process) |
| B145 | Cliopatria credit | `NOTICE.md` | n/a (process) |
| B148 | Safe DeepSeek setup | `docs/DEEPSEEK_SETUP.md`; `docs/deepseek-settings.example.json` | n/a (process) |
| B149 | GD12 split into four tickets | Issues #910 to #914 (closed) | n/a (process) |
| B152 | Codex resume rule and stale claims | `docs/CODEX_PROMPT.md`; `tools/coord.py stale` | n/a (process) |
| B153 | Codex work environment guide | `docs/CODEX_ENV_SETUP.md` | n/a (process) |
| B164 | OpenCode as bulk worker decision | `docs/COORDINATION.md` section 6 | n/a (process) |
| B165 | Worker PR checks | `tools/worker_pr_check.py` | n/a (process) |
| B166 | Codex and DeepSeek stay active | `docs/COORDINATION.md` section 6 | n/a (process) |
| B167 | Port work routed to Codex | `docs/CODEX_PROMPT.md`; `docs/DEEPSEEK_PORT_PROMPT.md` | n/a (process) |
| B168 | GD14 split approved | Ticket #1044; PR #1047 | n/a (process) |
| B170 | Port-first freeze | `docs/COORDINATION.md` section 1a | n/a (process) |
| B188 | GD29a audit | `docs/GODOT_PARITY.md`, GD29a section | n/a (process) |
| B190 | Pre-split remaining port tickets | `docs/GODOT_TICKET_MAP.md`; PR #1077 | n/a (process) |
| B195 | GD15b split into four parts | Issues #1078 to #1081 | n/a (process) |
| B196 | GD15b-1 narrowed | Issue #1085 | n/a (process) |
| B197 | Codex queue current | Superseded by row B198 | n/a (process) |
| B198 | Port queue moved to DeepSeek | `docs/DEEPSEEK_PORT_PROMPT.md` | n/a (process) |
| B199 | DeepSeek queue order | `docs/DEEPSEEK_PORT_PROMPT.md` | n/a (process) |
| B200 | OpenCode setup checked | `docs/OPENCODE_SETUP.md` | n/a (process) |
| B201 | OpenCode Windows app guide | `docs/OPENCODE_SETUP.md` | n/a (process) |
| B202 | OpenCode setup lines fixed | `docs/OPENCODE_SETUP.md` | n/a (process) |
| B203 | Two overnight OpenCode workers | `docs/OPENCODE_SETUP.md` | n/a (process) |
| B204 | Codex parallel worker again | `docs/COORDINATION.md` section 6 | n/a (process) |
| B206 | Coordination speed checks | `tools/coord.py`; `tools/coord_checks.py` | n/a (process) |
| B207 | Port chains unblocked, ready pool | `docs/PORT_READY_POOL.md` | n/a (process) |
| B210 | Ready split after the view contract | `docs/PORT_READY_POOL.md` | n/a (process) |
| B211 | No worker labels on tickets | `docs/COORDINATION.md` section 5 | n/a (process) |
| B213 | Blocked port tickets opened | Issue #1138; PR #1139 | n/a (process) |
| B214 | Duplicate ready section removed | `docs/PORT_READY_POOL.md` | n/a (process) |
| B216 | Follow-ups to B211 | `.github/workflows/agent-dispatch.yml` | n/a (process) |
| B217 | Codex brief ends with a pushed PR | `docs/CODEX_PROMPT.md` | n/a (process) |
| B218 | Automatic review and merge | `docs/COORDINATION.md` owner-approved merges | n/a (process) |
| B219 | Live-wiring backlog tickets | Issues #1171 to #1176 | n/a (process) |
| B227 | Port ready pool refilled | `docs/PORT_READY_POOL.md` | n/a (process) |
| B245 | modMonth split bookkeeping | Ledger rows B241 to B244 | n/a (process) |
| B246 | PR template prefill | `.github/pull_request_template.md` | n/a (process) |
| B247 | Nightly parity job | `.github/workflows/parity-nightly.yml` | n/a (process) |
| B249 | progBest bookkeeping | Ledger rows B248 and B249 | n/a (process) |
| B252 | One parity run rule | `docs/PARITY.md` | n/a (process) |
| B254 | Duplicate and umbrella bookkeeping | Ledger rows B187 and B254 | n/a (process) |
| B263 | New-game and diplomacy tickets filed | Issues #1290 to #1295 | n/a (process) |
| B266 | Ledger gaps closed, pool refilled | Issues #1305 and #1306; `docs/PORT_READY_POOL.md` | n/a (process) |
| B272 | Port completeness sweep | `docs/audit/PORT_GAP_SWEEP.md` | n/a (process) |
| B274 | 13 Dec ledger gaps and NG4 | `docs/PORT_READY_POOL.md`; issue #1351 | n/a (process) |
| B282 | Overnight chains of 10 | `docs/PLAN_NIGHT_CHAINS.md` | n/a (process) |
| B283 | Data/export table proof (GD46) | Ticket #1358 reopened; no `docs/audit/DATA_TABLES_PROOF.md` on `main` | gap, ticket #1358 |
| B284 | Godot sheet feature check (GD47) | Ticket #1359 reopened; no `docs/audit/SHEETS_FEATURE_PROOF.md` on `main` | gap, ticket #1359 |
| B285 | Paused ticket re-evaluation | `docs/audit/POST_PORT_REEVAL_2026-12-13.md` | n/a (process) |

### Gaps found

- **B283** names `docs/audit/DATA_TABLES_PROOF.md`, which is not in the tree. Ticket #1358 was closed
  by PR #1360's `Closes #1358` line before any work was done, so the audit reopened it. B283 now has
  a live ticket.
- **B284** (GD47) has no `docs/audit/SHEETS_FEATURE_PROOF.md`. Ticket #1359 was closed by the same
  PR line and is reopened for the same reason.
- No other done row in this group is silent: every game row names a merged probe, and every process
  row names its document, workflow or issue.

## Not covered here

- The ledger `probe` fields stay as the JS anchors: `tools/ledger.py --check` validates them
  against `src/*.js`. The Godot probe for each row is the table above.
- B222 and B229 were marked done after their parity lines were recorded above; this file is their
  parity line.
- The month-1200 full-state equality gate (#998, GD17c) is closed; B267 records seed-7 matches to
  month 1200.
- GD29b (#1075) covers the done rows with ids B100 and above; its table is above.

## Seed 7 re-pin (B476, 21 Dec 2026)

Owner decision (decision card, 21 Dec 2026): keep the four planned changes and re-pin seed 7 to the C# simulation.
- Turn order (H1b, #1650), AI building evaluator (AI2a, #1658), bond interest (FIN2b, #1480) and tech prerequisites (RES2c, #1453) change the game on purpose, so C# no longer equals the frozen JS past month 522.
- JS parity (`tools/state_core_hash.txt`, `b6c8020c...`) stays the answer key for months 1 to 522 only. Run `python3 tools/parity.py --seed 7 --months 522` for that check.
- New C# reference: month 1200 core hash `0d32ec48cfe3719d80099c296cfecfd50c7897cb02923ca2c091b2322c4cd4d0`, in `tools/state_core_hash_cs.txt`. Any later change to the C# simulation must keep this hash or re-pin with an owner decision.
- Restoring JS order is still possible: the patch is `/mnt/project-files/parity/seed7-restore-js-order.patch` (covers H1b, AI2a and FIN2b, not RES2c).
