# Ledger probe audit (Phase 1, read-only)

Date: 21 Dec 2026. Ledger B292, ticket #1387, owner request #1281, plan [../HARDENING_PLAN.md](../HARDENING_PLAN.md) section H1.2. Main at `fc0b3c4`. No code, data, tools or seed-7 hash changed; only this report is added.

Method: a read-only script read all 453 row files in `docs/ledger/*.json`, `docs/LEDGER.md`, `tools/ledger.py` and `src/` (`*.js`, `*.ts`).
Every row with status `done` or `partial` is listed below. A source probe is `file::regex` and was checked case-insensitively on main;
the match column gives the file and first matching line. Rows with `nosrc: true` have no source-code probe: their evidence is the
note text (PR, ticket, command or doc), or a command/evidence string stored in the `probe` field (13 rows). Features were not re-tested
in Godot or C#; PR numbers in notes were not re-fetched from GitHub (**not checked**). The port label follows the ledger status
(`done` -> Ported, `partial` -> Partly); whether a done row is byte-for-byte ported to Godot is **not checked** here.

## Totals

- Done or partial rows checked: **184** (done 160, partial 24).
- Rows with a source-code probe: **38**; verified 38, stale 0, missing 0.
- Rows with no probe: **146** (all `nosrc: true`): 13 carry a command/evidence string in `probe`, 133 have evidence only in the `note`. Named in section 2.
- Status: verified **183**, missing **1** (B16: note `this system` names no file, test, PR or command), stale **0**.
- Labels: Ported **159**, Partly **24**, Missing **0**, Dropped **0**, Unknown **1**.
- `py -3 tools/ledger.py --check` on main: `ledger ok`.

## 1. Source-code probes (38 rows)

