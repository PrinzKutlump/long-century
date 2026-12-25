# DeepSeek setup on the owner's Windows PC (plain steps)

Ticket #905, ledger B148. Companion to [DEEPSEEK_PROMPT.md](DEEPSEEK_PROMPT.md), which tells DeepSeek how to work. This page tells you how to set it up so it cannot damage the project.

The idea in one sentence: DeepSeek works in its own separate copy of the project, with a limited GitHub key, and it can only open pull requests. You merge them, and only you can.

Times are in PKT (UTC+5) where they matter.

## Part 1: What you must do yourself (three things)

1. **Make a separate copy of the project for DeepSeek.** Do not let DeepSeek run in your main `long-century` folder.
2. **Create a limited GitHub key** (fine-grained token) for this one repository only, and store it in Windows.
3. **Store the DeepSeek key in Windows, not in chat,** with a small spend limit on your DeepSeek account.

Everything else below is checks and settings.

## Part 2: Step by step

### Step 1. Make a separate DeepSeek folder

Open PowerShell and run:

```
cd C:\
git clone https://github.com/PrinzKutlump/long-century C:\long-century-deepseek
```

Leave your original `~\long-century` folder alone. From now on, start DeepSeek only inside `C:\long-century-deepseek`.

### Step 2. Turn off auto mode

- Start Claude Code in `C:\long-century-deepseek` with `claude`.
- Do not choose "auto" mode, and do not start with any "bypass permissions" option.
- The mode must be **default** (Claude asks before it runs commands or changes files). Press Shift+Tab to see the mode shown on screen; it must not say auto or bypass.
- Turn off "auto mode on" in your settings if it is set.
- Middle ground (owner's choice, 7 Dec 2026): the mode stays **default**, and an allow list in `.claude/settings.local.json` lets DeepSeek edit its own files, run its tests and push only its own `t/` branch without asking. Pushing to `main`, merging, force-push and deletes stay blocked. See [DEEPSEEK_SPLIT.md](DEEPSEEK_SPLIT.md).

### Step 3. Put the settings file in the DeepSeek folder

1. Copy `docs\deepseek-settings.example.json` to `C:\long-century-deepseek\.claude\settings.json`. Create the `.claude` folder first if it does not exist.
2. The file holds the rules: DeepSeek may read, commit and push to its own `t/` branches only. It also allows the read-only checks `git ls-remote`, `gh pr list`, `gh pr view` and `git config --get`, and the `py -3` forms of `tools/coord.py` and `tools/ledger.py`. Do not add `py` or `git checkout` to "always allow" at a prompt. It is stopped from pushing to `main`, force-pushing, deleting branches, running `rm -rf`, merging pull requests, touching the workflow files, or editing the rules and ledger files directly.
3. The file holds no secrets. Do not add your key to it.

Important: these rules are a guardrail, not a lock. The real protection is in steps 4 to 6.

### Step 4. Create a limited GitHub key

1. On GitHub, open **Settings > Developer settings > Personal access tokens > Fine-grained tokens > Generate new token**.
2. Resource owner: `PrinzKutlump`. Repository access: **Only select repositories**, choose `long-century` only.
3. Expiration: 30 days (renew when it runs out).
4. Repository permissions:
   - **Contents: Read and write** (needed to push branches)
   - **Pull requests: Read and write** (needed to open pull requests)
   - **Metadata: Read-only** (added automatically)
   - Everything else: **No access**. In particular, no Administration, no Actions write, no Secrets, no Workflows.
5. Do not give it any rights that let it merge: a pull request merge needs you, because you are the owner who merges.

Save the token in Windows, not in chat:

1. Press the Windows key, type "environment variables", open **Edit the environment variables for your account**.
2. Under **User variables**, click **New**. Name: `GH_TOKEN`. Value: the token. Click OK.

### Step 5. Store the DeepSeek key in Windows, not in chat

1. Create the DeepSeek API key on the DeepSeek platform. Put a small limit on it, or top up only a small amount (for example a few dollars) and do not link a large card balance.
2. In the same Windows environment-variables window, under **User variables**, add:
   - Name: `ANTHROPIC_AUTH_TOKEN`, Value: your DeepSeek key.
3. Click OK, then close and reopen PowerShell and Claude Code so they see it.
4. Never paste the key into a chat, a ticket, a pull request, a commit or a file. If you ever do, delete that key on the DeepSeek platform at once and create a new one.

### Step 6. Check GitHub's main-branch protection (read only)

These are the settings we checked on 7 Dec 2026 with `gh api` (read only, nothing changed):

- Required checks before merging to `main`: `quick`, `full`, `coord`. Good.
- Force pushes to `main`: not allowed. Good.
- Deleting `main`: not allowed. Good.
- Administrators are not exempt. Good.
- Approving reviews required: 0. So one merge by you is enough. This is a choice for you; if you want a second reviewer, change it in branch settings.

Check it yourself any time: **GitHub repo > Settings > Branches > main**.

### Step 7. Start DeepSeek on one small ticket

- Use the Flash model only. In every model setting the value is `deepseek-flash` (the settings file already does this). Do not pick a Pro model.
- Give DeepSeek one ticket at a time, one that carries the label `for:deepseek`.
- Say: "Read docs/DEEPSEEK_PROMPT.md and do ticket #<number>."

## Part 3: The stop rule

- One ticket at a time.
- Stop when its pull request is open. Do not start another ticket in the same run.
- If DeepSeek is stuck, or the same check fails twice, it must stop and report. You then decide.
- If you see a command you do not understand, answer **no**.
- You merge pull requests, never DeepSeek.

## Part 4: Trial plan

1. First trial: one small documentation ticket. Judge it by how many review rounds it needs and whether the review found anything serious.
2. Second trial: one small code ticket that has no shared rules logic, with the check named in the ticket.
3. Continue only if both trials need at most two review rounds and nothing was pushed outside a `t/` branch.

Reviewing is done by Claude, and you merge. If the pull request is not right, ask DeepSeek to fix it in the same branch.

## If something goes wrong

- A key appeared where it should not: revoke it on the DeepSeek platform and on GitHub at once, then make a new one.
- DeepSeek pushed to `main` or changed a rule file: GitHub should refuse; if it did not, tell the project coordinator straight away.
- Anything else: stop DeepSeek (press Esc, then close the window) and ask for help in the project thread.
