# What stands between The Long Century and a playable Android release?

> **Historical (archived 21 Dec 2026).** Kept for the record. Not current guidance.

**Owner review · 30 November 2026 · main at `8e7b2c2` · ticket #414**

## The ten things I would fix first

**Keep M0 open.** The best next build is one in which you can watch the map, open Research, place an order and keep playing without losing sight of your country. You already confirmed that Research takes one tap and that a
manual save survives closing the app (#320, #372). Those are improvements worth keeping.

1. **MEASURED · blocker.** The running Atlas falls to 11–22 frames per second. The peak of 40 was on Build. At 30 fps a frame has about 33 ms. #320, #413. Reuse map markers, then compare graphics settings on the A56. Smoother panning / some fine lines may look softer. #349, #350.

2. **MEASURED · blocker.** Cabinet, Economy, Research, Works and Government leave about 13% width on the owner's phone. The rule is 55%. #320, docs/LANDSCAPE.md:53–59. Protect map width on both phone sizes. You can place orders in context / detailed lists will need a second view. #375, #378.

3. **MEASURED · high.** The last day of the month can interrupt play even when ordinary days are quick. The phone's 1936 month time is still unknown. See §1, #102. Time the monthly work separately and fix its most
   expensive part. More predictable turns / changing the order of calculations can break old campaigns. #102, #106, #391.

4. **MEASURED · high.** A damaged native save interrupted discovery of a healthy slot in a simulated disk test. Blocked browser storage could lose the old copy during migration. See §6. Isolate bad slots and confirm a
   durable copy before removing the old one. Safer campaigns / more recovery states to test. New tickets need approval.

5. **MEASURED · high.** The phone still shows the old Works board. Building is a frequent action, and confirming one-tap Research did nothing to shorten that route. #320, #376. Try the proposed Build lens on one province
   first. Fewer taps / less space for expert comparisons. Approve the design before implementation.

6. **READ IN CODE · high.** A browser test can pass against the single HTML file while the packaged app uses another build and renderer. See §5 and §8, #141. Exercise the same build and verify which renderer actually drew. More meaningful green checks / a longer browser job. #141, #354, #355.

7. **READ IN CODE · high.** Two APKs need compatible signatures and increasing version codes for a dependable update. Reinstalling can put local campaigns at risk. #357, #368. Verify an update over a previous signed APK with a save. Testers keep progress / the owner must retain the key.

8. **READ IN CODE · high.** Recruitment and some other orders bypass common checks, and a shared engine alone cannot guarantee a fair opponent. See §3 and §5, #75, #101. Test the same choices from the same position for the
   player and computer. Fairer decisions / correcting a rule may change campaign outcomes.

9. **MEASURED · high.** Fleets appear on land and rail crosses water in the owner's reports. A strategic map must tell you where movement is possible. #379, #380. Correct port positions and validate each rail link before
   richer map art. Trustworthy orders / real sea areas remain a bigger task (#149).

10. **READ IN CODE · medium.** The projects and newspaper batches are still draft PRs. The art rules also distinguish style samples and score editions from finished assets. #394, #395, docs/ASSETS.md:67–78. Play one
   historically checked story with a real choice before scaling up. Better feedback per asset / fewer regions get new content in this fortnight. #126, #150, #299.


**How to read the evidence.** MEASURED means an observed run, a counted inventory, or the owner's phone observation. READ IN CODE includes checked-in rules, workflow definitions and individual functions. INFERRED means an interpretation or a proposed priority.
S is a narrow change or check, M crosses several functions or screens, and L changes a system or a pipeline. Sizes are planning estimates. A blocker prevents accepting the stated gate. A high issue can spoil an ordinary campaign or release.

## 1. Atlas rendering and simulation speed

The Galaxy A56 is the release test. **MEASURED (owner, #320):** On 29 November, build-110 in Samsung Performance mode reached 46 fps on 10 January 1837 and 22 fps on 28 March 1837 with the Atlas open and the game running.
On 30 November the owner reported 11–22 fps, with 40 on the Build tab. The Build-tab peak is a different screen. The 30 fps playing-and-panning requirement and 24 fps minimum for any five-second window are in
`docs/MAP_STANDARD.md:30`. The phone readings fail that gate. No new A56 result was taken during this review.

- **READ IN CODE:** A camera move is already coalesced onto the browser’s next frame (`src/ui5.js:35–37,42–45`, `src/ui/pixiMap.js:870–877`). The map also has a second, independent 90 ms interval (`pixiMap.js:124–133`).
  Its idle animation can only update about 11 times per second between other render triggers. Both routes run the same renderer: recalculate visibility across provinces, scan the armies twice, clear movement drawings,
  destroy each unit badge and allocate replacement shapes and text before rendering (`pixiMap.js:256–299,346–413`, `src/ui.js:31`). The interval skips hidden pages and other tabs, but still wakes. **INFERRED:** Each pan
  can pay both the movement computation and text-creation cost even when no army has changed; the timer cadence is an independent limit on idle map animation. The timer rate alone does not prove the cause of measured phone
  fps. **Blocker · M · #349** (PR #406 flagged in #413) Use one display-frame loop when the Atlas is visible, reuse the badges and numbers, and distinguish a camera move from an army or visibility change. Benefit: less
  repeated work and a direct regression test with 30 armies. Cost: tests must cover stale graphics after a load, war, lens change, resize and return to Atlas. Measure A56 again with days running.

- **READ IN CODE:** The Pixi label cache normally keeps labels across a same-band pan, but its key includes the settlement month, and full redraw clears it. It re-sorts labels and compares their rectangles, then builds up
  to 42 national or 55 province text objects (`pixiMap.js:436–497,857–868`). `ui5.js:111–116` also updates the traditional SVG and runs the view update twice before updating Pixi. Active Pixi redraw then rebuilds all
  province shapes, rail and highlights (`ui5.js:97–102`, `pixiMap.js:154–253`). Present-day clicks update `G.dom` and only advance `G.t` at month-end (`ui_day.js:46–54`), so label rebuilding on **every** displayed day is a
  future risk if the cache is later keyed by a daily counter, not a current observation. **High · M · #349, #114** Keep geography stable while panning, refresh labels only when data affecting them changes, and avoid hidden
  SVG visual updates once Pixi is active while keeping hit testing and fallback functional. Benefit: gentler month transitions and less repeated processing before real geodata. Cost: separate geometry, colour and label
  refresh paths must handle all ways a province, lens or theme changes.

- **READ IN CODE:** Pixi requests WebGL, antialiasing and render resolution up to 2 (`pixiMap.js:85–96`). At resolution 2 the canvas has 4 times as many pixels as at 1 for the same on-screen dimensions. It submits world
  geometry and groups unit and text objects in layers, and the loops have no explicit screen-area cutoff for province geometry and most markers (`pixiMap.js:100–110,183–203,346–413`). **INFERRED:** Textures, larger fill
  area and antialiasing can compete for GPU time; counts alone cannot rank their real impact on this phone. **High · S test/M geometry · #350, #114, #144** Compare resolution 1, 1.5 and 2 and antialias on/off using the
  same Europe view on the A56. Keep the clearest setting that meets the frame gate, then draw fewer small features at far zoom. Benefit: improved headroom as real coastlines and terrain arrive. Cost: lower resolution or
  fewer fine details can hurt clarity, and added geometry must be tested against the same views.

- **READ IN CODE:** The existing pan probe opens `dist/long-century.html` and counts SVG labels and paths (`tools/map_probe.py:20–52`), while the browser candidate uses the Vite map. The FPS overlay counts browser
  animation callbacks and measures `advanceCampaign` only (`src/ui5.js:291–319,444–452`). It does not count Pixi frames or include render and autosave in the displayed month time. **High · M · #141, #364, #102** Use the
  Vite build, verify the renderer actually selected, and record browser FPS, map-draw rate, frame intervals, and settlement time separately, all with the same fixture. Benefit: CI detects regressions in the renderer
  shipped on Android. Cost: desktop software-renderer timings are noisy and still need the real A56 check.

- **READ IN CODE:** Ordinary days update the header/news; the last day still runs all the inherited monthly engine systems in one main-thread call before refreshing the page and scheduling autosave (`src/ui_day.js:46–54`,
  `src/ui5.js:444–455`, `src/turn.js:3–14,45–59`). The 130 ms/month 1936 benchmark (`tools/check_century.py:17–23`) and the planned 4 ms/day desktop gate (`docs/PLAN_1_0.md:153`) cover different stages. Dividing monthly
  time by 30 would hide the current transition stall. **INFERRED:** Movement, construction and future population scale add work unless the scheduler gives each system an explicit budget. **High · M profile/L scheduler ·
  #102, #105, #106** Record percentiles for ordinary days and month transitions and use phase profiling before scheduling new daily work. Keep the agreed monthly economy and society cadence. Benefit: fixes go to the costly
  phases and remain testable for save/resume parity. Cost: spreading settlement touches the ordering and determinism of linked systems.


- **MEASURED, Node:** `python3 build.py` then `node century.js 7 SWI --quiet` on review base `8e7b2c2`, Node 24.22.3, reached 1936. The 1936 120-month average was **135.2 ms**, 5.2 ms above the 130 ms budget. The final
  packed save was **955,703 bytes**, with compression reported at **196 ms**. This is one shared desktop runner and one seed, so it does not establish the phone speed or a regression. The normalized game-state hash was
  `5f1d27d0e67661b526a9b0bb4e2e76d7046702dc304939eeb546db5fda7df189`.
- **MEASURED, legacy browser control:** Ran `tools/map_probe.py --fixture 1934 --assert` at **915×412**, supplying the available Chromium binary in place of the script's system Chrome path. The 4×-throttled worst zoom
  recorded **16.6 ms median / 23.6 ms p95**, passing its 17/25 ms targets. Boot was **2,908 ms** against the probe's 2,000 ms target. This exercises the classic renderer and cannot contradict the owner's Atlas result.
- **MEASURED, full-build Canvas control:** Vite build, 1934 fixture, **915×412**, DPR 2, headless Chromium, same 90-step pan loop with the current days-running control. The first environment selected Pixi's Canvas renderer
  (CanvasRenderer chunk loaded, no WebGL draw calls). The pan was **20.3 ms median / 55.1 ms p95** at 1× and **59.3 ms / 348.9 ms** at 4×. Ten ordinary days took **0.8–1.6 ms** each, while the next month-transition day
  took **282.6 ms** end-to-end; the month advanced. These numbers demonstrate distinct costs in the current implementation and an actual-renderer testing gap; they do not estimate the A56 GPU cost.
- **MEASURED, WebGL renderer confirmation:** In a separate SwiftShader software WebGL2 run with the same Vite fixture and screen, the **1,678 × 722** backing canvas issued **60 WebGL2 drawElements calls over a nominal
  1.05-second idle observation** with days paused. This is a draw-call count, not rendered frames or phone fps. The Atlas reported active in both renderer runs, so the CI probe should verify backend identity rather than
  rely on that status alone.

## 2. Interface and landscape layout

**MEASURED · desktop.**

Rebuilt main at `8e7b2c2` and tested the Vite app in Chromium 158 with Pixi active, a France 1866 campaign, 125% in-game text, and 915×412 and 640×360 CSS-pixel viewports. Every registered game page plus Atlas rendered at
both sizes, with zero page exceptions and zero document-level horizontal overflow. Cabinet, Atlas, Dispatches, Chronicle, Guide, Research and Ledger passed the scoped layout audit in both viewports. The standard and wide
province panels and Settings also passed that scoped audit. Settings measured 379.0 px and 331.2 px high, both within 92% of the viewport. The shell already provides a left rail, a right-side province panel, and an
independently scrolling centered modal. The audit uses one representative campaign and CSS viewports. Device safe areas, Galaxy A56 rendering and real touch ergonomics need phone verification.

| Page | 915×412 | 640×360 | What the audit found |
|---|---:|---:|---|
| Nation | 8 | 8 | 36×36 info buttons, including Nation section headers. |
| Economy | 1 | 1 | The expandable provincial markets row is 28 px high. |
| Politics | 2 | 3 | Popular anger is 36 px high and an info button is 34×34. At 640×360, Limited citizenship measures 213 px of text in a 173 px cell. |
| Military | 17 | 14 | Targets below 44 px, including 40 px stance buttons. |
| World | 1 | 1 | The infamy explanation target is 36 px high. |
| Works | 3 | 3 | One genuine 34×34 info target. The two clipping flags come from the intentionally screen-reader-only Works heading and should be excluded by the checker. |

Sources: [page registry](https://github.com/PrinzKutlump/long-century/blob/8e7b2c2/src/ui4.js#L177), [info-button dimensions](https://github.com/PrinzKutlump/long-century/blob/8e7b2c2/src/ui3.css#L15-L19), [interactive
meter](https://github.com/PrinzKutlump/long-century/blob/8e7b2c2/src/ui3.js#L39-L40), [meter dimensions](https://github.com/PrinzKutlump/long-century/blob/8e7b2c2/src/ui3.css#L32), [screen-reader-only Works
heading](https://github.com/PrinzKutlump/long-century/blob/8e7b2c2/src/ui3.css#L498).

| Shell measurement | 915×412 | 640×360 | Landscape requirement |
|---|---:|---:|---|
| Rail + top strip footprint, Atlas | 19.3% | 22.3% | At most 15% of screen area |
| Top strip height, Atlas | 56.3 px | 51.5 px | 44 px |
| Clear map width, standard panel | 497.4 px (54.4%) | 258 px (40.3%) | At least 55% of the screen |
| Clear map width, wide panel | 287.7 px (31.4%) | 191.4 px (29.9%) | The same 55% written rule and a separately specified wide mode |

Clear map width is measured from the map's left edge at x=76 to the panel's left edge. The rail is 64 px wide and occupies 400 px or 348 px of height. The panel is clamped to a 300 px minimum, while a 55% map at 640 px
would allow a 206 px panel after the observed 76 px left offset and 6 px right margin. A full-length rail and 44 px top strip also exceed the area allowance even before text expansion. At 915 px, each full page covers the
same x=76 to x=839 interval, so it leaves a 76 px map strip on the right. The design describes a visible strip on the left. [Landscape
requirements](https://github.com/PrinzKutlump/long-century/blob/8e7b2c2/docs/LANDSCAPE.md#L46-L58) · [Shell implementation](https://github.com/PrinzKutlump/long-century/blob/8e7b2c2/src/ui3.css#L528-L561)

**MEASURED · screenshots.** Running `python3 tools/shots.py` with its system Chrome path redirected to Chromium 158 produced 48 screenshots and a contact sheet. All 12 scripted views rendered at both landscape sizes, in light and dark at 125% text, with no reported page or fixture errors.
The tool samples a dozen views, including three zoom levels and three sheet heights. The separate Vite page sweep above covered every registered page. See `tools/shots.py:17–36,52–75`.

**How the existing tools compare**

- The legacy HTML `tools/layout_check.py` passed 76 of 76 scenarios at both sizes and both themes (72 core scenarios plus four independent Works school variants). It checks clipping, 44 px targets, and Works controls that
  can be scrolled clear of sticky elements. Its main scopes are selected sheets, decisions, and Works views, which explains how it can pass while the full-page audit finds problems.
  [Scopes](https://github.com/PrinzKutlump/long-century/blob/8e7b2c2/tools/layout_check.py#L96-L118) · [Works hit-testing](https://github.com/PrinzKutlump/long-century/blob/8e7b2c2/tools/layout_check.py#L64-L93)
- The legacy `tools/stress/ui_sweep.py` audits every registered page at campaign start and after simulated play. A temporary viewport override let France play 12 months at both landscape sizes. It produced 76 raw
  violations at 915×412 and 74 at 640×360, with zero page and play errors. Its stock viewports are still portrait, and it prints the violation count without failing the process. Those totals reflect different campaign
  states from the Vite 1866 audit. [Stress configuration and scopes](https://github.com/PrinzKutlump/long-century/blob/8e7b2c2/tools/stress/ui_sweep.py#L18-L45) · [Result
  handling](https://github.com/PrinzKutlump/long-century/blob/8e7b2c2/tools/stress/ui_sweep.py#L102-L116)
- `wrap_test.py` exercises a standalone HTML embedded in a host body. Its production defaults are still portrait. With only viewport sizes overridden, it failed at both landscape sizes in its save/load flow. The slot 1
  Load control remained disabled after reload and timed out at 3 s. The harness waits for autosave after clicking manual Save. Adding only a wait for that slot's committed metadata before reloading made all four size/text
  combinations pass at 100% and 125% after three months, confirming the race in the harness. The optional late-game checks were outside this run. [Wrap
  flow](https://github.com/PrinzKutlump/long-century/blob/8e7b2c2/wrap_test.py#L73-L85) · [Default dimensions](https://github.com/PrinzKutlump/long-century/blob/8e7b2c2/wrap_test.py#L276-L285)

Prioritize the 640 px standard panel and the hit targets in Military, Nation, Politics, World and Economy. The 300 px minimum panel, wide mode and persistent rail/top strip need a product decision on the footprint budget
before visual tuning can meet it. Keep the focused Works scroll tests, run a full-page sweep against Vite at both sizes, and add explicit map-width and shell-footprint assertions. When checking reload persistence, wait for
the chosen manual slot to finish saving before reloading.

**INFERRED · blocker, M, #375.** Give the map a measured share of the width. Benefit: geography stays usable at 640 px. Cost: long tables need a separate expanded view. **High, M, #355, #141.** Run both full-page sweeps in
the real build. Benefit: catches short buttons across the app. Cost: more browser time and explicit handling of intentional hidden headings.

## 3. Gameplay and game theory

The campaign already has connected systems. Households buy goods by income, production affects prices, factories need workers and inputs, sphere members share some surplus, and bilateral orders get a turn before
world-market trade. Elections update trade, economy and citizenship policy. Research points carry over, and treaties, guarantees and war exhaustion affect wars. These are working foundations for a playable slice. **READ IN
CODE** ([economy](https://github.com/PrinzKutlump/long-century/blob/8e7b2c215063c1f412cc4c985504af1e39690bf4/src/econ.js#L87),
[politics](https://github.com/PrinzKutlump/long-century/blob/8e7b2c215063c1f412cc4c985504af1e39690bf4/src/politics.js#L11),
[research](https://github.com/PrinzKutlump/long-century/blob/8e7b2c215063c1f412cc4c985504af1e39690bf4/src/society.js#L83), [guarantees and war
value](https://github.com/PrinzKutlump/long-century/blob/8e7b2c215063c1f412cc4c985504af1e39690bf4/src/diplo.js#L99)). **MEASURED** `node test_commands.js`, `node test_fx2.js` and `node test_fx3.js` passed the shared
construction-order, long-war peace and bankruptcy checks.

- **High · MEASURED · Control changes economic rules.** In two otherwise identical seed-7 Switzerland runs with a £1 million treasury, one economy tick spent £147,362 on automatic public works with the AI flag on and £0
  with it off. The automatic debt reserve is also three months of revenue for AI and six for the player. In a synthetic Swiss capital with 3,000k population, the Great Exhibition was available to the player and unavailable
  to that same non-great power under AI control. **READ IN CODE** `src/econ.js:133,198`, `src/build.js:106`. **M · #101 FX5 and #124 BAL1.** Make the spending options, reserves and eligibility available to everyone. Let
  each government choose when to use them. Assert equal effects when both controllers issue the same order. **Pro** Players can learn rules that also explain their rivals; fewer hidden handicaps. **Con** Removing implicit
  subsidies changes the economy and needs multi-seed recalibration.

- **High · READ IN CODE · The shared order path covers a subset.** `src/turn.js:87–88,114–145` validates construction, research, a reform path, programmes, subject agreements and debt repayment. The AI budget still
  directly changes tax and spending (`src/ai.js:3–8`), war starts go directly to `declareWar` from player and AI paths (`src/ui4.js:167`, `src/diplo.js:209–215`), and periodic AI reforms use a heuristic
  (`src/politics.js:43–48`). The war estimate considers allies, guarantees, expected gains, losses and infamy, but its monthly choice is filtered by strength thresholds and a random chance. It does not compare the rival's
  best response to waiting or negotiating. **M · #68 A27/A30 and roadmap AI1.** Prove one shared evaluator on a small decision first. Show the player the reasons to attack, wait or seek a treaty, and have AI use that same
  comparison among legal moves. **Pro** More legible and credible choices with a small test surface. **Con** Adds calculation and balancing work. Keep it outside the phone-performance gate and measure its cost before
  extending it to budget and bills.

- **Medium · READ IN CODE / MEASURED · Two shortcuts can distort strategy.** The colonisation whitelist and the pre-formation coalition exemption for Prussia and Sardinia live in core diplomacy (`src/diplo.js:92,198–202`).
  Seed-7 initialization exposed 69 technologies and zero populated prerequisite lists. The engine supports prerequisites for queued orders, but the AI picker uses date-only eligibility (`src/society.js:83–102`). At a fixed
  Swiss state, researching `mil_eng` four years early cost 1,584 points versus 792 at its regular date. Banking and waiting can be rational, but the probe does not establish a dominant strategy because early benefits have
  value. **M · #101 FX5, roadmap RS1/RS2.** Model colonisation access and coalition exposure with transparent, historically grounded conditions. Give one tech branch real prerequisites and have both human and AI use the
  same validation. Test small, large and non-industrial nations before expanding. **Pro** Removes special exemptions and gives research choices more consequence. **Con** Early campaigns can become harder and historical
  formations may drift; compare several seats and seeds before rebalancing.



**MEASURED · medium.** Wool has producers but no buyers. Across 12 seed-7 months, 14 producing provinces under nine owners sold none. The household needs and production recipes have no wool consumer (#54, `src/defs.js`, `src/econ.js`).
**S, #54.** Add an early textile or clothing use and test who buys it. Benefit: the producer and its trading partners have an economic choice. Cost: incomes and prices will need a multi-seed comparison.

**MEASURED · No dominant tax strategy established.** In two seed-7 Swiss 12-month counterfactuals with other initial inputs fixed, increasing the poor-tax slider from 15% to 75% finished with a larger treasury (£120,268
versus £44,762) and higher population-weighted farmer, labourer and craftsman militancy (1.520 versus 1.351). This is a treasury–politics trade-off in one early seat, with no evidence about the optimal tax or long-run
revolt risk across countries. **M · #124 BAL1.** Repeat after coalitions, shortages and unrest emerge, and compare different tax mixes and public services by treasury, living standards, militancy and factory output.
**Pro** Helps catch rules one policy can reliably exploit. **Con** Needs paired multi-seed comparisons before setting balance thresholds.

## 4. History and content

- **Medium · MEASURED / READ IN CODE.** The engine registry held 104 events and 79 historical dispatches in seed 7. The registry sample contains 12 British dispatches, 13 US, 7 Japanese, 4 Russian, 3 Punjabi and 1 Swiss;
  counts measure content, not a guarantee any card appears in a particular campaign. Sampled entries cover Swiss Sonderbund (1847), Japanese Perry choices (1853–54), Russian serf reform (1861) and the US First Hundred Days
  (1933). The 1918 British franchise dispatch preserves the distinction between partial enfranchisement and equal terms in 1928, and the July Crisis offers mediation as well as the ultimatum (`src/history.js:278–288`).
  Some parallel national decisions misstate what occurs in the scenario. The 1836 US button says “Proclaim the Monroe Doctrine,” historically articulated in 1823. Prussia can “Found the Zollverein” in 1836 while its
  contemporary dispatch correctly says Prussia is extending an 1834 union (`src/build.js:158–162`, `src/history.js:318–321`). **S · New ticket needed for the wording audit; #49 for outcome calibration.** Rename
  anachronistic buttons to actions a government in 1836 could take. Distinguish historical dates, start conditions and alternate outcomes, and mark the entries with sources. **Pro** Preserves alternate history while making
  the baseline trustworthy. **Con** Requires checking the duplicated event, decision and guide text together. [US State Department](https://history.state.gov/milestones/1801-1829/monroe) · [UK
  Parliament](https://www.parliament.uk/about/living-heritage/transformingsociety/electionsvoting/womenvote/parliamentary-collections/speakers-conference/representation-of-the-people-act/)
- **Medium · MEASURED / READ IN CODE · #394 is reviewed text, not an integrated newspaper.** Latest head `f7c94a6` has 300 templates and 300 marked reviewed. Earlier “all unchecked” comments are outdated. However the war
  slot filler takes the same nation's capital and name (`tools/ais2_newspaper_templates.mjs:86–101`), which can produce a London garrison defending against its own country. Templates t024, t039 and t093 show actor/grammar
  risks, including “on {date}” with a month-year date. The PR's fixture fills seed-7 output offline, while the runtime does not import this data. **M · #126 then #119 NEWS1.** Use structured event actors, territory at the
  time of the event, country display names suited to each grammatical slot, and a small curated set across all four eras for the first playable paper. **Pro** Makes the news explain what actually happened. **Con** Requires
  retaining short event facts rather than trying to infer them from later state. [PR #394](https://github.com/PrinzKutlump/long-century/pull/394)
- **Medium · MEASURED / READ IN CODE · #395 is a catalogue, not 122 playable projects.** Latest head `65d622d` has 122 reviewed entries, 34 existing IDs and 88 without a runtime link. The 1930s fair window ends correctly
  at 1936. Main's effects still come from `src/build.js:105+`, and the PR's restoration smoke check simulates damage and recovery arithmetically on one existing effect. The Hanyang Ironworks plus Canton–Hankou entry points
  to Hanyang Arsenal, and the Kalgan–Urga telegraph plus Tarim survey points to Kiakhta. The sampled Great Exhibition (1851), Suez opening (1869) and Panama opening (1914) sit inside their respective game windows; these
  are eligibility windows, with completion dates requiring separate documentation. **L · #150 GW2.** Adopt an initial batch of sourced, single-location projects with explicit start/completion dates, split bundled entries,
  map province prerequisites after map work, and test effects on completion, damage and restore before expanding. **Pro** Turns history into interesting decisions with measurable consequences. **Con** Fewer projects in the
  first release and additional balance work where projects grant lasting bonuses. [PR #395](https://github.com/PrinzKutlump/long-century/pull/395) · [Royal Collection
  Trust](https://www.rct.uk/group/381/content/explore/themes/great-exhibition-of-1851) · [Suez Canal Authority](https://www.suezcanal.gov.eg/English/About/SuezCanal/Pages/CanalHistory.aspx) · [Panama Canal
  Authority](https://pancanal.com/en/end-of-the-construction/)


**Probe scope.** Ran `python3 build.py` and the single tests `test_commands.js`, `test_history.js`, `test_research_queue.js`, `test_fx2.js`, `test_fx3.js`, `test_w3.js`, `test_d2.js` and `test_d4.js` on main. All passed.
The guard/coalition mechanics have some observed bite: in `test_d2.js` a guarantor joined 34 of 40 defensive wars, and a guarantee in its fixture lowered attack value from –8.0 to –14.7. An inline Node probe used
`tools/a0_lib.loadEngine`, `newGame(null,7)`, one `econMonth(false)` for controller parity and twelve `monthTick()` calls per tax case. Using the saved PR heads and main's standalone build, `node
tools/test_ais2_templates.mjs` verified 300 templates and reproduced the three quoted fills from 27 samples generated from the January 1846 state; `node tools/test_gw2_projects.mjs` verified 122 records, 48 regions and
mapped all 34 runtime IDs. The probes assess a few mechanics and dates. The historical accuracy of every entry, dominant strategies across a full century, and balancing on the actual A56 remain unmeasured.

## 5. Architecture and code health

Reviewed main at `8e7b2c2`. PR evidence below is separately identified. Severity refers to readiness for the Android release.

- High / M **READ IN CODE** — `src/turn.js:114–175,222–226` gives AI and player a shared command interface for construction, queues, research, reforms, subject terms and debt repayment. It checks the actor, expected month,
  serial and costs before mutating; `src/ui8.js:184–200` uses it for ordering from the basket. However, the live recruitment action calls `recruit` directly (`src/ui.js:287`), the later diplomacy action calls `declareWar`
  directly (`src/ui4.js:149,167`), and rail in the old province action survives through `_bld0` (`src/ui.js:306`, `src/ui6.js:23–25`). **INFERRED** — handlers that bypass the path can apply different validations and
  bookkeeping. Move live recruiting to the shared interface first. Follow with a targeted inventory of active bypasses, and test accepted/rejected orders via the visible controls and from the AI. Benefit: one check for
  each supported command and better regression coverage. Tradeoff: legacy orders may reveal behavior differences, so migrate one order type at a time. #75 for recruitment; new ticket needed for war and the remaining rail
  route, after owner approval.

- High / M **READ IN CODE** — Vite, `build.py`, and `build.mjs` share `engine-files.json` and the same TypeScript strip helper. Each repeats the ordered UI list (`vite.config.js:12–29`, `build.py:4–13`, `build.mjs:12–29`).
  Vite additionally emits the classic runtime and worker and boots them from `src/main.js:73–98`; several required checks still exercise the self-contained HTML. **MEASURED** — the #141 branch's full and browser runs
  passed ([full run 46400738188](https://github.com/PrinzKutlump/long-century/actions/runs/46400738188), [browser run 46400738236](https://github.com/PrinzKutlump/long-century/actions/runs/46400738236)). #141 was open when
  checked. Finish using the shipped Vite app for browser checks and the same built engine for Node. Keep an optional single HTML export while it has a release audience; share the ordered manifest if both outputs remain.
  Benefit: catches missing Android features in regression tests and reduces drift. Tradeoff: tool migration costs time, and retirement would remove the standalone artifact attached by
  `.github/workflows/release.yml:1–4,29–33`. #141, with #351 checks.

- Medium / M **READ IN CODE** — Map Build mode and the Works Board already share their basket (`src/ui8.js:10,129–141`, `src/ui9.js:18–24`), review and final validation (`src/ui9.js:4–5,159–162,193–208`,
  `src/ui8.js:184–200`). They independently derive rail eligibility, construction state, and price/profit previews, with overlapping calls to the same engine helpers (`src/ui9.js:28–55`, `src/ui8.js:24–31,57–81`). Use the
  existing shared basket and create one read-only construction preview for the approved BUILD2 screens where their eligibility rules match. Benefit: fewer inconsistent costs and disabled reasons. Tradeoff: rail route
  previews and bulk-pick heuristics have distinct needs, so a shared model still needs tests for both. #376 with #289; no separate rewrite.

- Medium / S **MEASURED** — `wc -l` on main found `src/ui/pixiMap.js` 884 lines against the 600-line rule. A line-length scan found `src/world.js` is 83,218 characters on one line and vendored `pako.js` is 6,818 lines.
  **READ IN CODE** — `CLAUDE.md:28–32` already warns about the source shape. Split the first-party Pixi controller by responsibility with its pooling change, and defer world-data formatting to a separate generated-data
  ticket if it continues to obstruct reviews. Benefit: makes changes reviewable without a large functional refactor. Tradeoff: splitting can conflict with parallel map work. Keep vendor changes with dependency upgrades.
  #349 controller split already in scope.

- Medium / M **READ IN CODE** — the three TypeScript files in `engine-files.json` run in the concatenated engine using `scripts/transpile-engine.cjs:4–26`. `src/main.js:9–37` also imports the state projection and exposes
  `LC_SIM` and `EngineState`. A repository search found no live call to `LC_SIM.advanceMonth`; `src/ui5.js:444–448` calls `advanceCampaign` synchronously. The Worker handles advance and save messages
  (`src/workers/sim.worker.js:166–199`), with a test in `src/platform/platform.test.mjs:112–182`. A strict config exists (`tsconfig.json:2–11`), though `package.json:11` only syntax-checks JS and the main CI jobs do not
  run a type check. Keep the classic runtime authoritative for M1 and document the separate worker/projection as experimental until a state-equivalence and save-resume trial proves the switch. Remove legacy action
  definitions only after checking effective handler order; `ACT.bld` and `_bld0` show why apparent dead code can be live. Benefit: less ambiguity and fewer duplicate state paths. Tradeoff: deferring the worker keeps
  simulation time on the main thread, while activating it also incurs snapshot-transfer and synchronization costs. #141 for one tested entry point; #96 can host tooling checks if in its security scope. New ticket needed
  for worker adoption or retirement.


## 6. Saves and stability

- **Blocker for the phone gate — MEASURED.** Saving now works in Android CI. The A56 gate still needs an end-to-end result. Build 110 failed autosave and left all slots empty on the A56
  ([#372](https://github.com/PrinzKutlump/long-century/issues/372)). Merged PR #386 fixed the native file rename. Its [Android CI](https://github.com/PrinzKutlump/long-century/actions/runs/46295006853/job/141446876750)
  logged that one monthly autosave and all three manual slots over 1 MB survived a full app restart. Current A56 evidence in #320 describes fps and layout, and the one-year crash-free checkbox remains open. **S, #320 and
  #365.** On a numbered APK, save, force-close, reopen, load the autosave and a slot, then play for one in-game year. **Pro:** establishes device and update reality. **Con:** requires an owner test round. Record
  build, date, save/load times and the last action if anything freezes.

- **High — MEASURED.** One damaged Android save can block healthy slots. With the current adapter and a fake disk, one damaged older file followed by a healthy slot made `init()` reject with `SyntaxError` before the
  healthy slot loaded. `src/platform/storage.js:62–85` reads all save files in sequence and only skips a JSON syntax error in an alternating-version filename. A file read or record validation error can also stop the scan.
  The queued native writes wait for the same initialization (`src/platform/storage.js:105–109,198–204`). **M, new ticket needed, coordinate with #356 and #354.** Recover each slot independently, try its previous version,
  retain the original file and explain the affected slot in Settings. **Pro:** one broken file no longer blocks the campaign library. **Con:** requires clear rules for selecting between versions and testing a damaged
  folder.

- **High — MEASURED.** The web app can remove old saves before it knows a durable copy exists. The Vite entry initializes the platform adapter before loading the main game (`src/main.js:95–99`). In a mock of blocked
  IndexedDB, `migrateLegacyLocalStorage()` temporarily loaded a valid old save, removed the original, and could not recover it after adapter restart (`src/platform/storage.js:155–195`). The single-file page has a separate
  export-and-remove path that also removes old entries after a dismissed offer (`src/ui5.js:162–173`). **M, new ticket needed.** Make migration copy-and-verify, retain the source on failure, and test blocked storage and
  declined export on both builds. **Pro:** protects the only known copy. **Con:** retaining old keys until verification requires a rule for stale duplicates.

- **High — MEASURED and READ IN CODE.** Late saves can miss the 300 ms goal, although loads were well within 3 s in the desktop probe. Headless Chromium, landscape 915×412, 1934 fixture, three attempts per setting, in-game
  slot save through completion and slot load through map redraw. Single-file build median save/load **264/137 ms at normal speed** and **280/355 ms at 4× CPU throttle**. Vite medians were **155/123 ms at normal speed** and
  **641/399 ms at 4× throttle**. All three throttled Vite saves took **543–673 ms**. Repacked slot **910,533 B** on both builds. The comparison uses repeated desktop runs with a shared host, and can identify a risk, while
  profiling on the A56 is needed to assign causes and measure phone performance. The single-file page embeds the compression worker source. The Vite page lacks `#codec-src`, so current manual saves use synchronous fallback
  compression (`src/ui5.js:195–211`, `index.html`, `vite.config.js:47–52`). **M, #102 and #141; new ticket if confirmed for the compression change.** Measure the installed APK with an early and late save, including worst
  frame time. Reuse the existing worker on the Vite path if compression dominates. **Pro:** targets visible stalls without altering saves. **Con:** worker packaging and fallback need testing on both builds. Desktop timings
  are not A56 timings.

- **Medium — READ IN CODE.** Migration and budget rules need separate checks. `src/ui.js:91–115` reads raw, V1 and V2 payloads, checks schema/revision, and requires saved entries for each current map province. Enlarging
  the map therefore needs a migration for existing campaigns. Separately, the owner removed the fixed save cap (#261, B70, `CLAUDE.md` Budgets), but `tools/check_century.py:16` still rejects saves over 1,000,000 B and the
  night report still prints it as a budget. **M, #353 before adding provinces, and S, #102/#141 for the test rule.** Migrate old province IDs and keep measuring bytes. Enforce the agreed 300 ms save and 3 s load budgets
  with a defined probe. **Pro:** preserves campaigns and tests the experience the owner asked for. **Con:** stable timing thresholds need controlled hardware or repeated runs.

- **Medium — MEASURED.** Recorded replay is stable across the checked points. The coverage is bounded. [Night run 46303317325](https://github.com/PrinzKutlump/long-century/actions/runs/46303317325), commit `9025271`,
  reported **0 divergences in 24 checkpoints** and packed save **956,357 B**. PR #386's seed-7 CI passed the pinned check. The current repository pin in `tools/state_hash.txt` is
  `d3535d4a5e565061a8a455164242b7256ca9faf355023e27c74f228234713c3b`. One-year physical-device stability is a separate check. **S, #354 and #356.** Keep nightly restart checks and extend the Android probe to a mid-day save
  and a forced error with a useful diagnostic. **Pro:** covers saved player state and gives a report when the app fails. **Con:** adds emulator runtime and test cases that need maintenance.


**MEASURED · same-runtime replay.** Before and after the documentation edit, Node 24.22.3 completed seed 7 Switzerland through 1936 with the same packed-state hash,
`97d9e12e3e2c7c313d61ad100c5d0a8e855d13f85965a1c1c75379d84b9560cc`, and the same 955,703-byte save. The 1936 timings were 135.2 and 118.2 ms/month. Shared-runner timing varied even with identical outcomes.
A separate run using CI's Node major (22.23.5) reproduced the checked-in pin `d3535d4a5e565061a8a455164242b7256ca9faf355023e27c74f228234713c3b` and passed `python3 tools/check_century.py`.
Its 1936 reading was 105.1 ms/month and 955,242 bytes. **INFERRED · medium, S, #141.** Record the exact runtime with results and compare normalized outcomes across supported runtimes. This makes discrepancies reproducible but adds a benchmark run. The cause of the difference remains open.

## 7. Android and release

The APK bundles the Vite app through Capacitor, uses a local HTTPS origin and opens in landscape. The numbered release attaches the Android artifact for its exact commit. The emulator workflow now exercises real game
startup and writes and reloads four saves over 1 MB after a force-stop. Evidence [READ IN CODE] `capacitor.config.json:2–6`, `android/app/src/main/AndroidManifest.xml:12–18`, `.github/workflows/android.yml:28–63`,
`.github/workflows/release.yml:89–114`, `tools/android_save_test.mjs:77–107`. This code covers restart of one installed build. Upgrades between builds and first launch in airplane mode remain separate checks.

- **MEASURED (reported in #368) / READ IN CODE.** Build-109 and build-110 have different signing fingerprints (`b5ee0e3c…` and `d716b83f…`). The numbered and nightly jobs in this snapshot each run `assembleDebug` with no
  shared key configuration (`.github/workflows/android.yml:39–43`, `.github/workflows/night.yml:44–50`). #368 records a signing branch at `da13040` awaiting repository secrets and a review slot. **High, S**, #368 Use one
  privately stored test signing key for both public test channels, compare fingerprints across two CI builds and install over an existing same-key APK with a known save on the A56. Updates can preserve saves. The owner
  must provision the secret and keep a secure backup, and an older build signed with a different key needs a save export/import transition. Verify that export opens before uninstalling. Keep the commercial release signing
  setup separate (#95).

- **READ IN CODE.** The native version is always `versionCode 1` and `versionName "1.0"` (`android/app/build.gradle:6–12`), while the title displays a Vite build number from the workflow environment
  (`vite.config.js:42–43`, `src/ui5.js:17`), and numbered packages are tagged by the release workflow's own run number (`.github/workflows/release.yml:48–54,100–110`). **Medium, S**, #357 Pass one monotonically increasing
  version code and display label through packing, game UI and release metadata. Exercise numbered-to-nightly and nightly-to-numbered update order. Owners can identify the exact build with a single number. Picking a common
  sequence takes coordination across the two builders.

- **MEASURED / READ IN CODE.** In Chromium at 915×412, the production Vite build registered a service worker with 29 precache entries. After switching the context offline, reload, start Switzerland, save slot 1, advance
  one month and reload the slot returned `[true, 0, 1, 0]`. The page made zero external HTTP(S) requests during this probe. A fresh offline web profile showed `ERR_INTERNET_DISCONNECTED`. Vite caches optional media on
  first use (`vite.config.js:174–188`), and the Android app builds from bundled `dist` (`capacitor.config.json:2–6`). No airplane-mode APK run was measured here. **Medium, S**, #354 and #320 Add a first-launch APK
  airplane-mode check and a warmed offline PWA check, including optional-media fallback once it ships. This catches new remote dependencies without interrupting campaigns. It adds a small CI probe and one real-phone check.

- **READ IN CODE.** Ads, billing, test regions and consent are planned in `docs/AI_FEATURES.md:46–48` and `docs/PLAN_1_0.md:234–255`. The current `package.json:14–19` Capacitor dependencies have no ads or billing
  integration. Published Android artifacts are debug APKs, and the numbered one explicitly enables test functions (`.github/workflows/android.yml:28–43`). **High for commercial release, M**, #95, #133–135 and #163 Maintain
  a separate production build and get the offline campaign stable first. Add monetization with the owner-approved rules for timing, consent and offline behavior, then test declines, offline play and purchase restore before
  launch. Keeping these checks separate protects testing and preserves the current offline path. It defers revenue validation. Reconcile the tester targets in #95 and `PLAN_1_0.md:234` against the owner's Play Console
  before announcing a schedule.


## 8. Testing and GitHub Actions

- Quick **READ IN CODE** — `.github/workflows/quick.yml:5–10,26–66` builds the HTML, checks assets and ledger, syntax-checks top-level `src/*.js`, and runs the list in `tests-quick.txt` (including commands and
  save/resume). **MEASURED** — at same commit `65d622d` there were successful [push](https://github.com/PrinzKutlump/long-century/actions/runs/46442146574) and
  [PR](https://github.com/PrinzKutlump/long-century/actions/runs/46442158100) runs.

- Full **READ IN CODE** — `.github/workflows/full.yml:16–30,57–85` shards engine tests and separately checks seed-7 SWI's full-century hash and limits. **MEASURED** — [run
  46442157962](https://github.com/PrinzKutlump/long-century/actions/runs/46442157962) succeeded; superseded [run 46441456148](https://github.com/PrinzKutlump/long-century/actions/runs/46441456148) was cancelled.
  Cancellation alone is not evidence of a flaky test.

- Browser **READ IN CODE** — `.github/workflows/browser.yml:5–16,32–49` requires the `ui` label or manual dispatch and covers layout, Works Board and Build mode. `tools/layout_check.py:21–23` opens the HTML at both
  landscape sizes, at 125%. **MEASURED** — [PL9 browser run 46400738236](https://github.com/PrinzKutlump/long-century/actions/runs/46400738236) passed. [Run
  46442158098](https://github.com/PrinzKutlump/long-century/actions/runs/46442158098) was skipped.

- Android **READ IN CODE** — `.github/workflows/android.yml:28–63` builds and smoke-checks the Vite app, installs the packaged APK, and runs the native save test. `tools/android_save_test.mjs` checks monthly autosave and
  three slots through a force-stop and relaunch. **MEASURED** — [main run 46440133151](https://github.com/PrinzKutlump/long-century/actions/runs/46440133151) succeeded for `8e7b2c2`. That proves an emulator run, while #320
  contains device evidence.

- Nightly **READ IN CODE** — `.github/workflows/night.yml:130–196` runs eight SWI seeds, resume checks, calibration, layout/tap probes/screenshots and a throttled browser benchmark. The separate `stress.yml` defines wider
  seat/fuzz runs. **MEASURED** — [nightly 46303317325](https://github.com/PrinzKutlump/long-century/actions/runs/46303317325) reported 0/24 resume divergences, 146.1 ms/month in 4× Chromium and 956,357 B packed save. It
  failed at `tools/coord.py audit` ([checks job](https://github.com/PrinzKutlump/long-century/actions/runs/46303317325/job/141472930448)); ledger check, bench, probe, publishing, Pages and stress passed. Local `coord.py
  audit` could not run because `gh` had no credentials.


- **High / M · #141, #355.** **READ IN CODE** — existing SVG-oriented tap and map probes use standalone HTML (`tools/map_probe.py:22`, `tools/tap_probe.py:14`). The nightly tap jobs still set portrait sizes 360×740 and
  390×844 (`.github/workflows/night.yml:168–171`), even though the landscape layout test defaults are correct. Move those probes to the installed Vite runtime and landscape touch fixtures, then trigger browser CI for
  changed UI/build files. Benefit: representative map coverage even when a label is missing. Tradeoff: wider coverage consumes extra runner minutes.
- **High / M · #349, #350, #102.** **INFERRED** — a green emulator/desktop suite can coexist with the A56 owner's 11–22 FPS result (#320, #413). Keep the automated render and resume checks, and require on-device proof
  while days run at matched map settings. Keep the 4× browser number separate from Node timing and from real phone frame timing. Benefit: a repeatable release decision. Tradeoff: the A56 measurement needs the owner's test
  time.
- **Medium / S · #355 or new CI follow-up.** **MEASURED** — quick ran twice for one same-repository commit above. Consolidate trigger overlap while preserving the required check on every PR update and retain a path for
  contributor PRs. Benefit: fewer repeated checks. Tradeoff: branch protection can wait indefinitely if its expected check name changes or a trigger excludes a PR.
- **Medium / S · nightly coordination checks.** **MEASURED** — the latest retrieved night report is already red despite the playable builds publishing. Confirm the current audit finding against board #1 before triaging it.
  Benefit: separates workflow hygiene from game failures. Tradeoff: keeping the checks result visible can mark the overall report red while phone builds are usable; retain the per-job table.

**MEASURED — #406 status clarification.** The handover describes it as failing checks. At the current open PR head `89804ab`, [browser](https://github.com/PrinzKutlump/long-century/actions/runs/46348624047),
[full](https://github.com/PrinzKutlump/long-century/actions/runs/46348617064), [quick](https://github.com/PrinzKutlump/long-century/actions/runs/46348617106),
[coord](https://github.com/PrinzKutlump/long-century/actions/runs/46348617331), and [Android](https://github.com/PrinzKutlump/long-century/actions/runs/46296487148) passed. The one failed job in the PR's [night
run](https://github.com/PrinzKutlump/long-century/actions/runs/46348617110/job/141616712740) was the same coordination audit. A56 FPS still needs to pass #320.

## 9. Work tracking and the open queue

**MEASURED · what works.** The November 30 snapshot from the public GitHub issues endpoint, both pages at 100 per page, contained **143 open issues before this analysis ticket**, including **137 implementation tickets**
and six discussion, intake or report issues (#1, #167, #261, #264, #267, #413).
Four open PRs were excluded. Of the 137, **128 had the Codex label**. The “100” is the figure in an earlier #413 comment. Counts by milestone label were M0 2, M1 32, M2 47, M3 26, M4 1, and 29 outside those five labels.
The pre-review board #1 showed 21 ready, 3 claimed, 4 in review and 109 backlog, totalling 137. The two M0 labels are the phone check #320 and recurring review #166. Only the former is a playable-build acceptance test.

**MEASURED.** `python3 tools/ledger.py --open` returned 77 rows (9 missing, 23 partial and 45 unverified, corroborated by #1). `python3 tools/coord.py audit` returned `audit ok` using anonymous public GitHub reads after the local GitHub CLI requested login.
**READ IN CODE.** The audit checks ledger links, intake and plan identifiers. It does not check feature behavior, issue order, duplicate acceptance tests or whether an APK plays well (tools/coord.py:231–249). The board computes stale claims separately (tools/coord.py:196–203).

- **READ IN CODE · high.** #397's intake was closed after linking B82 to #398 and merged #399. Actual file preparation #401 and trial images #402 remained open. #413's later handover gives #166 to Codex despite the issue
  title and the work order's opening paragraph assigning Claude. S, #166, #359. Keep one current handover, distinguish planning, files delivered and owner acceptance. Advantage: no second implementation of a finished plan.
  Cost: someone verifies each link in weekly review.

- **MEASURED · high.** The #413 handover's failing-check language is a snapshot. #407 reports 144/0 on Vite Build mode after rerun. #406 has a preview APK and separates the intake audit failure from the green
  quick/full/browser checks in its PR comment. Neither comment supplies a passing A56 Atlas measurement. S, #349, #141, #365. Put the latest run, independent review and device result on each ticket separately. Advantage:
  no repeat repair for an old failure. Cost: one short status update per build.

- **READ IN CODE · high.** #376 is ready-labelled although the owner still has to approve the design. #353 has M2 and ready labels but must precede a province expansion. #14 is ready/M1 while PLAN_1_0.md:192 moves it to M2
  and #413 lists it after game work. S, #166, #346. Mark design approval as a dependency, move migration ahead of changed province IDs, and run data acquisition alongside or after the phone gate. Advantage: fewer abandoned
  campaigns and wasted UI changes. Cost: real coastlines or construction options arrive later.

- **READ IN CODE · medium.** #8 would reject earlier save epochs, while #353 promises migration of campaigns across a map expansion. #96 and #358 both use SEC1 but cover commercial security and imported save text
  respectively. #379's near-term port rendering and #149's sea-zone simulation also differ. S, #8/#353, #96/#358, #379/#149. Agree which save versions are supported and disambiguate names; keep distinct acceptance tests.
  Advantage: prevents conflicting work. Cost: one explicit compatibility policy and a little triage.

- **READ IN CODE · medium.** #375 absorbs the earlier phone LAND6 work (#316, PLAN_1_0.md:162); #227 is the tablet variant. #300 automates asset checks; #301 is later creative work, as the correction on #413 confirms. #391
  is the first measured economy fix and #393 is conditional on its result. S, #166. Keep one phone layout owner, preserve the tablet and media tickets, and hold #393 until measured. Advantage: avoids duplicate
  implementation. Cost: leaves some tickets parked.

- **INFERRED · low.** #261 and #267 keep the original owner requests, and #264 records an earlier failed night. Their open state alone gives no evidence of three current release defects. #359 is documentation and #360
  cross-seed analysis, both explicitly outside #413's implementation order. S, #166, #167. Link acceptance or the relevant failing job before archiving historical issues. Advantage: a shorter actionable queue with the
  decision trail intact. Cost: each proposed closure needs verification.


**Queue disposition, inferred from issue bodies, labels and #413.** Keep #320 active and #166 recurring. Use the two-week plan below for the first part of M1. Keep the remaining game, content and store work in its original ticket until it blocks a named check.
There were no claims marked stale in the board snapshot. #102, #368 and #401 had branch activity within about a day. An old title, an M2 label or an overlapping word is insufficient evidence to close anything. No issue in the backlog was altered by this review.

**MEASURED · inventory behind the counts.** All 137 tickets in the pre-review snapshot appear once. Numbers below are GitHub issue IDs. Milestone groups follow the labels in the two-page public issue listing discussed above.

| Milestone | Open tickets |
|---|---|
| M0 (2) | 166, 320 |
| M1 (32) | 14, 102, 105, 106, 107, 108, 112, 114, 115, 116, 141, 144, 289, 346, 349, 350, 354, 355, 356, 357, 365, 368, 373, 374, 375, 376, 377, 378, 379, 380, 401, 402 |
| M2 (47) | 56, 61, 68, 69, 83, 85, 91, 92, 93, 94, 118, 119, 120, 121, 122, 124, 126, 130, 131, 136, 143, 145, 148, 149, 150, 170, 174, 175, 187, 188, 189, 190, 192, 193, 194, 227, 290, 299, 300, 301, 319, 353, 358, 359, 360, 391, 393 |
| M3 (26) | 6, 8, 10, 13, 46, 47, 49, 54, 64, 75, 76, 95, 96, 97, 101, 133, 134, 135, 139, 163, 165, 176, 191, 195, 196, 252 |
| M4 (1) | 164 |
| Outside M0–M4 labels (29) | 5, 9, 11, 26, 39, 40, 41, 42, 43, 45, 65, 66, 67, 70, 84, 86, 109, 110, 111, 113, 117, 123, 127, 128, 129, 132, 140, 229, 253 |

## 10. Art and music

**MEASURED.** `python3 tools/assets_check.py` returned `assets ok (3 items, 118 KB)`. ImageMagick `identify` found three sRGB WebP style samples: map frame 854×480 (46,460 bytes), event scene 854×480 (57,262 bytes), and
army token 512×512 (17,168 bytes, no alpha). The contact sheet shows a consistent sepia palette, a legible shield silhouette and an event scene with foreground and background; the samples are explicitly approved for style
in `docs/ASSETS.md:67–78`. `git ls-files` found zero recorded audio files. The measured Vite output contained no event, terrain or music media; `src/platform/assetManifest.js:3–8` initializes the runtime picture registry
with no configured entries.

- **READ IN CODE.** The checker verifies hashes, licence strings and some source fields. It still enforces the 400 KB aggregate cap (`docs/assets.json:9`, `tools/assets_check.py:8–44`), although `docs/ASSETS.md:77–78`
  replaces it. It does not inspect dimensions, audio channels or sampling rate, stem timing or the exact AI model. Its reviewer field accepts any nonempty text, including the sample entries marked “owner review pending”
  (`docs/assets.json:15–19,26–30,37–41`). `test_art_budget.js:13` measures the single HTML, not packaged media. **High when the first production batch arrives, M**, #401 plus a new ticket for media validation/budget if
  needed Use separate manifest statuses for samples and approved assets. Check required model/provenance, established file dimensions, format, audio channels/rate and approximate size. Keep style, historic details and
  provenance acceptance in human review. This catches objective quality misses before merge. Media inspection adds tooling, and the phone benchmark should set the new size limits rather than guessing them.

- **READ IN CODE / INFERRED.** The first Flow review found letter-like marks on paper and a ship hull and updated the prompt card (#411, `docs/IMAGE_PROMPTS_EVENTS.md:4,36–39`). Image delivery is split between the photo
  checklist and runtime paths: `docs/ASSETS.md:80–83` instructs adding files under `assets/`; Vite's runtime expects URLs in `public/assets/pictures/` (`src/platform/assetManifest.js:3–8`, `vite.config.js:177–182`). Passing the
  manifest alone can leave images out of the APK. **Medium, M**, #401, #402, #130 Complete the 12-picture trial with the revised prompt and record the named model and review per image. Add one test that opens an approved
  image from the packaged build and exercises the fallback when it is unavailable. A pilot catches style, terms and packaging problems before mass production. Reviews and redos take time, and fewer approved images mean a
  smaller first library.

- **READ IN CODE / INFERRED.** The synth fallback already has three mood channels and starts muted. The recorded-stem table is empty. The future file loader starts each decoded stem when its own request finishes and keeps
  old loop sources in its cache, so alignment and memory become risks once files arrive (`src/ui_music.js:1–20,34–47`). There are two audio paths with separate playback code (`src/platform/audio.js:17–23`,
  `src/ui_audio.js:27–38`). At 48 kHz stereo with 32-bit decoded samples, three 60–90 s stems calculate to about 69–104 MB decoded, before artwork or other tracks. **High before shipping layered audio, M**, #299, #143,
  #189, #190 Arrange one approved public-domain piece, start all three stems from one audio clock, release the old buffers on transitions and check the loop, backgrounding and mute on the A56 with one layered scene. This
  proves the quality rule and gives package/memory data before producing all tracks. It delays the full soundtrack and may require shorter loops or fewer concurrently loaded stems.


## Decisions for the owner

All choices below are **INFERRED** proposals. The issue beside each decision records the constraint.

- Which Atlas setting should ship? #320, #350 Keep the clearest setting that passes the running-and-panning A56 gate. It preserves readable labels, but requires controlled phone comparisons. If none pass, approve a
  temporary lighter Atlas profile and retest. It can preserve responsiveness, but you lose detail. A renderer switch would need separate evidence (#253).

- What should stay on screen? #375, #378 Reserve 55% for the map on everyday panels, keep touch targets at 44 px, and put long tables behind Details. Orders stay grounded on the map, but comparing many rows takes another
  tap. Offer a deliberately expanded, dismissible detail view. It can show more information at once, but covers the map until closed. Decide explicitly whether this is an exception.

- How much building automation in the first test? #376 Approve a one-time “Build best” order, preview and queue first. It is easy to understand and undo, but must be repeated. Try standing rules, reserves and payback
  limits immediately. They save effort over a century, but mistakes can repeat and the rules need more testing.

- Which saves must survive? #8, #353, #368 Support existing test campaigns through signing and map changes, with export before a one-time key change. Testers retain invested time, but migration takes engineering effort.
  Declare a clearly dated compatibility break for a specified old epoch with advance export guidance. The loader becomes simpler, but some campaigns may be playable only in an older build.

- How broad should the first playable slice be? #150, #126, PLAN_1_0.md:202–205 Approve a small set of sourced events, projects and meaningful choices across contrasting nations. It is cheaper to test whether choices
  matter, but fewer nations get polish initially. Release larger reviewed catalogues earlier. They showcase breadth, but inaccuracies and choices without effects become more expensive to find.


## Proposed two weeks, 30 November–13 December

These are **INFERRED** priorities, conditional on observed results. #413 sets map-first direction and #320 defines the phone checks. Keep campaigns and offline play working throughout. A missed phone gate stays open across the date boundary (#346).

1. **Days 1–2 · baseline the A56 and protect the visible map.** Use the same save, month, Europe view, zoom, army count, speed, Performance setting and build identity for #349 and #350. Compare running and paused, panning and stationary. Start #375 at 640×360 and 915×412.
   Benefit: isolates which change helps and catches a width regression immediately. Cost: one short owner phone session and comparable screenshots.
2. **Days 3–4 · patch the measured map costs and test the real app.** Review #406, use #407 to test the packaged path, compare graphics settings, then remeasure. Check the five failing panels, rail footprint, 44 px controls and a real construction tap. #141, #349, #350, #375.
   Benefit: visible progress in the two failed checks. Cost: other map features wait while the same scene is tested repeatedly.
3. **Days 5–7 · decide M0 from an installable build.** Require at least 30 fps while days run and the owner pans, the five-second floor specified in MAP_STANDARD.md:30, and at least 55% usable map width on each ordinary
   panel. Verify save, quit, manual and automatic reload, one in-game year without a crash, and record the Pixi go/no-go. #320, #365.
   Benefit: one pass/fail record that a non-programmer can verify. Cost: real phone time. On failure, repeat the failing measurement before moving on to clock or map expansion.
4. **Days 8–10 · make each day predictable.** If M0 passes, use #102's late-game profile to choose #391 work and start the clock/scheduler #105/#106. Record ordinary-day and month-boundary times separately, at x1 and a
   faster setting. Retain save/resume checks. #108, #112, #377 follow verified scheduling.
   Benefit: smooth time advance with evidence at the slow boundary. Cost: order-sensitive changes may need several regression runs. If M0 is still red, spend these days on its measured bottleneck.
5. **Days 11–14 · play one short campaign and repair what interrupts it.** After design approval try #376's first order from the map. Check ship and rail placement (#379/#380), signing and update recovery (#357/#368), and
   one meaningful economic or diplomatic choice with two different nations. Queue #353 before changing province IDs.
   Benefit: tests whether repeat play feels worthwhile and survives an update. Cost: detailed art and broader simulation work stay parked. Run the existing weekly review #166 and publish measured results against #320.

**Follow-ups for approval only.** The strongest candidates for separate tickets are isolating damaged native slots and safely committing browser save migrations (§6), plus a historical decision wording review (§4).
The Vite save compressor, build-list consolidation, runtime-independent replay and CI trigger issues in §§5–8 can first be scoped against the named existing tickets. No additional implementation issues were created.
