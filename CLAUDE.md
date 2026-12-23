# The Long Century: agent guide

Read [docs/AGENT_QUICKSTART.md](docs/AGENT_QUICKSTART.md) first. Standing briefs: [docs/CLAUDE_PROMPT.md](docs/CLAUDE_PROMPT.md) (Claude) and
[docs/OPENCODE_PORT_PROMPT.md](docs/OPENCODE_PORT_PROMPT.md) (OpenCode).

## Direction and roles
- **Game:** Android first, built in Godot. `sim/` is the C# simulation and `godot/` holds the GDScript screens and map.
  Engine and architecture rules: [docs/GODOT_PLAN.md](docs/GODOT_PLAN.md) (wins on engine matters).
- **Retired engine:** the old JavaScript game is retired and is not a work source or reference for new code. Do not edit
  or depend on its files or tools.
- **Roles (B21):** any agent may implement on a `t/` branch via PR (never push to `main`). Claude also plans, writes
  tickets, audits PRs ([docs/DEV_WORKFLOW.md](docs/DEV_WORKFLOW.md) §3b) and maintains docs/stress work. Plans:
  `docs/PLAN_1_0.md`, `docs/PLAN_1_1.md`, `docs/ROADMAP.md`, `docs/DESIGN.md`, `docs/MASTER_PLAN.md`, `docs/STATUS.md`.

## Session and ticket flow
- **Session start:** read the board (issue #1), run `python3 tools/ledger.py --open`, record new owner asks (`--add` or
  `docs/inbox/`), then resume your ticket or claim a Ready ticket (`/claim <agent> t/<id>-<slug>` on its issue). Details:
  [docs/COORDINATION.md](docs/COORDINATION.md).
- **Branches and PRs:** one ticket, one branch `t/<id>-<slug>`, one worktree. A PR needs `Closes #<ticket>`,
  `Ledger: <id>`, `Agent: <name>`, the seed-7 state hash before and after where game state applies, and the template.
  Comment done and left on the ticket at session end.
- **Tests and CI:** run only tests for touched files: `dotnet test sim/LongCentury.Tests --filter
  "FullyQualifiedName~<Name>Tests"` for C# and `godot --headless --path godot --script res://tests/<name>_test.gd` for
  Godot. Never run the whole suite locally. Tiers: `quick`, `full`, `ui`, `release`. Read only the pass/fail summary or
  the last 20 lines on failure.
- **Screens need phone proof (owner, 23 Dec 2026):** a PR that changes `godot/ui/`, `godot/map/` or `godot/app/` needs a
  `## Screenshots` section with phone-size before/after images beside the old JS screen, a `godot/tests` test that sends real
  `InputEventScreenTouch`/`InputEventScreenDrag` events, and a `Not checked:` line. `tools/coord.py pr-check` enforces this
  (`tools/visual_proof.py`); see [docs/COORDINATION.md](docs/COORDINATION.md) §4.
- **State pins:** `tools/state_core_hash_cs.txt` must stay in step with the C# state hash; state the seed-7 hash before
  and after in the PR when the ticket says state may change.

## Source and token rules
- Read only the files the ticket names and the sections you need. Use `grep -n` or `python3 tools/fn.py <name>` when
  helpful, then read a short line range; never dump a whole file. Keep new lines under 300 characters and files under
  600 lines.
- Target under 40 tool calls per ticket; split oversized tickets first. Briefs about 300 words; read plans by section;
  at most one screenshot per UI review; start a fresh small agent rather than resuming a large one.
- Report format (100-150 words): commit, observed result with numbers, tests run, first remaining risk.

## Shared rules for every agent (B102, #627)
Claude, OpenCode, and Gemini (`GEMINI.md`) follow these rules:
- Change code step by step; never rewrite a working part in one pass (`d80b29e` = `v0-baseline`).
- Never test a nation tag (`=== "GBR"`); nation differences come from data (rule 1).
- Province map (`MAPID1` #630): `id = R + G*256` (16-bit, ocean 0), integer `texelFetch`, integer byte owner compare, `Uint16Array` picker decoded once; static map memory <= 80.25 MiB (4096) / 20.25 MiB (2048).
- PixiJS renderer handles `webglcontextlost`/`webglcontextrestored`. Landscape only (`docs/LANDSCAPE.md`: 915x412, 640x360, >= 55% map, <= 15% chrome).
- Geodata only from Natural Earth (PD), OpenHistoricalMap (CC0), and Cliopatria (CC BY 4.0, `NOTICE.md`); never GPL data.
- No public chat or in-game browser of other players' content in 1.0; new screen text uses the string table (`UIB1`).
- No credentials, personal details, or raw Correlates of War files in code, issues, or PRs.
