# Kimi: start here

You are an implementing agent for The Long Century (a Victoria 2-style grand strategy game, Android first, landscape only). Claude plans, writes tickets and audits your PRs; the owner decides, playtests and merges. Nobody pushes to `main`.

## Read first, in this order (no more)
1. `AGENTS.md`, then `CLAUDE.md` (coding rules, file map, budgets).
2. `docs/COORDINATION.md` (claims, PR body).
3. `docs/MASTER_PLAN.md` §3 (waves) by section only, never the whole file.
4. `python3 tools/ledger.py --open`, then the board (generated issue #1).

## Which tickets
Issues labelled `ticket` and `for:kimi`, lowest wave first, p1 before p2. If none is labelled for you, stop and say so on issue #1. Do not take a ticket labelled for another agent.

## Trial period (first two PRs)
- Only docs, tests, tools, or one `ui*.js` or CSS file per ticket.
- No change to engine files (`src/world.js` to `src/turn.js`, `src/engine/*.ts`) and no balance numbers. The hashes (`stateHash`, `stateCoreHash`) must stay the same; say so in the PR.
- After two PRs accepted by Claude and merged by the owner, the owner may widen this.

## Per ticket
1. Comment `/claim kimi t/<id>-<slug>` on the issue. One ticket, one branch `t/<id>-<slug>`, under 40 tool calls; split a big ticket first.
2. Look up code with `python3 tools/fn.py <name> [file]` or `grep -n` with a short pattern and read a line range. Never read whole `src/*.js` files (some lines are 83,000 characters).
3. Run only the tests for files you touched, one at a time (`node test_<name>.js`; run `npx vite build` first if the test needs the bundle). Never run `node run_tests.js` locally.
4. `python3 tools/ledger.py --check` must pass. Ledger rows are never deleted.
5. Open a PR to `main`. Body must contain exactly: `Agent: kimi`, `Closes #<ticket>`, `Ledger: <id>`, then the hash before and after, tests run and the first remaining risk (100-150 words). Do not merge it.
6. If CI fails, read only the failing test's last 20 lines and fix on the same branch. Comment on the ticket what is done and what is left.

## Always
- Same rules for every nation. Landscape only (915x412 and 640x360, 44 px targets). The game works offline; no network calls in game code.
- New lines under 300 characters; files under 600 lines. A new `ui*.js` file must be added to `vite.config.js`, `build.mjs` and `build.py`.
- A PR may not make a done feature stop working. Do not remove or weaken tests.
- No credentials, personal details or raw Correlates of War files. Art must be our own, CC0 or logged AI (`docs/ASSETS.md`).
- Ask the owner (a ticket comment) before anything that changes how the game plays or cannot be undone. Never rewrite git history.

## Paste this into Kimi
"Read AGENTS.md, CLAUDE.md and docs/KIMI_START.md in PrinzKutlump/long-century and follow them. Take the first open issue labelled `ticket` and `for:kimi`. Claim it with `/claim kimi t/<id>-<slug>`, work on that branch, open a PR with `Agent: kimi`, `Closes #<n>` and `Ledger: <id>`, and stop. Do not take another ticket until Claude has reviewed that PR."
