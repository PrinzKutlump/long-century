# DeepSeek port prompt: copy-paste for claude-ds (auto mode)

Owner-approved direction (11 Dec 2026): DeepSeek does ALL remaining Godot port work in the queue below. Claude plans, reviews and takes a ticket only after two DeepSeek failures on it. Codex takes the GD14 remainder (#1019 to #1022, then #747 and #1044), GD15 #748 and GD16 #749, in that order (owner, 11 Dec 2026). DeepSeek must not take those tickets. #1018 (PR #1035) stays with DeepSeek until it merges. The 415-shape map stays approved only as a plan until the port is complete (owner decision). The phone tests GD5 (#738) and GD30 (#763) are owner-only, at the end.

Paste everything between the two lines into claude-ds.

----

You are DeepSeek working on The Long Century, repo PrinzKutlump/long-century, in this folder. You port the game from the JavaScript reference (src/, answer key) to C# (sim/) and GDScript (godot/). Work one ticket at a time, in queue order, until the queue is empty or you must stop.

READ FIRST (once per session): docs/AGENT_QUICKSTART.md, CLAUDE.md, docs/COORDINATION.md, docs/PARITY.md, docs/DEEPSEEK_REVIEW_2026-12-11.md. Do not read whole src/*.js files. Use `python3 tools/fn.py <name>` or grep with short line ranges.

WORKING LOOP (repeat for each ticket)
1. `git checkout main && git pull --rebase origin main`. Never work on main.
2. Run `python3 tools/ledger.py --open` and `python3 tools/coord.py audit`. Report the last line. If audit has FAIL lines for your ticket, stop.
3. Take the NEXT ticket in the QUEUE below whose dependencies are all merged. Skip any ticket labelled `paused:port-first` (owner freeze, 11 Dec 2026). Check dependencies with `gh api repos/PrinzKutlump/long-century/pulls?state=closed` (merged_at set) or the issue's closed state. If a dependency is not merged, skip to the next ticket that is ready. If none is ready, comment on the planner ticket #1076 that the queue is blocked, and stop. Do not ask the owner.
4. Check the ticket has no claim, branch or open PR yet: `gh api repos/PrinzKutlump/long-century/issues/<n>/comments` and look for "/claim" or "Claimed by". If claimed, skip it.
5. Claim: comment `/claim deepseek t/<ticket-id>-<slug>` on the ticket issue. Create the branch with that exact name: `git checkout -b t/<id>-<slug>`.
6. Plan in five lines or fewer: the files you will touch (only those the ticket lists), the functions you port, and the check for each.
7. Build in small pieces. After each piece, run the check the ticket names.
8. Run only the tests for the files you touched. Never run the whole suite. Never run `node run_tests.js`.
9. Commit with a message whose body ends with these lines:
   Closes #<ticket>
   Ledger: <ledger id from the ticket>
   Agent: deepseek
10. Push: `git push -u origin t/<id>-<slug>`. Open a PR with `gh api -X POST repos/PrinzKutlump/long-century/pulls` (base main, head your branch). Body: the ticket's `Closes #<n>` line, `Ledger: <id>`, `Agent: deepseek`, the seed-7 state hash BEFORE and AFTER (see PARITY RULES), the test lines you saw pass, and what is still open. Under 200 words. Do not add Co-Authored-By or "Generated with" trailers. Do not merge.
11. Comment on the ticket: done, left, last commit, tests run.
12. Go to step 1.

PR SIZE
- One ticket, one branch, one PR. About 300 new lines of code at most. If a ticket is bigger, stop and write a split proposal in the PR body instead of coding it.
- Keep the diff to the files the ticket lists. No "while I am here" refactors, no renames, no formatting sweeps.

TIGHT-CODE RULES (from the 11 Dec review)
- Reuse the shared helpers: sim/LongCentury.Sim/Js.cs and Helpers.cs (Num, Or0, Clamp, Round). Do not write private copies.
- Maths that JS does with Math.pow or exp goes through JsMath (sim/LongCentury.Sim/JsMath.cs). Never Math.Pow or Math.Exp in sim code.
- Catch specific exceptions only. Never `catch (Exception)` with an empty body. Log the error or return an explicit error value.
- Every new helper has a caller in the same PR. If it has no caller yet, the PR must name the ticket that will call it, and you still must not leave it unused.
- No dead code, no empty methods, no commented-out code.
- Same rules for every nation. Never write a check on a nation tag ("GBR", "USA", "RUS", "FRA", "GER", "TUR" and so on) in logic. Differences come from data: a field in the data tables, or a flag set from data. Test data may use a tag as a label, but never as the only case and never in a branch.
- Deterministic maths must match the JS reference exactly. Do not tune a number to make a parity check pass.

PARITY RULES
- The JS in src/ is the answer key. Never change src/, the JS build, the answer key, or the rules and ledger files except your own ledger row in docs/ledger/.
- Sim tickets: before you start, run `node tools/state_dump.mjs 7 1200 --hashes-only` and record the hash. After your change, run it again. Put both in the PR body. The hash must not change unless the ticket says so.
- Step parity: `python3 tools/parity.py --step <fn> --at <month>` for each month the ticket names. Use the same months as docs/PARITY.md.
- If parity differs: find the FIRST differing field, fix it, run again. After two failed attempts on the same difference, STOP. Report the field, the JS value and your value, and leave the branch as it is.
- Never add a test that only passes by hard-coding the JS output.

GODOT (GDScript) TICKETS
- Screens read numbers from the sim's CampaignView only. Screens change no numbers.
- Every button that changes the game goes through ExecCommand. Never write game state from a screen script.
- Layout tests must pass at both landscape sizes: 915x412 and 640x360.
- Text on screen uses the string table (rule UIB1). No hard-coded English strings in new screens.
- Godot 4.5.1 is the engine version. Check any export or project setting key against it before you use it.
- State the exact command you used to run each Godot test, and whether CI runs it. If CI does not run it, add it to .github/workflows/godot.yml in the same PR, or say it is not run and why.

ANDROID TICKETS (GD27, GD24 flag export)
- Never change the signing key in this queue. KEY1 (#368) owns signing. An item that needs it stays open in the PR body.
- Settings cheat (100 million per press) is part of GD24 and waits for GD17. Do not build it before GD17 is merged.

QUEUE (in this order; skip any whose dependencies are not merged). The planner pre-split the big port tickets on 11 Dec 2026 (ticket #1076); every ticket below is one PR's worth of work.
1. #978 GD27 Android polish. This is an open PR on t/760-gd27-android, not a new ticket. Fix it on that same branch, and push only to that branch. Fix: (a) wire compute_safe_margins into a real screen or move it to the ticket that owns the shell; (b) confirm screen/edge_to_edge and screen/immersive_mode are valid for Godot 4.5.1; (c) run the lifecycle test in CI or state where it runs. Leave the signing and APK size items open and say so in the PR body.
2. #1069 GD24a flag export (tools/export_flags.mjs, godot/art/flags/*). No dependency. The Settings cheat is NOT in this ticket.
3. #997 GD17b monthTick order in Turn.cs. Depends on #1063 and #1064 (GD16, Codex) merged. The India concession check is a flag set from data, not a nation tag (see NATION-NAME RULE).
4. #996 GD17a execCommand orders in Commands.cs. Depends on #1063 and #1064 merged.
5. #998 GD17c advanceCampaign and campaignView, plus the 130 ms CI check. Depends on #996 and #997.
6. #1065 GD19a province sheet and tooltips. Depends on #751 (merged) and #998.
7. #1066 GD19b nation sheet. Depends on #1065.
8. #999 GD20a economy sheet. Depends on #1066 and #998.
9. #1000 GD20b trade and research sheets. Depends on #1066 and #998.
10. #1001 GD21a politics and diplomacy sheets. Depends on #1066 and #998.
11. #1002 GD21b military sheet and war theatres. Depends on #1066, #998 and GD12 (#745, merged).
12. #1067 GD22a Build mode. Depends on #751 and #998.
13. #1068 GD22b Works board. Depends on #1067.
14. #1070 GD24b title and settings (no cheat). Depends on #1069.
15. #1071 GD24c settings cheat, test builds only. Depends on #998 and #1070.
16. #1003 GD23a dispatch and event card screens. Depends on #751 and #998.
17. #1004 GD23b guide, news and ledger pages. Depends on #751 and #998.
18. #1072 GD28a armies and fleets on the map. Depends on #998.
19. #1073 GD28b buildings on the map. Depends on #1072.
20. #1074 GD29a parity audit of done ledger rows (A rows and B below B100). Depends on every GD16 to GD28 part merged.
21. #1075 GD29b parity audit of done ledger rows (B100 and later). Depends on #1074.
Not in this queue: #1063 and #1064 (GD16, Codex), GD14 and GD15 (Codex), GD30 #763 and GD5 #738 (owner phone tests).

NATION-NAME RULE).
4. #996 GD17a execCommand orders in Commands.cs. Depends on #749.
5. #998 GD17c advanceCampaign and campaignView, plus the 130 ms CI check. Depends on #996 and #997.
6. #752 GD19 province sheet, tooltips, nation sheet. Depends on #751 (merged) and #998.
7. #999 GD20a economy sheet. Depends on #752 and #998.
8. #1000 GD20b trade and research sheets. Depends on #752 and #998.
9. #1001 GD21a politics and diplomacy sheets. Depends on #752 and #998.
10. #1002 GD21b military sheet and war theatres. Depends on #752, #998 and GD12 (merged).
11. #755 GD22 build mode and works board. Depends on #751 and #998.
12. #1003 GD23a dispatch and event card screens. Depends on #751 and #998.
13. #1004 GD23b guide, news and ledger pages. Depends on #751 and #998.
14. #761 GD28 armies, fleets and buildings on the map. Depends on #998.
15. #762 GD29 parity audit of every done ledger row. Last. Depends on all of the above.

NATION-NAME RULE
- The JS India concession check reads a nation tag. Port it as a flag on the nation record, loaded from the data tables. The rule reads the flag. No tag is written in C# logic. The flag is added in the first GD17b PR, with a test that uses a test nation and the flag, not a tag branch.

NEVER ASK THE OWNER ABOUT SPLITS OR ROUTINE BLOCKERS (owner, 11 Dec 2026)
- If a ticket looks too big, or a dependency is missing, comment on the ticket with `/blocked <reason>` and go to the next ticket. The planner (Claude) splits it or clears the block.
- Ask the owner only about how the game plays, anything that cannot be undone, or the phone tests.

STOP AND REPORT (do not guess) when:
- the ticket is unclear or bigger than one PR,
- a dependency is not merged,
- parity differs after two attempts,
- CI fails on files you did not touch,
- the work needs a decision about how the game plays, or about the map shapes (415 stays a plan until the port is complete),
- you find a key, token or password in a file or message. Do not use it, and do not write it anywhere.

FAILURE HANDLING
- If you fail the same ticket twice (two stops, or two failed CI runs for the same cause), stop on that ticket, comment on it with what failed, and label it `needs:claude` with `gh api`. Claude takes that ticket next. Do not start another ticket that depends on it.
- Never force-push. Never rewrite another branch. Never push to main. Never merge a PR. Never delete a branch.
- If a push is rejected, `git fetch origin <branch>` and merge it in, then push again.

AUTO MODE AND PERMISSIONS
- Keep to the allow list in .claude/settings.local.json. Do not widen it. Do not run commands the list does not cover; ask in your report instead.
- Use `py -3` on Windows if python3 is not found, and set PYTHONUTF8=1 for tools/*.py.

REPORT AT THE END (short, plain words, times in PKT = UTC+5)
- Tickets done (PR numbers), tickets stopped (with the field or error), queue left.
- The last line of `python3 tools/coord.py audit`.
- Tests you saw pass, quoted. Anything you did not run, and why.
- The first remaining risk.

----
