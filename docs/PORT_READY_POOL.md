# Godot port: ready pool (planner, 12 Dec 2026, ledger B204)

Owner (12 Dec 2026): Codex can run 6 to 7 tickets at once, plus 2 OpenCode workers. Each ticket names one worker by its `for:` label. A worker takes only tickets labelled for it and whose dependencies are merged.

## Why the chains were slow

38 of 44 port tickets waited on a chain. The screens (GD19 to GD24, GD28) all waited on GD17c #998, which waits on GD16 and GD17a/b. The fix: the screens read a frozen view contract and a JS answer-key fixture (B205, #1120), so they no longer wait for the C# turn loop.

## Ready now (no open dependency)

| Ticket | Worker | Files (disjoint) | Depends on |
|---|---|---|---|
| #1120 GD17v view contract + fixture (B205) | codex | docs/GODOT_VIEW_CONTRACT.md, tools/export_view_fixture.mjs, godot/tests/fixtures/ | none |
| #1081 GD15b-2 Bombay, depot option (B192) | codex | sim/LongCentury.Sim/Regional.cs, RegionalDispatchTests.cs | #1093, #1094 merged |

## Ready after #1120 merges (disjoint files)

| Ticket | Worker | Files | Depends on |
|---|---|---|---|
| #1065 GD19a province sheet, tooltips (B179) | codex | godot/ui/province_sheet.*, tooltip.* | #1120 |
| #1067 GD22a build mode (B181) | codex | godot/ui/build_mode.* | #1120 |
| #999 GD20a economy sheet (B157) | codex | godot/ui/economy_sheet.* | #1120 |
| #1000 GD20b trade and research sheets (B158) | codex | godot/ui/trade_sheet.*, research_sheet.* | #1120 |
| #1001 GD21a politics and diplomacy sheets (B159) | codex | godot/ui/politics_sheet.*, diplomacy_sheet.* | #1120 |
| #1002 GD21b military sheet, theatres (B160) | opencode | godot/ui/military_sheet.*, godot/map/theatres.gd | #1120, GD12 (#745 closed) |
| #1003 GD23a dispatch and event cards (B161) | opencode | godot/ui/dispatch.*, event_card.* | #1120 |
| #1004 GD23b guide, news, ledger pages (B162) | opencode | godot/ui/guide.*, news.*, ledger_page.* | #1120 |
| #1072 GD28a armies and fleets on the map (B186) | opencode | godot/map/units.gd | #1120, GD3 (merged) |

Count now: 2 ready (one of them is the contract). After #1120 merges: 11 ready. Codex gets 7 (#1120, #1081, #1065, #1067, #999, #1000, #1001); OpenCode gets 4 (#1002, #1003, #1004, #1072).

## Sim chain (one file at a time)

- #1080 GD15b-4 (Regional.cs) waits on #1081.
- #1056 to #1059 (Regional.cs, GreatWar.cs) run in order after #1080.
- #1096, #1104, #1114 (Buildings.cs) run in order; #1104 is claimed.
- #1064 GD16b (Ai.cs, Campaign.cs) waits on the GD16a children.
- #996, #997, #998 (Commands.cs, Turn.cs, CampaignView.cs) wait on GD16 (#749). #998 is the Gate 2 step; screens no longer wait for it.
- #1066 nation sheet waits on #1065. #1068 waits on #1067. #1071 waits on #1070 and #998. #1073 waits on #1072.
- #1074, #1075 parity audits wait on everything. #738 GD5 and #763 GD30 are owner phone tests.

## Rules

- Two tickets that name the same file never run at once. Take the first ready ticket for your label, in the order above.
- Claim with `/claim <worker> t/<id>-<slug>`. Release with `/release` if you stop before any commit.
- Answer keys: the screens test numbers against `godot/tests/fixtures/campaign_view_seed7.json`; sim tickets state the `tools/state_dump.mjs` and `tools/parity.py` result in the PR.
- `paused:port-first` tickets are not in this pool.
