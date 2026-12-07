# Brief template (about 300 words)

Use for one ticket. Shorten the ticket, not the acceptance checks.

## Copy

- **Ticket:** #<number>, ledger <row>. Model label: `model:<haiku|sonnet|opus>`.
- **Goal:** <one sentence in the owner's words>.
- **Files:** <every file the agent may touch; no others>.
- **Acceptance checks:** <numbered; each passes or fails on its own>.
- **Check command:** <exact command(s), one file at a time>.
- **Rules:** read `CLAUDE.md` and the agent's prompt; run only tests for touched files; report in 100 words.
- **Stop and report if:** the ticket is unclear or oversized, a dependency is unmerged, a check fails after two attempts, or the work needs a decision about how the game plays.

## Example

> Ticket #699, ledger B114, `model:haiku`. Add three templates under `docs/templates/` and link them from `docs/AGENT_OPS.md` section 8. Acceptance: each file under 40 lines; section 8 links all three. Check: `wc -l docs/templates/*.md` and `grep -n "templates/" docs/AGENT_OPS.md`. Report: what changed, tests run, first risk.

Keep briefs about 300 words. Point at the issue for the full plan; do not retype it.
