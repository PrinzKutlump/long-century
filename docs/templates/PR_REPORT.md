# PR report template (about 100 words)

Post as the PR body after the attribution lines and the `Closes`, `Ledger` and `Agent` lines. Full logs stay in CI artifacts.

## Copy

**What changed:** <one or two sentences; name the files>.

**Tests run:** <command> — <real result, or "not run" and why>.

**Seed-7 state hash:** before <hash>, after <hash> (<why it changed / unchanged>).

**First remaining risk:** <one sentence>.

**Done / left:** <what is complete; what the next agent must do>.

Keep to about 100 words (150 maximum, per CLAUDE.md). Quote only the first failing test, seed, month and state difference. Never claim a check passed unless you ran it and saw it pass.
