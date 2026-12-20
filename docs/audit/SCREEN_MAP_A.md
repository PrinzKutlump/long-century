# Screen map A: economy, trade, research, politics, diplomacy, military (H1.1, #1390, B295)

Date: 21 Dec 2026 (main `fc0b3c4`). Read-only audit for `docs/audit/PORT_AUDIT_INVENTORY.md` section 4.
Scope: JS screens `pgEco`, `pgPol`, `pgMil` (`src/ui3.js:87-217`), `pgDip`, `pgDipNation`, `pgTech`
(`src/ui4.js:21-57,67-84`), and the Godot sheets `economy_sheet.gd`, `trade_sheet.gd`, `research_sheet.gd`,
`politics_sheet.gd`, `diplomacy_sheet.gd`, `military_sheet.gd`. Only the named line ranges were read on the JS side.
No `src/`, `sim/`, `godot/` or state file changed; the seed-7 hash is unchanged (`36ae90e0...fe07`).

Status words: **Ported** (same feature and action in Godot), **Partly** (some of the feature or its action is there),
**Missing** (not in the Godot sheet), **Dropped** (owner decision cited), **Unknown** (not checked).

## Counts

| Screen | Ported | Partly | Missing | Dropped | Unknown | Rows |
|---|---|---|---|---|---|---|
| Economy | 3 | 1 | 6 | 0 | 0 | 10 |
| Trade | 1 | 0 | 0 | 0 | 0 | 1 |
| Research | 2 | 1 | 1 | 0 | 0 | 4 |
| Politics | 2 | 2 | 4 | 0 | 0 | 8 |
| Diplomacy | 3 | 2 | 3 | 0 | 0 | 8 |
| Military | 3 | 2 | 3 | 0 | 0 | 8 |
| **Total** | **14** | **8** | **17** | **0** | **0** | **39** |

## Economy

JS: `pgEco` (`src/ui3.js:87-146`), helper `tradeRows` (`src/ui3.js:85`), `ecoPriceChart` (`src/ui3.js:81-84`).
Godot: `economy_sheet.gd` `set_campaign_view` (`:9-46`), `_import_policy` (`:66-74`).

| Feature | JS | Godot | Status | Evidence |
|---|---|---|---|---|
| National income, capital, imports, exports, factory workers, immigrants | `ui3.js:119` | `economy_sheet.gd:19-24` | Ported | Same six rows from `stat`/`inv`. |
| Interest, debt change, dividends in/out, debt and credit | `ui3.js:124` | `economy_sheet.gd:25-36` | Ported | Same `stat` fields and credit limit `max(500, inc*60)`. |
| Repay all loans order | `ui3.js:124`; action `:223` | `economy_sheet.gd:37-42,48-56` | Ported | Shown only when debt > 0; sends `repayall`. |
| Life and everyday needs gauges | `ui3.js:121` | none | Missing | `gz` rows absent from `economy_sheet.gd`. |
| Provincial markets and households details | `ui3.js:92-106,122` | none | Missing | Workforce, employer accounts, land use and local markets absent. |
| Trade policy orders: commercial route, import policy buttons, trade receipts | `ui3.js:107-116`; actions `:244-266` | `economy_sheet.gd:43-44` | Partly | Godot shows only the import policy label; no order buttons or transit receipts. |
| Works under way and build/Works calls to action | `ui3.js:123-126` | none | Missing | Building section and project list absent. |
| Industry factory levels and margins | `ui3.js:127-131` | none | Missing | No factory list in `economy_sheet.gd`. |
| Price history chart | `ui3.js:132`; `:81-84` | none | Missing | No chart or good chips. |
| World market price list | `ui3.js:133` | none | Missing | No windfall/shortage price rows. |

## Trade

JS: `pgEco` Trade fold `src/ui3.js:136`, `tradeRows` `src/ui3.js:85`. Godot: `trade_sheet.gd:7-47`.

| Feature | JS | Godot | Status | Evidence |
|---|---|---|---|---|
| Imports/exports totals and top bought/sold flows, sphere label over 5% | `ui3.js:85,136` | `trade_sheet.gd:17-46` | Ported | Same top 7 by value, world price and sphere threshold; covered by `trade_research_sheet_test.gd:48-54`. |

## Research

JS: `pgTech` (`src/ui4.js:67-83`). Godot: `research_sheet.gd:27-186`.

