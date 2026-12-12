# Godot port: ready pool (planner, 12 Dec 2026, 07:20 UTC, ticket #1183, ledger B227)

Owner (12 Dec 2026): no worker labels. The first agent to `/claim` a ready ticket takes it, and a ticket is claimed by one agent at a time. Two tickets that name the same file never run at once.

A ticket is in the pool when it has the `ready` label, no `blocked` or `claimed` label, every `Depends on` issue is closed, and its Files do not overlap an active claim or another pool ticket.

## Counts

- Before this pass (12 Dec, 07:20 UTC): 0 ready port tickets. The audit warned the pool was empty.
- After this pass: 5 tickets in the pool, all file-disjoint. The audit warns: it wants at least 9 for 9 workers. #1171, #1172 and #1176 were moved back to backlog on re-check (see below).

## Ready now (the pool)

| Ticket | What it does | Real dependencies (all closed) | Files |
|---|---|---|---|
| #996 GD17a | Player and AI orders (ExecCommand) in C# | #1064, #1114 | sim/LongCentury.Sim/Commands.cs |
| #997 GD17b | monthTick order in Turn.cs | #1064, #1114 | sim/LongCentury.Sim/Turn.cs, Steps.cs |
| #1057 GD15d | July Crisis outbreak | #1056 | sim/LongCentury.Sim/Regional.cs (GreatWar.cs only if the scope names it) |
| #1002 GD21b | Military sheet and war theatres | #751, #1120, #1128, GD12 parts | godot/ui/military_sheet.gd, godot/map/theatres.gd |
| #1073 GD28b | Buildings on the Godot map | #1072 | godot/map/buildings.gd |

Labels changed in this pass: `blocked` removed and `ready` added on #996, #997, #1057, #1002, #1073. #1002 was labelled blocked although its dependencies were all merged.

Moved back to backlog (`blocked`, not ready): #1171 (GD28b live), #1172 (GD23c live), #1176 (GD23d live). The screens take a campaign view through `set_campaign_view`, but main has no live producer for it. `sim/LongCentury.Sim/CampaignView.cs` is part of #998 (GD17c), which is not merged. Real blocker: #998. A worker must not claim them before then.

## Critical path to the turn loop (GD17, #750)

1. #996 and #997 run at the same time. They touch different files.
2. #998 (GD17c, advance campaign, campaign view, 130 ms CI check) starts when both are merged.
3. #750 (parent) closes after #998 and the gate-2 parity check.

Two steps deep, and both first steps are ready now. #1071 (GD24c, the settings cheat) waits on #998.

## Critical path to the full port

- GD15 chain, serial: #1057, then #1058, then #1059.
- GD19 chain: #1065 (in review, PR 1165) then #1066, then #999 (economy sheet, also waits on #998).
- GD22 chain: #1067 (claim stale) then #1068 and #1173.
- GD29 audits last: #1074, then #1075. They need every GD16 to GD28 part merged.
- Owner only: #738 (GD5 phone test) and #763 (GD30 switch).

## Waiting on a real dependency

| Ticket | Real blocker | What unblocks it |
|---|---|---|
| #998 GD17c | #996, #997 | both merge |
| #1058 GD15e | #1057 | #1057 merges |
| #1059 GD15f | #1058 | #1058 merges |
| #1066 GD19b nation sheet | #1065 | PR 1165 merges |
| #999 GD20a economy sheet | #752 (parent, open), #998 | GD19 and GD17c merge |
| #1068 GD22b works board | #1067 (claimed, stale) | #1067 merges |
| #1173 GD22b live | #1067 | #1067 merges |
| #1171 GD28b live | #998 (live campaign view on main) | #998 merges |
| #1172 GD23c live | #998 (live campaign view on main) | #998 merges |
| #1176 GD23d live | #998 (live campaign view on main) | #998 merges |
| #1174 GD20c live | #1000 (claimed, PR 1157 draft) | #1000 merges |
| #1175 GD21b live | #1001 (claimed, PR 1156 draft) | #1001 merges |
| #1071 GD24c cheat | #998 | #998 merges |
| #1074 GD29a, #1075 GD29b | GD16 to GD28 parts | parts merge, then #1074 |

## Claims and open PRs (do not touch)

- #1065 claimed; PR 1165 (GD19a) and PR 1169 (CI for it) are open and not draft.
- #1000 / PR 1157, #1001 / PR 1156, #1067 / PR 1158: drafts from the view-fixture thread. Their claims show no sign of life for 2 hours. Release them with `coord.py stale --release` only after that thread confirms it is not still working. This pass did not release them.
- PR 1157 and #1065 both edit godot/ui/strings.csv. Merge PR 1165 first; PR 1157 then rebases.

## Parents and duplicates (planner to close or keep)

- #1063 (GD16a): all children closed (#1093, #1094, #1096, #1104, #1114). Close once the audit confirms build.js is fully covered.
- #1170 (CI for the GD19a province sheet test): duplicates PR 1169. Close #1170 when PR 1169 merges.
- Parents still open: #749, #750, #752, #753, #754, #755, #756, #761, #762. Each closes when its children are merged.

## Not work tickets

- Owner phone tests: #738 (GD5) and #763 (GD30). Owner only.
- Naval (#1013) is post-1.0. Tilt is post-1.0. Both stay paused.

## Rules

- Claim with `/claim <worker> t/<id>-<slug>`. Release with `/release` if you stop before any commit.
- Answer keys: the screens test numbers against `godot/tests/fixtures/campaign_view_seed7.json`. Sim tickets state the `tools/state_dump.mjs` and `tools/parity.py` result in the PR.
- `paused:port-first` tickets are not in this pool.