| ID | Ledger row | Ledger status | Probe | Match on main | Verdict | Label |
|---|---|---|---|---|---|---|
| A1 | `docs/ledger/A1.json:4` | done | `turn.js::function monthTick` | `src/turn.js:3` | verified | Ported |
| A2 | `docs/ledger/A2.json:4` | done | `ui.js::cheat:\(\)=>` | `src/ui.js:300` | verified | Ported |
| A4 | `docs/ledger/A4.json:4` | done | `econ.js::RAILK` | `src/econ.js:3` | verified | Ported |
| A5 | `docs/ledger/A5.json:4` | partial | `defs.js::oil` | `src/defs.js:7` | verified | Partly |
| A6 | `docs/ledger/A6.json:4` | done | `econ.js::function econMonth` | `src/econ.js:34` | verified | Ported |
| A8 | `docs/ledger/A8.json:4` | done | `ui.js::scrollTop` | `src/ui.js:78` | verified | Ported |
| A12 | `docs/ledger/A12.json:4` | done | `turn.js::repayall` | `src/turn.js:88` | verified | Ported |
| A14 | `docs/ledger/A14.json:4` | partial | `modern.js::moderni` | `src/modern.js:1` | verified | Partly |
| A15 | `docs/ledger/A15.json:4` | done | `build.js::G.canal.suez` | `src/build.js:126` | verified | Ported |
| A16 | `docs/ledger/A16.json:4` | partial | `ui.js::function render` | `src/ui.js:78` | verified | Partly |
| A20 | `docs/ledger/A20.json:4` | partial | `diplo.js::War declaration refused` | `src/diplo.js:23` | verified | Partly |
| A22 | `docs/ledger/A22.json:4` | done | `build.js::Existing orders already reach the highest level` | `src/build.js:59` | verified | Ported |
| A23 | `docs/ledger/A23.json:4` | partial | `econ.js::tax` | `src/econ.js:86` | verified | Partly |
| A24 | `docs/ledger/A24.json:4` | partial | `build.js::great` | `src/build.js:37` | verified | Partly |
| A26 | `docs/ledger/A26.json:4` | partial | `ui_audio.js::const SND` | `src/ui_audio.js:3` | verified | Partly |
| A27 | `docs/ledger/A27.json:4` | partial | `diplo.js::coalition|deterren` | `src/diplo.js:64` | verified | Partly |
| A30 | `docs/ledger/A30.json:4` | partial | `defs.js::citizen` | `src/defs.js:41` | verified | Partly |
| A31 | `docs/ledger/A31.json:4` | done | `ui5.js::autosave|export` | `src/ui5.js:15` | verified | Ported |
| B2 | `docs/ledger/B2.json:4` | done | `ui6.js::function drawTheatres` | `src/ui6.js:349` | verified | Ported |
| B3 | `docs/ledger/B3.json:4` | done | `flags.js::flag` | `src/flags.js:2` | verified | Ported |
| B4 | `docs/ledger/B4.json:4` | done | `flags.js::PUN` | `src/flags.js:7` | verified | Ported |
| B5 | `docs/ledger/B5.json:4` | partial | `ui8.js::undo` | `src/ui8.js:8` | verified | Partly |
| B7 | `docs/ledger/B7.json:4` | partial | `ui5.js::function syncPixiAtlas` | `src/ui5.js:98` | verified | Partly |
| B9 | `docs/ledger/B9.json:4` | done | `events.js::EVENTS` | `src/events.js:2` | verified | Ported |
| B11 | `docs/ledger/B11.json:4` | done | `mil.js::blockade` | `src/mil.js:147` | verified | Ported |
| B12 | `docs/ledger/B12.json:4` | done | `mil.js::mobili` | `src/mil.js:221` | verified | Ported |
| B14 | `docs/ledger/B14.json:4` | partial | `ui8.js::undo` | `src/ui8.js:8` | verified | Partly |
| B20 | `docs/ledger/B20.json:4` | partial | `ui5.js::function syncPixiAtlas` | `src/ui5.js:98` | verified | Partly |
| B39 | `docs/ledger/B39.json:4` | partial | `ui_day.js::function endDay` | `src/ui_day.js:46` | verified | Partly |
| B51 | `docs/ledger/B51.json:4` | done | `ui5.js::LC_TEST_BUILD` | `src/ui5.js:330` | verified | Ported |
| B52 | `docs/ledger/B52.json:4` | partial | `ui_day.js::function endDay` | `src/ui_day.js:46` | verified | Partly |
| B53 | `docs/ledger/B53.json:4` | partial | `ui_day.js::function endDay` | `src/ui_day.js:46` | verified | Partly |
| B171 | `docs/ledger/B171.json:4` | done | `regional.js::function companyBudget` | `src/regional.js:206` | verified | Ported |
| B255 | `docs/ledger/B255.json:4` | done | `events.js::endWar=function` | `src/events.js:79` | verified | Ported |
| B257 | `docs/ledger/B257.json:4` | done | `modern.js::westernis` | `src/modern.js:53` | verified | Ported |
| B264 | `docs/ledger/B264.json:4` | done | `history.js::wichale\(country\)` | `src/history.js:6` | verified | Ported |
| B265 | `docs/ledger/B265.json:4` | done | `history.js::wichale\(country\)` | `src/history.js:6` | verified | Ported |
| B273 | `docs/ledger/B273.json:4` | partial | `ai.js::function evaluateNationActions` | `src/ai.js:21` | verified | Partly |

All 38 probes still match the frozen JS reference on main; none are stale or missing.

## 2. Rows with no probe (146 rows)

