# M0 "Phone proof" retrospective

Written by Claude on 29 Nov 2026 for the owner (Owner request #344, ledger B74). Covers 24 to 29 Nov 2026. The plan dated M0 30 Nov to 13 Dec, but the work started early and the owner declared M0 complete on 29 Nov. Facts come from GitHub only (PRs, issues, commits, Actions runs, branch settings). Anything GitHub cannot show is marked **unverified**. The retro describes the process; it does not blame any agent.

Agent attribution uses each PR's `Agent:` line. Every PR is opened under the owner's account, so 39 merged PRs without that line are counted as "unknown".

## 1. One-screen summary

- **The code part of M0 is done.** FX1, the APK build, the PixiJS map, the Android basics and the doc fixes all merged with proof (section 2).
- **The phone part has no record.** Installing on the Galaxy A56, the map go/no-go and one in-game year without a crash all live in ticket #320. It is still open and has no comments. The owner says M0 is complete, so these three items are marked "owner says done, not recorded".
- **Speed was very high.** 107 PRs merged in six days. 37 of them touched game code, about 6 a day against the planned 1.5 to 2. Half of all PRs merged within 50 minutes of opening.
- **Speed cost quality checks.** No PR got a formal GitHub review, and 7 PRs merged on 28 and 29 Nov still had unticked checklist boxes. The nightly build failed 8 times out of 16, every time on bookkeeping (ledger and ticket links), never on the game.
- **Scope grew during the run.** The plan listed 17 M0 tickets; 47 tickets ended up labelled M0. The plan itself changed 11 times in three days, including two big ones: landscape only (B67) and about 400 provinces (B60, B61).
- **CI runs far too often.** More than 1,000 Actions runs in 17 hours. 270 coordination runs were cancelled half-way, because every comment and label change starts a new one.
- **What worked:** branch protection with no bypass, required `coord` checks (zero PRs without a ticket or ledger line after 27 Nov), the seed-7 hash rule (all 3 hash changes explained), and the emulator install test for the APK.
- **Main causes:** too much work in progress, rules that are checked only at night, an owner-only phone test with no simple way to report it, and plan changes that are not tied to milestone ends.

## 2. Gate table

| Gate item | Result | Proof |
|---|---|---|
| FX1 (#27) merged | **Passed** | PR #30 merged 28 Nov; #27 closed 28 Nov 06:06 UTC; hash change explained in #30 |
| CI builds the APK | **Passed** | PR #246 (AND3): `android.yml` builds a debug APK on every push to `main` and `t/**`, then installs and launches it on an emulator (API 35). 95 successful runs out of 120; the other 24 were cancelled by newer pushes; 1 failure on `main` at the publish step (29 Nov 06:11, run 46232351217) |
| ... and attaches it to UI PRs | **Partly** | The APK is saved as a run artifact (`long-century-debug-apk`), but no link is posted on the PR. You have to open the Checks tab and look for it |
| PixiJS map connected to the Atlas (#81) | **Passed (code)** | #184 (behind a switch) was replaced by #225 (UX1, PixiJS map on by default), merged 28 Nov; #81 closed 28 Nov |
| Phone basics AND3 (#80), AND6 (#90) | **Passed (code)** | #80 closed via #246; #90 closed via #287 (Back button confirm, sound pause), plus #329 (saves in app storage) |
| APK installs on the Galaxy A56 | **Owner says done, not recorded** | #320 open, 0 comments |
| Owner's map go/no-go | **Owner says done, not recorded** | Not recorded in any issue. The plan's fallback (Godot) depends on this answer |
| One in-game year with no crash | **Owner says done, not recorded** | #320 open. No crash reports can exist yet: crash reporting (CRASH1, #163) is planned for M3 |
| Doc contradictions fixed | **Passed, 2 small leftovers** | MASTER_PLAN rule 13 now says "test builds only" (matches CHEAT1 #310); roles line updated; EXECUTION_STRATEGY and STATUS.md carry "superseded" banners. Leftovers: MASTER_PLAN line 35 still says milestones were renamed "Stages S0 to S8", while PLAN_V3 and PLAN_1_0 use M0 to M4; CLAUDE.md still lists STATUS.md among the plans |
| Board cleaned (Ready ≤ 10, stale claims released) | **Passed** | 0 open Ready tickets, 0 open claimed tickets (29 Nov). Note: 29 open tickets have no milestone label at all |

**What this means:** M0 can be closed as "done" only after the owner writes the three phone results on #320. That takes one comment and gives M1 a starting point to measure against.

## 3. Mistakes table

| # | What happened | Evidence | Cause (asked "why" until fixable) | Fix |
|---|---|---|---|---|
| 1 | Commits on `main` without a PR | 206a4e0 (26 Nov), 2fc1e64 (27 Nov). Three "Merge #N" commits on 27 Nov (76c82ff, 2cb8eec, f1b5323) do link to PRs #77, #87, #103 | AI Studio's sync could only push to `main`, and no protection blocked it yet | **Fixed.** `main` now has "include administrators" on (no bypass), required checks `quick`, `full`, `coord`, and a ruleset blocking deletion and force push. No direct commits after 27 Nov |
| 2 | PRs merged without a ticket or `Ledger:` line | 15 without `Closes #`, 22 without `Ledger:`, all numbered #16 to #63 (before COORD1 #87) | No rule and no CI check yet | **Fixed by `coord` CI:** 0 of 80 PRs merged after COORD1 lack either line |
| 3 | PRs merged with unticked checklist boxes | 14 PRs, including #246, #283 to #288 (28 and 29 Nov) | The checklist is never checked by CI; 0 approvals are required, so nothing stops the merge | Add a `coord pr-check` rule: no `- [ ]` left, or a written reason (rec. R5) |
| 4 | No formal reviews | 0 GitHub reviews on 107 merged PRs. Of 26 Codex or AI Studio PRs, 11 have a comment that reads like a review | Reviews are done as chat or comments, if at all; the 50-minute median time to merge leaves no time for one | Claude reviews by GitHub review (approve or "request changes") against the acceptance list (R6) |
| 5 | Seed-7 hash changes | 3 changes, all explained: #30, #32, #268 | Rule and template work | Keep. One oddity: #310 quotes hash `97d9e12e…` for "seed 7 SWI", which is not the pinned `d3535d4a…`; probably a different command. **Unverified** |
| 6 | Hash line missing | 6 PRs after COORD1 have no hash line: #181, #284, #285, #286, #288, #310 (no word "hash") | The template asks for it, but CI does not check it | `pr-check` requires the line, "n/a (docs only)" allowed (R5) |
| 7 | Owner asks that lived in chat first | 42 ledger rows say "from owner, Claude chat"; only 7 `owner-ask` issues were opened in the period. 26 of those 42 rows still say `unverified` | Most asks reached GitHub only as a ledger row inside a later PR. The time between the chat and the record can't be measured: **unverified** | Owner request issue first, every time (as on #344), and the ledger status is updated when the work merges (R7) |
| 8 | Ledger status behind reality | B67 landscape only is still `unverified`, though LAND1 to LAND5 merged (#222, #223, #224, #285, #286); the same for B66, B68, B72 | Nobody owns setting the status; the PR template asks, but CI only checks that rows are not removed | `pr-check`: a PR that names a ledger row must say its new status (R7) |
| 9 | Duplicate or conflicting work | Ledger ID B69 taken twice (#254 closed; renumbered B71 in #270); AND4 done twice (#184 closed, #225 merged); AUD4 probes stranded on an unmerged branch and rescued later (#73 closed, #307); two "LAND5b" PRs (#315, #325); two Owner request issues for this retro (#343 and #344, two minutes apart) | Several sessions working at the same time; IDs picked by hand; no lock on new ledger IDs | `ledger.py --add` picks the next free ID itself and fails if a branch is behind (R8) |
| 10 | PRs closed without merging | 10: #24 (test on purpose), #25, #71, #73, #184, #204, #211, #214, #254, #298 | Mostly replaced by later PRs; #73's work was nearly lost | Before closing a PR, write where its work went (one line) |
| 11 | Plan changes during the run | 11 plan or rule PRs from 27 to 29 Nov (#161, #169, #178, #181, #198, #221, #231, #263, #295, #297, #324). 5 came after the owner's "Start all of M0" (#232, 28 Nov 16:15 UTC) | The rule "plans change only at milestone end" exists (PLAN_1_0 section 4) but has no check; new owner wishes arrive daily | Owner's new rule: milestones end when the gate is met. Plan changes wait for that gate issue to close, unless the owner marks them urgent (R2) |
| 12 | Scope creep | Plan: 17 M0 tickets (PLAN_1_0, "Tickets per milestone"). Labelled M0: 47. 12 created after #232, mostly fixes for breakages (#265 lockfile, #296, #312, #314 portrait leftovers), audits (#262, #306, #321) and CI tools (#304, #308) | New tickets go straight into the current milestone; nobody asks "can this wait?" | New tickets go to `Parking` unless they block the gate (R3) |
| 13 | Too much work at once | Plan limit: 3 tickets in progress. Peak: 14 PRs open at once (28 Nov 21:19 UTC) | The limit is written but not counted | `coord.py audit` counts open PRs per agent and flags more than the limit (R3) |
| 14 | Nightly failures | `night`: 8 failures out of 16 runs (28 to 29 Nov), all in the step `coord.py audit` (ledger rows or tickets not linked) | The ledger check runs only at night, so gaps are found hours later | Run the same audit inside every PR's `coord` job (R4) |
| 15 | CI churn | More than 1,000 Actions runs between 28 Nov 20:50 and 29 Nov 13:26 UTC. `coord`: 191 passed, 270 cancelled, 6 failed | `coord.yml` runs on every issue comment, open, close, label and edit, across all issues | Run `coord` only for PRs and `ticket` issues, and refresh the board on a timer (R4) |

### Technical problems (section C of the prompt)

- **Lockfiles broke the nightly for hours:** `bun.lock` was behind `package-lock.json` (#265, #266), then removed (#277).
- **Portrait leftovers after the landscape switch:** tests and CSS still assumed a tall screen (#296, #312, #314; M0_REVIEW lesson 1).
- **Android publish step failed once on `main`:** run 46232351217, 29 Nov. The next run passed.
- **Browser tier failed 3 times** on one branch (`t/219-landscape-smoke`) before it passed.
- **Map speed on the A56: unverified.** No frame rate number is on GitHub. Headless Chrome cannot measure it (M0_REVIEW lesson 8).
- **Save and resume drift:** quick CI now checks that save and resume give the same result (#284). On the phone: unverified.
- **Crashes:** none reported, but nothing collects them yet (CRASH1 #163 is in M3).
- **Licence lines:** `tools/assets_check.py` passes (3 items).

## 4. What worked (keep these)

1. **Branch protection with no bypass** ended direct commits after 27 Nov.
2. **The `coord` check** made "ticket + ledger line" automatic: 0 misses in 80 PRs.
3. **The seed-7 hash rule.** Every game-rule change said what changed and why (#30, #32, #268). This keeps saves and tests trustworthy.
4. **Emulator install test.** Every APK is installed and launched on an emulator before you get it (#246), so broken APKs don't reach your phone.
5. **Small PRs.** The median PR touched 3 files.
6. **Lessons written down the same day** (docs/M0_REVIEW.md, #337).
7. **Fast fixes.** The lockfile breakage was found and fixed within the day (#266, #277).

## 5. Numbers

| Measure | Value | Note |
|---|---|---|
| PRs opened 24 to 29 Nov | 121 (116 by agents, 5 by Dependabot) | |
| Merged / closed unmerged / still open | 107 / 10 / 4 | the 4 open are Dependabot |
| Merged per day (UTC) | 24 Nov 5, 25 Nov 8, 26 Nov 6, 27 Nov 11, 28 Nov 42, 29 Nov 35 | |
| Merged PRs touching `src/` (player-facing) | 37, about 6 a day | plan: 1.5 to 2 a day |
| Open to merge time | median 0.8 h, 90% under 32 h, longest 88 h | 60 merged in under 1 h, 34 in 1 to 24 h, 13 after more than a day |
| Time PRs waited for the owner | **unverified** | GitHub does not record when CI finished and the owner was free; open-to-merge is the closest number |
| PRs merged as one commit (proxy for "right first time") | Claude 32 of 42, AI Studio 6 of 10, Codex 2 of 16, unknown 8 of 39 | only a proxy: one agent may push in small steps by habit |
| Formal reviews | 0 of 107 | |
| Nightly runs passed | 8 of 16 | all 8 failures were bookkeeping |
| Actions runs in 17 h | over 1,000 | 270 `coord` runs cancelled |
| Hash changes | 3, all explained | |
| Ledger | 104 rows: 32 done, 18 partial, 9 missing, 43 unverified, 2 closed | |

## 6. Research: good practice compared with ours

- **Several AI agents on one repo.** The common advice is one branch and one separate working folder (git worktree) per agent and task, so agents never overwrite each other's files ([negiadventures](https://negiadventures.github.io/blog/git-worktrees-parallel-ai-agents.html), [Augment](https://augmentcode.com/guides/git-worktrees-parallel-ai-agent-execution)). Another write-up notes that running agents side by side is mainly a source-control and governance problem ([DZone](https://dzone.com/articles/two-ai-coding-agents)). *Ours:* we already do one branch per ticket, and CLAUDE.md asks for worktrees. Our collisions came from shared IDs (ledger numbers) and duplicate tickets, not from shared files. Fix: give out IDs from a tool, not by hand.
- **Limiting work in progress.** Kanban guides say that limiting work in progress shortens the time each item takes, shows bottlenecks early, and favours finishing work over starting new work ([Atlassian](https://www.atlassian.com/agile/kanban/wip-limits)). *Ours:* the limit is 3, but 14 PRs were open at the peak.
- **APK on every PR.** Common practice is to upload the debug APK as an artifact, then post its download link on the PR with a small script ([PR-Artifact-Comments](https://github.com/DaveAldon/PR-Artifact-Comments)); some projects tell testers to download it from the PR's Checks tab ([Home Assistant](https://developers.home-assistant.io/docs/android/tips/testing_pr_builds)). *Ours:* the artifact exists; the PR comment with the link is missing.
- **Cutting CI waste.** GitHub's concurrency setting with cancel-in-progress keeps only the latest run in a group ([GitHub](https://resources.github.com/learn/pathways/automation/advanced/advanced-workflow-configurations-in-github-actions)). Path filters skip heavy workflows on docs-only changes, but a plain path filter can break required checks unless a light job with the same name still reports ([skip-duplicate-actions](https://github.com/fkirc/skip-duplicate-actions), [setup-gmat](https://astro-tools.github.io/setup-gmat/recipes/skip-on-docs/)). *Ours:* `coord` runs on every comment and label, across all issues.
- **PixiJS on mid-range phones.** The official tips: only optimize when needed, keep the scene simple, and on weaker phones turn antialias off. Culling is off by default; it helps when the GPU is the limit and hurts when the CPU is. Use bitmap text for numbers that change often ([PixiJS](https://pixijs.com/8.x/guides/production/performance-tips), [PixiJS v8 tips](https://pixijs.com/8.x/guides/concepts/performance-tips.md)). *Ours:* we have no on-phone frame rate number, so we can't yet tell which of these matters.
- **Milestones, vertical slices, playtest gates.** A vertical slice proves a small part of the game is good enough to stand on its own, and that the team can produce content at the needed pace ([Stages of Game Development](https://rikukat.github.io/game-dev-foundry/StagesOfGameDevelopment.html)). Milestones also make good playtest days ([Unity Learn](https://learn.unity.com/course/game-development-in-a-nutshell/tutorial/production-and-post-release)). For simulation-heavy games, a "connected systems playable" can fit better than a classic slice ([Game Developer](https://www.gamedeveloper.com/production/building-simulations-part-4-the-connected-systems-playable)). *Ours:* M1 "Living map" is close to that idea. Each milestone should end with an owner play session that is written down.

## 7. Recommendations for M1 to M4

Ranked by benefit for the effort. "Who" is who does the work.

| # | Problem | Fix | Pros | Cons | Who | How we know it worked |
|---|---|---|---|---|---|---|
| R1 | Phone results are not recorded (#320) | A short "Phone check" issue form: APK build number, installs yes/no, map smooth yes/no, crash yes/no, minutes played, one free line. One per milestone gate | 2 minutes for the owner; M1's 30 fps and 0-drift gate becomes something we can check | One more form | Claude builds the form; owner fills it | Every gate has a filled form before the milestone closes |
| R2 | Plans change mid-milestone; dates don't fit the real pace | **Owner's rule (B75, ticket #346):** a milestone ends when its gate issue is fully ticked, not on a date. Dates become estimates. Plan changes are batched into the next gate issue unless the owner labels them `urgent` | Matches how work really went (M0 finished before its planned start date); fewer surprises for agents | Less pressure from deadlines; a gate can drag if nobody watches it | Claude (docs, gate issue template); owner ticks | Plan PRs merged while a gate is open: 0 without `urgent` |
| R3 | Too much in progress; scope creep | `coord.py audit` flags more than 3 open agent PRs and any new ticket added to the current milestone without `blocks-gate` | Fewer half-done PRs; the board shows what really matters | Agents may wait; urgent fixes need the label | Codex (tool), Claude (rules) | Peak open PRs ≤ 5; M1 tickets added after start ≤ 5 |
| R4 | Nightly fails on bookkeeping; CI churn | Run `coord.py audit` in each PR's `coord` job; trigger `coord` only on PRs and `ticket` issues; board refresh at most every 15 min | The night run shows game problems only; far fewer runs | A PR can fail for a gap someone else made | Codex | Nightly bookkeeping failures 0 per week; `coord` cancelled runs down by 80% |
| R5 | Unticked boxes and missing hash lines get merged | `coord pr-check` fails on any `- [ ]` or an empty hash line (n/a with a reason allowed) | Free, automatic | Agents must fill the template properly | Codex | 0 merged PRs with unticked boxes |
| R6 | No real reviews | Claude reviews each Codex and AI Studio PR as a GitHub review against the ticket's acceptance list; merge only after "Approve" | You can see who checked what; fewer follow-up "b" tickets (8 in this run) | Slower merges, one more step | Claude; owner merges | Every external PR has a review; "b" follow-ups fewer than 4 per milestone |
| R7 | Ledger status lags | A PR that names a row must state its status after merge; the nightly report lists `unverified` rows whose tickets are closed | The ledger tells the truth about what's built | A little more writing per PR | Codex (check), all agents | 0 rows `unverified` with all tickets closed |
| R8 | ID collisions and duplicate work | `ledger.py --add` assigns the next free ID itself and refuses if the branch is behind `main`; `coord` flags two open PRs for the same ticket | Ends the B69-type clash | Small tool change | Codex | 0 renumbered IDs in M1 |
| R9 | APK not linked on the PR | A step in `android.yml` posts or updates one comment on the PR with the APK link | Owner taps one link on the phone | Needs write permission for PR comments | Codex | Every `ui` PR has the comment |
| R10 | No frame rate number from the phone | A hidden test-build overlay showing fps and month time, with "copy report" to paste into the Phone check form | Turns "feels smooth" into a number for the 30 fps gate | Small UI work (test builds only, no effect on play) | Codex | M1 gate form has an fps value |

### Risks for M1 and their early warning signs

| Risk | Early warning |
|---|---|
| Daily clock (option B) is too slow: 4 ms per day budget (DAY9) | Stress tier ms per day trending above 3 ms on any seed |
| Moving armies make the map stutter | fps overlay below 40 on the A56 when 20 or more armies are on screen |
| Pan below 30 fps during play | First Phone check form after the armies PR shows "map smooth: no" |
| Resume drift returns with the daily clock | Quick CI save and resume check (#284) failing more than once a week |
| Owner becomes the bottleneck for phone tests | A gate form waiting more than 3 days |

### New or stronger automatic checks

- `coord` job: no unticked boxes; hash line filled; ledger status after merge; at most one open PR per ticket; at most 3 open agent PRs (warning).
- `coord.py audit`: plan files changed while a gate issue is open (needs `urgent`); M1 tickets created after the gate opened without `blocks-gate`.
- `android.yml`: comment with the APK link on PRs.
- `night`: list `unverified` ledger rows whose tickets are all closed.
- PR template: a "Ledger status after merge" line and an "Owner phone check needed? yes/no" line.

### Do M1's dates and scope still hold?

Under the owner's new rule (B75) the dates 14 Dec to 17 Jan become an estimate, not a deadline. The scope question remains: M1 has four hard items (daily clock, moving armies, 30 fps pan, 0 resume drift). At this run's pace, the code can land quickly; the risk is the phone test. Options (owner's call):

1. **Keep M1 as one milestone.** Simple; the gate only closes when all four pass. The risk: one hard item holds up everything.
2. **Split into M1a "Daily clock and exact resume" and M1b "Moving map".** Each has its own Phone check. Easier to see progress; adds one gate.
3. **Keep M1 but move railways drawing to M2.** Smaller M1; railways wait.

## 8. Owner decisions needed

- [ ] Write the three M0 phone results on #320 (installs, map go or no-go, one year without a crash) so M0 can close on the record.
- [ ] Accept, change or reject each of R1 to R10. Claude opens a ticket for each one you accept.
- [ ] Choose an M1 shape: option 1, 2 or 3 above.
- [ ] Confirm the B75 wording: "A milestone ends when its gate issue is fully ticked; dates are estimates; plan changes wait for the gate unless labelled `urgent`."
- [ ] Let Claude fix the two doc leftovers (MASTER_PLAN line 35 "Stages S0 to S8", STATUS.md in CLAUDE.md's plan list) in the B75 ticket.
