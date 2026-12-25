"""Pure checks for tools/coord.py (docs/COORDINATION.md §3, §8). No GitHub calls here, so `--selftest` runs offline.

  python3 tools/coord.py --selftest      fixture checks for everything in this file
"""
import os, re

APPEND_ONLY = {"godot/ui/strings.csv"}  # many tickets add rows at the end; never counts as an overlap (B462)
FILES_RE = re.compile(r"^\s*(?:[-*]\s+)?\**Files\**\s*:\s*(.+)$", re.I | re.M)  # bold **Files:** too (planner, 12 Dec 2026)
DEPS_RE = re.compile(r"^\s*(?:[-*]\s*)?\**(?:Depends on|Dependencies|Needs[^:\n]{0,40})\**\s*:\s*(.+)$", re.I | re.M)  # **Dependencies:** (12 Dec 2026); "- Needs (merge first): JR1" (21 Dec 2026)
NEEDS_LINE_RE = re.compile(r"^\s*(?:[-*]\s*)?\**Needs[^:\n]{0,40}\**\s*:\s*(.+)$", re.I | re.M)  # label tokens only on Needs lines
NEEDS_TOKEN_RE = re.compile(r"\b[A-Z]{1,4}-?[A-Z]{0,2}\d+[a-z]?(?:-[a-z])?\b")  # JR1, SPD4, OC-T03, GD17c-a, B480
TITLE_ID_RE = re.compile(r"^\s*(?:\[[Pp]\d\]\s*)?([A-Za-z]{1,4}-?[A-Za-z]{0,2}\d+[a-z]?(?:-[a-z])?)(?=[\s:(]|$)")  # titles read "[P3] JR1 ..." (21 Dec 2026)
LEDGER_LINE_RE = re.compile(r"^\s*\**Ledger\**\s*:\s*(.+)$", re.I | re.M)
OVERLAP_OK_RE = re.compile(r"^\s*\**Overlap-approved\**\s*:\s*yes\b", re.I | re.M)
# One pool for every worker (B211, owner 12 Dec 2026): any worker takes the first ready ticket, and the first /claim wins.
# The audit warns when the ready pool is smaller than the number of workers. Override with env COORD_WORKERS (integer).
WORKERS = int(os.environ.get("COORD_WORKERS", 9))
PAUSED = ("paused:js", "paused:port-first", "parked")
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


def merged_pr_number(pulls):
    """Number of the first merged pull request in `pulls` (closed PRs for one branch), or None.
    A claim whose branch already merged is done, so the stale release must not return its ticket to Ready (22 Dec 2026)."""
    for p in pulls or []:
        if p.get("merged_at"):
            return p.get("number")
    return None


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


def _dep_numbers(issue):
    """Every #number on the ticket's Depends on / Dependencies / Needs lines (all of them, in order)."""
    return [int(n) for line in DEPS_RE.findall(issue.get("body") or "") for n in re.findall(r"#(\d+)", line)]


def gate(issue, open_numbers, needs=None):
    """(open blockers, unresolved Needs tokens): the one blocking rule for /claim, ready_pool and the audit (21 Dec 2026).
    open_numbers: issue numbers that are open. needs: {number: (numbers, unresolved)} from coord.needs_resolution.
    A closed or merged parent does not block; an unresolved label blocks."""
    nums, unres = (needs or {}).get(issue["number"], ([], []))
    deps = {n for n in _dep_numbers(issue) + list(nums) if n in open_numbers and n != issue["number"]}
    return sorted(deps), list(unres)


def open_blockers(issue, open_numbers, needs=None):
    """Open issue numbers named by the ticket's `Depends on:` or `Needs:` lines (a closed or merged one does not block)."""
    return gate(issue, open_numbers, needs)[0]


def need_tokens(issue):
    """Label tokens (JR1, OC-T03, B480) written on the ticket's Needs line, as written. #numbers are not included."""
    return [tok for line in NEEDS_LINE_RE.findall(issue.get("body") or "") for tok in NEEDS_TOKEN_RE.findall(line)]


def ticket_keys(issue):
    """Keys a Needs token can name this ticket by: the title's leading id (JR1, GD17c-a) and its Ledger ids (B480)."""
    keys = set()
    m = TITLE_ID_RE.match(issue.get("title") or "")
    if m:
        keys.add(m.group(1).upper())
    for line in LEDGER_LINE_RE.findall(issue.get("body") or ""):
        keys |= {b.upper() for b in re.findall(r"\bB\d+\b", line)}
    return keys


