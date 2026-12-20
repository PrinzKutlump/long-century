# Ledger probe audit (Phase 1, read-only)

Date: 21 Dec 2026 (main at `fc0b3c4`). Ledger B292, ticket #1387, owner request #1281. Plan: [../../docs/HARDENING_PLAN.md](../HARDENING_PLAN.md).

Scope: every ledger row marked `done` or `partial` in `docs/ledger/*.json` (184 rows: 160 done, 24 partial),
out of 452 total rows. Read-only check; no src/, sim/, godot/, tools/state_* or seed-7 hash changed; no tickets filed.

Method: `python3` loaded every `docs/ledger/*.json` row. A source probe `file::regex` was matched case-insensitively
in `src/**/*.js` and `src/**/*.ts` and the first matching line cited. Evidence-only rows (`nosrc` or a note/probe command)
were checked for cited repo paths on disk, commits in git, and referenced issue/PR numbers on GitHub (`git log` plus one
GraphQL check of the 40 numbers not in git log; all 217 distinct numbers exist).

Status words: `verified` = the probe matches or the cited file/commit/PR/issue exists on main; `stale` = the row says
done/partial but its note says it was superseded, obsolete or a duplicate; `missing` = the row has no probe and no
evidence identifier (file, commit, test or PR/issue number).

Port labels: `Ported` = the row evidence says ported or cites an existing C#/Godot file; `Partly` = ledger status partial
(unless dropped); `Dropped` = ledger note says superseded/obsolete/duplicate, with the citation given; `Missing` = no port
claimed; `Unknown` = port status not re-proved in this ticket (not checked).

## Totals

| Measure | Number |
|---|---|
| Ledger rows in total | 452 |
| Rows audited (done or partial) | 184 (done 160, partial 24) |
| Rows with a source probe | 38 |
| Rows with evidence only (no source probe) | 146 |
| Verified | 164 |
| Missing | 11 |
| Stale | 9 |
| Ported / Partly / Missing / Dropped / Unknown | 38 / 19 / 0 / 4 / 123 |

Rows with no probe or evidence identifier (missing, 11): B16, B136, B161, B162, B173, B186, B211, B212, B216, B217, B218.

Stale rows (superseded/obsolete/duplicate or failing command evidence, still done/partial, 9): B20, B105, B183, B197, B208, B209, B215, B226, B228.

## Rows with no source probe (146)

B16, B17, B19, B21, B23, B26, B42, B44, B46, B54, B58, B63, B64, B65, B69, B70, B73, B74, B76, B78, B79, B80, B81, B91, B92, B102, B103, B104, B105, B109, B113, B116, B117, B120, B124, B125, B136, B141, B144, B145
B148, B149, B152, B153, B154, B155, B157, B158, B159, B161, B162, B164, B165, B166, B167, B168, B169, B170, B173, B174, B175, B176, B177, B178, B179, B180, B181, B183, B184, B186, B187, B188, B190, B191, B192, B193
B194, B195, B196, B197, B198, B199, B200, B201, B202, B203, B204, B206, B207, B208, B209, B210, B211, B212, B213, B214, B215, B216, B217, B218, B219, B220, B221, B222, B223, B224, B225, B226, B227, B228, B229, B230
B231, B232, B233, B234, B241, B242, B243, B244, B245, B246, B247, B248, B249, B251, B252, B253, B254, B256, B258, B261, B262, B263, B266, B267, B270, B271, B272, B274, B278, B282, B283, B284, B285, B289

## Findings

