# JS dependency audit (JR2, #1635)

Read-only audit, 21 Dec 2026. No code changed. Scope: what still runs Node, reads `dist/`, `src/`, `data/export` or a JS-made fixture at test or CI time.

Verdict key: **needs JS now** = fails without Node or the JS build. **fixture only** = reads a committed file that was made by JS once. **fixable** = a small change removes the JS link.

## 1. C# tests (sim/LongCentury.Tests)

No C# test starts `node` or a process. Every test reads committed files. The JS link is in the comments only (the answer key), so these are all **fixture only**.

| File | JS link | Verdict | Replacement plan |
|---|---|---|---|
| ParityTests.cs:23 | reads canon-numbers.txt | fixture only | none needed |
| ParityTests.cs:43, 84 | comments "answer from node" | fixture only | keep as comment or re-state the value |
| StepTests.cs:10, 47 | data/export tables; node answers in comment | fixture only | data/export is generated, see JR8 |
| ReleaseOptionsTests.cs:11 | JS engine output in comment, expected list in code | fixture only | none needed |
| MoneyTests.cs:7 | JS source citation | fixture only | none needed |
| EventsEngineTests.cs:9, EventsHelperTests.cs:9 | cites src/events.js | fixture only | none needed |
| WichaleAdviceTests.cs:8 | cites src/history.js | fixture only | none needed |
| ModernAiTests.cs:13 | modern-ai-fixture.json | fixture only | fixture committed |
| NationActionsTests.cs:16 | written by tools/nation_actions_fixture.js | fixture only | tool is JS, see section 3 |
| AiCampaignTests.cs:9 | cites src/ai.js, src/campaign.js | fixture only | comment only |

## 2. Fixture generators (24 generate-*.mjs under sim/LongCentury.Tests)

Each generator needs Node to run. The output is committed unless marked "no".

| Generator | Output | Committed |
|---|---|---|
| generate-blockade-fixture.mjs | blockade-fixture.json | yes |
| generate-canon-fixture.mjs | canon-numbers.txt | yes |
| generate-claims-crises-fixtures.mjs | diplomacy-claims-fixture.json (and siblings) | yes (claims) |
| generate-coastal-supply-fixture.mjs | coastal-supply-fixture.json | yes |
| generate-diplomacy-foundation-fixture.mjs | diplomacy-foundation-fixture.json | yes |
| generate-diplomacy-month-fixture.mjs | diplomacy-month-fixture.json | yes |
| generate-diplomacy-orders-alliance-fixture.mjs | diplomacy-orders-alliance-fixture.json | yes |
| generate-diplomacy-treaties-fixture.mjs | diplomacy-treaties-fixture.json | yes |
| generate-fixture.mjs | seed7.txt | yes |
| generate-land-battle-fixture.mjs | land-battle-*.json | yes |
| generate-land-operations-fixture.mjs | land-operations-fixture.json | yes |
| generate-military-month-fixture.mjs | military-month-initial.json | yes |
| generate-modern-ai-fixture.mjs | modern-ai-fixture.json | yes |
| generate-naval-station-fixture.mjs | naval-station-fixture.json | yes |
| generate-peace-offer-command-fixture.mjs | peace-offer-command-fixture.json | yes |
| generate-pow-fixture.mjs | none found in the script | unclear, check |
| generate-sea-combat-fixture.mjs | sea-combat-fixture.json | yes |
| generate-siege-fixture.mjs | siege-fixture.json | yes |
| generate-theatre-orders-fixture.mjs | theatre-orders-fixture.json | yes |
| generate-theatre-state-fixture.mjs | theatre-state-fixture.json | yes |
| generate-theatre-transfer-fixture.mjs | theatre-transfer-fixture.json | yes |
| generate-transport-fixture.mjs | transport-*.json | yes |
| generate-war-bookkeeping-fixture.mjs | peace-month-fixture.json | yes |
| generate-war-declaration-fixture.mjs | war-declaration-fixture.json | yes |

Count: 23 of 24 generators have a committed output. One (generate-pow-fixture.mjs) writes no file that the script names, so it is unclear. Verdict for all: **fixable**. The fixtures can stay committed and the generators can be removed once JR9 is approved (owner).

## 3. Other JS-linked files

| File | JS link | Verdict |
|---|---|---|
| tools/nation_actions_fixture.js | JS fixture for NationActionsTests | fixture only, needs JS to regenerate |
| tools/export_view_fixture.mjs, tools/export_data.mjs, tools/export_flags.mjs, tools/state_dump.mjs | Node tools, read src/ and dist/ | needs JS now (regenerate data/export) |
| tools/map_geometry.mjs, tools/android_save_test.mjs, tools/gen_pwa_icons.mjs | Node tools | needs JS now or fixable (check each) |
| tools/*.js (a0_*, a2_*, a3_*, a4_*, a6_*, cal_harness, research_pace, pause_probe, build_source) | probes against dist/ | needs JS now, candidates for deletion (JR9) |
| tools/test_ais1_research.mjs, test_ais2_templates.mjs, test_gw2_projects.mjs | Node tests | needs JS now |

## 4. CI workflows that run Node

| Workflow | Step | Verdict |
|---|---|---|
| godot.yml:24 | `node sim/LongCentury.Tests/generate-fixture.mjs`, then diff seed7.txt | needs JS now |
| godot.yml:43-44 | `node build.mjs` and a state_dump run for campaign-1936 | needs JS now |
| quick.yml:45-63 | node --check and node tests | needs JS now |
| full.yml:39-83 | `node` test runner, seed 7 run, stress run | needs JS now |
| night.yml:145-148 | stress and calibration with node | needs JS now |
| android.yml:104 | `node tools/android_save_test.mjs` | needs JS now |
| browser.yml, offline.yml, arm-parity.yml, readability.yml, parity-nightly.yml, cross-browser.yml, release.yml, seeds.yml, stress.yml, weak-machine.yml | npm ci, vite build, node | needs JS now (the JS build) |

## 5. Godot tests

| File | JS link | Verdict |
|---|---|---|
| godot/tests/dispatch_event_test.gd:106 | reads res://../data/export/*.json | fixture only (data/export is generated by JS) |
| godot/tests/audio_test.gd:44 | comment cites src/ui_music.js | fixture only |

## Summary

- C# tests: none start node. Run time needs no JS. Fixtures are committed.
- JS is needed to regenerate fixtures, data/export and the seed-7 checks, and by most CI workflows.
- Fixable first steps: keep fixtures committed and add a "fixture is current" check in CI; move the seed-7 check to committed pins (JR1, #1634).
- Owner decision needed: JR9 (delete JS tools and probes) and the CI workflows above.

Plan: docs/PLAN_JS_RETIREMENT.md. Ledger: B448.