| Feature | JS | Godot | Status | Evidence |
|---|---|---|---|---|
| Points, banked, known tiles; current study progress and estimate; idle pick | `ui4.js:68-71` | `research_sheet.gd:50-60,74-92` | Ported | Same figures, progress and minister pick order. |
| Queue rows, remove/up/down orders, study and queue buttons, effect previews | `ui4.js:68-70,79-83` | `research_sheet.gd:60-67,95-166` | Ported | Same capacity 5 and labels; covered by `trade_research_sheet_test.gd:62-87`. |
| Field grouping and fold summaries | `ui4.js:79-83` | `research_sheet.gd:95-108` | Partly | Godot groups by field heading but has no fold summary or collapse state. |
| Factory adoption of new methods | `ui4.js:72-78` | none | Missing | No state-owned works adoption rows or `upgask` order. |

## Politics

JS: `pgPol`, `reformRow`, `modBody` (`src/ui3.js:148-186`). Godot: `politics_sheet.gd:60-186`.

| Feature | JS | Godot | Status | Evidence |
|---|---|---|---|---|
| Government, party, election, citizenship, chamber support, upper/last vote shares | `ui3.js:165-167` | `politics_sheet.gd:70-87,114-135` | Ported | Party shares as text rows instead of stack bars; same values. |
| Movements list | `ui3.js:171,173-174` | `politics_sheet.gd:91-112` | Ported | Same first six and no-movement line. |
| Popular anger gauge | `ui3.js:166` | none | Missing | No militancy gauge. |
| Choose government party buttons | `ui3.js:169` (`data-a="party"`) | none | Missing | No party chooser or order. |
| Land revenue bill and standing school order (JS `PUN` path) | `ui3.js:151-164`; actions `:224-240` | none | Missing | Nation-specific in JS; needs a general rule or cited drop before porting. |
| Decisions section and Enact order | `ui3.js:171` | none | Missing | No decision list in `politics_sheet.gd`. |
| Political/social reform levels | `ui3.js:172,148` | `politics_sheet.gd:88-90,114-125` | Partly | Godot lists current levels only; no reform gauges or Enact buttons. |
| Modernisation progress and reform rows | `ui3.js:183-186` | `politics_sheet.gd:144-176` | Partly | Godot has progress, rows and Enact orders; missing five-year payoff table and source notes. |

## Diplomacy

JS: `pgDip`, `actRow`, `pgDipNation` (`src/ui4.js:21-57`). Godot: `diplomacy_sheet.gd:19-173`.

| Feature | JS | Godot | Status | Evidence |
|---|---|---|---|---|
| Infamy, allies, wars, truces, sphere, war scores, causes for war | `ui4.js:22-25,27,29-30` | `diplomacy_sheet.gd:31-62,128-145` | Ported | Same infamy cap 25, coalition, war score and causes list. |
| Relations with rating, direction and treaty tags | `ui4.js:28-30` | `diplomacy_sheet.gd:63-77` | Ported | Godot adds `facts.relBack` when present; sorted by relation. |
| Four stance orders: improve, ally, guarantee, influence | `ui4.js:41-44` | `diplomacy_sheet.gd:90-126` | Ported | Same commands; tests `politics_diplomacy_sheet_test.gd:137-165`. |
| Subject fiscal compact and independence offers | `ui4.js:48-53`; `:173-189` | `diplomacy_sheet.gd:78-85,151-165` | Partly | Godot has buttons for subject rows; JS confirmation sheet and wording are missing. |
| Decline/withdraw actions: break alliance, withdraw guarantee | `ui4.js:42-43` | none | Missing | No `unally` or `unguar` buttons. |
| Declare war sheet and order | `ui4.js:24-25,40,47,130-140` | `diplomacy_sheet.gd:107-112` | Partly | Button is present but permanently disabled with `WAR_WHY`; no command route yet. |
| World powers ranking list and ledger link | `ui4.js:26` | none | Missing | No top-ten powers list. |
| Nation page: comparisons, guarantees, last war, subject negotiation, causes | `ui4.js:36-57` | none | Missing | Godot has a single list sheet, not the JS nation page. |

## Military

JS: `pgMil`, `mobBody`, `thHTML`, `navHTML` (`src/ui3.js:188-217`, `src/ui6.js:216-345`).
Godot: `military_sheet.gd:37-232`, theatres via `res://map/theatres.gd` (`:125-130`).

