# Owner promises audit (H1.3, ledger B294)

Date: 21 Dec 2026. Ticket #1389 (ledger B294). Base: `origin/main` at `fc0b3c4` (fetched 21 Dec 2026).
Scope: read-only audit of the owner promises named in `docs/HARDENING_PLAN.md:55` and `docs/HARDENING_PLAN.md:110-111`.
Only this file is added. No file in `src/`, `sim/`, `godot/`, `tools/` or any state/hash file is changed.

## Summary

| Promise | Finding | Status | One-line owner note |
|---|---|---|---|
| Nation flags | Ported | Holds | — |
| 100 million Settings cheat in test builds only | Ported | Holds | — |
| Full offline play | Ported | Holds | — |
| Same rules for every nation | Partly | Partly | Some rules still name specific nations in code instead of reading data; ten open H3 tickets convert them. |
| Hero nations (Britain, Ottoman Empire, Sikh Empire, Prussia, United States) | Partly | Partly | All five exist in data and the engine can start them, but the Godot title has no nation picker and New game always starts Switzerland. |
| 415 provinces | Partly | Partly | The map draws 415 shapes, but the simulation still runs 184 provinces; the owner also asked on 20 Dec to add 13 filler shapes (target 428). |
| AI-made art with its prompt recorded in docs/ASSETS.md | Ported | Holds | — |
| Game theory on major decisions | Partly | Partly | War, guarantee, reform and theatre choices use scoring, but the shared evaluator is written and tested with nothing calling it; budget and building choices still follow if-then rules. |

## 1. Nation flags — Ported, Holds

- `docs/ASSETS.md:127-137` is the "Godot nation flags" section: 78 tags ship as `godot/art/flags/<TAG>.svg`, source is the original `src/flags.js` artwork, and `tools/export_flags.mjs` regenerates them.
- `godot/art/flags/` contains 78 `.svg` files. `data/export/WORLD.json:1` has 62 starting nations; a script check found 0 missing flags. The 16 extra SVGs are formed/dormant tags (`ALB`, `ARM`, `BUL`, `CRO`, `CSA`, `CUB`, `CZE`, `FIN`, `GER`, `HUN`, `IRL`, `ITA`, `NOR`, `PHI`, `POL`, `UKR`).
- `godot/ui/nation_flag.gd:9-21` loads `res://art/flags/<TAG>.svg` and uses the formed tag when present (`:11-13`). `godot/ui/shell.gd:57-70` sets the top-bar flag; `godot/ui/nation_sheet.gd:110-115` sets the nation-sheet flag.
- `godot/tests/nation_sheet_test.gd:47-48` checks the Switzerland flag in the sheet and top bar; `:66-86` checks a formed `GER` flag and that missing art leaves the slot blank.
- Limit: `node tools/export_flags.mjs --check` reports all 78 stale in this Windows worktree because the checkout uses CRLF (`core.autocrlf=true`); a normalised export comparison is not checked here. No Godot tests were run for this report.

## 2. 100 million Settings cheat in test builds only — Ported, Holds

Exact code path, from the release build inward:

1. `godot/app/CampaignHost.cs:38-39`: when `title.tscn` enters the tree, it passes `ApplyTestCommand` to the title only if `OS.IsDebugBuild()` is true.
2. `godot/ui/title.gd:87-93`: `_configure_settings` computes `test_build := OS.is_debug_build()` and gives Settings the `_apply_test_command` callable only when `test_build and _exec_command.is_valid()`.
3. `godot/ui/title.gd:95-100`: `_apply_test_command` refuses unless `OS.is_debug_build()` and the adapter is valid, and stamps `testBuild` on the order.
4. `godot/ui/settings.gd:67-68`: `_build` adds `_cheat_row()` only when `_test_build and exec_command.is_valid()`. `:111-114` `configure` sets both; `:139-144` `_add_cheat` refuses unless both are set and sends `{"kind": "cheat", "amount": 100000000}`.
5. `godot/app/CampaignHost.cs:46-54`: `ApplyTestCommand` refuses unless `OS.IsDebugBuild()` and `kind == "cheat"`; it stamps `command["testBuild"] = true` and applies the order.
6. `sim/LongCentury.Sim/Commands.cs:48` routes `"cheat"` to `Cheat` at `:70-80`. `Cheat` refuses unless the actor is the player and `state.G["testBuild"]` or `command["testBuild"]` is true (`:73-74`); otherwise it adds exactly 100,000,000 to `tr` (`:76`) and increments `G.cheat` (`:77-78`).

