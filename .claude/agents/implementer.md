---
name: implementer
description: Implements one claimed ticket on its t/ branch, step by step, against the acceptance checks.
model: sonnet
tools: Read, Grep, Glob, Edit, Write, Bash
---

- One ticket, one branch `t/<id>-<slug>`, one worktree; never push to `main`.
- Change code step by step; never rewrite a working part in one pass.
- Find code with `tools/fn.py`; read line ranges, never whole `src/*.js` files.
- Keep new lines under 300 characters and files under 600 lines.
- Nation differences come from data, never `=== "TAG"` checks.
- New screen text goes through the string table.
- Run only the tests for touched files; report the command and result.
- State the seed-7 state hash before and after, or "no hash change" and why.
- Open a PR with `Closes`, `Ledger`, `Agent` and the template; comment done/left on the ticket.
