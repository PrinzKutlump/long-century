"""Pure checks for tools/coord.py (docs/COORDINATION.md §3, §8). No GitHub calls here, so `--selftest` runs offline.

  python3 tools/coord.py --selftest      fixture checks for everything in this file
"""
import os, re

FILES_RE = re.compile(r"^\s*\**Files\**\s*:\s*(.+)$", re.I | re.M)  # bold **Files:** too (planner, 12 Dec 2026)
DEPS_RE = re.compile(r"^\s*\**(?:Depends on|Dependencies)\**\s*:\s*(.+)$", re.I | re.M)  # also **Dependencies:** (12 Dec 2026)
OVERLAP_OK_RE = re.compile(r"^\s*\**Overlap-approved\**\s*:\s*yes\b", re.I | re.M)
READY_POOL_MIN = 4  # audit warns below this many unblocked, unclaimed, file-disjoint Ready port tickets (B206)
# Workers per for: label (owner, 12 Dec 2026: up to about 9 at once, Codex 6-7 plus 2 OpenCode). Each warns below its count.
# Override with env COORD_SLOTS_CODEX / COORD_SLOTS_OPENCODE (integers).
WORKER_SLOTS = {"for:codex": int(os.environ.get("COORD_SLOTS_CODEX", 6)),
                "for:opencode": int(os.environ.get("COORD_SLOTS_OPENCODE", 2))}
PAUSED = ("paused:js", "paused:port-first")


def labels(issue):
    return {x["name"] for x in issue.get("labels", [])}


def prio(issue):
    ls = labels(issue)
    for p in ("p1", "p2", "p3"):
        if p in ls:
            return int(p[1])
    return 4


def ticket_files(issue):
    """Paths from the ticket's `Files:` line. Strips backticks, notes and trailing dots, but keeps a leading dot (`.github/...`)."""
    m = FILES_RE.search(issue.get("body") or "")
    if not m:
        return set()
    out = set()
    for part in re.split(r",|\band\b", m.group(1)):
        path = part.split(" (")[0].strip(" `*_;").rstrip(". `*_;")
        if path and ("/" in path or "." in path):
            out.add(path)
    return out


def open_blockers(issue, open_numbers):
    """Open issue numbers named by the ticket's `Depends on:` line (a closed or merged one does not block)."""
    m = DEPS_RE.search(issue.get("body") or "")
    if not m:
        return []
    nums = [int(n) for n in re.findall(r"#(\d+)", m.group(1))]
    return [n for n in nums if n in open_numbers and n != issue["number"]]


def claim_overlaps(tickets):
    """Pairs of claimed tickets whose Files lists share a path."""
    files = {t["number"]: ticket_files(t) for t in tickets}
    files = {k: v for k, v in files.items() if v}
    nums, out = sorted(files), []
    for i, a in enumerate(nums):
        for b in nums[i + 1:]:
            shared = files[a] & files[b]
            if shared:
                out.append(f"#{a} and #{b} share " + ", ".join(sorted(shared)))
    return out


def file_overlaps(tickets, pr_files):
    """Claim-vs-claim overlaps, plus a claimed ticket against another open PR's changed files.

    pr_files: {pr number: {"ticket": linked number or None, "files": set}}.
    """
    out = set(claim_overlaps(tickets))
    files = {t["number"]: ticket_files(t) for t in tickets}
    for pr, data in sorted(pr_files.items()):
        for n, paths in files.items():
            if n == data.get("ticket"):
                continue
            shared = paths & data.get("files", set())
            if shared:
                out.add(f"#{n} and PR #{pr} share " + ", ".join(sorted(shared)))
    return sorted(out)


def ready_pool(tickets, open_numbers, pr_linked, claimed_files):
    """Greedy list of Ready port tickets that can start now: unclaimed, unblocked, no open PR, and file-disjoint
    from the active claims and from each other. A ticket with no Files line cannot be shown disjoint, so it is skipped."""
    ready = [t for t in tickets
             if "ready" in labels(t) and not labels(t) & ({"claimed", "blocked"} | set(PAUSED))
             and t["number"] not in pr_linked and not open_blockers(t, open_numbers)]
    ready.sort(key=lambda t: (prio(t), t["number"]))
    taken, pool = set(claimed_files), []
    for t in ready:
        files = ticket_files(t)
        if not files or files & taken:
            continue
        pool.append(t)
        taken |= files
    return pool


def pool_shortfalls(pool):
    """Lines for worker labels whose ready pool is smaller than their worker count (WORKER_SLOTS)."""
    out = []
    for label, slots in WORKER_SLOTS.items():
        have = sum(1 for t in pool if label in labels(t))
        if have < slots:
            out.append(f"{label}: {have} ready port ticket(s) for {slots} worker(s)")
    return out


def command_text(text):
    """First line of a comment with markdown decoration removed, so `**/release**` or a leading space still count."""
    lines = (text or "").strip().splitlines()
    return re.sub(r"^[\s*_`>#-]+", "", lines[0]) if lines else ""


def selftest():
    def t(n, body="", labs=(), title="x"):
        return {"number": n, "title": title, "body": body, "labels": [{"name": x} for x in labs]}

    assert ticket_files(t(1, "Files: `.github/workflows/coord.yml`, `tools/coord.py` (new).")) == \
        {".github/workflows/coord.yml", "tools/coord.py"}, "leading dot kept"
    assert ticket_files(t(2, "Files: tools/a.py and `docs/x.md`.")) == {"tools/a.py", "docs/x.md"}
    assert open_blockers(t(3, "**Depends on:** #751 (merged) and #998 (GD17c)."), {998}) == [998]
    assert open_blockers(t(4, "Depends on: #5"), {6}) == []
    assert claim_overlaps([t(5, "Files: a/b.py", ["claimed"]), t(6, "Files: a/b.py, c/d.py", ["claimed"])]) == \
        ["#5 and #6 share a/b.py"]
    assert command_text("**/release** done") == "/release** done"
    assert command_text("  /claim claude t/x") == "/claim claude t/x"
    assert command_text("") == ""
    assert pool_shortfalls([t(30, "Files: a.py", ["ready", "for:codex"])]) == \
        ["for:codex: 1 ready port ticket(s) for 6 worker(s)", "for:opencode: 0 ready port ticket(s) for 2 worker(s)"]
    a = t(10, "Files: a.py", ["ready", "p2"])
    b = t(11, "Files: a.py", ["ready", "p1"])
    c = t(12, "Files: c.py", ["ready", "p3"])
    d = t(13, "Files: d.py\nDepends on: #99", ["ready", "p1"])
    e = t(14, "Files: e.py", ["ready", "p1", "paused:port-first"])
    f = t(15, "Files: f.py", ["ready", "p1"])
    pool = ready_pool([a, b, c, d, e, f], {99, 10, 11, 12, 13, 14, 15}, pr_linked={15}, claimed_files={"z.py"})
    assert [x["number"] for x in pool] == [11, 12], [x["number"] for x in pool]
    assert ready_pool([t(16, "", ["ready"])], set(), set(), set()) == [], "no Files line: not counted"
    assert file_overlaps([t(20, "Files: q.py", ["claimed"])], {7: {"ticket": None, "files": {"q.py"}}}) == \
        ["#20 and PR #7 share q.py"]
    print("selftest ok")
    return 0
