# Paused JS tickets and their Godot successors

Status: 5 Dec 2026 (Claude, ticket GD31 #733, ledger B122 and B123). Every issue and pull request labelled `paused:js` on 5 Dec 2026 appears **once** in the table in §3, with its Godot successor or "owner to close".

## 1. How to read this

- **GD1–GD31** are the port tickets of [GODOT_PLAN.md](GODOT_PLAN.md) §8 (issues #733–#763). A paused ticket mapped to one of them is done inside that port ticket: its design and acceptance checks become part of the Godot ticket.
- **GD101–GD112** are **post-parity Godot tickets**: features that the JS game had planned but not built. They are not opened as issues yet. They are opened at phase G7 (after gate G6), one issue per group or split smaller, each carrying the paused tickets listed against it. Port first, new features after (GODOT_PLAN §7).
- **Owner to close** means the work only made sense for the JavaScript build (PixiJS, Vite, Capacitor, IndexedDB, old saves) or was a one-off process step that is over. Nothing is closed by an agent: the owner closes these (#730). A PR marked this way is not merged.
- A paused ticket stays open until its successor is merged (or the owner closes it), so its history and discussion stay linked.

## 2. Post-parity Godot tickets (opened at G7)

| Id | What | Paused tickets it carries | Ledger |
|---|---|---|---|
| GD101 | Daily clock in the C# simulation: day scheduler, systems on the daily clock, date controller, speeds 1–5 and pause, staged orders, no End day button | DAY1–DAY9, SPEED1, CLOCK1, QOL-M1d | B24, B36–B39, B112 |
| GD102 | Godot CI extras: skip unchanged sims, canary, replayable bug saves, flaky retry, crash bisect, mutation results, heap soak, code scanning, signed upgrade rehearsal, trends page, stress downloads | XT8–XT15, CAN1, CISKIP1, SAVE1, QA4 | B21 and the CI asks on #416 |
| GD103 | Economy depth: production methods, world-market fallback, oil wells, deposits, taxes by category, freight by route length, trade page, more buildings and great works, wool consumer | PM1, WM1, A5, A29, A23, FD2, A28, B8, A24, B15, Phase 1 tracking | A5, A6, A23, A28, A29, B8, B84 |
| GD104 | Society and politics depth: strata, interest groups, laws, modernisation for navy, education and constitution | SOC2, A14, Phase 2 tracking | A14, B85 |
| GD105 | War, navy and diplomacy depth: sea areas, deterrence and coalitions, naval quality, shipyards, refits, battle variance, Ottoman invasion path, Phase 3 and 4 tracking | SEA1, A27/A30, A13, A21, A7, A19, A20 | A7, A13, A19, A20, A21, A27, B48, B86, B87 |
| GD106 | AI budget and building through the game-theory evaluator | AI2 | A27, B94 |
| GD107 | Events and history: JSON trigger rules, missing historical events, Ottoman event parity, annual review, 1917 scenario | TRG1, H6, A3/A9, B14, A17 | A3, A9, A17, B14, B101 |
| GD108 | Historical province count: wire the new provinces in three regions, 450-province scale test, Alexandria, Suez, Benghazi and Baku | HPW1–HPW3, HP2, A10 | A10, B47, B61 |
| GD109 | Presentation and "wow": eras, milestones, progress rings, causal breakdowns, newspaper, map ages by era, signature moments, adaptive music, portraits, opening, almanac, seasons, replay, motion polish, great-work pictures, old-book theme, dashboard parity | WOW1–WOW10, PROG1a, PROG1b, PROG2, CAUSE1, NEWS1, RPL1, FE27, A25, A18, A1/B5/B6 | A1, A18, A25, B30–B35, B37 |
| GD110 | Online and revenue (game stays fully offline): ads and purchases, cloud save, Historian, voice, profile and challenges, crash reports with consent | REV2, AIS3, AIS4, AIS5, PROG1c, CRASH1 | B40–B43 |
| GD111 | Release and platform: closed test (12 testers, 14 days), security baseline, iPhone build | RL7, SEC1 #96, IOS1 | B25 |
| GD112 | Quality and calibration on the Godot engine: conservation checks, balance guardrails, like-for-like calibration, Germany's timing, seed oddities, tag-free core, accessibility (colour-blind modes, 125% text), review of AI Studio's engine changes | QA2, BAL1, CA1, B13, CAL2, FX5, FE25, FE26, REV22 | B1, B13, A16 |

## 3. Every paused ticket

Count on 5 Dec 2026: 184 (165 issues, 19 pull requests). 155 go to a Godot ticket, 29 are for the owner to close. The owner approved closing them on 5 Dec 2026 ("close if needed"); they were closed with a comment pointing here.

| # | Kind | Ticket | Godot successor |
|---|---|---|---|
| #710 | issue | SAVE1: replayable bug saves with pass/fail checks | GD102 |
| #709 | issue | SCN1: one representative map scene, side-by-side review image and phone-check packet | GD4 |
| #702 | issue | CAN1: nightly regression canary on key numbers | GD102 |
| #701 | issue | CISKIP1: skip the century simulation when no engine file changed | GD102 |
| #689 | PR | NAVBUG1: Anchor fleet badges offshore | owner to close: JS fleet badge PR, redone in GD28 |
| #686 | PR | DETAIL1: Add lens cards and province details | owner to close: JS screen PR, redone in GD19 |
| #682 | issue | CLOCK1: remove End day and the Advance time sheet; pause choices move to Settings; clear… | GD101 |
| #680 | issue | FE1b: replace hard-coded colours in ui.css, ui3.css and modern.css with the design tokens | GD18 |
| #679 | issue | TAPBUG1: tap on ZUR fails at 150 px wide (fails on main too) | GD3 |
| #676 | issue | PHONE2: phone check on a Galaxy A56 with the new map gestures (owner) | GD5 |
| #671 | issue | LUNA1: owner starts the Luna and Sol agents on the first Ready for:codex tickets (#353 f… | owner to close: JS agent start-up, no JS tickets to run |
| #667 | PR | SPEED1 + DAY8: Add five speeds and pause to the day clock | owner to close: JS day-clock PR, redone in GD101 |
| #650 | issue | REV22: finish the review of AI Studio's 27 Nov engine changes | GD112 |
| #648 | issue | MAPTILT1: Gentle map tilt up close (option B), upright labels and pieces | GD4 |
| #644 | issue | FE13b: Painted relief up close, cross-fade with the atlas symbols | GD4 |
| #636 | issue | RPL1: Border replay, end-of-century page and branch save | GD109 |
| #635 | issue | TRG1: JSON trigger and action rules for decisions and events | GD107 |
| #634 | issue | PM1: Production methods unlocked by research | GD103 |
| #633 | issue | WM1: World-market import fallback and shortage floor | GD103 |
| #632 | issue | UIB1: data-bind and string-table binder for rebuilt screens | GD18 |
| #630 | issue | MAPID1: Province-ID texture map with Uint16 picker and context-lost recovery | GD3 |
| #624 | issue | FE29: Remove the old pages and jump bar once every view has its sheet; keep every done l… | owner to close: no old pages exist in Godot |
| #623 | issue | FE28: Performance pass on the A56: draw calls, atlas count, memory, fps overlay results | GD5 |
| #622 | issue | FE27: Motion and feedback: plate press 90 ms, sheet slide 180 ms, medallion glow, map fa… | GD109 |
| #621 | issue | FE26: Text scale 125% and automatic contrast check 4.5:1 | GD112 |
| #620 | issue | FE25: Colour-blind modes (three palettes plus hatching for hostile and occupied) | GD112 |
| #619 | issue | FE24: Title and loading screen: history line, newspaper, progress (B30, B34, B35) | GD24 |
| #618 | issue | FE23: Event card: engraving picture, text, two to three choices with effects shown befor… | GD23 |
| #617 | issue | FE22: Research sheet and tech list; Study map mode | GD20 |
| #616 | issue | FE21: Military sheet: theatres, armies, orders, recruitment; War map mode | GD21 |
| #615 | issue | FE20: Economy sheet: goods with trends, treasury chart, taxes; Trade map mode | GD20 |
| #614 | issue | FE19: Diplomacy sheet with war-risk dial and reasons (V3-3, NB2 #570) | GD21 |
| #613 | issue | FE18: Nation sheet: Summary, Budget, Aims tabs (V3-4) | GD19 |
| #612 | issue | FE17: Province sheet (V3-2) and province tooltip | GD19 |
| #609 | issue | FE14: Labels: curved nation names, province names only when they fit, collision, 200 ms… | GD4 |
| #608 | issue | FE13a: Far zoom paper atlas: drawn mountain, forest and river symbols, graticule, compas… | GD4 |
| #607 | issue | FE12: Borders: polylines precomputed from geometry; country borders heavy with an inner… | GD4 |
| #605 | issue | FE10: Alerts: one dispatch at a time ranked by severity, "+N" count, list on tap; a moda… | GD23 |
| #604 | issue | FE9: Tooltips and nested breakdowns: tap a number for its causes, tap an underlined term… | GD19 |
| #603 | issue | FE8: Lens system: rail button opens its sheet and sets the map mode; `map.setMode(name)`… | GD18 |
| #602 | issue | FE7: Shell: rail, top bar with 5 gauges, map viewport, sheet host (slides over, 180 ms),… | GD18 |
| #601 | issue | FE6: Component gallery (dev build only) and a layout test at 915x412 and 640x360 | GD18 |
| #600 | issue | FE5: UI kit: `ui_kit.js` and `ui_kit.css` with the 12 components of section 3, matching… | GD18 |
| #599 | issue | FE4: Icon build: export SVGs to `assets/icons/`, `tools/icons_build.mjs` makes a DOM spr… | GD18 |
| #592 | issue | UIPLAN1: carry out the frontend plan (FE0-FE29) with a Sonnet lead and Haiku/Sonnet agents | GD18 |
| #581 | PR | MAP1: Show PixiJS infrastructure detail by zoom | owner to close: PixiJS layer work, redone in GD3/GD4 |
| #579 | PR | PF1: Profile late-game months and add nightly timing checks | owner to close: PR measures the JS engine; GD17 sets the Godot speed check |
| #570 | issue | NB2: War warning meter: show when an AI is close to declaring war | GD21 |
| #569 | issue | AI2: AI budget and building through the evaluator | GD106 |
| #566 | issue | UNIT1: Show armies and fleets on the map with the new sprites | GD28 |
| #548 | PR | CA1: compare game and COW wars by category | GD112 |
| #535 | issue | PL6: organize engine and browser test suites under tests/ | owner to close: JS test folder layout; C# tests live in sim/LongCentury.Tests |
| #533 | issue | [ticket] PL8: record Galaxy A56 gameplay performance baseline | GD5 |
| #524 | issue | QA4: publish weekly stress results as a release download | GD102 |
| #504 | issue | RL7: Closed test with at least 12 testers for 14 continuous days | GD111 |
| #503 | issue | MAP6: Map texture and GPU memory budget | GD3 |
| #502 | issue | SV7: Native save backup ring (survives WebView storage eviction) | GD25 |
| #500 | issue | AND9: Play target API 36, edge-to-edge safe areas, predictive back | GD27 |
| #497 | issue | Track Phase 3 technology, trade and diplomacy | GD105 |
| #496 | issue | Verify landscape-only behavior and plan coverage | GD18 |
| #495 | issue | Carry Phase 1 economic systems into the approved roadmap | GD103 |
| #494 | issue | Audit regional and national great-project coverage | GD103 |
| #493 | issue | Track Phase 4 warfare and mobilization | GD105 |
| #492 | issue | Track Phase 2 politics and institutions under Wave 3B | GD104 |
| #484 | PR | VM1: render the Atlas from a transferable simulation summary | owner to close: JS map summary contract; the Godot bridge is CampaignView (GD17) |
| #480 | issue | [ticket] vm1-map-summary: map summary contract | owner to close: JS map summary contract; the Godot bridge is CampaignView (GD17) |
| #461 | PR | Bump android-actions/setup-android from 3 to 4 | owner to close: JS CI action bump; GD1 pins current versions |
| #460 | PR | Bump actions/setup-java from 4 to 6 | owner to close: JS CI action bump; GD1 pins current versions |
| #455 | PR | Use a persistent signing key for Android debug builds | owner to close: JS debug signing, redone in GD27 |
| #449 | issue | Record owner CI expansion request #416 in the feature ledger | GD102 |
| #448 | PR | Keep arm64 parity aligned with the Vite campaign build | owner to close: Vite build parity, no Vite in Godot |
| #447 | issue | XT2 follow-up: use Vite campaign bundle after the build migration | owner to close: Vite build parity, no Vite in Godot |
| #446 | PR | XT15: publish nightly and weekly CI trends on Pages | owner to close: JS CI workflow PR, redone in GD102 |
| #445 | PR | XT14: rehearse a signed Android upgrade weekly | owner to close: JS CI workflow PR, redone in GD102 |
| #444 | PR | XT13: add CodeQL, dependency review and redacted PR secret scan | owner to close: JS CI workflow PR, redone in GD102 |
| #443 | PR | XT12: capture browser heap at 0, 30 and 60 minutes | owner to close: JS CI workflow PR, redone in GD102 |
| #442 | PR | XT11: report engine mutation results by file | owner to close: JS CI workflow PR, redone in GD102 |
| #441 | PR | XT10: verify truncated, edited and legacy save imports | owner to close: tests old-save import, which Godot drops (B123) |
| #440 | PR | XT9: retry failing scheduled engine tests and record flakes | owner to close: JS CI workflow PR, redone in GD102 |
| #439 | PR | XT8: bisect reproduced nightly campaign crashes | owner to close: JS CI workflow PR, redone in GD102 |
| #431 | issue | XT15: GitHub Pages nightly and weekly trends | GD102 |
| #430 | issue | XT14: Weekly signed APK upgrade rehearsal | GD102 |
| #429 | issue | XT13: PR code scanning, secret detection and dependency review | GD102 |
| #428 | issue | XT12: Browser soak heap snapshots and growth gate | GD102 |
| #427 | issue | XT11: Weekly engine mutation results by file | GD102 |
| #426 | issue | XT10: Nightly corrupt and older save coverage | owner to close: no old saves in Godot (B123) |
| #425 | issue | XT9: Retry failing tests and deduplicate flaky tickets | GD102 |
| #424 | issue | XT8: Bisect newly reproduced nightly crashes | GD102 |
| #413 | issue | M0 and M1 streamlined: work order for Codex (30 Nov) | owner to close: JS work order for M0/M1, replaced by GODOT_PLAN phases |
| #393 | issue | PF3: Merge equivalent small population cohorts if PF2 misses the expansion target | GD17 |
| #391 | issue | PF2: Reduce late-game economy and population processing costs | GD17 |
| #379 | issue | NAVBUG1: fleet badge sits on a land province, not at sea | GD28 |
| #378 | issue | DETAIL1: province and nation details: show what matters on tap, more on Details | GD19 |
| #377 | issue | SPEED1: game speed 1-5 plus pause for the day clock | GD101 |
| #376 | issue | BUILD2: a new build menu that is simple and efficient (design first, owner approves) | GD22 |
| #374 | issue | MAPLOOK1: province shapes and borders look drawn, with terrain shading (not cartoon poly… | GD4 |
| #368 | issue | KEY1: sign every Android test build with the same key, so updates install over the old app | GD27 |
| #360 | issue | CAL2: check seed-7 oddities across the stress seeds (analysis only) | GD112 |
| #358 | issue | SEC1: check text fields when a save file is loaded | GD25 |
| #353 | issue | SAVEMIG1: old saves keep working when the map grows from 184 to about 400 provinces | owner to close: no old saves in Godot (B123) |
| #350 | issue | MAPPERF2: test antialias and resolution settings for the PixiJS map on the A56 | GD5 |
| #320 | issue | B66: owner checks the M0 mobile fixes on the Galaxy A56 (landscape) | owner to close: M0 JS phone check; GD5 replaces it |
| #319 | issue | A20: test the Ottoman land invasion path from Jerusalem to Egypt, Libya and Greece | GD105 |
| #290 | issue | QOL-M2a: confirmation pop-up for costly or irreversible orders | GD18 |
| #289 | issue | QOL-M1d: staged orders and 1-tap Undo before End day | GD101 |
| #253 | issue | ENG1: evaluate latest Godot, Summer Engine, Unity and Rust/WASM (fallback engine decision) | owner to close: engine decision made (Godot, B122) |
| #229 | issue | IOS1: iPhone build on GitHub macOS runners (1.1, owner decision) | GD111 |
| #227 | issue | LAND6: tablets and foldables use the rail and side panel; 1440p test sizes | GD18 |
| #196 | issue | WOW10: seasons, weather and Your Long Century chronicle | GD109 |
| #195 | issue | WOW9: the Almanac (encyclopedia of provinces, people and events) | GD109 |
| #194 | issue | WOW8: touch, motion and haptics polish | GD109 |
| #193 | issue | WOW7: the first five minutes (scripted opening) | GD109 |
| #192 | issue | WOW6: portraits and people for the hero nations (cosmetic in 1.0) | GD109 |
| #191 | issue | WOW5: history against you (ghost map, century ledger, newspaper verdicts) | GD109 |
| #190 | issue | WOW4: score and sound set for 1.0 (12 tracks, 5 nation themes, 10 stingers, period effec… | GD109 |
| #189 | issue | WOW3: adaptive music engine (era x region x mood, stingers) | GD109 |
| #188 | issue | WOW2: signature moments framework (ten scenes) | GD109 |
| #187 | issue | WOW1: the map ages by era (engraving, lithograph, chromolithograph, modernist) | GD109 |
| #176 | issue | HPW3: wire new provinces, rest of the world | GD108 |
| #175 | issue | HPW2: wire new provinces, South Asia and North America | GD108 |
| #174 | issue | HPW1: wire new provinces, Europe and the Ottoman Empire | GD108 |
| #170 | issue | PL4: province ids as data (required for the historical province count) | GD6 |
| #163 | issue | CRASH1: crash reports from testers (with consent, offline-safe) | GD110 |
| #149 | issue | SEA1: sea areas (sea zones) for fleets, trade and blockades | GD105 |
| #148 | issue | HP2: scale test at 450 provinces (target about 400) | GD108 |
| #140 | issue | PROG1c: player profile, unlocks and online challenges | GD110 |
| #139 | issue | PROG1b: national milestones and the beat-history score | GD109 |
| #136 | issue | MAP5: easy, enjoyable theatre controls on the map | GD21 |
| #134 | issue | REV2: ads and in-app purchases in the Android app | GD110 |
| #129 | issue | AIS5: cloud save backup and sign-in (Firebase) | GD110 |
| #128 | issue | AIS4: voice minister and voice orders (after AIS3) | GD110 |
| #127 | issue | AIS3: design an "Ask the Historian" adviser (online) | GD110 |
| #124 | issue | BAL1: balance guardrails against death spirals | GD112 |
| #123 | issue | SOC2: strata, standard of living, interest groups, legitimacy, laws | GD104 |
| #122 | issue | CAUSE1: causal breakdown on every key number | GD109 |
| #121 | issue | PROG2: progress indicators everywhere something grows | GD109 |
| #120 | issue | PROG1a: eras that change the campaign (1836-1936) | GD109 |
| #119 | issue | NEWS1: the newspaper | GD109 |
| #118 | issue | LOAD1: loading screen with history, quotes and facts | GD24 |
| #117 | issue | MAP4: fronts, occupation and canals on the map | GD28 |
| #116 | issue | MAP3: buildings and infrastructure appear on the map | GD28 |
| #115 | issue | MAP2: armies and fleets move on the map | GD28 |
| #114 | issue | MAP1: PixiJS map renderer with layers and level of detail | GD3 |
| #113 | issue | DAY9: remove the month counter, rebalance, 4 ms per day | GD101 |
| #112 | issue | DAY8: date controller and month progress bar | GD101 |
| #111 | issue | DAY7: research, diplomacy, events and AI on the daily clock | GD101 |
| #110 | issue | DAY6: pops, society and politics on the daily clock | GD101 |
| #109 | issue | DAY5: economy on the daily clock | GD101 |
| #108 | issue | DAY4: construction on the daily clock | GD101 |
| #107 | issue | DAY3: movement and war on the daily clock | GD101 |
| #106 | issue | DAY2: scheduler for daily, staggered and smoothed systems | GD101 |
| #105 | issue | DAY1: day clock and End Day button replacing End Month | GD101 |
| #102 | issue | PF1: find what makes late-game months slow | GD17 |
| #101 | issue | FX5: remove nation tags from core rules | GD112 |
| #97 | issue | QA2: conservation checks for goods, money and people | GD112 |
| #96 | issue | SEC1: security baseline for a commercial app | GD111 |
| #91 | issue | AND7: run the month in a background worker | GD17 |
| #85 | issue | A11: first tap selects the province at 380 px | GD3 |
| #84 | issue | A10: map provinces for Alexandria, Suez, Benghazi and Baku | GD108 |
| #83 | issue | A3/A9: Ottoman game parity audit at event level (needs ottoman1911.html in repo) | GD107 |
| #76 | issue | A19: battle results swing too widely between seeds | GD105 |
| #75 | issue | B1: recruitment through execCommand; check that a started fort is charged | GD17 |
| #70 | issue | B8: more buildings and great works | GD103 |
| #69 | issue | A1/B5/B6: comprehensive dashboard and page parity with Devlet-i Aliyye | GD109 |
| #68 | issue | A27/A30: deterrence, coalitions, crises and score against history | GD105 |
| #67 | issue | A14: modernisation for navy, education and constitution | GD104 |
| #66 | issue | A24: renovate and restore great works | GD103 |
| #65 | issue | A23: taxes by category with sector effects | GD103 |
| #64 | issue | A5: oil wells as a buildable province building | GD103 |
| #61 | issue | B14 annual review: compare player choices with the minister’s advice | GD107 |
| #56 | issue | H6: build the missing historical events from scratch (DeepSeek files set aside) | GD107 |
| #54 | issue | B15: wool has no consumer (no early buyer before 1860) | GD103 |
| #49 | issue | B13: Germany forms 1868-69 on seeds 7 and 11 (history: 1871) | GD112 |
| #47 | issue | A7: ship refit design first, then bulk refit order | GD105 |
| #46 | issue | A29 Resource deposits in three levels | GD103 |
| #45 | issue | A28 Trade page with treaties, boycotts and tariffs | GD103 |
| #43 | issue | A25 Great work and city background pictures | GD109 |
| #42 | issue | A21 Shipyards and unique ships (design first) | GD105 |
| #41 | issue | A18 Liquid-glass old-book look (design first) | GD109 |
| #40 | issue | A17 Sykes-Picot alternate scenario through WWII (design) | GD107 |
| #39 | issue | A13 Improve naval training and quality | GD105 |
| #8 | issue | SV2: save epoch 2 (drop old-save code, refuse older saves) | owner to close: no old saves in Godot (B123) |
| #6 | issue | CA1: like-for-like calibration (wars by kind, states destroyed by cause, India apart) | GD112 |
| #5 | issue | FD2 (F0): freight by route length, not per crossing | GD103 |
