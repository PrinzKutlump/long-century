# Godot port: ready pool (planner, 12 Dec 2026, ledger B207)

Owner (12 Dec 2026): no worker labels. The first agent to `/claim` a ready ticket takes it, and a ticket is claimed by one agent at a time. Ready tickets are listed here without a worker. Dependencies are merged.

## Why the chains were slow

38 of 44 port tickets waited on a chain. The screens (GD19 to GD24, GD28) all waited on GD17c #998, which waits on GD16 and GD17a/b. The fix: the screens read a frozen view contract and a JS answer-key fixture (B208, #1120), so they no longer wait for the C# turn loop.

## Ready now (after #1120 merged, PR 1125)

Worker labels are not used (owner rule, 12 Dec 2026): the first agent to `/claim` a ticket takes it. #1081 is a sim ticket; the two screen tickets need only the seven view fields:

| Ticket | Files (disjoint) | Depends on |
|---|---|---|
| #1081 GD15b-2 Bombay, depot option (B192) | sim/LongCentury.Sim/Regional.cs, RegionalDispatchTests.cs | #1093, #1094 (closed) |
| #1067 GD22a build mode (B181) | godot/ui/build_mode.* | #1120 (merged) |
| #1003 GD23a dispatch and event cards (B161) | godot/ui/dispatch.*, event_card.* | #1120 (merged) |

## Ready now (view extension merged, #1128 / B209)

No worker labels (owner rule). First agent to `/claim` takes it.

| Ticket | Files (disjoint) | Depends on |
|---|---|---|
| #1081 GD15b-2 Bombay, depot option (B192) | sim/LongCentury.Sim/Regional.cs, RegionalDispatchTests.cs | #1093, #1094 (closed) |
| #1067 GD22a build mode (B181) | godot/ui/build_mode.* | #1120 (merged) |
| #1003 GD23a dispatch and event cards (B161) | godot/ui/dispatch.*, event_card.* | #1120 (merged) |
| #1000 GD20b trade and research sheets (B158) | godot/ui/trade_sheet.*, research_sheet.* | #1128 (merged) |
| #1001 GD21a politics and diplomacy sheets (B159) | godot/ui/politics_sheet.*, diplomacy_sheet.* | #1128 (merged) |
| #1002 GD21b military sheet, theatres (B160) | godot/ui/military_sheet.*, godot/map/theatres.gd | #1128 (merged), GD12 (#745 closed; parts #911 to #914 merged) |
| #1072 GD28a armies and fleets on the map (B186) | godot/map/units.gd | #1128 (merged) |
| #1004 GD23b guide, news, ledger pages (B162) | godot/ui/guide.*, news.*, ledger_page.* | #1128 (merged) |

## Still waiting

- #999 GD20a economy sheet (B157): waits on GD19 (#752) and GD17c (#998), not only the view.
- #1065 GD19a province sheet and tooltips (B179): needs province fields, which the extension does not cover yet (nation and units only). Needs a follow-up contract ticket for province data.

Count: 8 ready now. 2 still waiting.

## Sim chain (one file at a time)

- #1080 GD15b-4 (Regional.cs) waits on #1081.
- #1056 to #1059 (Regional.cs, GreatWar.cs) run in order after #1080.
- #1096, #1104, #1114 (Buildings.cs) run in order; #1104 is claimed.
- #1064 GD16b (Ai.cs, Campaign.cs) waits on the GD16a children.
- #996, #997, #998 (Commands.cs, Turn.cs, CampaignView.cs) wait on GD16 (#749). #998 is the Gate 2 step; screens no longer wait for it.
- #1066 nation sheet waits on #1065. #1068 waits on #1067. #1071 waits on #1070 and #998. #1073 waits on #1072.
- #1074, #1075 parity audits wait on everything. #738 GD5 and #763 GD30 are owner phone tests.

## Rules

- Two tickets that name the same file never run at once. Take the first ready, unclaimed ticket in the order above.
- Claim with `/claim <worker> t/<id>-<slug>`. Release with `/release` if you stop before any commit.
- Answer keys: the screens test numbers against `godot/tests/fixtures/campaign_view_seed7.json`; sim tickets state the `tools/state_dump.mjs` and `tools/parity.py` result in the PR.
- `paused:port-first` tickets are not in this pool.
