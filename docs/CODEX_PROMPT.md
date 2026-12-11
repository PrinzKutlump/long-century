> **Successor: OpenCode (ledger B164, B166).** Codex stays active as a worker until its credits drain (11 Dec 2026); it is not a reviewer. Then this file is history. See docs/COORDINATION.md §6.

# Standing prompt for Codex on Godot port tickets

Owner-approved (6 Dec 2026, coordinator thread "Save agent prompts in the repo"). Read with [AGENT_QUICKSTART.md](AGENT_QUICKSTART.md), [CLAUDE.md](../CLAUDE.md), [COORDINATION.md](COORDINATION.md) and [PARITY.md](PARITY.md). Companion brief for Claude: [CLAUDE_PROMPT.md](CLAUDE_PROMPT.md).

Scope (updated 11 Dec 2026, planner ticket #1086): Codex works ONLY the Godot port queue below, in order. Read AGENT_QUICKSTART, CLAUDE.md, COORDINATION, PARITY and only your ticket.

### Queue (status 11 Dec 2026; check GitHub before you claim: a closed or merged ticket is never redone)

| Order | Ticket | Ledger | Needs merged first | Status |
|---|---|---|---|---|
| 1 | #1078 GD15b-1 Punjab (Lahore Settlement, Revenue and Sovereignty; regional.js 41-52) | B191 | #1054 (done) | PR #1084 open; fix coord (see below), then owner merges |
| 2 | #1079 GD15b-3 Wichale and Brazil (regional.js 59-82) | B193 | #1078 (same file) | next after #1084 merges |
| 3 | #1080 GD15b-4 Siam and Pacific (regional.js 83-125) | B194 | #1079 | after #1079 |
| 4 | #1056 GD15c regional dispatches batch 3 and event overrides | B173 | #1080 | after #1080 |
| 5 | #1057 GD15d July Crisis outbreak | B174 | #1056 | after #1056 |
| 6 | #1058 GD15e | B175 | #1057 | after #1057 |
| 7 | #1059 GD15f (closes #748) | B176 | #1058 | after #1058 |
| 8 | #1063 GD16a build.js to Buildings.cs | | GD15 chain (#1059) | after #1059 |
| 9 | #1081 GD15b-2 Bombay, depot and Independent Finances (regional.js 19-40, 53-58) | B192 | #1063 (construction port) | only after #1063 merges |
| 10 | #1064 GD16b ai.js and campaign.js (replaces #749) | B178 | GD16a (#1063) | after #1063 and #1081 |
| 11 | #996 to #998 GD17a-c | | #749 merged | after #1064 |

Rules for every run:
1. Before you claim, check the ticket's "Dependencies" line on GitHub. A ticket runs only when every dependency is merged to main. Never claim a ticket whose dependency is open.
2. **While your PR waits for the owner's merge, do not sit idle and do not reply with status only.** Look at the next row. If its dependencies are all merged, claim it and start it. If the next row depends on your open PR (for example #1079 after #1078), post one checkpoint comment on that ticket with "waiting on PR #<n> merge", then stop. The owner or planner merges the PR and pastes the resume line.
3. **Keep the branch current.** If `coord` fails on your PR with "ledger row removed or weakened", the branch is behind main. Run `git fetch origin main && git merge --no-edit origin/main`, push, and check that `coord` is green. Do not force-push. Do not edit ledger rows you did not change.
4. A PR is "done" for the queue once it is open with CI green, the ticket has a checkpoint comment (done, next, last commit, tests run), and the PR body has `Closes #<ticket>`, `Ledger: <row>`, `Agent: codex`. Then move to rule 2.
5. If the ticket is too big, write `/blocked <reason>`. The planner splits it. Do not ask the owner about splits or routine blockers.
6. Session limit: if your session ends before the queue is finished, the owner restarts you with the resume line at the bottom of this file. The repo cannot restart a Codex session by itself.

## Resume rule (owner, 7 Dec 2026, ledger B152)

The owner's messages are instructions, not status checks. A message such as "go", "continue", "status" or "codex stops again" means: **keep implementing your claimed ticket** until one of these happens:
1. a draft PR is open for it, or
2. a blocker is written on the ticket with `/blocked <reason>`.

Do not reply with a status and stop. Answer in one line, then keep working.

Each run:
1. Start from the ticket's last checkpoint comment and the branch's last commit, not from memory.
2. Push WIP commits to your `t/` branch after each step. Open a **draft PR** as soon as the first step builds, with `Closes #<ticket>`, `Ledger: <row>` and `Agent: codex`.
3. Keep each slice small enough to finish in one run. If the ticket has more than one slice, do the first one, then write the split on the ticket. Do not start a slice you cannot finish.
4. Post a checkpoint comment on the ticket every time you finish a step: **done**, **next step**, **last commit** (short hash), **tests run** (names and results).
5. If you must stop, post `/release <done, left, last commit, tests run>` first.

Owner resume paste for any ticket (one line for the owner to send):
`Resume ticket #<N> on branch t/<id>-<slug>: read the last checkpoint comment and the branch, keep implementing, and open or update the draft PR. Do not reply with status only.`

Process:
1. Check for an existing claim, branch or PR on the ticket. If one exists, stop and report.
2. Claim with `/claim codex t/<id>-<slug>` on the ticket. Never push to main. Never claim a ticket labelled `paused:port-first` (owner freeze, 11 Dec 2026).
3. Touch only the ticket's files.
4. Port one function at a time and check with `tools/parity.py --step` at seed 7 and whole months. Copy JS rounding and Math.pow via the existing sim/ helpers.
5. Never change the JS or the answer key.
6. Run only the touched tests plus the C# sim tests.
7. Open one PR with `Closes #<ticket>`, `Ledger: <row>` and `Agent: codex` lines, under 200 words. Do not merge: Claude reviews, the owner merges.

Standards:
- No rule changes, features or refactors outside the ticket.
- Same rules for every nation.
- No guessed numbers.

Token rules:
- No large dumps or logs.
- Read only the JS function being ported, using grep and line ranges. Do not re-read.
- If a ticket is oversized, write a split proposal instead of starting it.

Stop and comment on the ticket when:
- parity differs after two attempts,
- a dependency is unmerged,
- CI fails outside its files,
- or the coordination audit has a gap it did not cause.

End every ticket with one comment: done, left, last commit, tests run.
