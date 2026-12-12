> **Successor: OpenCode (ledger B164, B166).** Codex stays active as a worker until its credits drain (11 Dec 2026); it is not a reviewer. Then this file is history. See docs/COORDINATION.md §6.

# Working on The Long Century

Order of work: [docs/PLAN_1_0.md](docs/PLAN_1_0.md) (27 Nov 2026, ledger B59). Take the first Ready ticket in the lowest open milestone (`M0` first), p1 before p2, with no file overlap with a claimed ticket (B211: no worker labels). Before new work, read the latest morning report on the Night report issue (#167) and fix red night jobs first. Review AI Studio PRs that touch `src/` against their acceptance checks (APPROVE or numbered CHANGES). [EXECUTION_STRATEGY](docs/EXECUTION_STRATEGY.md) is history for acceptance evidence only.

Coordination: follow [docs/COORDINATION.md](docs/COORDINATION.md). Session start: read the board (issue #1, generated), `python3 tools/ledger.py --open`, record any new owner ask (Owner request issue, or `docs/inbox/`), then resume your claim or claim the first Ready ticket you can do by commenting `/claim <agent> t/<id>-<slug>` on it. A PR needs `Closes #<ticket>` and `Ledger: <id>` (CI job `coord`). At session end, comment on the ticket what is done and what is left.

**Resume rule (B152).** An owner message such as "go", "continue" or "status" means keep implementing your claimed ticket until a draft PR is open or a blocker is written on the ticket with `/blocked`. Do not stop at a status reply. Post a checkpoint comment (done, next step, last commit, tests run) after each step, push to your `t/` branch often, and open a draft PR early. Details: [docs/CODEX_PROMPT.md](docs/CODEX_PROMPT.md) "Resume rule".

Follow the shared repository instructions in [CLAUDE.md](CLAUDE.md). Feature ledger: run `python3 tools/ledger.py --open` first; see CLAUDE.md. New implementer: read [docs/CODEX_START.md](docs/CODEX_START.md) first.

Roles and direction: see the top of [CLAUDE.md](CLAUDE.md) (owner decisions of 27 Nov 2026, ledger B20 and B21). Any agent may implement; every agent, Google AI Studio included, works on a `t/` branch and opens a PR, never pushing to `main`. Take tickets from issues labelled `ticket`; claim on the public claims board first.

Kimi: start at [docs/KIMI_START.md](docs/KIMI_START.md); claim with `/claim kimi t/<id>-<slug>`; take tickets labelled `for:kimi`.

No credentials or personal details in code, issues or PRs. Raw Correlates of War files never go into the public repository (docs/MASTER_PLAN.md §1 rule 11).

## Review guidelines
For automatic code review. Flag only real problems, each tied to a rule below; skip style opinions.
- Same rules for every nation, player and AI. Flag any code path that gives one nation special treatment.
- Engine switch (owner, 5 Dec 2026, B122, B123): the game moves to Godot, see docs/GODOT_PLAN.md. The JS game is frozen as the port's reference: no feature work on `src/`, `ui*.js` or the JS build; JS tickets labelled `paused:js` are not to be claimed.
- Engine changes (`src/*.js`, `src/engine/*.ts`) must state the seed-7 state hash before and after with the reason, and must keep `tools/state_hash.txt` in step. Flag an engine change with no hash line.
- Interface is landscape only (docs/LANDSCAPE.md): 915x412 and 640x360, 44 px targets, no overflow at 125% text. Flag portrait-only layouts.
- No network calls in the game; the game must work offline.
- A PR may not make a done ledger feature stop working. Flag removed or weakened tests.
- New lines under 300 characters, files under 600 lines. A new `ui*.js` file must be added to `vite.config.js`, `build.mjs` and `build.py`.
- Disabled buttons must say why, in plain English. Costly or irreversible orders ask for confirmation.
- No credentials, personal details or raw Correlates of War files. Art must be original, CC0, public domain or logged AI in docs/ASSETS.md.
- A PR needs `Closes #<ticket>`, `Ledger: <id>` and `Agent: <name>` lines.
- Shared rules (CLAUDE.md, "Shared rules for every agent"): flag new nation-tag checks, a `Uint32Array` or float-epsilon province picker, a map renderer with no context-lost handler, GPL geodata, and public chat or user-content browsing.
