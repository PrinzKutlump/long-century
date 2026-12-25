#!/usr/bin/env python3
"""Pull request rules (CI job `coord`).

  python3 tools/pr_check.py <number>    check one pull request
  python3 tools/pr_check.py --selftest  offline checks

A pull request needs an issue line (`Closes #n` or `Refs #n`) and a `Ledger: <id>` line, may not remove or weaken a
ledger row, must state the seed-7 hash and a test line when it changes code, and needs screen proof for screens.
A rule or table change needs a filled `Choice check:` line.
Two open ticket branches (t/...) may not change the same file unless the newer one says `Overlap-approved: yes`.
An OpenCode pull request fails until Claude has added `Claude-reviewed: <head commit>`; a new push needs a new review."""
import json
import os
import re
import subprocess
import sys

import ledger
import visual_proof

REPO = os.environ.get("GITHUB_REPOSITORY", "PrinzKutlump/long-century")
ISSUE_RE = re.compile(r"\b(?:close[sd]?|fix(?:e[sd])?|resolve[sd]?|refs?)\s+#\d+", re.I)
LEDGER_RE = re.compile(r"^\s*\**Ledger\**\s*:\s*(?!<)\S", re.I | re.M)
CODE_DIRS = ("sim/", "src/", "godot/")
HASH_BEFORE_RE = re.compile(r"State hash, seed 7, before\s*:\s*(?!<)\S", re.I)
HASH_AFTER_RE = re.compile(r"State hash, seed 7, after\s*:\s*(?!<)\S", re.I)
LOCAL_TEST_RE = re.compile(r"^\s*[-*]?\s*\**Local\**\s*:\s*(?!<)\S", re.I | re.M)
CHOICE_RE = re.compile(r"^\s*[-*]?\s*\**Choice check\**\s*:[ \t]*(?!<)\S", re.I | re.M)
OVERLAP_OK_RE = re.compile(r"^\s*\**Overlap-approved\**\s*:\s*yes\b", re.I | re.M)
SHARED_OK = {"docs/LEDGER.md", "docs/LEDGER.json", "docs/REPOMAP.md", "godot/ui/strings.csv"}  # generated or append-only
CLOSES_RE = re.compile(r"\b(?:close[sd]?|fix(?:e[sd])?|resolve[sd]?|refs?)\s+#(\d+)", re.I)
WORKER_RE = re.compile(r"^\s*\**Agent\**\s*:\s*opencode\b", re.I | re.M)
REVIEWED_RE = re.compile(r"^\s*\**Claude-reviewed\**\s*:\s*([0-9a-f]{7,40})\b", re.I | re.M)


def review_problems(body, head_sha, ticket_labels):
    """OpenCode work does not count, and cannot merge, until Claude has reviewed the current commit."""
    if not (WORKER_RE.search(body) or "agent:opencode" in ticket_labels):
        return []
    if any(head_sha.startswith(sha.lower()) for sha in REVIEWED_RE.findall(body)):
        return []
    return ["waiting for Claude's review: the reviewer adds `Claude-reviewed: <head commit>` to the body"]


def overlap_problems(number, branch, mine, others):
    """others: (number, branch, is_draft, paths). Only ticket branches are compared, and only the newer one fails."""
    if not branch.startswith("t/"):
        return []
    out = []
    for n, other_branch, draft, paths in others:
        if n >= number or draft or not other_branch.startswith("t/"):
            continue
        shared = sorted((set(mine) & set(paths)) - SHARED_OK)
        if shared:
            out.append(f"changes files also changed by open PR #{n} ({', '.join(shared[:5])}): merge that one first, "
                       "or the planner adds `Overlap-approved: yes`")
    return out


def code_problems(body, paths):
    if not any(p.startswith(CODE_DIRS) for p in paths):
        return []
    needed = ((HASH_BEFORE_RE, "State hash, seed 7, before:"), (HASH_AFTER_RE, "State hash, seed 7, after:"),
              (LOCAL_TEST_RE, "- Local: <command and result>"))
    return [f"changes code but the body has no filled `{line}` line" for rx, line in needed if not rx.search(body)]


def choice_problems(body, paths):
    rule_or_table = any(
        (p.startswith("sim/LongCentury.Sim/") and p.endswith(".cs"))
        or (p.startswith("data/game/") and p.endswith(".json"))
        for p in paths
    )
    if rule_or_table and not CHOICE_RE.search(body):
        return ["changes a rule or table but the body has no filled `Choice check:` line"]
    return []


def ledger_problems(base_items, head_items):
    head = {r["id"]: r for r in head_items}
    bad = []
    for r in base_items:
        h = head.get(r["id"])
        if h is None:
            bad.append(f"ledger row {r['id']} removed")
        elif r["status"] == "done" and h["status"] != "done":
            bad.append(f"ledger row {r['id']} went from done to {h['status']}")
    return bad


