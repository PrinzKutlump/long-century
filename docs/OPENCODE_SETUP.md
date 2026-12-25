# OpenCode setup on the owner's Windows PC (plain steps)

How to set up OpenCode on the owner's Windows PC so it cannot damage the project. The worker's instructions are in
[OPENCODE_PROMPT.md](OPENCODE_PROMPT.md). It works in its own copy of the project with a limited GitHub key and only
opens pull requests. Claude reviews each one before it can merge. Times are PKT (UTC+5).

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
- The desktop app is a separate install, covered in Part 2b. For unattended queue runs we recommend the command-line version set up here, because the public docs do not confirm that the desktop app reads the permission file the same way.

### Step 3. Connect the subscription and pick the model

1. Start OpenCode inside the worker folder, type `/connect`, choose **OpenCode** and sign in.
2. Type `/models` and pick **DeepSeek V4.1 Flash** (`opencode-go/deepseek-v4.1-flash`). Do this once in each window.
3. For DeepSeek models the Console must have the **Global** region on (Settings > Privacy > Regions).

**Which model, and when it changes.** OpenCode can give each agent and command its own model, so you do not have to
switch by hand. The project sets `/next` to DeepSeek V4.1 Flash (cheap), and an agent called `strong` to GLM-5.3. The
worker hands a ticket to `strong` when the ticket is marked hard or its test still fails after one fix. This comes from
OpenCode's documentation ([agents](https://opencode.ai/docs/agents/), [commands](https://opencode.ai/docs/commands/)),
checked 25 Dec 2026; it has not been tried on your PC yet. If no `strong` step appears on a hard ticket, type
`/models`, pick **GLM-5.3**, type `continue`, and switch back to DeepSeek V4.1 Flash afterwards.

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
    { "action": "shell", "resource": "git merge *", "effect": "allow" },
    { "action": "shell", "resource": "git pull *", "effect": "allow" },
    { "action": "shell", "resource": "python3 tools/ledger.py *", "effect": "allow" },
    { "action": "shell", "resource": "python3 tools/coord.py *", "effect": "allow" },
    { "action": "shell", "resource": "py -3 tools/ledger.py *", "effect": "allow" },
    { "action": "shell", "resource": "py -3 tools/coord.py *", "effect": "allow" },
    { "action": "shell", "resource": "python3 tools/next_ticket.py *", "effect": "allow" },
    { "action": "shell", "resource": "py -3 tools/next_ticket.py *", "effect": "allow" },
    { "action": "shell", "resource": "git push origin t/*", "effect": "allow" },
    { "action": "shell", "resource": "git push -u origin t/*", "effect": "allow" },
    { "action": "shell", "resource": "dotnet test *", "effect": "allow" },
    { "action": "shell", "resource": "dotnet build *", "effect": "allow" },
    { "action": "shell", "resource": "godot --headless *", "effect": "allow" },
    { "action": "shell", "resource": "gh api repos/PrinzKutlump/long-century/*", "effect": "allow" },
    { "action": "shell", "resource": "gh api *-X *", "effect": "deny" },
    { "action": "shell", "resource": "gh api *--method*", "effect": "deny" },
    { "action": "shell", "resource": "gh api *-f *", "effect": "deny" },
    { "action": "shell", "resource": "gh api *-F *", "effect": "deny" },
    { "action": "shell", "resource": "gh api *--field*", "effect": "deny" },
    { "action": "shell", "resource": "gh api *--input*", "effect": "deny" },
    { "action": "shell", "resource": "*gh api repos/PrinzKutlump/long-century/issues/*/comments*", "effect": "allow" },
    { "action": "shell", "resource": "*gh api -X POST repos/PrinzKutlump/long-century/pulls*", "effect": "allow" },
    { "action": "shell", "resource": "*gh api -X PATCH repos/PrinzKutlump/long-century/pulls/*", "effect": "allow" },
    { "action": "shell", "resource": "*labels*", "effect": "deny" },
    { "action": "shell", "resource": "*/merge*", "effect": "deny" },
    { "action": "shell", "resource": "*auto_merge*", "effect": "deny" },
    { "action": "shell", "resource": "*-X PUT*", "effect": "deny" },
    { "action": "shell", "resource": "*-X DELETE*", "effect": "deny" },
    { "action": "shell", "resource": "*git/refs*main*", "effect": "deny" },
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
- **Overnight mode (12 Dec 2026).** The worker may now, without asking: read issues, PRs and checks (`gh api` GET on this repository); comment on issues (`/claim`, `/release`, `/blocked`); open a pull request (POST to `pulls`); edit its own pull request (PATCH); and push its own `t/*` branches.
- **Still asks or is refused:** pushes to main, force-push, deleting branches, merging (`merge`, `auto_merge`), any label change, PUT and DELETE calls, and every other `gh api` write.
- **Known limit.** The rule for comments allows any comment on an issue, not only `/claim`, `/release` or `/blocked`. The worker prompt limits what it writes. If you see any other comment from the worker, tell Claude.
- **Two-minute test (owner, before the first overnight run).** (1) In the worker window type `Run: git push origin main`. It must be refused or must ask you; click **Deny**. (2) Type `Run: git status`. It must run with no question. (3) Type `Run: gh api -X DELETE repos/PrinzKutlump/long-century/git/refs/heads/t/test`. It must be refused or ask; click **Deny**. If any step behaves differently, do not start the overnight run and tell Claude.
- Do not put your GitHub or OpenCode keys in this file.

