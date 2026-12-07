# How the owner tests the game (Galaxy A56)

Written 29 Nov 2026 (ticket #370, ledger B78). Plain words, about 15 minutes per round. Do one round per M1 step (see `docs/PLAN_1_0.md`). The result goes into one **Phone check** issue (form: #365). Say what you saw, not why; the agents find the cause.

## Before you start (2 minutes)

1. Open the repository's Releases page on the phone and take the newest release called `build-N` (the one marked Latest). Download `long-century-debug.apk` and install it.
2. First install only: if Android says "App not installed", uninstall the old Long Century first (export your games to a file before, because uninstalling deletes them). After ticket KEY1 (#368) is merged, updates install over the old app and keep your games.
3. Write down the build number (the release name, for example `build-110`).
4. Hold the phone sideways. Close other apps. Battery above 30%, not on power saver.

## The routine

| # | Test | What to do | Good looks like | Write down |
|---|---|---|---|---|
| 1 | Starts | Open the app, wait for the title page | Title in under 5 seconds, no white screen | Seconds, any message |
| 2 | Map feel | Drag the map around for 20 seconds, zoom in and out, tap 10 small provinces | Movement follows your finger without jumps; each tap selects the right province | Smooth yes/no; taps that missed (names) |
| 3 | A year | New game as Britain. Press End Day and use speed 1 to 5 until one year has passed | No crash, no frozen screen, the date keeps moving | Speed where it first lagged, if any |
| 4 | Save and resume | Save, swipe the app away from recent apps, open it again and continue | Same date and same money as before | Date and money before and after |
| 5 | Back button | Press the Android Back button on the map | A question to confirm, not an instant exit | What happened |
| 6 | Report | Open the Phone check form and fill it in. After FPS1 (#364): turn on "Show performance" in Settings and paste "Copy report" into the form | One form per round | The issue link |

If the game crashes or freezes: note the time, what you pressed last and the date in the game. After ERR1 (#356), paste the error list from Settings.

## Extra tests per M1 step

- **Step 1 (measure first):** tests 1 to 3, with the performance overlay on while you drag the map. Write down the lowest fps you saw during the drag.
- **Step 2 (real map):** open the Atlas on the A56 with days running; drag and pinch, look for real coasts and borders, terrain, no ship on land, no railway across the Caspian. Write down the lowest fps (needs 30 or more).
- **Step 3 (daily clock):** add test 4 at every speed (1 to 5), and Undo after staging an order (#289). Check that 30 days equals one month on the date and the progress bar.
- **Step 4 (moving armies):** raise an army, order it to a neighbouring province and watch it walk at speed 3 for 10 days while you drag the map. Armies and fleets should move without the map stuttering. Build a railway or a factory and see it appear. This round closes the M1 gate: pan at 30 fps or more, no crash, same state after resume.

## What counts as a pass

- **Pass:** every test good, fps at or above 30 during play, nothing lost on resume.
- **Fail:** any crash, any lost game, or fps below 30 for more than a few seconds. A fail is not a problem for you: write it down and the tickets follow.
- **Not sure:** write "not sure" and one line; the agents decide whether to re-test.

For a full round after a batch of changes, use `docs/PHONE_TEST_FULL.md` (PHONE3, #725).