| Feature | JS | Godot | Status | Evidence |
|---|---|---|---|---|
| Brigade counts, reserve, soldiers, being raised, war exhaustion, conscripts, ships, blockade | `ui3.js:194-201` | `military_sheet.gd:39-113` | Ported | Same view/stat fields and war scores. |
| Commanders and leaders list with attack/defence/marching | `ui3.js:202` | `military_sheet.gd:114-118` | Ported | Same `gen`/leaders rows. |
| Recruitment and ship orders from muster rows | `ui3.js:204-210` | `military_sheet.gd:135-166` | Ported | Host supplies muster rows; disabled rows show the reason. |
| Mobilisation status and away-from-work count | `ui3.js:189-191` | `military_sheet.gd:99-112` | Partly | Status shown; Mobilize and Demobilize buttons and reasons are missing. |
| Theatres, front cards, stances, generals, move sheet | `ui6.js:216-306,349-375` | `military_sheet.gd:124-130` | Partly | Godot loads `theatres.gd`; full JS theatre/minister/front detail not checked line by line. |
| Navy station cards, missions, send ships sheet | `ui6.js:307-345` | none | Missing | Godot shows navy counts only, no sea station orders. |
| Peace terms button from a war | `ui3.js:199` | none | Missing | No `dealopen` entry in `military_sheet.gd`. |
| Muster selection "new brigades join" selector | `ui3.js:195-210` | none | Missing | Godot has no `rdest` selector or reserve destination. |

## Disabled buttons (file and line)

JS disabled controls use `lr`/`cta`/`actRow` so the reason is printed beside the control unless noted.
- `src/ui3.js:148` reform order disabled when `!can.ok` (reason `can.why`).
- `src/ui3.js:156-157` land-revenue vote buttons disabled in the month already voted; no reason text.
- `src/ui3.js:169` party buttons disabled when elected; the info button gives the reason.
- `src/ui3.js:171` decision Enact disabled unless `state === "ok"`; row shows date/condition/why.
- `src/ui3.js:185` modernisation Enact disabled when `!can.ok`; reason note shown.
- `src/ui3.js:190` Mobilize disabled with `bad` reason; `:191` Demobilize hidden when done.
- `src/ui4.js:24,40,47` Declare buttons disabled while busy, with the reason in `lr`.
- `src/ui4.js:36` `actRow` buttons disabled when `!a.ok`, with `a.why` printed.
- `src/ui4.js:139` declare-sheet Declare war disabled for busy or truce, with reasons printed.
- `src/ui4.js:71` queue up/down disabled at the ends; aria-label only, no visible reason.
- `src/ui4.js:79-83` queue-add buttons disabled for already queued or queue full; aria-label only.

Godot disabled controls:
- `godot/ui/politics_sheet.gd:172` Enact disabled when done or points short; reason in row text at `:164-167`, no tooltip.
- `godot/ui/research_sheet.gd:182-183` order buttons disabled with tooltip from `:181`; queue full/queued rows pass their reason at `:160-164`.
- `godot/ui/diplomacy_sheet.gd:99` stance target disabled when no country; no tooltip.
- `godot/ui/diplomacy_sheet.gd:103-105` stance buttons disabled with tooltip at `:105`.
- `godot/ui/diplomacy_sheet.gd:110-111` Declare war disabled with tooltip `WAR_WHY`.
- `godot/ui/military_sheet.gd:157,163` recruit/ship button disabled with tooltip reason (or unavailable text).
- `godot/ui/economy_sheet.gd:37-42` RepayAll is shown only when debt > 0, not disabled.
- `godot/ui/trade_sheet.gd` has no disabled buttons.

## Proposed tickets (not filed)

1. Economy sheet: add the life/everyday needs gauges and provincial markets/households details.
2. Economy sheet: add trade policy orders, works and industry sections, price chart and world market prices.
3. Research sheet: add factory adoption rows and field fold summaries.
4. Politics sheet: add popular anger, government party buttons, decisions and reform support/pressure orders.
5. Politics sheet: generalise or drop the `PUN` land-revenue bill and school-order path (nation-tag rule).
6. Politics sheet: add the modernisation five-year payoff table and source notes.
7. Diplomacy sheet: add break alliance, withdraw guarantee, world powers list and the nation page.
8. Diplomacy sheet: enable Declare war once its campaign command exists, and add the JS declaration sheet.
9. Diplomacy sheet: add subject negotiation confirmations and reasons.
10. Military sheet: add Mobilize/Demobilize, navy station cards, new-brigade destination and peace terms.

## Not checked

- Behaviour/value parity of the figures on each screen (owned by the parity audit).
- Map tap routing, translation coverage and 44 px overflow on every language (layout tests cover samples only).
- Exact JS/Godot line-by-line coverage of the theatre and navy cards in `ui6.js`; only the named screen functions
  and sheet implementations were read.
- `godot/ui/trade_sheet.gd` has no disabled controls; its numbers were checked by the existing sheet test only.

## How checked

`rg -n` for `pgEco`, `pgPol`, `pgMil`, `pgDip`, `pgTech`, `^func ` and `disabled|tooltip` in the named files; short
`Get-Content -Skip/-First` line ranges on `src/ui3.js` and `src/ui4.js`; `python tools/ledger.py --check` (ledger ok).
No test was run because no code changed.
