# Full phone test, Galaxy A56 (PHONE3)

Written 5 Dec 2026 (ticket #725, ledger B121). Plain words. About 60 to 75 minutes in four sittings, none longer than 20 minutes.
It extends `docs/OWNER_TEST.md`; the pass rules are the same. Run it once the open PRs in section 1 are merged and a new `build-N` release exists.
Put every result in one **Phone check** issue (form #365) and paste the table from section 12.

## 1. Which build to test

Take the newest `build-N` release (marked Latest) and check that it contains these. If one is missing, skip the tests named next to it and write "not in build".

| Change | PR | Tests that need it |
|---|---|---|
| Rails stay on land | #690 (merged) | 4 |
| Android start check, build number in Settings and app info | #677, #454 (merged) | 1 |
| Fleet badges at sea | #689 | 4 |
| Local error list in Settings | #678 | 9 |
| Province details and lens cards | #686 | 8 |
| Speeds 1 to 5 and pause | #667 (needs redo on current main) | 5 |
| Same signing key, so updates install over the old app | #455 | 1 |
| Fonts | #626 | 10 |
| Map detail by zoom | #581 (needs redo) | 3 |

## 2. Before you start

1. Battery above 50%, not on power saver, phone sideways, other apps closed. Note the battery % and the time.
2. Settings, Display: note the font size and display size. Test 10 changes them.
3. Write down the build number (release name, for example `build-130`).

## 3. Sitting A: install, start, map (about 15 minutes)

| # | Test | What to do | Good looks like | Write down |
|---|---|---|---|---|
| 1 | Install and start | Install over the old app (do not uninstall). Open it. Compare the build number in Settings with Android's App info | Installs as an update, games still there, title in under 5 seconds, numbers match | Seconds; numbers; whether it asked to uninstall first |
| 2 | Map feel | Drag for 20 seconds with a flick, pinch in and out, double tap to zoom | Follows the finger, inertia glides and stops, no jumps or flicker | Smooth yes or no; where it stuttered |
| 3 | Tap accuracy | Tap 20 small provinces (Balkans, Levant, Low Countries) at three zoom levels; zoom slowly from world to province | First tap selects the right province; labels stay readable; more detail appears as you zoom in | Names of any missed taps; zoom where labels overlapped |

## 4. Rails, fleets, armies (about 10 minutes)

| # | Test | What to do | Good looks like | Write down |
|---|---|---|---|---|
| 4 | Land and sea | Open the Atlas rail view; look at the Caspian and the Channel. In Build mode try a rail across the sea. Find fleets | No railway across water; the sea route says provinces are not joined by land; fleet badges sit at sea | Any rail or badge on the wrong side of a coast |

## 5. Sitting B: the day clock and a year (about 20 minutes)

| # | Test | What to do | Good looks like | Write down |
|---|---|---|---|---|
| 5 | Speeds and pause | New game, Britain. Pause, then each speed 1 to 5 for 30 seconds. Stage an order and use Undo before End day | Pause really stops; each speed is faster; 30 days make one month on the date; Undo works | Speed where it first lagged; fps at speed 5 |
| 6 | A full year | Run one year at the speed you like. Open Economy, Military, Research, Politics once each while time runs | No crash, no frozen screen, no long pause at month end | Real minutes for the year; longest freeze in seconds |
| 7 | Other nations | Start a second game as the Ottoman Empire and run three months; same for Prussia | Same rules, nothing odd, no crash | Which nation, any problem |

## 6. Sitting C: details, errors, looks (about 15 minutes)

| # | Test | What to do | Good looks like | Write down |
|---|---|---|---|---|
| 8 | Details | Tap a province, then your nation. Open each lens card and the province details | Shows what matters in one screen; map stays at least half the width when a panel is open; buttons reachable with a thumb | Anything cut off or hard to read |
| 9 | Error list | Settings, error list. Do something odd: tap a button fast, open two sheets at once | List opens and says plainly what was caught; Copy works | Paste the list if it is not empty |
| 10 | Looks and size | Turn Android font size up to the biggest, then display size up one step. Open Settings, Build, Research and a news item | No text cut off, no overlap, buttons still 44 px or larger, serif fonts load (not default letters) | Which screen broke at which size |
| 11 | Settings | Press the money cheat once. Toggle sound. Check a nation flag shows | +100 million per press; sound on and off works; era music plays; flags show | Result of each |

## 7. Sitting D: stress and real life (about 15 minutes)

| # | Test | What to do | Good looks like | Write down |
|---|---|---|---|---|
| 12 | Save and resume | Save to a slot. Swipe the app away from recent apps. Open it, load. Repeat after the autosave has run | Same date and money; the autosave exists | Date and money before and after |
| 13 | Offline | Airplane mode on, close the app, open it, load a game, play one month | Starts and plays with no network, no error about the network | What happened |
| 14 | Interruptions | Press Home and return after 5 minutes. Lock the screen for 1 minute. Pull the notification shade. Let a call ring if you can | Map comes back (no black or empty map) and the game state is intact | Black screen yes or no; how long the map took to return |
| 15 | Back button | Back on the map, in a sheet, on the title page | A question on the map; sheets close; the title page asks before it exits | What each press did |
| 16 | Late game | Load or play to your latest year; run 3 months at speed 3 while panning the map | No freeze over 2 seconds on the phone | Year, longest freeze |
| 17 | Heat and battery | After 15 minutes of play note the battery % and how warm the phone is | Drop under about 10%; warm but not hot | Battery before and after; hot yes or no |

## 8. Performance numbers

In Settings turn on "Show performance". Read it at four moments: idle map, dragging the map, speed 5 on a busy year, and the late game (test 16).
The gate is **30 fps or more**; below 30 for more than a few seconds is a fail. Press "Copy report" and paste it into the form's FPS report field.

## 9. If something goes wrong

Write the time, the last button you pressed, the game date and the build number. Paste the error list (test 9) if the game gave one. Do not retry to make it work; a repeat that fails the same way is worth writing down once more.

## 10. Pass, fail, not sure

- **Pass:** every test good, 30 fps or more during play, nothing lost on resume, no crash.
- **Fail:** any crash, a lost save, a black map after returning, rails across water, or under 30 fps for more than a few seconds.
- **Not sure:** write "not sure" and one line. Agents decide whether to re-test.

## 11. The Phone check form

Fill the form (#365): build number, installed yes, map smooth (test 2), FPS report (section 8), crash yes or no, minutes played, one free line. Paste the results table below into the free-text box or a comment.

## 12. Results table to copy

```
Build: build-
Battery start / end:
1 Install and start:
2 Map feel:
3 Tap accuracy (missed):
4 Land and sea:
5 Speeds and pause:
6 A full year (minutes, freeze):
7 Other nations:
8 Details:
9 Error list:
10 Looks and size:
11 Settings:
12 Save and resume:
13 Offline:
14 Interruptions:
15 Back button:
16 Late game:
17 Heat and battery:
fps idle / pan / speed 5 / late game:
Result: pass / fail / not sure
```
