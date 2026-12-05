# The Long Century: roadmap (features → mechanics → tickets)

> **Engine switch (owner, 5 Dec 2026, ledger B122 and B123, #730):** the game moves to Godot and work on the JavaScript game has stopped. [GODOT_PLAN.md](GODOT_PLAN.md) is now the top plan and wins wherever this file talks about the JS engine, PixiJS, Vite, Capacitor, the web build or old saves. The game design, history and balance targets here still apply. Detailed rework: ticket GD31.

Status: 27 Nov 2026 (Claude, ledger B26). This file is the **map of everything**: every feature the owner asked for (ledger), every planned ticket (`docs/MASTER_PLAN.md` §4) and every open issue, grouped by what the player sees. `docs/MASTER_PLAN.md` keeps the ticket details and targets, `docs/DESIGN.md` the mechanics in full, `docs/LEDGER.md` the owner's asks, issue #1 the live board.

How it stays complete: `python3 tools/coord.py audit` fails if a MASTER_PLAN ticket id is missing here, an open ledger row has no issue, or an issue names no ledger row. Change this file in the same PR that adds or retires a plan id.

**Order of work:** `docs/PLAN_1_0.md` (tickets by milestone and agent) under `docs/PLAN_V3.md` (approved 27 Nov 2026) sets milestones M0 to M4 and the 1.0 scope; rows it moves out of 1.0 keep their place here.

Legend: ✔ built · ◐ partly built · ○ planned, not started · ? needs design or an owner decision first. `#n` = GitHub issue. Ledger ids are A/B rows.

## 1. Where the game stands

Built and working on `main` (state hash dda070bb, seed 7): 62 playable nations (77 with dormant ones) from January 1836 to 1936, one month per turn, on a 184-province map; same rules for every nation; economy with production, markets, trade, railways, debt and default; society, research, modernisation programmes (Tanzimat); politics and reforms; theatre war with infantry, cavalry and artillery, mobilisation, generals, supply; naval interception and blockade; 104 events and 79 dispatches; Build mode and the Works board; autosave and save slots in IndexedDB; flags for every nation; the £100 million cheat; era sound cues; single-file web build on GitHub Pages; Vite build and Capacitor Android project (scaffolding); the coordination system (board, claims, ledger checks).

Biggest gaps: a dynamic graphics-chip map, a modern UI, an installable Android app tested on the owner's phone, the true-Earth map, the game-theory evaluator, most of the Ottoman-game features, demography, the history ledger, art and music, and the release path.

## 2. Wave order (MASTER_PLAN v3.1 §3, owner 1 Dec 2026, B88)

The lettered stages below are kept as the ticket lists and now sit inside the waves of MASTER_PLAN §3 (column Wave). A wave starts when the previous gate holds, including the owner play session (§3.5), subject to the explicit Wave 1 deferral recorded below; tickets inside a wave run in parallel when their files do not overlap. FX1 (#27) is done.

**Presentation reset (owner, 4 Dec 2026, B94) goes first.** Order: MAPDATA1 #144, MAP1 #114, MAPLOOK1 #374, MAPFEEL1 #373, MAPPERF2 #350; FIG1 to FIG3; BLN1 to BLN5; MAP2 #115, MAP3 #116, UNIT1; AI1, NB1, AI2, NB2 in parallel; AUTO1 to AUTO3. Gate P: owner signs off on the A56. Details: MASTER_PLAN §3.0. Process freeze until then.

| Wave | Stage | Goal for the player | Tickets | Gate |
|---|---|---|---|---|
| 1 | **A. Stable base on a phone** | The game never crashes, saves always reload, and installs on the Galaxy A56 | #27 FX1, #74, #75, #76, #98 SV4, #97 QA2, #99 FX2, #100 FX3, #101 FX5, #102 PF1, #80 AND3, #82 LED3, #96 SEC1, #7 PL2, #10 PL7, FX4, FX6, QA3, QA4, PB2, PB3 #13, PB4 #14, PB5, PL1, SV1, SV2 #8 | Stress tier green (MASTER_PLAN S0 gate); APK installs on the A56 |
| 2 | **B. Daily clock, living map, modern UI** | Time runs day by day; armies, fleets and buildings move and appear on a 2.5D map with easy theatre controls; a clean modern interface | DAY0–DAY9, MAP1–MAP5, PROG2, CAUSE1, BAL1, #81 AND4 (go/no-go for Godot), #92 AND8, #91 AND7, #90 AND6, #89 DEC1, #9 PL3a, PL3b, PL4, PL5, PL6, PL8, MP1a/b/c–MP5, #26, #85, UI5, UI2, UI4, FX6, #69 UI1a, UI1b, AR1–AR8 start, #93 MED1 | Owner says "go" on the A56 map; daily engine in calibration bands at 4 ms/day; 7 failing pages pass the layout sweep |
| 2 (alpha, end) | **C. Alpha on Android** | A first playable slice others can test | LOAD1, NEWS1, PROG1a, PROG1b, FD3a/b, FD4, FD5, AI1, UI3, UI9, UI11, SC1, SC3, RL1, RL2, RL3, QA5, #61 | Five testers' pass marks; owner played three builds |
| 3 (first) | **D. Performance and provinces** | The historical number of provinces and sea areas without slowing down | #147 HP1, #148 HP2, #149 SEA1, PF2, PF3, SO4, MP6, MP7–MP10, #84, WD1–WD4, #11 WD5a, MI6, HI5 | MASTER_PLAN S3 gate |
| 3A | **E. Economy, demography, society** | Living population and economy | SOC2, DM1–DM6, EC1–EC6, FI1–FI3, TR1–TR3, #45, #46, #64, #65, SO1a, SO1b, SO2, SO3, FD6, FD7, #5 FD2, #54 | MASTER_PLAN S4 gate |
| 3B | **F. Politics, programmes, flavour** | Each nation feels different | PO1–PO6, RS1–RS9, NF0–NF5, HI1–HI4, #67, #56, #83, #49 | MASTER_PLAN S5 gate |
| 3C | **G. Diplomacy, war, navy, AI** | Wars and diplomacy that follow history's patterns | DP1–DP7, MI1–MI11, NV1–NV3, AI2–AI6, HI6, HI7, #68, #39, #42, #47 | MASTER_PLAN S6 gate |
| 3 batches, 4 | **H. Whole world, art and sound** | Every corner of the map and the era's look and sound | MP11–MP14, AR1–AR8, UI2, UI4, UI6, UI7, UI8, UI10, UI12, UI13, SC2, SC4, CA2–CA5, #6 CA1, #43, #94 MUS1, #41, #70, #66 | Art budgets; every nation playable |
| 4 | **I. Release** | On Google Play | PROG1c, RL4, RL5, RL6, SC5, #95 REL1, #40 (1917 scenario) | Phone gate, licences, store checks |

### 2.1 Plan v3.1 additions (1 Dec 2026, B88; full wave order: MASTER_PLAN §3, regenerated here by #474)

| Wave | New tickets |
|---|---|
| 1 | QA6 finite-state invariant, QA7 core-hash check, SV6 one save skip list, VM1 map summary contract, MAP0 map engine trial (PixiJS vs MapLibre GL) |
| 2 | PF0 daily-clock speed test (before DAY3–DAY7), UIR2 budget sheet (cost → lever → effect), UIR3 top bar |
| 3B | PO7 bureaucratic capacity and institutions, RS10 innovation spread |
| 4 | H6 events for Europe, the Americas and Asia |

### 2.2 Plan v3.2 additions (2 Dec 2026, B89, from the external review)

| Wave | New tickets |
|---|---|
| 1 | AND9 Play target API 36 and safe areas, AND10 16 KB native check, SV7 native save backup ring, GIT1 repository weight, CI1 workflows to tiers |
| 2 | MAP6 map texture and GPU budget |
| 4 | RL7 closed test (12 testers, 14 days; start early), REV0 owner check of Play merchant eligibility (any time) |

### Wave 1 status register (2 Dec 2026)

Use MASTER_PLAN §3.2 for Wave 1 membership and the table below for acceptance and dependencies. The lettered stage rows retain the historical work breakdown. GitHub ticket labels are used for scheduling and can differ from the foundation work listed here.

| Status | Tasks and evidence |
|---|---|
| Complete or covered by an accepted replacement | PB2 [#12](https://github.com/PrinzKutlump/long-century/issues/12), PB5 [#15](https://github.com/PrinzKutlump/long-century/issues/15), PL1 [#3](https://github.com/PrinzKutlump/long-century/issues/3), QA1 [PR #28](https://github.com/PrinzKutlump/long-century/pull/28) (weekly stress workflow and report), QA6 [#477](https://github.com/PrinzKutlump/long-century/issues/477), QA7 [#478](https://github.com/PrinzKutlump/long-century/issues/478), FX1 [#27](https://github.com/PrinzKutlump/long-century/issues/27), FX2 [#99](https://github.com/PrinzKutlump/long-century/issues/99), FX3 [#100](https://github.com/PrinzKutlump/long-century/issues/100), FX4 (fulfilled by SV1 per MASTER_PLAN), SV1 [#4](https://github.com/PrinzKutlump/long-century/issues/4), SV4 [#98](https://github.com/PrinzKutlump/long-century/issues/98), SV6 [#479](https://github.com/PrinzKutlump/long-century/issues/479), AND3 [#80](https://github.com/PrinzKutlump/long-century/issues/80), AND4 [#81](https://github.com/PrinzKutlump/long-century/issues/81), AND6 [#90](https://github.com/PrinzKutlump/long-century/issues/90), PL9 [#141](https://github.com/PrinzKutlump/long-century/issues/141), DEP1 [#142](https://github.com/PrinzKutlump/long-century/issues/142). |
| Implemented and verified | PB3 [#541](https://github.com/PrinzKutlump/long-century/pull/541) derived calibration, PB4 [#528](https://github.com/PrinzKutlump/long-century/pull/528) public geodata release and checksums, PL2 [#523](https://github.com/PrinzKutlump/long-century/pull/523) unused TypeScript scaffold removal, PL3a [#540](https://github.com/PrinzKutlump/long-century/pull/540) engine source split, PL7 [#532](https://github.com/PrinzKutlump/long-century/pull/532) eight-seed outcome workflow ([successful main run](https://github.com/PrinzKutlump/long-century/actions/runs/46857485945)), QA3 [#522](https://github.com/PrinzKutlump/long-century/pull/522) full-tier save/resume checkpoints ([successful checkpoint run](https://github.com/PrinzKutlump/long-century/actions/runs/46765907564)), AUD3 [#537](https://github.com/PrinzKutlump/long-century/pull/537) unified audio. |
| Open, CI and repository | SEC1 [#96](https://github.com/PrinzKutlump/long-century/issues/96) security baseline, QA2 [#97](https://github.com/PrinzKutlump/long-century/issues/97) conservation checks. SEC1 related work: [#358](https://github.com/PrinzKutlump/long-century/issues/358) and [#444](https://github.com/PrinzKutlump/long-century/pull/444). |
| Open, engine and source organization | CA1 [#6](https://github.com/PrinzKutlump/long-century/issues/6) like-for-like calibration, PL4 [#170](https://github.com/PrinzKutlump/long-century/issues/170) province IDs as data, FX5 [#101](https://github.com/PrinzKutlump/long-century/issues/101) move nation-specific rules into data. |
| Open, saves, UI and Android | SV2 [#8](https://github.com/PrinzKutlump/long-century/issues/8) save epoch (worker-side validation merged in [#536](https://github.com/PrinzKutlump/long-century/pull/536)), AND5 [#86](https://github.com/PrinzKutlump/long-century/issues/86) review and route the useful AI Studio ideas. |
| Owner-deferred | VM1 [#480](https://github.com/PrinzKutlump/long-century/issues/480) / [PR #484](https://github.com/PrinzKutlump/long-century/pull/484) and AND7 [#91](https://github.com/PrinzKutlump/long-century/issues/91). Resume after Wave 2 is complete and the owner considers the map and UI polished ([#514](https://github.com/PrinzKutlump/long-century/issues/514)). Wave 2 may proceed while they are deferred. VM1's 1 ms maximum remains pending. |
| Dependency pending | MAP0, the A56 map-engine trial and owner decision, follows VM1 and AND4. AND4 is closed, so MAP0 waits on VM1. |

Items below still need acceptance evidence or a dedicated issue. Open a ticket when dependencies are ready and link existing work first.

| Task | Evidence and remaining check |
|---|---|
| PL6 | Test directory split and quiet runner depend on PL3b. Verify CI uses the resulting entry points. |
| QA4 | Weekly stress publishes Actions artifacts. Per-run JSON as a release asset remains open under [#524](https://github.com/PrinzKutlump/long-century/issues/524). |
| PL3b, PL5 | PL3a has merged. Finish the UI source split, then verify lint and state type checks. |
| WD1, NF0, NF1 | After PL4, move nation metadata into data, verify the flavour pack loader, and track nation-specific rule migration with FX5. |
| SV3 | After SV2, verify the compact save format round-trips and continues identically. |
| FX6, UI10, UI11 | Automatic browser routing [#521](https://github.com/PrinzKutlump/long-century/pull/521) and both landscape sweep sizes [#534](https://github.com/PrinzKutlump/long-century/pull/534) are on main. Record a post-merge zero-violation sweep at both sizes and verify accessibility CI coverage. |
| PL8 | The throttled benchmark and [#364](https://github.com/PrinzKutlump/long-century/issues/364) overlay are available. Verify the Galaxy A56 baseline in PERF.md. |

The Wave 1 gate is still open. Keep the stress results, full UI sweep, phone performance evidence, and owner play session visible until their acceptance is recorded. The explicit VM1/AND7 deferral and its MAP0 dependency carry forward without delaying Wave 2.

The older Stage A row also lists open [#75](https://github.com/PrinzKutlump/long-century/issues/75), [#76](https://github.com/PrinzKutlump/long-century/issues/76) and [#102](https://github.com/PrinzKutlump/long-century/issues/102). #75 and #76 remain linked to the foundation backlog. PF1 (#102) is scheduled in Wave 3 by the Master Plan.

## 3. Feature map

Each table: what the player gets, how it works (the mechanics, short; full text in DESIGN), where it is tracked, and its status.

### F1. Android app and platform (B20, B28, A32, A16)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Installable Android game | Vite builds the multi-file app; Capacitor wraps it; CI builds a debug APK | B20, #80 AND3, RL2 | ◐ project exists, no APK yet |
| Behaves like a phone game | Back button, pause sound in background, safe areas, splash, app storage | #90 AND6 | ○ |
| Never freezes on End month | Month runs in a background worker; one state copy; fallback on main thread | B28, #91 AND7 | ◐ worker file exists, unused |
| Code easy to extend | ES modules, no line over 300 characters, files under 600 lines, lint and type checks | B28, #9 PL3a, PL3b, PL5, PL6 | ○ |
| Fast on mid-range phones | Phone bench mode, 4x CPU throttle in CI, owner runs it on the A56 | PL8, RL3 | ○ |
| Mobile layout | landscape 915x412 and 640x360, 125% text, 44 px targets, map ≥ 55% width, rail plus strip ≤ 15% | A16, FX6, UI11, #85 | ◐ 74 of 74 screens clean; 7 pages need redesign |
| CI that stays fast and strict | Quick, full, browser, stress, coord tiers; outcome policy | PL1, #7 PL2, #10 PL7, QA3, QA4 | ◐ |
| Public repo hardening | Settings, derived data only, geodata rerun, Pages | PB2 #12, PB3 #13, PB4 #14, PB5 | ◐ PB2 settings done 27 Nov |
| Province ids as data | About 350 province literals move to region tables, so maps and events can change without code | PL4 | ○ |

### F2. The map (B6, B7, A7, A10, A11, B20)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Dynamic living map | PixiJS on the graphics chip: terrain, rivers, sea, borders that change, pan and pinch-zoom, level of detail; go/no-go test on the A56, Godot only on no-go | B20, B29, #81 AND4, MAP1 | ? test first |
| Armies and fleets that move | Positions and paths, day-by-day travel by terrain, rail and sea lanes, battles and sieges shown; unit figures that walk, ride and sail | B29, B56, DAY3, MAP2 | ○ |
| Easy, enjoyable theatre controls | Draw-an-arrow orders, one-tap stances with the expected result, army card, battle moments, undo | B57, B2, MAP5 | ○ |
| 2.5D look | Shaded relief, shadows, slight tilt up close, illustrated cities and buildings; clear colours far out | B56, MAP1 | ○ |
| Buildings and infrastructure appear | Railway segments drawn as built, trains running, scaffolding and progress rings, cities sized by population, canals | B29, DAY4, MAP3, MAP4 | ○ |
| Unit, train and front sprites | Sprite tokens per unit type and ship class, trains, front lines (art) | B27, AR6, #93 MED1 | ○ |
| True-Earth map (Miller) | Historical province shapes from evidence, adjacency and straits from data, provinces generated from CSV | B7, MP1a/b/c, MP2, MP3, MP4, #26 | ◐ crosswalk done |
| Historical number of provinces (owner, B47) | Census of 1836 administrative units with sources, then regional batches at that count | B47, #147 HP1, #148 HP2, A10, #84, MP5, MP6, MP7–MP10, MP11–MP13 | ? census first |
| Sea areas (owner, B48) | Named sea zones with straits and canals; fleets, battles, blockades and trade by zone | B48, #149 SEA1 | ○ |
| Easy to use on a phone | First tap hits, search, region chips, recents, pins, small-province chooser | A11, #85, UI2, MP14 | ◐ |
| Map lenses | Political, diplomatic, population, unrest, industry, railways, terrain, build, trade, supply, culture and religion, naval, fronts, historical | UI4, DM6, FD7 | ◐ some lenses exist |

### F3. Interface and dashboard (A1, B5, B6, A18, A8, B14)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Modern UI | Design system (colours light/dark, type, spacing, shared components) applied page by page; liquid glass optional | B20, A18, #92 AND8, #41, UI5 | ? design first |
| Comprehensive dashboard | National scorecard with trends; every number drills down to provinces and causes | A1, #69 UI1a, UI1b, EC6 | ◐ |
| Decision sheet | Each major choice shows options, the rival's best reply, payoffs, the minister's pick | A27, UI3 (needs AI1) | ○ |
| Ledger, treaty builder, military page | Debts ledger; clause-by-clause treaties; theatres and peace offers | UI6, UI7, UI8 | ○ |
| Undo and year-end review | Undo for orders before End month; each year compares choices with the minister's advice | B14, #61 | ◐ Build-mode undo only |
| History ledger and chronicle | Results against real history; a timeline of the campaign | A27, UI12, UI13 | ○ |
| Tutorial and coach | Punjab scenario walkthrough | UI9 | ○ |
| Accessibility | Checks in CI | UI10 | ○ |
| Buttons keep the scroll | — | A8 | ✔ |
| Cheat, flags | £100 million per press (test builds only from release, B51); flags for every nation | A2, B3, B4, #146 | ✔ |

### F4. Time, clock and presentation (B24, B29, B30, B33–B39, A1) — design: [LIVING_WORLD.md](LIVING_WORLD.md)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Daily clock for every system (owner decision 27 Nov) | `G.day` on the real calendar; one scheduler; systems daily, staggered daily or smoothed daily; monthly chances become daily hazards | B24, DAY0–DAY9 | ○ design written |
| End Day button and date controller | End Day replaces End Month; pause, speeds 1–5, auto-pause rules, date always shown | B38, B36, DAY1, DAY8 | ○ |
| Month progress indicator | A small bar beside the date filling as the days of the month pass | B39, B37, DAY8 | ○ |
| Loading screen with history | Public-domain pictures, real quotes with sources (published before 1929), did-you-know facts, loading bar | B30, B37, LOAD1 | ○ |
| Newspaper | Weekly or monthly front page from the game's own events, period style | B34, NEWS1 | ○ |
| Progression: eras | Six eras change the map style, units, music, newspaper and options as the world reaches them | B35, PROG1a #120 | ○ |
| Progression: milestones and beat-history score | 40 milestones; yearly and final score against real history | B35, PROG1b #139 | ○ |
| Progression: player profile | Level across campaigns; unlocks scenarios, flavour nations, cosmetics; online weekly challenges; paid items cosmetic only | B35, PROG1c #140 | ○ |
| Progress indicators | Bars and rings on construction, research, programmes, war score, unification | B37, PROG2 | ○ |
| Causal breakdowns | Tap a key number to see its top causes | B33, CAUSE1 | ◐ some "why" sheets exist |
| Monthly turns (until DAY1) | One month per turn; fast-forward stops for decrees | A1 | ✔ (being replaced) |
| Decision note on the time model | Superseded: the owner decided daily on 27 Nov | #89 DEC1 | ✔ decided |

### F5. Saves and performance (A31, B13, B11 budgets)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Autosave, slots, export/import | IndexedDB, worker compression, save to file | A31, SV1 | ✔ |
| Saves always continue the same | Resume checks in quick and full tiers | #98 SV4, QA3 | ○ |
| Smaller, cleaner saves | Epoch 2, compact lossless encoding, same-release saves load | #8 SV2, SV3, SV5, FX4 | ○ |
| 130 ms per month at 1936 | Profile, cache, quarterly demography for small pops, pop merging | #102 PF1, PF2, PF3, SO4 | ○ |

### F6. Economy and production (A6, A5, A29, A23, B15, B11)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Industry that produces | Factories, mines and farms with inputs, staff and methods; one economy for player and AI | A6, B13 | ✔ (LED3 #82 to record) |
| Production methods and investment | Methods per chain (textiles first); private investment, shares, rival capacity | EC1, EC2 | ○ |
| Debt, refinancing, default | Maturities, rates by rank, default rules | EC3, A12 (repay all ✔) | ◐ |
| Every good bought and sold | Commodity coverage with conservation; early buyers for wool, rubber, canned goods | B15, #54, EC4a/b, QA2 #97 | ◐ |
| Oil wells and deposits | Buildable wells; coal, copper, chrome, lead, oil deposits in three grades | A5, #64, A29, #46 | ○ |
| Taxes by category | Separate rates per sector with sector effects | A23, #65 | ◐ |
| Steel and output in historical bands | Calibration fixes | EC5, CA3 | ○ |
| Numbers that add up | Dashboard sums reconcile; no phantom income | EC6, #27 FX1 | ○ |
| No death spirals | Price band 0.25–1.75x with dampening, shortage and access penalties floored at 0.15x, positive opening cash flow and stable radicalism for every country | B32, BAL1 | ○ |

### F7. Food, freight and markets (FD)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Grain freight by route | Freight graph; cost by route length | FD1, #5 FD2 | ◐ |
| Harvests, stores and famine | Stocks, storage, relief and emergency imports; 2–8 famines per century | FD3a/b, FD5 | ○ |
| Punjab grain scenario | Playable from the start screen | FD4, SC1 | ○ |
| Prices and freight for all goods | Price indices 0.6–1.8; routes lens and trade ledger | FD6, FD7 | ○ |

### F8. Trade policy and finance (A28, A30, TR, FI)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Trade page | Treaties, boycotts, tariffs by good group, free trade or protection through bills | A28, #45, TR1 | ○ |
| Canals and straits | Suez, Panama, Kiel as conditional world projects; Straits regime | TR2 | ◐ Suez exists as a great work |
| Treaty ports and customs unions | Unequal treaties, extraterritoriality, Zollverein-type unions | TR3 | ○ |
| Money and banking | Silver, bimetallic or gold standard; central bank; panics spreading; creditor control after default | FI1, FI2, FI3 | ○ |

### F9. Buildings and great works (B5, B8, A24, A22, A4)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Build mode and Works board | One basket for province and national orders | B5, #31 | ✔ / ◐ playtest fixes |
| Railways, forts with level caps | — | A4, A22 | ✔ |
| More buildings and great works | About 20 more buildings, 12 more works by history | B8, #70 | ○ |
| Great projects for every region and nation (owner, B49) | Canals, railways, bridges, dams, harbours, city rebuilding by history, with sources | B49, #150 GW2 | ○ |
| Renovate and restore old works | Renovation path for existing works | A24, #66 | ○ |

### F10. Demography and society (DM, SO)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Population that lives | Births and deaths from food, health, cities, literacy; religion on pops | DM1, DM2, SO2 | ○ |
| Jobs and classes change | Promotion and demotion between pop types | DM3 | ○ |
| Migration and emigration | One rule for internal and Atlantic migration | DM4, SO1b | ◐ emigration exists |
| War costs people | Mobilisation and casualties remove workers | DM5, MI10 | ○ |
| Schools and skills | Schools, colleges, skills speed method adoption; literacy in band | SO1a, CA5 | ◐ |
| Culture and minorities | Acceptance, assimilation, grievance, religion | SO3, WD2 | ○ |
| Demography page | Page and lens | DM6 | ○ |

### F11. Politics and reform (PO, A30)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Interest groups and bills | Group influence from jobs and ownership; bills, coalitions, votes with a pivotal group | PO1, PO2 | ◐ reforms exist |
| Strata, standard of living, radicalism, legitimacy, laws (asked in AI Studio) | Needs by strata drive standard of living; radicalism against expectations; eight interest groups with clout; legitimacy and law enactment | B31, SOC2 | ○ |
| Services and grievances | Unfunded mandates show shortfalls | PO3 | ○ |
| Elections and franchise | ≥ 10 reforms per century | PO4 | ○ |
| Revolts, secession, civil war | One rule (now only the scripted US civil war) | PO5 | ◐ |
| Cabinet | Ministers and their advice | PO6 | ◐ |
| Citizenship, influence, war goals, crises, supply | From the Ottoman game | A30, #68 | ◐ |

### F12. Research, modernisation and programmes (A14, RS)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Research with eras and prerequisites | Tech tree, adoption dates near history | RS1, RS2 | ◐ |
| Modernisation projects | Administration, army, navy, education, constitution as historical projects | A14, #67 | ◐ Tanzimat built |
| Programmes for every reformer | Meiji, German and Italian unification, China, Siam, Egypt, Persia | RS3, RS4, RS5, RS7, RS8, #49 | ◐ |
| Programmes panel | — | RS6 | ○ |
| Inventions that diffuse | First adopter varies by seed | RS9 | ○ |

### F13. Diplomacy and influence (DP, A27)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Treaties that do things | Executable clauses (transit first); negotiation accept, counter, defer, refuse | DP1, DP2, UI7 | ◐ transit exists |
| Subjects and colonies | Blocs, colonial administration, princely states | DP3 | ◐ |
| Alliances, congresses, coalitions | Calibrated to history; ≥ 3 congresses per century | DP4, DP5, #68 | ◐ |
| Great-power ranking and spheres | NMC top 8 at 1914 | DP6 | ◐ |
| Influence as a currency | Market access, investment rights, crisis backing | DP7, A30 | ○ |

### F14. Military and war (B2, B12, A19, A20, MI)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Theatre command | No army selection; infantry, cavalry, artillery distinct; stances | B2 | ✔ (LED3 #82) |
| Mobilisation and generals | — | B12 | ✔ |
| Battles that are fair, not lottery | Cap luck so the stronger side usually wins | A19, #76 | ○ |
| Wars of every kind | War goals in use, colonial wars, successor-state wars, Great War audit, frequency by decade | MI1, MI6, MI7, MI8, MI9, #74 | ◐ |
| Armies of the right size | NMC calibration | MI2 | ○ |
| Supply and peace | Supply through freight; peace valuation and clause executor | MI3, MI4, A30 | ◐ |
| Wars end | Exhaustion and talks | #99 FX2 | ○ |
| Total war economy | Factories to arms, rationing | MI11 | ○ |
| Conquer Egypt and Libya, invade Greece | Land routes exist; crash fix | A20, #74 | ◐ |
| Recruit through the shared order path | — | B1, #75 | ○ |

### F15. Navy (A7, A13, A15, A21, B11, NV)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Interception and blockade | — | B11 | ✔ |
| Red Sea fleet returns to the Mediterranean | — | A15 | ✔ (LED3 #82) |
| Naval training and quality | Training separate from equipment | A13, #39 | ○ |
| Bulk refit | Refit design, then one order for many ships | A7, #47 | ○ |
| Shipyards and unique ships | Named yards, US yards, capacity and queues | A21, #42 | ○ |
| Navy acting on freight | Blockade cuts deliveries; patrols protect lanes | NV1 | ◐ |
| Naval races and limits | Repeated game with a treaty option | NV2 | ○ |
| Coaling stations and reach | Fleets beyond reach lose readiness | NV3 | ○ |

### F16. History, events and national flavour (A3, A9, B9, B18, NF, HI)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Events and chronicle | 104 events, 79 dispatches | B9 | ✔ |
| Missing events (Europe, Americas, Asia, Africa, Oceania) | Built from sources, one pilot first | B18, #56 | ○ |
| Ottoman-game parity | Event-level audit against Devlet-i Aliyye | A3, A9, #83 | ? needs ottoman1911.html |
| Events as data, journals | Region tables and actor roles; staged journals | HI1, HI2, HI7 | ○ |
| Unification and colonisation | Consent and integration; the Scramble | HI3, HI4 | ○ |
| Settlements and regional anchors | Post-war new states; Punjab 1839–49, India 1857, Meiji, Taiping | HI5, HI6, WD4 | ○ |
| National flavour packs | Modifiers, AI inclinations, programmes and decisions as data | NF0–NF5, WD1, #101 FX5 | ○ |

### F17. AI and game theory (A27, AI)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| One evaluator for adviser and AI | Legal actions incl. waiting, payoffs by horizon, rival's best reply, runner-up, reversal condition | AI1 | ○ |
| AI building, budget, war, bills | Through the evaluator | AI2, AI3, AI4, #100 FX3 | ◐ heuristics |
| Personalities and speed | Pack inclinations; caching | AI5, AI6 | ○ |
| Games shown to the player | Deterrence, coalitions, arms races, tariffs, scramble, unification, reform, debt | A27, #68, UI3 | ◐ |

### F18. Scenarios and campaign (A17, SC)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Any nation from 1836 | Same rules | B1 | ◐ (#75, #101) |
| Start screen with scenarios | Punjab grain, Sikh Empire 1839, bookmarks 1861, 1871, 1914 | SC1, SC3, SC4, SC5 | ○ |
| Every nation plays fair | Parity runs | SC2 | ○ |
| 1917 Arab Compact scenario to 1945 | Design first; interwar, WWII, 1945 ending | A17, #40 | ? design |

### F19. Art, media and sound (A18, A25, A26, B19, B27, AR)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Art from allowed sources | Our own, AI-made with prompt on record (B42), public domain or CC0; manifest and CI check | B19, B42 | ✔ check updated |
| Map art | Icons, emblems and flags, coasts and sea, relief, cities and infrastructure, war on the map, scenes, credits | AR1–AR8 | ○ |
| Pictures and sprites | Media pipeline, loaded when shown | B27, #93 MED1, A25, #43 | ○ |
| Old-book look | Optional theme (owner 27 Nov) | A18, #41 | ○ optional |
| Sound and music | Cues ✔ (PR #55); music by era | A26, #94 MUS1 | ◐ |

### F20. Quality, calibration and history check (QA, CA, FX)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Stress tier | 316 centuries, resume checks, fuzzing, interface sweep | QA1 | ✔ |
| Conservation and resume checks | — | #97 QA2, QA3, #98 SV4 | ○ |
| Owner playtest loop | Feedback link on each Pages build | QA5, RL6 | ○ |
| Calibration against history | COW wars and capabilities, Maddison GDP, HYDE population, literacy | #6 CA1, CA2, CA3, CA4, CA5, #13 | ◐ |
| Engine fixes from stress | Phantom income, endless wars, treasury, save size, tags, layout | #27 FX1, #99 FX2, #100 FX3, FX4, #101 FX5, FX6 | ○ |
| Germany forms near 1871 | Unification route | B13, #49, RS4 | ○ |
| Rebuild like Victoria 2, same rules | Tag-free core, shared order path | B1, #75, #101 | ◐ |

### F21. Release, commercial and security (B25, RL)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Alpha with testers | Five testers, pass marks | RL1 | ○ |
| Installable web app | Offline, icon, full screen | RL2 | ◐ scaffolding |
| Phone gate on the A56 | Budgets met on the device | RL3 | ○ |
| Google Play release | Account, closed test, signing, privacy policy, Data safety, listing, pricing | B25, #95 REL1, RL4 | ? owner decisions |
| Security | Dependency checks, secret scanning, CSP, no network calls, key custody | B25, #96 SEC1 | ○ |
| Release notes and version stamp | — | RL5, RL6 | ○ |

### F22. Process and coordination (B16, B17, B21, B22, B23, B26)

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Ledger, board, claims, intake | docs/COORDINATION.md, tools/coord.py | B16, B23 | ✔ |
| Branch protection and CI | PR required, no bypass, quick/full/coord | B17, B21, PB2 | ✔ |
| AI Studio's reverted ideas redone properly | Market access, price limits, construction queue, askSheet | B22, #86 AND5 | ○ |
| One roadmap, nothing missed | This file and the audit check | B26, #88 | ✔ with this PR |
| Ledger catches up with audits | A6, A15, A16, B2, A26; A1 back to partial | #82 LED3 | ○ |

### F23. Google AI Studio's AI features and revenue (B40–B43) — plan: [AI_FEATURES.md](AI_FEATURES.md)

Owner 27 Nov: online features encouraged, the game must still work fully offline (B41); AI art allowed (B42); revenue from ads and similar (B43).

| Feature | Mechanics | Tracked in | Status |
|---|---|---|---|
| Historical research with Search grounding | Drafts quotes, facts and event briefs with sources; people check each before it ships | AIS1 #125 | ○ for AI Studio |
| Newspaper templates | Built once with Gemini, shipped as data, filled offline | AIS2 #126 | ○ for AI Studio |
| Ask the Historian (online, offline fallback) | Design, server, cost and privacy first | AIS3 #127 | ○ for AI Studio |
| Voice minister and voice orders | After AIS3 | AIS4 #128 | ○ for AI Studio |
| Cloud save backup and sign-in | Firebase; local saves stay the default | AIS5 #129 | ○ for AI Studio |
| AI art: backgrounds, event pictures, portraits, sprites | Style guide first; each file reviewed and in the manifest with its prompt | AIS6 #130, B42 | ○ for AI Studio |
| AI music by era | Lyria, reviewed, loaded on demand | AIS7 #131 | ○ for AI Studio |
| AI video: intro and event clips | Short; game identical without them | AIS8 #132 | ○ for AI Studio |
| Revenue model | Rewarded and between-session ads, ad-free purchase, packs; never during a decision | REV1 #133 | ? owner |
| Ads and purchases in the app | AdMob, Google Play Billing, offline fallback | REV2 #134 | ○ |
| Consent and privacy | Consent screen, privacy policy, Play forms | REV3 #135 | ○ |

## 3a. Earlier features re-planned for the full game (B46)

What was built or planned for a 1 MB single-file, monthly, text-first web game, and how it changes now that the game is a full Android app with a daily clock and a living 2.5D map.

| Earlier feature or rule | Why it must change | New plan | Ticket |
|---|---|---|---|
| One self-contained HTML file (`build.py`) | The full game needs pictures, sprites, music and video loaded on demand | Vite multi-file app is the game; single file kept only for tests until they move | Rule 5, #141 PL9 |
| GitHub Pages and releases publish the single file | Players install the app | Pages serves the Vite build; releases carry the APK | #142 DEP1, #80 AND3 |
| 11 test tools and the stress tier read `dist/long-century.html` | They must test what players get | Node engine bundle and `vite preview` | #141 PL9 |
| "Web only, no APK"; old-book look as the target | Owner: Android first, modern UI | Android first; old-book an optional theme | Rule 13, #92, #41 |
| Budgets per month, 1 MB save cap, 1.5 MB art cap, HTML size | Daily clock, media on demand | 4 ms per day; frame budget on the A56; app within Google Play limits (base ≤ 200 MB, asset packs for large media; owner: no 3 MB cap, B50); save timed, not capped | Rule 14, DAY9 #113, #93 MED1 |
| SVG Atlas (`ui5.js`: applyView, placeLabels, tapAt) with paths inside `world.js` | Cannot animate units, buildings and terrain smoothly | PixiJS 2.5D map; geometry as a data asset | #81, MAP1 #114, #144 MAPDATA1 |
| Art and map plan (ART_MAP_GPT_PLAN: inline SVG art, AR1–AR8 under a 1.5 MB cap, no AI art) | Sprites, textures and AI art are now allowed | Texture and sprite pipeline; AI art with prompts on record | AR1–AR8 re-scoped by #93, #130 |
| Map probes (tap_probe, map_probe) | Written for the SVG map | Rewritten for PixiJS | #141, #85 |
| Theatre war without visible armies (theatre.js W1–W3) | Armies must march and sail on the map | Armies already store a province and a path (`mil.js`); add daily movement, theatre controls on the map | DAY3 #107, MAP2 #115, MAP5 #136 |
| Everything monthly: harvests, vital rates, debt, elections, programmes, journals, AI caching, events, dispatches, autosave | Daily clock for every system | Each moves in DAY2–DAY7; durations become dates | #106–#111 |
| End Month, fast-forward and stop rules (`campaign.js` advanceStop) | Replaced by the date controller | End Day, pause, speeds, auto-pause | #105, #112 |
| Pages built as HTML strings (Nation, Economy, Politics, Military, World, Ledger, Research, News, Build mode, Works board, cabinet report, brief, coach) | Modern UI on a map-first screen | Rebuilt page by page on the design system | #92, #145 UIR1 |
| News page and dispatches as text | Living, illustrated world | Newspaper, event pictures | #119, #130 |
| Two sound systems (SND cues, AI Studio's AUD) | One audio service with music | Merge, then music | #143 AUD3, #131 |
| Saves tuned to a 1 MB cap; legacy save code | Daily state, cloud backup | New epoch with the day clock; compact encoding; cloud backup | #8, SV3, #105, #129 |
| Coach and Punjab tutorial (UI9) | Controls change to map-first | Rebuilt after MAP5 and UIR1 | UI9 |
| Undo before End Month (B14, Build mode) | No month turn any more | Undo until an order starts | #61, MAP5 #136 |
| Cheat in Settings | Public release with achievements, leaderboards, paid items | Test builds only; removed from the Play release (owner, B51) | #146 CHEAT1 |
| Province count capped at 230–360 (MAP_PROVINCES_PLAN) | Owner: match the historical number (B47) | Census with sources, then regional rollout at that count with performance work | #147 HP1, #148 HP2 |
| Ships on lanes between coastal provinces | Owner: sea areas needed (B48) | Named sea zones, straits and canals as links | #149 SEA1 |
| 34 great works (22 not world fairs) | Owner: historical great projects for every region and nation (B49) | Researched list with sources, pictures, newspaper stories | #150 GW2, #70, #66 |
| Flags (`flags.js`, SVG geometry) | Drawn on the map at many sizes | Render to textures; data stays | MAP1 #114 |

## 4. Still to design before tickets can be written

1. **Map stack decision** (#81): PixiJS go or Godot no-go, on the owner's phone.
2. **Daily clock** (DAY0): decided daily by the owner; design in LIVING_WORLD.md awaits approval and the command-model choice.
3. **Modern UI design system** (#92): owner approves the look before pages are rebuilt.
4. **Media plan** (#93, #94): sprite style for units, buildings and trains; picture sources; synthesised or recorded music.
5. **1917 scenario** (#40): the divergence, entry state and a playable path to 1945.
6. **Ottoman parity** (#83): needs `ottoman1911.html` added to the repo.
7. **Release model** (#95): free or paid, Play closed test, privacy policy.
8. **Flavour packs** (NF0): the data schema every nation's specifics will use.
9. **Evaluator** (AI1): the shared game-theory core behind the adviser, the AI and the decision sheet.

## 5. Owner decisions waiting

| Decision | Ticket | Needed before |
|---|---|---|
| Map: PixiJS go or Godot | #81 | Stage B map and art work |
| Modern UI design approval | #92 | Page rebuilds |
| Add `ottoman1911.html` to the repo | #83 | Ottoman parity tickets |
| Store account and release timing | #95 | Stage I |
| Synthesised or recorded music | #94 | Music work |
| Revenue model: which ads where, what to sell, how the cheat fits | #133 REV1 | REV2, REV3 |
| Online server budget for the Historian and voice | #127 | AIS3, AIS4 |
