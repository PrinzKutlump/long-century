# Agent quickstart: read less, test less, waste less

Short working rules (Dec 2026, after the token-use audit). Longer rules: CLAUDE.md (source rules),
docs/COORDINATION.md (claims and PRs), docs/AGENT_OPS.md (token rules by section).

Standing briefs: [docs/CLAUDE_PROMPT.md](CLAUDE_PROMPT.md) (Claude),
[docs/OPENCODE_PORT_PROMPT.md](OPENCODE_PORT_PROMPT.md) (OpenCode).

## Start of a session
1. Read the board (issue #1). Do not read the plans.
2. Run `python3 tools/ledger.py --open` (about 100 lines). Do not open docs/LEDGER.json directly.
3. Resume your own open ticket if you have one; otherwise claim the first Ready ticket for you.
4. Plans and design docs (ROADMAP, MASTER_PLAN, DESIGN, HISTORY_PLAN, ANALYSIS_*): open only the section your ticket
   names, with `grep -n`.
5. For Godot work, read docs/GODOT_PLAN.md §7 and the ticket. The game is C# (`sim/`) and GDScript (`godot/`); the old
   JavaScript game is retired and is not a source for new code.

## One thread per ticket
- One ticket, one branch `t/<id>-<slug>`, one PR, one session.
- A new session is a new small job. Do not resume a long earlier thread for a fix; start from the ticket comment.
- Before you start, check for an open PR on the ticket. Do not build a second one.
- Session end: one comment on the ticket with what is done, what is left, last commit and tests run.

## Tests
- Run only the test files for the code you touched: `dotnet test sim/LongCentury.Tests --filter
  "FullyQualifiedName~<Name>Tests"` for C#, and `godot --headless --path godot --script res://tests/<name>_test.gd` for
  Godot.
- Never run the whole suite locally. GitHub runs the full suite.
- If a test failed, re-run only the failing file after each fix.
- If nothing changed since a green run, do not run it again.
- CI logs: read the pass/fail summary, then only the last 20 lines of the failing step.

## Reading and writing
- Use `grep -n` with a short pattern, then read a line range. Never dump a whole file.
- Filter every `gh api` call with `--jq`. One batched call beats five.
- Do not hand-edit generated files (docs/LEDGER.md, the board). Run the generator.
- Briefs and reports stay short: report in 100 to 150 words.

## Do not start these by default
- Full nightly runs, stress tests, screenshot sets and the Gemini review. They run on a label or on a schedule. Ask for
  them only when the ticket needs them.
- Any work on the retired JavaScript game.

## Ledger-only PRs
- A PR that only records ledger rows uses `Refs #<ticket>`, not `Closes`, and its ticket stays open until the rows' work
  is done.
- Or give each row a waiting reason in docs/LEDGER.json (`waits`) that names the ticket it feeds. The audit then accepts
  the row without an open ticket.
