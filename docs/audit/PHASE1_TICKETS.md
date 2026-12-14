# Hardening phase 1: completeness audit tickets

Date: 14 Dec 2026. Owner request #1281 (ledger B259), plan [../HARDENING_PLAN.md](../HARDENING_PLAN.md) section 4, H1. Owner, 14 Dec 2026: "do hardening audit one. wrap up porting", so these run in parallel with the port wrap-up.

All nine tickets are read-only: each writes one report under `docs/audit/` and changes no code, no `sim/`, no `godot/`, no seed-7 hash. Each report cites file and line for every finding and says "not checked" where it did not look. Fix tickets come from the reports, after the owner reviews them.

| Ticket | Ledger | Report | Priority | Model |
|---|---|---|---|---|
| H1.2a ledger probes | B292 | docs/audit/LEDGER_PROBE_AUDIT.md | p2 | haiku |
| H1.2b paused JS map | B293 | docs/audit/PAUSED_JS_MAP_AUDIT.md | p2 | haiku |
| H1.3 owner promises | B294 | docs/audit/OWNER_PROMISES_AUDIT.md | p1 | sonnet |
| H1.1 screens A | B295 | docs/audit/SCREEN_MAP_A.md | p2 | haiku |
| H1.1 screens B | B296 | docs/audit/SCREEN_MAP_B.md | p2 | haiku |
| H1.1 screens C | B297 | docs/audit/SCREEN_MAP_C.md | p2 | haiku |
| H1.1 data use | B298 | docs/audit/DATA_USE_AUDIT.md | p2 | haiku |
| H1.1 tests map | B299 | docs/audit/TEST_MAP_AUDIT.md | p2 | haiku |
| H1.4 dead and duplicate code | B300 | docs/audit/DEAD_DUP_AUDIT.md | p3 | haiku |

Already done before this phase (not re-filed): the inventory (`PORT_AUDIT_INVENTORY.md`, B260), the diplomacy and function candidates (AUDIT1, #1316), and the gap sweep of 13 Dec (`PORT_GAP_SWEEP.md`, GD39 to GD45, closed).

Gate A for phase one: all nine reports merged, every gap has a ticket or an owner "drop".