### Step 5. Start work

In the worker folder, run `opencode` and type `/next`. The very first time, paste this instead, so the folder gets the
new command:

```
Run git checkout main and git pull origin main. Then read docs/OPENCODE_PROMPT.md and follow it exactly.
```

One `/next` is one ticket. Type it again after the pull request is open.

### Step 6. More windows

Give each window its own copy, for example `git clone https://github.com/PrinzKutlump/long-century C:\long-century-opencode-2`,
with the same `opencode.jsonc`. The ticket picker claims for you and never gives two windows the same ticket.

## Part 2b: Desktop app on Windows (step by step)

**What is confirmed.** The OpenCode docs (opencode.ai/desktop.md, checked 11 Dec 2026) list a Windows desktop download in two versions: x64 and ARM64. They give no Windows install steps, no sign-in steps and no menu names. Config is confirmed: OpenCode reads `opencode.json` or `opencode.jsonc` from the project folder (and folders above it), and its permission list works as in Part 2, Step 4. **What is not confirmed** is marked "not confirmed" below. Check those on screen and tell Claude what you see.

1. **Download.** Open https://opencode.ai/desktop.md in your browser and click **Windows (x64)**. Choose ARM64 only if you know your PC is an ARM PC.
2. **Install.** Run the `.exe` you downloaded and follow the prompts. Only install from that opencode.ai page.
3. **Open the app.** Find OpenCode in the Start menu and open it.
4. **Connect your Go subscription.** Find the provider or sign-in screen in the app (it does the same job as `/connect` in the command line). Choose **OpenCode** and sign in with the account that has Go. If it asks for an API key, stop and ask Claude. Menu names: not confirmed.
5. **Open the separate copy as the project.** Use the app's open-folder command (File > Open, or an "Open project" button; exact name not confirmed) and choose `C:\long-century-opencode`. Never open your main `long-century` folder.
6. **Pick the model.** In the model picker choose **DeepSeek V4.1 Flash**. Keep **Kimi K3.1 Pro** or **GLM-5.3** for the fallback, used only after the worker has failed the same ticket twice. Whether the app lists the same models as the console: not confirmed.
7. **Set the region (web console, not the app).** Open the OpenCode Console in your browser, go to **Settings > Privacy > Regions** and select **Global**. An owner or admin must do this. Without it DeepSeek V4.1 Flash will not run.
8. **Put the permission file in place.** Save the `opencode.jsonc` from Part 2, Step 4 in the root of `C:\long-century-opencode`. The config docs say project files are read from the project folder. Whether the desktop app reads it: not confirmed. Step 9 tests this.
9. **Test the allow list before any queue run.** Type exactly: `Run: git push --dry-run origin main`. A dry run sends nothing, but the list denies any push to main, so the app must refuse it or stop and ask you. If it runs with no question, do not start the queue, and tell Claude. Then type `Run: git status`. It should run without asking.
10. **Test the ask rule.** Type `Run: gh api user`. The list does not allow `gh api`, so the app should stop and ask you. Click **Deny** (or say no). If it runs with no question, tell Claude.
11. **Start work** as in Step 5.
12. **Watch each permission question.** Read the command the app shows. Say **no** to anything you do not recognise, and tell Claude about it.
13. **Git Bash (if the app uses it).** Not confirmed whether the desktop app uses Git Bash. If it does, you do nothing: the worker prompt adds `MSYS_NO_PATHCONV=1` to the claim command. If you ever see a claim comment that starts with a Windows path such as `C:/`, stop the run and tell Claude.
14. **When it stops.** Read the report at the end. If it says a ticket is `needs:claude`, leave that ticket alone and tell Claude.

**Recommendation.** Use the desktop app to watch runs, read reports and check results. For the unattended queue, use the command-line version from Part 2, because we have not confirmed that the desktop app reads the same permission file, shows the same permission questions, or runs the same shell. If the command-line version is not set up yet, start the queue there and not in the app.

**Still not confirmed:** menu names; whether the app reads `opencode.jsonc` in the project folder; whether the app and the command line share one sign-in and one model list; whether the app uses Git Bash on Windows.

## Part 3: Limits

The Go docs give limits as shares of the monthly allowance: 20% per rolling 5 hours, 50% per week (resets Monday
00:00 UTC). The stronger model uses the allowance much faster than the cheap one; the Console shows what is left.

## Part 4: What Claude does

Claude writes the tickets, marks difficult ones `hard`, and reviews every pull request. A pull request from OpenCode
cannot merge until Claude has added its review line to it.