| ID | Ledger row | Ledger status | Evidence found | Verdict | Label |
|---|---|---|---|---|---|
| B16 | `docs/ledger/B16.json:4` | done | this system | missing | Unknown |
| B17 | `docs/ledger/B17.json:4` | done | PR #51; owner set bypass | verified | Ported |
| B19 | `docs/ledger/B19.json:4` | done | docs/ASSETS.md, docs/assets.json, tools/assets_check.py; asset files for #41, #43, #44 still to add; owner 27 Nov (B42): AI-made art... | verified | Ported |
| B21 | `docs/ledger/B21.json:4` | done | from owner, Claude chat 27 Nov 2026; CLAUDE.md and AGENTS.md updated (PR #77); branch protection without bypass set by the owner 27 Nov | verified | Ported |
| B23 | `docs/ledger/B23.json:4` | done | from owner, Claude chat 27 Nov 2026; docs/COORDINATION.md, tools/coord.py, coord.yml (PR COORD1); merged PR #87; /claim and board re... | verified | Ported |
| B26 | `docs/ledger/B26.json:4` | done | from owner, Claude chat 27 Nov 2026; docs/ROADMAP.md merged in PR #103; tools/coord.py audit checks plan coverage | verified | Ported |
| B42 | `docs/ledger/B42.json:4` | done | from owner, Claude chat 27 Nov 2026 ("ai made art can be added"); done: docs/ASSETS.md AI kind (owner 27 Nov) | verified | Ported |
| B44 | `docs/ledger/B44.json:4` | done | from owner, Claude chat 27 Nov; done: PR #154 (review doc and plan v3), 28 Nov | verified | Ported |
| B46 | `docs/ledger/B46.json:4` | done | from owner, Claude chat 27 Nov 2026; re-plan = plan v3 (B58), PLAN_1_0, PLAN_1_1 and docs/README.md (DOC2 #664); marked done by Clau... | verified | Ported |
| B54 | `docs/ledger/B54.json:4` | done | from owner, Claude chat 27 Nov 2026; every open ticket labelled for:claude (25), for:codex (64) or for:aistudio (12); #83 waits for ... | verified | Ported |
| B58 | `docs/ledger/B58.json:4` | done | from owner, Claude chat 27 Nov; done: PR #161, docs/PLAN_V3.md adopted, 28 Nov | verified | Ported |
| B63 | `docs/ledger/B63.json:4` | done | from owner, Claude chat 28 Nov; done: PR #200, docs/ASSETS.md and tools/assets_check.py, 28 Nov | verified | Ported |
| B64 | `docs/ledger/B64.json:4` | done | from owner, Claude chat 28 Nov; done: PR #202, data/raw/geo/natural_earth/; later download batches get new rows | verified | Ported |
| B65 | `docs/ledger/B65.json:4` | done | done 29 Nov 2026 (#203 closed): Codex pushes t/ branches and opens PRs through the GitHub connector (gh pr create is blocked by Grap... | verified | Ported |
| B69 | `docs/ledger/B69.json:4` | done | from owner request #261 (29 Nov 2026). Done: review rule and zip rules in docs/COORDINATION.md and AI_STUDIO.md; FX2 and FX3 merged;... | verified | Ported |
| B70 | `docs/ledger/B70.json:4` | done | from owner request #261 (29 Nov 2026); done: PR #263 (CLAUDE.md budgets) | verified | Ported |
| B73 | `docs/ledger/B73.json:4` | done | ticket #323, PR #324: docs/AGENT_OPS.md (agent split, token rules, daily loop); scheduled morning triage and auto-rerun of cancelled... | verified | Ported |
| B74 | `docs/ledger/B74.json:4` | done | from owner, Claude chat 29 Nov 2026, #344; ticket #345, PR #347: docs/retro/M0_RETRO.md | verified | Ported |
| B76 | `docs/ledger/B76.json:4` | partial | from owner, Claude chat 29 Nov 2026, #348; review in PR #362 (docs/retro/PROJECT_REVIEW_2026-11-29.md); fixes in tickets #349, #350,... | verified | Partly |
| B78 | `docs/ledger/B78.json:4` | done | from from owner, Claude chat 29 Nov 2026, #369; ticket #370; docs/OWNER_TEST.md merged in PR #367 | verified | Ported |
| B79 | `docs/ledger/B79.json:4` | partial | from owner, Claude chat 29 Nov 2026, #371; tickets #372-#380 (SAVEBUG1, MAPFEEL1, MAPLOOK1, UIDENSITY1, BUILD2, SPEED1, DETAIL1, NAV... | verified | Partly |
| B80 | `docs/ledger/B80.json:4` | done | from owner, Claude chat 29 Nov 2026, #382; ticket #382; M1 plan agent columns changed | verified | Ported |
| B81 | `docs/ledger/B81.json:4` | partial | from owner, Claude chat 29 Nov 2026, #388; ticket #389 MAPSTD1; docs/MAP_STANDARD.md; M1 plan: real map is Step 2, before the daily ... | verified | Partly |
| B91 | `docs/ledger/B91.json:4` | done | answered in docs/retro/DIRECTION_2026-12-04.md (ticket #556); owner approved decisions D1-D7 as B94 on 4 Dec 2026 | verified | Ported |
| B92 | `docs/ledger/B92.json:4` | done | answered in docs/retro/DIRECTION_2026-12-04.md section 5 (ticket #556); Blender work runs under B94 and ticket #561 | verified | Ported |
| B102 | `docs/ledger/B102.json:4` | done | from owner, Claude chat, 2026-12-04, #627; merged in PR #639 (ticket #637) | verified | Ported |
| B103 | `docs/ledger/B103.json:4` | done | from owner, Claude chat, 2026-12-04, #627; Gemini review workflow merged (GEM1, pinned, no tools, skips without a key) | verified | Ported |
| B104 | `docs/ledger/B104.json:4` | done | from owner, Claude chat, 2026-12-04, #643; written into MASTER_PLAN 3.0 and docs/MAP_LOOK_ORDER.md (PR #646) | verified | Ported |
| B105 | `docs/ledger/B105.json:4` | done | closed as superseded by the Godot map (GD3, GD4, owner decision 11 Dec 2026): the atlas look now comes from the Godot map, not the F... | verified | Ported |
| B109 | `docs/ledger/B109.json:4` | partial | from owner, Claude chat, 2026-12-04, #654; dead code and stale files cleared by CLEAN1 (#655, PR #656); board and plan streamlining ... | verified | Partly |
| B113 | `docs/ledger/B113.json:4` | done | from from owner, Claude chat 5 Dec 2026; issue #691; done 5 Dec 2026: AGENT_OPS sections 6, 7, 9 merged (PR #693, #715); scheduled t... | verified | Ported |
| B116 | `docs/ledger/B116.json:4` | done | from from owner, Claude chat 5 Dec 2026; #718; ticket #719; AI Studio instruction set merged (AISOPS1, #719) | verified | Ported |
| B117 | `docs/ledger/B117.json:4` | done | from agent finding, Claude chat 5 Dec 2026; ticket #716; PR #717 merged: comment commands get their own concurrency group | verified | Ported |
| B120 | `docs/ledger/B120.json:4` | partial | from owner request #416; implementation tickets #417–#431 and PRs #432–#446 | verified | Partly |
| B124 | `docs/ledger/B124.json:4` | done | from owner, Claude thread 'Cut wasted tokens in workflow', 6 Dec 2026, via coordinator; ticket #789 Shipped via PR 796. | verified | Ported |
| B125 | `docs/ledger/B125.json:4` | done | from owner, Claude chat 5 Dec 2026 (#729); review and engine-switch cost posted on #729 (6 Dec 2026); owner chose both ideas: B137 #... | verified | Ported |
| B136 | `docs/ledger/B136.json:4` | done | from owner, Claude thread 'Find old limits to drop for Godot', 6 Dec 2026; review in /mnt/project-files/godot-limits/old-build-limit... | verified | Ported |
| B141 | `docs/ledger/B141.json:4` | done | Verified 13 Dec: docs/CLAUDE_PROMPT.md and docs/CODEX_PROMPT.md exist in the repo. Ticket #839 closed. | verified | Ported |
| B144 | `docs/ledger/B144.json:4` | done | done: GIS1d (#859) boundary and source assessment, GIS1e (#864) Cliopatria polity borders, GIS1f (#884) 415 list reconciled; sub-tic... | verified | Ported |
| B145 | `docs/ledger/B145.json:4` | done | Cliopatria CC BY 4.0 credit in NOTICE.md, merged in PR 902 (ticket #875). UMN terms check is a separate open item, not part of this ... | verified | Ported |
| B148 | `docs/ledger/B148.json:4` | done | from owner, project thread 'Simulation Of Campaign', 7 Dec 2026 ('let's setup DeepSeek properly so it doesn't mess up our project');... | verified | Ported |
| B149 | `docs/ledger/B149.json:4` | done | Verified 13 Dec: GD12a-d (#911-#914) are closed; split came from owner request #910. | verified | Ported |
| B152 | `docs/ledger/B152.json:4` | done | done: Codex resume rules and stale-claim check (#932, commit 43a26d6 on main) | verified | Ported |
| B153 | `docs/ledger/B153.json:4` | done | done: Codex work environment setup guide (PR #941, commit a14864d on main) | verified | Ported |
| B154 | `docs/ledger/B154.json:4` | done | Owner-approved ledger change (12 Dec 2026): ported in #996, merged; parity ticket covers it | verified | Ported |
| B155 | `docs/ledger/B155.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1186; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B157 | `docs/ledger/B157.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1258; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B158 | `docs/ledger/B158.json:4` | done | done: PR 1157 merged (fixture-backed trade and research sheets, #1000) | verified | Ported |
| B159 | `docs/ledger/B159.json:4` | done | done: PR 1156 merged (fixture-backed sheets, #1001) | verified | Ported |
| B161 | `docs/ledger/B161.json:4` | done | ticket merged (PR merged on main, planner audit 12 Dec 2026) | verified | Ported |
| B162 | `docs/ledger/B162.json:4` | done | ticket merged (PR merged on main, planner audit 12 Dec 2026) | verified | Ported |
| B164 | `docs/ledger/B164.json:4` | done | from owner, project thread, 11 Dec 2026; merged PR #1026 (ticket #1024); Codex role corrected by B166 | verified | Ported |
| B165 | `docs/ledger/B165.json:4` | done | Done: worker checks merged in PR 1030 (11 Dec); ticket #1029. | verified | Ported |
| B166 | `docs/ledger/B166.json:4` | done | from owner via coordinator, project thread, 11 Dec 2026; merged PR #1033 (ticket #1032) | verified | Ported |
| B167 | `docs/ledger/B167.json:4` | done | ticket #1038; PR for #1038 updates docs/DEEPSEEK_PORT_PROMPT.md, docs/CODEX_PROMPT.md and labels | verified | Ported |
| B168 | `docs/ledger/B168.json:4` | done | ticket #1044 closed by PR #1047 (part 2); part 1 is #747 | verified | Ported |
| B169 | `docs/ledger/B169.json:4` | done | from planner, split of #747, 11 Dec 2026; done via PR 1051 (#1048 closed). Port row: no src probe (C# port) | verified | Ported |
| B170 | `docs/ledger/B170.json:4` | done | ticket #1052 closed; freeze rule holds | verified | Ported |
| B173 | `docs/ledger/B173.json:4` | done | ticket merged (PR merged on main, planner audit 12 Dec 2026) | verified | Ported |
| B174 | `docs/ledger/B174.json:4` | done | Owner-approved ledger change (12 Dec 2026): ported in #1187, merged; parity ticket covers it | verified | Ported |
| B175 | `docs/ledger/B175.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1216; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B176 | `docs/ledger/B176.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1237; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B177 | `docs/ledger/B177.json:4` | done | from planner, split of #749, 11 Dec 2026; all parts on main: #1093 PR 1097, #1094 PR 1101, #1100 PR 1103, #1095 PR 1105, #1104 PR 11... | verified | Ported |
| B178 | `docs/ledger/B178.json:4` | done | Done: GD16b ported in #1064 (closed); parent #749 stays open for the other parts. | verified | Ported |
| B179 | `docs/ledger/B179.json:4` | done | Owner-approved ledger change (12 Dec 2026): ported in #1065, merged; parity ticket covers it | verified | Ported |
| B180 | `docs/ledger/B180.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1198; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B181 | `docs/ledger/B181.json:4` | done | Owner-approved ledger change (12 Dec 2026): ported in #1067, merged; parity ticket covers it | verified | Ported |
| B183 | `docs/ledger/B183.json:4` | done | done 11 Dec 2026: duplicate of GD24F (#821, PR 822, merged 6 Dec); #1069 closed as duplicate | verified | Ported |
| B184 | `docs/ledger/B184.json:4` | done | done 11 Dec 2026: merged as PR 1090 (#1070, squash 893929a); title and settings scenes on main, no cheat | verified | Ported |
| B186 | `docs/ledger/B186.json:4` | done | ticket merged (PR merged on main, planner audit 12 Dec 2026) | verified | Ported |
| B187 | `docs/ledger/B187.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1188; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B188 | `docs/ledger/B188.json:4` | done | Done by GD29a #1074 (PR 1317): Godot probes for A rows and B2-B92 recorded; part 2 is #1075. | verified | Ported |
| B190 | `docs/ledger/B190.json:4` | done | done 11 Dec 2026: planner split merged in PR 1077 (e705c57) | verified | Ported |
| B191 | `docs/ledger/B191.json:4` | done | done 11 Dec 2026: Lahore Settlement and Revenue and Sovereignty dispatches merged in PR 1084 (aeccc5d) | verified | Ported |
| B192 | `docs/ledger/B192.json:4` | done | Done: GD15b-2 ported in #1081 (closed). | verified | Ported |
| B193 | `docs/ledger/B193.json:4` | done | probe field: #1079 closed; merged in PR 1111 (main 0c0f8c5) | verified | Ported |
| B194 | `docs/ledger/B194.json:4` | done | PR 1137 merged; ticket #1080 closed | verified | Ported |
| B195 | `docs/ledger/B195.json:4` | done | done 11 Dec 2026: split merged in PR 1083 (c29ca2b), tickets #1078 to #1081 | verified | Ported |
| B196 | `docs/ledger/B196.json:4` | done | done 11 Dec 2026: narrowing and Independent Finances move in #1085 (closed), reflected in #1081 | verified | Ported |
| B197 | `docs/ledger/B197.json:4` | done | done 11 Dec 2026: superseded by B198; Codex has no new tickets beyond in-flight PRs | verified | Ported |
| B198 | `docs/ledger/B198.json:4` | done | probe field: docs and ledger only; tools/coord.py audit ok, tools/ledger.py --check ok | verified | Ported |
| B199 | `docs/ledger/B199.json:4` | done | probe field: docs and ledger only; tools/coord.py audit ok, tools/ledger.py --check ok | verified | Ported |
| B200 | `docs/ledger/B200.json:4` | done | probe field: docs and ledger only; tools/coord.py audit ok, tools/ledger.py --check ok | verified | Ported |
| B201 | `docs/ledger/B201.json:4` | done | probe field: docs and ledger only; tools/coord.py audit ok for B201 | verified | Ported |
| B202 | `docs/ledger/B202.json:4` | done | probe field: docs and ledger only; tools/coord.py audit ok for B202 | verified | Ported |
| B203 | `docs/ledger/B203.json:4` | done | Planner check (12 Dec 2026): set up in PR 1118, ticket #1117 closed on merge. Row closed by the audit-gap ticket #1126. | verified | Ported |
| B204 | `docs/ledger/B204.json:4` | done | Codex parallel-worker role in docs/COORDINATION.md §6 and docs/CODEX_PROMPT.md; ticket #1121 closed on merge; stale 'Retired Codex' ... | verified | Ported |
| B206 | `docs/ledger/B206.json:4` | done | Shipped in PR 1123, ticket #1122 closed on merge. Audit-gap ticket #1126. | verified | Ported |
| B207 | `docs/ledger/B207.json:4` | done | Shipped in PR 1124, ticket #1119 closed on merge (docs/PORT_READY_POOL.md). Audit-gap ticket #1126. | verified | Ported |
| B208 | `docs/ledger/B208.json:4` | done | probe field: node tools/export_view_fixture.mjs --check (exit 0) | verified | Ported |
| B209 | `docs/ledger/B209.json:4` | done | probe field: node tools/export_view_fixture.mjs --check (exit 0) | verified | Ported |
| B210 | `docs/ledger/B210.json:4` | done | probe field: python3 tools/coord.py audit (no gap for B210) | verified | Ported |
| B211 | `docs/ledger/B211.json:4` | done | ticket closed; PR merged on main (planner audit, 12 Dec 2026) | verified | Ported |
| B212 | `docs/ledger/B212.json:4` | done | ticket closed; PR merged on main (planner audit, 12 Dec 2026) | verified | Ported |
| B213 | `docs/ledger/B213.json:4` | done | PR 1139 merged; ticket #1138 closed | verified | Ported |
| B214 | `docs/ledger/B214.json:4` | done | probe field: python3 tools/ledger.py --check (exit 0) | verified | Ported |
| B215 | `docs/ledger/B215.json:4` | done | probe field: node tools/export_view_fixture.mjs --check (exit 0) | verified | Ported |
| B216 | `docs/ledger/B216.json:4` | done | ticket closed; PR merged on main (planner audit, 12 Dec 2026) | verified | Ported |
| B217 | `docs/ledger/B217.json:4` | done | ticket closed; PR merged on main (planner audit, 12 Dec 2026) | verified | Ported |
| B218 | `docs/ledger/B218.json:4` | done | ticket closed; PR merged on main (planner audit, 12 Dec 2026) | verified | Ported |
| B219 | `docs/ledger/B219.json:4` | done | Done: backlog tickets #1171 to #1176 created by the planner (#1177 split). | verified | Ported |
| B220 | `docs/ledger/B220.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1220; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B221 | `docs/ledger/B221.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1223; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B222 | `docs/ledger/B222.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1206; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B223 | `docs/ledger/B223.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1222; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B224 | `docs/ledger/B224.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1221; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B225 | `docs/ledger/B225.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1261; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B226 | `docs/ledger/B226.json:4` | done | probe field: node tools/export_view_fixture.mjs --check (exit 0) | verified | Ported |
| B227 | `docs/ledger/B227.json:4` | done | done: docs/PORT_READY_POOL.md refreshed 12 Dec 10:22 UTC; #1174 and #1175 moved back to blocked on #998 | verified | Ported |
| B228 | `docs/ledger/B228.json:4` | done | probe field: node tools/export_view_fixture.mjs --check (exit 0); node test_view_military.js | verified | Ported |
| B229 | `docs/ledger/B229.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1205; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B230 | `docs/ledger/B230.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1263 (Closes #1200); checked from the merged PR body. Process/port row, no JS source ... | verified | Ported |
| B231 | `docs/ledger/B231.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1253; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B232 | `docs/ledger/B232.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1260; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B233 | `docs/ledger/B233.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1218; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B234 | `docs/ledger/B234.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1217; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B241 | `docs/ledger/B241.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1236; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B242 | `docs/ledger/B242.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1238; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B243 | `docs/ledger/B243.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1241; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B244 | `docs/ledger/B244.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1239; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B245 | `docs/ledger/B245.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1229; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B246 | `docs/ledger/B246.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1240; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B247 | `docs/ledger/B247.json:4` | done | tools/parity.py and .github/workflows/parity-nightly.yml on main (B236, #1232 closed): seed 7, 120 months, reports and never fails. | verified | Ported |
| B248 | `docs/ledger/B248.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1245; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B249 | `docs/ledger/B249.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1244; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B251 | `docs/ledger/B251.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1262 (Closes #1250); checked from the merged PR body. Parity matches to month 310 (pa... | verified | Ported |
| B252 | `docs/ledger/B252.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1252; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B253 | `docs/ledger/B253.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1259; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B254 | `docs/ledger/B254.json:4` | done | Ledger close (13 Dec 2026): work merged in PR #1255; checked from the merged PR body. Process/port row, no JS source probe. | verified | Ported |
| B256 | `docs/ledger/B256.json:4` | done | Cheat() in sim/LongCentury.Sim/Commands.cs adds 100 million per press in test builds (checked on main 13 Dec). Live Settings hook is... | verified | Ported |
| B258 | `docs/ledger/B258.json:4` | done | Campaign host (godot/app/CampaignHost.cs) merged as PR #1298 on 13 Dec 2026; Settings cheat wiring from #1280. | verified | Ported |
| B261 | `docs/ledger/B261.json:4` | done | NG3 #1292 merged (PR 1336): C# NewGame builds month 0 itself, byte-identical to JS. Godot switch tracked by B268 (#1322). | verified | Ported |
| B262 | `docs/ledger/B262.json:4` | partial | C# diplomacy orders merged (DP0-DP3b, tickets #1294-#1296, #1321). Godot stances still disabled: tracked by B270 (ticket #1329). War... | verified | Partly |
| B263 | `docs/ledger/B263.json:4` | done | Filed as #1289 (closed). Port tickets #1290 to #1295 (NG1 to NG3, DP0 to DP2) exist. | verified | Ported |
| B266 | `docs/ledger/B266.json:4` | done | Planner ticket #1307; tickets #1305 (B255) and #1306 (B257) added. | verified | Ported |
| B267 | `docs/ledger/B267.json:4` | done | Fixed by PARITY2 #1319. Parity seed 7 now matches to month 1200 on main (13 Dec 2026 run). | verified | Ported |
| B270 | `docs/ledger/B270.json:4` | done | Godot diplomacy stances routed to C#: PR 1338 merged 13 Dec (#1329). | verified | Ported |
| B271 | `docs/ledger/B271.json:4` | done | CampaignView diplomacy block added: PR 1339 merged 13 Dec (#1330). | verified | Ported |
| B272 | `docs/ledger/B272.json:4` | done | Sweep done: report docs/audit/PORT_GAP_SWEEP.md, gaps filed as B270 (ticket #1329) and B271 (ticket #1330); sweep ticket #1332 closed. | verified | Ported |
| B274 | `docs/ledger/B274.json:4` | done | Planner ticket #1351 (this PR): filled the ready pool with GD39-GD45 (#1344-#1350) and closed the audit gap. The NG4 clause duplicat... | verified | Ported |
| B278 | `docs/ledger/B278.json:4` | done | Ledger close (14 Dec 2026): proof in docs/audit/PROGRAMMES_PROOF.md; 5 ported, 15 ported inlined, 0 gaps, 3 dropped on purpose. Proc... | verified | Ported |
| B282 | `docs/ledger/B282.json:4` | done | ticket #1353 closed; chain plan merged (PR 1355) | verified | Ported |
| B283 | `docs/ledger/B283.json:4` | done | ticket #1358 closed | verified | Ported |
| B284 | `docs/ledger/B284.json:4` | done | ticket #1359 closed | verified | Ported |
| B285 | `docs/ledger/B285.json:4` | done | ticket #1361 closed; table in docs/audit/POST_PORT_REEVAL_2026-12-13.md | verified | Ported |
| B289 | `docs/ledger/B289.json:4` | partial | Partial 14 Dec 2026: early pure modRoll skips modPlan; isolated 1936 modMonth 27-46 -> 0.06-0.13 ms. Seed-7 parity months 0-365 matc... | verified | Partly |

## Proposed tickets (not filed)

- **B16 evidence**: `docs/ledger/B16.json:5` (note `this system`) has neither a probe nor file/test/PR/command evidence; add the file, test or PR that proves the process rule holds. Status missing, label Unknown.
