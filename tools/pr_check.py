#!/usr/bin/env python3
"""Pull request rules (CI job `coord`).

  python3 tools/pr_check.py <number>    check one pull request
  python3 tools/pr_check.py --selftest  offline checks

A pull request needs an issue line (`Closes #n` or `Refs #n`) and a `Ledger: <id>` line, may not remove or weaken a
ledger row, must state the seed-7 hash and a test line when it changes code, and needs screen proof for screens."""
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


def code_problems(body, paths):
    if not any(p.startswith(CODE_DIRS) for p in paths):
        return []
    needed = ((HASH_BEFORE_RE, "State hash, seed 7, before:"), (HASH_AFTER_RE, "State hash, seed 7, after:"),
              (LOCAL_TEST_RE, "- Local: <command and result>"))
    return [f"changes code but the body has no filled `{line}` line" for rx, line in needed if not rx.search(body)]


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
    return out + code_problems(body, [f["filename"] for f in files]) + visual_proof.problems(body, files)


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
    problems = body_problems(body, pr_files(number))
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
    done, todo = {"id": "B1", "status": "done"}, {"id": "B1", "status": "missing"}
    assert ledger_problems([done], []) == ["ledger row B1 removed"]
    assert ledger_problems([done], [todo]) == ["ledger row B1 went from done to missing"]
    assert ledger_problems([todo], [done]) == []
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
