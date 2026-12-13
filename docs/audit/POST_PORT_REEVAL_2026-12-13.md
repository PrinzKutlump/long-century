# Paused port-first tickets: post-port re-evaluation (13 Dec 2026)

Ledger B285. Source: ticket text of all 195 open `paused:port-first` issues (read 13 Dec 2026), the Godot ticket map (docs/GODOT_TICKET_MAP.md, 5 Dec), the port ticket states (#733 to #763), and the overnight plan (docs/PLAN_NIGHT_CHAINS.md, PR #1355).

**Proposals only.** No ticket is edited, closed, relabelled or unfrozen by this file. Every `paused:port-first` label stays until the owner lifts it.

## Where the port stands (checked 13 Dec)

- Open port tickets: #762 GD29 parity audit, #738 GD5 phone test of the map, #763 GD30 full phone test and switch, #1322 NG4 new game from C# month 0, #1274 speed follow-up.
- Closed: GD1 to GD4, GD6 to GD28 and GD31 (#733 to #737, #739 to #761).

## Counts (195 tickets, one verdict each)

| Verdict group | Count | Meaning |
|---|---|---|
| needed | 71 | Still needed after the port. Each needs a Godot rewrite and usually an owner yes if it changes play. |
| superseded | 44 | Covered by a merged Godot port ticket. Close after #762 confirms. Some wait on a follow-up (#1274, #1322, #738). |
| parked | 46 | Post-1.0, art, online or release work. Not in the 1.0 code path. |
| not needed | 22 | JS-only, retired tool, or process/tracker. Close. |
| owner or hold | 12 | Needs an owner decision, or waits on a named open ticket (DP2 #1295). |
| other | 0 | Other. |

## Needs a re-evaluation by the owner or planner

1. **Daily clock (#105 to #113, #377, #289, #1010).** The port is a monthly sim. The DAY series re-architects the whole sim, changes every pacing number and the seed-7 hash. Decide once: keep the monthly sim and drop DAY1 to DAY9, or do the change as one owner-approved project after the port.
2. **Design-first items (#40, #41, #376, #378, #816, #917).** Each needs a short owner-approved design before any Godot work.
3. **Post-1.0 scope (naval #39, #42, #47, #149, #379, #564, #1013; tablets #227; iOS #229; tilt #648).** Owner decided naval and tilt are post-1.0 (11 Dec). Confirm the rest as "not in 1.0" so they can be closed.
4. **Presentation scope (#119 to #122, #139, #187 to #196, #43, #622, #636).** Phase 0 must say which of these are in 1.0. Most of them probably are not.
5. **Events and content (#56, #83, #68, #635).** Events move to JSON trigger rules (#635). The Devlet-i Aliyye artifact export (owner step) is needed for #83.
6. **Workflow permission (#424, #425, #427, #429, #430, #431, #524, #701, #702, #507, #705).** The bot cannot edit `.github/workflows` (#1232). Owner grants permission or does these by hand.
7. **Online, secret and revenue (#127 to #129, #133 to #135, #140, #163, #704).** Each needs an owner decision; the offline rule stays.
8. **Owner-only closes (#320, #1060, #1025 confirmation).** Owner closes or confirms.
9. **Tickets the planner can close now, no owner decision needed:** #69, #166, #346, #492, #493, #495, #497, #499, #573 (owner digest, automations off), #650, #680, #709, #901 (DeepSeek retired), #299 if art is dropped.

## Table

Verdict codes: YES = still needed; YES-CHAIN = chain in PLAN_NIGHT_CHAINS.md; YES-REWRITE = rewrite for Godot; RE-EVAL = needs one owner decision for a group; SUP = superseded by a port ticket; SUP-OPEN = wait for #1274 or #1322; SUP-PHONE = close after the GD5 phone test; HOLD = waits on another open ticket; POST-1.0 / PARKED / ART = not in 1.0 path; NO-JS = JS-only, close; NO-1.0 = not in 1.0; PROCESS / TRACKER = not game work.

| # | Ticket | Verdict | Needed after the port? What it needs | How to rewrite for Godot (acceptance and parity notes) | Flag |
|---|---|---|---|---|---|
| #5 | FD2 (F0): freight by route length, not per crossing | YES-CHAIN | Owner yes: changes results. Needs DIY freight data (MAP_PROVINCES_PLAN s5). | C# freight by route length in sim/ econ; GDScript shows it on the trade sheet. Acceptance: parity diff, new seed-7 hash stated, calibration band. | owner |
| #11 | WD5a: fetch HYDE 3.2 in CI, population by admin-1 for 1830–1900 | YES-DATA | HYDE licence and the 415-province shapes first (data/hyde/License.txt). Not CC0 unless checked. | Tool writes population per province into data/export JSON; no JS. Acceptance: licence line in CREDITS.md; coverage check. | planner |
| #26 | art/M2a: Natural Earth province crosswalk candidates | SUPERSEDED | Replaced by the real-geography pipeline (GIS2, #854). | Close when #854 merges. No Godot work of its own. | planner |
| #39 | A13 Improve naval training and quality | POST-1.0 | Naval, post-1.0 (owner 11 Dec). | Park. Later: C# naval module plus GDScript fleet UI. | owner |
| #40 | A17 Sykes-Picot alternate scenario through WWII (design) | OWNER-DESIGN | Design first (A17). Alternate scenario; owner must pick the story. | C# scenario data in sim/; needs an owner-approved design note first. | owner |
| #41 | A18 Liquid-glass old-book look (design first) | ART-DESIGN | Design first (A18). Godot UI already exists (GD18 theme). | Would be a Godot Theme resource (.tres), not CSS. Owner approves look first. | owner |
| #42 | A21 Shipyards and unique ships (design first) | POST-1.0 | Shipyards and unique ships, naval, post-1.0. | Park with #39. | owner |
| #43 | A25 Great work and city background pictures | POST-1.0 | Art pictures for great works and cities; presentation after 1.0. | Godot TextureRect in sheets; assets with licence in ASSETS.md. | owner |
| #45 | A28 Trade page with treaties, boycotts and tariffs | YES-CHAIN | Owner yes per tariff rule (changes results). Needs GD20 trade sheet (merged). | C# trade rules; GDScript trade page (GD20 sheet). Parity diff on every change. | owner |
| #46 | A29 Resource deposits in three levels | YES-CHAIN | Owner yes (changes results). Feeds A5 oil and B15 wool. | C# deposits in province data; export via GD6 JSON. Parity diff. | owner |
| #47 | A7: ship refit design first, then bulk refit order | POST-1.0 | Ship refit, naval, post-1.0. | Park with #39. | owner |
| #49 | B13: Germany forms 1868-69 on seeds 7 and 11 (history: 1871) | YES-VERIFY | Seed-7 bug (Germany forms 1868). Fix changes numbers, so owner yes. | C# unify() in politics; test seed 7 and 11 against history 1871. Lockstep parity diff. | owner |
| #54 | B15: wool has no consumer (no early buyer before 1860) | YES-CHAIN | Owner yes (changes results). Wool has no consumer. | C# RECIPE/NEEDS data in data/export; parity diff. | owner |
| #56 | H6: build the missing historical events from scratch (DeepSeek files s | YES-CHAIN | Events from scratch (owner 25 Nov). Needs TRG1 (#635) design first. | Write events as JSON trigger rules (see #635) evaluated in C#. Content review by owner. | owner |
| #61 | B14 annual review: compare player choices with the minister’s advice | YES-CHAIN | Owner yes (review of player choices vs minister advice). | C# decision log saved in GD25 format; GDScript review sheet. | owner |
| #64 | A5: oil wells as a buildable province building | YES-CHAIN | Owner yes. Needs A29 deposits (#46). | C# oil well building in build module; AI rule same for all nations. | owner |
| #65 | A23: taxes by category with sector effects | YES-CHAIN | Owner yes (taxes change income). | C# tax split by category in econ; GDScript tax sheet. | owner |
| #66 | A24: renovate and restore great works | YES-CHAIN | Owner yes (great works decay and restore). | C# great works state; restore order through ExecCommand. | owner |
| #67 | A14: modernisation for navy, education and constitution | YES-CHAIN | Owner yes (modernisation programmes). | C# modern module data; no nation tags. | owner |
| #68 | A27/A30: deterrence, coalitions, crises and score against history | YES-CHAIN | Game theory payoff tables (owner rule). Owner yes. | C# diplo payoffs; reason text shown in GDScript. | owner |
| #69 | A1/B5/B6: comprehensive dashboard and page parity with Devlet-i Aliyye | NO-JS | JS-only dashboard parity with Devlet-i Aliyye. Not a 1.0 need. | Close. A new Godot dashboard, if wanted, is a fresh ticket. | planner |
| #70 | B8: more buildings and great works | YES-CHAIN | Owner yes per batch of 5 buildings (changes results). | C# BLD data; no JS. | owner |
| #75 | B1: recruitment through execCommand; check that a started fort is char | SUP-VERIFY | GD17 ExecCommand port covers one path; check fort order bug. | Lockstep test in C# that player and AI recruit through one ExecCommand. | planner |
| #76 | A19: battle results swing too widely between seeds | YES-VERIFY | Battle variance (A19). Number-changing, so owner yes. | C# theatre combat rng terms; test 5 seeds. | owner |
| #83 | A3/A9: Ottoman game parity audit at event level (needs ottoman1911.htm | YES-REWRITE | JS answer key. Needs Devlet-i Aliyye artifact export (owner step). | Rewrite as JSON trigger tests (see #635). Do not port JS line by line. | owner |
| #84 | A10: map provinces for Alexandria, Suez, Benghazi and Baku | YES-CHAIN | Needs owner approval of 415 shapes (after port). | Province rows in data/provinces CSV and export. | owner |
| #85 | A11: first tap selects the province at 380 px | SUPERSEDED | Tap picker in GD3 (#736 closed). JS tap probe at 380 px. | Close after GD5 (#738) phone tap test passes. | planner |
| #91 | AND7: run the month in a background worker | SUPERSEDED | Sim runs off the UI thread in C# (GD17 closed). | Close after #1274 speed check on A56. | planner |
| #93 | MED1: media pipeline for pictures, unit and building sprites | ART-PARKED | Media pipeline in JS (WebP, manifest, sprite sheets). | Godot import pipeline (.import files, size budget). Only if art is kept. | owner |
| #94 | MUS1: music of the era | ART-PARKED | Music choice (JS WebAudio synth). GD26 sound cues exist. | Godot AudioStreamPlayer; owner picks the music route. | owner |
| #95 | REL1: commercial release plan (Google Play) | POST-1.0-RELEASE | Google Play plan; still needed for release. | Godot Android export preset and AAB; owner decision on paid or free. | owner |
| #96 | SEC1: security baseline for a commercial app | YES-REWRITE | Security baseline. npm and CSP do not apply to Godot. | Check no network calls, NuGet audit, no secrets in repo. | planner |
| #97 | QA2: conservation checks for goods, money and people | YES-CHAIN | Conservation checks (report only, no hash change). | C# test project: goods, money, people sources and sinks. | planner |
| #101 | FX5: remove nation tags from core rules | YES-CHAIN | Nation tags in core rules (18 sites in JS). In C# check sim/ only. | grep sim/ for nation tags; hash identical except stated. | planner |
| #102 | PF1: find what makes late-game months slow | SUP-OPEN | Late-game speed. GD17 closed, #1274 speed still open. | Keep open until #1274 closes; measure month time in C#. | planner |
| #105 | DAY1: day clock and End Day button replacing End Month | YES-CHAIN-RE-EVAL | Daily clock. Port is monthly; this re-architects the sim. | Replace month loop in C# with day loop. Needs one owner decision for the whole DAY series. | owner |
| #106 | DAY2: scheduler for daily, staggered and smoothed systems | YES-CHAIN-RE-EVAL | Scheduler for daily systems (part of DAY series). | C# scheduler with fixed causal order; one rng. | owner |
| #107 | DAY3: movement and war on the daily clock | YES-CHAIN-RE-EVAL | Movement and war daily (part of DAY series). | C# daily movement; armies never jump. | owner |
| #108 | DAY4: construction on the daily clock | YES-CHAIN-RE-EVAL | Construction daily (part of DAY series). | C# daily progress; railway segments. | owner |
| #109 | DAY5: economy on the daily clock | YES-CHAIN-RE-EVAL | Economy daily (part of DAY series). Biggest pacing change. | C# staggered production; 4 ms per day budget on the A56. | owner |
| #110 | DAY6: pops, society and politics on the daily clock | YES-CHAIN-RE-EVAL | Pops daily (part of DAY series). | C# staggered growth and migration. | owner |
| #111 | DAY7: research, diplomacy, events and AI on the daily clock | YES-CHAIN-RE-EVAL | Research, diplomacy, events daily (part of DAY series). | C# hazards converted from monthly. | owner |
| #112 | DAY8: date controller and month progress bar | YES-CHAIN-RE-EVAL | Date controller and speeds 1-5 (part of DAY series). | GDScript date bar; pause and speed controls. | owner |
| #113 | DAY9: remove the month counter, rebalance, 4 ms per day | YES-CHAIN-RE-EVAL | Rebalance and budget at the end of DAY series. | Calibration re-run in C#; stress tier green. | owner |
| #114 | MAP1: PixiJS map renderer with layers and level of detail | SUPERSEDED | PixiJS renderer replaced by Godot map (GD3, GD4). | Close after GD5 phone test. | planner |
| #115 | MAP2: armies and fleets move on the map | SUPERSEDED | Armies move on the Godot map (GD28 closed). | Close after GD5. Movement rules come from DAY3 if kept. | planner |
| #116 | MAP3: buildings and infrastructure appear on the map | SUPERSEDED | Buildings on the Godot map (GD28 closed). | Close after GD5. | planner |
| #117 | MAP4: fronts, occupation and canals on the map | SUP-PARTIAL | Fronts, occupation, canals: GD28 covers some; canals not checked. | Verify in GDScript; owner check. | planner |
| #118 | LOAD1: loading screen with history, quotes and facts | SUPERSEDED | Loading screen (GD24 closed). Facts/quotes part is WOW9. | Close; facts part moves to #195. | planner |
| #119 | NEWS1: the newspaper | POST-1.0-SCOPE | Newspaper, presentation. Phase 0 must say if in 1.0. | C# news from sim events; GDScript page. | owner |
| #120 | PROG1a: eras that change the campaign (1836-1936) | POST-1.0-SCOPE | Eras, presentation. Phase 0 scope. | C# era flags; GDScript label. | owner |
| #121 | PROG2: progress indicators everywhere something grows | POST-1.0-SCOPE | Progress indicators, presentation. | GDScript bars and rings from sim values. | owner |
| #122 | CAUSE1: causal breakdown on every key number | POST-1.0-SCOPE | Causal breakdown. Sums must match the number. | C# causes ledger; GDScript tooltip. | owner |
| #123 | SOC2: strata, standard of living, interest groups, legitimacy, laws | YES-CHAIN | Owner yes (strata change results). | C# society module; no nation tags. | owner |
| #124 | BAL1: balance guardrails against death spirals | YES-CHAIN | Owner yes (changes numbers). Price band rules. | C# price limits; seed-7 hash stated. | owner |
| #127 | AIS3: design an "Ask the Historian" adviser (online) | PARKED-ONLINE | Online adviser. Offline rule applies. | Needs a network design; not in 1.0 scope yet. | owner |
| #128 | AIS4: voice minister and voice orders (after AIS3) | PARKED-ONLINE | Voice. Online. | Park. | owner |
| #129 | AIS5: cloud save backup and sign-in (Firebase) | PARKED-ONLINE | Cloud save (Firebase). Optional, online. | Godot save to user:// first (GD25); cloud later. | owner |
| #130 | AIS6: AI art pipeline (style guide, backgrounds, event pictures, portr | ART-PARKED | AI art pipeline. | Only if art is kept; Godot imports. | owner |
| #131 | AIS7: AI music for each era (Lyria) | ART-PARKED | AI music per era. | Park with #94. | owner |
| #132 | AIS8: AI video for the intro and event cinematics | ART-PARKED | AI video intro. | Park. | owner |
| #133 | REV1: revenue design (ads, purchases) for the owner | YES-RELEASE | Revenue design (ads, purchases). Owner decision. | No code. Owner picks options. | owner |
| #134 | REV2: ads and in-app purchases in the Android app | YES-RELEASE | Ads and purchases; must not break offline play. | Godot AdMob plugin; offline test on A56. | owner |
| #135 | REV3: consent screen, privacy policy and Play forms | YES-RELEASE | Consent and privacy screen for Play. | Godot plugin consent; privacy page. | owner |
| #136 | MAP5: easy, enjoyable theatre controls on the map | HOLD | Theatre controls. Waits for diplomacy buttons (DP2 #1295). | GD21 has theatre; keep open until DP2 merges. | planner |
| #139 | PROG1b: national milestones and the beat-history score | POST-1.0-SCOPE | Milestones, presentation. Phase 0 scope. | C# milestone flags; GDScript toast. | owner |
| #140 | PROG1c: player profile, unlocks and online challenges | PARKED-ONLINE | Player profile and online challenges. | Park. | owner |
| #148 | HP2: scale test at 450 provinces (target about 400) | YES-CHAIN | 450-province scale test. Needs 415 approved. | C# speed test on A56 via GD5 method. | owner |
| #149 | SEA1: sea areas (sea zones) for fleets, trade and blockades | POST-1.0 | Sea zones, naval, post-1.0. | Park. | owner |
| #163 | CRASH1: crash reports from testers (with consent, offline-safe) | YES-RELEASE | Crash reports with consent; offline-safe. | Godot crash log to user:// with opt-in upload later. | owner |
| #164 | STORE1: Play store listing, screenshots, trailer | YES-RELEASE | Store listing and screenshots (Phase 9). | Godot export screenshots; owner writes copy. | owner |
| #165 | TEST1: closed test kit (recruitment, feedback form, 14-day checklist) | YES-RELEASE | Closed test kit (process; 12 testers, 14 days). | No code; owner runs test. | owner |
| #166 | REVIEW: weekly plan review (Claude, once a week) | PROCESS | Weekly plan review. Habit, not a ticket. | Close; the post-port plan replaces it. | planner |
| #170 | PL4: province ids as data (required for the historical province count) | SUPERSEDED | Province ids as data (GD6 export, GD8 C# state). | Close after GD29 audit. | planner |
| #174 | HPW1: wire new provinces, Europe and the Ottoman Empire | YES-CHAIN | Needs owner approval of 415 shapes. | Wire data/provinces CSV into Godot export. | owner |
| #175 | HPW2: wire new provinces, South Asia and North America | YES-CHAIN | Needs 415 approval. | Same as #174. | owner |
| #176 | HPW3: wire new provinces, rest of the world | YES-CHAIN | Needs 415 approval. | Same as #174. | owner |
| #187 | WOW1: the map ages by era (engraving, lithograph, chromolithograph, mo | POST-1.0-SCOPE | Map eras look. Presentation; Phase 0 scope. | Godot shader palette per era. | owner |
| #188 | WOW2: signature moments framework (ten scenes) | POST-1.0-SCOPE | Signature moments. Presentation. | GDScript scene player. | owner |
| #189 | WOW3: adaptive music engine (era x region x mood, stingers) | POST-1.0-SCOPE | Adaptive music. Presentation. | Godot audio buses; GD26 cues exist. | owner |
| #190 | WOW4: score and sound set for 1.0 (12 tracks, 5 nation themes, 10 stin | ART-PARKED | Score and sound set (asset work). | Owner picks music route. | owner |
| #191 | WOW5: history against you (ghost map, century ledger, newspaper verdic | POST-1.0-SCOPE | History against you. Needs border data (#252). | Godot overlay from export JSON. | owner |
| #192 | WOW6: portraits and people for the hero nations (cosmetic in 1.0) | ART-PARKED | Portraits. Cosmetic in 1.0 per plan. | Park. | owner |
| #193 | WOW7: the first five minutes (scripted opening) | POST-1.0-SCOPE | Scripted first five minutes. | GDScript scripted opening. | owner |
| #194 | WOW8: touch, motion and haptics polish | POST-1.0-SCOPE | Touch and haptics polish. | Godot Input.vibrate_handheld; Phase 0 scope. | owner |
| #195 | WOW9: the Almanac (encyclopedia of provinces, people and events) | POST-1.0-SCOPE | Almanac content (400 entries, licences). | Godot Resource files; content review. | owner |
| #196 | WOW10: seasons, weather and Your Long Century chronicle | POST-1.0-SCOPE | Seasons, weather, chronicle. | GDScript effects; C# dates. | owner |
| #227 | LAND6: tablets and foldables use the rail and side panel; 1440p test s | OWNER-DECIDE | Tablets and foldables; owner chose Android only for 1.0 (6 Dec). | Park, or close as not in 1.0. | owner |
| #229 | IOS1: iPhone build on GitHub macOS runners (1.1, owner decision) | NO-1.0 | iPhone. Android only for 1.0. | Close as not in 1.0 (owner to confirm). | owner |
| #252 | GEO2: build the real-history border files in CI and open a PR | YES-DATA | Real-history border files. Needed for #191. Cliopatria CC BY needs NOTICE. | Export JSON from tool, not CI download. | planner |
| #289 | QOL-M1d: staged orders and 1-tap Undo before End day | OWNER-RE-EVAL | Staged orders until End day. The daily clock may remove End day. | Decide with the DAY series (#105). | owner |
| #290 | QOL-M2a: confirmation pop-up for costly or irreversible orders | SUP-PARTIAL | Confirm dialog. Part of GD22/GD21 sheets. | GDScript confirm dialog; check in GD29. | planner |
| #299 | AQ2: phone test of the quality rule: one layered track and one layered | NO-JS | JS phone test of audio quality. | Close unless art and music are kept. Then a Godot test scene. | owner |
| #301 | AQ4: M2 backlog for richer music and pictures (queued, not started) | PARKED | Queued ideas (music, pictures). | Park. | owner |
| #319 | A20: test the Ottoman land invasion path from Jerusalem to Egypt, Liby | YES-REWRITE | Ottoman land path test (JS). | Rewrite as a C# test in sim tests; no JS. | planner |
| #320 | B66: owner checks the M0 mobile fixes on the Galaxy A56 (landscape) | OWNER-CLOSE | JS M0 phone check. Replaced by GD5. | Owner closes. | owner |
| #346 | MS1: milestones end on progress (gate met), not on dates | PROCESS | Milestones on progress (rule). Post-port plan v2 covers it. | Close with the plan update. | planner |
| #350 | MAPPERF2: test antialias and resolution settings for the PixiJS map on | SUP-PHONE | JS antialias test. Godot map covered by GD5. | Close after GD5. | planner |
| #358 | SEC1: check text fields when a save file is loaded | NO-JS | HTML escape in save strings. Godot labels are not HTML. | Close after GD25 checks names. | planner |
| #360 | CAL2: check seed-7 oddities across the stress seeds (analysis only) | YES-ANALYSIS | Seed-7 oddities: analysis of C# runs. | Run C# seeds; report only. | planner |
| #368 | KEY1: sign every Android test build with the same key, so updates inst | SUPERSEDED | Android signing key (GD27 closed). | Check the Godot export keystore is fixed. | planner |
| #374 | MAPLOOK1: province shapes and borders look drawn, with terrain shading | SUP-PARTIAL | Umbrella for look work. GD4 done; art parts open. | Close when FE12-13 close. | planner |
| #376 | BUILD2: a new build menu that is simple and efficient (design first, o | OWNER-DESIGN | New build menu. Design first, owner choice. | Godot build mode (GD22) changed; owner picks option. | owner |
| #377 | SPEED1: game speed 1-5 plus pause for the day clock | MERGE-INTO-112 | Speed 1-5 plus pause. Same as DAY8. | Fold into #112. | owner |
| #378 | DETAIL1: province and nation details: show what matters on tap, more o | OWNER-DESIGN | Details on tap. Owner must name the three facts per lens. | GDScript tooltips (GD19). | owner |
| #379 | NAVBUG1: fleet badge sits on a land province, not at sea | POST-1.0 | Fleet badge on land. Naval, SEA1. | Park with naval. | owner |
| #391 | PF2: Reduce late-game economy and population processing costs | SUP-OPEN | Late-game cost. GD17 closed, #1274 open. | Keep until #1274 closes. | planner |
| #393 | PF3: Merge equivalent small population cohorts if PF2 misses the expan | CONDITIONAL | Only if #391 misses the 90 ms target. | Keep parked; check on A56. | planner |
| #402 | IMGB1: trial batch of 12 pictures (Gemini, free route) | ART-PARKED | Trial batch of 12 pictures (Gemini). | Park; only if art is kept. | owner |
| #424 | XT8: Bisect newly reproduced nightly crashes | YES-CHAIN-CI | Auto-bisect nightly crash. Workflow file needs Workflows permission. | Use dotnet test; permission needed. | owner |
| #425 | XT9: Retry failing tests and deduplicate flaky tickets | YES-CHAIN-CI | Flaky retry for dotnet test. Workflow permission. | Rewrite for dotnet. | owner |
| #427 | XT11: Weekly engine mutation results by file | YES-CHAIN-CI | Mutation testing; C# tool (not JS). | Stryker.NET or similar, weekly. | owner |
| #428 | XT12: Browser soak heap snapshots and growth gate | REWRITE-CI | Browser heap soak. Browser-only. | Godot Android memory soak on the A56 instead. | owner |
| #429 | XT13: PR code scanning, secret detection and dependency review | YES-CHAIN-CI | Code scanning (CodeQL C#). Workflow permission. | Rewrite language list for C#. | owner |
| #430 | XT14: Weekly signed APK upgrade rehearsal | YES-CHAIN-CI | Signed APK upgrade rehearsal. Workflow permission. | Godot export; same signing key. | owner |
| #431 | XT15: GitHub Pages nightly and weekly trends | YES-CHAIN-CI | Trends page for C# metrics. | Rewrite metrics for dotnet and Godot. | owner |
| #492 | Track Phase 2 politics and institutions under Wave 3B | TRACKER | Phase 2 tracker. No work of its own. | Close with the post-port plan. | planner |
| #493 | Track Phase 4 warfare and mobilization | TRACKER | Phase 4 tracker. | Close. | planner |
| #494 | Audit regional and national great-project coverage | YES-AUDIT | Great projects audit (data). Part of hardening. | C# data audit; no JS. | planner |
| #495 | Carry Phase 1 economic systems into the approved roadmap | TRACKER | Phase 1 economy tracker. | Close after GD9 check. | planner |
| #496 | Verify landscape-only behavior and plan coverage | SUPERSEDED | Landscape check (GD18 layout test). | Close after GD29. | planner |
| #497 | Track Phase 3 technology, trade and diplomacy | TRACKER | Phase 3 tracker. | Close. | planner |
| #499 | [ticket] FIG1: track the Figma UI and UX design brief | NO-JS | Figma brief. Godot UI exists. | Close. | planner |
| #500 | AND9: Play target API 36, edge-to-edge safe areas, predictive back | SUPERSEDED | API 36 (GD27 closed). | Check Godot export target SDK. | planner |
| #502 | SV7: Native save backup ring (survives WebView storage eviction) | YES-REWRITE | Save backup ring (IndexedDB). Godot needs its own ring in user://. | Three generations; never overwrite good backup. | planner |
| #503 | MAP6: Map texture and GPU memory budget | SUP-PHONE | JS map memory probe. Godot ID picture 52 MB. | Re-check on A56 in GD5. | planner |
| #504 | RL7: Closed test with at least 12 testers for 14 continuous days | YES-RELEASE | Closed test, 12 testers, 14 days. Process. | Owner runs test. | owner |
| #506 | GIT1: Stop repository weight growing (raw data, screenshots) | YES-CHAIN | Repo weight. Owner approval for any history rewrite. | Size report; no code. | owner |
| #507 | CI1: Map every workflow to one of the four tiers | YES-CHAIN-CI | Workflow tiers table. Rewrite for dotnet and Godot. | Table in COORDINATION.md. | planner |
| #524 | QA4: publish weekly stress results as a release download | YES-CHAIN-CI | Weekly stress download. Rewrite for C# stress. | Workflow permission. | owner |
| #533 | [ticket] PL8: record Galaxy A56 gameplay performance baseline | SUP-PHONE | A56 baseline. JS tracker. | Close after GD5 with Godot numbers. | planner |
| #562 | BLN2: Terrain relief image for the map from free elevation data | ART-PARKED | Terrain relief (Blender). Needed by #644 later. | Godot relief texture import; owner look. | owner |
| #563 | BLN3: Land unit sprites: infantry, cavalry, artillery in three eras | ART-PARKED | Land unit sprites. | Godot sprites; owner art route. | owner |
| #564 | BLN4: Ship sprites: sail, ironclad, dreadnought, transport | ART-PARKED | Ship sprites. Naval. | Park with naval. | owner |
| #565 | BLN5: Building and railway art: factory, port, fort, station | ART-PARKED | Building art. | Owner art route. | owner |
| #566 | UNIT1: Show armies and fleets on the map with the new sprites | SUPERSEDED | Armies and fleets sprites (GD28 closed). Placeholders. | Close after GD5. | planner |
| #569 | AI2: AI budget and building through the evaluator | YES-CHAIN-GAME-THEORY | AI budget through evaluator (game theory rule). | C# AI budget; eight-seed comparison. | owner |
| #570 | NB2: War warning meter: show when an AI is close to declaring war | HOLD | War warning meter. Waits for DP2 #1295. | Keep open until DP2. | planner |
| #573 | AUTO3: Daily owner digest | NO-PROCESS | Daily digest. Automations are off. | Close. | owner |
| #592 | UIPLAN1: carry out the frontend plan (FE0-FE29) with a Sonnet lead and | SUPERSEDED | UI plan (GD18-24 closed). | Close after GD29 audit. | planner |
| #599 | FE4: Icon build: export SVGs to `assets/icons/`, `tools/icons_build.mj | SUPERSEDED | Icon build (GD18). | Godot atlas. | planner |
| #600 | FE5: UI kit: `ui_kit.js` and `ui_kit.css` with the 12 components of se | SUPERSEDED | UI kit (GD18 theme). | Godot Theme. | planner |
| #601 | FE6: Component gallery (dev build only) and a layout test at 915x412 a | SUP-PARTIAL | Component gallery, dev only. | Optional Godot scene. | planner |
| #602 | FE7: Shell: rail, top bar with 5 gauges, map viewport, sheet host (sli | SUPERSEDED | Shell (GD18 closed). | Close. | planner |
| #603 | FE8: Lens system: rail button opens its sheet and sets the map mode; ` | SUPERSEDED | Lens system (GD18). | Close. | planner |
| #604 | FE9: Tooltips and nested breakdowns: tap a number for its causes, tap  | SUPERSEDED | Tooltips (GD19). | Close. | planner |
| #605 | FE10: Alerts: one dispatch at a time ranked by severity, "+N" count, l | SUPERSEDED | Alerts (GD23). | Close. | planner |
| #607 | FE12: Borders: polylines precomputed from geometry; country borders he | SUPERSEDED | Borders (GD4). | Close after GD5. | planner |
| #608 | FE13a: Far zoom paper atlas: drawn mountain, forest and river symbols, | SUP-PARTIAL | Far-zoom atlas symbols. GD4 partial. | Check GD4 acceptance; art owner. | planner |
| #609 | FE14: Labels: curved nation names, province names only when they fit,  | SUP-PARTIAL | Labels (GD4). Curved names not checked. | Check GD4; owner look. | planner |
| #612 | FE17: Province sheet (V3-2) and province tooltip | SUPERSEDED | Province sheet (GD19). | Close. | planner |
| #613 | FE18: Nation sheet: Summary, Budget, Aims tabs (V3-4) | SUPERSEDED | Nation sheet (GD19). | Close. | planner |
| #614 | FE19: Diplomacy sheet with war-risk dial and reasons (V3-3, NB2 #570) | HOLD | Diplomacy sheet. Waits for DP2 #1295. | Keep open until DP2. | planner |
| #615 | FE20: Economy sheet: goods with trends, treasury chart, taxes; Trade m | SUPERSEDED | Economy sheet (GD20). | Close. | planner |
| #616 | FE21: Military sheet: theatres, armies, orders, recruitment; War map m | SUPERSEDED | Military sheet (GD21). | Close. | planner |
| #617 | FE22: Research sheet and tech list; Study map mode | SUPERSEDED | Research sheet (GD20). | Close. | planner |
| #618 | FE23: Event card: engraving picture, text, two to three choices with e | SUPERSEDED | Event card (GD23). | Close. | planner |
| #619 | FE24: Title and loading screen: history line, newspaper, progress (B30 | SUPERSEDED | Title and loading (GD24). | Close. | planner |
| #620 | FE25: Colour-blind modes (three palettes plus hatching for hostile and | YES-CHAIN-A11Y | Colour-blind modes. Owner check on phone. | Godot theme palettes and hatching. | owner |
| #621 | FE26: Text scale 125% and automatic contrast check 4.5:1 | YES-CHAIN-A11Y | Text scale and contrast. Owner check. | Godot theme scale. | owner |
| #622 | FE27: Motion and feedback: plate press 90 ms, sheet slide 180 ms, meda | POST-1.0-SCOPE | Motion and feedback polish. | Godot Tween. | owner |
| #623 | FE28: Performance pass on the A56: draw calls, atlas count, memory, fp | SUP-PHONE | A56 performance pass (JS). | Close after GD5. | planner |
| #630 | MAPID1: Province-ID texture map with Uint16 picker and context-lost re | SUPERSEDED | Province ID map (GD3 closed). | Close after GD5. | planner |
| #632 | UIB1: data-bind and string-table binder for rebuilt screens | SUP-PARTIAL | String table. Godot uses tr() and translation CSV. | Check GD18 translations. | planner |
| #633 | WM1: World-market import fallback and shortage floor | YES-CHAIN | Owner yes (changes results). | C# econ market floor. | owner |
| #634 | PM1: Production methods unlocked by research | YES-CHAIN | Owner yes (production methods). | C# data. | owner |
| #635 | TRG1: JSON trigger and action rules for decisions and events | YES-CHAIN-GAME-THEORY | JSON trigger rules. Needed by #56, #68, #83. | C# evaluator; data only. | owner |
| #636 | RPL1: Border replay, end-of-century page and branch save | POST-1.0-SCOPE | Border replay and branch save. | Godot replay from monthly changes. | owner |
| #644 | FE13b: Painted relief up close, cross-fade with the atlas symbols | HOLD | Painted relief, needs relief art (#562) and owner look. | Keep open. | owner |
| #648 | MAPTILT1: Gentle map tilt up close (option B), upright labels and piec | NO-1.0 | Map tilt. Post-1.0 (owner 11 Dec). | Close as not in 1.0 (owner confirm). | owner |
| #650 | REV22: finish the review of AI Studio's 27 Nov engine changes | PROCESS | Review of AI Studio changes (JS). | Close after owner confirms B22. | owner |
| #657 | WORKFLOW1: streamline the board and plans (second half of B109) | PROCESS | Board and plans streamlining. | Keep; rewrite for Godot board. | planner |
| #675 | BLN7: first real model through the Blender pipeline, rendered by CI (s | ART-PARKED | First ship model (Blender). | Park. | owner |
| #676 | PHONE2: phone check on a Galaxy A56 with the new map gestures (owner) | SUP-PHONE | Duplicate of GD5 phone test. | Close after GD5. | planner |
| #679 | TAPBUG1: tap on ZUR fails at 150 px wide (fails on main too) | SUPERSEDED | Tap bug (GD3 tap picker). | Close after GD5. | planner |
| #680 | FE1b: replace hard-coded colours in ui.css, ui3.css and modern.css wit | NO-JS | Hard-coded colours in CSS. Godot theme replaces it. | Close. | planner |
| #701 | CISKIP1: skip the century simulation when no engine file changed | YES-CHAIN-CI | Skip unchanged sims. Workflow permission. | Use C# hash. | owner |
| #702 | CAN1: nightly regression canary on key numbers | YES-CHAIN-CI | Nightly canary (C# seed 7). | Workflow permission. | owner |
| #704 | EVT2: start the worker on events, not on a clock | PARKED-SECRET | Event-driven worker needs repo secret. | Owner decision. | owner |
| #705 | MRG1: widen owner-approved merge to docs-only Haiku PRs | YES-CHAIN-POLICY | Docs-only merge rule; .github policy. | Owner decides. | owner |
| #709 | SCN1: one representative map scene, side-by-side review image and phon | NO-JS | Map scene review image (JS tools). | Godot screenshot tool later. | planner |
| #710 | SAVE1: replayable bug saves with pass/fail checks | YES-CHAIN | Replayable saves. Uses GD25 format. | C# replay tests. | planner |
| #792 | Make Figma art real 3D and rich, not flat engraved line art | ART-PARKED | Real 3D art direction. | Owner look; Godot. | owner |
| #815 | MAPED1: developer map editor in Godot (owner, state, export to CSV) | YES-CHAIN | Map editor (dev only). | Godot tool under tools/. | planner |
| #816 | STATE1: state layer (province, state, nation) with split states, desig | OWNER-DESIGN | State layer. Design first; owner approves. | C# state rules. | owner |
| #854 | GIS2b-c: Anchors checked and province shapes rebuilt on real geography | YES-CHAIN | Needs owner approval of shapes after port. | tools/real_geo.py output into Godot export. | owner |
| #862 | Map: 415 provinces, real-geography split (B143) | YES-CHAIN | 415 provinces, owner decision made 6 Dec. | Data and export. | owner |
| #901 | B147: Set up DeepSeek prompt for isolated tickets | NO-PROCESS | DeepSeek prompt. DeepSeek retired. | Close. | owner |
| #917 | Colonization remainder (GD32, GD34-GD38): B146 holder | OWNER-DESIGN | Colonization remainder. Owner decides each sub-ticket. | C# colonization after GD17. | owner |
| #1008 | FIG4: Check Figma screens against the UI philosophy (B97) | NO-JS | Figma screen check. | Close or Godot screenshot review. | planner |
| #1009 | FIG5: Refine Figma buttons and menus, add soul (B98) | ART-PARKED | Figma buttons refine. | Owner art. | owner |
| #1010 | CLOCK1b: Finish clock clean-up, remove End day and month leftovers (B1 | NO-JS | CLOCK1b JS leftovers. Replaced by DAY series. | Close with DAY decision. | owner |
| #1013 | NAVAL1: Naval units in Godot, post-1.0 (owner decision 11 Dec) | POST-1.0 | Naval, post-1.0. | Park. | owner |
| #1025 | Confirm unattended worker safety (B151) | PROCESS | Unattended worker safety (OpenCode). | Owner confirms; needed before overnight chains. | owner |
| #1060 | Keep the port-first freeze until the Godot port completes | PROCESS | Port freeze. Lifted by owner after port. | Close when owner lifts freeze. | owner |

## Limits of this review

- Judged from the ticket text and the 5 Dec Godot map. Nothing was checked in the C# code or on a phone.
- "Superseded" means the Godot port ticket is closed. Whether the feature is really in Godot is what the GD29 parity audit (#762) must prove.
- Chains and gates follow PLAN_NIGHT_CHAINS.md (PR #1355), which is not merged yet.
- No new Godot ticket bodies exist yet for GD101 to GD112. Each "Godot rewrite" line is a direction, not a final acceptance check.

