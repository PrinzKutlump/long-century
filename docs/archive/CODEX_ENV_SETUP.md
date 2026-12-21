# Codex work environment for The Long Century

> **Historical (archived 21 Dec 2026).** Kept for the record. Not current guidance.

Owner guide (7 Dec 2026, ledger B153). Plain steps for setting up Codex cloud so it can work on `PrinzKutlump/long-century`. Read with [CODEX_PROMPT.md](../CODEX_PROMPT.md), [AGENTS.md](../../AGENTS.md), [CLAUDE.md](../../CLAUDE.md) and [COORDINATION.md](../COORDINATION.md).

**Status of this guide.** The OpenAI pages were read on 6–7 Dec 2026 (see Sources at the end). The Codex screens change often, so button names may differ. Anything marked **not verified** has not been tried in a live Codex environment yet. The first real test is step 6.

## What the repo needs

| Tool | Why | Where it comes from |
|---|---|---|
| Python 3 | `tools/ledger.py`, `tools/coord.py`, `tools/check_century.py` | Already in the default Codex image (not verified for this repo) |
| Node 22 | Vite build, `test_*.js`, `tools/export_data.mjs` | CI uses Node 22. Pin it in "package versions" if the default differs |
| npm packages | Vite, Capacitor, PixiJS | `package-lock.json` (`npm ci`) |
| .NET SDK | `sim/` (C#, target net9.0), `dotnet test` | CI uses `setup-dotnet` with 9.0.x. In the Claude sandbox, `dotnet-sdk-10.0` from apt worked, with `DOTNET_ROLL_FORWARD=Major` so it runs net9.0 code |
| Godot 4.5.1 (optional) | `godot/` screens and map, export check | Only needed for Godot tickets. Download from GitHub releases. Not needed for simulation or docs tickets |
| git, gh | Branches, pull requests | Codex creates pull requests through its GitHub connection (not verified how it handles `gh`) |

## Step by step (owner)

Do these one at a time. Each step says what to look for. Stop and ask the planner thread if a screen differs.

1. **Open Codex settings for environments.** In the Codex app or web page, open Settings and find **Environments**. OpenAI's page links to `chatgpt.com/codex/settings/environments`. Create a new environment.
2. **Connect the GitHub repository.** Pick `PrinzKutlump/long-century` and the branch `main`. If Codex asks to connect GitHub, sign in to GitHub and allow the Codex app on this one repository only. Do not paste any token or password into a chat.
3. **Paste the setup script** (below) into the **setup script** box. Save.
4. **Paste the maintenance script** (below) into the **maintenance script** box. Save.
5. **Set internet access.** Choose **On** with a domain allowlist. Pick the **Common dependencies** preset, then add nothing else unless Codex reports a blocked domain. Set HTTP methods to GET, HEAD and OPTIONS if the screen offers it. **Not verified:** whether git pushes and GitHub API calls need POST, which these method limits would block. If a task fails on push, tell the planner and we will adjust.
6. **Run the check** (below) once. Ask Codex to do it in a new task. Expected result: every line says `OK`.
7. **Set up the task defaults.** Use this environment for new tasks on `long-century`. Keep the Codex code review setting off until the planner says otherwise (**not verified** where this switch lives).

Nothing in this guide needs a secret. Do not add one unless the planner asks.

## Setup script (paste into the setup box)

```bash
#!/usr/bin/env bash
set -euo pipefail

# .NET SDK for sim/ (apt path that worked in the Claude sandbox)
sudo apt-get update
sudo apt-get install -y dotnet-sdk-10.0

# Node packages from the lock file
npm ci

# Persist variables: setup-script exports do not reach the agent phase
echo 'export DOTNET_ROLL_FORWARD=Major' >> ~/.bashrc

python3 --version
node --version
dotnet --version
```

If `sudo` does not exist in this container, Codex will say so in the log. Tell the planner; the install method then changes. **Not verified** in Codex.

## Maintenance script (paste into the maintenance box)

Runs when a cached environment is resumed on a branch.

```bash
#!/usr/bin/env bash
set -euo pipefail
git fetch origin --quiet || true
npm ci
export DOTNET_ROLL_FORWARD=Major
```

## Check (ask Codex to run this once, in a new task)

Paste this request to Codex: "Run these checks and report OK or FAIL for each, with the last 20 lines of any failure: `python3 tools/ledger.py --check`; `python3 tools/coord.py audit`; `node test_export_data.js`; `dotnet test sim/LongCentury.Tests/LongCentury.Tests.csproj --configuration Release`. Do not change any file."

What each check proves:
- `ledger.py --check`: the feature ledger file is valid. No network needed.
- `coord.py audit`: needs GitHub access to read issues. **Not verified** that it works inside Codex without `gh` login. A FAIL here may be an access problem, not a repo problem.
- `node test_export_data.js`: the JavaScript data export still round-trips.
- `dotnet test`: the C# simulation tests pass on the .NET SDK installed by the setup script.

## Codex settings that stop stalling

Repo side (already in place): the resume rule in [AGENTS.md](../../AGENTS.md) and [CODEX_PROMPT.md](../CODEX_PROMPT.md) (PR 932, B152). An owner message such as "continue" makes Codex keep its claimed ticket until it opens a draft pull request or writes `/blocked`. The GitHub dispatch that starts Codex from a ticket label is in PR 934 (`.github/workflows/agent-dispatch.yml`).

Codex side (what to check, not verified in detail):
- **Task length or time limit:** look for a setting on the environment or in the task. Pick the longest the plan allows.
- **Usage:** check the usage page in ChatGPT so a long ticket does not run out mid-way.
- **Repository and branch:** one repo, base branch `main`. Codex works on `t/<id>-<slug>` branches and must never push to `main`.
- **Code review:** off for now. The planner and the owner review pull requests.
- **Run on issue label:** only if the planner turns on the GitHub dispatch. Not yet.

## What was not checked

- The exact Codex screen labels, the form fields, and the code review and label-trigger switches.
- Whether Codex's default image already has Node 22, Python 3 and `sudo`.
- Whether `coord.py` works inside Codex.
- Whether the apt .NET install works in Codex's container (it worked in the Claude sandbox only).

## Sources

- [Codex cloud environments](https://learn.chatgpt.com/docs/environments/cloud-environment) (read via the OpenAI developer page, which redirects here)
- [Codex agent internet access](https://learn.chatgpt.com/docs/cloud/internet-access)
- Apt .NET path and `DOTNET_ROLL_FORWARD=Major`: found working in the Claude sandbox, 6 Dec 2026 (not a Codex test).
