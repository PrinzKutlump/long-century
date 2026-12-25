# Hardening plan: finish the port, then clean up, before any new development

Status: draft for owner approval, 13 Dec 2026. Ledger B260, ticket #1286, owner request #1281 (ledger B259, plan in `plans/post-port-plan-v2.md`).
Owner words (13 Dec 2026): "A deep audit and review and fixes before working onward" and "Make a comprehensive plan for each step of hardening to avoid loopholes, issues. Compatibility and other such things that can keep us stuck with previous browser based game while ensuring the soul of original game is intact".

This replaces the order of `plans/post-port-plan-v2.md`. New order: **finish port, then H1 to H5, then Phase 0 (fun and scope) and onward.** H1 to H5 are plan phases 1, 2, 3, 4 and 7. Optimisation (plan phase 5) and pipelines (phase 6) stay after Phase 0.

Rules for every step: evidence only (file and line, command, or number; otherwise write "not checked"); one ticket per step, `Ledger:` line, branch `t/<id>-<slug>`; fixes never touch a file a live port ticket owns (section 7); anything that changes how the game plays or the seed-7 hash needs the owner's yes first, with pros, cons and a recommendation in plain words.

## 1. Where we start (read from the repo on 13 Dec 2026)

- The C# simulation (`sim/LongCentury.Sim`, 83 files) starts from a month-0 state dumped by the JS game: `State.FromCore` (`sim/LongCentury.Sim/State.cs:60`), `docs/PARITY.md` lines 55 ff. JS `newGame` (`src/state.js:121-141`: provinces, pops, forces, leaders, relations, warm-up economy months) has no C# port that I could find by name; `Economy.SeedCash` (`Economy.cs:125`) has no caller. No open ticket for it was found (search not exhaustive).
- Parity pins: `tools/state_core_hash.txt` (`b6c8020c`), `tools/state_hash.txt` (`36ae90e0`); the only seed and nation pinned is seed 7, player SWI (`docs/GODOT_PARITY.md`).
- Port items still live: #1278 (B257), #1280 (B258, the production campaign host; `godot/` holds no `.cs` file today), #1274, #1267, #1250; GD5 #738, GD29 #762, GD30 #763 are open. These are in progress, not gaps.
- Player diplomacy orders (declare war, guarantee, ally, improve, influence, peace deals) have no command kind in C# (`Commands.cs` kind list; `godot/ui/diplomacy_sheet.gd:84-86` says so). Decide in H1 whether this is a gap or a decision.
- Full gap list with file and line: `docs/audit/PORT_AUDIT_INVENTORY.md`.

## 2. Order, gates and the definition of hardened

| Phase | Name | Starts when | Gate |
|---|---|---|---|
| H0 | Freeze and intake | the last port ticket merges and seed-7 1200-month parity matches the pin | H0 exit below |
| H1 | Completeness audit | H0 done | Gate A: every JS system has a status and every gap a ticket |
| H2 | Engine verification | H1 gate (soul golden files from H2.1 are needed by H4) | Gate B: checks recorded green; owner signs the phone test |
| H3 | Code audit and fixes | H1 gate; may overlap H2 on disjoint files | Gate C: audit report, all p1 fixed |
| H4 | Independence from JS | H2 golden files exist, H3 p1 fixed | Gate D: builds, tests and runs with no JS |
| H5 | Technical debt | tooling items any time; the rest after H4 | Gate E: debt register empty of p1 and p2 |

