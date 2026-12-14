# Port complete: the one frozen finish line

Ledger B305. Owner, 14 Dec 2026: "Let's complete port now." Set by the planner. Nothing is added to the port without an explicit owner yes. Anything new that is found goes to hardening (`docs/HARDENING_PLAN.md`).

## The definition

The port is complete when all of these hold:

| # | Item | Rule | Status on main, 14 Dec 2026 | Who |
|---|---|---|---|---|
| 1 | Month speed | C# campaign month at 1936 is at most **2.0x** the JS month on the same box. Report both numbers. (Owner card, 14 Dec 06:58 UTC.) | Merged PRs report 0.97x (month only, PR 1400), 1.05x (month only, PR 1401), 1.32x (with view, PR 1400). Shared box, not one clean run. Before PR 1396 it was 2.10x. Clean same-box measurement (#1407, `docs/audit/PORT_SPEED_CHECK_2026-12-14.md`): **2.04x** month only, **2.10x** with the campaign view. Gate 2.0x **not met**; the last slice is #1411. | Open: #1411 (speed slice), then owner decision |
| 2 | Parity | Seed-7 month-1200 core hash equals the pin `b6c8020c` in `tools/state_core_hash.txt`. Months 0 to 363 byte-identical to the JS dump. | Met. #762 (GD29) closed; pin checked in `docs/PARITY.md`. | Done |
| 3 | New game from C# | New game starts from C# month 0, not the JS snapshot. | Met. #1322 (NG4) closed. | Done |
| 4 | Phone test, Gate 1 | Owner runs the map checklist on the Galaxy A56. | Open: #738 (GD5). | Owner |
| 5 | Phone test, Gate 3 | Owner plays on the A56 and says go; JS moves to `legacy/`. | Open: #763 (GD30). | Owner, then Claude does the switch |

Not part of the port: #1341 (B273, wire `evaluateNationActions` into AI, needs owner approval; starts after the port), the 130 ms per month and 4 ms per day budgets in `docs/GODOT_PLAN.md` (these become post-port performance work, since the owner's 2.0x rule replaces them as the finish line), 415 provinces, and every other open item.

## Decision for the owner

Item 1 replaces the 130 ms per month target in `docs/GODOT_PLAN.md` as the port finish line. Yes or no? If no, the port stays open until 130 ms is met.

## Worker ticket (item 1)

One clean measurement on main: run the 1936 month timing on one box, JS and C# in the same run, report both numbers and the ratio. If the ratio is above 2.0x, the ticket reports the largest cost centres and stops. It does not change game code.

Result (14 Dec 2026): ratio above 2.0x (2.04x month only, 2.10x with view). Largest cost centres are in the speed check doc. No game code changed.

## Phone-test checklist (items 4 and 5)

Run on the Galaxy A56, landscape. Full steps are in `docs/PHONE_TEST_FULL.md`. Short version:

1. Install the Godot APK from the latest main build. Note the build number.
2. Start the app. It must open in under 5 seconds.
3. Map (#738): pan and zoom for one minute. Panning should stay near 60 fps, and the worst frame should be under 16 ms. Tap 10 provinces; each should select the right one the first time. Check the edges and coasts look clean.
4. Play (#763): start a new game, run 12 months, open the top bar, a nation sheet, a province sheet and the settings page. Save, close the app, reopen, and check the save loads in under 3 seconds.
5. Switch the app to the background and back. The game should resume where it was.
6. Reply on #738 and #763 with pass or fail per step, and a screenshot for any fail.

## Rule

Nothing else enters the port. A new finding goes to hardening with its own ledger row.
