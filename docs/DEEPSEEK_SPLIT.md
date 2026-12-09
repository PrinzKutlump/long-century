# Who does what: DeepSeek as the bulk worker (draft for owner approval)

Status: **proposal, not in force.** Owner approval needed before any agent changes its role. Ledger B150, owner request #921. Setup for the owner's PC is in [DEEPSEEK_SETUP.md](DEEPSEEK_SETUP.md); the standing prompt is [DEEPSEEK_PROMPT.md](DEEPSEEK_PROMPT.md).

## The split

| Agent | Role after approval |
|---|---|
| **DeepSeek (Flash)** | Bulk worker. Takes tickets labelled `for:deepseek`: data entry and tables, docs, writing tests, parity bug fixes, small ledger and audit gap fixes, and small isolated Godot tickets. One ticket, one branch, one PR. |
| **Codex/GPT** | Unchanged. Godot rules ports GD11 to GD17 and the other port tickets it already owns (GD10-17, GD19-24, GD26, GD27; GD12 now split as #911 to #914). |
| **Claude** | Planner, triage, coordinator, supervisor. Writes tickets with acceptance checks, reviews every Codex and DeepSeek PR, keeps `coord audit` clean, reports to the owner. |

Claude implements a ticket only when:
1. DeepSeek fails the same ticket twice (the prompt says to stop and report after two failed attempts), or
2. the ticket is risky: save format, determinism, or a seed-7 state hash change.

Claude keeps reviewing every PR, including its own fallback work, and the owner merges every PR.

## What DeepSeek may not take

- The Godot rules ports GD11 to GD17 (Codex).
- Anything with an unmerged dependency. Check that before claiming.
- Anything another open PR owns.
- Save-format, seed-7 hash, or nation-tag logic. Those stay with Claude or Codex.

## Ramp (one step at a time, each merged before the next)

1. **Step 1, docs and data:** one small docs or table ticket, to test the setup and the review loop.
2. **Step 2, small code:** small isolated tickets, such as a single parity bug fix or a test file.
3. **Step 3, full port tickets:** only after steps 1 and 2 pass review. Candidates from Claude's old list (GD25, GD28, GD29) go to DeepSeek only once their dependencies are merged. GD4 and GD9 are already done.

## Rules that stay the same

- Nothing reaches `main` except a reviewed PR the owner merges.
- Owner decision (8 Dec 2026): Claude checks and merges DeepSeek PRs once every required check passes and Claude's review is clean. Claude reports each merge in the ticket. The owner can still merge any PR, and can reverse this rule at any time.
- DeepSeek never changes the JS reference, the answer key, or the rules and ledger files directly; it proposes ledger rows through its own PR.
- The API key never goes into chat, a ticket, a PR, a commit or a file.
- Same rules for every nation; no tests of a nation tag.

## Permissions (owner decision, middle ground, 7 Dec 2026)

DeepSeek runs in **default (manual) mode, not auto**, with an allow list in `.claude/settings.local.json` on the owner's PC:

- **Allowed without asking:** editing files in its own copy, running the tests named in its ticket, and pushing its own `t/` branch.
- **Blocked:** pushing to `main`, merging pull requests, force-push, deleting branches or files, and editing the rules and ledger files directly.

The coordinator has given the owner the settings file to apply locally. It holds no secrets. DeepSeek's permissions are a guardrail; the owner's merge is the real gate. Setup steps are in [DEEPSEEK_SETUP.md](DEEPSEEK_SETUP.md).

## Questions for the owner

1. Approve this split as written (yes or no)?
2. Start Step 1 now with a docs ticket, or wait until the PC setup in DEEPSEEK_SETUP.md is confirmed?
3. Should Claude keep the fallback rule above (implement after two DeepSeek failures), or should Codex take those instead?
