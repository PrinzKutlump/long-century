# OpenCode setup on the owner's Windows PC (plain steps)

Ledger B200 and B202 (this fix, ticket #1108). Companion to [OPENCODE_PORT_PROMPT.md](OPENCODE_PORT_PROMPT.md), which tells the worker how to work. This page tells you how to set it up so it cannot damage the project. It replaces the DeepSeek pay-as-you-go setup in [DEEPSEEK_SETUP.md](DEEPSEEK_SETUP.md). Checked on 11 Dec 2026 against the OpenCode Go docs (opencode.ai/docs/go and /docs/permissions) and the Go console screenshots the owner shared.

The idea in one sentence: the worker works in its own separate copy of the project, with a limited GitHub key, and it can only open pull requests. Claude reviews each one, and you merge.

Times are in PKT (UTC+5).

## Part 1: What you must do yourself

1. **Subscribe to OpenCode Go** at opencode.ai (Go is $10 a month). Sign in to the Console, open the Go tab, and add billing details. Add a spend limit if the console offers one.
2. **Make a separate copy of the project** for the worker, so it never runs in your main `long-century` folder.
3. **Create a limited GitHub key** (fine-grained token) for this one repository only, and store it in Windows, not in chat.

Everything else is checks and settings.

## Part 2: Step by step

### Step 1. Separate folder

In PowerShell:

```
cd C:\
git clone https://github.com/PrinzKutlump/long-century C:\long-century-opencode
```

Start the worker only inside `C:\long-century-opencode`.

### Step 2. Install OpenCode

- Go to the install page on opencode.ai and follow its Windows instructions. The page we checked lists a standalone CLI zip for Windows (x64 or ARM64) and no package-manager command for Windows. Unzip it to a folder such as `C:\tools\opencode` and add that folder to your Windows PATH.
- Open a new PowerShell and check it runs: `opencode --version`.
- The desktop app is a separate install. You can use it to watch runs, read reports and check results. For unattended queue runs, use the command-line version set up here, because the public docs do not confirm that the desktop app reads the same permission file or shows the same permission questions.

### Step 3. Connect your Go subscription and pick the model

1. Start OpenCode inside `C:\long-century-opencode`: type `opencode` and press Enter.
2. Type `/connect`, choose **OpenCode**, and sign in with your OpenCode account. The docs describe no API key step for this; if the screen asks for a key, stop and ask Claude.
3. Type `/models` and pick **DeepSeek V4.1 Flash 1017** (the name shown in the Go console). This is the default for bulk port tickets. The owner verified this setup screen on 11 Dec 2026: provider OpenCode Go, model DeepSeek V4.1 Flash 1017, project `C:\long-century-opencode`.
4. Keep these as the fallback. Use one only after the worker has failed the same ticket twice:
   - **Kimi K3.1 Pro**, or
   - **GLM-5.3**.
5. Do not type a model ID by hand. Use `/models` and the names above. The docs give only one example ID (`opencode-go/kimi-k3`), so we have not confirmed the exact ID for each model.
6. For DeepSeek models, the Go docs say the **Global** region must be on. In the OpenCode Console: Settings, then Privacy, then Regions, select **Global**. An owner or admin must do this. Without it DeepSeek V4.1 Flash will not run.

The console lists 31 models. The public docs name other models (GLM-5.4, MiniMax M4, Kimi K3). Use the console's list for choices; the docs may be behind it.

### Step 4. Permissions (the allow list)

The worker may only do what the list allows. OpenCode's permissions docs say:

- Rules go in an ordered `permissions` list in `opencode.jsonc`, with `action`, `resource` and `effect`.
- The shell action is `shell` (not `bash`).
- Effects are `allow`, `ask` or `deny`. The **last** matching rule wins, so the denies go after the allows.
- If no rule matches, OpenCode asks. So any command not on the list, including the `gh api` calls that claim tickets and open pull requests, will stop and ask you. That is deliberate for now.

Put this in `opencode.jsonc` in the root of `C:\long-century-opencode`. The docs example places the file in the project folder; if OpenCode ignores it, ask Claude:

```jsonc
{
  "$schema": "https://opencode.ai/config.json",
  "permissions": [
    { "action": "shell", "resource": "*", "effect": "ask" },
    { "action": "shell", "resource": "git status *", "effect": "allow" },
    { "action": "shell", "resource": "git diff *", "effect": "allow" },
    { "action": "shell", "resource": "git log *", "effect": "allow" },
    { "action": "shell", "resource": "git fetch *", "effect": "allow" },
    { "action": "shell", "resource": "git add *", "effect": "allow" },
    { "action": "shell", "resource": "git commit *", "effect": "allow" },
    { "action": "shell", "resource": "git checkout *", "effect": "allow" },
    { "action": "shell", "resource": "python3 tools/ledger.py *", "effect": "allow" },
    { "action": "shell", "resource": "python3 tools/coord.py *", "effect": "allow" },
    { "action": "shell", "resource": "py -3 tools/ledger.py *", "effect": "allow" },
    { "action": "shell", "resource": "py -3 tools/coord.py *", "effect": "allow" },
    { "action": "shell", "resource": "git push origin t/*", "effect": "allow" },
    { "action": "shell", "resource": "git push -u origin t/*", "effect": "allow" },
    { "action": "shell", "resource": "git push *main*", "effect": "deny" },
    { "action": "shell", "resource": "git push *--force*", "effect": "deny" },
    { "action": "shell", "resource": "git push *-f *", "effect": "deny" },
    { "action": "shell", "resource": "git push * --delete*", "effect": "deny" },
    { "action": "shell", "resource": "git reset --hard*", "effect": "deny" },
    { "action": "shell", "resource": "git clean*", "effect": "deny" },
    { "action": "shell", "resource": "git branch -D*", "effect": "deny" },
    { "action": "shell", "resource": "rm -r*", "effect": "deny" },
    { "action": "shell", "resource": "rmdir*", "effect": "deny" },
    { "action": "shell", "resource": "del *", "effect": "deny" },
    { "action": "shell", "resource": "Remove-Item*", "effect": "deny" },
    { "action": "shell", "resource": "gh pr merge*", "effect": "deny" },
    { "action": "shell", "resource": "gh repo*", "effect": "deny" },
    { "action": "shell", "resource": "gh secret*", "effect": "deny" },
    { "action": "shell", "resource": "gh variable*", "effect": "deny" },
    { "action": "shell", "resource": "gh release*", "effect": "deny" }
  ]
}
```

Notes:
- `git push -u origin t/*` is added because the worker's push command uses `-u`. Without it, that push would ask every time.
- The `*main*` deny is broader than the earlier `HEAD:main` rule, so it also blocks pushes to main by name.
- Before the first unattended run, open a test session and try `git push origin main` (it must be refused) and `git status` (it must run without asking). If either behaves differently, tell Claude.
- Opening a pull request and posting ticket claims use `gh api`, which is not on the list, so the worker will ask you each time. Keep it that way until Claude has reviewed a few runs.
- Do not put your GitHub or OpenCode keys in this file.

### Step 5. Start the queue

In `C:\long-century-opencode`, run `opencode`, then paste this as the first message, exactly:

```
Open docs/OPENCODE_PORT_PROMPT.md and follow it exactly. Its queue is in docs/DEEPSEEK_PORT_PROMPT.md. Start with the first ticket whose dependencies are merged. Stop and report when it says to.
```

The same queue prompt works in any coding tool that can run git, gh and python, so the worker can be switched without changing the queue. The queue itself is in `docs/DEEPSEEK_PORT_PROMPT.md`.

On Git Bash (not PowerShell), the claim comment needs `MSYS_NO_PATHCONV=1` in front of `gh api`, or Git Bash turns `/claim` into a file path. The worker prompt includes this.

**Warning: never run OpenCode and `claude-ds` (DeepSeek) on the same queue at the same time.** Both would claim the same tickets. Stop one before you start the other.

### Step 6. First trial

Use the first ticket in the queue whose dependencies are merged. The queue order is in `docs/DEEPSEEK_PORT_PROMPT.md`. Watch its pull request from start to finish, and check it before you let the worker run the rest of the queue.

## Part 3: Limits and costs (read before you rely on it)

- The Go docs give limits as shares of your monthly allowance: 20% per rolling 5 hours, 50% per week (week resets Monday 00:00 UTC), and the full monthly allowance. They give no dollar figures. The console has the per-model numbers (the screenshot shows about 43,300 requests per 5 hours for DeepSeek V4.1 Flash 1017 at $100 monthly usage). Read those before you plan a long run.
- Earlier notes quoted "about $3 per 5 hours and $7.50 per week". We could not confirm those figures on the official page, so do not plan on them.
- Decision and embedding models have a monthly limit of $10 on Go. Keep the worker on the bulk models.
- We could not confirm from the official pages that DeepSeek costs double in some weekday hours. Check the console before you rely on it.

## Part 4: What Claude does

- Claude takes any ticket after two failed attempts by the worker (label `needs:claude`).
- Claude reviews every pull request against the ticket's checks.
- You merge. Nothing merges by itself.

## Open decisions for you

1. Confirm the OpenCode subscription is set up and tell Claude which model you chose.
2. Approve the allow list above, or ask for changes.
3. Approve the first trial ticket (Step 6) before the queue starts.
