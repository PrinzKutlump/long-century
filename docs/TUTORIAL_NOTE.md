# Tutorial design note (UI4a, #1494)

Date: 21 Dec 2026. Ledger B383. Owner approved the three design notes on the 20 Dec 2026 card;
`docs/OWNER_DECISIONS_2026-12-20.md:39-42` records that the notes are written by the worker and the
owner's approval covers their content. This note feeds UI4b-UI4e (#1495-#1498), all in `godot/ui/guide.gd`.

## 1. Goal and limits

- A first-campaign tour in four short steps, one per ticket: Nation (UI4b), Economy (UI4c), Military
  (UI4d), Politics (UI4e). Each step teaches one screen and finishes on one agreed action.
- The tour is opt-in at the start of a new campaign and can be skipped from any step. Existing guide
  topics (`over`, `eco`, `war`, `navy`, `dip`, `pol`, `tech`, `news`) and coach tips stay as they are.
- The guide reads the `CampaignView` only and changes no game numbers, no save fields and no state.
  It emits `page_requested(page)`; screens and orders stay in `shell.gd` and `ExecCommand`.
- Landscape only: the card must fit `915x412` and `640x360` with 125% text and use 44 px targets;
  it scrolls inside the guide page and never covers the map rail.
- All new text uses string-table keys in `godot/ui/strings.csv` (rule UIB1), no hard-coded English.
  Keys: `TUT_TITLE`, `TUT_STEP_1..4_TITLE`, `TUT_STEP_1..4_BODY`, `TUT_STEP_1..4_ACTION`,
  `TUT_NEXT`, `TUT_SKIP`, `TUT_DONE`.

## 2. State and behaviour

- `godot/ui/guide.gd` stores progress in `user://guide.cfg`, section `tutorial`: `step` (0-4, default
  0), `done` (bool, default false), `skipped` (bool, default false). Load in `_ready`; save on every
  change.
- Public methods for the shell and tests: `show_tutorial(month: int)` shows the card only when not
  done/skipped and `month <= 36`; `tutorial_action(page: String)` records the agreed action for the
  current step; `skip_tutorial()` sets `skipped`, hides the card and saves; `tutorial_step()` returns
  the current step. The step action emits `page_requested(page)` and advances one step, saving both.
- Pressing `Skip tutorial` from any step completes the tutorial as skipped. After step 4 the card
  shows a short `TUT_DONE` confirmation with a Close button and does not return in that campaign.
- If the guide page is reopened, it shows the current step; the card never blocks the rail or buttons.

## 3. The four steps and agreed actions

| Ticket | Step | Title key | Agreed action (completion) | Page emitted |
|---|---|---|---|---|
| UI4b #1495 | 1 | `TUT_STEP_1_TITLE` Find your nation | Press the step 1 action button | `nat` |
| UI4c #1496 | 2 | `TUT_STEP_2_TITLE` Check the economy | Press the step 2 action button | `eco` |
| UI4d #1497 | 3 | `TUT_STEP_3_TITLE` Review your army | Press the step 3 action button | `mil` |
| UI4e #1498 | 4 | `TUT_STEP_4_TITLE` See your government | Press the step 4 action button | `pol` |

Each step card shows the title, one two-sentence body, a primary action button (44 px) and a
secondary `TUT_SKIP` button. The action button completes the step only when the current step matches;
pressing an action for another step does nothing. Step 1 explains the map and capital; step 2 the
treasury and budget; step 3 armies and navies; step 4 government, reforms and laws.

## 4. Test plan (named for the UI4 tickets)

- `godot/tests/tutorial_test.gd` (new test script, run headless with Godot 4.5.1): each step advances
  only on its agreed action and emits the expected `page_requested` page; `skip_tutorial()` hides the
  card, saves `skipped`, and does not return; reopening guide.gd restores `step` from
  `user://guide.cfg`; completed tutorial does not return after month 36. Layout check at `915x412`
  and `640x360`, text scale 125%, checks 44 px targets and no overflow. The test is not present or
  run yet (**not checked**).
- No change to seed-7 state hash (guide only); `python3 tools/ledger.py --check` stays green.