| ID | Ledger | Probe or evidence found | Probe status | Port label |
|---|---|---|---|---|
| A1 | done | src probe `turn.js::function monthTick` matches `src/turn.js:3` | verified | Unknown |
| A2 | done | src probe `ui.js::cheat:\(\)=>` matches `src/ui.js:300` | verified | Unknown |
| A4 | done | src probe `econ.js::RAILK` matches `src/econ.js:3` | verified | Unknown |
| A5 | partial | src probe `defs.js::oil` matches `src/defs.js:7` | verified | Partly |
| A6 | done | src probe `econ.js::function econMonth` matches `src/econ.js:34` | verified | Unknown |
| A8 | done | src probe `ui.js::scrollTop` matches `src/ui.js:78` | verified | Unknown |
| A12 | done | src probe `turn.js::repayall` matches `src/turn.js:88` | verified | Unknown |
| A14 | partial | src probe `modern.js::moderni` matches `src/modern.js:1` | verified | Partly |
| A15 | done | src probe `build.js::G.canal.suez` matches `src/build.js:126` | verified | Unknown |
| A16 | partial | src probe `ui.js::function render` matches `src/ui.js:78` | verified | Partly |
| A20 | partial | src probe `diplo.js::War declaration refused` matches `src/diplo.js:23` | verified | Partly |
| A22 | done | src probe `build.js::Existing orders already reach the highest level` matches `src/build.js:59` | verified | Unknown |
| A23 | partial | src probe `econ.js::tax` matches `src/econ.js:86` | verified | Partly |
| A24 | partial | src probe `build.js::great` matches `src/build.js:37` | verified | Partly |
| A26 | partial | src probe `ui_audio.js::const SND` matches `src/ui_audio.js:3` | verified | Partly |
| A27 | partial | src probe `diplo.js::coalition|deterren` matches `src/diplo.js:64` | verified | Partly |
| A30 | partial | src probe `defs.js::citizen` matches `src/defs.js:41` | verified | Partly |
| A31 | done | src probe `ui5.js::autosave|export` matches `src/ui5.js:15` | verified | Unknown |
| B2 | done | src probe `ui6.js::function drawTheatres` matches `src/ui6.js:349` | verified | Unknown |
| B3 | done | src probe `flags.js::flag` matches `src/flags.js:2` | verified | Unknown |
| B4 | done | src probe `flags.js::PUN` matches `src/flags.js:7` | verified | Unknown |
| B5 | partial | src probe `ui8.js::undo` matches `src/ui8.js:8` | verified | Partly |
| B7 | partial | src probe `ui5.js::function syncPixiAtlas` matches `src/ui5.js:98` | verified | Partly |
| B9 | done | src probe `events.js::EVENTS` matches `src/events.js:2` | verified | Unknown |
| B11 | done | src probe `mil.js::blockade` matches `src/mil.js:147` | verified | Unknown |
| B12 | done | src probe `mil.js::mobili` matches `src/mil.js:221` | verified | Unknown |
| B14 | partial | src probe `ui8.js::undo` matches `src/ui8.js:8` | verified | Partly |
| B16 | done | ledger `docs/ledger/B16.json:1`; no probe or evidence identifier (note: this system) | missing | Unknown |
| B17 | done | ledger `docs/ledger/B17.json:1`; refs #51 exist on GitHub | verified | Unknown |
| B19 | done | ledger `docs/ledger/B19.json:1`; file `docs/ASSETS.md` exists (line not checked); refs #41, #43, #44 exist on GitHub | verified | Ported |
| B20 | partial | src probe `ui5.js::function syncPixiAtlas` matches `src/ui5.js:98`; note says superseded 5 Dec 2026 by B122 (owner moved the game to Godot, #730) | stale | Dropped (owner moved the game to Godot, 5 Dec 2026) |
| B21 | done | ledger `docs/ledger/B21.json:1`; refs #77 exist on GitHub | verified | Unknown |
| B23 | done | ledger `docs/ledger/B23.json:1`; file `docs/COORDINATION.md` exists (line not checked); refs #87, #88 exist on GitHub | verified | Ported |
| B26 | done | ledger `docs/ledger/B26.json:1`; file `docs/ROADMAP.md` exists (line not checked); refs #103 exist on GitHub | verified | Ported |
| B39 | partial | src probe `ui_day.js::function endDay` matches `src/ui_day.js:46` | verified | Partly |
| B42 | done | ledger `docs/ledger/B42.json:1`; file `docs/ASSETS.md` exists (line not checked) | verified | Ported |
| B44 | done | ledger `docs/ledger/B44.json:1`; refs #154 exist on GitHub | verified | Unknown |
| B46 | done | ledger `docs/ledger/B46.json:1`; file `docs/README.md` exists (line not checked); refs #664 exist on GitHub | verified | Ported |
| B51 | done | src probe `ui5.js::LC_TEST_BUILD` matches `src/ui5.js:330` | verified | Ported |
| B52 | partial | src probe `ui_day.js::function endDay` matches `src/ui_day.js:46` | verified | Partly |
| B53 | partial | src probe `ui_day.js::function endDay` matches `src/ui_day.js:46` | verified | Partly |
| B54 | done | ledger `docs/ledger/B54.json:1`; refs #83 exist on GitHub | verified | Unknown |
| B58 | done | ledger `docs/ledger/B58.json:1`; file `docs/PLAN_V3.md` exists (line not checked); refs #161 exist on GitHub | verified | Ported |
| B63 | done | ledger `docs/ledger/B63.json:1`; file `docs/ASSETS.md` exists (line not checked); refs #200 exist on GitHub | verified | Ported |
| B64 | done | ledger `docs/ledger/B64.json:1`; file `data/raw/geo/natural_earth//` exists (line not checked); refs #202 exist on GitHub | verified | Ported |
| B65 | done | ledger `docs/ledger/B65.json:1`; refs #203 exist on GitHub | verified | Unknown |
| B69 | done | ledger `docs/ledger/B69.json:1`; file `docs/COORDINATION.md` exists (line not checked); refs #261, #273, #203 exist on GitHub | verified | Ported |
| B70 | done | ledger `docs/ledger/B70.json:1`; refs #261, #263 exist on GitHub | verified | Unknown |
| B73 | done | ledger `docs/ledger/B73.json:1`; file `docs/AGENT_OPS.md` exists (line not checked); refs #323, #324 exist on GitHub | verified | Ported |
| B74 | done | ledger `docs/ledger/B74.json:1`; file `docs/retro/M0_RETRO.md` exists (line not checked); refs #344, #345, #347 exist on GitHub | verified | Ported |
| B76 | partial | ledger `docs/ledger/B76.json:1`; file `docs/retro/PROJECT_REVIEW_2026-11-29.md` exists (line not checked); refs #348, #362, #349, #350 exist on GitHub | verified | Ported |
| B78 | done | ledger `docs/ledger/B78.json:1`; file `docs/OWNER_TEST.md` exists (line not checked); refs #369, #370, #367 exist on GitHub | verified | Ported |
| B79 | partial | ledger `docs/ledger/B79.json:1`; file `tools/android_save_test.mjs` exists (line not checked); refs #371, #372, #380, #370 exist on GitHub; command result not re-run | verified | Ported |
| B80 | done | ledger `docs/ledger/B80.json:1`; refs #382 exist on GitHub | verified | Unknown |
| B81 | partial | ledger `docs/ledger/B81.json:1`; file `docs/MAP_STANDARD.md` exists (line not checked); refs #388, #389 exist on GitHub | verified | Ported |
| B91 | done | ledger `docs/ledger/B91.json:1`; file `docs/retro/DIRECTION_2026-12-04.md` exists (line not checked); refs #556 exist on GitHub | verified | Ported |
| B92 | done | ledger `docs/ledger/B92.json:1`; file `docs/retro/DIRECTION_2026-12-04.md` exists (line not checked); refs #556, #561 exist on GitHub | verified | Ported |
| B102 | done | ledger `docs/ledger/B102.json:1`; refs #627, #639, #637 exist on GitHub | verified | Unknown |
| B103 | done | ledger `docs/ledger/B103.json:1`; refs #627 exist on GitHub | verified | Unknown |
| B104 | done | ledger `docs/ledger/B104.json:1`; file `docs/MAP_LOOK_ORDER.md` exists (line not checked); refs #643, #646 exist on GitHub | verified | Ported |
| B105 | done | ledger `docs/ledger/B105.json:1`; note says superseded by the Godot map (GD3, GD4, owner decision 11 Dec 2026): the atlas look now comes from the Godot map, not the Figma frame | stale | Dropped (owner decision 11 Dec 2026: Godot map) |
| B109 | partial | ledger `docs/ledger/B109.json:1`; refs #654, #655, #656, #657 exist on GitHub | verified | Partly |
| B113 | done | ledger `docs/ledger/B113.json:1`; refs #691, #693, #715 exist on GitHub | verified | Unknown |
| B116 | done | ledger `docs/ledger/B116.json:1`; refs #718, #719 exist on GitHub | verified | Unknown |
| B117 | done | ledger `docs/ledger/B117.json:1`; refs #716, #717 exist on GitHub | verified | Unknown |
| B120 | partial | ledger `docs/ledger/B120.json:1`; refs #416, #417, #431, #432 exist on GitHub | verified | Partly |
| B124 | done | ledger `docs/ledger/B124.json:1`; refs #789, #796 exist on GitHub | verified | Unknown |
| B125 | done | ledger `docs/ledger/B125.json:1`; refs #729, #815, #816 exist on GitHub | verified | Unknown |
| B136 | done | ledger `docs/ledger/B136.json:1`; no probe or evidence identifier (note: from owner, Claude thread 'Find old limits to drop for Godot', 6 Dec 2) | missing | Unknown |
| B141 | done | ledger `docs/ledger/B141.json:1`; file `docs/CLAUDE_PROMPT.md` exists (line not checked); refs #839 exist on GitHub | verified | Ported |
| B144 | done | ledger `docs/ledger/B144.json:1`; refs #859, #864, #884, #848 exist on GitHub | verified | Unknown |
| B145 | done | ledger `docs/ledger/B145.json:1`; refs #902, #875 exist on GitHub | verified | Unknown |
| B148 | done | ledger `docs/ledger/B148.json:1`; refs #907 exist on GitHub | verified | Unknown |
| B149 | done | ledger `docs/ledger/B149.json:1`; refs #911, #914, #910 exist on GitHub | verified | Unknown |
| B152 | done | ledger `docs/ledger/B152.json:1`; commit `43a26d6` exists; refs #932 exist on GitHub | verified | Unknown |
| B153 | done | ledger `docs/ledger/B153.json:1`; commit `a14864d` exists; refs #941 exist on GitHub | verified | Unknown |
| B154 | done | ledger `docs/ledger/B154.json:1`; refs #996 exist on GitHub | verified | Ported |
| B155 | done | ledger `docs/ledger/B155.json:1`; refs #1186 exist on GitHub | verified | Unknown |
| B157 | done | ledger `docs/ledger/B157.json:1`; refs #1258 exist on GitHub | verified | Unknown |
| B158 | done | ledger `docs/ledger/B158.json:1`; refs #1157, #1000 exist on GitHub | verified | Unknown |
| B159 | done | ledger `docs/ledger/B159.json:1`; refs #1156, #1001 exist on GitHub | verified | Unknown |
| B161 | done | ledger `docs/ledger/B161.json:1`; no probe or evidence identifier (note: ticket merged (PR merged on main, planner audit 12 Dec 2026)) | missing | Unknown |
| B162 | done | ledger `docs/ledger/B162.json:1`; no probe or evidence identifier (note: ticket merged (PR merged on main, planner audit 12 Dec 2026)) | missing | Unknown |
| B164 | done | ledger `docs/ledger/B164.json:1`; refs #1026, #1024 exist on GitHub | verified | Unknown |
| B165 | done | ledger `docs/ledger/B165.json:1`; refs #1030, #1029 exist on GitHub | verified | Unknown |
| B166 | done | ledger `docs/ledger/B166.json:1`; refs #1033, #1032 exist on GitHub | verified | Unknown |
| B167 | done | ledger `docs/ledger/B167.json:1`; file `docs/DEEPSEEK_PORT_PROMPT.md` exists (line not checked); refs #1038 exist on GitHub | verified | Ported |
| B168 | done | ledger `docs/ledger/B168.json:1`; refs #1044, #1047, #747 exist on GitHub | verified | Unknown |
| B169 | done | ledger `docs/ledger/B169.json:1`; refs #747, #1051, #1048 exist on GitHub | verified | Unknown |
| B170 | done | ledger `docs/ledger/B170.json:1`; refs #1052 exist on GitHub | verified | Unknown |
| B171 | done | src probe `regional.js::function companyBudget` matches `src/regional.js:206` | verified | Unknown |
| B173 | done | ledger `docs/ledger/B173.json:1`; no probe or evidence identifier (note: ticket merged (PR merged on main, planner audit 12 Dec 2026)) | missing | Unknown |
| B174 | done | ledger `docs/ledger/B174.json:1`; refs #1187 exist on GitHub | verified | Ported |
| B175 | done | ledger `docs/ledger/B175.json:1`; refs #1216 exist on GitHub | verified | Unknown |
| B176 | done | ledger `docs/ledger/B176.json:1`; refs #1237 exist on GitHub | verified | Unknown |
| B177 | done | ledger `docs/ledger/B177.json:1`; refs #749, #1093, #1097, #1094 exist on GitHub | verified | Unknown |
| B178 | done | ledger `docs/ledger/B178.json:1`; refs #1064, #749 exist on GitHub | verified | Ported |
| B179 | done | ledger `docs/ledger/B179.json:1`; refs #1065 exist on GitHub | verified | Ported |
| B180 | done | ledger `docs/ledger/B180.json:1`; refs #1198 exist on GitHub | verified | Unknown |
| B181 | done | ledger `docs/ledger/B181.json:1`; refs #1067 exist on GitHub | verified | Ported |
| B183 | done | ledger `docs/ledger/B183.json:1`; refs #821, #822, #1069 exist on GitHub; note says duplicate of GD24F (#821, PR 822, merged 6 Dec) | stale | Dropped (duplicate of GD24F, ledger note) |
| B184 | done | ledger `docs/ledger/B184.json:1`; commit `893929a` exists; refs #1090, #1070 exist on GitHub | verified | Unknown |
| B186 | done | ledger `docs/ledger/B186.json:1`; no probe or evidence identifier (note: ticket merged (PR merged on main, planner audit 12 Dec 2026)) | missing | Unknown |
| B187 | done | ledger `docs/ledger/B187.json:1`; refs #1188 exist on GitHub | verified | Unknown |
| B188 | done | ledger `docs/ledger/B188.json:1`; refs #1074, #1317, #1075 exist on GitHub | verified | Unknown |
| B190 | done | ledger `docs/ledger/B190.json:1`; commit `e705c57` exists; refs #1077 exist on GitHub | verified | Unknown |
| B191 | done | ledger `docs/ledger/B191.json:1`; commit `aeccc5d` exists; refs #1084 exist on GitHub | verified | Unknown |
| B192 | done | ledger `docs/ledger/B192.json:1`; refs #1081 exist on GitHub | verified | Ported |
| B193 | done | ledger `docs/ledger/B193.json:1`; commit `0c0f8c5` exists; refs #1079, #1111, #1055 exist on GitHub | verified | Unknown |
| B194 | done | ledger `docs/ledger/B194.json:1`; refs #1137, #1080 exist on GitHub | verified | Unknown |
| B195 | done | ledger `docs/ledger/B195.json:1`; commit `c29ca2b` exists; refs #1083, #1078, #1081 exist on GitHub | verified | Unknown |
| B196 | done | ledger `docs/ledger/B196.json:1`; refs #1085, #1081 exist on GitHub | verified | Unknown |
| B197 | done | ledger `docs/ledger/B197.json:1`; note says superseded by B198 | stale | Dropped (superseded by B198, ledger note) |
| B198 | done | ledger `docs/ledger/B198.json:1`; file `tools/coord.py` exists (line not checked); refs #1089, #1088 exist on GitHub | verified | Unknown |
| B199 | done | ledger `docs/ledger/B199.json:1`; file `tools/coord.py` exists (line not checked); refs #1091 exist on GitHub | verified | Unknown |
| B200 | done | ledger `docs/ledger/B200.json:1`; file `tools/coord.py` exists (line not checked); refs #1093 exist on GitHub | verified | Unknown |
| B201 | done | ledger `docs/ledger/B201.json:1`; file `tools/coord.py` exists (line not checked); refs #1107, #1106 exist on GitHub | verified | Unknown |
| B202 | done | ledger `docs/ledger/B202.json:1`; file `tools/coord.py` exists (line not checked); commit `0c018e2` exists; refs #1110, #1108 exist on GitHub | verified | Unknown |
| B203 | done | ledger `docs/ledger/B203.json:1`; refs #1118, #1117, #1126 exist on GitHub | verified | Unknown |
| B204 | done | ledger `docs/ledger/B204.json:1`; file `docs/COORDINATION.md` exists (line not checked); refs #1121, #1126 exist on GitHub | verified | Ported |
| B206 | done | ledger `docs/ledger/B206.json:1`; refs #1123, #1122, #1126 exist on GitHub | verified | Unknown |
| B207 | done | ledger `docs/ledger/B207.json:1`; file `docs/PORT_READY_POOL.md` exists (line not checked); refs #1124, #1119, #1126 exist on GitHub | verified | Ported |
| B208 | done | ledger `docs/ledger/B208.json:1`; check `node tools/export_view_fixture.mjs --check` exits 1: fixture stale; file `tools/export_view_fixture.mjs:1` exists | stale | Unknown |
| B209 | done | ledger `docs/ledger/B209.json:1`; check `node tools/export_view_fixture.mjs --check` exits 1: fixture stale; file `tools/export_view_fixture.mjs:1` exists | stale | Unknown |
| B210 | done | ledger `docs/ledger/B210.json:1`; file `tools/coord.py` exists (line not checked); refs #1130, #1129 exist on GitHub; command result not re-run | verified | Unknown |
| B211 | done | ledger `docs/ledger/B211.json:1`; no probe or evidence identifier (note: ticket closed; PR merged on main (planner audit, 12 Dec 2026)) | missing | Unknown |
| B212 | done | ledger `docs/ledger/B212.json:1`; no probe or evidence identifier (note: ticket closed; PR merged on main (planner audit, 12 Dec 2026)) | missing | Unknown |
| B213 | done | ledger `docs/ledger/B213.json:1`; refs #1139, #1138 exist on GitHub | verified | Unknown |
| B214 | done | ledger `docs/ledger/B214.json:1`; file `tools/ledger.py` exists (line not checked); refs #1143 exist on GitHub; command result not re-run | verified | Unknown |
| B215 | done | ledger `docs/ledger/B215.json:1`; check `node tools/export_view_fixture.mjs --check` exits 1: fixture stale; file `tools/export_view_fixture.mjs:1` exists | stale | Unknown |
| B216 | done | ledger `docs/ledger/B216.json:1`; no probe or evidence identifier (note: ticket closed; PR merged on main (planner audit, 12 Dec 2026)) | missing | Unknown |
| B217 | done | ledger `docs/ledger/B217.json:1`; no probe or evidence identifier (note: ticket closed; PR merged on main (planner audit, 12 Dec 2026)) | missing | Unknown |
| B218 | done | ledger `docs/ledger/B218.json:1`; no probe or evidence identifier (note: ticket closed; PR merged on main (planner audit, 12 Dec 2026)) | missing | Unknown |
| B219 | done | ledger `docs/ledger/B219.json:1`; refs #1171, #1176, #1177 exist on GitHub | verified | Unknown |
| B220 | done | ledger `docs/ledger/B220.json:1`; refs #1220 exist on GitHub | verified | Unknown |
| B221 | done | ledger `docs/ledger/B221.json:1`; refs #1223 exist on GitHub | verified | Unknown |
| B222 | done | ledger `docs/ledger/B222.json:1`; refs #1206 exist on GitHub | verified | Unknown |
| B223 | done | ledger `docs/ledger/B223.json:1`; refs #1222 exist on GitHub | verified | Unknown |
| B224 | done | ledger `docs/ledger/B224.json:1`; refs #1221 exist on GitHub | verified | Unknown |
| B225 | done | ledger `docs/ledger/B225.json:1`; refs #1261 exist on GitHub | verified | Unknown |
| B226 | done | ledger `docs/ledger/B226.json:1`; check `node tools/export_view_fixture.mjs --check` exits 1: fixture stale; file `tools/export_view_fixture.mjs:1` exists | stale | Unknown |
| B227 | done | ledger `docs/ledger/B227.json:1`; file `docs/PORT_READY_POOL.md` exists (line not checked); refs #1174, #1175, #998 exist on GitHub | verified | Ported |
| B228 | done | ledger `docs/ledger/B228.json:1`; check `node tools/export_view_fixture.mjs --check` exits 1: fixture stale; file `tools/export_view_fixture.mjs:1` exists | stale | Unknown |
| B229 | done | ledger `docs/ledger/B229.json:1`; refs #1205 exist on GitHub | verified | Unknown |
| B230 | done | ledger `docs/ledger/B230.json:1`; refs #1263, #1200 exist on GitHub | verified | Unknown |
| B231 | done | ledger `docs/ledger/B231.json:1`; refs #1253 exist on GitHub | verified | Unknown |
| B232 | done | ledger `docs/ledger/B232.json:1`; refs #1260 exist on GitHub | verified | Unknown |
| B233 | done | ledger `docs/ledger/B233.json:1`; refs #1218 exist on GitHub | verified | Unknown |
| B234 | done | ledger `docs/ledger/B234.json:1`; refs #1217 exist on GitHub | verified | Unknown |
| B241 | done | ledger `docs/ledger/B241.json:1`; refs #1236 exist on GitHub | verified | Unknown |
| B242 | done | ledger `docs/ledger/B242.json:1`; refs #1238 exist on GitHub | verified | Unknown |
| B243 | done | ledger `docs/ledger/B243.json:1`; refs #1241 exist on GitHub | verified | Unknown |
| B244 | done | ledger `docs/ledger/B244.json:1`; refs #1239 exist on GitHub | verified | Unknown |
| B245 | done | ledger `docs/ledger/B245.json:1`; refs #1229 exist on GitHub | verified | Unknown |
| B246 | done | ledger `docs/ledger/B246.json:1`; refs #1240 exist on GitHub | verified | Unknown |
| B247 | done | ledger `docs/ledger/B247.json:1`; file `tools/parity.py` exists (line not checked); refs #1232 exist on GitHub | verified | Ported |
| B248 | done | ledger `docs/ledger/B248.json:1`; refs #1245 exist on GitHub | verified | Unknown |
| B249 | done | ledger `docs/ledger/B249.json:1`; refs #1244 exist on GitHub | verified | Unknown |
| B251 | done | ledger `docs/ledger/B251.json:1`; refs #1262, #1250 exist on GitHub | verified | Unknown |
| B252 | done | ledger `docs/ledger/B252.json:1`; refs #1252 exist on GitHub | verified | Unknown |
| B253 | done | ledger `docs/ledger/B253.json:1`; refs #1259 exist on GitHub | verified | Unknown |
| B254 | done | ledger `docs/ledger/B254.json:1`; refs #1255 exist on GitHub | verified | Unknown |
| B255 | done | src probe `events.js::endWar=function` matches `src/events.js:79` | verified | Unknown |
| B256 | done | ledger `docs/ledger/B256.json:1`; file `sim/LongCentury.Sim/Commands.cs` exists (line not checked); refs #1280 exist on GitHub | verified | Ported |
| B257 | done | src probe `modern.js::westernis` matches `src/modern.js:53` | verified | Ported |
| B258 | done | ledger `docs/ledger/B258.json:1`; file `godot/app/CampaignHost.cs` exists (line not checked); refs #1298, #1280 exist on GitHub | verified | Ported |
| B261 | done | ledger `docs/ledger/B261.json:1`; refs #1292, #1336, #1322 exist on GitHub | verified | Unknown |
| B262 | partial | ledger `docs/ledger/B262.json:1`; refs #1294, #1296, #1321, #1329 exist on GitHub | verified | Partly |
| B263 | done | ledger `docs/ledger/B263.json:1`; refs #1289, #1290, #1295 exist on GitHub | verified | Unknown |
| B264 | done | src probe `history.js::wichale\(country\)` matches `src/history.js:6` | verified | Unknown |
| B265 | done | src probe `history.js::wichale\(country\)` matches `src/history.js:6` | verified | Unknown |
| B266 | done | ledger `docs/ledger/B266.json:1`; refs #1307, #1305, #1306 exist on GitHub | verified | Unknown |
| B267 | done | ledger `docs/ledger/B267.json:1`; refs #1319 exist on GitHub | verified | Unknown |
| B270 | done | ledger `docs/ledger/B270.json:1`; refs #1338, #1329 exist on GitHub | verified | Unknown |
| B271 | done | ledger `docs/ledger/B271.json:1`; refs #1339, #1330 exist on GitHub | verified | Unknown |
| B272 | done | ledger `docs/ledger/B272.json:1`; file `docs/audit/PORT_GAP_SWEEP.md` exists (line not checked); refs #1329, #1330, #1332 exist on GitHub | verified | Ported |
| B273 | partial | src probe `ai.js::function evaluateNationActions` matches `src/ai.js:21` | verified | Ported |
| B274 | done | ledger `docs/ledger/B274.json:1`; refs #1351, #1344, #1350, #1322 exist on GitHub | verified | Unknown |
| B278 | done | ledger `docs/ledger/B278.json:1`; file `docs/audit/PROGRAMMES_PROOF.md` exists (line not checked) | verified | Ported |
| B282 | done | ledger `docs/ledger/B282.json:1`; refs #1353, #1355 exist on GitHub | verified | Unknown |
| B283 | done | ledger `docs/ledger/B283.json:1`; refs #1358 exist on GitHub | verified | Unknown |
| B284 | done | ledger `docs/ledger/B284.json:1`; refs #1359 exist on GitHub | verified | Unknown |
| B285 | done | ledger `docs/ledger/B285.json:1`; file `docs/audit/POST_PORT_REEVAL_2026-12-13.md` exists (line not checked); refs #1361 exist on GitHub | verified | Ported |
| B289 | partial | ledger `docs/ledger/B289.json:1`; refs #1274 exist on GitHub | verified | Partly |

## Proposed tickets (not filed)

- **Fix the 11 missing-evidence rows**: add a file, test or PR/issue reference (or a source probe) to B16, B136, B161, B162, B173, B186, B211, B212, B216, B217, B218 in `docs/ledger/*.json`.
- **Close or relabel the 4 superseded/duplicate rows**: B20, B105, B183, B197 are done/partial but the note says superseded, obsolete or duplicate; a ledger change should set status closed/dropped with the owner citation.
- **Regenerate or fix the stale view fixture (B208, B209, B215, B226, B228)**: `node tools/export_view_fixture.mjs --check` exits 1 on main with "campaign_view_seed7.json is stale" (seen 21 Dec 2026); refresh the fixture from the frozen JS engine or fix the drift, then rerun that command.
- **Prove C# port status for the 123 Unknown rows**: this audit checked the ledger probe/evidence only, not whether the C# or Godot port still implements each feature; a follow-up pass should map the verified JS-probe rows to C# counterparts (not checked here).

## Not checked

- C# and Godot behaviour for each row: not checked (this audit checks the ledger probe/evidence only).
- Line numbers for file-only evidence rows: not checked (the file path exists on main; the note does not give a line).
- Command results for the 13 evidence rows that cite a command: the launcher file exists; the commands were not all re-run (line not checked); `python3 tools/ledger.py --check` was run and passed (`ledger ok`).

