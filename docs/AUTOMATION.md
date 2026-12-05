# Automation and agent routing

Status: 1 Dec 2026 (plan v3.1, ledger B88). Rules: `CLAUDE.md`, `docs/COORDINATION.md`. This file is a guide, not a rule list; the plan and `CLAUDE.md` win where they differ.

## A. Recommended: run the pipeline on GitHub, not on a home machine
The owner merges from a phone and is not a programmer, so the pipeline should live where the repo already lives:
1. **Claude Code GitHub Action** (`anthropics/claude-code-action`): a `/claim claude …` comment or a `ready` label starts a run in CI, on its own `t/` branch, and opens the PR. No local terminal, no worktree juggling.
2. **Codex cloud tasks** for the interface lane, started from the ticket issue the same way.
3. **Required checks on `main`**: `coord` (Closes and Ledger lines), quick tier, century with `tools/check_century.py` (both hashes), `ui_sweep.py` for PRs labelled `ui`, `ledger.py --check`. A PR cannot merge red; the owner only taps Merge.
4. **GitHub merge queue** so two green PRs that conflict on `tools/state_hash.txt` are re-tested in order instead of both merging.
5. **A scheduled Claude task** (already planned as "Long Century plan review") for triage, PR audits and the board, once a day.

## B. Local setup, if the owner also wants it

DeepSeek is **not adopted** (owner, 1 Dec 2026): roles stay as in ledger B21. The notes below are kept for a later review if token limits slow the work.
- DeepSeek's Anthropic-compatible endpoint is real (`https://api.deepseek.com/anthropic`). Copy model names from DeepSeek's "Integrate with Claude Code" guide on the day of setup: names in an earlier draft do not match DeepSeek's model list (which says `deepseek-v4-flash`, `deepseek-v4-pro`). Do not rely on prices quoted in drafts.
- Keep the key in `~/.config/long-century/` with mode 600, never in the repo or an env file inside it.
- The Codex plugin commands are: `/plugin marketplace add openai/codex-plugin-cc`, `/plugin install codex@openai-codex`, then `/codex:adversarial-review` (read-only, uses the ChatGPT quota).

## C. `tools/run_ticket.sh`, corrected

```bash
#!/usr/bin/env bash
# Usage: tools/run_ticket.sh <issue-number> <slug> <pro|codex>
set -euo pipefail
ISSUE="$1"; SLUG="$2"; BACKEND="${3:-pro}"
REPO=PrinzKutlump/long-century; BR="t/${SLUG}"; WT="../lc-${SLUG}"
git fetch -q --depth=50 origin main
git worktree add "$WT" -b "$BR" origin/main          # own folder; never switch branches in a shared one
cd "$WT"
gh issue comment "$ISSUE" --repo "$REPO" --body "/claim ${BACKEND} ${BR}"
PROMPT="Read CLAUDE.md. Implement issue #${ISSUE} only, within its lane and acceptance checks. No TODO stubs, no placeholders. State stateHash and stateCoreHash before and after."
case "$BACKEND" in
  pro)   claude -p "$PROMPT" --max-turns 60 --allowedTools "Bash,Edit,Write,Read,Glob,Grep" ;;
  codex) codex exec "$PROMPT" ;;
esac
npm ci --silent && npx vite build >/dev/null
node century.js 7 SWI --quiet && python3 tools/check_century.py
while read -r t; do [ -n "$t" ] && node "$t"; done < tests-quick.txt   # quick tier; run_tests.js is CI only
python3 tools/ledger.py --check
if git diff --name-only origin/main | grep -q '^src/ui\|\.css$'; then python3 tools/stress/ui_sweep.py; fi
codex exec "Review the diff against origin/main for issue #${ISSUE}: rules 1-18 of docs/MASTER_PLAN.md, hash, conservation, finite numbers, 44 px targets." > "/tmp/review-${SLUG}.md"
git push -u origin "$BR"
gh pr create --repo "$REPO" --fill --body "Closes #${ISSUE}"$'\n'"Ledger: <id>"   # agent fills Ledger id and the template
```

Check the `tests-quick.txt` format before first use (one test file per line is assumed).

## D. Routing, refined

| Work | Best tool | Why |
|---|---|---|
| Engine design and hard bugs (FX1–FX3, DAY1–DAY9, AND7, AI1) | Claude Code (Pro), then `/codex:adversarial-review` | Determinism and hash reasoning; a second model reviews the diff |
| File splits (PL3a/b, PL4) | **A script**, not a model: `tools/split.py` moves whole functions (found with `tools/fn.py`) into new files, appends them to `engine-files.json` in the same order, and checks both hashes | The engine is one ordered global scope, so a split is mechanical; a script is exact, free and repeatable. A model reviews the script once. |
| Data moves (WD1, NF1: province literals and tag checks to tables) | Script plus model review | Same reason; hash must not move |
| Interface sweeps (FX6, UI11, UIR1) | Codex in its own worktree, gated by `ui_sweep.py` | Parallel lane |
| Bulk JSON (AIS2 templates, NF packs, GW2) | A standalone script calling a model in JSON mode (Gemini through AI Studio by default), then a schema test and a human read of a 10% sample | Cheap volume; the sample catches tone and history errors a schema cannot |
| Historical data (AIS1, WD2–WD5, HP1) | Gemini Deep Research for sources; numbers checked by `tools/test_ais1_research.mjs` and against Maddison/HYDE | Every figure needs a source link; raw COW files never enter the repo |

## E. Gemini automatic review (GEM1 #638, ledger B103)
`.github/workflows/gemini-review.yml` asks Gemini to review each pull request from this repository when it opens, against CLAUDE.md, AGENTS.md and GEMINI.md, and posts one comment. The review is advisory: Claude's review and the owner's merge still decide.
- Safety: the pull request's code is never checked out or run; Gemini gets no tools and no GitHub token; fork pull requests are ignored; the action is pinned to a commit that includes the fix for CVE-2026-85259 (the floating `v0` tag does not).
- Owner step (once): make a free key at aistudio.google.com (Get API key), then in GitHub: Settings → Secrets and variables → Actions → New repository secret, name `GEMINI_API_KEY`. Never paste the key in a chat or an issue. Until the secret exists the workflow skips itself.
