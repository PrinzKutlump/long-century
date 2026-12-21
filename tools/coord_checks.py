"""Pure checks for tools/coord.py (docs/COORDINATION.md §3, §8). No GitHub calls here, so `--selftest` runs offline.

  python3 tools/coord.py --selftest      fixture checks for everything in this file
"""
import os, re

APPEND_ONLY = {"godot/ui/strings.csv"}  # many tickets add rows at the end; never counts as an overlap (B462)
FILES_RE = re.compile(r"^\s*(?:[-*]\s+)?\**Files\**\s*:\s*(.+)$", re.I | re.M)  # bold **Files:** too (planner, 12 Dec 2026)
DEPS_RE = re.compile(r"^\s*\**(?:Depends on|Dependencies)\**\s*:\s*(.+)$", re.I | re.M)  # also **Dependencies:** (12 Dec 2026)
OVERLAP_OK_RE = re.compile(r"^\s*\**Overlap-approved\**\s*:\s*yes\b", re.I | re.M)
# One pool for every worker (B211, owner 12 Dec 2026): any worker takes the first ready ticket, and the first /claim wins.
# The audit warns when the ready pool is smaller than the number of workers. Override with env COORD_WORKERS (integer).
WORKERS = int(os.environ.get("COORD_WORKERS", 9))
PAUSED = ("paused:js", "paused:port-first")
NEEDS_OWNER_LABEL = "needs-owner"
# `Ledger: A5` in a body, or the issue form's "### Ledger" heading followed by its answer (B427: moved here from coord.py)
LEDGER_RE = re.compile(r"^\s*(?:\**Ledger\**\s*:|###\s*Ledger\s*\n+)\s*(?:Ledger\s*:\s*)?(.+)$", re.I | re.M)
ID_RE = re.compile(r"\b([AB]\d{1,3})\b")
PLAN_LINE_RE = re.compile(r"^\s*\**Ledger\**\s*:\s*plan\b(.*)$", re.I | re.M)  # `Ledger: plan GD17`
# Owner request issues open on 20 Dec 2026 that may skip the ledger-row or plan-ID rule. None were open, so the list is empty.
OWNER_ASK_GRANDFATHERED = frozenset()
CODE_DIRS = ("sim/", "src/", "godot/")  # a PR changing these needs the seed-7 hash lines and a test line (B427)
HASH_BEFORE_RE = re.compile(r"State hash, seed 7, before\s*:\s*(?!<)\S", re.I)
HASH_AFTER_RE = re.compile(r"State hash, seed 7, after\s*:\s*(?!<)\S", re.I)
LOCAL_TEST_RE = re.compile(r"^\s*[-*]?\s*\**Local\**\s*:\s*(?!<)\S", re.I | re.M)  # template: `- Local: <command and result>`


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
    for part in re.split(r",|;|\band\b", m.group(1)):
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
    files = {t["number"]: ticket_files(t) - APPEND_ONLY for t in tickets}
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
    files = {t["number"]: ticket_files(t) - APPEND_ONLY for t in tickets}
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
        if not files or (files - APPEND_ONLY) & taken:
            continue
        pool.append(t)
        taken |= files - APPEND_ONLY
    return pool


def dependency_numbers(issue):
    """Every issue number named on the ticket's `Depends on:` line."""
    m = DEPS_RE.search(issue.get("body") or "")
    return [int(n) for n in re.findall(r"#(\d+)", m.group(1))] if m else []


def claim_refusal(issue, open_dep_numbers):
    """Why /claim must refuse this ticket, or None. open_dep_numbers: the Depends on numbers that are still open."""
    ls = labels(issue)
    if "ready" not in ls:
        return "the ticket is not labelled `ready`"
    paused = sorted(l for l in ls if l.startswith("paused:"))
    if paused:
        return "the ticket is labelled " + ", ".join(f"`{l}`" for l in paused)
    if "blocked" in ls:
        return "the ticket is labelled `blocked`"
    if NEEDS_OWNER_LABEL in ls:
        return "the ticket is labelled `needs-owner` and waits for the owner"
    deps = open_blockers(issue, open_dep_numbers)
    if deps:
        return "the ticket depends on open " + ", ".join(f"#{n}" for n in deps)
    return None