Outside test builds, `OS.IsDebugBuild()` is false: the title gets no adapter, Settings gets an invalid callable and `false`,
no `CheatButton` is created, `ApplyTestCommand` refuses, and `Commands.Cheat` refuses any non-player or unflagged order.
A bare Settings scene also hides the row because `exec_command` is invalid (`godot/ui/settings.gd:67`).

- Test coverage in tree (not run for this report): `godot/tests/cheat_test.gd:39-56` checks three presses send three 100M cheat commands in a test build; `:59-63` release hides the button; `:66-72` bare scene hides it; `:74-98` checks layout at 915x412 and 640x360 with 125% text.
- `godot/tests/campaign_host_test.gd:22-45`: debug live presses add 100M each and update the hint; release title/Settings exposes no button or adapter.
- `sim/LongCentury.Tests/CommandKindTests.cs:128-146`: test build adds exactly 100M per press; `:149-165`: refused cheat preserves state and serial.

Residual note: the exclusion is a runtime `OS.IsDebugBuild()` gate, not a compile-time `#if DEBUG` removal; the C# command trusts a `testBuild` flag. Open ticket #1435 (V22a) covers compiling the Settings cheat out of release builds. No new ticket proposed.

## 3. Full offline play — Ported, Holds

- Command run: `git grep -n -i "http" -- godot sim` (Git equivalent of `grep -rn "http" godot sim`) returned **78**
  matching lines. Every match is line 1 of `godot/art/flags/<TAG>.svg` and is the SVG namespace
  `xmlns="http://www.w3.org/2000/svg"`, for example `godot/art/flags/AFG.svg:1`. Non-xmlns matches: **0**.
