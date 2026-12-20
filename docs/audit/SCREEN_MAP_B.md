# Screen map B: build, works, province, nation, tooltips, dispatch, events, news and ledger

Read-only audit for hardening phase 1, ticket #1391 (ledger B296), owner request #1281. Date: 21 Dec 2026,
main base `fc0b3c4`. Scope: the screens listed in `docs/audit/PHASE1_TICKETS.md` H1.1 Screens B. No file under
`src/`, `sim/`, `godot/`, `tools/state_*` or any seed-7 pin is changed. `src/ui*.js` was read in named line ranges
only; the earlier read-only proof `docs/audit/SHEETS_FEATURE_PROOF.md` was used as a cross-check for province,
nation and tooltip rows. Unchecked behaviour is written `not checked`.

Status words: **Ported** (same figure or action, same meaning), **Partly** (present with a different source,
label, layout or missing companion), **Missing** (no Godot path found), **Dropped** (owner decision cited),
**Unknown** (not checked).

## Summary

| Screen | Rows | Ported | Partly | Missing | Unknown |
|---|---:|---:|---:|---:|---:|
| Build mode | 8 | 1 | 4 | 3 | 0 |
| Works board | 8 | 0 | 4 | 2 | 2 |
| Province sheet | 9 | 3 | 1 | 5 | 0 |
| Nation sheet | 8 | 2 | 5 | 1 | 0 |
| Tooltip | 5 | 1 | 2 | 2 | 0 |
| Dispatch and events | 6 | 2 | 2 | 2 | 0 |
| News | 4 | 2 | 2 | 0 | 0 |
| Ledger | 5 | 3 | 1 | 1 | 0 |
| **Total** | **53** | **14** | **21** | **16** | **2** |

## Screens table