def plan_id(body):
    """The ID after `Ledger: plan` in a body, without decoration; "" when there is no such line."""
    m = PLAN_LINE_RE.search(body or "")
    words = m.group(1).split() if m else []
    return words[0].strip("`*_.,;:()") if words else ""


PLAN_RELEASE_RE = re.compile(r"^[ \t]*\**Plan\**[ \t]*:[ \t]*(.+)$", re.I | re.M)  # `Plan: <system> > <feature> · phase <n>`


def plan_line(body):
    """The value of the `Plan:` line (owner 21 Dec 2026), or "" when there is none or it is still the template placeholder."""
    m = PLAN_RELEASE_RE.search(body or "")
    value = m.group(1).strip().strip("*_` ") if m else ""
    return "" if not value or value.startswith("<") else value


def plan_id_in(plan_text, pid):
    """True when pid appears as a whole token (GD17 does not match GD170 or GD17c) in the plan text."""
    return bool(pid) and re.search(r"(?<![A-Za-z0-9])" + re.escape(pid) + r"(?![A-Za-z0-9])", plan_text or "") is not None


def ask_has_home(body, known_ids, plan_text):
    """An owner request is placed when its Ledger line names a known ledger row or a plan ID in the plan."""
    m = LEDGER_RE.search(body or "")
    if m and set(ID_RE.findall(m.group(1))) & set(known_ids):
        return True
    return plan_id_in(plan_text, plan_id(body))


def code_pr_problems(body, paths):
    """A PR that changes sim/, src/ or godot/ needs both seed-7 hash lines and a test line. Docs-only PRs pass."""
    if not any(p.startswith(CODE_DIRS) for p in paths):
        return []
    out = []
    if not HASH_BEFORE_RE.search(body or ""):
        out.append("changes sim/, src/ or godot/ but the body has no `State hash, seed 7, before:` line with a value")
    if not HASH_AFTER_RE.search(body or ""):
        out.append("changes sim/, src/ or godot/ but the body has no `State hash, seed 7, after:` line with a value")
    if not LOCAL_TEST_RE.search(body or ""):
        out.append("changes sim/, src/ or godot/ but the body has no test line (`- Local: <command and result>`)")
    return out


def command_text(text):
    """First line of a comment with markdown decoration removed, so `**/release**` or a leading space still count."""
    lines = (text or "").strip().splitlines()
    return re.sub(r"^[\s*_`>#-]+", "", lines[0]) if lines else ""


# Ledger row ids (B-numbers) reserved by planner PRs (ledger B508, owner rule 21 Dec 2026): a row file is docs/ledger/<id>.json.
LEDGER_FILE_RE = re.compile(r"(?:^|/)docs/ledger/([A-Za-z]+\d+[a-z]*)\.json$")


def ledger_rows_added(files):
    """Ledger ids a PR adds as new row files. files: iterable of (filename, status) from the GitHub PR files API."""
    return {m.group(1) for f, st in files if st == "added" and (m := LEDGER_FILE_RE.search(f))}


def ledger_clashes(pr_rows, taken):
    """Clashes between open PRs' new ledger rows. pr_rows: {PR number: ids it adds}; taken: ids already on the default branch.

    A clash names the id and every PR involved: two open PRs add the same id, or a PR adds an id the default branch already has."""
    out, owners = [], {}
    for pr, ids in sorted(pr_rows.items()):
        for i in sorted(ids):
            if i in taken:
                out.append(f"ledger {i}: PR #{pr} adds it, but the default branch already has {i}")
            owners.setdefault(i, []).append(pr)
    for i, prs in sorted(owners.items()):
        if len(prs) > 1:
            out.append(f"ledger {i}: added by PRs " + ", ".join(f"#{p}" for p in prs))
    return out