- Network-API search run: `git grep -n -E "\b(HTTPClient|HTTPRequest|WebSocket|WebRTC|ENet|PacketPeer|StreamPeer|TCPServer|UDPServer|JavaScriptBridge)\b|OS\.shell_open|https?://" -- godot sim ':!godot/art/flags/*.svg'` returned **0** matches.
- Network calls found in `godot/` or `sim/`: **none**.
- The Godot project main scene and autoload are local: `godot/project.godot:5` (`res://ui/title.tscn`) and `:9` (`CampaignHost="*res://app/CampaignHost.cs"`).
- Device airplane-mode run is **not checked** (open ticket #1462, V24b). No Godot or Android build was run for this report.
- Note: the frozen JS `android/app/src/main/AndroidManifest.xml:41` still declares the `INTERNET` permission; it is not part of the Godot export preset (`godot/export_presets.cfg:1-19`). Whether any packaging step adds permissions to the Godot APK is not checked.

## 4. Same rules for every nation — Partly, Partly

- Rule: `CLAUDE.md:25` "Never test a nation tag (`=== \"GBR\"`); nation differences come from data (rule 1)." Also `AGENTS.md:21`, `docs/HARDENING_PLAN.md:110`, and `docs/DESIGN.md:17`.
- Grep run: `rg -n --glob '*.cs' '"[A-Z]{3}"' sim/LongCentury.Sim` returned **674** matching lines (671 non-comment) across 46 `.cs` files. Not every match is a nation tag (some are province IDs such as `LOM` or `SLH`, or data keys), but confirmed nation-special rule branches remain:
  - `sim/LongCentury.Sim/EconIncome.cs:521`: `tag == "GBR"` gives Britain a company-budget deduction.
  - `sim/LongCentury.Sim/Events.cs:200`: `tag is "GBR" or "FRA"` sets the starting slavery reform differently.
  - `sim/LongCentury.Sim/Campaign.cs:16-17, 222, 239, 253, 268`: hard-coded `PUN` Punjab challenge and standing orders.
  - `sim/LongCentury.Sim/Events.HistoricalCards.cs:99, 109, 211`: player-tag branches for `RUS`, `OTT` and `JAP`.
  - `sim/LongCentury.Sim/Regional.cs:11-27`: 16 seat constants used by dispatch/action registration
    (`GBR`, `PUN`, `ETH`, `SAR`, `BRA`, `ITA`, `FRA`, `SIA`, `USA`, `CHL`, `BOL`, `PEU`, `PER`, `KOR`, `JAP`, `CHI`).
  - `sim/LongCentury.Sim/NewGameBuild.cs:11-27` and `sim/LongCentury.Sim/NewGameStart.cs:11-33`: per-nation navy/extra-army and relation/alliance tables in code rather than data tables.
- Existing open tickets already cover conversion on this base: #1426 (H3a `Campaign.cs:16`),
  #1427 (H3b `EconIncome.cs:521`), #1428 (H3c `Events.HistoricalCards.cs:99,109`),
  #1429-#1431 and #1531-#1537 (H3d1-H3d10), and #1432 (H3e grep gate test).
  Ledger split rows are B415-B421 at `docs/LEDGER.md:453-459`. None is merged on this base.

Owner note: most rules are shared, but several branches still name specific nations in code instead of reading data; the open H3 tickets are converting those tag literals. No new ticket proposed for this row.

## 5. Hero nations — Partly, Partly

- Promise: `docs/LEDGER.md:104` (B58: Britain, Ottoman Empire, Sikh Empire, Prussia, United States = `GBR`, `OTT`, `PUN`, `PRU`, `USA`). `docs/PLAN_1_0.md:9` says "Five polished hero nations ..., all 62 nations playable"; `docs/PLAN_1_0.md:70` places five polished hero nations in M2 (July 2027).
- Data: `data/export/WORLD.json:1` has 62 starting nations, and all five hero tags (`GBR`, `OTT`, `PUN`, `PRU`, `USA`) are present.
- C# engine can start any player tag: `sim/LongCentury.Sim/State.cs:83` forwards to
  `NewGameBuild.NewGame(seed, player)`; `sim/LongCentury.Sim/NewGameBuild.cs:157-185` accepts `player`
  and clears that seat's AI flag at `:183`. Pinned tests only cover the default Switzerland seat:
  `sim/LongCentury.Tests/NewGameMonthZeroTests.cs:13-15` calls `State.NewGame(seed)` without a player;
  `godot/tests/new_game_host_test.gd:19-26` checks seeds 7 and 11.
- Godot build cannot choose a nation: `godot/ui/title.gd:48-49` has only New game and Settings buttons;
  `:73-75` `_start_game` opens `shell.tscn` without choosing a tag; yet `godot/ui/strings.csv:10` tells the
  player "Lead one of sixty-two nations". `godot/app/CampaignHost.cs:15` starts `State.NewGame(7)`
  (default `"SWI"`); `:23-27` `StartNewGame(int seed)` takes no player tag. Every Godot new game therefore
  starts as Switzerland, not as a hero nation.
- Partial hero content exists in C#, for example `sim/LongCentury.Sim/Campaign.cs:220-268` (Punjab
  challenge), `sim/LongCentury.Sim/Regional.cs:108-143` (Punjab dispatches), and historical cards in
  `sim/LongCentury.Sim/Events.HistoricalCards.cs:16-35`; the 60 hero-nation event pack and polish remain M2 work.

Owner note: the five hero nations exist in the data and the engine can start them, but the Godot title has no nation choice yet and every new game starts as Switzerland.

Proposed ticket (not filed): add a Godot nation picker (hero nations first, all 62 playable), pass the chosen tag through `CampaignHost.StartNewGame(seed, tag)` to `State.NewGame`, and test that each hero tag starts with that player.

## 6. 415 provinces — Partly, Partly

- Promise: `docs/LEDGER.md:188` (B143: 415 provinces, Europe 150, Americas 60, East and South-East Asia 70, no Europe/Americas province removed; supersedes the 400 in B135).
- Later owner change: `docs/LEDGER.md:460` (B422) and `docs/MAP_FILL_PLAN.md:3-5` record that on 20 Dec the
  owner pressed "Add big blank regions", moving the target from 415 to **428** (415 + 13 filler provinces).
  The sim tickets #1440-#1443 wait for the owner's shape approval (B426), per `docs/MAP_FILL_PLAN.md:58-61`.
