# The Long Century on Godot: migration plan

Status: draft 5 Dec 2026 (Claude, ticket GD0 #731, ledger B122 and B123, owner request #730). Owner's words: "lets go for godot" and "stop current development on previous game and abolish save compatibility. port everything to godot and rework every pplan forgodot".

This file is now the **top plan**. Where `docs/MASTER_PLAN.md`, `docs/PLAN_1_0.md`, `docs/PLAN_1_1.md`, `docs/ROADMAP.md`, `docs/FRONTEND_PLAN.md` or `docs/EXECUTION_STRATEGY.md` talk about the JavaScript engine, PixiJS, Vite, Capacitor, IndexedDB or the web build, this file wins. Their **game design** (rules, mechanics, history, balance targets, art direction, the owner's asks) still applies and is carried into Godot.

## 1. What the owner decided, in plain words

- The game moves to the Godot engine. This replaces B20 (keep the JavaScript engine; Godot only if the map failed the Galaxy A56 test).
- Development of the JavaScript game stops now. No new features on it. Open JS tickets and pull requests are labelled `paused:js`; none is closed without the owner's yes.
- Old saves will not load in the Godot game. No save migration work (SAVEMIG1 #353, SV2 #8, XT10 #426 are paused).
- Everything on `main` is ported: same nations, map, economy, society, politics, war, diplomacy, events, history, buildings and works, the £100 million cheat (test builds only), flags, sounds.
- Every plan is reworked for Godot (this file now; the detailed rewrite of the older plan files is ticket GD31).

What does **not** change: Android first, landscape only, offline first (online features and ads welcome), the same rules for every nation, game theory on every major decision, the art rules (own, AI-made with the prompt recorded, or CC0/public domain), GitHub as the only shared memory, and the ticket and claim flow.

### 1a. Old limits decided (owner, 6 Dec 2026, ledger B136)

Review of the old build's limits: [old-build-limits.md](/mnt/project-files/godot-limits/old-build-limits.md) (project files). Owner's choices:

- **Android only for 1.0.** The browser version is dropped from the plan. Godot's C# does not export to web. Browser-only limits (single-file build, Vite list, web app and service worker, Capacitor copies, browser storage, WebGL handling, browser test probes) are removed at G6 with the JS game.
- **About 400 provinces for 1.0.** The old 400 came from browser speed. A later province count is a play decision, revisited after the Gate 1 phone test.
- **Speed budgets stay:** 130 ms per month at 1936 and 4 ms per day. Re-measured in C# at Gate 2 on the A56 before any change.

Still applies unchanged: same rules for every nation, offline first, landscape only with the 915x412 and 640x360 test sizes, 125% text, 44 px targets, map frame rate and memory caps, save time limits, Android 16 KB pages and target API.

## 2. The JavaScript game becomes the reference

The JS code stays in the repo, unchanged, until Godot reaches parity (gate G6). It is not deleted.

- It is the **answer key** for the port: for the same seed and the same orders, the Godot simulation must produce the same world.
- Its CI keeps running (quick tier only), so the reference stays trustworthy. Its state-hash pins (`tools/state_hash.txt`, `tools/state_core_hash.txt`) are frozen.
- Only three kinds of JS change are allowed: tools that **read** the JS game to feed the port (data export, state dumps), crash fixes needed to produce those dumps, and nothing else.
- After G6 the JS folder moves to `legacy/` in one PR the owner approves, and its CI stops.

## 3. Choices made in this plan, with pros and cons

### 3.1 Language for the simulation port: C# (owner chose it, 5 Dec 2026)

| | C# (recommended) | GDScript | Keep JS inside Godot (GodotJS) |
|---|---|---|---|
| Speed on the phone | fast, close to the JS game today | several times slower for heavy loops; the 4 ms per day budget is at risk | depends on the JS runtime; QuickJS has no JIT |
| Testing in CI | runs as a plain .NET library with `dotnet test`, no Godot needed | needs Godot running headless | needs Godot running |
| Same maths as JS | same 64-bit numbers; `uint` copies the JS random generator exactly | same 64-bit numbers | identical, it is the same code |
| AI agents | very well known to Codex, Claude and Gemini | known, fewer examples for big systems | binding is young ("still under testing") |
| App size | bigger (the .NET runtime adds tens of MB) | smallest | bigger |
| Risks | Godot's C# on Android is newer than GDScript; no web export for C# projects | performance | Android support not proven; the owner asked to port everything |

Screens, map and scenes use GDScript (Godot's own language, easiest for scene work). The simulation is a C# library with a narrow bridge: orders go in through one `ExecCommand` (as `execCommand` today) and the screens read one `CampaignView` snapshot. GD2 checks C# on the A56 in week one; if it fails there, the fallback is GDScript for everything and a slower phase G3.

### 3.2 Map: Godot 2D with a province-ID shader first, 3D tilt as a step

Same rules as MAPID1: province id = R + G*256 in a 16-bit picture, read with `texelFetch`, owner colour by integer, a tap picker decoded once. Godot draws this in one shader. Relief, borders and labels follow; the slight tilt (option B, B108) comes from a camera over a flat plane, and 3D tabletop pieces for armies (B107) import from Blender as glTF, which Godot reads directly.

### 3.3 Repository layout

```
godot/                 Godot project (project.godot, scenes, GDScript)
godot/map/             map scenes and shaders
godot/ui/              screens, theme, translations
sim/LongCentury.Sim/   C# simulation library (no Godot dependency)
sim/LongCentury.Tests/ C# tests (xUnit), run by `dotnet test`
data/                  shared game data (JSON), read by both engines
tools/                 export, dump and parity tools
src/, ui*.js, ...      the frozen JS reference
```

## 4. Checking that Godot plays the same game

1. **Same random numbers.** The JS game uses one xorshift32 generator (`rng()` in `src/state.js`). C# copies it with `uint` arithmetic, so every draw is identical.
2. **Same data.** `tools/export_data.mjs` (GD6) loads the JS engine and writes `WORLD`, `GOODS`, `BLD`, events and every other table to `data/export/*.json`. Both engines read these files, so nobody copies numbers by hand.
3. **State dump every month.** `tools/state_dump.mjs` (GD7) runs the JS game for a seed and writes the core save (the same object `stateCoreHash` hashes in `century.js`) after every month. The C# library writes the same structure with the same key order and the same number format as `JSON.stringify`.
4. **Lockstep diff.** `tools/parity.py` (GD8) runs both for N months and prints the first month and the first field that differ, for example `month 37, provinces[112].pop: 18234.5 vs 18234.25`. Every port ticket must pass it.
5. **Hash parity.** The goal is the same `stateCoreHash` at month 1200 for seed 7 (`b6c8020c...`). Where the maths library gives a different last digit (`Math.pow`, `Math.exp`), the port uses one shared helper and the ticket states it.
6. **Balance across seeds.** If exact parity is lost somewhere, the 8-seed outcome comparison (the `seeds` workflow) runs on both engines and every outcome must sit inside the existing bands. A Godot PR that changes balance on purpose says so, as today.
7. After G6 the Godot engine gets its own pins and the JS pins retire with the JS game.

## 5. What carries over

| Carries over as is | Converted once | Rebuilt |
|---|---|---|
| `data/` (provinces, history, world, derived), the province ID picture and GIS pipeline (GIS1), Natural Earth and Cliopatria geodata, art pictures (PNG, WebP), music and sound (OGG, WAV), icon SVGs, Blender sources (`art/blender`), Figma frames as design references, docs/ASSETS.md records and prompts, the ledger and all plans' design content | `world.js` and engine tables to JSON (GD6); flag designs in `flags.js` to SVG/PNG (GD24); the string table to Godot translation CSV (GD18); design colours and sizes to a Godot Theme (GD18) | the simulation (C#), every screen, the map renderer, saves, sound player, Android shell, tests and CI |

Not carried: PixiJS, Vite, Capacitor, the service worker and web build, IndexedDB saves, Playwright page probes (replaced by Godot scene tests).

## 6. Phases and gates

Milestones end on progress, not dates (owner, B75). The dates are estimates for planning.

| Phase | What | Tickets | Gate to pass | Estimate |
|---|---|---|---|---|
| G0 | Records and plan | GD0, GD31 | owner approves this plan | 5–12 Dec 2026 |
| G1 | Foundations and map prototype: Godot project, Android APK from CI, C# on the phone, province map with pan, zoom and tap | GD1, GD2, GD3, GD4, GD5 | **Gate 1, A56 map test:** at least 30 fps while panning (goal 60), tap hits first time, start under 5 s, memory inside the map budget. If it fails, fix the renderer before anything else | to about 10 Jan 2027 |
| G2 | Data and parity tools | GD6, GD7, GD8 | lockstep diff runs in CI on an empty C# world | to about 24 Jan |
| G3 | Simulation port, module by module in engine order | GD9–GD17 | **Gate 2:** seed-7 core hash at 1936 matches, or 8-seed bands hold; at most 130 ms per month at 1936 on CI (4 ms per day after DAY9) | Feb to mid Apr |
| G4 | Screens and map content (starts in February, reads the parts already ported) | GD18–GD24, GD28 | every page passes the landscape layout test at 915x412 and 640x360 | Feb to early May |
| G5 | Saves, sound, Android polish, offline | GD25–GD27 | save under 300 ms, load under 3 s; resume after switching apps | May |
| G6 | Parity and switch | GD29, GD30 | **Gate 3:** every done ledger row works in Godot; owner plays on the A56 and says go. Then the JS game moves to `legacy/` | June |
| G7 | Back to features and release | the paused backlog, re-issued as Godot tickets; closed test (RL7, 14 days, 12 testers), store listing | owner's release go | July to September |

**Launch estimate:** about **September 2027** (range August to October), replacing 12 April 2027. This matches the cost review on #729. **Progress gates only, no fixed launch date** (owner, 5 Dec 2026: "progress gates"). The estimate is for planning; a phase starts when the gate before it holds.

## 7. Work rules during the port

- Port first, improve later. A port ticket copies behaviour exactly, even odd behaviour; fixes come after parity as their own tickets.
- One module per ticket, branch `t/gd<n>-<slug>`, tests only for that module, lockstep diff in the PR.
- The PR template's hash lines read: JS reference hash (unchanged), Godot parity result (first differing month, or "matches to month N").
- Files stay under 600 lines; C# classes split by system as the JS files are.
- Godot version is pinned in `godot/VERSION` and in CI; upgrading is its own ticket.

## 8. Tickets

| Id | Phase | What | Priority |
|---|---|---|---|
| GD0 #731 | G0 | this plan, ledger rows, rule files | p1 |
| GD31 #733 | G0 | rewrite ROADMAP, MASTER_PLAN, PLAN_1_0, PLAN_1_1, FRONTEND_PLAN and the art/map plans in detail for Godot; map every paused ticket to a GD ticket or a post-parity ticket | p1 |
| GD1 #734 | G1 | Godot project in `godot/`, pinned version, CI builds a debug APK | p1 |
| GD2 #735 | G1 | C# library skeleton, `dotnet test` in the quick tier, C# running inside the APK on the A56 | p1 |
| GD3 #736 | G1 | map: province-ID shader, owner colours, pan, pinch zoom, tap picker | p1 |
| GD4 #737 | G1 | map: borders, labels, relief, gentle tilt option | p2 |
| GD5 #738 | G1 | Gate 1: phone test of the Godot map on the A56 (owner) | p1 |
| GD6 #739 | G2 | export JS data tables to `data/export/*.json` | p1 |
| GD7 #740 | G2 | monthly state dump from the JS reference, canonical JSON spec | p1 |
| GD8 #741 | G2 | C# state, random generator, helpers; `tools/parity.py` lockstep diff | p2 |
| GD9 #742 | G3 | port economy (production, markets, trade, prices, treasury, railways) | p2 |
| GD10 #743 | G3 | port society and research, emigration | p2 |
| GD11 #744 | G3 | port politics, revolts, nations that appear | p2 |
| GD12 #745 | G3 | port military and war theatres | p2 |
| GD13 #746 | G3 | port the powers and diplomacy | p2 |
| GD14 #747 | G3 | port events, dispatches and history anchors | p2 |
| GD15 #748 | G3 | port regional administration and the Great War | p2 |
| GD16 #749 | G3 | port buildings, AI budget and building, player campaign | p2 |
| GD17 #750 | G3 | port the turn loop and `ExecCommand`; Gate 2 parity and speed | p2 |
| GD18 #751 | G4 | UI foundation: theme, translations, shell (rail, top bar, sheet host), layout test; colour-blind palettes, 125% text scale and 4.5:1 contrast check (ledger B128, owner 6 Dec 2026); glass or old-book panel style follows after gate G2 (ledger B130) | p2 |
| GD19 #752 | G4 | province sheet, tooltips, nation sheet; tap-to-explain numbers and confirm-before-costly orders (ledger B133) | p2 |
| GD20 #753 | G4 | economy, trade and research sheets | p3 |
| GD21 #754 | G4 | politics, diplomacy and military sheets, theatre controls | p3 |
| GD22 #755 | G4 | Build mode and Works board | p3 |
| GD23 #756 | G4 | dispatches, event cards, guide, news, ledger page; period newspaper and almanac (ledger B132) | p3 |
| GD24 #757 | G4 | title screen, settings with the cheat in test builds, flags; loading screen with history tips (ledger B132) | p3 |
| GD25 #758 | G5 | saves: new format, slots, autosave, no old-save import | p3 |
| GD26 #759 | G5 | era sound cues and music; adaptive music by era, region and mood with stings (ledger B131) | p3 |
| GD27 #760 | G5 | Android: pause and resume, back button, target API, 16 KB pages, signing key | p3 |
| GD28 #761 | G4 | armies, fleets and buildings on the map; era-aged map look and 3D army pieces after gate G2 (ledger B129, owner 6 Dec 2026) | p3 |
| GD29 #762 | G6 | parity audit of every done ledger row | p3 |
| GD30 #763 | G6 | Gate 3 phone test and switch; JS to `legacy/`; the frozen JS build stays online as a phone-browser copy until Godot ships (ledger B134, owner 6 Dec 2026) | p3 |

Only G0 and G1 tickets (and GD6, GD7) carry the `ready` label now. The rest wait in the backlog until the gate before them holds.

## 8a. Who does which ticket (owner, 6 Dec 2026, ledger B140, ticket #830)

Owner's ask: split the parts between Codex and Claude by how well each works. Claude reviews every Codex PR; the owner merges every PR.

What the work so far shows (5 to 6 Dec, a small sample):
- **Claude**: GD6 and GD7 (data export, and a state dump that matched the JS pin on the first run); the map fixes after the A56 test (three PRs in one day, GD3a to GD3c); review of Codex's GD3 with fixes pushed.
- **Codex**: GD1 (APK built green first time), GD2 (C# running on the A56, owner's test passed), GD18 (UI foundation), GD10 (port in PR 828). GD3's draft needed Claude's fixes before it could merge.
- **Owner rule (6 Dec)**: the ports GD10 to GD17 and all screens go to Codex; Claude reviews them.

| Ticket | Who | Why, in one line |
|---|---|---|
| GD4 #737 | Claude | already claimed, PR 827 open |
| GD5 #738 | Owner | phone test on the A56 |
| GD9 #742 | Claude | already in progress (split into smaller PRs first); exact maths and parity checks |
| GD10 #743 | Codex | claimed, PR 828 open |
| GD11 to GD17 #744 to #750 | Codex | long, repetitive ports in a strict chain; owner's rule; Claude checks each with the parity diff |
| GD19 to GD24 #752 to #757 | Codex | screens and sheets; owner's rule; Codex built the UI foundation |
| GD25 saves #758 | **Claude** (moved from Codex) | a wrong byte breaks every save; Claude's byte-exact state dump and round-trip tests fit this |
| GD26 sound #759 | Codex | small, Haiku-sized work |
| GD27 Android #760 | Codex | Codex made the first APK and the A56 C# build |
| GD28 armies on the map #761 | **Claude** (moved from Codex) | map and shader work; Claude fixed the map shader after the A56 test |
| GD29 parity audit #762 | Claude | checking done ledger rows against the JS reference |
| GD30 switch #763 | Owner | Gate 3 phone test |

Labels: #758 and #761 moved from `for:codex` to `for:claude`. Nothing else moved. Tickets with a claim or an open PR were left alone.

Parallel work, without merge conflicts:
- Each port or screen PR touches only its own files (one C# module per ticket under `sim/`, one scene folder under `godot/`).
- Shared files (`project.godot`, export settings, `.github/workflows/godot.yml`, the shared state class) are edited by one PR at a time. The PR that merges second rebases.
- Merge order, as the ticket chain requires:
  1. GD4 PR 827 (Claude) at any time; it touches only the map.
  2. Finish GD9 (#742). Already merged: econ parts 1 to 3 (PRs 805, 807, 813, 814, 817, 820, 824). Still open: ledger PR 826 and calibrate check PR 829 (#825). Then close #742.
  3. GD10 PR 828 (Codex) starts only after GD9 is merged (ticket #743 says so). Claude reviews it, and the owner merges it.
  4. Codex starts GD11 (#744) after GD10 merges, then GD12 to GD17 in order.
  5. Screens (GD19 onward) wait for gate G2 as the plan says.

Review rules:
- Claude reviews every Codex PR against its ticket's acceptance checks and the lockstep parity diff.
- Codex reviews Claude's PRs (GD4, GD9, GD25, GD28, GD29) with a separate review pass, before the owner merges.
- The owner merges.

Re-check after GD11 and GD25 merge. If a Codex port needs more than two review rounds, the next port moves to Claude. If Claude's saves or map work needs more fixes than planned, the next such ticket moves to Codex.

## 9. Risks

- **A long port with nothing new to show.** Mitigation: the map prototype in G1 gives the owner something to hold in January; screens start in February on the ported parts.
- **Parity drift** from float maths. Mitigation: shared maths helpers, lockstep diff per module, 8-seed bands as the fallback test.
- **C# on Android.** Mitigation: GD2 proves it on the A56 in the first week; GDScript is the fallback.
- **Token cost** (roughly 150 to 250 PRs). Mitigation: small module tickets, Haiku and Sonnet by default (docs/AGENT_OPS.md), tests per file only.