def next_ledger_ids(taken, n=1, prefix="B"):
    """The next n free ids above every id in `taken` (any reserved or merged id counts, even on an open branch)."""
    nums = [int(m.group(1)) for i in taken for m in [re.fullmatch(prefix + r"(\d+)[a-z]*", i)] if m]
    start = max(nums, default=0)
    return [f"{prefix}{start + k}" for k in range(1, n + 1)]


def selftest_ledger_ids():
    files = [("docs/ledger/B486.json", "added"), ("docs/ledger/B497.json", "added"),
             ("docs/ledger/B9.json", "modified"), ("docs/LEDGER.md", "added"), ("docs/ledger/_meta.json", "added")]
    assert ledger_rows_added(files) == {"B486", "B497"}, ledger_rows_added(files)
    rows = {1774: {"B485", "B497"}, 1786: {"B486", "B497"}, 1759: {"B484"}}
    clashes = ledger_clashes(rows, taken={"B483", "B497"})
    assert "ledger B497: added by PRs #1774, #1786" in clashes, clashes
    assert any(c.startswith("ledger B497: PR #1774 adds it") for c in clashes), clashes
    assert any(c.startswith("ledger B497: PR #1786 adds it") for c in clashes), clashes
    assert ledger_clashes({1: {"B500"}, 2: {"B501"}}, taken={"B499"}) == [], "distinct new ids are fine"
    dup = ledger_clashes({1: {"B500"}, 2: {"B500"}}, taken=set())
    assert dup == ["ledger B500: added by PRs #1, #2"], dup
    assert next_ledger_ids({"B483", "B497", "B507"}) == ["B508"]
    assert next_ledger_ids({"B483", "B497"}, n=3) == ["B498", "B499", "B500"]
    assert next_ledger_ids(set()) == ["B1"]
    assert next_ledger_ids({"A5", "B4"}, prefix="A") == ["A6"]
    print("selftest ledger ids ok")


def selftest():
    selftest_ledger_ids()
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
    # B427: /claim refusals, in order: not ready, paused, blocked, needs-owner, open Depends on; a clean ready ticket passes
    assert "not labelled `ready`" in claim_refusal(t(30, "", ["ticket"]), set())
    assert "paused:port-first" in claim_refusal(t(31, "", ["ticket", "ready", "paused:port-first"]), set())
    assert "paused:js" in claim_refusal(t(31, "", ["ticket", "ready", "paused:js"]), set())
    assert "`blocked`" in claim_refusal(t(32, "", ["ticket", "ready", "blocked"]), set())
    assert "needs-owner" in claim_refusal(t(33, "", ["ticket", "ready", "needs-owner"]), set())
    assert "#751" in claim_refusal(t(34, "Depends on: #751", ["ticket", "ready"]), {751})
    assert claim_refusal(t(35, "Depends on: #751 (merged)", ["ticket", "ready"]), set()) is None
    assert claim_refusal(t(36, "Files: a.py", ["ticket", "ready", "p1", "model:haiku"]), set()) is None
    assert dependency_numbers(t(37, "**Depends on:** #5 and #6")) == [5, 6]
    # plan IDs: a whole token only; GD17 is not GD170 or GD17c
    assert plan_id("Ledger: plan GD17\nFiles: a.py") == "GD17"
    assert plan_id("Ledger: plan `GD17`.") == "GD17"
    assert plan_id("Ledger: B12") == "" and plan_id("") == ""
    assert plan_id_in("| PF | GD17 | x |", "GD17") and not plan_id_in("| PF | GD170 |", "GD17")
    assert not plan_id_in("| PF | GD17c |", "GD17") and not plan_id_in("anything", "")
    # owner requests need a ledger row or a plan ID
    assert ask_has_home("Ledger: B412", {"B412"}, "")
    assert not ask_has_home("Ledger: B999", {"B412"}, "")
    assert ask_has_home("Ledger: plan PF", set(), "| PF | GD17 |")
    assert not ask_has_home("no link at all", {"B412"}, "| PF | GD17 |")
    # code PRs: hash lines and a test line; docs-only PRs pass; template placeholders do not count
    good = "State hash, seed 7, before: abc\nState hash, seed 7, after: abc\n- Local: python3 tools/coord.py --selftest, ok\n"
    assert code_pr_problems(good, ["sim/LongCentury.Sim/Foo.cs"]) == []
    assert code_pr_problems("docs only", ["docs/x.md"]) == []
    assert len(code_pr_problems(good.replace("before: abc", "before: <hash>"), ["godot/a.gd"])) == 1
    assert len(code_pr_problems("", ["src/x.js"])) == 3
    assert code_pr_problems(good, ["godot/a.gd"]) == []
    selftest_b472()
    selftest_plan_line()
    print("selftest ok")
    return 0


