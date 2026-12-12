# Godot campaign view contract (GD17v, #1120, ledger B208)

The screens in the Godot port read one frozen view of the campaign. This file lists every field of that view,
its type and units, and the JS line it comes from. The answer key for the screens is
`godot/tests/fixtures/campaign_view_seed7.json`, written by `tools/export_view_fixture.mjs` from the JS engine
(seed 7, nation SWI, month 1200). Nothing in that file is typed by hand; re-run the tool to refresh it.

GD17c #998 must make the C# `CampaignView` produce exactly these fields, with the same values as the fixture.

## Fields (JS `campaignView()`, `src/turn.js` lines 60 to 68)

| Field | Type | Units / meaning | JS source |
|---|---|---|---|
| `month` | integer | Month index since the start of the game (`G.t`). The fixture is at 1200 | `src/turn.js:65` (`G.t`) |
| `country` | string | Nation tag, three letters (`country.tag`), e.g. `"SWI"` | `src/turn.js:65` (`country.tag`) |
| `name` | string | Display name of the nation (`country.n`), e.g. `"Switzerland"` | `src/turn.js:65` (`country.n`) |
| `treasury` | number (double) | Pounds sterling in the treasury (`country.tr`), not rounded | `src/turn.js:65` (`country.tr`) |
| `decision` | object or null | The pending decision card, or `null` when none is waiting | `src/turn.js:66` |
| `decision.title` | string | Title of the pending card (`card.title`) | `src/turn.js:66` (`card.title`) |
| `decision.month` | integer | Month the card was raised (`card.t`) | `src/turn.js:66` (`card.t`) |

`campaignView()` returns `null` when no player is set (`src/turn.js:61`). The fixture always has a player.

Every field is read-only in the view: JS freezes the object (`Object.freeze`, `src/turn.js:64`) and so must the C# view.

## What the fixture covers

- `month` 1200, `country` "SWI", `name` "Switzerland", `treasury` 2082304.3600675007, `decision` null.
- The decision object is `null` at month 1200. Screen tests for a live card need a second fixture or a month with
  a pending card; that is not in this ticket.

## Gap: fields the screens name but the JS view does not have yet

The screen tickets were written against "CampaignView", but the JS `campaignView()` above has only the seven
fields listed. These screens need more numbers, and nothing in this contract supplies them yet:

