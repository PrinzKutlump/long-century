"""Rules for closing tickets from merged pull requests and for the filing check (22 Dec 2026).
Pure functions: tools/coord.py does the GitHub calls. Tests: tools/test_coord_close.py."""
import re

from coord_checks import APPEND_ONLY, PATH_TOKEN_RE, ticket_files


CLOSE_REF_RE = re.compile(r"(?:close[sd]?|fix(?:e[sd])?|resolve[sd]?)\s+#(\d+)", re.I)  # the words pr-check reads
CLOSE_SWEEP_DAYS = 7  # a merged PR older than this no longer closes a ticket (a reopened ticket stays open)


def closing_tickets(pr, open_ticket_numbers, now=None):
    """Open ticket numbers that a merged pull request closes (22 Dec 2026). Never for a PR closed without merging,
    never for a `Refs #n` line, never for a merge older than CLOSE_SWEEP_DAYS. `now` is a datetime for tests."""
    from datetime import datetime, timedelta, timezone
    merged = (pr or {}).get("merged_at")
    if not merged:
        return []
    now = now or datetime.now(timezone.utc)
    stamp = datetime.fromisoformat(merged.replace("Z", "+00:00"))
    if now - stamp > timedelta(days=CLOSE_SWEEP_DAYS):
        return []
    nums = {int(n) for n in CLOSE_REF_RE.findall(pr.get("body") or "")}
    return sorted(n for n in nums if n in open_ticket_numbers and n != pr.get("number"))


def filing_problems(issue, related):
    """Why a newly filed ticket should not stay Ready (22 Dec 2026). related: other tickets, open or closed, that share a
    test file with this one (found by search). 1. The body is empty or only file paths. 2. A test file in its Files line is
    also in the Files line of another ticket. Pure: the caller does the GitHub search."""
    body = issue.get("body") or ""
    out = []
    if len(re.findall(r"[A-Za-z]{2,}", PATH_TOKEN_RE.sub(" ", body))) < 3:
        out.append("the body is empty or only a file path; write what the ticket changes and why")
    mine = {f for f in ticket_files(issue) if "test" in f.lower() and f not in APPEND_ONLY}
    for o in related:
        if o.get("number") == issue.get("number"):
            continue
        dup = sorted(mine & ticket_files(o))
        if dup:
            state = o.get("state", "open")
            out.append(f"test file `{dup[0]}` is already in the Files line of #{o['number']} ({state}); "
                       "check that ticket before filing a repeat")
            break
    return out