TEST_RE = re.compile(r"^\s*(?:[-*]\s+)?\**Test\**\s*:\s*(.+)$", re.I | re.M)


def lint_ticket(issue, others):
    """Template problems of a ready ticket (B462): plain Files line with real paths, an exact Test command,
    no `T:` shorthand, and no shared file with another ready ticket that has no dependency link. Advice, not a gap."""
    body = issue.get("body") or ""
    out = []
    if re.search(r"^\s*[-*]\s+\**Files", body, re.I | re.M):
        out.append("Files line is a bullet (use a plain line `Files: a, b`)")
    files = ticket_files(issue)
    if not files:
        out.append("no `Files:` line")
    elif any("/" not in f for f in files):
        out.append("Files has a path without a folder: " + ", ".join(sorted(f for f in files if "/" not in f)))
    m = TEST_RE.search(body)
    if not m:
        out.append("no `Test:` line")
    elif re.match(r"\s*`?T:", m.group(1)) or not re.search(r"`|python3|dotnet|godot|node", m.group(1)):
        out.append("Test is not an exact command (`T:` shorthand or prose)")
    elif not any("test" in f.lower() or "check" in f.lower() for f in files):
        out.append("Files names no test file")
    mine = files - APPEND_ONLY
    for o in others:
        if o["number"] != issue["number"] and (mine & (ticket_files(o) - APPEND_ONLY)) \
                and f"#{o['number']}" not in body and f"#{issue['number']}" not in (o.get("body") or ""):
            out.append(f"shares files with ready #{o['number']} and neither names the other as a dependency")
            break
    return out


# B472 (planner, 21 Dec 2026): the stuck-ticket fixes. Pure functions; coord.py does the GitHub calls.
PATH_TOKEN_RE = re.compile(r"[\w.*/-]*[/][\w.*/-]+|[\w-]+\.(?:py|gd|cs|js|mjs|sh|csv|json|tscn|md)\b")
NEW_FILE_RE = re.compile(r"\b(?:new|create[sd]?|add[se]?)\b", re.I)


def ticket_path_problems(issue, exists, open_numbers=()):
    """Why a ready ticket would get stuck (B472). exists(path) -> bool, checked against main.
    1. A Files path that is not on main, unless the Files line says new/create.
    2. A path named on the Test line that is neither in Files nor on main (the worker cannot run it or edit it).
    3. A `Depends on` issue that is still open (claim refuses it; the board should not show it as Ready)."""
    body = issue.get("body") or ""
    out = []
    m = FILES_RE.search(body)
    raw = m.group(1) if m else ""
    files = ticket_files(issue)
    for f in sorted(files):
        if not exists(f) and not NEW_FILE_RE.search(raw):
            out.append(f"Files names `{f}`, which is not on main; write (new) on the Files line if the ticket creates it")
    tm = TEST_RE.search(body)
    if tm:
        for tok in sorted(set(PATH_TOKEN_RE.findall(tm.group(1)))):
            tok = tok.lstrip("/")  # `res://tests/x.gd` is godot/tests/x.gd
            if "*" in tok or tok in files or exists(tok) or ("godot/" + tok) in files or exists("godot/" + tok):
                continue
            out.append(f"Test names `{tok}`, which is neither in Files nor on main")
    deps = open_blockers(issue, set(open_numbers))
    if deps:
        out.append("depends on open " + ", ".join(f"#{n}" for n in deps))
    return out