- Economy, trade and research sheets (#999, #1000): budget, debt, production, prices, research queue.
- Politics and diplomacy sheets (#1001): government, parties, relations.
- Military sheet and armies/fleets on the map (#1002, #1072): every army and fleet with its position.

These are not added here. Adding them means either extending the JS view (a frozen engine, so no) or
exporting them read-only from the game state `G` in the fixture tool. That choice and the field list belong to a
follow-up contract ticket, decided by the owner before the dependent screens are claimed.

## Extension (GD17w, #1128, ledger B209)

The fixture now has two more read-only blocks, from the same run (seed 7, SWI, month 1200). The seven fields above are unchanged at the top level.

### `nation`: a copy of the player's country object

`nation` is `G.c["SWI"]` with JSON-safe values (non-finite numbers become strings). It has 80 keys, listed here so no screen has to guess a name. Keys starting with `_` are cached statistics built each month (`_inc`, `_gdp`, `_govPay`, `_tIm`, `_tEx`, `_men`, `_works`, `_cap`, `_cpAvg`, `_ari`, `_bx`).

Keys: _ari, _bx, _cap, _cpAvg, _gdp, _govPay, _inc, _men, _tEx, _tIm, _works, acc, access, adj, ai, aiResearchBias, alive, ally, blk, bp, cabinetTreaties, cap, capPool, cit, civ, col, completedWorks, cul, debt, econ, eff, elect, exportValue, ext, fab, fill, fx, gov, gwx, hist, home, ideo, impSh, inf, infamy, insol, inv, lastVote, lead, leaders, lit, modRef, modern, n, pres, prog, projectDoneAt, reforms, rel, res, resQ, rivalStr, rp, score, sold, sp, sphI, sphere, stat, tag, tariff, tax, tc, tech, tr, trade, truce, uh, war, we

Which screen reads which group (JS lines found with grep; the screen tickets confirm the rest against their own JS function):

| Screen | Keys | Example JS line |
|---|---|---|
| Economy (#999) | tr, debt, tax, tariff, bp, fill, inv, _inc, _gdp, _govPay | `src/ui4.js:145` (debt), `src/ui3.js:72` (tax) |
| Trade (#1000) | impSh, exportValue, _tIm, _tEx, sold, bp | `src/ui3.js:135` (impSh), `src/ui3.js:136` (_tIm) |
| Research (#1000) | rp, res, resQ, tech, modern | `src/ui4.js:67` (pgTech), `src/ui3.js:184` (modern) |
| Politics (#1001) | gov, ideo, econ, cit, reforms, pres, infamy, sp, lead, leaders | `src/ui.js:383` (ideo), `src/ui4.js:50` (pres), `src/ui4.js:15` (infamy) |
| Diplomacy (#1001) | rel, ally, war, truce, sphere, blk, cabinetTreaties | `src/ui4.js:26` (rel, ally), `src/ui4.js:22` (war) |
| Military (#1002) | sold, war, ally, blk | `src/ui2.js:67` (sold), `src/ui4.js:45` (war) |

### `units`: one summary per army or fleet

`units` lists every entry of `G.armies` in engine order (173 in the fixture). Fleets are the entries with `naval: true`. A unit does not carry its own owner: the owner is `o`, and `fleetOf` (`src/ui.js:327`) counts naval units whose owner is the nation and that are not rebel.

| Field | Type | Meaning | JS source |
|---|---|---|---|
| `id` | string | Army id, e.g. `"a2"` | `G.armies` entry `id` |
| `owner` | string | Nation tag (`a.o`) | `src/mil.js:8` (armyTag) |
| `loc` | string | Province id where it stands (`a.loc`) | army object |
| `naval` | boolean | True for fleets (`a.naval`) | `src/ui.js:327` |
| `rebel` | boolean | True for rebel armies (`a.reb`) | `src/mil.js:8` |
| `count` | integer | Number of units in the army (`a.u.length`) | `src/ui.js:327` |
| `kinds` | object | Units per kind, sorted by kind name (`u[i].k`) | `a.u[i].k` |
| `strength` | number | Sum of `u[i].str` over the army | `a.u[i].str` |
| `organisation` | number | Sum of `u[i].org` over the army | `a.u[i].org` |

Kinds present in the fixture: art, cav, clip, frig, inf, iron, mg, mow, steam.

Known gap: the `kinds` and per-unit `str`/`org` sums are the summary the screens need for tabletop pieces and counts. A screen that needs per-unit detail must read the save format, not this fixture.

### `provinces`: one summary per province (GD17x, #1141, ledger B215)

`provinces` lists every province in `G.plist` in engine order (184 in the fixture). Each entry is a summary of the province object, so the province sheet and tooltips read numbers without the full pop list. Pop detail is summarised in `popGroups`.

| Field | Type | Meaning | JS source |
|---|---|---|---|
| `id` | string | Province id, e.g. `"LON"` | `p.id` |
| `name` | string | Display name | `p.n` |
| `owner` | string or null | Owning nation (`p.o`) | `p.o` |
| `controller` | string | Nation in control (`p.ctl`) | `p.ctl` |
| `x`, `y` | integer | Map coordinates | `p.x`, `p.y` |
| `terrain` | string | Terrain type (`p.t`) | `p.t` |
| `sea` | boolean | Coastal or sea province | `p.sea` |
| `farm` | string or null | Farm product | `p.farm` |
| `mine` | string or null | Mine product | `p.mine` |
| `population` | number | Total population (`p.pop`) | `p.pop` |
| `culture` | string | Culture (`p.c`) | `p.c` |
| `religion` | string or null | Religion (`p.mc`) | `p.mc` |
| `rail` | integer | Rail level | `p.rail` |
| `fort` | integer | Fort level | `p.fort` |
| `port` | integer | Port level | `p.port` |
| `cores` | array of strings | Nations holding a core claim | `p.core` |
| `unrest` | number | Unrest level (`p.un`) | `p.un` |
| `occupation` | number | Occupation level (`p.occ`) | `p.occ` |
| `rebels` | number | Rebel strength | `p.rebels` |
| `colony` | number | Colony flag or level (`p.col`) | `p.col` |
| `waste` | boolean | Waste land | `p.waste` |
| `factories` | integer | Number of factories | `p.factories.length` |
| `popGroups` | object | Per pop type: `n` (people), `inc` (income), `cash` (cash held), summed over the province's pops | `p.pops[i].t`, `.n`, `.inc`, `.cash` |

Known gap: the full pop list, factory and build queue details are not in the fixture. A screen that needs one pop or one factory must read the save format.

## Extension (GD17y, ledger B226): politics, trade and construction blocks

Five more read-only top-level blocks, from the same run (seed 7, SWI, month 1200). They are what the politics (#1156),
trade and research (#1157) and build mode (#1158) sheets need to match the JS screens number for number. Each value is
the JS function's own return value, so a screen does not re-derive it.

| Block | Contents | JS source |
|---|---|---|
| `world.price` | Price per good, `G.price` (object, good id to number) | `src/econ.js` (`G.price`), used in `tradeRows` at `src/ui3.js:85` |
| `world.wars` | Every active war, `G.wars` (attackers, defenders, goal, war score) | `src/diplo.js:11`, `:14`, `:28` |
| `world.coalitions` | Coalitions, `G.coal` (members per target) | `src/diplo.js:85`, `:90` |
| `research.pick` | Tech id the minister picks next (`pickTech(player)`), or null | `src/society.js` (`pickTech`), `src/ui4.js:67` |
| `research.techs` | One entry per tech in `TECHS`: `id`, `name`, `field`, `year`, `base`, `fx`, `known`, `available`, `cost` (`techCost(c, t)`) | `src/defs.js:82`, `src/society.js` (`techAvail`, `techCost`) |
| `politics.upperHouse` | Share of the upper house per party: `c.uh`, or `upperHouse(c)` when the nation has no stored value | `src/politics.js` (`upperHouse`), `src/ui3.js:149` |
| `politics.movements` | Political movements, `movements(c)`, keyed `I:<party>` or `N:<culture>` (empty at month 1200) | `src/politics.js` (`movements`) |
| `politics.govElect` | Months between elections for the government (`GOVS[c.gov].elect`) | `src/ui3.js:149` |
| `diplomacy.casusBelli` | Casus belli the player holds (`cbsOf(c)`; empty at month 1200) | `src/diplo.js` (`cbsOf`) |
| `diplomacy.facts` | One object per other living nation, `dipFacts(c, t)`: relations both ways, alliance, guarantees, sphere, truce, infamy, coalition members, war | `src/diplo.js` (`dipFacts`), `src/ui4.js:37` |
| `construction.queue` | The player's construction and rail orders, `c.bq` (empty at month 1200) | `src/build.js:63` |
| `construction.ledger` | Construction ledger, `G.constructionLedger` | `src/econ.js:271` (`constructionLedger`) |
| `construction.buildings` | Per province id, the builds in progress, `p.build` (only provinces with builds) | `src/econ.js:319`, `src/politics.js:63` |
| `construction.completedBuildings` | Completed building levels by province and type | `p.bx`, `p.uni`, `p.hosp`, `p.irr`, `p.minew` |
| `construction.greatWorks` | Project id, sponsor, status and marker province. National projects use the sponsor's capital. Geographical projects use their landmark or first named endpoint. | `G.gwDone`, `c.gw`, `c.cap` and `GW` |

Known gaps, left out on purpose:

- `natFig(c)` (`src/ui.js`) is a UI helper that writes a cache onto the nation (`c._nf`). It is not in the engine files, so the export does not read it. The military sheet (#1002) must compute its own figures from `provinces` or ask for a block in a new ticket.
- The live routing of stances, orders and build commands is not part of this block. Those are the wiring tickets #1171 to #1176.
- Month 1200 has no movements, casus belli or build queue. Screen tests that check those rows need a second fixture at a month with them. Not in this ticket.

## Extension (GD17z, ledger B228): military fields for the military sheet (#1002)

Read-only additions from the same run (seed 7, SWI, month 1200). Nothing in `src/` changes.

| Field | Contents | JS source |
|---|---|---|
| `units[].theatre` | Region the army belongs to (`a.th`), or null | `src/theatre.js:11`, `:13` |
| `units[].conscripts` | Count of the army's brigades flagged `u.mob` | `src/ui3.js:194`, `src/theatre.js:13` |
| `units[].station` | Fleet station (`a.sr`), or null | `src/ui3.js:202`, `src/theatre.js:176` |
| `units[].general` | `{id, n, age, atk, def, mv}` of the army's general (`a.gen`), or null | `src/ui3.js:193`, `:201` |
| `military.recq` | Recruitment queue, `c.recq` (empty at month 1200) | `src/mil.js:28`, `src/ui3.js:198` |
| `military.mobilization` | Mobilization state, `c.mob` (null when never mobilized) | `src/mil.js:222`, `src/ui3.js:194` |
| `military.theatres` | Theatre stance, objective, intensity and priority per nation and region, `G.th` | `src/theatre.js:9` |
| `military.regionOf` | Province id to region id, `REG_OF` | `src/defs.js:152` |
| `military.regions` | Each region's id and province list, `REGIONS` | `src/defs.js:103` |

Province owner, controller, sea and port are already in `provinces`. War scores are already in `world.wars`.
Recruitment checks (`recruitmentCheck`, `src/mil.js:21`) and live orders (theatre stance, recruit, move) are not in this block; they need the order route in #998.
Test: `node test_view_military.js` (reads the committed fixture); freshness: `node tools/export_view_fixture.mjs --check`.
