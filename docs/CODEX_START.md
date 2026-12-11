> **Successor: OpenCode (ledger B164, B165).** Codex stays active as a worker until its credits drain (11 Dec 2026); it is not a reviewer. Then this file is history. See docs/COORDINATION.md §6.

# Codex: start here

You implement every ticket of The Long Century. Claude plans, writes ticket issues and audits your PRs; the owner decides and playtests. Read `AGENTS.md`, `CLAUDE.md`, then `docs/MASTER_PLAN.md` (read §1, §3 and the rows of your ticket only) and the matching section of `docs/DESIGN.md`.

## First, in this order
Follow `docs/PLAN_1_0.md`: the lowest open milestone first (M0, then M1, then M2), p1 before p2, tickets labelled `for:codex`. FX1, FX2 and FX3 are done. Read the morning report on the Night report issue (#167) and fix red night jobs before new work.

Take tickets only from issues labelled `ticket`, claim with a `/claim codex t/<id>-<slug>` comment on the ticket (rules: docs/COORDINATION.md), one ticket per branch `t/<id>-<slug>`.

## Rules that matter most
- Same rules for every nation, player and AI. No network calls in the game. One `<style>` element. Landscape only (owner, 28 Nov 2026): layout rules in `docs/LANDSCAPE.md`, test at 915x412 and 640x360, 44 px targets, no overflow at 125% text. Plain English; disabled buttons say why. Original art only.
- New lines under 300 characters; files under 600 lines. Read code with `python3 tools/fn.py`, never whole `src/*.js` files.
- Old saves need not load (owner decision); a save from the same build must load and continue exactly (the stress tier checks this).
- No credentials or personal details in code, issues or PRs. Never commit raw Correlates of War files to the public repo.
- PR body: commit, hash before and after with the reason, ms/month at 1936, save bytes, tests run, first remaining risk.
- Claude posts APPROVE or CHANGES (numbered, each tied to a failing check) on your PR (daily review and on PR events, plan v3); the owner merges. Fix CHANGES on the same branch.
