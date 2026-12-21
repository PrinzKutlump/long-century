# The Long Century: agent guide

Read [docs/AGENT_QUICKSTART.md](docs/AGENT_QUICKSTART.md) first. Standing Godot brief: [docs/CLAUDE_PROMPT.md](docs/CLAUDE_PROMPT.md). Codex is retired as a worker (ledger B428, 20 Dec 2026).

## Direction and roles
- **Godot port (B122, B123, #730):** Android game first, built in Godot (`sim/` C# simulation, `godot/` GDScript scenes/map). No old-save compatibility. Plan & port rules: [docs/GODOT_PLAN.md](docs/GODOT_PLAN.md) (wins on engine matters).
- **JS freeze:** No feature/balance changes to `src/`, `ui*.js`, `century.js`, or the JS build; only read-only export/dump tools and crash fixes for them. Open JS tickets carry `paused:js`.
- **Roles (B21):** Any agent may implement on a `t/` branch via PR (never push to `main`). Claude also plans, writes tickets, audits PRs (`docs/DEV_WORKFLOW.md` §3b), and maintains docs/stress tier. Plans: `docs/PLAN_1_0.md`, `docs/PLAN_1_1.md`, `docs/ROADMAP.md`, `docs/DESIGN.md`, `docs/MASTER_PLAN.md`, `docs/STATUS.md`.

## Session & ticket flow
- **Session start:** Read board (issue #1), run `python3 tools/ledger.py --open`, record new owner asks (`--add` or `docs/inbox/`), then resume or claim a Ready ticket (`/claim <agent> t/<id>-<slug>` on the ticket issue). Details: [docs/COORDINATION.md](docs/COORDINATION.md).
- **Ticket Plan line:** every open ticket carries `Plan: <system> > <feature> · phase <n>` (owner 21 Dec 2026); `coord.py audit` flags tickets without it. Rule: [docs/COORDINATION.md](docs/COORDINATION.md) section 3b.
- **Branches & PRs:** One ticket, one branch `t/<id>-<slug>`, one worktree. PR needs `Closes #<ticket>`, `Ledger: <id>`, `Agent: <name>`, hash change/reason, and `.github/pull_request_template.md`. Comment done/left on the ticket at session end.
- **Tests & CI:** Run only tests for touched files (`node test_<name>.js` or `dotnet test`), never `node run_tests.js` locally. Tiers: `quick`, `full`, `browser` (`ui`), `release`. Read only pass/fail summary or last 20 lines on failure.
- **Port rules (`GODOT_PLAN.md` §7):** Port first, one module per ticket, lockstep parity diff in every port PR.
- **Reference:** JS file map, tools, builds, and budgets live in [docs/AGENT_OPS.md](docs/AGENT_OPS.md).

## Source & token rules
- Never `cat`, grep-dump, or read whole `src/*.js` files. Use `python3 tools/fn.py <name> [file]` or `grep -n` + short line ranges. Keep new lines under 300 chars and files under 600 lines.
- Target under 40 tool calls per ticket; split oversized tickets first. Briefs ~300 words; read plans by section; at most one screenshot per UI review; start a fresh small agent rather than resuming a large one.
- Report format (100–150 words): commit, observed result with numbers, tests run, first remaining risk.

## Shared rules for every agent (B102, #627)
Claude, OpenCode, and Gemini (`GEMINI.md`) follow these rules:
- Change code step by step; never rewrite a working part in one pass (`d80b29e` = `v0-baseline`).
- Never test a nation tag (`=== "GBR"`); nation differences come from data (rule 1).
- Province map (`MAPID1` #630): `id = R + G*256` (16-bit, ocean 0), integer `texelFetch`, integer byte owner compare, `Uint16Array` picker decoded once; static map memory <= 80.25 MiB (4096) / 20.25 MiB (2048).
- PixiJS renderer handles `webglcontextlost`/`webglcontextrestored`. Landscape only (`docs/LANDSCAPE.md`: 915x412, 640x360, >= 55% map, <= 15% chrome).
- Geodata only from Natural Earth (PD), OpenHistoricalMap (CC0), and Cliopatria (CC BY 4.0, `NOTICE.md`); never GPL data.
- No public chat or in-game browser of other players' content in 1.0; new screen text uses the string table (`UIB1`).
- No credentials, personal details, or raw Correlates of War files in code, issues, or PRs.
