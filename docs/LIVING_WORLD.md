# Living world: daily clock, a map that moves, and presentation

Status: design, 27 Nov 2026 (Claude). Owner decisions behind it: the game is **not a text simulator** (B29); the monthly tick is **replaced by a daily tick for every feature and engine system** (B24); a loading screen with history (B30), a newspaper (B34), a progression system (B35), a date controller (B36) and progress indicators (B37). It changes `docs/DESIGN.md` §2.1 (turn contract), §7 (war), §11 (interface) and MASTER_PLAN rules 3 and 14; those files are updated by the tickets below, not silently.

## 1. What changes, in one table

| Today | After this plan |
|---|---|
| One month per turn, an End month button | A running clock, one day per tick: pause, speeds 1–5, the date always on screen (DAY8, B36) |
| Every system runs once a month | Every system runs on the daily clock; heavy ones are spread over the month (§2.2) |
| Armies are numbers inside a theatre | Armies and fleets have a position, move day by day along roads, railways and sea lanes, and are drawn on the map (§3.2) |
| Buildings are lists in a sheet | Railways grow segment by segment on the map; factories, forts, ports and great works appear with scaffolding while built (§3.3) |
| An SVG map of coloured shapes | A graphics-chip map (PixiJS): terrain, rivers, sea, cities by size, borders that move, fronts, animation (§3.1) |
| Dispatches and toasts | A period newspaper, event pictures, a loading screen with history (§4) |
| Plain numbers | Progress bars and causal breakdowns on every number that grows or changes (B33, B37) |

## 2. Daily clock (B24)

### 2.1 Time

- `G.day` = days since 1 January 1836 (real calendar, leap years). Date helpers from AI Studio's `src/engine/state.ts` (`isLeapYear`, `getDaysInMonth`, `getCalendarDateState`) are reused.
- `G.t` (the month index read in about 270 engine places and 88 interface places) becomes a value **derived from `G.day`** during the conversion, so old code keeps working while each system moves over. It is removed at the end (DAY9).
- Every duration becomes days: build times, research, treaties ("24 months" → an end date), war goals, debts, cooldowns.

### 2.2 One scheduler, three kinds of system

Each system registers how it runs. All run inside the daily tick, in the fixed causal order of DESIGN §2.1 (infrastructure and access → production → trade → prices → wages, taxes, investment → construction → pops → politics → research → diplomacy and war), from one seeded `rng()`.

| Kind | Runs | Systems | Why |
|---|---|---|---|
| **Daily** | every day, whole world | movement of armies and fleets, battles, sieges, supply, blockades, construction progress, treasury cash flow, event and decision timers, diplomacy offers, date-bound history | They change what the player sees on the map from one day to the next |
| **Staggered daily** | every day, 1/30 of the provinces or nations each day (each has its own day of the month) | production and consumption, pop growth and migration, needs and standard of living, radicalism, research points, AI thinking | Same total work as today spread across the month, so a day costs about 1/30 of a month and nothing jumps on the 1st |
| **Daily, smoothed** | every day with small steps | prices and market clearing, interest groups' clout, legitimacy | A daily step of 1/30 of today's monthly change keeps the same speed without spikes |

Conversion rules (so the first daily build plays like the monthly one before rebalancing):
- A rate per month becomes a rate per day: `× 1/daysInMonth`.
- A chance per month becomes a daily hazard: `1 − (1 − p)^(1/daysInMonth)`, same expected count.
- Monthly reports (budget, trade, news) become summaries of the last 30 days.

### 2.3 Budgets, saves, tests

