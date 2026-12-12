"""Weekly speed digest for `coord.py speed` (B206, owner approved 12 Dec 2026).

Three numbers over the last 7 days, from closed pull requests:
- port PRs merged (branch `t/gd<n>-...`, Godot port tickets) and the average per day;
- claim-to-merge time, median: from the newest `/claim` on the linked ticket to the merge;
- rework rate: PRs closed unmerged, or merged while a check run on their head had failed, over all PRs closed.

`speed_text` is pure; `cmd_speed` makes the GitHub calls, or reads fixture JSON with --sample (no calls).
Sample JSON: {"closed": [PR objects], "claims": {"<ticket>": "<ISO time>"}, "failed": [PR numbers]}.
"""
import json, re, statistics, sys
from datetime import datetime, timedelta, timezone

WINDOW_DAYS = 7
PORT_BRANCH = re.compile(r"^t/gd\d", re.I)
CLOSES_RE = re.compile(r"(?:close[sd]?|fix(?:e[sd])?|resolve[sd]?)\s+#(\d+)", re.I)
MAX_CALLS = 60  # per digest: claim lookups and check-run lookups, so the weekly run stays quick


def stamp(value):
    try:
        return datetime.fromisoformat((value or "").replace("Z", "+00:00"))
    except ValueError:
        return None


def linked_ticket(pr):
    m = CLOSES_RE.search(pr.get("body") or "")
    return int(m.group(1)) if m else None


def speed_text(closed_prs, claim_at, failed, now):
    """About 80 words. closed_prs: PR dicts; claim_at: {ticket number: datetime}; failed: PR numbers with failed checks."""
    cutoff = now - timedelta(days=WINDOW_DAYS)
    recent = [p for p in closed_prs if stamp(p.get("closed_at")) and stamp(p["closed_at"]) >= cutoff]
    port = [p for p in recent if p.get("merged_at") and PORT_BRANCH.match(p.get("head", {}).get("ref", ""))]
    hours = []
    for p in port:
        t = linked_ticket(p)
        if t in claim_at and stamp(p["merged_at"]):
            hours.append((stamp(p["merged_at"]) - claim_at[t]).total_seconds() / 3600)
    rework = [p for p in recent if not p.get("merged_at") or p["number"] in failed]
    unmerged = sum(1 for p in recent if not p.get("merged_at"))
    parts = [
        f"Speed digest for {now:%Y-%m-%d} (last {WINDOW_DAYS} days).",
        f"Port PRs merged: {len(port)} ({len(port) / WINDOW_DAYS:.1f} a day).",
        (f"Claim to merge, median: {statistics.median(hours):.1f} h over {len(hours)} PR(s)." if hours
         else "Claim to merge: no port PR with a claim in the window."),
        (f"Rework: {len(rework)} of {len(recent)} closed PRs ({100 * len(rework) / len(recent):.0f}%): "
         f"{unmerged} closed unmerged, {len(rework) - unmerged} merged after failed checks."
         if recent else "Rework: no PR closed in the window."),
    ]
    return " ".join(parts)


def cmd_speed(sample=None):
    import coord  # the GitHub helpers and claim lookup live in coord.py
    now = datetime.now(timezone.utc)
    if sample:
        text = sys.stdin.read() if sample == "-" else open(sample, encoding="utf-8").read()
        data = json.loads(text)
        closed = data.get("closed") or []
        claim_at = {int(k): stamp(v) for k, v in (data.get("claims") or {}).items()}
        failed = set(data.get("failed") or [])
    else:
        closed = coord.gh(f"repos/{coord.REPO}/pulls?state=closed&sort=updated&direction=desc&per_page=100") or []
        cutoff = now - timedelta(days=WINDOW_DAYS)
        recent = [p for p in closed if stamp(p.get("closed_at")) and stamp(p["closed_at"]) >= cutoff]
        calls = 0
        claim_at, failed = {}, set()
        for p in recent:
            if calls >= MAX_CALLS:
                break
            t = linked_ticket(p)
            if p.get("merged_at") and PORT_BRANCH.match(p["head"]["ref"]) and t:
                calls += 1
                c = coord.last_claim(t)
                if c:
                    claim_at[t] = stamp(c[2])
            calls += 1
            runs = (coord.gh(f"repos/{coord.REPO}/commits/{p['head']['sha']}/check-runs?per_page=100") or {}).get("check_runs", [])
            if any(r.get("conclusion") in ("failure", "timed_out") for r in runs):
                failed.add(p["number"])
    print(speed_text(closed, claim_at, failed, now))
    return 0
