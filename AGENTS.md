# Working on The Long Century

Order of work: take the first Ready ticket in the lowest open milestone (`p1` before `p2` before `p3`) with no file
overlap with a claimed ticket. Read [docs/COORDINATION.md](docs/COORDINATION.md). Session start: read the board (issue
#1), run `python3 tools/ledger.py --open`, record any new owner ask (Owner request issue or `docs/inbox/`), then resume
your claim or claim the first Ready ticket you can do by commenting `/claim <agent> t/<id>-<slug>` on it. A PR needs
`Closes #<ticket>`, `Ledger: <id>` and `Agent: <name>` (CI job `coord`). At session end, comment on the ticket what is
done and what is left.

**Resume rule (B152).** An owner message such as "go", "continue" or "status" means keep implementing your claimed
ticket until a PR is open or a blocker is written on the ticket with `/blocked`. Do not stop at a status reply. Post a
checkpoint comment (done, next step, last commit, tests run) after each step and push to your `t/` branch often.

Follow the shared repository instructions in [CLAUDE.md](CLAUDE.md). Feature ledger: run `python3 tools/ledger.py
--open` first.

Roles and direction: see the top of [CLAUDE.md](CLAUDE.md). Any agent may implement; every agent, Google AI Studio
included, works on a `t/` branch and opens a PR, never pushing to `main`. Take tickets from issues labelled `ticket`;
claim on the public claims board first. The game is built in Godot (`sim/` C# simulation, `godot/` GDScript screens and
map); the old JavaScript game is retired and is not a work source.

No credentials or personal details in code, issues or PRs. Raw Correlates of War files never go into the public
repository (docs/MASTER_PLAN.md §1 rule 11).

## Review guidelines
For automatic code review. Flag only real problems, each tied to a rule below; skip style opinions.
- Same rules for every nation, player and AI. Flag any code path that gives one nation special treatment or compares a
  nation tag literal in logic.
- State changes must state the seed-7 state hash before and after with the reason, and must keep
  `tools/state_core_hash_cs.txt` in step. Flag a simulation change with no hash line.
- Interface is landscape only (docs/LANDSCAPE.md): 915x412 and 640x360, 44 px targets, no overflow at 125% text. Flag
  portrait-only layouts.
- The game must work offline; flag network calls not required by an approved ticket.
- A PR may not make a done ledger feature stop working. Flag removed or weakened tests.
- New lines under 300 characters, files under 600 lines.
- Disabled buttons must say why, in plain English. Costly or irreversible orders ask for confirmation.
- No credentials, personal details or raw Correlates of War files. Art must be original, CC0, public domain or logged AI
  in `docs/ASSETS.md`.
- A PR needs `Closes #<ticket>`, `Ledger: <id>` and `Agent: <name>` lines.
- Shared rules (`CLAUDE.md`, "Shared rules for every agent"): flag new nation-tag checks, a float-epsilon province
  picker, a map renderer without context-lost/lifecycle handling, GPL geodata, and public chat or user-content browsing.
