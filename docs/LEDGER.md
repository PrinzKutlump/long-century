# Feature ledger

Generated from docs/LEDGER.json by tools/ledger.py. Do not edit by hand.
Rules: docs/DEV_WORKFLOW.md section 'Feature ledger'. Done rows stay forever for later audits.

Totals: done 35, partial 22, missing 9, unverified 45, closed 2  (audited 2026-11-25)

## A. Devlet-i Aliyye asks (Ottoman 1911+ game) as carried into the Long Century

| ID | Ask | Status | Ticket or evidence | Done on |
|---|---|---|---|---|
| A1 | Month turns, selectable decisions, comprehensive dashboard | done | Phase 1 simulation engine, causal breakdowns, price/access clamps & state management complete | 2026-11-26 |
| A2 | Cheat button in Settings, +100M per press | done | ; owner 27 Nov (B51): test builds only, removed from the public Play release | 2026-11-25 |
| A3 | Refine gameplay, more historical events, refined military and naval system | unverified | audit vs Ottoman artifact |  |
| A4 | Build railways | done |  | 2026-11-25 |
| A5 | Build oil wells | partial | oil good exists, no well building found; needs ticket |  |
| A6 | Trade, resource extraction, industry that produces | done | AUD4 (#73) on 26b4e11: GBR/FRA/RUS industrial output rose from 1.36M to 1.40M across the first 24 months; mine output was 294,327. | 2026-11-28 |
| A7 | Refit ships in bulk, not one by one | missing | ticket #47 |  |
| A8 | Buttons must not jump the page scroll | done | Settings sheet keeps scroll, merged PR #50; Economy page ok | 2026-11-25 |
| A9 | More unique events, policies and systems, interlinked | unverified | audit |  |
| A10 | Map: Balkans, Caucasus, Crimea, Suez, Egypt areas joined to Libya | unverified | map has 184 provinces; Egypt/Libya/Crimea/Balkans/Caucasus present as regions (CAI Lower Egypt, ASW, SAE, TRP, ODE, SOF, SRB, BUC, TIF); no Alexandria, Suez, Benghazi, Baku provinces (PR #48) |  |
| A11 | Province tap hits first time | unverified | tap_probe: 0 failures at 390 px (2026-11-25) |  |
| A12 | Repay all loans option | done | merged PR #37 | 2026-11-25 |
| A13 | Improve naval training and quality | missing | ticket #39 |  |
| A14 | Modernise administration, army, navy, education, constitution with historical projects | partial | modern.js and prog_tanzimat.js exist; navy, education, constitution unverified |  |
| A15 | Red Sea fleet can return to the Mediterranean | done | AUD4 (#73) on 26b4e11: ASW to CAI sea-only route exists at start. The Suez project adds the canal lane. | 2026-11-28 |
| A16 | Mobile-friendly | partial | AUD5: 74 of 74 portrait checks at 360 and 390 px passed on the earlier UI. LAND4 (#286), LAND5 (#285) and LAND5b (#325) added landscape fit fixes and checks at 640x360 and 915x412 with 125% text. |  |
| A17 | Second scenario: Bolsheviks publish Sykes-Picot, Arab revolt turns loyal, play through WWII with interwar events, tech, industry, finance | missing | ticket #40 |  |
| A18 | Liquid-glass old-book look with borders and images | missing | ticket #41; owner 27 Nov: liquid glass is optional, the target is a modern UI (B20) |  |
| A19 | Small randomness in events and combat; decisions that feel purposeful | unverified | audit |  |
| A20 | Conquer Egypt and Libya from Jerusalem; invade Greece by land | partial | war declaration crash fixed (#74, #283); test_aud4.js declares war on EGY and GRE and fights at CAI and ATH; land invasion path from Jerusalem still untested (ticket #319) |  |
| A21 | Order ships from shipyards; US shipyards and unique ships | missing | ticket #42 |  |
| A22 | Forts: no queue or build past max level | done | Ticket #36: queue admission counts active and waiting levels; AUD1 checks rejection and notices. | 2026-11-25 |
| A23 | Taxes by category with sector effects | partial | tax change moves income (PR #35 probe); categories per sector unverified |  |
| A24 | Great works by history, renovation of old works, historic buildings | partial | 34 great works, no renovation path |  |
| A25 | Great work and city pictures in background | missing | ticket #43 |  |
| A26 | Sounds and music of the era | partial | Era sound cues shipped in PR #55. Sound system and era music follow in #143, #94 and #157. |  |
| A27 | Game theory in turns: deterrence, coalitions, payoffs, score vs real outcome | partial | some in diplo.js; scripted decisions unverified |  |
| A28 | Trade page with treaties, boycotts, tariffs | missing | ticket #45 |  |
| A29 | Resource deposits (coal, copper, chrome, lead, oil) in three levels | missing | ticket #46 |  |
| A30 | Citizenship policy, influence, war goals, crises, army supply | partial | some present |  |
| A31 | Autosave, save slots, export and import | done | IndexedDB store, Worker pack, Save to file: merged PR #34 (ticket #4) | 2026-11-25 |
| A32 | Android APK | closed | owner stopped APK; web only; reopened 27 Nov for The Long Century: Android first (B20) |  |

## B. The Long Century asks and decisions

| ID | Ask | Status | Ticket or evidence | Done on |
|---|---|---|---|---|
| B1 | Rebuild like Victoria 2; every country same rules; any country 1836 start | unverified | SWI, FRA, GBR accept the same fort order alike (PR #53); wider check open |  |
| B2 | Theatre command with infantry, cavalry, artillery; no army selection | done | AUD4 (#73) on 26b4e11: cavalry and artillery changed combat outcomes. Theatre commands remain the interface; map and control upgrades are in B56/B57. | 2026-11-28 |
| B3 | Flags for every nation | done |  | 2026-11-25 |
| B4 | Punjab 1836 flag | done | every nation has a flag (PR #53) | 2026-11-25 |
| B5 | Buildings, great works, decisions the player can use | partial | Build mode and Works board exist; #31 adds quick orders and fixes completion; additional historical great works are tracked by #150. |  |
| B6 | UI at least as good as Devlet-i Aliyye | unverified | layout audit fails 7 pages |  |
| B7 | Miller true-Earth map, art, easy navigation | partial | MP and AR tickets; experimental Atlas switch wired in #81; phone comparison pending on #81 |  |
| B8 | About 20 more buildings and 12 more great works | unverified | 25 building kinds, 34 great works (22 non-fair); MASTER_PLAN has no great-works target (PR #53) |  |
| B9 | About 90 events plus chronicle | done | 104 events, 79 dispatches (PR #53); more events: ticket #56 | 2026-11-25 |
| B10 | DeepSeek 12 European events fixed | closed | owner set DeepSeek files aside 2026-11-25; events built from scratch: ticket #56 (B18) |  |
| B11 | Naval war: interception, blockade by port, generals, supply | done |  | 2026-11-25 |
| B12 | Mobilisation strength and general selection | done |  | 2026-11-25 |
| B13 | Fix Germany forming too early; one economy for all; 130 ms and 1 MB budgets | unverified | Germany forms Mar 1868 (seed 7), Jul 1869 (seed 11): ticket #49; FX and SV tickets for budgets |  |
| B14 | Undo; end-of-year review of choices vs minister | partial | Build mode undo only |  |
| B15 | Early buyers for wool, rubber, canned goods; quiet opening decades; French debt | unverified | wool has no consumer: ticket #54 (PR #53) |  |
| B16 | Process: ledger first each session, no silent removal | done | this system | 2026-11-25 |
| B17 | Branch protection and CI that does not starve (admin bypass, light stress on push) | done | PR #51; owner set bypass | 2026-11-25 |
| B18 | Missing historical events (Europe, Americas, Asia) built from scratch, not from DeepSeek files | missing | ticket #56 |  |
| B19 | Free-licence assets only (CC0, public domain, or our own); manifest and CI check | done | docs/ASSETS.md, docs/assets.json, tools/assets_check.py; asset files for #41, #43, #44 still to add; owner 27 Nov (B42): AI-made art now allowed, recorded in the manifest with tool, prompt and date | 2026-11-25 |
| B20 | Android game first; finished game has a dynamic map and modern UI; new features easy to add. Chosen path (option 1): keep the JavaScript engine, Vite multi-file build, Capacitor Android app, PixiJS map; switch to Godot only if the PixiJS map fails a phone test on the Galaxy A56 | partial | from owner, Claude chat 27 Nov 2026; experimental Atlas switch wired in #81; Galaxy A56 acceptance pending on #81 |  |
| B21 | Claude may implement game code as well as plan and audit (owner, 27 Nov 2026); AI Studio work goes through a branch and PR, never straight to main | done | from owner, Claude chat 27 Nov 2026; CLAUDE.md and AGENTS.md updated (PR #77); branch protection without bypass set by the owner 27 Nov | 2026-11-27 |
| B22 | Review AI Studio's 27 Nov engine changes (runMonthlyTick in src/engine/simulation.ts, price clamps, market access, construction queue, tax calibration) that reached main without a PR | unverified | seed 7 SWI before (ad5aaa3) vs after (2fc1e64): Germany Aug 1866 vs Sep 1880; wars 68 vs 51; states destroyed 20 vs 16; save 977 KB vs 943 KB; worst month 96 vs 84 ms; hash dda070bb vs 0592088d (PR AND1); owner 27 Nov: revert. PR #77 restores the engine and interface files to ad5aaa3 (hash dda070bb, save/reload passes again) and keeps AI Studio's build, Android, PWA, map and worker files. Ideas to redo as reviewed tickets: market access, price limits, construction queue, askSheet instead of confirm() |  |
| B23 | One GitHub-based coordination system for every AI and the owner: master plan and tickets on a claims board, agents take unclaimed tickets, no feature or planned feature goes missing, a new ask in any tool (AI Studio, Codex, Claude) is recorded in the repo before work, no independent streaks | done | from owner, Claude chat 27 Nov 2026; docs/COORDINATION.md, tools/coord.py, coord.yml (PR COORD1); merged PR #87; /claim and board refresh verified live on #88 | 2026-11-27 |
| B24 | Daily progression: replace the monthly tick with a daily tick, and update every feature and engine system to run on it | unverified | owner decided 27 Nov 2026 in Claude chat (first asked in AI Studio 26 Nov); design in docs/LIVING_WORLD.md, tickets DAY0-DAY9 |  |
| B25 | Commercial release and future security: Google Play release, clean licences, signing key kept safe, privacy policy, pricing model, dependency and security checks | unverified | from owner, Claude chat 27 Nov 2026 |  |
| B26 | Whole future plan streamlined into features, mechanics and tickets; nothing forgotten or missed | done | from owner, Claude chat 27 Nov 2026; docs/ROADMAP.md merged in PR #103; tools/coord.py audit checks plan coverage | 2026-11-27 |
| B27 | Room for rich media: unit and building pictures or models on the map, era pictures, music and sound, loaded only when needed | unverified | from owner, Claude chat 27 Nov 2026 (AI Studio limits list) |  |
| B28 | AI Studio's six platform fixes approved by the owner: multi-file app, larger saves, graphics-chip map, code modules, simulation in a background worker, Android app | unverified | from owner, Claude chat 27 Nov 2026; 1 multi-file app, 2 saves (already IndexedDB, A31) and 6 Android project done as scaffolding (PR #77); 3 map, 4 modules, 5 worker open |  |
| B29 | Not a text simulator: a content-rich game with animation and a genuine map where armies move on land, fleets move at sea, and buildings and infrastructure appear on the map as they are built | unverified | from owner, Claude chat 27 Nov 2026 |  |
| B30 | Loading screen with history tidbits and fun details, historical backgrounds and original quotes | unverified | from owner, Claude chat 27 Nov 2026 |  |
| B31 | Pops by strata with needs and standard of living, radicalism and loyalism, interest groups with clout (landowners, army, clergy, industrialists, intelligentsia, unions, rural folk, petite bourgeoisie), legitimacy and law enactment | unverified | from owner in AI Studio 26 Nov 2026 (docs/inbox note, never pushed) |  |
| B32 | Balance guardrails against death spirals: prices kept between 0.25x and 1.75x of base with dampening, shortage and market-access penalties floored at 0.15x, every playable country starts with a positive cash flow and stable radicalism | unverified | from owner in AI Studio 26 Nov 2026 (docs/inbox note, never pushed) |  |
| B33 | Causal breakdowns: tapping a key number (treasury, price, market access, standard of living, radicalism, legitimacy) shows 2-3 lines of the modifiers behind it; one deterministic pipeline in strict causal order; keep the visual theme and working features | unverified | from owner in AI Studio 26 Nov 2026 (docs/inbox note, never pushed) |  |
| B34 | Newspaper: a period newspaper reporting the world's events, wars, discoveries and the player's deeds | unverified | from owner, Claude chat 27 Nov 2026 ("Add a newspaper and progression system.") |  |
| B35 | Progression system (owner's words: "Add a newspaper and progression system."); meaning to confirm with the owner: player milestones and achievements, era progression, or both | unverified | owner chose all three layers on 27 Nov ("add all 3."): eras in the campaign (PROG1a), national milestones and beat-history score (PROG1b), player profile with unlocks and online challenges (PROG1c); paid items cosmetic only |  |
| B36 | Date controller: pause, play and speed controls for the daily clock, the current date always visible | unverified | from owner, Claude chat 27 Nov 2026 ("Add date controller") |  |
| B37 | Progress indicator (owner's words: "Add progress indicator"); planned as a loading progress bar on the loading screen plus progress bars for construction, research, programmes and wars; meaning to confirm with the owner | unverified | from owner, Claude chat 27 Nov 2026 |  |
| B38 | Daily ticker controller: an End Day button replaces End Month; each press updates the global date and advances the game world by one day | partial | from owner, Claude chat 27 Nov 2026; first slice in DAY1a (ui_day.js): End Day, weekday date in #hdr-date, month bar, daily ticker; engine still settles monthly until DAY2-DAY7 |  |
| B39 | A small progress bar or indicator beside the date (the #hdr-when header) showing how far the current month has run as days pass | partial | from owner, Claude chat 27 Nov 2026; first slice in DAY1a (ui_day.js): End Day, weekday date in #hdr-date, month bar, daily ticker; engine still settles monthly until DAY2-DAY7 |  |
| B40 | Use Google AI Studio's AI features where the game needs them (images, video, voice, Search data, Maps, chatbot, Three.js 3D, music generation, database and sign-in, transcription), planned and put on the claims board for AI Studio to implement | unverified | from owner, Claude chat 27 Nov 2026 (screenshots of AI Studio's Add AI features); owner 27 Nov: offline rule relaxed (B41), AI art allowed (B42), revenue by ads (B43) |  |
| B41 | Online features are welcome and encouraged, but the game must still work fully offline | unverified | from owner, Claude chat 27 Nov 2026 ("relax rules about offline, but it should work offline") |  |
| B42 | AI-made art can be added (replaces the earlier no-AI-images rule) | done | from owner, Claude chat 27 Nov 2026 ("ai made art can be added"); done: docs/ASSETS.md AI kind (owner 27 Nov) | 2026-11-27 |
| B43 | Revenue through ads and similar (in-app purchases etc.); encourage online use | unverified | from owner, Claude chat 27 Nov 2026 ("revenue generation will be through ads and etc") |  |
| B56 | 2.5D map: a rich 2D map with depth (shaded terrain, shadows, slight tilt), with units visible on the map that feel good and raise engagement | unverified | from owner, Claude chat 27 Nov 2026 ("2.5d but having units on map feel good and get more engagement") |  |
| B57 | Theatre orders stay, but commanding must be enjoyable with easy controls | unverified | from owner, Claude chat 27 Nov 2026 ("theater orders but make it enjoyable and easy controls") |  |
| B44 | Director's review and plan v3: status, assignments, pending and why, technical path to a commercial game, market research, ratings, recommendations and options; modify the plan | done | from owner, Claude chat 27 Nov; done: PR #154 (review doc and plan v3), 28 Nov | 2026-11-28 |
| B45 | Specialist leads under the main dev: music developer (era-accurate and licence-free music), creative and art developer (images, animation, map plans), history researcher (historical events for each country and region), quality-of-life developer | unverified | from owner, Claude chat 27 Nov |  |
| B46 | Re-plan every earlier feature for the new scope (living 2.5D map, daily clock, Android app, online, AI art) and the move from the 1 MB single HTML file to a full game | unverified | from owner, Claude chat 27 Nov 2026 |  |
| B47 | The number of provinces must match the historical number | unverified | from owner, Claude chat 27 Nov 2026 |  |
| B48 | Sea areas are needed (sea zones for fleets, trade and blockades) | unverified | from owner, Claude chat 27 Nov 2026 |  |
| B49 | Historical great projects added for each region and nation | unverified | from owner, Claude chat 27 Nov 2026 |  |
| B50 | No 3 MB size limit for the Play Store app; size only within Play's own limits | unverified | from owner, Claude chat 27 Nov 2026 |  |
| B51 | Remove the cheat option from the public release; keep it in test builds | done | from owner, Claude chat 27 Nov 2026; CHEAT1 (#146), release and test modes verified by tools/vite_smoke.py | 2026-11-29 |
| B52 | Daily events: short ticker items for each day's progression, reflecting the day-based turn logic | partial | from owner, Claude chat 27 Nov 2026; first slice in DAY1a (ui_day.js): End Day, weekday date in #hdr-date, month bar, daily ticker; engine still settles monthly until DAY2-DAY7 |  |
| B53 | The date display (hdr-date) moves from a monthly display to a full day-by-day calendar | partial | from owner, Claude chat 27 Nov 2026; first slice in DAY1a (ui_day.js): End Day, weekday date in #hdr-date, month bar, daily ticker; engine still settles monthly until DAY2-DAY7 |  |
| B54 | Assign every task to AI Studio, Codex or Claude; tell the owner when assignment is done so he can ask them to start; keep token use efficient for all | done | from owner, Claude chat 27 Nov 2026; every open ticket labelled for:claude (25), for:codex (64) or for:aistudio (12); #83 waits for the owner's file; COORDINATION.md §5 takes the first Ready ticket with your label | 2026-11-27 |
| B58 | Approve plan v3; daily clock option B; hero nations Britain, Ottoman Empire, Sikh Empire, Prussia and the United States | done | from owner, Claude chat 27 Nov; done: PR #161, docs/PLAN_V3.md adopted, 28 Nov | 2026-11-28 |
| B59 | Final structured plan for 1.0 and a 1.1 plan; Claude used minimally after today, most work divided between GPT/Codex and AI Studio; use GitHub's free resources extensively, especially at night when the owner is not working | partial | from owner, Claude chat 27 Nov; artifact build verified in #179; publication, probes and morning report implemented in #162; main-branch deployment and report verification pending in #162 |  |
| B60 | Province count must be historical in 1.0 (confirms B47 for the launch, not 1.1) | unverified | from owner, Claude chat 27 Nov |  |
| B61 | Province count: raise from 184 to a level that stays mobile-friendly and fun, not the full historical ~1,000; replaces the full-count part of B47 and B60 | unverified | from owner, Claude chat 28 Nov |  |
| B62 | Wow factor: creative, music, history and graphics direction for 1.0, learning from competitor games (living atlas that ages by era, signature moments, adaptive score, history against you, people who age, first five minutes) | unverified | from owner, Claude chat 28 Nov |  |
| B63 | Allow the SIL Open Font License for font files only (period fonts such as IM Fell, Playfair, Cormorant, Libre Caslon); OFL.txt ships beside each font | done | from owner, Claude chat 28 Nov; done: PR #200, docs/ASSETS.md and tools/assets_check.py, 28 Nov | 2026-11-28 |
| B64 | Owner downloads of free resources the agents cannot fetch (list in Claude doc 'Free Resources to Download'); first batch: Natural Earth 10m physical vectors and 50m relief rasters | done | from owner, Claude chat 28 Nov; done: PR #202, data/raw/geo/natural_earth/; later download batches get new rows | 2026-11-28 |
| B65 | Codex setup: GitHub access, one-time environment setup (Node packages, Playwright, Chrome), internet limited to package sites, automatic PR review if the plan offers it | done | done 29 Nov 2026 (#203 closed): Codex pushes t/ branches and opens PRs through the GitHub connector (gh pr create is blocked by GraphQL), Node 24 environment with the tools, internet limited to package domains plus github.com, automatic review on | 2026-11-29 |
| B66 | Visible mobile usability fixes alongside the nightly work: default PixiJS map, reachable Research, usable build menu, sheets that leave the map visible, and simpler building orders | unverified | M0 in docs/PLAN_1_0.md. Map, Research, sheets and simpler building landed via #225, #213, #212 and #226. Build menu landed in #288; owner check on the A56 is ticket #320. |  |
| B67 | Landscape only: the game is played with the phone held sideways; revise the plans, layout rules and tickets for landscape | unverified | from owner, Claude chat 28 Nov ('Go for landscape only and revise plans accordingly') |  |
| B68 | Resolution target 1440p for future-proofing: tablets, high-end phones, iPhones and foldables | unverified | from owner, Claude chat 28 Nov ('resolution should be 1440p for future proofing for tablets and higher end phones and iphones and foldables') |  |
| B69 | Audit 28 Nov recommendations approved: review rule (Claude reviews Codex, Codex reviews Claude), stability freeze, Claude pauses WOW for FX2 and FX3, Ready list about 12, AI Studio zip rules (BASE.txt, MANIFEST.txt), auto-merge for docs and data PRs, delete merged branches, finish Codex setup #203 | done | from owner request #261 (29 Nov 2026). Done: review rule and zip rules in docs/COORDINATION.md and AI_STUDIO.md; FX2 and FX3 merged; auto-merge and delete head branches on (#273, verified by API); Codex setup #203 closed. | 2026-11-29 |
| B70 | Save file size limit of 1 MB relaxed (lifted with the other constraints) | done | from owner request #261 (29 Nov 2026); done: PR #263 (CLAUDE.md budgets) | 2026-11-29 |
| B71 | Evaluate the latest Godot, Summer Engine, Unity and Rust/WASM for hot loops as fallback or alternative engines to the current JavaScript, Capacitor and PixiJS stack; written comparison and recommendation | unverified | from owner, Claude chat 29 Nov ('yes add it to ledger to evaluate latest godot, summer engine and unity'; Rust/WASM added 'yes add'); ticket #253; starts after AND4 / #81 result (M0 closes 13 Dec) |  |
| B72 | Asset quality rules: music in stereo with high bitrate and layers; pictures high resolution and 3D-looking with depth | unverified | from owner, 29 Nov 2026: "from now on add a rule for music to be stereo and have high bitrate and layers to make it better. picture must be high resolution and look 3d with depth." (ticket #294) |  |
| B73 | Automate the four agents and cut token waste: one ops guide, tool-use rules, daily jobs | done | ticket #323, PR #324: docs/AGENT_OPS.md (agent split, token rules, daily loop); scheduled morning triage and auto-rerun of cancelled coord await owner yes | 2026-11-29 |
| B74 | M0 retrospective: what went wrong, what worked, changes for M1 to M4 (owner's audit prompt) | done | from owner, Claude chat 29 Nov 2026, #344; ticket #345, PR #347: docs/retro/M0_RETRO.md | 2026-11-29 |
| B75 | Milestones end on progress, not dates (owner's words: 'Phases should not be bounded by dates but progress') | unverified | from owner, Claude chat 29 Nov 2026, #344; ticket #346 |  |
| B76 | Complete project review with recommended fixes (owner's words: 'Do a complete review and recommend fixes') | partial | from owner, Claude chat 29 Nov 2026, #348; review in PR #362 (docs/retro/PROJECT_REVIEW_2026-11-29.md); fixes in tickets #349, #350, #353-#360 (#351 folded into #141, #352 into #102) |  |
| B77 | Merge the retro and review PRs; recheck and refine the M1 plan (owner's words: 'Merge. And recheck m1 plan and refine it') | unverified | from owner, Claude chat 29 Nov 2026, #363; tickets #364, #365, #366; 29 Nov: playtest tickets #372-#380 added to the steps, 15 tickets moved to M2, #316 folded (owner: "Yes do it") |  |
| B78 | Owner test routine on the A56, added to the M1 plan (owner's words: 'How you want me to test the game. Yes add to m1 plan') | done | from from owner, Claude chat 29 Nov 2026, #369; ticket #370; docs/OWNER_TEST.md merged in PR #367 | 2026-11-29 |
| B79 | First A56 test of build-110 (owner words: 'Opened in 5 sec. Provinces selected. Map zooms and drags. But doesn't feel natural or smooth ... Autosaving and self save not worked ng ... Railways through caspian.'). Tickets #372-#380, owner request #371 | partial | from owner, Claude chat 29 Nov 2026, #371; tickets #372-#380 (SAVEBUG1, MAPFEEL1, MAPLOOK1, UIDENSITY1, BUILD2, SPEED1, DETAIL1, NAVBUG1, RAILBUG1) |  |
| B80 | Claude builds nothing in M1; Codex builds with Claude's instructions and supervision (owner words: 'Dont take anything. Let codex built with your instructions and supervision') | done | from owner, Claude chat 29 Nov 2026, #382; ticket #382; M1 plan agent columns changed | 2026-11-29 |
| B81 | The game is played on the map, every other thing comes later; the current map is bare bone and not up to standards (owner words, 29 Nov 2026) | partial | from owner, Claude chat 29 Nov 2026, #388; ticket #389 MAPSTD1; docs/MAP_STANDARD.md; M1 plan: real map is Step 2, before the daily clock |  |
| B82 | Why AI Studio does not deliver reliably; plan and recommendation for art, music, portraits, maps, models; keep AI Studio or find a replacement (owner words, 30 Nov 2026) | partial | from owner, Claude chat 30 Nov 2026, #397; ticket #398; docs/ASSET_PLAN.md |  |
