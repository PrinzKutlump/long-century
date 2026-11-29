# BUILD2: the new build menu (design for owner approval)

Ticket #376, design ticket #383, ledger B79. Owner chose option D (hybrid) on 29 Nov 2026 and asked Claude to keep looking for better, more efficient ways. Codex builds it after the owner approves this page (B80). Nothing here changes the game's rules; it changes how the player gives build orders.

## 1. The problem in plain words

Today there are three ways to build: the Works page (By building, By province, Grid, Orders), Build mode on the map (ui8.js) and the Works board (ui9.js), which share one basket. The owner's A56 test: "Build menu needs complete new system
that is simple and efficient." Building irrigation needed a Works page, a building tab, "Select all eligible (17)", a Review sheet and a confirm, and the queue and the money left were on different screens.

What the engine already knows, and the new menu can show directly:
- `bldPay`: cost, monthly gain and years to pay back for any building in any province.
- `bldBest` and `bldBestAll`: the best province for each building, and the best builds overall.
- `buildSlots`: how many builds can run at once (2 to 10; the UK has 6).
- `bqAdd`: the order queue, with the reason when an order is refused.

## 2. Goals

| Goal | Target |
|---|---|
| One building in one province | 3 taps or fewer |
| One building in many provinces | 5 taps or fewer |
| Money | treasury, queued cost and monthly spend always on screen while building |
| Never a surprise | every refused order says why; one-tap Undo; a confirm only for big or irreversible orders |
| One system | Build mode and Works board merge into one; one queue |
| Phone | works at 640x360 landscape with the map at least 55% of the width |

## 3. The design (five parts)

### 3.1 Build lens on the map
A new Lens, "Build". Provinces are coloured by the best payback of anything you can build there: dark green under 3 years, light green 3 to 8, pale over 8, grey when nothing can be built. A row of chips above the map filters to one building
(Irrigation, Rail, Factory...). Tapping a green province opens its card (3.2).

Why: the map already is the main screen; the lens answers "where should I build?" with no list at all.

### 3.2 Province card: "Build best"
The province card gets one big button: **Build best: Irrigation · £2.5k · pays back in 3 years**. One tap queues it.
Next to it, **More** opens a short list: the top 3 for this province, then every other building grouped (Economy, Military, Society), each greyed with its reason when it can't be built ("needs a farm", "highest level", "no free slot until May").

Taps: Atlas, tap province, Build best = 3. From the Build lens = 2.

### 3.3 Rules: many provinces at once
A **Rule** button (on the card's More list and on the queue strip) opens one sentence to fill in:

> Build **Irrigation** in **all eligible provinces** (or: this region / farm provinces / provinces I pick), **best payback first**, up to **£20k a month**, **once** (or: **keep going**).

- "Once" queues the orders now. "Keep going" is a standing rule: each month it adds orders while money and slots allow, until every target is at the chosen level. Standing rules can be paused or deleted.
- "Provinces I pick": drag a finger across the map to paint provinces in or out (like the zoning brush in city builders); faster than ticking a list.
- The sheet shows the total before you press it: "17 orders, about £43k, 6 start now, 11 wait".

Taps: Works, Rule, pick building, pick target, Queue = 5.

### 3.4 Queue strip with money bar
One strip at the bottom of the map and of the Works page:
**Treasury £831k · queued £43k · spend £2.9k a month · slots 4/6**
It turns red when the queue can't be paid within 6 months. Tap it to open the queue: drag to reorder, swipe to cancel, standing rules listed on top with Pause. Undo (QOL-M1d #289) takes back the last order the same day.

### 3.5 Needs first
At most three suggestions at the top of the queue, from real shortages and from the existing minister advice: "Bengal: food short, irrigation pays back in 3 years". One tap queues it. Suggestions use the same `bldPay` numbers, so they are never a guess.

## 4. What goes away
- Build mode (ui8.js) and the Works board (ui9.js) merge into one module; the shared basket becomes the queue.
- The Works page becomes: queue, rules, suggestions, and a "By building" table for experts. The Grid and By province tabs go; the Build lens replaces them.
- tools/build_mode_test.py and tools/works_board_test.py are replaced by one acceptance test with the tap counts above.

## 5. Same rules for every nation, and game theory
The AI already builds with `bldBest` and its budget (`aiBudget`, `aiBuild`). A standing rule is the player's version of the same thing: no rule gives the player anything the AI can't do. Every choice shows payback and what else the money
would buy (the next-best build), so the trade-off is real: rail now or irrigation now, a fort on a hostile border or a factory at home.

## 6. Save, speed and hash
- Standing rules are saved in the nation as a short list (a few hundred bytes); old saves load with no rules.
- The Build lens colours are worked out once a month, not every frame (the map is already below 30 fps on the A56 with days running; MAPPERF1 #349).
- The seed-7 state hash should not change: AI building is untouched and the stress run uses no player rules. Any change must be named in the PR.

## 7. How Codex builds it (four tickets after approval)
| Ticket | Work | Check |
|---|---|---|
| BUILD2a | Build lens and the "Build best" button on the province card | 3 taps for one building; colours match `bldPay` in a test |
| BUILD2b | Rule sheet, once and standing, with map painting | 5 taps for 17 provinces; a standing rule stops at the target level and when money runs out |
| BUILD2c | Queue strip, money bar, reorder, cancel, suggestions | strip on map and Works; red when unpayable; Undo works |
| BUILD2d | Remove Build mode and Works board, one acceptance test | layout_check at 915x412 and 640x360; old tests replaced |

## 8. Still looking (owner asked to keep searching for better ways)
Ideas from other games, recalled from playing them, not yet researched in detail:
- Europa Universalis IV "macro builder": pick a building, the map shows every province where it can go, tap to build. Closest to the Build lens; worth copying its filter by cost and benefit.
- Victoria 3: one construction queue with a priority order and a construction capacity, like our slots. Its lesson: show how long each queued order will wait.
- Civilization VI: a lens shows bonuses before you place a district. Its lesson: show the payback on the map, not only in a list.
- Stellaris and Victoria 3 automation: the game builds for you with a goal. A standing rule is the safe, visible version of this.
- City builders (Cities: Skylines, Anno): paint an area with a finger instead of picking one by one; Anno "blueprints" save a set of buildings to reuse, which could become saved rules ("my farm package").
- Phone games generally: long-press a province to build best without opening the card; one finger for the map, the second hand for the queue.

Claude will check these properly in the first BUILD2 review and add anything that saves taps.

## 9. Owner decisions
- [ ] Approve this design (or say what to change).
- [ ] Standing rules ("keep going"): on, or only "once" at first?
- [ ] Map painting for "provinces I pick": yes or later?
- [ ] Remove the Grid and By province tabs: yes, or keep them for experts?
- [ ] Confirm pop-up only when an order costs more than about 10% of the treasury: right size?
