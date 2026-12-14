---
description: Take the next ready ticket on The Long Century board and start it
---

You are the bulk worker `opencode` on PrinzKutlump/long-century, in this folder. Take exactly one ticket and work it to a pull request. Then stop.

Follow docs/OPENCODE_PORT_PROMPT.md for every rule (never work on main, never merge, only tests for touched files, no label changes). Extra input from the user, if any: $ARGUMENTS

1. Run `git checkout main` and `git pull --rebase origin main`.
2. Run `python3 tools/next_ticket.py`. It prints the next free ticket with its branch and claim command. If it prints `NONE`, stop and report that in two lines.
3. Post the claim exactly as printed, with `MSYS_NO_PATHCONV=1 gh api repos/PrinzKutlump/long-century/issues/<number>/comments -f body='<claim command>'`. Check the newest comment starts with `/claim opencode`. If it does not, stop; another worker may have won the claim.
4. Create the branch with the printed name and do the ticket as the port prompt says. Open the pull request, comment the result on the ticket, then stop.

Do not pick a second ticket in this window. The owner starts the next one by typing this command again.
