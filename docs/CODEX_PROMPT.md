> **Successor: OpenCode (ledger B164, B166).** Codex stays active as a worker until its credits drain (11 Dec 2026); it is not a reviewer. Then this file is history. See docs/COORDINATION.md §6.

# Standing prompt for Codex on Godot port tickets

Owner-approved (6 Dec 2026, coordinator thread "Save agent prompts in the repo"). Read with [AGENT_QUICKSTART.md](AGENT_QUICKSTART.md), [CLAUDE.md](../CLAUDE.md), [COORDINATION.md](COORDINATION.md) and [PARITY.md](PARITY.md). Companion brief for Claude: [CLAUDE_PROMPT.md](CLAUDE_PROMPT.md).

Scope (updated 11 Dec 2026, ticket #1038): Codex reads AGENT_QUICKSTART, CLAUDE.md, COORDINATION, PARITY and only its ticket. Current Codex queue, in order, one PR at a time: #1019 (GD14d), #1020 (GD14e), #1021 (GD14f), #1022 (GD14g), then #747 (GD14 part 1: panic events, Gold Standard, New Deal), then #1044 (GD14 part 2: five political decisions, after #747 merges), #1054 (GD15a), then #1078 (GD15b-1, Punjab), then #1079 (GD15b-3, Wichale and Brazil) and #1080 (GD15b-4, Siam and Pacific), then #1056 (GD15c). #1081 (GD15b-2, Bombay and depot) is held until #1063 (GD16a) merges; it does not gate #1056 onward, #1057 (GD15d), #1058 (GD15e), #1059 (GD15f, closes #748), then #1063 (GD16a, build.js) and #1064 (GD16b, ai.js and campaign.js), which replace #749 (split by the planner, 11 Dec 2026). #748 is the parent; take its parts in order, one PR at a time, and do not claim the next part until the previous one has merged. Start #1019 only after PR #1035 (#1018, GD14c, DeepSeek) has merged. Each ticket must be merged before the next one is claimed. Never ask the owner about splits or routine blockers: if a ticket looks too big, comment `/blocked <reason>` on it and the planner splits it. Ask the owner only about how the game plays, irreversible steps or phone tests. Whichever worker is free takes GD17a-c (#996 to #998) after #749 merges. DeepSeek keeps the other queue in docs/DEEPSEEK_PORT_PROMPT.md. Earlier GD11 to GD27 ordering is history.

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
