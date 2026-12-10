"""Agent routing statistics (docs/AGENT_OPS.md sections 6, 7 and 9): STAT1, #700.

Counts merged, reworked and rejected pull requests per `model:` label and ticket type
(the letters before the number in the linked ticket's title, for example QUE in QUE1).

  python3 tools/agent_stats.py [--days 30]

Reads GitHub through `gh api ... --jq`; writes nothing and stores no tokens or logins.
Reworked = a merged PR with review comments, ordinary comments or more than one commit.
Rejected = a PR closed without being merged.
"""
import json, os, re, subprocess, sys
from datetime import datetime, timedelta, timezone

REPO = os.environ.get("GITHUB_REPOSITORY", "PrinzKutlump/long-century")
CLOSE_RE = re.compile(r"(?:close[sd]?|fix(?:e[sd])?|resolve[sd]?)\s+#(\d+)", re.I)
TYPE_RE = re.compile(r"^\s*([A-Z]{2,4})\d")
PR_FIELDS = '.[] | {number, merged_at, closed_at, updated_at, body}'
ISSUE_FIELDS = '.[] | select(.pull_request == null) | {number, title, labels: [.labels[].name]}'
GRAPHQL_BATCH = 40


def gh(*args):
    r = subprocess.run(["gh", "api", *args], capture_output=True, text=True, encoding="utf-8")
    if r.returncode:
        raise SystemExit(f"gh api {' '.join(args[:1])} failed: {r.stderr.strip()[:300]}")
    return r.stdout


def rows(path, jq):
    return [json.loads(line) for line in gh(path, "--jq", jq).splitlines() if line.strip()]


def closed_prs(cutoff):
    """Closed PRs updated since cutoff, newest first, stopping when a page is older."""
    out, page = [], 1
    while True:
        chunk = rows(f"repos/{REPO}/pulls?state=closed&sort=updated&direction=desc&per_page=100&page={page}", PR_FIELDS)
        out += chunk
        if len(chunk) < 100 or not chunk[-1].get("updated_at") or chunk[-1]["updated_at"] < cutoff:
            return [p for p in out if (p.get("closed_at") or "") >= cutoff]
        page += 1


def all_issues():
    """Every issue (not PR) as number -> (title, labels), in one paged gh api call."""
    out = gh(f"repos/{REPO}/issues?state=all&per_page=100", "--paginate", "--jq", ISSUE_FIELDS)
    items = [json.loads(line) for line in out.splitlines() if line.strip()]
    return {i["number"]: (i["title"], i["labels"]) for i in items}


def pr_activity(numbers):
    """Commits, comments and reviews per PR, batched through one GraphQL call per 40 PRs."""
    owner, name = REPO.split("/")
    out = {}
    for start in range(0, len(numbers), GRAPHQL_BATCH):
        batch = numbers[start:start + GRAPHQL_BATCH]
        parts = " ".join(
            f'p{n}: pullRequest(number:{n}) {{ commits(first:1) {{ totalCount }} '
            f'comments(first:1) {{ totalCount }} reviews(first:1) {{ totalCount }} }}'
            for n in batch)
        query = f'query {{ repository(owner:"{owner}", name:"{name}") {{ {parts} }} }}'
        r = subprocess.run(["gh", "api", "graphql", "-f", f"query={query}"],
                           capture_output=True, text=True, encoding="utf-8")
        if r.returncode:
            raise SystemExit(f"gh api graphql failed: {r.stderr.strip()[:300]}")
        data = (json.loads(r.stdout) or {}).get("data", {}).get("repository", {})
        for n in batch:
            node = data.get(f"p{n}") or {}
            out[n] = {k: ((node.get(k) or {}).get("totalCount") or 0)
                      for k in ("commits", "comments", "reviews")}
    return out


def reworked(activity):
    return activity["commits"] > 1 or activity["comments"] > 0 or activity["reviews"] > 0


def main(args):
    days = 30
    if "--days" in args and args.index("--days") + 1 < len(args):
        days = int(args[args.index("--days") + 1])
    now = datetime.now(timezone.utc)
    cutoff = (now - timedelta(days=days)).strftime("%Y-%m-%dT%H:%M:%SZ")
    prs = closed_prs(cutoff)
    meta = all_issues()
    activity = pr_activity([p["number"] for p in prs])
    stats = {}
    for pr in prs:
        m = CLOSE_RE.search(pr.get("body") or "")
        number = int(m.group(1)) if m else None
        title, labels = meta.get(number, ("", []))
        model = next((l[6:] for l in labels if l.startswith("model:")), "unlabelled")
        prefix = TYPE_RE.match(title)
        kind = prefix.group(1) if prefix else ("no-ticket" if not number else "untitled")
        s = stats.setdefault((model, kind), [0, 0, 0])
        if pr.get("merged_at"):
            s[0] += 1
            if reworked(activity.get(pr["number"], {"commits": 0, "comments": 0, "reviews": 0})):
                s[1] += 1
        else:
            s[2] += 1
    head = ("Model", "Type", "Merged", "Reworked", "Rejected")
    body = [head] + [(m, k, str(v[0]), str(v[1]), str(v[2])) for (m, k), v in sorted(stats.items())]
    totals = [sum(v[i] for v in stats.values()) for i in range(3)]
    body.append(("TOTAL", "", str(totals[0]), str(totals[1]), str(totals[2])))
    widths = [max(len(r[i]) for r in body) for i in range(len(head))]
    fmt = lambda r: "  ".join(c.ljust(widths[i]) for i, c in enumerate(r)).rstrip()
    print(f"Agent routing stats, last {days} days (from {cutoff[:10]}). "
          "Reworked: merged with review comments, ordinary comments or more than one commit. "
          "Rejected: closed without merge.")
    for i, r in enumerate(body):
        print(fmt(r))
        if i == 0:
            print("  ".join("-" * w for w in widths))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
