#!/usr/bin/env python3
"""Pick the next ticket a worker may claim (read-only unless --claim is given).

  python3 tools/next_ticket.py            print the next claimable ticket and its claim command
  python3 tools/next_ticket.py --claim    claim it for opencode and print it; safe with several windows
  python3 tools/next_ticket.py --json     the same as JSON (number, title, branch, files)
  python3 tools/next_ticket.py --count N  list up to N tickets, in claim order

The rules are the ones in docs/COORDINATION.md section 5 and tools/coord_checks.py ready_pool:
a Ready ticket with no claim, no blocker, no open PR, no paused label, and Files that do not
overlap an active claim or an earlier pick. Priority p1 before p2 before p3, then lowest number.
Exit code 0 when a ticket was found, 1 when none is ready (the worker should stop and report).
"""
import argparse
import json
import os
import re
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import coord  # noqa: E402
from coord_checks import claim_winner, labels, ready_pool, ticket_files  # noqa: E402


ID_PREFIX_RE = re.compile(r"^\s*([A-Za-z]{1,4}\d+[a-z]?(?:-[a-z])?)\b[:\s]*")


def split_title(title):
    """('gd17c-a', 'campaign month speed') from 'GD17c-a: campaign month speed'; (None, title) when no id leads."""
    m = ID_PREFIX_RE.match(title)
    if not m:
        return None, title
    return m.group(1).lower(), title[m.end():]


def slug(text):
    """Short branch slug: 'campaign month speed' -> 'campaign-month-speed' (at most six words)."""
    words = re.sub(r"[^a-z0-9]+", "-", text.lower()).strip("-").split("-")
    return "-".join(words[:6]).strip("-") or "ticket"


def candidates(count):
    issues, prs, tickets, _asks = coord.gather()
    open_numbers = {i["number"] for i in issues}
    pr_linked = coord.open_pr_tickets(prs)
    claimed = [t for t in tickets if "claimed" in labels(t)]
    # A ticket whose pull request is still open keeps its files taken too, so a second window never gets a file that an
    # unmerged pull request already changes (night runs, 25 Dec 2026).
    in_review = [t for t in tickets if t["number"] in pr_linked]
    claimed_files = set().union(*(ticket_files(t) for t in claimed + in_review)) if (claimed or in_review) else set()
    # The same gate /claim uses (coord.claim_refusal): Needs labels resolve to numbers, unresolved labels block.
    needs = coord.needs_resolution(tickets)
    pool = ready_pool(tickets, open_numbers, pr_linked, claimed_files, needs)
    out = []
    for t in pool[:count]:
        tid, rest = split_title(t["title"])
        branch = f"t/{tid}-{slug(rest)}" if tid else f"t/{t['number']}-{slug(rest)}"
        out.append({
            "number": t["number"],
            "title": t["title"],
            "priority": next((l for l in labels(t) if re.fullmatch(r"p[123]", l)), "p3"),
            "branch": branch,
            "files": sorted(ticket_files(t)),
            "claim": f"/claim opencode {branch}",
            **({"hard": True} if "hard" in labels(t) else {}),
        })
    return out


def claim(picks, agent="opencode", wait=6, tries=30):
    """Post /claim on the first pick this window can win. The oldest /claim since the last release wins (coord.claim_winner),
    so two windows that pick the same ticket never both keep it. Returns the pick, or None when none could be claimed."""
    for p in picks:
        issue = f"repos/{coord.REPO}/issues/{p['number']}"
        mine = coord.gh(f"{issue}/comments", "--input", "-", data={"body": f"/claim {agent} {p['branch']}"})["id"]
        for _ in range(tries):
            if claim_winner(coord.paged(f"issues/{p['number']}/comments")) != mine:
                break  # another window was first
            if "claimed" in labels(coord.gh(issue)):
                return p
            time.sleep(wait)
        else:  # the coordination job never accepted it: give the ticket back
            coord.gh(f"{issue}/comments", "--input", "-", data={"body": "/release claim was not accepted"})
    return None


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--json", action="store_true")
    ap.add_argument("--count", type=int, default=1)
    ap.add_argument("--claim", action="store_true")
    args = ap.parse_args()
    picks = candidates(10 if args.claim else max(1, args.count))
    if args.claim:
        won = claim(picks)
        picks = [won] if won else []
    if args.json:
        print(json.dumps(picks, indent=2))
    elif not picks:
        print("NONE: no Ready ticket is free and file-disjoint. Stop and report.")
    else:
        for p in picks:
            print(f"#{p['number']} [{p['priority']}] {p['title']}")
            print(f"  branch: {p['branch']}")
            print(f"  files:  {', '.join(p['files']) or '(none listed)'}")
            print(f"  claim:  {'DONE, this window owns it' if args.claim else p['claim']}")
            if p.get("hard"):
                print("  hard:   yes, hand it to the `strong` subagent")
    return 0 if picks else 1


if __name__ == "__main__":
    # Windows consoles default to cp1252 and fail on ticket titles with non-Latin or dash characters
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="replace")
    sys.exit(main())