def claim_winner(comments, my_id=None):
    """The comment id of the first /claim since the last release, or None (B472: a race between two claims).
    comments: issue comments in order, as {id, body}. A release is a /release line or the stale-release note."""
    winner = None
    for c in comments:
        first = command_text(c.get("body"))
        if re.match(r"/release\b", first) or first.startswith("Stale claim released") or first.startswith("Released"):
            winner = None
        elif re.match(r"/claim\s", first) and winner is None:
            winner = c["id"]
    return winner


def selftest_plan_line():
    assert plan_line("Files: x\nPlan: 33. Speed and phone test > PERF-1 month speed · phase 0") == \
        "33. Speed and phone test > PERF-1 month speed · phase 0"
    assert plan_line("**Plan:** Art > map · phase none") == "Art > map · phase none"
    assert plan_line("Plan: not in plan v5 (support) > test coverage · phase 1") == "not in plan v5 (support) > test coverage · phase 1"
    assert plan_line("Plan: <system> > <feature> · phase <n>") == "", "template placeholder is not a Plan line"
    assert plan_line("Plan:") == "" and plan_line("") == "" and plan_line(None) == ""
    assert plan_line("Ledger: plan GD17\nno plan line here") == ""
    assert plan_line("Ledger: B484\nPlanning notes: none") == "", "Planning is not Plan:"
    print("selftest plan line ok")


def selftest_b472():
    def t(n, body="", labs=(), title="x"):
        return {"number": n, "title": title, "body": body, "labels": [{"name": x} for x in labs]}

    real = {"tools/coord.py", "godot/tests/x_test.gd"}
    ex = lambda p: p in real
    ok = t(40, "Files: tools/coord.py\nTest: `python3 tools/coord.py --selftest`", ["ready"])
    assert ticket_path_problems(ok, ex) == [], ticket_path_problems(ok, ex)
    new = t(41, "Files: godot/tests/new_test.gd (new), tools/coord.py\nTest: `node tools/coord.py`", ["ready"])
    assert ticket_path_problems(new, ex) == [], ticket_path_problems(new, ex)
    miss = t(42, "Files: tools/gone.py\nTest: `python3 tools/coord.py --selftest`", ["ready"])
    assert any("tools/gone.py" in p for p in ticket_path_problems(miss, ex))
    tst = t(43, "Files: tools/coord.py\nTest: `godot --script tests/tutorial_test.gd`", ["ready"])
    assert any("tests/tutorial_test.gd" in p for p in ticket_path_problems(tst, ex)), ticket_path_problems(tst, ex)
    res = t(46, "Files: godot/tests/x_test.gd\nTest: `godot --headless --script res://tests/x_test.gd`", ["ready"])
    assert ticket_path_problems(res, ex) == [], ticket_path_problems(res, ex)
    dep = t(44, "Files: tools/coord.py\nDepends on: #9\nTest: `python3 tools/coord.py --selftest`", ["ready"])
    assert ticket_path_problems(dep, ex, open_numbers={9}) == ["depends on open #9"]
    assert ticket_path_problems(dep, ex, open_numbers=set()) == []
    glob = t(45, "Files: tools/coord.py\nTest: `dotnet test sim/**/*.cs`", ["ready"])
    assert ticket_path_problems(glob, ex) == [], "globs are not checked"
    # claim race: the first /claim since the last release wins
    cs = [{"id": 1, "body": "/claim opencode t/a"}, {"id": 2, "body": "/claim claude t/b"}]
    assert claim_winner(cs) == 1 and claim_winner(cs, 2) == 1
    cs2 = cs + [{"id": 3, "body": "/release done"}, {"id": 4, "body": "/claim claude t/b"}]
    assert claim_winner(cs2) == 4
    assert claim_winner([{"id": 5, "body": "**Stale claim released automatically** x"}, {"id": 6, "body": "/claim claude t/c"}]) == 6
    assert claim_winner([{"id": 7, "body": "Claimed by **opencode**"}]) is None
    print("selftest b472 ok")
    return 0
