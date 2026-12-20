# Paused JS tickets audit (H1.2b, ledger B293, ticket #1388)

Date: 21 Dec 2026. Read-only report. Base: `origin/main` at `fc0b3c4`.

Sources read: `docs/GODOT_TICKET_MAP.md` (especially line 3, line 8, lines 12-31 and the table at lines 33-217),
`gh issue list --label paused:js --state all` and `gh pr list --label paused:js --state all`, `docs/GODOT_PLAN.md:115-146`
(GD1-GD31 issue numbers), `gh issue view #733` to `#763` (GD issue states), and `docs/audit/PORT_GAP_SWEEP.md:35` (paused JS tickets left out).

Labels used: **Ported** = mapped GD1-GD31 issue is closed; **Dropped** = owner-closed by owner decision of 5 Dec 2026 (B122, B123);
**Missing** = mapped post-parity GD101-GD112 has no issue opened yet; **Unknown** = paused:js issue not in the map. **Partly** is not used.

## Counts

| Item | Map header (`docs/GODOT_TICKET_MAP.md:31`) | Current check |
|---|---|---|
| Paused JS tickets in map section 3 | 184 (165 issues, 19 pull requests) | 184 rows parsed (165 issues, 19 PRs) |
| Mapped to a Godot ticket | 155 | 155 (57 GD1-GD31, 98 GD101-GD112) |
| Owner to close | 29 | 29, all CLOSED in GitHub |
| Current `paused:js` issues | 165 in map | 166: the 165 map issues plus #1010 not in map |
| Current `paused:js` pull requests | 19 | 19: 18 CLOSED, 1 MERGED (#548) |
| GD1-GD31 successor issues #733-#763 | not checked in map | 31 of 31 CLOSED |
| Findings: Ported | - | 57 |
| Findings: Dropped (owner-closed) | - | 29 |
| Findings: Missing (no open successor issue) | - | 98 |
| Findings: Unknown (not in map) | - | 1 (#1010) |
| Gaps (Missing + Unknown) | - | 99 |

The map header counts match: 184 = 165 issues + 19 PRs, 155 mapped to a Godot ticket, 29 owner to close.

## Gaps

All 98 paused tickets mapped to GD101-GD112 have no successor issue to point at: `docs/GODOT_TICKET_MAP.md:8` says those
post-parity tickets "are not opened as issues yet" and are opened at phase G7. `gh issue list --state all` finds no
GD101-GD112 issues, so none of these rows has a closed GD issue, an owner close, or an open successor issue number.

| # | Kind | Map line | Successor | Missing reason |
|---|---|---|---|---|
| #710 | issue | 35 | GD102 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #702 | issue | 37 | GD102 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #701 | issue | 38 | GD102 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #682 | issue | 41 | GD101 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #650 | issue | 47 | GD112 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #636 | issue | 50 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #635 | issue | 51 | GD107 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #634 | issue | 52 | GD103 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #633 | issue | 53 | GD103 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #622 | issue | 58 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #621 | issue | 59 | GD112 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #620 | issue | 60 | GD112 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #569 | issue | 83 | GD106 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #548 | PR | 85 | GD112 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #524 | issue | 88 | GD102 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #504 | issue | 89 | GD111 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #497 | issue | 93 | GD105 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #495 | issue | 95 | GD103 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #494 | issue | 96 | GD103 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #493 | issue | 97 | GD105 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #492 | issue | 98 | GD104 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #449 | issue | 104 | GD102 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #431 | issue | 115 | GD102 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #430 | issue | 116 | GD102 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #429 | issue | 117 | GD102 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #428 | issue | 118 | GD102 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #427 | issue | 119 | GD102 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #425 | issue | 121 | GD102 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #424 | issue | 122 | GD102 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #377 | issue | 128 | GD101 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #360 | issue | 132 | GD112 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #319 | issue | 137 | GD105 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #289 | issue | 139 | GD101 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #229 | issue | 141 | GD111 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #196 | issue | 143 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #195 | issue | 144 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #194 | issue | 145 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #193 | issue | 146 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #192 | issue | 147 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #191 | issue | 148 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #190 | issue | 149 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #189 | issue | 150 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #188 | issue | 151 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #187 | issue | 152 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #176 | issue | 153 | GD108 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #175 | issue | 154 | GD108 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #174 | issue | 155 | GD108 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #163 | issue | 157 | GD110 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #149 | issue | 158 | GD105 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #148 | issue | 159 | GD108 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #140 | issue | 160 | GD110 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #139 | issue | 161 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #134 | issue | 163 | GD110 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #129 | issue | 164 | GD110 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #128 | issue | 165 | GD110 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #127 | issue | 166 | GD110 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #124 | issue | 167 | GD112 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #123 | issue | 168 | GD104 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #122 | issue | 169 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #121 | issue | 170 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #120 | issue | 171 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #119 | issue | 172 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #113 | issue | 178 | GD101 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #112 | issue | 179 | GD101 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #111 | issue | 180 | GD101 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #110 | issue | 181 | GD101 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #109 | issue | 182 | GD101 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #108 | issue | 183 | GD101 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #107 | issue | 184 | GD101 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #106 | issue | 185 | GD101 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #105 | issue | 186 | GD101 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #101 | issue | 188 | GD112 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #97 | issue | 189 | GD112 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #96 | issue | 190 | GD111 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #84 | issue | 193 | GD108 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #83 | issue | 194 | GD107 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #76 | issue | 195 | GD105 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #70 | issue | 197 | GD103 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #69 | issue | 198 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #68 | issue | 199 | GD105 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #67 | issue | 200 | GD104 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #66 | issue | 201 | GD103 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #65 | issue | 202 | GD103 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #64 | issue | 203 | GD103 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #61 | issue | 204 | GD107 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #56 | issue | 205 | GD107 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #54 | issue | 206 | GD103 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #49 | issue | 207 | GD112 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #47 | issue | 208 | GD105 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #46 | issue | 209 | GD103 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #45 | issue | 210 | GD103 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #43 | issue | 211 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #42 | issue | 212 | GD105 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #41 | issue | 213 | GD109 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #40 | issue | 214 | GD107 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #39 | issue | 215 | GD105 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #6 | issue | 217 | GD112 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #5 | issue | 218 | GD103 | GD post-parity ticket not opened as an issue (`docs/GODOT_TICKET_MAP.md:8`) |
| #1010 | issue | not in map | none mapped | extra `paused:js` issue not in GODOT_TICKET_MAP.md; state OPEN; labels `paused:js`, `paused:port-first`, `post-1.0` |

Additional cleanup notes (not counted as gaps because their successor is closed):
- `#227` (`LAND6: tablets and foldables use the ra?`) maps to closed GD18 (#751) but is still OPEN: `gh issue view #227`; `docs/GODOT_TICKET_MAP.md:142`.
- `#548` is a merged `paused:js` PR mapped to post-parity GD112; the map row still needs an owner/planner update (`docs/GODOT_TICKET_MAP.md:85`, `gh pr view #548`: MERGED).

## Proposed tickets (not filed)

1. Open the twelve post-parity Godot issues GD101-GD112 (or map their 98 paused tickets to existing open successor issues)
   and update `docs/GODOT_TICKET_MAP.md` section 3 with the issue numbers. Evidence: `docs/GODOT_TICKET_MAP.md:8,12-26,31`; gap list above.
2. Add `#1010` (CLOCK1b, OPEN, `paused:js`) to `docs/GODOT_TICKET_MAP.md` section 3, likely under GD101 daily clock, or mark it owner-closed.
3. Close or re-map paused `#227` (LAND6) whose successor GD18 #751 is closed, and update `#548` (merged PR) in the map.

## Every paused JS ticket in the map

Map line = `docs/GODOT_TICKET_MAP.md` line. State = GitHub state of the paused ticket itself.

| # | Kind | Map line | Ticket | Successor | Finding | Evidence |
|---|---|---|---|---|---|---|
| #710 | issue | 35 | SAVE1: replayable bug saves with pass/fail checks | GD102 | Missing | GODOT_TICKET_MAP.md:8 (GD102 not opened); gh issue view #710: OPEN; map:35 |
| #709 | issue | 36 | SCN1: one representative map scene, side-by-side review i? | GD4 | Ported | GODOT_PLAN.md:161 (GD4 #737 CLOSED); gh issue view #737: CLOSED; map:36 |
| #702 | issue | 37 | CAN1: nightly regression canary on key numbers | GD102 | Missing | GODOT_TICKET_MAP.md:8 (GD102 not opened); gh issue view #702: CLOSED; map:37 |
| #701 | issue | 38 | CISKIP1: skip the century simulation when no engine file ? | GD102 | Missing | GODOT_TICKET_MAP.md:8 (GD102 not opened); gh issue view #701: CLOSED; map:38 |
| #689 | PR | 39 | NAVBUG1: Anchor fleet badges offshore | owner to close: JS fleet badge PR, redone? | Dropped | gh issue view #689: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:39 |
| #686 | PR | 40 | DETAIL1: Add lens cards and province details | owner to close: JS screen PR, redone in G? | Dropped | gh issue view #686: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:40 |
| #682 | issue | 41 | CLOCK1: remove End day and the Advance time sheet; pause ? | GD101 | Missing | GODOT_TICKET_MAP.md:8 (GD101 not opened); gh issue view #682: CLOSED; map:41 |
| #680 | issue | 42 | FE1b: replace hard-coded colours in ui.css, ui3.css and m? | GD18 | Ported | GODOT_PLAN.md:134 (GD18 #751 CLOSED); gh issue view #751: CLOSED; map:42 |
| #679 | issue | 43 | TAPBUG1: tap on ZUR fails at 150 px wide (fails on main t? | GD3 | Ported | GODOT_PLAN.md:119 (GD3 #736 CLOSED); gh issue view #736: CLOSED; map:43 |
| #676 | issue | 44 | PHONE2: phone check on a Galaxy A56 with the new map gest? | GD5 | Ported | GODOT_PLAN.md:162 (GD5 #738 CLOSED); gh issue view #738: CLOSED; map:44 |
| #671 | issue | 45 | LUNA1: owner starts the Luna and Sol agents on the first ? | owner to close: JS agent start-up, no JS ? | Dropped | gh issue view #671: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:45 |
| #667 | PR | 46 | SPEED1 + DAY8: Add five speeds and pause to the day clock | owner to close: JS day-clock PR, redone i? | Dropped | gh issue view #667: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:46 |
| #650 | issue | 47 | REV22: finish the review of AI Studio's 27 Nov engine cha? | GD112 | Missing | GODOT_TICKET_MAP.md:8 (GD112 not opened); gh issue view #650: CLOSED; map:47 |
| #648 | issue | 48 | MAPTILT1: Gentle map tilt up close (option B), upright la? | GD4 | Ported | GODOT_PLAN.md:161 (GD4 #737 CLOSED); gh issue view #737: CLOSED; map:48 |
| #644 | issue | 49 | FE13b: Painted relief up close, cross-fade with the atlas? | GD4 | Ported | GODOT_PLAN.md:161 (GD4 #737 CLOSED); gh issue view #737: CLOSED; map:49 |
| #636 | issue | 50 | RPL1: Border replay, end-of-century page and branch save | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #636: OPEN; map:50 |
| #635 | issue | 51 | TRG1: JSON trigger and action rules for decisions and eve? | GD107 | Missing | GODOT_TICKET_MAP.md:8 (GD107 not opened); gh issue view #635: CLOSED; map:51 |
| #634 | issue | 52 | PM1: Production methods unlocked by research | GD103 | Missing | GODOT_TICKET_MAP.md:8 (GD103 not opened); gh issue view #634: CLOSED; map:52 |
| #633 | issue | 53 | WM1: World-market import fallback and shortage floor | GD103 | Missing | GODOT_TICKET_MAP.md:8 (GD103 not opened); gh issue view #633: CLOSED; map:53 |
| #632 | issue | 54 | UIB1: data-bind and string-table binder for rebuilt scree? | GD18 | Ported | GODOT_PLAN.md:134 (GD18 #751 CLOSED); gh issue view #751: CLOSED; map:54 |
| #630 | issue | 55 | MAPID1: Province-ID texture map with Uint16 picker and co? | GD3 | Ported | GODOT_PLAN.md:119 (GD3 #736 CLOSED); gh issue view #736: CLOSED; map:55 |
| #624 | issue | 56 | FE29: Remove the old pages and jump bar once every view h? | owner to close: no old pages exist in God? | Dropped | gh issue view #624: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:56 |
| #623 | issue | 57 | FE28: Performance pass on the A56: draw calls, atlas coun? | GD5 | Ported | GODOT_PLAN.md:162 (GD5 #738 CLOSED); gh issue view #738: CLOSED; map:57 |
| #622 | issue | 58 | FE27: Motion and feedback: plate press 90 ms, sheet slide? | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #622: CLOSED; map:58 |
| #621 | issue | 59 | FE26: Text scale 125% and automatic contrast check 4.5:1 | GD112 | Missing | GODOT_TICKET_MAP.md:8 (GD112 not opened); gh issue view #621: CLOSED; map:59 |
| #620 | issue | 60 | FE25: Colour-blind modes (three palettes plus hatching fo? | GD112 | Missing | GODOT_TICKET_MAP.md:8 (GD112 not opened); gh issue view #620: CLOSED; map:60 |
| #619 | issue | 61 | FE24: Title and loading screen: history line, newspaper, ? | GD24 | Ported | GODOT_PLAN.md:140 (GD24 #757 CLOSED); gh issue view #757: CLOSED; map:61 |
| #618 | issue | 62 | FE23: Event card: engraving picture, text, two to three c? | GD23 | Ported | GODOT_PLAN.md:139 (GD23 #756 CLOSED); gh issue view #756: CLOSED; map:62 |
| #617 | issue | 63 | FE22: Research sheet and tech list; Study map mode | GD20 | Ported | GODOT_PLAN.md:136 (GD20 #753 CLOSED); gh issue view #753: CLOSED; map:63 |
| #616 | issue | 64 | FE21: Military sheet: theatres, armies, orders, recruitme? | GD21 | Ported | GODOT_PLAN.md:137 (GD21 #754 CLOSED); gh issue view #754: CLOSED; map:64 |
| #615 | issue | 65 | FE20: Economy sheet: goods with trends, treasury chart, t? | GD20 | Ported | GODOT_PLAN.md:136 (GD20 #753 CLOSED); gh issue view #753: CLOSED; map:65 |
| #614 | issue | 66 | FE19: Diplomacy sheet with war-risk dial and reasons (V3-? | GD21 | Ported | GODOT_PLAN.md:137 (GD21 #754 CLOSED); gh issue view #754: CLOSED; map:66 |
| #613 | issue | 67 | FE18: Nation sheet: Summary, Budget, Aims tabs (V3-4) | GD19 | Ported | GODOT_PLAN.md:135 (GD19 #752 CLOSED); gh issue view #752: CLOSED; map:67 |
| #612 | issue | 68 | FE17: Province sheet (V3-2) and province tooltip | GD19 | Ported | GODOT_PLAN.md:135 (GD19 #752 CLOSED); gh issue view #752: CLOSED; map:68 |
| #609 | issue | 69 | FE14: Labels: curved nation names, province names only wh? | GD4 | Ported | GODOT_PLAN.md:161 (GD4 #737 CLOSED); gh issue view #737: CLOSED; map:69 |
| #608 | issue | 70 | FE13a: Far zoom paper atlas: drawn mountain, forest and r? | GD4 | Ported | GODOT_PLAN.md:161 (GD4 #737 CLOSED); gh issue view #737: CLOSED; map:70 |
| #607 | issue | 71 | FE12: Borders: polylines precomputed from geometry; count? | GD4 | Ported | GODOT_PLAN.md:161 (GD4 #737 CLOSED); gh issue view #737: CLOSED; map:71 |
| #605 | issue | 72 | FE10: Alerts: one dispatch at a time ranked by severity, ? | GD23 | Ported | GODOT_PLAN.md:139 (GD23 #756 CLOSED); gh issue view #756: CLOSED; map:72 |
| #604 | issue | 73 | FE9: Tooltips and nested breakdowns: tap a number for its? | GD19 | Ported | GODOT_PLAN.md:135 (GD19 #752 CLOSED); gh issue view #752: CLOSED; map:73 |
| #603 | issue | 74 | FE8: Lens system: rail button opens its sheet and sets th? | GD18 | Ported | GODOT_PLAN.md:134 (GD18 #751 CLOSED); gh issue view #751: CLOSED; map:74 |
| #602 | issue | 75 | FE7: Shell: rail, top bar with 5 gauges, map viewport, sh? | GD18 | Ported | GODOT_PLAN.md:134 (GD18 #751 CLOSED); gh issue view #751: CLOSED; map:75 |
| #601 | issue | 76 | FE6: Component gallery (dev build only) and a layout test? | GD18 | Ported | GODOT_PLAN.md:134 (GD18 #751 CLOSED); gh issue view #751: CLOSED; map:76 |
| #600 | issue | 77 | FE5: UI kit: `ui_kit.js` and `ui_kit.css` with the 12 com? | GD18 | Ported | GODOT_PLAN.md:134 (GD18 #751 CLOSED); gh issue view #751: CLOSED; map:77 |
| #599 | issue | 78 | FE4: Icon build: export SVGs to `assets/icons/`, `tools/i? | GD18 | Ported | GODOT_PLAN.md:134 (GD18 #751 CLOSED); gh issue view #751: CLOSED; map:78 |
| #592 | issue | 79 | UIPLAN1: carry out the frontend plan (FE0-FE29) with a So? | GD18 | Ported | GODOT_PLAN.md:134 (GD18 #751 CLOSED); gh issue view #751: CLOSED; map:79 |
| #581 | PR | 80 | MAP1: Show PixiJS infrastructure detail by zoom | owner to close: PixiJS layer work, redone? | Dropped | gh issue view #581: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:80 |
| #579 | PR | 81 | PF1: Profile late-game months and add nightly timing chec? | owner to close: PR measures the JS engine? | Dropped | gh issue view #579: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:81 |
| #570 | issue | 82 | NB2: War warning meter: show when an AI is close to decla? | GD21 | Ported | GODOT_PLAN.md:137 (GD21 #754 CLOSED); gh issue view #754: CLOSED; map:82 |
| #569 | issue | 83 | AI2: AI budget and building through the evaluator | GD106 | Missing | GODOT_TICKET_MAP.md:8 (GD106 not opened); gh issue view #569: CLOSED; map:83 |
| #566 | issue | 84 | UNIT1: Show armies and fleets on the map with the new spr? | GD28 | Ported | GODOT_PLAN.md:144 (GD28 #761 CLOSED); gh issue view #761: CLOSED; map:84 |
| #548 | PR | 85 | CA1: compare game and COW wars by category | GD112 | Missing | GODOT_TICKET_MAP.md:8 (GD112 not opened); gh issue view #548: MERGED; map:85 |
| #535 | issue | 86 | PL6: organize engine and browser test suites under tests/ | owner to close: JS test folder layout; C#? | Dropped | gh issue view #535: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:86 |
| #533 | issue | 87 | [ticket] PL8: record Galaxy A56 gameplay performance base? | GD5 | Ported | GODOT_PLAN.md:162 (GD5 #738 CLOSED); gh issue view #738: CLOSED; map:87 |
| #524 | issue | 88 | QA4: publish weekly stress results as a release download | GD102 | Missing | GODOT_TICKET_MAP.md:8 (GD102 not opened); gh issue view #524: CLOSED; map:88 |
| #504 | issue | 89 | RL7: Closed test with at least 12 testers for 14 continuo? | GD111 | Missing | GODOT_TICKET_MAP.md:8 (GD111 not opened); gh issue view #504: CLOSED; map:89 |
| #503 | issue | 90 | MAP6: Map texture and GPU memory budget | GD3 | Ported | GODOT_PLAN.md:119 (GD3 #736 CLOSED); gh issue view #736: CLOSED; map:90 |
| #502 | issue | 91 | SV7: Native save backup ring (survives WebView storage ev? | GD25 | Ported | GODOT_PLAN.md:141 (GD25 #758 CLOSED); gh issue view #758: CLOSED; map:91 |
| #500 | issue | 92 | AND9: Play target API 36, edge-to-edge safe areas, predic? | GD27 | Ported | GODOT_PLAN.md:143 (GD27 #760 CLOSED); gh issue view #760: CLOSED; map:92 |
| #497 | issue | 93 | Track Phase 3 technology, trade and diplomacy | GD105 | Missing | GODOT_TICKET_MAP.md:8 (GD105 not opened); gh issue view #497: CLOSED; map:93 |
| #496 | issue | 94 | Verify landscape-only behavior and plan coverage | GD18 | Ported | GODOT_PLAN.md:134 (GD18 #751 CLOSED); gh issue view #751: CLOSED; map:94 |
| #495 | issue | 95 | Carry Phase 1 economic systems into the approved roadmap | GD103 | Missing | GODOT_TICKET_MAP.md:8 (GD103 not opened); gh issue view #495: CLOSED; map:95 |
| #494 | issue | 96 | Audit regional and national great-project coverage | GD103 | Missing | GODOT_TICKET_MAP.md:8 (GD103 not opened); gh issue view #494: CLOSED; map:96 |
| #493 | issue | 97 | Track Phase 4 warfare and mobilization | GD105 | Missing | GODOT_TICKET_MAP.md:8 (GD105 not opened); gh issue view #493: CLOSED; map:97 |
| #492 | issue | 98 | Track Phase 2 politics and institutions under Wave 3B | GD104 | Missing | GODOT_TICKET_MAP.md:8 (GD104 not opened); gh issue view #492: CLOSED; map:98 |
| #484 | PR | 99 | VM1: render the Atlas from a transferable simulation summ? | owner to close: JS map summary contract; ? | Dropped | gh issue view #484: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:99 |
| #480 | issue | 100 | [ticket] vm1-map-summary: map summary contract | owner to close: JS map summary contract; ? | Dropped | gh issue view #480: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:100 |
| #461 | PR | 101 | Bump android-actions/setup-android from 3 to 4 | owner to close: JS CI action bump; GD1 pi? | Dropped | gh issue view #461: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:101 |
| #460 | PR | 102 | Bump actions/setup-java from 4 to 6 | owner to close: JS CI action bump; GD1 pi? | Dropped | gh issue view #460: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:102 |
| #455 | PR | 103 | Use a persistent signing key for Android debug builds | owner to close: JS debug signing, redone ? | Dropped | gh issue view #455: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:103 |
| #449 | issue | 104 | Record owner CI expansion request #416 in the feature led? | GD102 | Missing | GODOT_TICKET_MAP.md:8 (GD102 not opened); gh issue view #449: CLOSED; map:104 |
| #448 | PR | 105 | Keep arm64 parity aligned with the Vite campaign build | owner to close: Vite build parity, no Vit? | Dropped | gh issue view #448: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:105 |
| #447 | issue | 106 | XT2 follow-up: use Vite campaign bundle after the build m? | owner to close: Vite build parity, no Vit? | Dropped | gh issue view #447: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:106 |
| #446 | PR | 107 | XT15: publish nightly and weekly CI trends on Pages | owner to close: JS CI workflow PR, redone? | Dropped | gh issue view #446: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:107 |
| #445 | PR | 108 | XT14: rehearse a signed Android upgrade weekly | owner to close: JS CI workflow PR, redone? | Dropped | gh issue view #445: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:108 |
| #444 | PR | 109 | XT13: add CodeQL, dependency review and redacted PR secre? | owner to close: JS CI workflow PR, redone? | Dropped | gh issue view #444: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:109 |
| #443 | PR | 110 | XT12: capture browser heap at 0, 30 and 60 minutes | owner to close: JS CI workflow PR, redone? | Dropped | gh issue view #443: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:110 |
| #442 | PR | 111 | XT11: report engine mutation results by file | owner to close: JS CI workflow PR, redone? | Dropped | gh issue view #442: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:111 |
| #441 | PR | 112 | XT10: verify truncated, edited and legacy save imports | owner to close: tests old-save import, wh? | Dropped | gh issue view #441: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:112 |
| #440 | PR | 113 | XT9: retry failing scheduled engine tests and record flak? | owner to close: JS CI workflow PR, redone? | Dropped | gh issue view #440: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:113 |
| #439 | PR | 114 | XT8: bisect reproduced nightly campaign crashes | owner to close: JS CI workflow PR, redone? | Dropped | gh issue view #439: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:114 |
| #431 | issue | 115 | XT15: GitHub Pages nightly and weekly trends | GD102 | Missing | GODOT_TICKET_MAP.md:8 (GD102 not opened); gh issue view #431: CLOSED; map:115 |
| #430 | issue | 116 | XT14: Weekly signed APK upgrade rehearsal | GD102 | Missing | GODOT_TICKET_MAP.md:8 (GD102 not opened); gh issue view #430: CLOSED; map:116 |
| #429 | issue | 117 | XT13: PR code scanning, secret detection and dependency r? | GD102 | Missing | GODOT_TICKET_MAP.md:8 (GD102 not opened); gh issue view #429: CLOSED; map:117 |
| #428 | issue | 118 | XT12: Browser soak heap snapshots and growth gate | GD102 | Missing | GODOT_TICKET_MAP.md:8 (GD102 not opened); gh issue view #428: CLOSED; map:118 |
| #427 | issue | 119 | XT11: Weekly engine mutation results by file | GD102 | Missing | GODOT_TICKET_MAP.md:8 (GD102 not opened); gh issue view #427: CLOSED; map:119 |
| #426 | issue | 120 | XT10: Nightly corrupt and older save coverage | owner to close: no old saves in Godot (B1? | Dropped | gh issue view #426: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:120 |
| #425 | issue | 121 | XT9: Retry failing tests and deduplicate flaky tickets | GD102 | Missing | GODOT_TICKET_MAP.md:8 (GD102 not opened); gh issue view #425: CLOSED; map:121 |
| #424 | issue | 122 | XT8: Bisect newly reproduced nightly crashes | GD102 | Missing | GODOT_TICKET_MAP.md:8 (GD102 not opened); gh issue view #424: CLOSED; map:122 |
| #413 | issue | 123 | M0 and M1 streamlined: work order for Codex (30 Nov) | owner to close: JS work order for M0/M1, ? | Dropped | gh issue view #413: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:123 |
| #393 | issue | 124 | PF3: Merge equivalent small population cohorts if PF2 mis? | GD17 | Ported | GODOT_PLAN.md:133 (GD17 #750 CLOSED); gh issue view #750: CLOSED; map:124 |
| #391 | issue | 125 | PF2: Reduce late-game economy and population processing c? | GD17 | Ported | GODOT_PLAN.md:133 (GD17 #750 CLOSED); gh issue view #750: CLOSED; map:125 |
| #379 | issue | 126 | NAVBUG1: fleet badge sits on a land province, not at sea | GD28 | Ported | GODOT_PLAN.md:144 (GD28 #761 CLOSED); gh issue view #761: CLOSED; map:126 |
| #378 | issue | 127 | DETAIL1: province and nation details: show what matters o? | GD19 | Ported | GODOT_PLAN.md:135 (GD19 #752 CLOSED); gh issue view #752: CLOSED; map:127 |
| #377 | issue | 128 | SPEED1: game speed 1-5 plus pause for the day clock | GD101 | Missing | GODOT_TICKET_MAP.md:8 (GD101 not opened); gh issue view #377: OPEN; map:128 |
| #376 | issue | 129 | BUILD2: a new build menu that is simple and efficient (de? | GD22 | Ported | GODOT_PLAN.md:138 (GD22 #755 CLOSED); gh issue view #755: CLOSED; map:129 |
| #374 | issue | 130 | MAPLOOK1: province shapes and borders look drawn, with te? | GD4 | Ported | GODOT_PLAN.md:161 (GD4 #737 CLOSED); gh issue view #737: CLOSED; map:130 |
| #368 | issue | 131 | KEY1: sign every Android test build with the same key, so? | GD27 | Ported | GODOT_PLAN.md:143 (GD27 #760 CLOSED); gh issue view #760: CLOSED; map:131 |
| #360 | issue | 132 | CAL2: check seed-7 oddities across the stress seeds (anal? | GD112 | Missing | GODOT_TICKET_MAP.md:8 (GD112 not opened); gh issue view #360: CLOSED; map:132 |
| #358 | issue | 133 | SEC1: check text fields when a save file is loaded | GD25 | Ported | GODOT_PLAN.md:141 (GD25 #758 CLOSED); gh issue view #758: CLOSED; map:133 |
| #353 | issue | 134 | SAVEMIG1: old saves keep working when the map grows from ? | owner to close: no old saves in Godot (B1? | Dropped | gh issue view #353: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:134 |
| #350 | issue | 135 | MAPPERF2: test antialias and resolution settings for the ? | GD5 | Ported | GODOT_PLAN.md:162 (GD5 #738 CLOSED); gh issue view #738: CLOSED; map:135 |
| #320 | issue | 136 | B66: owner checks the M0 mobile fixes on the Galaxy A56 (? | owner to close: M0 JS phone check; GD5 re? | Dropped | gh issue view #320: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:136 |
| #319 | issue | 137 | A20: test the Ottoman land invasion path from Jerusalem t? | GD105 | Missing | GODOT_TICKET_MAP.md:8 (GD105 not opened); gh issue view #319: CLOSED; map:137 |
| #290 | issue | 138 | QOL-M2a: confirmation pop-up for costly or irreversible o? | GD18 | Ported | GODOT_PLAN.md:134 (GD18 #751 CLOSED); gh issue view #751: CLOSED; map:138 |
| #289 | issue | 139 | QOL-M1d: staged orders and 1-tap Undo before End day | GD101 | Missing | GODOT_TICKET_MAP.md:8 (GD101 not opened); gh issue view #289: CLOSED; map:139 |
| #253 | issue | 140 | ENG1: evaluate latest Godot, Summer Engine, Unity and Rus? | owner to close: engine decision made (God? | Dropped | gh issue view #253: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:140 |
| #229 | issue | 141 | IOS1: iPhone build on GitHub macOS runners (1.1, owner de? | GD111 | Missing | GODOT_TICKET_MAP.md:8 (GD111 not opened); gh issue view #229: OPEN; map:141 |
| #227 | issue | 142 | LAND6: tablets and foldables use the rail and side panel;? | GD18 | Ported | GODOT_PLAN.md:134 (GD18 #751 CLOSED); gh issue view #751: CLOSED; map:142; paused still OPEN |
| #196 | issue | 143 | WOW10: seasons, weather and Your Long Century chronicle | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #196: CLOSED; map:143 |
| #195 | issue | 144 | WOW9: the Almanac (encyclopedia of provinces, people and ? | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #195: CLOSED; map:144 |
| #194 | issue | 145 | WOW8: touch, motion and haptics polish | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #194: CLOSED; map:145 |
| #193 | issue | 146 | WOW7: the first five minutes (scripted opening) | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #193: CLOSED; map:146 |
| #192 | issue | 147 | WOW6: portraits and people for the hero nations (cosmetic? | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #192: CLOSED; map:147 |
| #191 | issue | 148 | WOW5: history against you (ghost map, century ledger, new? | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #191: CLOSED; map:148 |
| #190 | issue | 149 | WOW4: score and sound set for 1.0 (12 tracks, 5 nation th? | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #190: CLOSED; map:149 |
| #189 | issue | 150 | WOW3: adaptive music engine (era x region x mood, stinger? | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #189: CLOSED; map:150 |
| #188 | issue | 151 | WOW2: signature moments framework (ten scenes) | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #188: CLOSED; map:151 |
| #187 | issue | 152 | WOW1: the map ages by era (engraving, lithograph, chromol? | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #187: CLOSED; map:152 |
| #176 | issue | 153 | HPW3: wire new provinces, rest of the world | GD108 | Missing | GODOT_TICKET_MAP.md:8 (GD108 not opened); gh issue view #176: CLOSED; map:153 |
| #175 | issue | 154 | HPW2: wire new provinces, South Asia and North America | GD108 | Missing | GODOT_TICKET_MAP.md:8 (GD108 not opened); gh issue view #175: CLOSED; map:154 |
| #174 | issue | 155 | HPW1: wire new provinces, Europe and the Ottoman Empire | GD108 | Missing | GODOT_TICKET_MAP.md:8 (GD108 not opened); gh issue view #174: CLOSED; map:155 |
| #170 | issue | 156 | PL4: province ids as data (required for the historical pr? | GD6 | Ported | GODOT_PLAN.md:122 (GD6 #739 CLOSED); gh issue view #739: CLOSED; map:156 |
| #163 | issue | 157 | CRASH1: crash reports from testers (with consent, offline? | GD110 | Missing | GODOT_TICKET_MAP.md:8 (GD110 not opened); gh issue view #163: OPEN; map:157 |
| #149 | issue | 158 | SEA1: sea areas (sea zones) for fleets, trade and blockad? | GD105 | Missing | GODOT_TICKET_MAP.md:8 (GD105 not opened); gh issue view #149: OPEN; map:158 |
| #148 | issue | 159 | HP2: scale test at 450 provinces (target about 400) | GD108 | Missing | GODOT_TICKET_MAP.md:8 (GD108 not opened); gh issue view #148: CLOSED; map:159 |
| #140 | issue | 160 | PROG1c: player profile, unlocks and online challenges | GD110 | Missing | GODOT_TICKET_MAP.md:8 (GD110 not opened); gh issue view #140: CLOSED; map:160 |
| #139 | issue | 161 | PROG1b: national milestones and the beat-history score | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #139: CLOSED; map:161 |
| #136 | issue | 162 | MAP5: easy, enjoyable theatre controls on the map | GD21 | Ported | GODOT_PLAN.md:137 (GD21 #754 CLOSED); gh issue view #754: CLOSED; map:162 |
| #134 | issue | 163 | REV2: ads and in-app purchases in the Android app | GD110 | Missing | GODOT_TICKET_MAP.md:8 (GD110 not opened); gh issue view #134: OPEN; map:163 |
| #129 | issue | 164 | AIS5: cloud save backup and sign-in (Firebase) | GD110 | Missing | GODOT_TICKET_MAP.md:8 (GD110 not opened); gh issue view #129: CLOSED; map:164 |
| #128 | issue | 165 | AIS4: voice minister and voice orders (after AIS3) | GD110 | Missing | GODOT_TICKET_MAP.md:8 (GD110 not opened); gh issue view #128: CLOSED; map:165 |
| #127 | issue | 166 | AIS3: design an "Ask the Historian" adviser (online) | GD110 | Missing | GODOT_TICKET_MAP.md:8 (GD110 not opened); gh issue view #127: CLOSED; map:166 |
| #124 | issue | 167 | BAL1: balance guardrails against death spirals | GD112 | Missing | GODOT_TICKET_MAP.md:8 (GD112 not opened); gh issue view #124: CLOSED; map:167 |
| #123 | issue | 168 | SOC2: strata, standard of living, interest groups, legiti? | GD104 | Missing | GODOT_TICKET_MAP.md:8 (GD104 not opened); gh issue view #123: CLOSED; map:168 |
| #122 | issue | 169 | CAUSE1: causal breakdown on every key number | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #122: CLOSED; map:169 |
| #121 | issue | 170 | PROG2: progress indicators everywhere something grows | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #121: CLOSED; map:170 |
| #120 | issue | 171 | PROG1a: eras that change the campaign (1836-1936) | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #120: CLOSED; map:171 |
| #119 | issue | 172 | NEWS1: the newspaper | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #119: CLOSED; map:172 |
| #118 | issue | 173 | LOAD1: loading screen with history, quotes and facts | GD24 | Ported | GODOT_PLAN.md:140 (GD24 #757 CLOSED); gh issue view #757: CLOSED; map:173 |
| #117 | issue | 174 | MAP4: fronts, occupation and canals on the map | GD28 | Ported | GODOT_PLAN.md:144 (GD28 #761 CLOSED); gh issue view #761: CLOSED; map:174 |
| #116 | issue | 175 | MAP3: buildings and infrastructure appear on the map | GD28 | Ported | GODOT_PLAN.md:144 (GD28 #761 CLOSED); gh issue view #761: CLOSED; map:175 |
| #115 | issue | 176 | MAP2: armies and fleets move on the map | GD28 | Ported | GODOT_PLAN.md:144 (GD28 #761 CLOSED); gh issue view #761: CLOSED; map:176 |
| #114 | issue | 177 | MAP1: PixiJS map renderer with layers and level of detail | GD3 | Ported | GODOT_PLAN.md:119 (GD3 #736 CLOSED); gh issue view #736: CLOSED; map:177 |
| #113 | issue | 178 | DAY9: remove the month counter, rebalance, 4 ms per day | GD101 | Missing | GODOT_TICKET_MAP.md:8 (GD101 not opened); gh issue view #113: OPEN; map:178 |
| #112 | issue | 179 | DAY8: date controller and month progress bar | GD101 | Missing | GODOT_TICKET_MAP.md:8 (GD101 not opened); gh issue view #112: OPEN; map:179 |
| #111 | issue | 180 | DAY7: research, diplomacy, events and AI on the daily clo? | GD101 | Missing | GODOT_TICKET_MAP.md:8 (GD101 not opened); gh issue view #111: OPEN; map:180 |
| #110 | issue | 181 | DAY6: pops, society and politics on the daily clock | GD101 | Missing | GODOT_TICKET_MAP.md:8 (GD101 not opened); gh issue view #110: OPEN; map:181 |
| #109 | issue | 182 | DAY5: economy on the daily clock | GD101 | Missing | GODOT_TICKET_MAP.md:8 (GD101 not opened); gh issue view #109: OPEN; map:182 |
| #108 | issue | 183 | DAY4: construction on the daily clock | GD101 | Missing | GODOT_TICKET_MAP.md:8 (GD101 not opened); gh issue view #108: OPEN; map:183 |
| #107 | issue | 184 | DAY3: movement and war on the daily clock | GD101 | Missing | GODOT_TICKET_MAP.md:8 (GD101 not opened); gh issue view #107: OPEN; map:184 |
| #106 | issue | 185 | DAY2: scheduler for daily, staggered and smoothed systems | GD101 | Missing | GODOT_TICKET_MAP.md:8 (GD101 not opened); gh issue view #106: OPEN; map:185 |
| #105 | issue | 186 | DAY1: day clock and End Day button replacing End Month | GD101 | Missing | GODOT_TICKET_MAP.md:8 (GD101 not opened); gh issue view #105: CLOSED; map:186 |
| #102 | issue | 187 | PF1: find what makes late-game months slow | GD17 | Ported | GODOT_PLAN.md:133 (GD17 #750 CLOSED); gh issue view #750: CLOSED; map:187 |
| #101 | issue | 188 | FX5: remove nation tags from core rules | GD112 | Missing | GODOT_TICKET_MAP.md:8 (GD112 not opened); gh issue view #101: CLOSED; map:188 |
| #97 | issue | 189 | QA2: conservation checks for goods, money and people | GD112 | Missing | GODOT_TICKET_MAP.md:8 (GD112 not opened); gh issue view #97: CLOSED; map:189 |
| #96 | issue | 190 | SEC1: security baseline for a commercial app | GD111 | Missing | GODOT_TICKET_MAP.md:8 (GD111 not opened); gh issue view #96: CLOSED; map:190 |
| #91 | issue | 191 | AND7: run the month in a background worker | GD17 | Ported | GODOT_PLAN.md:133 (GD17 #750 CLOSED); gh issue view #750: CLOSED; map:191 |
| #85 | issue | 192 | A11: first tap selects the province at 380 px | GD3 | Ported | GODOT_PLAN.md:119 (GD3 #736 CLOSED); gh issue view #736: CLOSED; map:192 |
| #84 | issue | 193 | A10: map provinces for Alexandria, Suez, Benghazi and Baku | GD108 | Missing | GODOT_TICKET_MAP.md:8 (GD108 not opened); gh issue view #84: CLOSED; map:193 |
| #83 | issue | 194 | A3/A9: Ottoman game parity audit at event level (needs ot? | GD107 | Missing | GODOT_TICKET_MAP.md:8 (GD107 not opened); gh issue view #83: CLOSED; map:194 |
| #76 | issue | 195 | A19: battle results swing too widely between seeds | GD105 | Missing | GODOT_TICKET_MAP.md:8 (GD105 not opened); gh issue view #76: CLOSED; map:195 |
| #75 | issue | 196 | B1: recruitment through execCommand; check that a started? | GD17 | Ported | GODOT_PLAN.md:133 (GD17 #750 CLOSED); gh issue view #750: CLOSED; map:196 |
| #70 | issue | 197 | B8: more buildings and great works | GD103 | Missing | GODOT_TICKET_MAP.md:8 (GD103 not opened); gh issue view #70: CLOSED; map:197 |
| #69 | issue | 198 | A1/B5/B6: comprehensive dashboard and page parity with De? | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #69: CLOSED; map:198 |
| #68 | issue | 199 | A27/A30: deterrence, coalitions, crises and score against? | GD105 | Missing | GODOT_TICKET_MAP.md:8 (GD105 not opened); gh issue view #68: CLOSED; map:199 |
| #67 | issue | 200 | A14: modernisation for navy, education and constitution | GD104 | Missing | GODOT_TICKET_MAP.md:8 (GD104 not opened); gh issue view #67: CLOSED; map:200 |
| #66 | issue | 201 | A24: renovate and restore great works | GD103 | Missing | GODOT_TICKET_MAP.md:8 (GD103 not opened); gh issue view #66: CLOSED; map:201 |
| #65 | issue | 202 | A23: taxes by category with sector effects | GD103 | Missing | GODOT_TICKET_MAP.md:8 (GD103 not opened); gh issue view #65: CLOSED; map:202 |
| #64 | issue | 203 | A5: oil wells as a buildable province building | GD103 | Missing | GODOT_TICKET_MAP.md:8 (GD103 not opened); gh issue view #64: CLOSED; map:203 |
| #61 | issue | 204 | B14 annual review: compare player choices with the minist? | GD107 | Missing | GODOT_TICKET_MAP.md:8 (GD107 not opened); gh issue view #61: CLOSED; map:204 |
| #56 | issue | 205 | H6: build the missing historical events from scratch (Dee? | GD107 | Missing | GODOT_TICKET_MAP.md:8 (GD107 not opened); gh issue view #56: CLOSED; map:205 |
| #54 | issue | 206 | B15: wool has no consumer (no early buyer before 1860) | GD103 | Missing | GODOT_TICKET_MAP.md:8 (GD103 not opened); gh issue view #54: CLOSED; map:206 |
| #49 | issue | 207 | B13: Germany forms 1868-69 on seeds 7 and 11 (history: 18? | GD112 | Missing | GODOT_TICKET_MAP.md:8 (GD112 not opened); gh issue view #49: CLOSED; map:207 |
| #47 | issue | 208 | A7: ship refit design first, then bulk refit order | GD105 | Missing | GODOT_TICKET_MAP.md:8 (GD105 not opened); gh issue view #47: OPEN; map:208 |
| #46 | issue | 209 | A29 Resource deposits in three levels | GD103 | Missing | GODOT_TICKET_MAP.md:8 (GD103 not opened); gh issue view #46: CLOSED; map:209 |
| #45 | issue | 210 | A28 Trade page with treaties, boycotts and tariffs | GD103 | Missing | GODOT_TICKET_MAP.md:8 (GD103 not opened); gh issue view #45: CLOSED; map:210 |
| #43 | issue | 211 | A25 Great work and city background pictures | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #43: OPEN; map:211 |
| #42 | issue | 212 | A21 Shipyards and unique ships (design first) | GD105 | Missing | GODOT_TICKET_MAP.md:8 (GD105 not opened); gh issue view #42: OPEN; map:212 |
| #41 | issue | 213 | A18 Liquid-glass old-book look (design first) | GD109 | Missing | GODOT_TICKET_MAP.md:8 (GD109 not opened); gh issue view #41: OPEN; map:213 |
| #40 | issue | 214 | A17 Sykes-Picot alternate scenario through WWII (design) | GD107 | Missing | GODOT_TICKET_MAP.md:8 (GD107 not opened); gh issue view #40: OPEN; map:214 |
| #39 | issue | 215 | A13 Improve naval training and quality | GD105 | Missing | GODOT_TICKET_MAP.md:8 (GD105 not opened); gh issue view #39: OPEN; map:215 |
| #8 | issue | 216 | SV2: save epoch 2 (drop old-save code, refuse older saves) | owner to close: no old saves in Godot (B1? | Dropped | gh issue view #8: CLOSED; owner decision 5 Dec 2026 (B122/B123); map:216 |
| #6 | issue | 217 | CA1: like-for-like calibration (wars by kind, states dest? | GD112 | Missing | GODOT_TICKET_MAP.md:8 (GD112 not opened); gh issue view #6: CLOSED; map:217 |
| #5 | issue | 218 | FD2 (F0): freight by route length, not per crossing | GD103 | Missing | GODOT_TICKET_MAP.md:8 (GD103 not opened); gh issue view #5: CLOSED; map:218 |
| #1010 | issue | not in map | CLOCK1b: Finish clock clean-up, remove End day and month leftovers | none mapped | Unknown | gh issue view #1010: OPEN, labels paused:js, paused:port-first, post-1.0; not in map table |

## Not checked

- Feature-by-feature Godot implementation depth for the 57 Ported rows was not re-audited here (map successor issue state only);
  that is the scope of the parity audits in `docs/audit/` and GD29.
- The 98 GD101-GD112 features are post-parity work and were not opened as issues; their code status is not checked.
- `docs/audit/PAUSED_JS_MAP_AUDIT.md` reads GitHub state on 21 Dec 2026; later issue state changes are not reflected.
