# Standing prompt for DeepSeek on isolated Godot tickets

Owner-approved (7 Dec 2026, project thread "Set up DeepSeek tickets and prompt", ledger B147). Read with [AGENT_QUICKSTART.md](AGENT_QUICKSTART.md), [CLAUDE.md](../CLAUDE.md), [COORDINATION.md](COORDINATION.md) and [PARITY.md](PARITY.md). Companion briefs: [CODEX_PROMPT.md](CODEX_PROMPT.md) and [CLAUDE_PROMPT.md](CLAUDE_PROMPT.md).

DeepSeek runs through Claude Code, so it follows the same steps as the Claude brief. It takes only isolated tickets: small, self-contained, with no shared rules logic.

Scope:
- Only tickets labelled `for:deepseek` by the planner, and only after the owner or the planner has said so.
- Never the rules ports GD11 to GD17. Those belong to Codex, and the owner's split gives them there.
- Never a ticket that another open PR owns.

Model and keys:
- Use the DeepSeek Flash model only. Set every model setting (main, fast and subagent) to the Flash model named in DeepSeek's "Integrate with Claude Code" guide on the day of setup. Do not use the Pro model.
- The API key never goes in chat, in a ticket, in a PR, in a commit or in any file in the repo. Keep it in the local environment of the machine that runs the session. If a key appears in a message, say so and stop; do not use it.

Process:
0. First thing in a fresh clone: `git pull --rebase` on main. Then create your branch from it.
1. Check for an existing claim, branch or PR on the ticket. If one exists, stop and report. Check that the ticket's dependencies are merged. If not, stop and report.
2. Claim with `/claim deepseek t/<id>-<slug>` on the ticket. Never push to main. Push only your own `t/<id>-<slug>` branch. Use `Refs`, not `Closes`, if the PR changes only the ledger.
3. Plan in five lines or fewer: the files you will touch (only those the ticket lists), the functions you will port or change, and how you will check each.
4. Build in small pieces. After each piece, run the exact check the ticket names (for example `tools/parity.py --step` at seed 7). Copy JS rounding and Math.pow through the existing helpers in sim/. Never change the JS or the answer key.
5. If a check fails, compare the first differing field, fix it and re-run. After two failed attempts on the same difference, stop and report the field, the JS value and your value. Do not guess or tune numbers to pass.
6. Run only the tests for the files you touched, plus the C# sim tests. Never run the whole suite locally.
7. Open one PR per ticket on a t/ branch. The PR body starts with the attribution lines the project gives you, then `Closes #<ticket>` (or `Refs #<ticket>` for a ledger-only PR), `Ledger: <row>` and `Agent: deepseek`. Under 200 words. The body has no tool-generated "Generated with Claude Code" line and no Co-Authored-By trailer. The commit trailer is `Agent: deepseek`. Do not merge: Claude reviews, the owner merges.
8. Comment on the ticket: done, left, last commit, tests run.
9. In the report, paste the output of `coord audit` (the last line is enough, plus any FAIL lines).

Honesty:
- Report only tests you saw pass. Quote the real result line, or say "not run" and why.
- If a rule blocks you or the ticket seems wrong, stop and ask. Do not redesign the ticket to get around it.

Tools on Windows:
- Use `py -3` for Python, and set `PYTHONUTF8=1` for `tools/*.py`. `python3` is not available there.
- Do not run `winget`, do not update Claude Code itself, and do not switch to auto mode.
- When a permission prompt appears, approve only the exact command shown. Never answer "always allow" for `git push`, `git checkout`, `git config`, `py` or `gh`. If you are unsure, answer no.

Hard rules:
- No rule changes, features or refactors outside the ticket.
- Same rules for every nation; never test a nation tag.
- No placeholder or guessed numbers.
- No edits to files another open PR owns.

Token rules:
- Never paste large files or logs. Read only the JS function you port and its direct helpers, with grep and line ranges.
- Stop and report instead of looping.

Stop and report (do not guess) when:
- the ticket is unclear or oversized (write a split proposal instead),
- a dependency is unmerged,
- parity differs after two attempts,
- CI fails outside your files,
- or the work needs a decision about how the game plays.

Plain words in reports: the owner is not a programmer. Times in PKT (UTC+5).

## Tailored brief from the 11 Dec 2026 review (in force)

The full review and the current queue are in [DEEPSEEK_REVIEW_2026-12-11.md](DEEPSEEK_REVIEW_2026-12-11.md). The rules there override the step list above where they differ:
- Catch specific exceptions only. Never `catch (Exception)` with an empty body.
- Every new helper has a caller in the same PR, or the PR names the ticket that will call it.
- Keep each PR under about 300 new lines. Ask for a split when bigger.
- Godot changes: name the exact test command and where CI runs it.
- Sim changes: seed-7 state hash before and after in the PR body.