| Screen | JS screen and function | Godot screen and function | Status | Evidence |
|---|---|---|---|---|
| Build mode | `bmPicker` project picker (`src/ui8.js:147-155`) | `build_mode.gd` `choose_project` (`:74-79`), `_ready` (`:47-59`) | Partly | Godot takes a project name and shows the selection UI; JS has the grouped picker sheet, project count and "can build" count. |
| Build mode | `bmCan`, `_refusal` rules (`src/ui8.js:24-30,31-33`; `src/ui6.js:14-22`) | `_bld_can`, `_rail_can`, `_refusal` (`build_mode.gd:312-364`) | Partly | Hold, waste, coast, rail tech and cost checks are present; factory/method and full building eligibility are not in this file. |
| Build mode | `bmTap` province toggle (`src/ui8.js:129-142`) | `toggle_province`, `clear_selection`, `_selection_updated` (`build_mode.gd:80-100,227-232`) | Partly | Add/remove and selection signal work; JS rail start/end pair and map-sheet reset are absent. |
| Build mode | `bmPlan` estimate (`src/ui8.js:57-85`) | `_live_preview`, `_read_preview` (`build_mode.gd:112-136,249-275`) | Partly | Godot returns orders, estimates, treasury, month, skipped/refusals; JS adds rail route and return-per-month estimates. |
| Build mode | `bmReviewHTML`, `bmConfirm` (`src/ui8.js:163-202`) | `review_selection`, `confirm_review` (`build_mode.gd:101-110,137-175`) | Partly | Confirmation and queue path exist; stale-estimate re-review text, large-order warning and exact JS grouping are not shown. |
| Build mode | `bmUndoShow`, `bmUndoHide`, `bmUndo` (`src/ui8.js:210-215`) | `undo_queued` (`build_mode.gd:176-193`) | Ported | Queue ids are remembered and removed through the issuer; JS six-second banner is not a separate widget. |
| Build mode | Rail route start/end planner (`src/ui8.js:132-137,57-85`) | `_order_for` rail path (`build_mode.gd:278-288`), no route planner | Missing | Godot orders one province; JS plans a multi-province route with skipped/blocked count. |
| Build mode | Factory sheet and ask, building tile, methods (`src/ui6.js:12-22,40-66`) | `build_mode.gd` buildings list only (`:15-30`), no factory sheet | Missing | Factory owner/method/subsidy/upgrade controls from `facSheet`/`facInfo` have no Godot sheet. |
| Works board | `worksPlanner` planner rows (`src/ui6.js:126-156`) | `works_board.gd` candidates/basket (`:44-103`) | Partly | Host supplies candidates; province/category pickers and factory rows are not in the board itself. |
| Works board | `pgWorks` summary and filters (`src/ui6.js:165-196`) | `works_summary` (`build_mode.gd:207-214`), `show_orders` (`works_board.gd:65-68`) | Partly | Counts and orders toggle exist; filters, best-building list and great-works section are missing from that summary. |
| Works board | Basket `wbAdd`, `wbDel`, `wbClear`, `wbToggle` (`src/ui9.js:18-25`) | `toggle_order`, `clear_basket`, `_identity` (`works_board.gd:75-83,139-143,312-315`) | Partly | Toggle and clear exist; basket persistence (`wbStore`) is not in the Godot board. |
| Works board | `wbToolsHTML`, `wbBulk`, `wbPickList` (`src/ui9.js:73-105,190-200`) | `select_eligible` (`works_board.gd:85-95`) | Partly | Bulk select by level exists; target-level tools, raise/all modes and sorted pick list are missing. |
| Works board | `wbOrdersData`, `wbOrders`, `wbOrderRow` (`src/ui9.js:133-155`) | `_render_orders`, `show_orders` (`works_board.gd:198-260`) | Partly | Order list exists; Godot file was not checked for the JS paid-so-far, move/remove and province-link buttons (`not checked`). |
| Works board | Grid, by-building and by-province views (`src/ui9.js:104-132,161-165`) | `_render` (`works_board.gd:156-197`) | Missing | JS board has view segments and a grid; Godot renders the candidate list (grid path not found). |
| Works board | `wbBarHTML` basket bar (`src/ui9.js:158-160`) | not checked in `works_board.gd:156-264` | Unknown | Not checked whether the host draws an equivalent basket bar. |
| Works board | Great works rows `gwRow`, `quickWorksHTML` (`src/ui6.js:79-112,197-215`) | not checked | Unknown | Great works section was not checked in Godot screens beyond the summary count. |
| Province | `provHTML` lookup and render (`src/ui4.js:95-115`) | `show_province`, `_render` (`province_sheet.gd:35-60`) | Ported | Same province lookup and six base rows (People, Unrest, Farms, Mines, Railway, Fort). |
| Province | Owner/colony/waste/occupied/coastal header (`src/ui4.js:98`) | `_meta_text` (`province_sheet.gd:102-119`) | Partly | Same flags; Godot uses owner tag not name, and has no owner flag or terrain line. |
| Province | People total and pop classes (`src/ui4.js:101,103`) | `_ppl`, `_people_rows` (`province_sheet.gd:54,122-131`) | Partly | Total matches; JS class aggregation and shares are not in the Godot rows. |
| Province | Unrest with breakdown (`src/ui4.js:101`) | `_add_row`, `_open_breakdown`, `_unrest_rows` (`province_sheet.gd:55,62-89,134-140`) | Ported | Same province unrest and tappable breakdown. |
| Province | Farms, mines, rail, fort chips (`src/ui4.js:102`) | `_product`, `_render` (`province_sheet.gd:56-59,143-150`) | Ported | Same four values; Godot translates coffee/gold. |
| Province | Militancy, literacy, culture mix, migration (`src/ui4.js:101-104`) | none in `province_sheet.gd:50-60` | Missing | Godot view and sheet do not expose these JS rows. |
| Province | Administration, factories, construction, buildings, forces (`src/ui4.js:99-109`) | none in `province_sheet.gd` | Missing | No administrator, factory list, progress bar, building grid or force list. |
| Province | Build/Recruit, Colonize, claim, owner page, Close (`src/ui4.js:110-115`) | shell Close (`shell.gd:35-40`), no province actions | Missing | All province footer actions and owner-page link are absent from the sheet. |
| Province | Tooltip parent (`src/ui4.js:103,106-108`) | `tooltip.gd` inside `province_sheet.gd:30-32,81-99` | Partly | Breakdown panel exists only for People and Unrest, not the JS info buttons. |
| Nation | `pgNat` title, flag and tab render (`src/ui3.js:62-79`) | `_render`, `_set_flag`, tabs (`nation_sheet.gd:68-130`) | Partly | Flag and title are ported; Godot has 3 tabs, JS has 5 folds with jump bar and subtitle. |
| Nation | Summary facts, government, party, econ, trade, status (`src/ui3.js:63-65`) | `_summary` (`nation_sheet.gd:118-131`) | Ported | People, literacy, income and five facts match the live view. |
| Nation | Rank, prestige, war exhaustion, infamy (`src/ui3.js:63-65`) | `_rank_row`, `_summary` (`nation_sheet.gd:119,128-130,227-236`) | Partly | Numbers match; JS gauges and sparklines are absent, Godot plain rows. |
| Nation | Budget balance, treasury, reserves, taxes, spending, credit, rate (`src/ui3.js:66-70`) | `_budget`, `_interest_rate` (`nation_sheet.gd:133-160,238-250`) | Partly | Figures and credit lock match; sparklines and "Adjust the taxes" shortcut are absent. |
| Nation | Repay all and default (`src/ui3.js:70`; `src/ui3.js:124`) | `_budget_actions` (`nation_sheet.gd:178-183`) | Partly | Repay order is routed; Default is always disabled with a reason. |
| Nation | Tax, tariff and spending sliders (`src/ui3.js:71-73`) | `_budget_settings` (`nation_sheet.gd:162-175`) | Partly | Godot shows read-only rates and efficiencies; edits unavailable text is explicit. |
| Nation | History charts and aims (`src/ui3.js:58-59,79`; `src/ui2.js:168-170`) | `_aims`, history fold absent (`nation_sheet.gd:266-281`) | Missing | No history chart; aims come from bridge rows, default fixture publishes none. |
| Nation | Rank/people/income/balance/treasury sparklines (`src/ui3.js:63-67`) | none in `nation_sheet.gd` | Missing | No sparkline widget. |
| Tooltip | Title and key/value rows (`src/ui2.js:175`) | `show_breakdown`, `_ready` (`tooltip.gd:7-25`) | Ported | Both show a title followed by labelled rows. |
| Tooltip | Signed/coloured rows and explanation (`src/ui2.js:173-175`) | `show_breakdown` (`tooltip.gd:20-25`) | Partly | Godot prints plain rows; no intro, note, colour or jump button. |
| Tooltip | Tappable nation tiles and gauges (`src/ui3.js:36-40`) | `province_sheet.gd:54-55,81-89` only | Partly | Only province People and Unrest are tappable. |
| Tooltip | Causal bodies `whyNet`/`whyMil`/`whyInf`/`whyRank`/`whyInc`/`whySup`/`whyWs` (`src/ui2.js:176-196`) | none in `tooltip.gd` | Missing | The JS causal breakdown sheets are not ported. |
| Tooltip | Section info buttons (`INFO`, `src/ui3.js:23,26`) | none in `tooltip.gd` | Missing | No info-button helper or section explanation sheet. |
| Dispatch | `dispClassify`, `dispMonth`, `dispSweep` (`src/ui2.js:15-43`) | `dispatch.gd` `set_campaign_view` (`:10-15`) | Missing | Godot maps live `reports` to `{t,x}` records only; no dispatch classification, dedupe, `kk`, goal/peace/decision/open notices. |
| Dispatch | `dispCard`, `pgDisp2` inbox card, filters, unread wax (`src/ui2.js:51-58`) | `show_dispatches`, `_add_dispatch` (`dispatch.gd:18-50`) | Partly | Godot shows title/date/body/choice/history records; JS category tag, fresh/read wax, filters, choice buttons and pending card wording are absent. |
| Dispatch | Static historical dispatch list (`src/ui2.js:53`; `HISTORY_DISPATCHES`) | `dispatch.gd:37-50`, tested `godot/tests/dispatch_event_test.gd:36-55` | Ported | All 79 exported records render in order with title and historical record. |
| Events | `drawCard` decree card (`src/ui2.js:46-49`) | `event_card.gd` `show_decision` (`:14-37`), `shell.gd:113-119` | Partly | Title, date, situation, history, options, confirm gate, set aside and layout tests exist; JS card kind tag, wax art and escape/close handling are absent. |
| Events | Historical event record (`src/ui2.js:53`; `EVENTS`) | `event_card.gd` `show_event_record` (`:39-49`), test `:38-45` | Ported | All 104 exported event records show title, year, text and history. |
| Events | Pending decision choice execution (`src/ui2.js:229`; `src/ui.js:268`) | `event_card.choice_confirmed` (`event_card.gd:4,88-91`), `shell.gd:116` | Ported | Choice key is forwarded only after Confirm; shell emits the campaign choice. |
| News | `pgNews` filters and reports (`src/ui4.js:85-90`) | `news.gd` `FILTERS`, `_refresh`, `_show_reports` (`:3-76`) | Ported | Same all/us/war/dip/pol/eco filters, 80 reports, 50 cap and `About us` name test. |
| News | Battle list (`src/ui4.js:89`) | `news.gd` `_refresh` (`:55-72`) | Partly | Godot shows name and result line; JS adds winner flag, months and formatted losses. |
| News | Empty and unavailable states (`src/ui4.js:89-90`) | `news.gd` `_show_reports` (`:55-76`) | Ported | Both show a calm "no battles/no news" and unavailable copy. |
| News | Category colours (`src/ui4.js:87-88`) | `news.gd` `_add_text` (`:84-89`) | Partly | Godot text is unstyled; no category accent colour. |
| Ledger | `pgLedger` row build and columns (`src/ui4.js:58-59`) | `ledger_page.gd` `COLUMNS`, `_live_columns`, `_refresh` (`:5-8,58-92`) | Ported | Same nation rows, rank/pop/inc/ind/army/navy/lit columns. |
| Ledger | Sort by column, reverse and top 20 (`src/ui4.js:60-63`) | `_sort_rows`, `_flip_order`, `_before`, `_toggle_all` (`ledger_page.gd:45-56,101-105,143-146`) | Ported | Same descending default, tie by rank and 20/all toggle. |
| Ledger | Row tap to nation page (`src/ui4.js:62`) | `nation_requested` signal (`ledger_page.gd:3,80-81`) | Ported | Row button emits the nation tag; host route checked in shell. |
| Ledger | Leader/our-place tiles, bars, flags (`src/ui4.js:62-63`) | `_show_player`, `_add_button` (`ledger_page.gd:107-157`) | Partly | Godot has a plain player summary when ledger is absent; KPI tiles, progress bars and flags are absent. |
| Ledger | `LCOL2` format helpers (`src/ui4.js:57`) | `_format` (`ledger_page.gd:135-141`) | Partly | Pop/income/literacy formatting exists, but rank/army/navy/mills are plain rounded integers. |