- Budget: at most **4 ms per day** in Node at 1926–36 (≈ 120 ms per month, inside today's 130 ms), checked by the stress tier; the clock shows a day at most every 50 ms at top speed on the A56.
- Saves: a new save epoch; `G.day` stored; old saves are refused with a clear message (alpha rule, MASTER_PLAN rule 6).
- `century.js`, the stress tier and every `test_*.js` that counts months switch to days; the seed-7 hash changes once per DAY ticket, each stated in its PR.
- Calibration: after DAY5–DAY7 the §T targets are re-run; results must land in the same bands (DAY9).

## 3. A map that moves (B29, B20, B7)

### 3.1 Renderer

PixiJS on the graphics chip (go/no-go on the A56: #81 AND4; Godot only on no-go). Layers, bottom to top: sea and terrain (relief, rivers), provinces (owner colour, occupation hatching), borders, infrastructure (railways, ports, canals), cities sized by population, buildings, units and fleets, fronts and battle markers, labels, selection. Zoom levels decide what is drawn (level of detail), so a phone stays smooth.

### 3.2 Armies and fleets that move

- Each army and fleet has a position (province or sea zone) and, when moving, a path and a progress in days. Travel time depends on terrain, roads, railways (much faster), rivers, season and supply; fleets follow sea lanes and straits.
- On the map a unit token (sprite by type: infantry, cavalry, artillery, guards; ships by class) slides along its path each day; battles show where they happen and how they go; sieges show around the fort.
- **Command (owner decided 27 Nov, B57): theatre orders, made enjoyable.** The player never drags single armies; the theatre's orders move the armies, which march and sail visibly on the map. Controls:
  1. **Draw the plan on the map:** drag an arrow from a theatre's front to a target province (attack), tap a province to hold it (defend), or circle a region to occupy; the theatre turns the arrow into marching orders.
  2. **One-tap stances** on the theatre card: attack, hold, fall back, siege, with the expected result in words ("likely to take Lombardy in about 40 days, losses moderate").
  3. **Tap an army** to see its men, morale, supply, general and destination; swap the general or send reinforcements from there.
  4. **Battle moments:** a short battle view on the map (units clash, the front bends), the result in the newspaper; auto-pause is optional.
  5. **Advice and undo:** the minister's suggested order is one tap; an order can be changed until the armies set off.

### 3.2a 2.5D look (owner decided 27 Nov, B56)

The map is 2D with depth: shaded relief and hills, rivers and coasts with soft shadows, a slight camera tilt at close zoom, cities and buildings drawn as small illustrated pieces standing on the map, unit figures (not flat counters) that walk, ride, haul guns and sail, with flags, dust and smoke. Far zoom shows national colours and front lines for clarity; close zoom shows the detail. A 3D globe or battle scenes can be added later without changing the game logic.

### 3.3 Building and infrastructure on the map

- Railways: each segment is drawn as it is finished; a moving train runs on finished lines.
- Factories, mines, forts, ports, naval bases, great works: an icon in the province, with scaffolding and a progress ring while built (B37), its level shown by size.
- Cities grow and shrink with population; canals open on the map (Suez, Panama, Kiel).

### 3.4 Art

All sprites, icons and terrain art are our own, AI-made (owner 27 Nov, B42, with prompt on record) or CC0/public domain, each listed in `docs/ASSETS.md`. One unit sprite style for the whole game, designed first (MED1 #93).

## 4. Presentation

| Feature | What the player sees | Data and rules | Ledger |
|---|---|---|---|
| **Date controller** | Date with day, month, year; pause; speeds 1–5; auto-pause on wars, events and finished buildings (each switchable) | Speed = days per second; pause states saved | B36 |
| **Loading screen** | A historical picture of the era or the chosen nation, a real quote with speaker, year and source, and a short "did you know" fact; a progress bar while loading | Quotes and facts in a data file, each with its source; only quotes published before 1929 by their authors (public domain); pictures public domain (museum collections), our own art or AI-made scenes (B42), each in `docs/ASSETS.md`; no invented quotes | B30, B37 |
| **Newspaper** | A front page every week or month: headlines about wars, treaties, inventions, elections, disasters and the player's deeds, in period style, with a masthead per nation | Built from the game's own events and numbers; each headline links to the event or province | B34 |
| **Progression** (owner chose all three, 27 Nov) | 1. Six eras (1836 Revolutions, 1850s Railways, 1870s Nations and Empires, 1890s Steel and Electricity, 1914 Great War, 1920s Interwar) that change the map style, units, music, newspaper and options. 2. National milestones and a beat-history score per campaign. 3. A player profile that unlocks scenarios, flavour nations and cosmetics, with optional online weekly challenges and leaderboards | Eras arrive when the world reaches them; score from the history ledger (UI12); paid items cosmetic only | B35 |
| **Progress indicators** | Bars and rings on construction, research, programmes, war score, unification and loading | Read from existing progress values | B37 |
| **Causal breakdowns** | Tap any key number to see the 2–3 biggest causes | One breakdown function per number | B33 |

## 5. Tickets (in order)

Stage A (stable base) comes first: the daily conversion multiplies any existing bug in saves or money (FX1, SV4).

| ID | Ticket | After | Done when |
|---|---|---|---|
| DAY0 | This design approved; DESIGN §2.1, §7, §11 and MASTER_PLAN rules 3 and 14 updated | — | Owner approves (command model chosen 27 Nov: theatre orders, B57; 2.5D map, B56) |
| DAY1 | Calendar and clock: `G.day`, date helpers, `G.t` derived, durations as dates, save epoch, tools in days | DAY0, FX1, SV4 | Same outcomes as monthly in a 1-day-per-month mode; hash change stated |
| DAY2 | Scheduler: systems register as daily, staggered or smoothed; causal order; one rng | DAY1 | Registry test; month made of 30 daily steps reproduces DAY1 in bands |
| DAY3 | Movement and war daily: positions, paths, travel time, battles on contact, sieges, supply, blockades | DAY2 | War counts and lengths in bands; armies never teleport |
| DAY4 | Construction daily: progress per day, completion dates, railway segments | DAY2 | Same build counts per decade in bands |
| DAY5 | Economy daily: staggered production and consumption, smoothed prices, daily cash flow, 30-day reports | DAY2 | §T economy targets in bands; no phantom income |
| DAY6 | Pops, society and politics daily (staggered); dated elections | DAY5 | Population, literacy, reform counts in bands |
| DAY7 | Research, diplomacy, events and AI daily; hazards converted; each nation thinks on its own day | DAY2 | Event counts, programme dates, war frequency in bands |
| DAY8 | Date controller and time UI: pause, speeds, auto-pause rules, date on screen | DAY1 | Owner check on the A56 |
| DAY9 | Remove `G.t`; rebalance; 4 ms/day budget; stress tier green | DAY3–DAY7 | Stress tier green; calibration in bands |
| MAP1 | PixiJS map renderer with layers and level of detail (extends AND4 #81) | AND4 go | Pan p95 ≤ 25 ms on the A56 |
| MAP2 | Armies and fleets drawn and moving, battles and sieges shown | DAY3, MAP1 | Owner check |
| MAP5 | Theatre controls on the map: draw-an-arrow orders, one-tap stances with expected result, army card, battle moments, order undo (§3.2) | MAP2, DAY3 | Owner finds it easy on the A56 |
| MAP3 | Infrastructure and buildings on the map, scaffolding, trains | DAY4, MAP1 | Owner check |
| MAP4 | Fronts, occupation, cities by size, canals | MAP2 | Owner check |
| LOAD1 | Loading screen: pictures, verified quotes, facts, progress bar | MED1 | 50 quotes and 50 facts with sources; owner check |
| NEWS1 | Newspaper front page from game events | DAY7 | Owner check |
| PROG1a | Eras that change the campaign | DAY7, AIS6 | Eras arrive in historical windows across seeds |
| PROG1b | National milestones and beat-history score | UI12, NEWS1 | 40 milestones; score each year |
| PROG1c | Player profile, unlocks, online challenges | PROG1b, AIS5, REV1 | Unlocks work offline |
| PROG2 | Progress indicators everywhere something grows | DAY4 | Owner check |
| CAUSE1 | Causal breakdown on every key number | UI1a | Sums match the number |
| SOC2 | Strata, needs, standard of living, radicalism, interest groups, legitimacy, laws (AI Studio Phase 2 asks) | DAY6, PO1 | Owner check; groups react differently to one law |
| BAL1 | Balance guardrails: price band 0.25–1.75x, penalty floors 0.15x, positive opening cash flow and stable radicalism for every country | DAY5 | Fixture for each guardrail; no death spiral in the stress tier |

### AND5b price-swing review

On main at `eb041d7`, a read-only seed 7 SWI century sampled all 31 goods after each of 1,200 months. All 37,200 prices were finite and positive. The range was 0.20× base price (oil) to 5.00× (ships). The proposed BAL1 band would have clipped 2,775 observations below 0.25× and 3,511 above 1.75×.

The ordinary monthly supply/demand adjustment is capped at ±4%. The manufactured-goods floor is 102% of current recipe input cost per output unit and can override that adjustment. The largest measured increase was ships at month 52 (+29.37%, from 46.79 to 60.53), exactly matching their 60.53 production-cost floor. Their base is 32, so the proposed 1.75× ceiling would cap them at 56, below that floor. The largest fall was rubber at month 3 (−4.00%). The existing blockade access floor is 0.15×.

Keep the current bounds for [AND5b #525](https://github.com/PrinzKutlump/long-century/issues/525). Evaluate the tighter band with recipe margins, shortages and opening stability under [BAL1 #124](https://github.com/PrinzKutlump/long-century/issues/124), where the effects can be measured together. This review makes no engine or save changes. The seed-7 packed and core hashes matched the existing same-runtime baseline, and hosted seed-7 save/resume checkpoints at months 240 and 720 passed in [full CI](https://github.com/PrinzKutlump/long-century/actions/runs/46871727432).

### AND5c construction queue review

The [AI Studio review](https://github.com/PrinzKutlump/long-century/issues/86) recorded a proposed guard against processing the queue twice in one month. In the live monthly path, `monthTick` invokes `gwMonth` once. It calls `bqMonth` once per living country, and that function handles one head entry. The review found no second production caller. Keep `c.bq` authoritative and preserve the queued project ID when the order starts.

[Phase 1 #495](https://github.com/PrinzKutlump/long-century/issues/495) supersedes the earlier sector-queue scaffold ticket [#467](https://github.com/PrinzKutlump/long-century/issues/467). Before moving queue promotion to the daily clock [#108](https://github.com/PrinzKutlump/long-century/issues/108), test that repeated calls in the same scheduled period do not start extra entries, promotion preserves the project ID, and saving before promotion or after partial funding resumes identically. Sector routing and private investment belong with EC2 under the Phase 1 tracker.

For [AND5c #530](https://github.com/PrinzKutlump/long-century/issues/530), the construction, Works planner and quick save/resume tests passed. This review changes documentation only. The existing seed-7 hash pins and save format continue to apply.

### AND5a capital-distance market access review

A read-only seed 7 SWI century compared straight-line map distance from each nation's capital with the cheapest available freight path. The sample includes non-capital owned provinces with freight graph nodes. Pair counts compare provinces within the same nation, excluding tied distances, tied route costs and unreachable endpoints. The freight frame uses current rail, ports, closures and hostile control with an empty capacity ledger, so it measures route availability before shipments allocate capacity.

| Month | Provinces | No route within freight reach | Comparable pairs | Opposite rankings |
|---|---:|---:|---:|---:|
| 1 | 99 | 8 | 230 | 36 |
| 240 | 106 | 5 | 302 | 52 |
| 720 | 125 | 1 | 468 | 68 |
| 1200 | 127 | 0 | 540 | 86 |

At month 720, Scotland was farther from London than Ireland in map distance (79.4 vs 61.7 units) but had the cheaper freight route (0.015 vs 0.032 of the goods price). At months 1 and 240, some provinces had a map distance but no route within the freight reach limit.

Keep capital distance out of the production multiplier for [AND5a #527](https://github.com/PrinzKutlump/long-century/issues/527). Evaluate rail and ports, market price separation, and blockades together under [#495](https://github.com/PrinzKutlump/long-century/issues/495) (FD2 and FD6). The distance ranks do not test the pending local-price model or a proposed coefficient. This review makes no engine or save change. The seed-7 packed and core hashes matched the same-runtime baseline. [Full CI](https://github.com/PrinzKutlump/long-century/actions/runs/46881038887) passed the save/resume checks.