**Definition of hardened (all must hold, each with a command or link in the closing report):**
1. Every row of the inventory is Ported, or Dropped on purpose with an owner decision cited, and no row is Missing or Partly ported.
2. Parity: all pinned seed and nation pairs reach month 1200 with matching hashes; determinism and save/load round-trip checks green.
3. `grep` finds no reference to `src/*.js` at run time, in CI or in tools that remain (section 5).
4. Soul golden scenarios (section 6) pass on the C# engine without the JS answer key.
5. No file over 600 lines or line over 300 characters in `sim/` and `godot/` (`CLAUDE.md` rule); no duplicated helper left (inventory section on duplicates); no C# method with neither a production caller nor a test.
6. Debt register has no open p1 or p2 item; no red required check on `main`.
7. Owner has signed the phone test (kept for the end by the owner's 6 Dec and 11 Dec decisions).

## 3. H0: Freeze and intake

**Goal.** Start hardening from a known, pinned state.
**Method.**
1. Confirm the port is done: `python3 tools/ledger.py --open` shows no port row; `python3 tools/coord.py audit` is clean; issues #738, #762, #763, #1278, #1280 closed or owner-deferred.
2. Run the pinned parity: `npx vite build && node tools/state_dump.mjs 7 1200 --hashes-only --out /tmp/seed7`, then `python3 tools/parity.py` for the C# side (commands in `docs/PARITY.md`). Record both hashes in `docs/GODOT_PARITY.md`.
3. Tag the commit `hardening-base` and keep the JS tree and answer-key tools untouched until H4.
**Who.** Worker runs; owner merges.
**Entry.** Port complete. **Exit.** Both hashes equal the pins, tag exists.
**Closes.** Starting from an unpinned or half-merged port.
**Could go wrong.** The month-1200 run differs (#1250 and #1249 speed items, B255 EndWar). Then fix before H1 and say so.

## 4. The five phases, step by step

### H1: Completeness audit
**H1.1 Inventory (read-only, started now).** Goal: every JS system, rule, screen, setting, event and data file marked Ported, Partly ported, Missing or Dropped on purpose. Method: `docs/audit/PORT_AUDIT_INVENTORY.md`; for each JS function in `src/*.js` search C# by name and by `Steps.Ported[...]` keys, then confirm by reading both sides; for screens compare `src/ui*.js` with `godot/ui/*.gd`; for data compare `data/export/*.json` (96 files) with what `sim/` loads. Who: worker (OpenCode or Claude). Exit: no row without a status or a citation. Closes: silent drops. Risk: name matching misses renamed code, so each "no match" is a candidate until read.
**H1.2 Cross-check ledger and paused tickets.** Method: every row in `docs/ledger/*.json` with status done or partial has a probe; every `paused:js` item in `docs/GODOT_TICKET_MAP.md` §3 ends done in Godot, owner-closed or with an open successor (GD101 to GD112). `python3 tools/ledger.py --check`. Who: worker; owner decides drops. Closes: promises lost between JS and Godot.
**H1.3 Owner promises.** Check each against the build and write evidence: flags, the 100 million cheat in test builds only (B256, `godot/tests/cheat_test.gd`), offline play (no network call in `godot/` or `sim/`: `grep -rn "http" godot sim`), same rules for every nation, hero nations, 415 provinces (not started: 184 today, shapes approved only after the port). Who: worker; owner confirms any "not wanted any more".
**H1.4 Dead and duplicate code.** Method: the scripts in the inventory (no production caller, no test, duplicated helpers). Output: tickets only, filed after the port lands.
**Gate A.** Inventory published; each gap has a ticket or an owner "drop"; owner gets a one-page summary.

### H2: Engine verification
**H2.1 Golden scenarios first (soul, section 6).** Done before H4 because they need the JS engine.
**H2.2 Multi-seed, multi-nation parity.** Add pins for seeds 1, 7, 42 and 12345 and for at least GBR, FRA, RUS, SWI, TUR (`tools/state_dump.mjs --player TAG`). Run the full 1200 months in `parity-nightly.yml` (Node 22, .NET 10). Closes: the risk that only seed 7 SWI is correct. Could go wrong: a mismatch deep in the run; use `tools/parity.py --step` to find the first differing month, fix in a port-style PR.
**H2.3 Determinism.** Same seed twice gives identical hashes; also on the arm runner (`arm-parity.yml`) and on .NET 9 and 10 (the JS maths copy `JsMath.cs` is the reason this can differ).
**H2.4 Save and load.** At months 1, 12, 120, 600, 1200 save, load, continue 24 months; hash must equal the uninterrupted run (`Save.cs` format, `SaveSchema`, `SaveRuleset`). Also corrupt, truncated and wrong-ruleset files must refuse cleanly (`Save.cs:151-153`).
**H2.5 Edge cases.** One scripted scenario each for: war end by every goal kind, civil war, unification (B255 EndWar), bankruptcy, empty and transferred provinces, player nation eliminated. Each is a C# test that does not need the JS key.
**H2.6 Phone numbers on the A56** (owner decision: at the end): fps, worst frame, month advance (budget 130 ms), memory, heat, APK size, cold start. Owner presses the buttons; worker records.
**Gate B.** All recorded; owner signs.

### H3: Code audit and fixes
**H3.1 Bring in the 11 Dec port audit's 7 drafted tickets** (artifact `CRf4uKxh5Q1jMgFLYZ96pN`; I did not re-read it: not checked) and de-duplicate against the inventory.
**H3.2 Module review** in lane order (economy, society and politics, military and theatre, diplomacy, events and history, AI, save, UI). Checklist per module: unsafe float or order-dependent iteration (JS key order is preserved on purpose, see `State.cs` notes, so list but do not "fix" without a golden test), random use outside `Rng.cs`, nation tags in logic (`grep -rnE '"[A-Z]{3}"' sim` then judge; rule 1), missing error handling, naming, files over 600 lines (`Events.cs` 927, `Buildings.cs` 925, `Regional.cs` 606 at 13 Dec).
**H3.3 Mechanic tests that need no answer key.** Each mechanic gets invariant tests (money conserved, population non-negative, no NaN, wars end).
**Rule for every fix.** A fix PR states the seed-7 hash before and after. Unchanged hash: merge on green. Changed hash: owner decides, because it changes how the game plays.
**Gate C.** Audit report published; all p1 findings fixed.

### H4: Independence from JS
Goal: nothing at run time, in CI or in tools needs the JS game, and nothing about the game depends on how a browser behaves. Sequence: golden files (H2.1) and final pins first, then replace, then retire. Table of ties in section 5.
**H4.1 Port `newGame`** (`src/state.js:121-141` and the helpers `genPops`, `startForces`, `spreadForces`, `startLeaders`, `mkPop`, `ensureExt`, listed in the inventory) into `sim/`, proven by month-0 state equal to `state_dump.mjs --start`. Then the warm-up economy months must give the same month-1 hash.
**H4.2 Own the data.** Move `data/export/*.json` to be the source (edited by hand or by Python), not an export of `src/`; add a schema test per file. Keep a copy of the last export as a frozen check (`data/export/…` equals JS export at tag `hardening-base`).
**H4.3 Final snapshot.** Store reference hashes (all seeds and nations) as files and the golden scenario outputs, then tag `js-final`.
**H4.4 Retire the JS engine** only after the owner says yes (gate G6 in `GODOT_PLAN.md`). Order: remove from CI, then `tools/*.mjs` that import the engine, then `src/`, `ui*.js`, `century.js`, Vite, Capacitor, `android/`.
**Gate D.** Fresh clone, no Node installed: `dotnet test` and the Godot export both pass.

### H5: Technical debt
Known items (verify each when you start it): ledger id clashes between parallel planner PRs (B-id taken from `main` only; proposal: `tools/ledger.py --add` fails if the id exists on any open PR branch); `coord_checks.py:29` docstring says the leading-dot bug is fixed, `tools/coord.py` not re-read: not checked; bot token lacks Workflows permission (#1232); 48 remote branches at 13 Dec, 36 under `t/`, 9 `claude/project-thread-*`; red or never-finishing checks on `main` (`apk` had no conclusion); 26 workflow files; candidates that may serve only the JS game (not checked) `browser.yml`, `cross-browser.yml`, `offline.yml`, `readability.yml`, `ui-gallery.yml`, `weak-machine.yml`, `stress.yml`); docs for the JS game. Method: debt register `docs/DEBT.md` with cost, priority and owner; one ticket per item; delete only after listing what is deleted and why in the PR (owner approval for workflows and branches).
**Gate E.** Register has no open p1 or p2.

## 5. Browser-game ties: keep, replace or retire

How to prove nothing broke, for all rows: seed-7 and multi-seed hashes before and after (unchanged unless the owner approved a change), `dotnet test`, Godot tests under `godot/tests`, and the golden scenarios.

| Tie (evidence) | Decision | When | Proof |
|---|---|---|---|
| V8 maths copy `JsMath.cs` (V8 12.4 `Math.pow`), `Js.cs` value rules, `Canon.cs` number text | **Keep until owner agrees.** Replacing changes last digits and so the hash | Decision in H4.3; replace only with an owner-approved rebase of every pin | New pins stored; golden scenarios still pass in tolerance written down in advance |
| Month-0 state from JS (`State.FromCore`, `tools/state_dump.mjs`) | **Replace** with C# `newGame` | H4.1 | Month-0 and month-1 state equal the JS dump |
| `data/export/*.json` (96 files) shaped by `tools/export_data.mjs` | **Keep format, change owner**: files become source | H4.2 | Equality with the frozen export; schema tests |
| JS key order kept in the state (`State.cs`) so hashes match | **Keep** until the final snapshot; then decide to sort keys (changes the hash) | H4.3 | Owner approves a one-time rebase |
| JS save format and `src/platform/storage.js` (localStorage, IndexedDB) | **Retire**; no old-save import (owner, B123). Godot format `Save.cs` stays | H4.4 | No `storage.js` import left; H2.4 passes |
| Capacitor, `android/`, `capacitor.config.json`, Vite (`vite.config.js`, `build.mjs`) | **Retire** with the JS game | H4.4 | Godot APK still builds in `godot.yml` |
| PixiJS map and coordinates (`src/ui/pixi*.js`, `src/ui/mapGeometry.json`, `tools/map_geometry.mjs`) | **Retire**; Godot uses the ID raster (`MAPID1`, `id = R + G*256`) | After the 415-province shapes are approved | Picker test `godot/map/check.gd` passes; no Godot file reads `mapGeometry.json` (not checked) |
| Node in CI (`godot.yml` lines 24 and 43, `parity-nightly.yml`, 16 other workflows use node or npm) | **Replace** the sim parts; JS-game workflows retire | H4.3 and H4.4 | Workflow list diff reviewed by owner |
| 13 `.mjs` or `.cjs` tools in `tools/` | **Sort**: engine importers retire (`state_dump`, `export_data`, `export_view_fixture`, `test_*`); asset and icon tools may stay; rewrite in Python or C# only if still used | H4.4 | Each tool listed in the PR with keep or delete |
| Test fixtures built by JS (`godot/tests/fixtures/campaign_view_seed7.json`, `sim/LongCentury.Tests/generate-fixture.mjs`) | **Freeze** as files, stop regenerating | H4.3 | Fixtures committed; tests no longer call Node |
| Docs and plans that point at JS (`docs/AGENT_OPS.md` JS file map, `docs/DESIGN.md`, `docs/MASTER_PLAN.md`, `docs/STATUS.md`, `docs/GODOT_PARITY.md` answer-key wording, `CLAUDE.md` JS-freeze text) | **Rewrite or archive** | H4.4 and H5 | `grep -rn "src/.*\.js" docs *.md` returns only archive and history files |
| JS test suite (52 `test_*.js`, `run_tests.js`) | **Port the intent** to C# before deletion (inventory lists which C# tests cover which) | H4.3 | Coverage table in the inventory has no empty row |

## 6. Soul spec: what makes it The Long Century

The soul spec is a short owner-approved file, `docs/SOUL_SPEC.md`, written in H2.1. Each line names a rule, where it lives, and the golden scenario that locks it. **Changing any line needs the owner's approval, a plain-words explanation and a new golden file.** Starting list from `CLAUDE.md`, `docs/GODOT_PLAN.md` and the project instructions (the owner edits it):

1. **Same rules for every nation.** Nation differences come from data; no nation tag in logic (`CLAUDE.md` rule 1). Lock: a lint test that fails on a tag literal in `sim/` logic files, plus a scenario that swaps two nations' data and sees the swapped outcome.
2. **Game theory on every major decision.** The AI weighs options by expected value (`src/ai.js`, `evaluateNationActions`; `src/data/nation_brain.json`; C# `Ai.cs`, `ModernAi.cs`, `DiplomacyGuaranteeAi.cs`, `TheatreEvaluation.cs`). Lock: scenarios where the best choice is known (alliance joins, guarantee, war declaration) and a test that the AI picks it.
3. **The economy loop.** Month order of production, trade, tax, pay and prices (`econMonth`, `EconCore.cs`, `Economy.cs`). Lock: a 24-month ledger of treasury, prices and output for three nations.
4. **Theatre warfare.** Armies and fleets under theatre orders, supply, sieges, peace goals (`src/theatre.js`, `Theatre*.cs`, `Military*.cs`, `Diplomacy*.cs`). Lock: three scripted wars (land, blockade, coalition) with expected province and war-score results.
5. **Hero nations and historical events.** The set of hero nations (list: not checked, owner to confirm), and the historical cards and dispatches (`History*.cs`, `Events.HistoricalCards.cs`, `Regional.cs`; 1914 July Crisis month 942). Lock: the month and nation each card fires, in the seed-7 run, as a table.
6. **Modernisation and reforms** (`Politics.cs`, `ModernWest.cs`, Tanzimat programme). Lock: reform order outcomes at the months checked in `docs/GODOT_PARITY.md`.
7. **Feel.** Landscape only, one month per turn, the map as main view (`docs/LANDSCAPE.md`: at least 55 percent map, at most 15 percent chrome), works fully offline, flags, the 100 million cheat in test builds. Lock: `godot/tests/layout_test.gd`, `cheat_test.gd`, and an offline grep check.

**How the golden scenarios are made.** While the JS engine still runs, a worker writes scenario scripts (`tools/golden/`), runs them on JS, stores the outputs under `sim/LongCentury.Tests/golden/`, and the C# engine must reproduce them. After the JS engine retires they are the only answer key. **Loopholes:** a golden file regenerated from C# proves nothing; each file records the JS commit and tool that made it, and a PR that edits a golden file needs the owner's label `soul-change`.

## 7. Fixes without colliding with live port work

- Hardening fixes start only after H0. Until then only read-only work (inventory, this plan) and ledger rows.
- Each fix ticket lists `Files:`; `tools/coord.py` already checks overlap between open tickets. Two tickets never edit the same file at once; a file-split ticket (for example `Events.cs` at 927 lines) is its own ticket with nothing else in flight on that file.
- A change that is not a pure refactor must keep the seed-7 hash. Pure refactors are checked by the pinned and multi-seed hashes.
- One lane at a time per module: economy, society and politics, military and theatre, diplomacy, events and history, AI, save, UI.
- Workers per `docs/COORDINATION.md`: claim, one branch, never push to `main`; Claude reviews; green reviewed PRs merge under the standing rule; phone tests stay at the end.

## 8. Loopholes this plan is built to close

- A mismatch only on a seed or nation nobody pinned (H2.2).
- A rule dropped silently because no JS function name appears in C# (H1.1, with the read-to-confirm step).
- A "cleanup" that changes balance (section 7 hash rule, soul spec approval).
- A golden file that was written from the engine it tests (section 6 loophole line).
- Deleting the JS answer key before the golden files and final pins exist (H4 order).
- A save or data format that quietly stays JS-shaped (section 5).
- Old docs sending later workers back to the JS code (section 5 last rows).

## 9. Work and cost estimate

Not measured. Ticket counts are set when H1 ends, from the inventory; each phase gets a ticket budget then, and going over it needs the owner's yes.