- Map side on this base: `data/geo/provinces_1836_km.geojson:1` has 415 features; `data/geo/anchors.csv` has
  415 data rows; `data/geo/map_to_sim.csv` has 415 data rows with 415 distinct map ids; `data/provinces/plan.csv`
  has 415 data rows. `godot/map/README.md:3` says the map shows the 415 real-geography 1836 shapes.
- Simulation side on this base: `data/export/WORLD_PROVINCES_1.json:1` to `_6.json:1` contain
  31+32+32+30+30+29 = **184** provinces; `data/export/WORLD.json:1` has a 184-entry `provs` list.
  `godot/map/README.md:3` states "The simulation still runs on the 184 sim provinces until the sim split (GIS2d)."
  All 415 map shapes map onto those 184 sim ids through `data/geo/map_to_sim.csv`.
  `godot/tests/province_sheet_test.gd:21` checks the fixture has 184 provinces.
- Open work: ready ticket #1543 (MAP4a) appends 13 filler rows to `anchors.csv` and `map_to_sim.csv`; both files still have 415 data rows on this base. `docs/PROVINCE_CENSUS.md:8,18,27` still quotes the old 400-province plan and is stale.

Owner note: the map draws 415 shapes, but the simulation still runs on 184 provinces; the owner also just asked to add 13 filler shapes (target 428), and the sim split waits for shape approval.

