# Complete project review, 29 Nov 2026

Written by Claude for the owner (Owner request #348, ticket #361, ledger B76). It reviews the game itself: engine, simulation results, map, screens, saves, tests, Android build, CI and docs. The process side (PRs, tickets, CI churn) is in `docs/retro/M0_RETRO.md`. Code reviewed at `main` commit `dfa6540`. No game code was changed. Anything that could not be proven is marked **unverified**.

## 1. Summary in plain words

- **The game is in good shape where it is tested:**
  - The seed-7 century runs to 1936 with the pinned hash.
  - The engine has no hidden randomness.
  - Every screen fits at both landscape sizes (76 of 76).
  - Saves are checked carefully when loaded.
- **The biggest risk for M1 is the new map's speed on the phone.**
  - The PixiJS map rebuilds every army marker from scratch about 11 times a second, and again on every pan.
  - It also rebuilds all labels whenever the date changes. With the daily clock, that means every day.
  - Moving armies in M1 will make this much worse.
  - The fix is in the screen code only and doesn't change how the game plays.
- **The tests check the old map, not the one on your phone.**
  - CI, the probes and the web build use the SVG map.
  - The PixiJS map ships only in the Android app, and no test touches it.
- **There is little room left for the daily clock.**
  - Seed 7 takes up to 96 ms per month on this review's machine, about 3.2 ms per day. The planned budget is 4 ms per day.
  - A phone is slower, by an amount we haven't measured.
- **Growing to about 400 provinces would make every current save unreadable**, unless a migration is written first.
- **Smaller gaps:**
  - The emulator test only checks that the app opens, not that the game loads.
  - The screen tests skip PRs that lack a `ui` label.
  - 25 errors in the screen code are swallowed silently.
  - Every APK is "version 1".
  - The claude.ai project docs are 4 to 6 days old and out of date.
- **12 fix tickets** (#349 to #360) are open with acceptance checks. None is marked Ready, so you decide which go into M1.

## 2. What was run

| Check | Result |
|---|---|
| `python3 build.py` | built, 1,412 KB |
| `node century.js 7 SWI --quiet` | OK to 1936, worst 96 ms per month, largest save 955,242 bytes, hash `d3535d4a…` = `tools/state_hash.txt` |
| `npm ci`, `npx vite build`, `tools/vite_smoke.py` | pass; 19 asset files, 2.8 MB |
| `npm audit --omit=dev` | 4 moderate, all inside build tooling (workbox's glob and minimatch); nothing in the game itself |
| `tools/layout_check.py --sizes 640x360@125,915x412@125` | 76 of 76 screens clean |
| `tools/map_probe.py --fixture all --assert` (SVG map) | boot 1.8 s at CPU 4x pass; pan median 18.2 ms vs 17 ms **fail**; pan p95 26 ms vs 25 ms **fail**; map width and controls pass |
| `tools/assets_check.py` | ok (3 items) |
| `tools/check_hpd1_hpd2.py` | pass (195 and 87 rows) |
| Search for `Math.random`, `Date.now`, `new Date(` in the 21 engine files | none (the engine is deterministic) |

## 3. Findings

Ordered by importance for M1. "Ticket" is the fix.

| # | Finding | Evidence | Why it matters | Ticket |
|---|---|---|---|---|
| F1 | The PixiJS map destroys and rebuilds every army badge (a new shape and a new text object each) every 90 ms and on every pan. It rebuilds all labels when the date changes | `src/ui/pixiMap.js`: `drawDynamicMovesAndUnits` (lines 280-300, 386-412), `updatePixiLabels` cache key includes `G.t` (about line 442), `setInterval(…, 90)` (line 126) | Creating text objects is slow (PixiJS recommends bitmap text for changing numbers). With armies moving every day in M1, this is the most likely reason the 30 fps gate could fail | #349 (p1) |
| F2 | The map starts with antialias on and up to 2x resolution | `pixiMap.js` lines 92-94 | PixiJS suggests antialias off on weaker phones; only an A56 number can decide | #350 (p2) |
| F3 | No test covers the map the phone runs | CI, probes and Pages use `dist/long-century.html` (SVG map). PixiJS is imported only in `src/main.js` (Vite build). The only workflow that mentions it is `night.yml`, as a path trigger | A slow or broken PixiJS map would pass every check | #351 (p1) |
| F4 | Little headroom for the daily clock | 96 ms per month, about 3.2 ms per day, against 4 ms per day (DAY9). Save 190-205 ms after 1900 against 300 ms. On the A56: **unverified** | M1 adds daily ticks and moving armies on top | #352 (p1) |
| F5 | Moving to about 400 provinces breaks old saves | `unpack()` in `src/ui5.js` throws "bad provinces" when a province id is missing; `data/provinces/plan.csv` has 400 rows and an `old_province_split` column, but no code uses it | Every player save would be lost at that update | #353 (M2, p1) |
| F6 | The emulator test passes as long as the app opens | `.github/workflows/android.yml` lines 60-63 check only that MainActivity is resumed | A white screen or a startup error would still pass | #354 (p2) |
| F7 | Screen tests run only on PRs labelled `ui` | `browser.yml` line 16; 5 merged PRs changed UI files without the label: #152, #183, #287, #310, #329 | Layout breakages can merge unseen | #355 (p2) |
| F8 | 25 empty `catch` blocks in the screen code | ui5.js 10, ui.js 6, ui_music.js 4, ui9.js 2, ui_audio.js, ui8.js, ui2.js 1 each | On the phone, failures leave no trace; crash reporting is planned for M3 (#163) | #356 (p2) |
| F9 | Every Android build is version 1 | `android/app/build.gradle`: `versionCode 1`, `versionName "1.0"` | Play refuses an upload that doesn't raise the versionCode, and Android can't tell builds apart | #357 (Parking) |
| F10 | Text inside a loaded save is not checked | `unpack()` checks structure, not strings; some screens join names into HTML (for example `ui.js`, `ui_opening.js`). Whether all are escaped: **unverified** | A save file from someone else could carry HTML | #358 (Parking) |
| F11 | Docs overlap, and the claude.ai project docs are out of date | 36 docs, about 4,600 lines; about 12 files hold plan or rule text. The 7 project docs were made 23-25 Nov, before plan v3 and landscape only. The project instructions still say the cheat adds 100 million "per press" without "test builds only" | New sessions may start from old facts | #359 (p2) |
| F12 | Seed-7 oddities | 60 wars against the 40-55 band (docs/WAR_CALIBRATION.md); Japan never a great power by 1936; China one from 1876; the Netherlands one until 1896; grain price ends at 0.63 | One seed proves little; changing the rules is your call | #360 (Parking, analysis only) |
| F13 | Obsolete Dependabot PRs | #17, #18, #19, #21 ask to move actions to v7; the workflows already use v7 (#186) | Noise on the board | Owner: close them (no ticket) |
| F14 | Size rules for code files are not met | Rule: lines under 300 characters, files under 600 lines. Hundreds of long lines in `src/` (ui2.js 50, ui.js 46, ui6.js 44, ui4.js 43, events.js 43, …); `pixiMap.js` 884 lines; `ui3.css` 621 | Agents have to read code in slices; old code was written densely | No mass reformat (risky churn). Split files only when a ticket touches them, as #349 does for `pixiMap.js` |

## 4. What is good (keep it)

1. **No hidden randomness in the engine**, and the century hash matches. Replays and tests can be trusted.
2. **Save loading is careful.** It checks the structure, the rule set and the model revision, and fills defaults for older saves.
3. **Every screen fits sideways** at both phone sizes (76 of 76).
4. **Boot under 2 s** at 4x slower CPU; the web build is 1.4 MB.
5. **Licences checked automatically** (`assets_check.py`), and raw Correlates of War files stay out of the public repo (data/raw/README.md).
6. **The APK is installed on an emulator** before you get it.

## 5. Research behind the map fixes

- PixiJS's performance guide says to optimize only when needed and keep scenes simple. It suggests antialias off on older mobile devices, bitmap text for changing text, and culling only when the GPU is the limit ([PixiJS performance tips](https://pixijs.com/8.x/guides/production/performance-tips), [v8 tips](https://pixijs.com/8.x/guides/concepts/performance-tips.md)).
- Reusing objects instead of creating them each frame (pooling) avoids pauses from memory clean-up ([DodaTech guide](https://dodatech-tutorial.pages.dev/frontend/libraries/pixijs/pixijs-performance/)).

## 6. Recommended order

1. **Before more M1 features:** #349 (map reuse), #351 (map in CI), #352 (time headroom), plus the fps overlay from the retro (R10). Together they tell us early whether 30 fps on the A56 is reachable.
2. **During M1:** #354, #355, #356, #350, #359.
3. **Before the 400-province switch (M2):** #353.
4. **Later:** #357, #358, #360.

Adding 8 tickets to M1 is the kind of growth the M0 retro warned about. That is why none is marked Ready. Pick the ones you want, and the rest move to Parking.

## 7. Owner decisions needed

- [ ] Which of #349 to #360 go into M1 (mark them Ready); move the rest to Parking.
- [ ] Close the obsolete Dependabot PRs #17, #18, #19, #21.
- [ ] Allow Claude to replace the 7 old claude.ai project docs with one short summary (#359), and update the project instructions: cheat in test builds only, landscape only.
- [ ] For #360: is "Japan never a great power" a problem you want fixed, or acceptable variety?