def index_tickets(tickets):
    """{KEY: {issue numbers}} over tickets, for resolve_needs."""
    index = {}
    for t in tickets:
        for k in ticket_keys(t):
            index.setdefault(k, set()).add(t["number"])
    return index


def resolve_needs(issue, index):
    """(numbers, unresolved): the issue numbers the Needs line names by label, and the tokens no ticket in index has."""
    numbers, unresolved = set(), []
    for tok in need_tokens(issue):
        hits = index.get(tok.upper())
        if hits:
            numbers |= hits
        else:
            unresolved.append(tok)
    return sorted(numbers - {issue["number"]}), unresolved


RELEASE_NEVER_KEYS = {"JR9", "JR12", "JR13", "JR14"}  # 21 Dec 2026: the owner's post-speed decisions stay manual


def release_plan(tickets, open_numbers, needs):
    """[(ticket, action, problems)] for tickets labelled blocked:dependency whose parents are all merged.
    action is "release" (template passes: lift the label to ready) or "missing" (problems lists the gaps).
    Never touches needs-owner, needs-spec, paused:* or the RELEASE_NEVER_KEYS tickets (21 Dec 2026)."""
    out = []
    for t in tickets:
        ls = labels(t)
        if "blocked:dependency" not in ls or "claimed" in ls:
            continue
        if ls & {"needs-owner", "needs-spec"} or any(l.startswith("paused:") for l in ls):
            continue
        if "needs spec" in (t.get("title") or "").lower():  # a title that says so is held even without the label
            continue
        if ticket_keys(t) & RELEASE_NEVER_KEYS:
            continue
        deps, unres = gate(t, open_numbers, needs)
        if deps or unres:
            continue
        body = t.get("body") or ""
        problems = lint_ticket(t, [])
        if not plan_line(body):
            problems.append("no Plan line")
        if not re.search(r"^\s*\**Ledger\**\s*:", body, re.M):
            problems.append("no Ledger line")
        out.append((t, "missing" if problems else "release", problems))
    return out


def with_needs(issue, numbers):
    """A copy of the ticket with its resolved Needs numbers added as a Depends on line, so open_blockers sees them."""
    if not numbers:
        return issue
    body = (issue.get("body") or "") + "\nDepends on: " + ", ".join(f"#{n}" for n in numbers) + "\n"
    return {**issue, "body": body}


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


def ready_pool(tickets, open_numbers, pr_linked, claimed_files, needs=None):
    """Greedy list of Ready port tickets that can start now: unclaimed, no open PR, passes claim_refusal (the same gate
    /claim uses), and file-disjoint from the active claims and from each other. A ticket with no Files line is skipped."""
    ready = [t for t in tickets
             if "claimed" not in labels(t) and t["number"] not in pr_linked
             and claim_refusal(t, open_numbers, needs) is None]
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
    """Every issue number named on the ticket's `Depends on:` or `Needs:` lines."""
    return _dep_numbers(issue)


def claim_refusal(issue, open_numbers, needs=None):
    """Why /claim must refuse this ticket, or None. The single gate for /claim, ready_pool (next_ticket) and the audit.
    open_numbers: issue numbers that are open; needs: {number: (numbers, unresolved)} from coord.needs_resolution."""
    ls = labels(issue)
    if "ready" not in ls:
        return "the ticket is not labelled `ready`"
    paused = sorted(l for l in ls if l.startswith("paused:") or l == "parked")
    if paused:
        return "the ticket is labelled " + ", ".join(f"`{l}`" for l in paused)
    if "blocked" in ls:
        return "the ticket is labelled `blocked`"
    if NEEDS_OWNER_LABEL in ls:
        return "the ticket is labelled `needs-owner` and waits for the owner"
    deps, unres = gate(issue, open_numbers, needs)
    if unres:
        return "its Needs line names " + ", ".join(unres) + ", which matches no ticket title or Ledger id"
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


