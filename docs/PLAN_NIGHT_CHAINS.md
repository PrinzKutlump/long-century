# Night chains: the paused tickets, sorted and grouped for Godot main

Status: **plan only (13 Dec 2026).** Nothing is unfrozen, relabelled or closed by this file. The port is not complete, so every `paused:port-first` label stays.
Ledger B282, ticket #1353. Owner ask: "If port is complete, let's start organising frozen tickets to open and done for main Godot in chains of 10 to be given to OpenCode to keep going during night" (13 Dec 2026, 19:02 UTC).

## 1. What is still open before any chain can run

| Gate | Open items today | Why it matters |
|---|---|---|
| Port complete | #1274 speed, #1322 (NG4) New game from C# month 0, #762 (GD29) parity audit, #738 (GD5) and #763 (GD30) phone tests | Owner rule: port is done when the last port ticket merges and the 1200-month seed-7 run matches the JS pin. |
| Phase 0 (owner) | Design pillars, "1.0 scope" and "not in 1.0" lists, risk list, AI budget | Post-port plan v2. New development (chains 4 to 10) waits for this. |
| Hardening first (owner, 13 Dec 09:08 UTC) | Audit, verification and fixes before any new feature | Chains 1 to 3 come first. |
| Owner approval per change | Anything that changes how the game plays or the seed-7 hash | Chains 4 to 9 each need a yes before a worker starts. |
| Workflow permission | The bot token cannot write `.github/workflows` files (#1232) | Chain 2 (and some of chain 3) edits CI files. The owner must grant Workflows permission, or do those steps by hand. |
| Godot ticket bodies | The paused tickets carry JS acceptance checks (`src/`, PixiJS, Vite). GD101 to GD112 have no open issues yet. | The planner must write a Godot ticket for each slot first. OpenCode cannot run a JS acceptance check against Godot. |

## 2. Sorting the 195 paused tickets

Counts come from `docs/GODOT_TICKET_MAP.md` (5 Dec) plus the 43 tickets opened since then. Each number below is one ticket.

| Group | Count | What it is | Proposed action |
|---|---|---|---|
| A. Covered by a closed port ticket (GD3 to GD28, GD6) | 53 | The Godot ticket that carried the work is merged. Ids in section 5. | Close each one after #762 (parity audit) confirms it. Two exceptions below. |
| A exceptions | 4 | #614 (diplomacy sheet) and #136 (theatre controls) wait on the disabled diplomacy buttons (audit 2.1, DP2 #1295). #570 (war warning meter) is in the same sheet. #648 (map tilt) is post-1.0 by owner decision (11 Dec). | Keep #614, #136, #570 open until DP2 merges. Close #648 as "not in 1.0". |
| B. Port tickets still open | 4 | #350, #533, #623, #676 (A56 performance and phone checks). | Keep. They run on the phone at the end (owner rule). |
| O. Owner to close (JS only) | 1 | #320 (B66, M0 phone check on the JS build). | Owner closes. |
| C. Needed after the port, mapped to GD101 to GD112 | 94 | Real work still missing in Godot. Chains 1 to 10 take 93 of the 95 usable slots. | Grouped into chains in section 3. |
| D. Opened since 5 Dec, no successor yet | 43 | Mixed: some are real work, some are process, art or obsolete. | Sorted in section 4. |

## 3. The chains

Each chain is ordered so the earlier ticket unblocks the next. Each chain is meant for one OpenCode window, run overnight. File lanes are kept apart where possible. **No chain may start until its gate in the last column is met.**

| Chain | Lane and phase | Tickets (in order) | Gate before it starts |
|---|---|---|---|
| 1 | Verify and fix (Phase 2 and 3) | #1025 worker safety, #97 QA2 conservation, #360 CAL2 seed oddities, #49 B13 Germany timing, #76 A19 battle variance, #124 BAL1 death-spiral guardrails, #101 FX5 remove nation tags, #650 REV22 review of AI Studio changes, #710 SAVE1 replayable saves (9 items; one slot free) | Port complete. Number-changing items need owner yes. |
| 2 | CI speed and checks (Phase 5 and 7, GD102 part 1) | #702 CAN1 nightly canary, #701 CISKIP1 skip unchanged sims, #524 QA4 weekly stress download, #428 XT12 heap soak, #427 XT11 mutation results, #425 XT9 flaky retry, #424 XT8 crash bisect, #429 XT13 code scanning, #430 XT14 signed upgrade rehearsal, #431 XT15 trends page | Port complete **and** Workflows permission for the bot. Owner, 13 Dec 2026: waits until the owner confirms the bot token has Workflows permission (#1232). Nothing is unblocked until then. |
| 3 | Tooling and accessibility (Phase 6 to 8) | #507 CI1 map workflows to four tiers, #506 GIT1 repo weight, #657 WORKFLOW1 board and plans, #705 MRG1 docs-only merge rule, #620 FE25 colour-blind modes, #621 FE26 text scale and contrast (6 items) | Port complete. Accessibility items need owner check on the phone. |
| 4 | Daily clock (GD101, new development) | #105 DAY1, #106 DAY2, #107 DAY3, #108 DAY4, #109 DAY5, #110 DAY6, #111 DAY7, #112 DAY8, #113 DAY9 (rebalance), #1010 CLOCK1b clean-up | Owner yes to the clock change, plus Phase 0. DAY9 changes pacing and the hash. |
| 5 | Clock controls and economy depth (GD101, GD103) | #377 SPEED1, #289 QOL-M1d staged orders, #634 PM1 production methods, #633 WM1 world-market floor, #64 A5 oil wells, #65 A23 taxes by category, #46 A29 deposits, #45 A28 trade page, #54 B15 wool consumer, #5 FD2 freight by route length | Owner yes per ticket (each changes results). |
| 6 | Economy and society depth (GD103, GD104, GD105) | #70 B8 buildings and great works, #66 A24 great works renovation, #494 great projects audit, #495 Phase 1 economy, #123 SOC2 strata and laws, #67 A14 modernisation, #492 Phase 2 tracking, #68 A27/A30 deterrence and coalitions, #319 A20 Ottoman land invasion, #61 B14 annual review | Owner yes per ticket. |
| 7 | Events, AI and war (GD105 to GD107) | #635 TRG1 JSON trigger rules, #56 H6 missing historical events, #83 A3/A9 Ottoman event parity (**rewrite first**: the JS answer key), #40 A17 alternate scenario (design first), #569 AI2 AI budget through the game-theory evaluator, #704 EVT2 (**check what it means first**), #497 and #493 phase tracking (**probably close**) | Owner yes for #569 (game theory on every major decision). |
| 8 | Map and provinces (GD108, owner gate) | #862 map 415 provinces, #854 GIS2b-c real-geography shapes, #816 STATE1 state layer (design first), #815 MAPED1 map editor, #174, #175, #176 wire new provinces by region, #148 HP2 scale test, #84 A10 Alexandria/Suez/Benghazi/Baku, #917 colonization remainder | Owner approves the 415 real-geography shapes (owner rule: only after the port). |
| 9 | Presentation (GD109, parts) | #119 NEWS1 newspaper, #120 PROG1a eras, #121 PROG2 progress indicators, #122 CAUSE1 causal breakdown, #139 PROG1b milestones, #187 WOW1 map ages by era, #188 WOW2 signature moments, #189 WOW3 adaptive music, #190 WOW4 score and sound, #191 WOW5 history against you | Owner Phase 0 scope: each item must be marked "in 1.0". Most of GD109 is probably not. |
| 10 | Platform, online and release (Phase 9, last) | #504 RL7 closed test, #96 SEC1 security baseline, #164 STORE1 store listing, #165 TEST1 test kit, #95 REL1 release plan, #135 REV3 consent and privacy, #133 REV1 revenue design, #134 REV2 ads and purchases, #129 AIS5 cloud save (online, optional), #163 CRASH1 crash reports with consent | Gate G (owner says "launch" is a later gate). Ads and online features must not break offline play. |

**Parked (not in any chain, 44 tickets).** Keep paused. Each one needs an owner decision before it is reopened.
- Naval and iOS (post-1.0 by owner decision, 11 Dec): #39 A13, #42 A21, #47 A7, #149 SEA1, #1013 NAVAL1, #229 IOS1.
- Art and audio (AI or owner-made assets, not code blockers): #93 MED1, #94 MUS1, #130 AIS6, #131 AIS7, #132 AIS8, #299 AQ2, #301 AQ4, #402 IMGB1, #562 to #565 BLN2 to BLN5, #675 BLN7.
- Figma and design (the Godot UI already exists): #499 FIG1, #792, #1008 FIG4, #1009 FIG5, #41 A18.
- Presentation after 1.0 (wait for the owner's scope list): #43, #192 to #196, #622, #636.
- Geodata (data lane, later): #11 WD5a HYDE, #26 Natural Earth crosswalk, #252 GEO2.
- Process and meta: #166 weekly plan review (a Claude habit, not a ticket), #346 MS1 milestone rule, #573 AUTO3 owner digest (automations are off), #901 B147 DeepSeek prompt (DeepSeek is retired), #1060 keep the freeze until the port completes.
- Online and extra: #127 AIS3, #128 AIS4, #140 PROG1c, #69 A1/B5/B6 (Devlet-i Aliyye dashboard parity, a JS-only nation check).

## 4. Proposed actions (for the owner to approve, nothing done yet)

1. **Close 53 tickets (group A)** after #762 confirms each. Close #648 now as "not in 1.0". Keep #614, #136 and #570 until DP2 merges.
2. **Close now:** #901 (DeepSeek is retired), #573 (automations are off), #69 (JS-only parity check), #320 (owner already listed it as JS-only).
3. **Owner decisions needed, once each:**
   - Give the bot Workflows permission (or say the CI chain is done by hand).
   - Approve the Phase 0 scope: which GD109 items are "in 1.0".
   - Approve the daily clock change (chain 4), including DAY9 rebalance.
   - Approve each economy or society change in chains 5 and 6 (each changes results).
   - Approve the 415 real-geography shapes (chain 8).
4. **Planner work before any chain starts:** write a Godot ticket and ledger row for each slot. Open GD101 to GD112 as issues, one per group, split as the planner sees fit.

## 5. Group A ids (covered by a closed port ticket, close after #762)

75 85 91 102 114 115 116 117 118 170 227 290 358 368 374 376 378 379 391 393 496 500 502 503 566 592 599 600 601 602 603 604 605 607 608 609 612 613 615 616 617 618 619 630 632 644 679 680 709
Held (see section 2): 136 570 614 648 (648 to close as "not in 1.0").

## 6. When the port completes

- Chains 1 to 3 are the first to run, in that order, once their gates are met.
- Chains 4 to 9 wait for Phase 0 and the owner's yes on each item that changes play.
- Chain 10 is last.
- Each chain is a set of tickets with `paused:port-first` removed one at a time, only after the owner's yes. Nothing is unfrozen in bulk.

## 7. Risks and limits

- **Not checked:** whether the group A tickets are truly done in Godot. The closed port tickets say they are; the parity audit (#762) is what proves it.
- **Not checked:** the exact file list for each chain slot. These come from each Godot ticket, which does not exist yet.
- **Overnight only works if the gates are met.** A worker with no Godot ticket body would have to guess the acceptance checks. That is the main reason for step 4 in section 4.
