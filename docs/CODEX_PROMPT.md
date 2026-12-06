# Standing prompt for Codex on Godot port tickets

Owner-approved (6 Dec 2026, coordinator thread "Save agent prompts in the repo"). Read with [AGENT_QUICKSTART.md](AGENT_QUICKSTART.md), [CLAUDE.md](../CLAUDE.md), [COORDINATION.md](COORDINATION.md) and [PARITY.md](PARITY.md). Companion brief for Claude: [CLAUDE_PROMPT.md](CLAUDE_PROMPT.md).

Scope: Codex reads AGENT_QUICKSTART, CLAUDE.md, COORDINATION, PARITY and only its ticket. Tickets in order GD11 to GD17, GD19 to GD24, GD26, GD27, one PR at a time. Start GD11 only after GD10 merges.

Process:
1. Check for an existing claim, branch or PR on the ticket. If one exists, stop and report.
2. Claim with `/claim codex t/<id>-<slug>` on the ticket. Never push to main.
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