def selftest_needs():
    """21 Dec 2026: Needs lines name parents by label (JR1); they must resolve to issue numbers and block until merged."""
    def t(n, title="x", body="", labs=()):
        return {"number": n, "title": title, "body": body, "labels": [{"name": x} for x in labs]}

    jr1 = t(10, "JR1 retire the JS engine tests", "Ledger: B490\nFiles: a.py")
    jr11 = t(11, "JR11 rewrite the guides", "Files: b.md")
    idx = index_tickets([jr1, jr11])
    assert set(idx) == {"JR1", "JR11", "B490"}, idx  # JR1 must not match JR11
    jr3 = t(3, "JR3 C# month 0", "- Needs (merge first): JR1\nFiles: c.py")
    assert need_tokens(jr3) == ["JR1"], need_tokens(jr3)
    assert resolve_needs(jr3, idx) == ([10], []), resolve_needs(jr3, idx)
    assert resolve_needs(t(4, "x", "- Needs (merge first): JR9"), idx) == ([], ["JR9"])
    assert resolve_needs(t(5, "x", "Needs: B490 and #7"), idx)[0] == [10]
    assert open_blockers(with_needs(jr3, [10]), {10}) == [10], "label parent blocks while open"
    assert open_blockers(with_needs(jr3, [10]), set()) == [], "merged parent does not block"
    assert dependency_numbers(t(6, "x", "- Needs (merge first): #12")) == [12]
    assert need_tokens(t(7, "x", "Depends on: #751 (GD17c)")) == [], "Depends on prose is not a label Needs"
    assert ticket_keys(t(8, "GD17c-a: campaign speed")) == {"GD17C-A"}
    assert ticket_keys(t(9, "[P1] SPD1 EconCore.Run reads")) == {"SPD1"}, "priority prefix is skipped"
    # One gate for /claim and next_ticket (21 Dec 2026): needs-owner, paused and blocked tickets are refused everywhere
    owner = t(20, "[P2] X", "Files: a.py", ["ready", "needs-owner"])
    assert claim_refusal(owner, set()) is not None and "needs-owner" in claim_refusal(owner, set())
    assert ready_pool([owner], set(), set(), set()) == [], "ready pool skips needs-owner, as /claim does"
    assert ready_pool([t(21, "[P2] Y", "Files: b.py", ["ready", "paused:js"])], set(), set(), set()) == []
    # label parent: open blocks, merged does not, unresolved refuses (the ticket must be ready, or the test proves nothing)
    jr3 = t(3, "JR3 C# month 0", "- Needs (merge first): JR1\nFiles: c.py", ["ready"])
    assert claim_refusal(jr3, {10}, {3: ([10], [])}) is not None
    assert claim_refusal(jr3, set(), {3: ([10], [])}) is None, "merged label parent does not block"
    assert "JR9" in claim_refusal(t(4, "JR4 x", "Files: a.py", ["ready"]), set(), {4: ([], ["JR9"])})
    pool = ready_pool([t(3, "JR3 C#", "Files: c.py\n- Needs (merge first): JR1", ["ready"])], {10}, set(), set(), {3: ([10], [])})
    assert pool == [], "ready pool and /claim use the same blocker"
    assert [x["number"] for x in ready_pool([jr3], set(), set(), set(), {3: ([], [])})] == [3]


def selftest_release():
    """21 Dec 2026: blocked:dependency tickets are released when every parent is merged and the template passes."""
    def t(n, title, body, labs):
        return {"number": n, "title": title, "body": body, "labels": [{"name": x} for x in labs]}

    good = ("Ledger: B513\nPlan: not in plan v5 (support) > coordination tooling · phase none\n"
            "Files: tools/coord_checks.py, tools/coord.py\nTest: `python3 tools/coord.py --selftest`\n"
            "- Needs (merge first): #5\n\nMake the ticket release when its parent merges.\n")
    waiting = t(31, "[P2] R1 waiting", good, ["ticket", "blocked:dependency"])
    ready_now = t(32, "[P2] R2 parent merged", good.replace("#5", "none"), ["ticket", "blocked:dependency"])
    plan = {x[0]["number"]: x[1] for x in release_plan([waiting, ready_now], {5}, {})}
    assert plan == {32: "release"}, plan  # a clean template with its parent merged is released; the waiting one is absent
    assert 31 not in plan, "an open parent keeps the ticket blocked"
    assert release_plan([t(33, "JR9 retire", good, ["ticket", "blocked:dependency"])], set(), {}) == [], "JR9 never released"
    assert release_plan([t(34, "[P2] R4", good, ["ticket", "blocked:dependency", "needs-owner"])], set(), {}) == []
    assert release_plan([t(37, "[P2] R7 (needs spec)", good, ["ticket", "blocked:dependency"])], set(), {}) == [], "held by title"
    assert release_plan([t(35, "[P2] R5", good, ["ticket", "blocked:dependency", "paused:js"])], set(), {}) == []
    bad = t(36, "[P2] R6", good.replace("Files: tools/coord_checks.py, tools/coord.py\n", ""), ["ticket", "blocked:dependency"])
    out = release_plan([bad], set(), {})
    assert out and out[0][1] == "missing" and out[0][2], out  # a missing Files line is reported, not released


def selftest():
    selftest_ledger_ids()
    selftest_needs()
    selftest_release()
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
