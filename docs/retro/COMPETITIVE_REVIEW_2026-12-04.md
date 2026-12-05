# Competitive analysis review, 4 Dec 2026

Written by Claude for the owner (Owner request #552, ticket #553, ledger B90). It reviews the document "The Long Century Competitive Analysis" (about 5,900 words, supplied by the owner in the claude.ai chat), checks its claims against `main` at `b4beab6`, describes where the project stands, and recommends changes. Nothing in the plan or the game is changed here. Every scope change below waits for an owner decision (section 6).

## 1. What the document is, and how far to trust it

- It reads like an AI deep-research report. It invents three rival studios (Vanguard Interactive, Iron & Crown Studio, Sovereign Narrative Works). **They are not real companies.** They are three strategies: a mobile sandbox, a Steam PC strategy game and a political-drama hybrid.
- It says itself that it could not read our source files. It worked from the folder listing and a brief, so several repo facts are out of date (section 2).
- **The revenue table is a set of assumptions, not a forecast.** Each rival is given an install or sales count (for example "10% of Dummynation's 4 million"), and the ROI follows from that guess. The "-78% ROI" for an English-only Android game assumes 45,000 installs; nothing measures that. Use the table to compare shapes of strategy, never as targets.
- The useful parts are the market evidence it cites: incumbent games' prices, ratings and player complaints; store fees; retention and wishlist benchmarks; store rules on chat and user content; and free tooling. Those are checkable and mostly fit what is known.

## 2. Fact check against the repository

| Claim in the document | Verdict | What the repo shows |
|---|---|---|
| Deterministic engine, one command path, hash checks, large test suite | **True** | `execCommand` in `turn.js`; seed-7 hash pinned; 40+ `test_*.js` files, night stress tier. This is the project's strongest asset |
| `ai.js` is only 2.6 KB, so the AI is too thin | **Partly true** | `ai.js` is 2,648 bytes, but AI decisions also live in `build.js` (aiBld), `diplo.js` (aiGuarantees, aiPeace, aiWarMonth), `mil.js` (aiRecruit, aiGens, aiMob), `theatre.js` (aiStances, aiStations, aiNavy), `modern.js` and `programmes.js` (one evaluator for adviser and AI). The real gap: the unified evaluator AI1–AI6 is not built yet, and AI war behaviour is out of band (24 Nov stress run: 44 wars per century, 3.5 in the 1830s against 0 in history, longest war 337 months) |
| Interface split across `ui.js`–`ui9.js` with no clear state boundary | **True** | Rebuild planned as AND8 (#92), UIR1 (#145), UIR2, UIR3 in Wave 2; VM1 (#480) defines the map's fixed summary |
| PixiJS v8 may crash on WebGPU; force WebGL | **Already done** | `src/ui/pixiMap.js` line 96: `preference: "webgl"` |
| 184 provinces growing to about 400 | **True** | `data/provinces/plan.csv`, HP1 #147; saves need SAVEMIG1 #353 first |
| Empty `public/assets` | **Mostly true** | 4 files under `public/assets`. Pictures (IMGB1 #402, about 105 pictures) and music (MUS1 #94) are under way |
| Deep flavour for only 5 hero nations | **True** | By design for 1.0 (PLAN_V3 §3); events H6 #56 and flavour packs come later |
| No localization | **True, and not in any plan** | All text is written directly in `ui*.js` and `events.js`. No ticket mentions translation or language |
| No short scenarios | **Planned** | SC5 (bookmarks 1861, 1871, 1914) is in the 1.0 release list; SC1 Punjab grain tutorial in the alpha |
| No onboarding | **Partly** | Coach cards and guide exist (`ui2.js`, `ui_opening.js`); SC1 tutorial planned |
| No sharing or replay export | **True** | No ticket |
| No telemetry | **True** | Only crash reports with consent (CRASH1 #163, M3) |
| Android only | **True, by owner decision** | B20: Android first. No ticket for Steam, PC or iOS |

## 3. Where the project stands (4 Dec 2026)

- **Speed of work is high.** 140 pull requests merged since 27 Nov; 156 open tickets; 21 open pull requests, 17 of them waiting for review.
- **Gates are not yet passed.** The Wave 1 gate is open (ROADMAP §2 status register). The M1 checks on the A56 (saves after restart, 30 fps pan with days running, speeds 1–5) are still to be proven. MAP0, the map engine choice, waits on VM1.
- **The plan's 1.0 has grown.** Plan v3.1 (B88) defines 1.0 as Wave 3A done plus the release tickets, with "no scope cut". `PLAN_1_0.md` still names a Google Play launch around 12 April 2027. The date has not been rechecked against the larger scope.
- **Part of the work goes to the factory, not the game.** Nine of the 17 pull requests in review are CI and test extensions (XT7–XT15). Useful, but none moves a player-facing gate.
- **The commercial layer is the document's "baseline":** Android only, English only, free download with rewarded ads and one unlock (price not set; $4.99 suggested). Revenue is also blocked on an open owner check of government service conduct rules (`PLAN_1_0.md` §8).

**Trajectory in one line:** the engine is trustworthy and the team ships fast, but the things players see first (map, look, first minutes, language) are still ahead, and the launch scope keeps growing while the market plan stays at the weakest setting the research describes.

## 4. Recommendations

Ordered by value for cost. "Fits" names the plan ticket it would attach to.

| # | Recommendation | Why (evidence) | Cost | Fits | Owner decision? |
|---|---|---|---|---|---|
| R1 | **Make the game translatable now, translate later.** Every new or rebuilt screen reads its text from a string table (`t("key")`), starting with the UIR1/AND8 rebuild. Choose fonts that cover Latin, Turkish, Cyrillic and Arabic script | The document's strongest market point: strategy players in Brazil, Turkey, Russia, Indonesia and the Arab world are large audiences; untranslated games score lower. Adding a string table while screens are rebuilt is cheap; adding it after 1.0 means touching every file again | S now (rule + helper); M per language later | AND8 #92, UIR1 #145 | Yes: adopt the rule; pick first languages (suggest Turkish, Brazilian Portuguese, Spanish, Russian, German) |
| R2 | **Treat the first 10 minutes as a gate.** A new player reaches a real decision within 60 seconds and finishes SC1 without help. Measure it in the owner play session | AoH3's mobile drop is blamed on price, size and no tutorial. Retention data in the document: median day-7 retention under 4% | S | SC1, §3.5 play session | Yes: add the check to the alpha gate |
| R3 | **Fix AI believability before adding systems.** Build AI1 first in Wave 2, make CA1 (#548) war counts a 1.0 blocker, and show a warning meter before an AI declares war (relations and threat with the reason) | The most common complaint across AoH2, AoH3, Victoria 3 and MA 3 is AI that is passive, random or wars that come from nowhere. Our stress numbers show the same risk | M | AI1–AI3, CA1 #6, CAUSE1 #122 | Warning meter only (UI) |
| R4 | **Keep bookmark starts in 1.0** (SC5: 1861, 1871, 1914), and allow a 20–30 minute "short campaign" goal on each | Phone sessions are short; a 100-year campaign is long. The engine's determinism makes bookmarks cheap: a calibrated seed saved at a date | M | SC5 | Yes: confirm SC5 stays in 1.0 |
| R5 | **Cut late-game clicking.** Let the minister run an area (building, budget, recruitment) with the same evaluator the AI uses; the player can take it back at any time | Victoria 3 convoy clicking and AoH3's building clicker are top complaints. Our evaluator already ranks every building (`ui9.js`) | M | BUILD2 #376, AI2 | Yes: it changes play |
| R6 | **One sharing feature after 1.0:** a newspaper front page or an end-of-century map as an image; a short vertical timelapse video later | Free word of mouth. Determinism makes a replay small: each border change is about 6 bytes, a whole century about 10 KB compressed | S (image), M (video) | NEWS1 #119, PROG1b #139 | Yes: 1.1 scope |
| R7 | **Plan a PC build on Steam after the Play launch.** The Vite web build already runs on desktop; a desktop wrapper and a store page cost little. Open the Steam page at the alpha to collect wishlists | Two of the document's three strategies earn most from Steam; strategy players on PC pay more; wishlists take months to build | M | new ticket after 1.0 | Yes: platform choice; needs the conduct-rules check first |
| R8 | **Opt-in play statistics with consent**, queued offline: tutorial finished, year reached, session length, unlock screen seen | Without numbers nobody can tell whether R1–R6 work. Free tiers exist | S | CRASH1 #163, REV3 #135 | Yes: privacy and consent |
| R9 | **Price: one unlock, regional prices, rewarded ads only; no energy, story points, loot boxes or chat** | Players punish high mobile prices (AoH3 at $8.49) and paywalls; store rules on user chat and loot boxes add work | — | REV1 #133 | Yes: price |
| R10 | **Map: stay near 400 provinces.** Keep the document's GPU province-ID texture (one texture holds every province's id; colours and taps read from it) as the fallback to test in MAP0 or MAP6 only if the A56 misses 30 fps | 2,500 provinces is a PC game; at 400 the current renderer may be enough, and only an A56 number can decide | — / M | MAP0, MAP6 #503 | No (already the owner's rule) |
| R11 | **Protect the gates.** No new CI or process tickets until the Wave 1 gate and the M1 phone checks pass; reviews of player-facing PRs first | 9 of 17 PRs in review are CI extensions while the phone gate is unproven | — | weekly review #166 | Yes: a work-order rule |

## 5. What not to take from the document

- **2,500 provinces** or a PC-first redesign: against the phone rule (B61) and the A56 budget.
- **A political-drama pivot** (Suzerain style, 12 hero campaigns, a million words): a different game and a huge writing load. Our newspaper and events give some of the same feel at lower cost.
- **12 languages at launch:** do R1's rule now, then two to five languages after 1.0 based on R8's numbers.
- **Live chat, shared scenario browsers, mobile mods with code:** store rules then require moderation, reporting tools and age gates.
- **Story points, energy, timers, loot boxes:** clash with offline-first and with the players we want.
- **Switching to Tauri, Weblate, PostHog and similar now:** fine tools, but each is a new system to run. Adopt one only when its ticket starts.
- **The revenue numbers** as goals or promises.

## 6. Owner decisions

- [ ] R1: adopt the string-table rule for every rebuilt screen; choose the first translation languages (after 1.0).
- [ ] R2: add "first decision within 60 seconds, SC1 finished without help" to the alpha gate.
- [ ] R3: add the war warning meter; make CA1 war counts a 1.0 blocker.
- [ ] R4: keep SC5 bookmarks in 1.0.
- [ ] R5: minister automation per area (changes play).
- [ ] R6: share image in 1.1; timelapse video later.
- [ ] R7: Steam (PC) after the Play launch, store page at the alpha. First settle the conduct-rules check in `PLAN_1_0.md` §8.
- [ ] R8: opt-in play statistics.
- [ ] R9: unlock price.
- [ ] R11: freeze new CI and process tickets until the Wave 1 and M1 phone gates pass.

Each approved line becomes a ledger row and a ticket through a plan PR (COORDINATION §4 rule 5).