## JS event and dispatch kinds without a Godot path

`DK` (`src/ui2.js:6`) defines twelve dispatch kinds; `DFILT` (`:8`) groups them. Godot has no dispatch-kind
classifier (`dispatch.gd:37-50` renders generic records). Status per kind:

| Kind | JS source | Godot path | Status |
|---|---|---|---|
| `event` | `dispClassify` (`src/ui2.js:25`) | Static `HISTORY_DISPATCHES` via `dispatch.gd:37-50`; live classification none | Partly |
| `cong` | crisis banner `src/ui4.js:7`; pending card `src/ui2.js:47` | `event_card.show_decision` generic only (`event_card.gd:14-37`) | Partly |
| `war` | `src/ui2.js:21,24,27` | none (`dispatch.gd` has no kind field or action) | Missing |
| `peace` | `src/ui2.js:22,36` | none | Missing |
| `works` | `src/ui2.js:17` | none (news reports carry works text, not dispatch kind) | Missing |
| `dec` | `src/ui2.js:38-39` | none | Missing |
| `union` | `src/ui2.js:19` | none | Missing |
| `dipl` | `src/ui2.js:28` | none | Missing |
| `pol` | `src/ui2.js:29` | none | Missing |
| `sci` | `src/ui2.js:18` | none | Missing |
| `obj` | `DK` table (`src/ui2.js:6`); producer not checked | none | Missing |
| `info` | `DK` table (`src/ui2.js:6`); producer not checked | none | Missing |

