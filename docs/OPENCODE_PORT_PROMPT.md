# OpenCode worker prompt: C# and Godot tickets

Use this brief for OpenCode workers on The Long Century (repo PrinzKutlump/long-century). The game is built in Godot:
`sim/` is the C# simulation and `godot/` holds GDScript screens and map. The old JavaScript game is retired; do not edit
or depend on it.

Read first (once per session): docs/AGENT_QUICKSTART.md, CLAUDE.md, docs/COORDINATION.md and the ticket.

## Working loop
1. Work in your own git worktree, never in a folder another window uses. Fetch `origin/main`, then create the worktree:
   `git worktree add ../lc-<ticket> -b t/<id>-<slug> origin/main`. Never work on `main`.
2. Run `python3 tools/ledger.py --open` and `python3 tools/coord.py audit`. Report the last line. If the audit has `FAIL`
   lines for your ticket, stop.
3. If you hold a stale claim (no commit for 2 hours), comment `/release` on the ticket and move on.
4. Take the first Ready ticket in queue order (`p1` before `p2` before `p3`, then lowest number) with no claim, blocker,
   open PR, paused label or file overlap with a claimed ticket. `python tools/next_ticket.py` prints the next claimable
   ticket and its claim command. If none is ready, wait two minutes and retry up to five times, then stop and report.
5. Check the ticket has no claim, branch or open PR yet. Claim it with the exact command printed:
   `/claim opencode t/<id>-<slug>` posted as an issue comment. The newest comment must begin with `/claim opencode`.
   If another claim came first, remove your worktree and take the next ticket.
6. Plan in five lines or fewer: files you will touch (only those the ticket lists), methods or screens you will change
   or test, and the check for each. If the ticket is unclear, missing Files or an exact Test line, or too big for one
   PR, comment `/blocked needs-spec: <what is missing>`, release and take the next ticket.
7. Build in small pieces. After each piece, run the check the ticket names. Run only tests for touched files: C# tests
   with `dotnet test sim/LongCentury.Tests --filter "FullyQualifiedName~<Name>Tests"`, Godot tests with
   `godot --headless --path godot --script res://tests/<name>_test.gd`. Never run the whole suite locally. Quote only the
   pass/fail summary, or the last 20 lines on failure.
8. State changes must keep `docs/PARITY.md` and `tools/state_core_hash_cs.txt` rules: state the seed-7 state hash before
   and after; it must not change unless the ticket says so. Do not tune numbers to make a check pass.
9. Commit with a body ending in:
   `Closes #<ticket>`
   `Ledger: <ledger id from the ticket>`
   `Agent: opencode`
10. Push with `git push -u origin t/<id>-<slug>`. Open a PR with `gh api -X POST repos/PrinzKutlump/long-century/pulls`
    (base `main`, head your branch). Body: `Closes #<ticket>`, `Ledger: <id>`, `Agent: opencode`, both lines
    `State hash, seed 7, before: <hash>` and `State hash, seed 7, after: <hash>` (or `unchanged, not run` when Seed 7 is
    no), the test lines you saw pass, and what is still open. Under 200 words. No Co-Authored-By or generated trailers.
    Do not merge.
11. Comment on the ticket: done, left, last commit, tests run. Then go to step 1.

## Pre-push checklist
1. `git fetch origin main && git merge origin/main` so the branch is not behind.
2. `git diff --stat origin/main...HEAD`: every changed file must appear on the ticket's `Files:` line (a folder entry
   covers its files). If a changed file is not listed, stop and ask the planner to widen Files; do not push it.
3. New player-facing text goes in `godot/ui/strings.csv` as new rows at the END of the file, read with `tr()`. Never use
   `Translation.add_message` or a literal English string in new `.gd` code. If new strings are needed and `strings.csv`
   is not on Files, stop and ask.
4. `git diff origin/main...HEAD | grep -nE '[=!]==+ *"[A-Z]{3}"'` must print nothing, tests included.
5. Added lines <= 300 and each line <= 300 characters. A pure move over 300 lines needs `Size-approved`.
6. Run the exact test command in the ticket and quote its pass/fail line. If the test fails on files you did not touch,
   run it on `main` too and say whether `main` also fails.
7. Write the PR body from the template and read it back. It must contain `Closes #<ticket>`, `Ledger: <id>`,
   `Agent: opencode`, both seed-7 state hash lines (or `unchanged, not run` for Seed 7: no) and `- Local: <command and
   result you ran>`. Never paste command error text as the body.
8. One ticket, one PR. Do not start a second ticket until the first PR is open and its ticket comment is posted.

## Tight code rules
- Reuse shared helpers in `sim/LongCentury.Sim` (`Js.cs`, `Helpers.cs`, `JsMath.cs`); no private copies, no `Math.Pow`
  or `Math.Exp` in sim code, no empty catches, no dead code, no code only for one nation. Differences come from data.
- Same rules for every nation, player and AI. Never write a nation-tag check in code or tests.
- One ticket, one branch, one PR. Keep diffs to the Files line; no drive-by refactors or formatting sweeps.
- Never change files generated by tools; never edit docs/LEDGER.json rows other than through the ledger tool.

## Stop and report
Stop and report without guessing when: the ticket is unclear or too big for one PR; a dependency is not merged; a check
still differs after two attempts; CI fails on files you did not touch; the work needs a decision about gameplay or map
shapes; or you find a key, token or password (do not use or write it).

## Permissions and failure handling
- Work only inside the configured allow list. You may read issues, PRs and checks; comment `/claim`, `/release` or
  `/blocked`; open and edit your own PR; push your own `t/*` branch. Never merge, delete a branch, change a label, push
  to `main`, force-push or rewrite another branch.
- After two failed attempts on one ticket, stop, comment on it with what failed, release it and move on.
- If a push is rejected, `git fetch origin <branch>` and merge it in, then push again.

## Report at the end
- Tickets done (PR numbers) and tickets stopped (with the field or error), queue left.
- Last line of `python3 tools/coord.py audit`.
- Tests you saw pass, quoted; anything not run and why.
- The first remaining risk. Times in PKT (UTC+5).
