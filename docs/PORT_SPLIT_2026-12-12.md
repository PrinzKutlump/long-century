# Port split, 12 Dec 2026 (planner)

Purpose: give the live Godot screen tickets (#1171 to #1176) something to run against before #998 (GD17c) lands, without touching the Turn.cs files that #1199 and PR #1186 share.

| Ticket | Ledger | Files (new or owned by this ticket only) | Starts when |
|---|---|---|---|
| Command bridge fixture (new) | B233 | sim/LongCentury.Sim/CommandBridge.cs (new), sim/LongCentury.Tests/CommandBridgeTests.cs (new) | now |
| Turn.cs advance follow-up | B234 | sim/LongCentury.Sim/Turn.cs (advance only), sim/LongCentury.Tests/TurnTests.cs | #1199 and PR #1186 merged |

Rules: no change to src/, no nation-tag tests, seed-7 hash before and after in each PR. This PR is ledger and docs only: Refs, not Closes.