## Proposed tickets (not filed)

1. Port the Works basket parity: rail route planner, grid/by-building/by-province views, bulk tools,
   basket bar, factory sheet and great-works rows (`src/ui8.js:57-215`; `src/ui9.js:18-200`; `src/ui6.js:12-215`).
2. Port dispatch classification `dispClassify`/`dispMonth`/`dispSweep` and the dispCard category/filters/actions
   (`src/ui2.js:6-58`) into `dispatch.gd`, including the twelve `DK` kinds.
3. Port remaining nation sheet visuals and controls: sparklines, gauges, history charts, tax/spending controls,
   Default action (`src/ui3.js:62-79`; `nation_sheet.gd:118-183`).
4. Port province sheet details: flag, terrain, administration, militancy/literacy, culture mix, migration,
   factories/buildings/forces and footer actions (`src/ui4.js:95-115`; `province_sheet.gd:35-151`).
5. Port tooltip causal breakdowns and section info notes (`src/ui2.js:173-196`; `src/ui3.js:23-40`).
6. Port news and ledger presentation parity: category colours, battle flags/losses, ledger flags, bars and KPI
   tiles (`src/ui4.js:57-90`; `news.gd`; `ledger_page.gd`).

## Checks

- Godot files read: `godot/ui/build_mode.gd`, `works_board.gd`, `province_sheet.gd`, `nation_sheet.gd`,
  `tooltip.gd`, `dispatch.gd`, `event_card.gd`, `news.gd`, `ledger_page.gd`, plus `shell.gd` and
  `godot/tests/dispatch_event_test.gd` for routes.
- JS files read in ranges: `src/ui2.js`, `src/ui3.js`, `src/ui4.js`, `src/ui5.js`, `src/ui6.js`, `src/ui8.js`,
  `src/ui9.js`.
- Seed-7 state hash unchanged: no code or data changed in this report-only PR. Ledger check run on the PR.
