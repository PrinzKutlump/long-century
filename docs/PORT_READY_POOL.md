# Godot port: ready pool (planner, 12 Dec 2026, ledger B213)

Owner (12 Dec 2026): no worker labels. The first agent to `/claim` a ready ticket takes it, and a ticket is claimed by one agent at a time. Two tickets that name the same file never run at once.

A ticket is in the pool when it has the `ready` label, no `blocked` or `claimed` label, every `Depends on` issue is closed, and its Files do not overlap an active claim or another pool ticket. `tools/coord.py audit` now reads bold `**Files:**` and `**Dependencies:**` lines too (B213).

## Counts

- Before this pass (12 Dec, 04:00 UTC): 0 ready port tickets. The audit warned that the pool was empty.
- After this pass: 7 tickets in the pool. 2 more are labelled `ready` and wait only for a file claim to clear. 2 that looked ready (#999, #1065) were checked against their real dependencies and are blocked again. The audit's ready-pool warning is gone.

## Ready now (the pool)

| Ticket | What it does | What it needs | Ready now |
|---|---|---|---|
| #1000 GD20b | Trade and research sheets | #751, #1120, #1128 (merged) | yes |
| #1001 GD21a | Politics and diplomacy sheets | #751, #1120, #1128 (merged) | yes |
| #1002 GD21b | Military sheet and war theatres | #751, #1120, #1128 (merged), GD12 parts (merged) | yes |
| #1003 GD23a | Dispatch and event card screens | #751, #1120 (merged) | yes |
| #1004 GD23b | Guide, news and ledger pages | #751, #1120 (merged) | yes |
| #1067 GD22a | Build mode | #751, #1120 (merged) | yes |
| #1072 GD28a | Armies and fleets on the map | #1120, #1128 (merged), GD3 (merged) | yes |

The seven files do not overlap, so these can all run at once.

## Ready label, waiting for a file to free up

| Ticket | What it does | Real blocker | What unblocks it |
|---|---|---|---|
| #1096 GD16a-4 | Factory can and start glue, Buildings.cs | #1114 holds Buildings.cs (PR 1132 open) | PR 1132 merges |
| #1081 GD15b-2 | Bombay and the depot option, Regional.cs | #1080 holds Regional.cs (PR 1137 open) | PR 1137 merges |

## Waiting on a real dependency

| Ticket | What it does | Real blocker | What unblocks it |
|---|---|---|---|
| #1066 GD19b | Nation sheet | #1065 | #1065 merges |
| #1068 GD22b | Works board | #1067 | #1067 merges |
| #1073 GD28b | Buildings on the map | #1072 | #1072 merges |
| #1056 GD15c | Regional dispatches, batch 3 | #1080 (same file, Regional.cs) | PR 1137 merges |
| #1057, #1058, #1059 GD15d to f | July Crisis, Great War exits and monthly | Each waits on the one before (Regional.cs, GreatWar.cs) | #1056 merges, then in order |
| #1064 GD16b | AI budget and campaign to C# | #1096 (src/ai.js factory orders) | #1096 merges |
| #996 GD17a | Player and AI orders | #1064 and #1114 | both merge |
| #997 GD17b | Month tick in Turn.cs | #1064 and #1114 (gwMonth in src/turn.js) | both merge |
| #998 GD17c | Advance campaign, campaign view, 130 ms check | #996 and #997 | both merge |
| #1071 GD24c | Settings cheat, 100 million per press | #998 | #998 merges |
| #1074 GD29a | Parity audit, A and early B rows | Audits the ported modules, so needs them | GD16 to GD28 parts merge |
| #1075 GD29b | Parity audit, B100 and later | #1074 | #1074 merges |
| #999 GD20a | Economy sheet | #752 (GD19) and #998 (GD17c) are open. The view-contract thread restored them; #751 and #1128 are merged | GD17c and GD19 merge |
| #1065 GD19a | Province sheet and tooltips | The fixture has no province block, so the sheet cannot be checked. A province-fields contract ticket is being planned (not yet numbered) | that contract ticket merges |

## Not work tickets

- Parents: #749, #750, #752, #753, #754, #755, #756, #761, #762. Their children carry the work and close the parent when done.
- Owner phone tests: #738 (GD5) and #763 (GD30). Owner only.
- Claimed and in flight: #1114 (PR 1132), #1080 (PR 1137). Do not touch.

## Gaps found, not fixed here

- Flags are already done: 78 SVGs are tracked in `godot/art/flags/`, and `node tools/export_flags.mjs --check` passes. An earlier draft of this PR said they were missing. That was a mistake from a truncated listing.
- Dependency text of #1080 now says it does not wait on #1081. #1081 follows #1080 on Regional.cs through the file claim.
- Worker-label checks (`for:codex`, `for:opencode`) still warn until PR 1133 (first claim wins) merges.

## Rules

- Claim with `/claim <worker> t/<id>-<slug>`. Release with `/release` if you stop before any commit.
- Answer keys: the screens test numbers against `godot/tests/fixtures/campaign_view_seed7.json`. Sim tickets state the `tools/state_dump.mjs` and `tools/parity.py` result in the PR.
- `paused:port-first` tickets are not in this pool.