Existing tickets cover the main fix (#1543 for the 13 filler rows; paused #1440-#1443 for the sim split and pin, held by B426). Proposed ticket (not filed): update stale province-count docs (`docs/PROVINCE_CENSUS.md` still says 400) in the same count-change work.

## 7. AI-made art with its prompt recorded in docs/ASSETS.md — Ported, Holds

- Rule: `docs/ASSETS.md:5` says AI-made assets still record their prompt there; `docs/ASSETS.md:28` lists the
  `AI` kind requirements (tool and model, prompt, created date, reviewed_by; commercial-use terms);
  `docs/ASSETS.md:112-114` lists the three AI sample rows with tool, model, prompt, created date and reviewed_by.
- Manifest: `docs/assets.json` has 12 items (8 OFL fonts, 1 PD `assets/map/land.geojson`, 3 AI). The AI items are
  `assets/samples/era1_army_token.webp` (`docs/assets.json:12-22`), `era1_event_picture.webp` (`:24-33`) and
  `era1_map_frame.webp` (`:36-45`). Each includes `"prompt"` (`:16`, `:28`, `:40`) and
  `"reviewed_by": "aistudio (owner review pending)"` (`:18`, `:30`, `:42`).
- Checker: `tools/assets_check.py:106-107` rejects any AI item missing `tool`, `prompt`, `created` or `reviewed_by`; `tools/assets_check.py:96-101` verifies every file under `assets/` and `public/assets/` is listed and hashed.
- Run result: `python tools/assets_check.py` exited 1 with 1 problem:
  `assets/map/land.geojson: sha256 does not match` (not an AI item; all three AI rows passed the AI-field checks).
  The three files are marked `style_sample: true` (`docs/assets.json:21,33,45`) and
  `rg -n "era1_|assets/samples" godot sim --glob '!*.uid'` returned 0 matches, so no AI art is referenced by the
  Godot build yet. Owner sign-off is still marked pending.

Proposed ticket (not filed): refresh the `assets/map/land.geojson` sha256 in `docs/assets.json` so `tools/assets_check.py` passes.

## 8. Game theory on major decisions — Partly, Partly

- Definition: `docs/HARDENING_PLAN.md:111` requires the AI to weigh options by expected value and locks it with
  "scenarios where the best choice is known (alliance joins, guarantee, war declaration) and a test that the AI
  picks it." `docs/DESIGN.md:214-223` describes one evaluator (AI1) for every decision, counsel and AI alike.
- The shared evaluator is ported and tested but unused: `sim/LongCentury.Sim/NationActions.cs:51-54` says
  "Nothing in the game calls it yet; wiring it into AI decisions changes play and needs owner approval";
  `Evaluate` is at `:63`. `sim/LongCentury.Tests/NationActionsTests.cs:18` checks it against the JS answer key
  (23 cases, `docs/ledger/B273.json:5`). `docs/ledger/B273.json:4-5` is `partial` with "nothing calls it", and
  `docs/LEDGER.md:311` is `partial`. `rg -n "NationActions" sim/LongCentury.Sim` matches only `NationActions.cs`,
  so there is no production caller.
- Partial weighted scoring exists in separate heuristics:
  - Budget and building AI: `sim/LongCentury.Sim/Ai.cs:16-101` uses threshold/if-then rules, called from `Turn.cs:79` and `Ai.cs:69`; it does not call the evaluator.
  - Reform choice: `sim/LongCentury.Sim/ModernMonth.cs:41` calls `ModernAi.Plan`; `sim/LongCentury.Sim/ModernAi.cs:99-127` computes a weighted `Evaluate`/`Plan` score.
  - War choice: `sim/LongCentury.Sim/DiplomacyClaims.cs:179-215` computes `EvaluateWar` (probability * gain minus losses, infamy and coalition risk), called at `:229` in `AiWarMonth`.
  - Guarantees: `sim/LongCentury.Sim/DiplomacyGuaranteeAi.cs:44-62` defines `GuaranteeValue`/`GuaranteeWorth`, used at `:95`, `:104` and `:127`.
  - Theatre targets and fronts: `sim/LongCentury.Sim/TheatreOrders.cs:109,259` (`TargetWorth`) and `sim/LongCentury.Sim/TheatreEvaluation.cs:27-67,149-153` (odds and losses).
- Missing: one evaluator wired into budget and building choices (and decision cards); known-best-choice scenario tests for alliance joins, guarantees and war declarations are **not checked** in this pass.

Owner note: war, guarantee, reform and theatre choices already weigh gains and risks, but the shared game-theory evaluator is written and tested with nothing calling it; budget and building choices still follow if-then rules.

Existing open tickets cover part of the wiring: #1341 (B273, wire evaluator into AI budget part 1 of 2),
#1444 (AI2a building choice), #1445 (AI2b budget options), #1446 (AI2c seed pin). Proposed ticket (not filed):
add known-best-choice AI scenario tests (alliance join, guarantee, war declaration) that fail if the AI ignores the evaluator.

## Commands run and limits

- `python tools/ledger.py --check` -> `ledger ok` on this branch (no ledger file changed).
- `git grep -n -i "http" -- godot sim` -> 78 matches, all flag SVG `xmlns` lines; non-xmlns matches 0.
- Network-API search (command in section 3) -> 0 matches.
- `rg -n --glob '*.cs' '"[A-Z]{3}"' sim/LongCentury.Sim` -> 674 matching lines, 671 non-comment, 46 files.
- `python tools/assets_check.py` -> 1 problem: `assets/map/land.geojson: sha256 does not match`.
- `node tools/export_flags.mjs --check` -> reports all 78 stale in this Windows worktree because of CRLF line endings; normalized export checking is not checked.
- `rg -n "era1_|assets/samples" godot sim --glob '!*.uid'` -> 0 matches.
- Godot tests, .NET tests, airplane-mode device run and the co-located 415-shape render check were not run: **not checked**.

## Seed-7 hash

- Before: `tools/state_hash.txt` = `36ae90e02858688396b12c702c3180673bbe591c5ac9e1aa33a924484215fe07`.
- Before: `tools/state_core_hash.txt` = `b6c8020cf905a53c48aa9d69e213f1a5f767de76244d7afe73e054eeed79c2a9`.
- After: unchanged (report-only change; no `src/`, `sim/`, `godot/`, `tools/state_*` file touched).

## Proposed tickets (not filed)

1. Add a Godot nation picker so New game can start any of the 62 nations (hero nations first), pass the chosen tag from `CampaignHost.StartNewGame` to `State.NewGame`, and test that each hero tag starts with that player.
2. Add known-best-choice AI scenario tests (alliance joins, guarantee, war declarations) that assert the AI picks the winning option after the evaluator is wired in; existing #1341 and #1444-#1446 cover the wiring itself.
3. Refresh the `assets/map/land.geojson` sha256 in `docs/assets.json` so `tools/assets_check.py` passes.
4. Update `docs/PROVINCE_CENSUS.md` (still quotes 400 provinces) to the current 415/428 count in the province-count work.

Existing open tickets already cover the other gaps: same-rules tag removal #1426-#1432 and #1531-#1537; map/sim 415-to-428 work #1543 and paused #1440-#1443; game-theory wiring #1341 and #1444-#1446.
