# OpenCode setup on the owner's Windows PC (plain steps)

Ledger B164. Companion to [OPENCODE_PORT_PROMPT.md](OPENCODE_PORT_PROMPT.md), which tells the worker how to work. This page tells you how to set it up so it cannot damage the project. It replaces the DeepSeek pay-as-you-go setup in [DEEPSEEK_SETUP.md](DEEPSEEK_SETUP.md).

The idea in one sentence: the worker works in its own separate copy of the project, with a limited GitHub key, and it can only open pull requests. Claude reviews each one, and you merge.

Times are in PKT (UTC+5).

## Part 1: What you must do yourself

1. **Subscribe to OpenCode Go** at opencode.ai (plan price $10 a month, as listed on the Go page). Add a spend limit if the console offers one.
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
- Installing the desktop app is not the same thing. The worker needs the command-line version.

### Step 3. Connect your Go subscription

1. Start OpenCode inside `C:\long-century-opencode`.
2. Type `/connect`, choose **OpenCode**, and sign in.
3. Type `/models` and pick a Go model. The recommendation:
   - **Bulk port tickets:** DeepSeek V4.1 Flash.
   - **Hard tickets only, sparingly:** GLM-5.3 or MiniMax M3.
   - **Avoid for bulk:** Kimi K3 and Grok. They cost more of your allowance.
4. For DeepSeek models, the Go page says **Global** must be turned on under Settings, then Privacy, in the OpenCode console. Without it DeepSeek V4.1 Flash will not run.

### Step 4. Permissions (the allow list)

The worker may only do what the list allows, the same idea as the old `.claude/settings.local.json`. OpenCode reads a permissions list from a config file named `opencode.jsonc`. Put this in the root of `C:\long-century-opencode` (the docs do not say the exact folder, so check it on first run; if OpenCode ignores the file, ask Claude):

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
    { "action": "shell", "resource": "git push origin HEAD:main", "effect": "deny" },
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
- The last matching rule wins, so the denies come after the allows.
- The pattern rules are a first draft. Before the first unattended run, open a test session and try `git push origin main` (it must be refused) and `git status` (it must run without asking). Report any that behave differently.
- Pushing with `gh api` for a PR is not in the list, so the worker will ask you each time. That is deliberate for now.
- Do not put your GitHub or OpenCode keys in this file.

### Step 5. First trial

Recommended first ticket: **GD24 flag export (#757)**, the small part that exports flag images. It has no dependencies and it is a good test of the whole loop: claim, branch, PR, audit. Start the worker with the prompt from [OPENCODE_PORT_PROMPT.md](OPENCODE_PORT_PROMPT.md) and check its PR before you let it run the queue.

## Part 3: Limits and costs (read before you rely on it)

- The Go page lists **limits as shares of your monthly allowance**: 20% per rolling 5 hours, 50% per week (week resets Monday 00:00 UTC), and the full monthly allowance. It does not give dollar figures on the page we checked. The console has per-model numbers. If the dollar limits matter to you, read them there before you plan a long run.
- Earlier notes quoted "about $3 per 5 hours and $7.50 per week". We could not confirm those figures on the official page, so do not plan on them.
- We could not confirm from the official pages that DeepSeek costs double in some weekday hours. Check the console before you rely on it.
- Decision and embedding models are billed at list price, with no Go discount. Keep the worker on the bulk models.

## Part 4: What Claude does

- Claude takes any ticket after two failed attempts by the worker (label `needs:claude`).
- Claude reviews every pull request against the ticket's checks.
- You merge. Nothing merges by itself.

## Open decisions for you

1. Confirm the OpenCode subscription is set up and tell Claude which model you chose.
2. Approve the allow list above, or ask for changes.
3. Approve the GD24 trial before the queue starts.
