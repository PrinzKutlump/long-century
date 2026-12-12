# Godot port: ready pool (planner, 12 Dec 2026, 10:22 UTC, ledger B227)

Owner (12 Dec 2026): no worker labels. The first agent to `/claim` a ready ticket takes it, and a ticket is claimed by one agent at a time. Two tickets that name the same file never run at once.

A ticket is in the pool when it has the `ready` label, no `blocked` or `claimed` label, every `Depends on` issue is closed, and its Files do not overlap an active claim or another pool ticket.

## Counts

- Before this pass (12 Dec, 10:22 UTC): 2 ready tickets (#1066, #1068). The audit warns it wants at least 9 for 9 workers.
- Merged since the last pass: #1156 (GD21a), #1157 (GD20b), #1160 (publish automation), #1187 (#1057 July Crisis), #1158 (#1067 build mode).

## Ready now (the pool)

| Ticket | What it does | Real dependencies (all closed) | Files |
|---|---|---|---|
| #1066 GD19b | Nation sheet in Godot (fixture numbers) | #1065 (closed) | godot/ui/nation_sheet.*, godot/tests/nation_sheet_test.gd |
| #1068 GD22b | Works board in Godot | #1067 (closed) | godot/ui/works_board.*, godot/tests/works_board_test.gd |

## In flight (drafts with open PRs, not in the pool)

| Ticket | PR | Note |
|---|---|---|
| #996 GD17a | 1185 | Draft; says keep open until remaining order kinds are done. Overlaps #997 on Steps.cs. |
| #997 GD17b | 1186 | Draft; overlaps #1185 on Steps.cs; #1057 is merged, so the Regional.cs overlap is gone. |
| #1002 GD21b military | 1189 | Draft; says live ExecCommand route still missing. |
| #1073 GD28b buildings | 1188 | Draft; checks running. |

## Blocked, with the blocker named

| Ticket | Blocker | What unblocks it |
|---|---|---|
| #1174 GD20c live trade wiring | #998 (live CampaignView, not on main) | #998 merges |
| #1175 GD21b live politics wiring | #998 | #998 merges |
| #1171 GD28b live | #998 | #998 merges |
| #1172 GD23c live | #998 | #998 merges |
| #1176 GD23d live | #998 | #998 merges |
| #1071 GD24c cheat | #998 | #998 merges |
| #998 GD17c | #996 and #997 | both merge |
| #1058 GD15e | Regional.cs overlap with PR 1186 (#997); the dependency #1057 is merged | PR 1186 merges |
| #1059 GD15f | #1058 | #1058 merges |
| #999 GD20a economy sheet | #998 | #998 merges |
| #1173 GD22b live build commands | live producer (see #1173) | confirm, then promote |
| #1074 GD29a, #1075 GD29b | GD16 to GD28 parts | parts merge |

## Critical path

1. #996 and #997 (PRs 1185, 1186): finish, then merge. #998 starts after both.
2. #998 (GD17c, live CampaignView): unblocks the live trio (#1171, #1172, #1176), #1174, #1175, #999, #1071.
3. GD15 chain: #1058 then #1059, after PR 1186 merges.
4. Owner only: #738 (GD5 phone test) and #763 (GD30 switch).