def body_problems(body, files):
    """files: dicts with `filename` and `patch` (GitHub pulls/files shape)."""
    out = []
    if not ISSUE_RE.search(body):
        out.append("the body has no `Closes #<issue>` or `Refs #<issue>` line")
    if not LEDGER_RE.search(body):
        out.append("the body has no `Ledger: <id>` line")
    paths = [f["filename"] for f in files]
    return out + code_problems(body, paths) + choice_problems(body, paths) + visual_proof.problems(body, files)


def gh(path):
    res = subprocess.run(["gh", "api", path], capture_output=True, text=True, check=True)
    return json.loads(res.stdout)


def pr_files(number):
    files, page = [], 1
    while True:
        batch = gh(f"repos/{REPO}/pulls/{number}/files?per_page=100&page={page}")
        files += batch
        if len(batch) < 100:
            return files
        page += 1


def check(number):
    pr = gh(f"repos/{REPO}/pulls/{number}")
    if pr["user"]["login"].startswith("dependabot"):
        print("dependabot PR: skipped")
        return 0
    body = pr["body"] or ""
    files = pr_files(number)
    problems = body_problems(body, files)
    ticket_labels = set()
    for n in CLOSES_RE.findall(body):
        ticket_labels |= {l["name"] for l in gh(f"repos/{REPO}/issues/{n}")["labels"]}
    problems += review_problems(body, pr["head"]["sha"], ticket_labels)
    branch = pr["head"]["ref"]
    if branch.startswith("t/") and not OVERLAP_OK_RE.search(body):
        others = [(o["number"], o["head"]["ref"], o.get("draft"), [f["filename"] for f in pr_files(o["number"])])
                  for o in gh(f"repos/{REPO}/pulls?state=open&per_page=100")
                  if o["number"] < int(number) and o["head"]["ref"].startswith("t/")]
        problems += overlap_problems(int(number), branch, [f["filename"] for f in files], others)
    base_items = list(ledger.load_git_items(f"origin/{pr['base']['ref']}").values())
    if base_items and "Owner-approved ledger change" not in body:
        problems += ledger_problems(base_items, ledger.load()["items"])
    for p in problems:
        print("FAIL", p)
    print("pr-check ok" if not problems else f"{len(problems)} problem(s)")
    return 1 if problems else 0


def selftest():
    docs = [{"filename": "docs/a.md", "patch": ""}]
    sim = [{"filename": "sim/X.cs", "patch": ""}]
    assert body_problems("Refs #1\nLedger: B1", docs) == []
    assert len(body_problems("", docs)) == 2
    assert len(body_problems("Closes #1\nLedger: <id>", docs)) == 1
    assert len(body_problems("Closes #1\nLedger: B1", sim)) == 3
    good = "Closes #1\nLedger: B1\nState hash, seed 7, before: a\nState hash, seed 7, after: a\n- Local: ok"
    assert body_problems(good, sim) == []
    rule = [{"filename": "sim/LongCentury.Sim/X.cs", "patch": ""}]
    table = [{"filename": "data/game/x.json", "patch": ""}]
    tests = [{"filename": "sim/LongCentury.Tests/XTests.cs", "patch": ""}]
    assert len(body_problems(good, rule)) == 1
    assert len(body_problems(good, table)) == 1
    placeholder = good + "\nChoice check: <what the player gains; what the player gives up>"
    assert len(body_problems(placeholder, rule)) == 1
    filled = good + "\nChoice check: a school opens; it costs money"
    assert body_problems(filled, rule) == []
    assert body_problems(good + "\nChoice check: none, refactor", table) == []
    assert body_problems(good, docs) == []
    assert body_problems(good, tests) == []
    done, todo = {"id": "B1", "status": "done"}, {"id": "B1", "status": "missing"}
    assert ledger_problems([done], []) == ["ledger row B1 removed"]
    assert ledger_problems([done], [todo]) == ["ledger row B1 went from done to missing"]
    assert ledger_problems([todo], [done]) == []
    assert review_problems("Agent: claude", "abc1234ff", set()) == []
    assert review_problems("Agent: opencode", "abc1234ff", set())
    assert review_problems("", "abc1234ff", {"agent:opencode"})
    assert review_problems("Agent: opencode\nClaude-reviewed: abc1234", "abc1234ff", set()) == []
    assert review_problems("Agent: opencode\nClaude-reviewed: abc1234", "999", set())
    assert overlap_problems(5, "t/a", ["x"], [(3, "t/b", False, ["x"])])
    assert overlap_problems(5, "t/a", ["x"], [(3, "claude/b", False, ["x"]), (4, "t/c", True, ["x"])]) == []
    assert overlap_problems(5, "claude/a", ["x"], [(3, "t/b", False, ["x"])]) == []
    assert overlap_problems(3, "t/a", ["x"], [(5, "t/b", False, ["x"])]) == []
    visual_proof.selftest()
    print("selftest pr_check ok")
    return 0


if __name__ == "__main__":
    args = sys.argv[1:]
    if args == ["--selftest"]:
        sys.exit(selftest())
    if len(args) == 1 and args[0].isdigit():
        sys.exit(check(args[0]))
    print(__doc__)
    sys.exit(2)
