# Sheets feature proof: province, nation and tooltip (GD47, #1359, ledger B284)

Date: 14 Dec 2026 (main at `22a816f`). Read-only audit for `docs/audit/PORT_AUDIT_INVENTORY.md` section 4 (GD19, #752).

Scope: what the frozen JS shows for a province and a nation against the Godot sheets. JS side: `src/ui4.js`
`provHTML` (province sheet), `src/ui3.js` `pgNat` (nation page), plus the factory, building and explain helpers those
two call. Godot side: `godot/ui/province_sheet.gd`, `godot/ui/nation_sheet.gd` and `godot/ui/tooltip.gd`. The JS tree is
the reference; no `src/` or `godot/` file is changed and no ticket is filed by this PR.

Status words: **shown** (same figure or action, same meaning), **shown differently** (present but another label,
placement, source or interaction), **missing** (not in the sheet).

## Counts

| Sheet | Shown | Shown differently | Missing | Rows |
|---|---|---|---|---|
| Province | 10 | 3 | 16 | 29 |
| Nation | 14 | 14 | 5 | 33 |
| Tooltip | 2 | 5 | 3 | 10 |
| **Total** | **26** | **22** | **24** | **72** |

## Province sheet

JS: `provHTML` (`src/ui4.js:95-115`) with `bldHTML` (`src/ui6.js:12-18`) and `facList` (`src/ui6.js:40-44`).
Godot: `show_province` and `_render` (`godot/ui/province_sheet.gd:35-59`), `_meta_text` (`:102-119`), `_people_rows`
(`:122-131`), `_unrest_rows` (`:134-140`).

| Feature | JS | Godot | Status | Note |
|---|---|---|---|---|
| Province name | `src/ui4.js:98` | `province_sheet.gd:51` | shown | Same view `name`. |
| Owner flag | `src/ui4.js:98` | none | missing | JS draws `flagOf(p.o)` in the header. |
| Owner and colony tag | `src/ui4.js:98` | `province_sheet.gd:104-109` | shown differently | JS uses the full nation name; Godot uses the tag. Both test `colony == 0`. |
| Wasteland or unclaimed | `src/ui4.js:98` | `province_sheet.gd:110-113` | shown | Same `waste` test and words. |
| Occupied by | `src/ui4.js:98` | `province_sheet.gd:114-116` | shown | Controller shown when it differs from the owner. |
| Terrain | `src/ui4.js:98` | none | missing | JS prints `TERRAIN[p.t].n` (Plains, Hills, ...). |
| Coastal | `src/ui4.js:98` | `province_sheet.gd:117-118` | shown | Same `sea` flag. |
| Administration | `src/ui4.js:99-100`; `src/regional.js:201` | none | missing | JS shows the East India Company or Crown administration. GBR-only path; see notes. |
| People total | `src/ui4.js:101` | `province_sheet.gd:54` | shown | Same `population`, same bn/M/k thresholds (`src/ui.js:19`). |
| Militancy | `src/ui4.js:101` | none | missing | JS weighs `q.mil` by pop; the view has no `mil` field. |
| Literacy | `src/ui4.js:101` | none | missing | JS weighs `q.lit` by pop; the view has no `lit` field. |
| Unrest | `src/ui4.js:101` | `province_sheet.gd:55` | shown | Same province `unrest`, rounded. |
| Farms product | `src/ui4.js:102` | `province_sheet.gd:56` | shown | Same `farm`; Godot translates coffee and gold, capitalises other codes. |
| Mines product | `src/ui4.js:102` | `province_sheet.gd:57` | shown | Same `mine`, same label handling as farms. |
| Railway level | `src/ui4.js:102` | `province_sheet.gd:58` | shown | Same `rail`. |
| Fort level | `src/ui4.js:102` | `province_sheet.gd:59` | shown | Same `fort`. |
| Culture mix | `src/ui4.js:103` | none | missing | JS draws a five-colour share bar and legend from `q.c`. |
| Pop-type breakdown | `src/ui4.js:103` | `province_sheet.gd:122-131` | shown differently | JS totals by class (`Farmers 14M`); Godot lists pop-group codes (FAR, LAB, ...), top 8, no shares. |
| Migration flows | `src/ui4.js:104` | none | missing | JS prints recorded arrivals and departures. |
| Factories | `src/ui4.js:105-106`; `src/ui6.js:40-44` | none | missing | Levels, profit, owner, method, subsidy and a tap for details. |
| Works under construction | `src/ui4.js:107` | none | missing | Project name, progress bar and per cent. |
| Buildings | `src/ui4.js:108`; `src/ui6.js:12-18` | none | missing | Building grid with levels, costs, locks and the building slot warning. |
| Forces here | `src/ui4.js:109` | none | missing | Armies and fleets in the province with owner, rebel flag and power. |
| Build a factory | `src/ui4.js:111` | none | missing | Shown only when the player owns and controls the province. |
| Recruit | `src/ui4.js:111` | none | missing | Same condition as Build a factory. |
| Colonize | `src/ui4.js:112` | none | missing | Button plus the land or port hint and the colonial-technology gate. |
| Fabricate a claim | `src/ui4.js:113` | none | missing | Shown for a foreign province next to one of ours. |
| Nation page link | `src/ui4.js:114` | none | missing | Opens the owner nation's page. |
| Close controls | `src/ui4.js:98,115` | `shell.gd:35,40` | shown differently | JS has an in-sheet X and a Close button; the Godot sheet shares the shell Close. |

## Nation sheet

JS: `pgNat` (`src/ui3.js:62-79`), helper tiles `tl` (`:36-37`), gauges `gz` (`:39-40`) and tabs `pageHTML`
(`:28-30`). Godot: `_summary` (`nation_sheet.gd:92-104`), `_budget` (`:107-133`), `_budget_settings` (`:136-149`),
`_budget_actions` (`:152-172`), `_aims` (`:240-253`).

| Feature | JS | Godot | Status | Note |
|---|---|---|---|---|
| Nation title | `src/ui3.js:74` | `nation_sheet.gd:75` | shown | Same view `name`. |
| Government and party subtitle | `src/ui3.js:74` | none | missing | JS prints it under the title; Godot shows the same facts as rows. |
| Section layout | `src/ui3.js:74-79` | `nation_sheet.gd:23-30` | shown differently | JS has five folds with a jump bar; Godot has three tabs. Taxes and Spending become read-only Budget rows. |
| Rank | `src/ui3.js:63` | `nation_sheet.gd:201-208` | shown differently | JS says "2nd" plus "a Great Power" or "among the nations" and a sparkline; Godot says "2nd of 3" from the live ledger. |
| People and literacy | `src/ui3.js:63` | `nation_sheet.gd:94-95` | shown differently | JS one People tile with a literacy subtitle; Godot two rows. Same `stat.pop` and `stat.lit`. |
| National income | `src/ui3.js:63` | `nation_sheet.gd:96` | shown | Same `stat.gdp * 12`. |
| Factory levels | `src/ui3.js:63` | none | missing | Sum of factory levels across the nation's provinces. |
| Government | `src/ui3.js:64` | `nation_sheet.gd:97` | shown | Same `gov` label. |
| Ruling party | `src/ui3.js:64` | `nation_sheet.gd:98` | shown | Same `ideo` label. |
| Economy | `src/ui3.js:64` | `nation_sheet.gd:99` | shown | Same `econ` label. |
| Trade policy | `src/ui3.js:64` | `nation_sheet.gd:100` | shown | Same `trade` label. |
| Status | `src/ui3.js:64` | `nation_sheet.gd:101` | shown | Civilized or Unrecognized from `civ`. |
| Prestige | `src/ui3.js:65` | `nation_sheet.gd:102` | shown differently | JS gauge scaled to at least 150; Godot a plain rounded number. |
| War exhaustion | `src/ui3.js:65` | `nation_sheet.gd:103` | shown differently | JS 0-100 gauge with a red state from 40; Godot the same "N of 100" text without the bar or colour. |
| Infamy | `src/ui3.js:65` | `nation_sheet.gd:104` | shown differently | JS gauge with the coalition marker at 25; Godot "x of 25" text. The coalition warning is absent. |
| Balance and reserves | `src/ui3.js:67` | `nation_sheet.gd:110-117` | shown differently | Same `net` and reserves-months formula (`treasury / -net`); JS a KPI tile with a sparkline, Godot a row and a sentence. |
| Treasury and debt | `src/ui3.js:67` | `nation_sheet.gd:111,125-126` | shown differently | JS one Treasury tile with a debt subtitle; Godot Treasury and Credit rows. |
| Taxes and tariffs | `src/ui3.js:68` | `nation_sheet.gd:119-120` | shown | Same `stat.taxes` and `stat.tariffs` under the same "Coming in" heading. |
| Pay, supplies and interest | `src/ui3.js:68` | `nation_sheet.gd:122-124` | shown | Same `stat.pay`, `stat.gov`, `stat.interest` under "Going out". |
| Debt and credit limit | `src/ui3.js:69` | `nation_sheet.gd:125-126` | shown | Same `debt` and `max(500, inc * 60)` (`src/econ.js:215`). |
| Interest rate | `src/ui3.js:69` | `nation_sheet.gd:127,212-222` | shown | Same rank bands and debt-to-income curve (`src/econ.js:216`); Godot recomputes from the published ledger rank. |
| Credit lock | `src/ui3.js:66` | `nation_sheet.gd:128-131` | shown | Same `noBorrow` month and `1836 + ceil(months / 12)` year. |
| Adjust the taxes shortcut | `src/ui3.js:70` | none | missing | JS jumps to the Taxes section when the balance is negative. |
| Default on the debt | `src/ui3.js:70` | `nation_sheet.gd:157,166-172` | shown differently | JS confirms and runs `defaultDebt`; Godot always disables the button with "no campaign order yet". |
| Repay all loans | `src/ui3.js:124` (Economy page) | `nation_sheet.gd:156` | shown differently | Same `repayall` order; JS offers it on Economy, Godot on the Budget tab. |
| Tax rate controls | `src/ui3.js:72` | `nation_sheet.gd:136-142` | shown differently | JS three sliders with effect notes, applied at once; Godot read-only percentage rows. |
| Tariff control | `src/ui3.js:72` | `nation_sheet.gd:142` | shown differently | JS slider bounded by the trade policy maximum; Godot a read-only rate. |
| Tax efficiency | `src/ui3.js:72` | `nation_sheet.gd:143-144` | shown | Same `eff.tax` percentage. |
| Spending controls | `src/ui3.js:73` | `nation_sheet.gd:145-147` | shown differently | JS four sliders with notes; Godot read-only percentages. |
| Administration efficiency | `src/ui3.js:73` | `nation_sheet.gd:148` | shown | Same `eff.admin` percentage. |
| History charts | `src/ui3.js:58-59,79` | none | missing | Population, income, factory levels and rank by year. |
| Goals and aims | `src/ui2.js:168-170` (Overview) | `nation_sheet.gd:240-253` | shown differently | JS scores goals on Overview; Godot shows the bridge's `aims` in its own tab. The default fixture publishes no aims, so it says so. |
| KPI sparklines | `src/ui3.js:63,66-67` | none | missing | History lines inside the rank, people, income, balance and treasury tiles. |

## Tooltip

JS: explanation sheets `exSheet` (`src/ui2.js:175`), causal bodies `whyNet`/`whyMil`/`whyInf`/`whyRank`/`whyInc`/
`whySup`/`whyWs` (`src/ui2.js:176-196`), section info buttons `INFO` (`src/ui3.js:23,26`), tapped tiles and gauges
(`src/ui3.js:36-40`). Godot: `tooltip.gd:20-30`, used at `province_sheet.gd:30-32,81-99` for People (`:54`) and
Unrest (`:55`).

| Feature | JS | Godot | Status | Note |
|---|---|---|---|---|
| Tap a figure for a breakdown | `src/ui3.js:36-40`; `src/ui2.js:196` | `province_sheet.gd:54-55,81-89` | shown differently | JS opens breakdowns from nation KPI tiles and gauges; Godot makes only province People and Unrest tappable. |
| Title and key/value rows | `src/ui2.js:175` | `tooltip.gd:20-29` | shown | Both show a title followed by labelled rows. |
| Intro, note and jump button | `src/ui2.js:175` | none | missing | JS explains the figure, adds a caveat and offers a page to open. |
| Signed and coloured rows | `src/ui2.js:173-174` | `tooltip.gd:25-29` | shown differently | JS marks good and bad changes; Godot prints plain text. |
| Placement | `src/ui2.js:175` | `province_sheet.gd:81-89` | shown differently | JS a centred modal sheet; Godot an inline panel inserted under the tapped row. |
| Close and toggle | `src/ui2.js:175` | `province_sheet.gd:82-84` | shown differently | JS has an X and a footer Close; Godot hides the panel when the same row is tapped again. |
| Hover or long-press label | `src/ui.js:345`; `src/ui3.js:188`; `src/ui6.js:221,240,255,317` | `tooltip_text` sites | shown differently | JS uses `title`; Godot sets `tooltip_text` on some controls; the sites are in the notes. |
| Disabled control says why | `src/ui3.js:43-44` | `nation_sheet.gd:170-171` | shown | JS uses an `aria-label` and a `.why` line; Godot a tooltip plus a printed reason. |
| Causal breakdowns | `src/ui2.js:176-196` | none | missing | Treasury, militancy, infamy, rank, income, supply limit and war score. |
| Section information buttons | `src/ui3.js:23,26` | none | missing | The "i" button on every JS fold header. |

## Missing features and proposed ticket titles

| Missing feature | Proposed ticket title |
|---|---|
| Owner flag, terrain | Province sheet: add the owner flag and terrain to the header |
| Militancy, literacy, culture mix, migration | Province sheet: publish and show militancy, literacy, culture mix and migration |
| Administration row | Province sheet: port the company administration row (generalise or drop the GBR-only path) |
| Factories, construction, buildings, forces | Province sheet: show factories, works under construction, buildings and forces |
| Build, Recruit, Colonize, claim, nation link | Province sheet: add the province orders and the owner nation link |
| Government and party subtitle | Nation sheet: add the government and party subtitle |
| Factory levels, KPI sparklines | Nation sheet: add factory levels and KPI sparklines |
| Adjust-taxes shortcut | Nation sheet: add the adjust-taxes shortcut to the Budget tab |
| History charts | Nation sheet: add the History tab with population, income, factory and rank charts |
| Explanation intro, note and jump | Tooltip: add the explanation intro, note and jump button |
| Causal breakdowns | Tooltip: add causal breakdowns for treasury, militancy, infamy, rank, income, supply and war score |
| Section information buttons | Tooltip: add the section information buttons to the Godot sheets |

## Notes

- Godot `tooltip_text` sites: `nation_sheet.gd:170`, `diplomacy_sheet.gd:105,111`, `military_sheet.gd:163`,
  `research_sheet.gd:183` and `save_menu.gd:120`.
- The JS India administration row is a nation-specific path: `src/regional.js:201-205` returns a value only for `GBR`
  and only for DEL, CAL and BOM. The review rule asks for the same rules for every nation, so a port ticket must either
  generalise the rule (company-run provinces for any nation that has them) or record an owner decision to drop it.
- The view fixture (`godot/tests/fixtures/campaign_view_seed7.json`, built by `tools/export_view_fixture.mjs:38-45`)
  publishes `popGroups` with `n`, `inc` and `cash` only, one province-level `culture`, a factory count and no `aims` or
  `ledger` by default. Militancy, literacy, the culture mix and the live rank therefore need view fields or a bridge,
  not only sheet code. The gap is recorded at `docs/GODOT_VIEW_CONTRACT.md:113-116` and `:32-43`; the C# `CampaignView`
  at `sim/LongCentury.Sim/CampaignView.cs:12-39` still publishes only the top-level fields.
- Behaviour equality of the figures is not proven here; the parity audit (#762, #1075) owns that. Map tap routing and
  translation coverage are also out of scope.
- Existing tests cover the ported parts: `godot/tests/province_sheet_test.gd:59-85` (header, farms, mines, railway,
  fort, people and unrest breakdowns) and `godot/tests/nation_sheet_test.gd:43-61,96-120` (summary, budget, rank,
  credit lock, repay and aims through a bridge). No test is changed.
- Not run locally: this machine has no Godot binary. This is a docs-only change; `git diff --check` is the only check.
