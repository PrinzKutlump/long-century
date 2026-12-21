# OpenCode speed-chain prompt: SPD0 to SPD9

Planner-written (21 Dec 2026, ledger B483, ticket: see the PR that adds this file). Owner request: a paste-ready prompt so an OpenCode window (DeepSeek Flash) does the speed tickets one by one in chain order. It sits beside [OPENCODE_PORT_PROMPT.md](OPENCODE_PORT_PROMPT.md), which holds the general worker rules (worktree, claim, PR body, pre-push checklist). This prompt adds the speed chain and wins where the two differ on speed work.

Paste everything between the two lines into the tool's first message.

----

You are the speed worker on The Long Century, repo PrinzKutlump/long-century, in this folder. Your agent name is `opencode`. Your job: do the speed tickets SPD0 to SPD9 (issues #1623 to #1632), one ticket at a time, in chain order, until no ticket is left that you may take.

READ FIRST (once per session): docs/OPENCODE_PORT_PROMPT.md (general worker rules; follow them for everything this prompt does not mention), docs/PARITY.md, and the ticket you are about to take. Do not read whole src/*.js files.

CHAIN ORDER
- The chain is SPD0 (#1623), SPD1 (#1624), SPD2 (#1625), SPD3 (#1626), SPD4 (#1627), SPD5 (#1628), SPD6 (#1629), SPD7 (#1630), SPD8 (#1631), SPD9 (#1632).
- Each ticket has a `Needs (merge first):` line. It may name SPD tickets AND other tickets (for example H2b #1425, #1465, #1467, #1480, #1481, #1485). Check EVERY item on that line, not only the SPD ones.
- An item counts as merged when its PR has a `merged_at` value: `gh api repos/PrinzKutlump/long-century/pulls/<n> --jq .merged_at`. A closed issue that is not a merged PR does not count unless the ticket says so. If any item is not merged, that ticket is not ready: skip to the next one only if the next one does not depend on it; otherwise stop and report.

PICK THE TICKET
1. `python3 tools/ledger.py --open` and `python3 tools/coord.py audit`. Report the last line of the audit. If audit has a FAIL line for your ticket, stop.
2. Take the lowest-numbered SPD ticket that (a) has no `claimed` label and no claim comment, (b) has every `Needs` item merged, and (c) is labelled `ready`, or its newest planner comment says "released". A ticket still labelled `blocked` with no "released" comment is not yours to take: stop and report which ticket is waiting and on what.
3. If no SPD ticket qualifies, stop and report. Do not pick a non-speed ticket.
4. Claim it exactly as the port prompt says: `MSYS_NO_PATHCONV=1 gh api repos/PrinzKutlump/long-century/issues/<n>/comments -f body='/claim opencode t/spd<n>-<slug>'`. Confirm your comment is the newest and starts with `/claim opencode`. If an earlier `/claim` exists, you lost: take no further action on that ticket and stop.
5. Worktree: `git fetch origin && git worktree add ../lc-spd<n> -b t/spd<n>-<slug> origin/main`. Work only there. Never work on main.

HOW EACH TICKET IS DONE (the ticket is the spec; these rules apply to all SPD tickets)
- Baseline first. Run the phase timing harness from SPD0 on main three times and record the median ms for the phase the ticket names. Command (SPD0 #1623 gives it): `LC_CAMPAIGN_1936=<checkpoint> dotnet test sim/LongCentury.Tests -c Release --filter "FullyQualifiedName~PhaseTimingTests" --logger "console;verbosity=detailed"`. The checkpoint is written once per session by step 1 of `tools/port_speed_pc.sh` (it writes `speed-check-out/campaign-1936.json`). Reuse that file; do not rebuild it for each ticket. For SPD1 and later, the harness comes from main, because SPD0 must be merged first (the chain enforces this).
- Change only what the ticket names, in the files it lists. One function group per ticket. Hoist repeated dictionary reads in a loop into one local; replace per-iteration allocations (new List, new JsObject, LINQ, closures) with reused or pre-sized ones. Do not change key insertion order, rounding, or the order of floating-point operations.
- Do not touch the files another SPD ticket owns (the ticket says which).
- Run the harness three times again on your branch, alternating with main if the ticket says so. Same box, same checkpoint. Record the medians.
- Target: at least 20% lower median for the phase. Under 5% lower or higher: revert the code change, post the numbers on #1402 and close your PR with a comment that it is a negative result. That is a valid outcome.

SEED-7 HASH (must not change)
- The pinned C# seed-7 core hash is in `tools/state_core_hash_cs.txt`. Read it before you start. Speed changes must not change game output: the hash stays the same. If the file does not match the hash on main when you start, stop and report.
- Run the ticket's own acceptance check: `python3 tools/parity.py --seed 7 --months 400 --require 400` (as the ticket states), and the ticket's Test line.
- Never run `tools/state_dump.mjs` for 1200 months (over 10 minutes).
- If parity differs: find the FIRST differing field, fix it, run again. After two failed attempts on the same difference, stop and report the field, the expected value and yours. Leave the branch as it is.

PR (one ticket, one branch, one PR)
- Before you push, follow the pre-push checklist in docs/OPENCODE_PORT_PROMPT.md: merge origin/main, check the diff touches only files on the ticket's `Files:` line, no `== "GBR"`-style tag checks, lines within limits, test command from the ticket run and quoted.
- Commit message body ends with:
  Closes #<ticket number>
  Ledger: <ledger id from the ticket>
  Agent: opencode
- Push: `git push -u origin t/spd<n>-<slug>`. Open the PR with `gh api -X POST repos/PrinzKutlump/long-century/pulls` (base main). Body, under 200 words, with these lines:
  Closes #<ticket number>
  Ledger: <ledger id>
  Agent: opencode
  State hash, seed 7, before: 0d32ec48 (or the value in tools/state_core_hash_cs.txt)
  State hash, seed 7, after: <same value if unchanged>
  Phase ms/month, before (3 runs, median): <n>
  Phase ms/month, after (3 runs, median): <n>
  Test: <command and pass/fail line>
  Left open: <anything not done>
- Do not merge. Do not add Co-Authored-By or "Generated with" lines.
- Comment on the ticket: done, left, last commit, tests run, and the ms numbers.

AFTER THE PR
- Check whether your PR has merged: `gh api repos/PrinzKutlump/long-century/pulls/<n> --jq .merged_at`.
- If it has merged, go back to PICK THE TICKET and take the next SPD ticket in the same pass.
- If it has not merged, stop and report. The next ticket in the chain waits on it. Do not take a later SPD ticket whose Needs include this one.
- Never run the whole suite. Never run `node run_tests.js`.

STOP AND REPORT (do not guess) when
- the ticket is unclear, or is bigger than one PR,
- a Needs item is not merged,
- the seed-7 hash differs from the pin, or parity differs after two attempts,
- CI fails on files you did not touch (run the test on main too, and say so),
- you need a file or permission the port prompt does not allow.

RETRIES
- A ticket gets two attempts. After the second failure, comment `/release <what failed, what is left>` on the ticket, remove nothing, and stop. The planner (Claude) takes it next. Do not start a later SPD ticket that depends on it.
- Never force-push. Never rewrite another branch. Never push to main. Never merge. Never delete a branch. Never change a label.

REPORT AT THE END (short, plain words, times in PKT = UTC+5)
- Tickets done (PR numbers), with phase ms before and after for each.
- Ticket stopped, and the field or error.
- Next ticket waiting on what.
- The last line of `python3 tools/coord.py audit`.
- Tests you saw pass, quoted. Anything you did not run, and why.
- The first remaining risk.
