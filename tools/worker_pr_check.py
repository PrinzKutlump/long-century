"""Extra automatic checks for worker pull requests (Agent: opencode or Agent: deepseek).

Usage:
  python3 tools/worker_pr_check.py <pr-number>   checks one PR; exit 1 on any FAIL
  python3 tools/worker_pr_check.py --selftest    offline checks on sample text

Checks (B165, owner approved 11 Dec 2026). A PR whose body does not name a worker
agent is skipped and passes, so Claude and owner PRs are unaffected.
  1. The body has both seed-7 state-hash lines (before and after).
  2. The body names a ticket that is an open issue labelled `ticket`.
  3. The diff adds at most MAX_ADDED lines in total.
  4. Only files listed on the ticket's `Files:` line change, plus ledger files.
  5. No nation-tag branch (`== "GBR"`) in added code lines of sim/, src/ or godot/.
  6. No added line is longer than MAX_LINE characters.

Ticket parsing (12 Dec 2026, same rules as tools/coord_checks.py): the Files line may be bold
(`**Files:**`) and may name glob patterns such as `godot/ui/province_sheet.*`.
Size override (planner, 12 Dec 2026): a PR body with a `Size-approved: yes` line skips check 3
and check 6 is unchanged. Use it only for a single coherent change that cannot be split; the
planner adds the line, not the worker.
"""
import fnmatch, json, os, re, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gh_retry  # noqa: E402  (B509: retries GitHub rate limits; works under python3 -I)

REPO = os.environ.get("GITHUB_REPOSITORY", "PrinzKutlump/long-century")
MAX_ADDED = 300
MAX_LINE = 300
WORKER_RE = re.compile(r"^\s*\**Agent\**\s*:\s*(opencode|deepseek)\b", re.I | re.M)
HASH_BEFORE_RE = re.compile(r"State hash, seed 7, before\s*:", re.I)
HASH_AFTER_RE = re.compile(r"State hash, seed 7, after\s*:", re.I)
CLOSES_RE = re.compile(r"\b(?:closes|fixes|resolves)\s+#(\d+)", re.I)
FILES_RE = re.compile(r"^\s*(?:[-*]\s+)?\**Files\**\s*:\s*(.+)$", re.I | re.M)
SIZE_OK_RE = re.compile(r"^\s*\**Size-approved\**\s*:\s*yes\b", re.I | re.M)
NATION_RE = re.compile(r"[=!]==?\s*\"[A-Z]{3}\"")
CODE_DIRS = ("sim/", "src/", "godot/")
CODE_EXT = (".cs", ".gd", ".js", ".mjs", ".cjs", ".ts")
LEDGER_OK = ("docs/LEDGER.md", "docs/ledger/")


def ticket_paths(body):
    """Paths named on the ticket's Files: line; a trailing slash means a folder."""
    m = FILES_RE.search(body or "")
    if not m:
        return set()
    out = set()
    for part in re.split(r",|;|\band\b", m.group(1)):
        path = part.split(" (")[0].strip(" `;")
        path = re.sub(r"^\*\*|\*\*$", "", path).strip(" `;").rstrip(".").strip(" `;")  # bold markers only; `*` in a glob stays
        if path and ("/" in path or "." in path):
            out.add(path)
    return out


def path_allowed(path, allowed):
    if path.startswith(LEDGER_OK):
        return True
    for a in allowed:
        if any(c in a for c in "*?[") and fnmatch.fnmatchcase(path, a):
            return True  # a glob such as godot/ui/province_sheet.*
        folder = a.rstrip("/")
        if "." not in folder.rsplit("/", 1)[-1] and path.startswith(folder + "/"):
            return True  # a folder named without a file extension, such as .github/ISSUE_TEMPLATE
        if a.endswith("/") and path.startswith(a):
            return True
        if path == a:
            return True
    return False


def added_lines(patch):
    """Added code lines from a unified diff patch (without the leading +)."""
    out = []
    for line in (patch or "").splitlines():
        if line.startswith("+") and not line.startswith("+++"):
            out.append(line[1:])
    return out


def check_pr(body, ticket_body, ticket_ok, files):
    """Pure checks. files: list of dicts with filename, additions, patch. Returns (lines, failed)."""
    lines, failed = [], False

    def report(ok, msg):
        nonlocal failed
        lines.append(("PASS " if ok else "FAIL ") + msg)
        if not ok:
            failed = True

    code_changed = any(f["filename"].startswith(CODE_DIRS) for f in files)
    hashes_ok = bool(HASH_BEFORE_RE.search(body or "")) and bool(HASH_AFTER_RE.search(body or ""))
    report(hashes_ok or not code_changed,
           "body has seed-7 state hash lines (before and after)" + ("" if code_changed else " (not needed: no code changed)"))
    report(ticket_ok, "body names an open ticket labelled `ticket`")
    total = sum(int(f.get("additions", 0)) for f in files)
    size_ok = bool(SIZE_OK_RE.search(body or ""))
    if size_ok:
        report(True, f"adds {total} lines; size approved by the planner (Size-approved: yes)")
    else:
        report(total <= MAX_ADDED, f"adds {total} lines (limit {MAX_ADDED})")
    allowed = ticket_paths(ticket_body)
    report(bool(allowed), "ticket has a Files: line")
    off = [f["filename"] for f in files if not path_allowed(f["filename"], allowed)]
    report(not off, "only ticket-listed files change" + (f"; not listed: {', '.join(off[:5])}" if off else ""))
    nation, long_lines = [], []
    for f in files:
        name = f["filename"]
        if name.startswith(CODE_DIRS) and name.endswith(CODE_EXT):
            for text in added_lines(f.get("patch")):
                if NATION_RE.search(text):
                    nation.append(name)
                    break
        for text in added_lines(f.get("patch")):
            if len(text) > MAX_LINE:
                long_lines.append(name)
                break
    report(not nation, "no nation-tag branch in code" + (f"; in {', '.join(nation[:5])}" if nation else ""))
    report(not long_lines, f"no added line over {MAX_LINE} characters" + (f"; in {', '.join(long_lines[:5])}" if long_lines else ""))
    return lines, failed


def gh_json(path):
    r = gh_retry.run(["gh", "api", "--paginate", path])
    if r.returncode != 0:
        raise SystemExit(f"gh api {path} failed: {r.stderr.strip()[:200]}")
    # --paginate may print several JSON arrays back to back; merge them
    text = r.stdout.strip()
    items, dec, pos = [], json.JSONDecoder(), 0
    while pos < len(text):
        obj, end = dec.raw_decode(text, pos)
        items.extend(obj if isinstance(obj, list) else [obj])
        pos = end
        while pos < len(text) and text[pos].isspace():
            pos += 1
    return items


def run_pr(number):
    pr = gh_json(f"repos/{REPO}/pulls/{number}")[0]
    body = pr.get("body") or ""
    if not WORKER_RE.search(body):
        print("SKIP not a worker PR (no Agent: opencode or deepseek line)")
        return 0
    m = CLOSES_RE.search(body)
    ticket_body, ticket_ok = "", False
    if m:
        issue = gh_json(f"repos/{REPO}/issues/{m.group(1)}")[0]
        ticket_ok = "pull_request" not in issue and any(l["name"] == "ticket" for l in issue.get("labels", []))
        ticket_body = issue.get("body") or ""
    files = gh_json(f"repos/{REPO}/pulls/{number}/files")
    lines, failed = check_pr(body, ticket_body, ticket_ok, files)
    print("\n".join(lines))
    return 1 if failed else 0


def selftest():
    good_body = "Closes #5\nAgent: opencode\nState hash, seed 7, before: abc\nState hash, seed 7, after: abc\n"
    ticket = "Goal: x\nFiles: `sim/LongCentury.Sim/Foo.cs`.\n"
    ok_file = {"filename": "sim/LongCentury.Sim/Foo.cs", "additions": 5, "patch": "@@\n+int a = 1;\n"}
    _, f1 = check_pr(good_body, ticket, True, [ok_file])
    assert f1 is False, "clean PR should pass"
    _, f2 = check_pr("Agent: opencode\n", ticket, True, [ok_file])
    assert f2 is True, "missing hash lines should fail"
    _, f3 = check_pr(good_body, ticket, True, [{"filename": "sim/LongCentury.Sim/Other.cs", "additions": 1, "patch": ""}])
    assert f3 is True, "unlisted file should fail"
    _, f4 = check_pr(good_body, ticket, True, [dict(ok_file, additions=301)])
    assert f4 is True, "over 300 added lines should fail"
    _, f5 = check_pr(good_body, ticket, True, [dict(ok_file, patch='@@\n+if (c == "GBR") {\n')])
    assert f5 is True, "nation tag should fail"
    _, f6 = check_pr(good_body, ticket, True, [dict(ok_file, patch="@@\n+" + "x" * 301 + "\n")])
    assert f6 is True, "long line should fail"
    _, f7 = check_pr(good_body, "", False, [ok_file])
    assert f7 is True, "no ticket should fail"
    assert path_allowed("docs/ledger/B165.json", set())
    assert path_allowed("docs/LEDGER.md", set())
    assert path_allowed("docs/x/y.md", {"docs/"}) is True
    assert path_allowed("docs/x/y.md", {"docs/x.md"}) is False
    assert path_allowed(".github/ISSUE_TEMPLATE/ticket.yml", {".github/ISSUE_TEMPLATE"}) is True
    assert ".github/ISSUE_TEMPLATE" in ticket_paths("Files: tools/coord.py, .github/ISSUE_TEMPLATE (owner reviews).")
    _, f9 = check_pr(good_body + "Size-approved: yes\n", ticket, True, [dict(ok_file, additions=450)])
    assert f9 is False, "planner size approval should pass a large PR"
    assert ticket_paths("**Files:** godot/ui/province_sheet.*, godot/ui/tooltip.*, godot/tests/province_sheet_test.gd") == \
        {"godot/ui/province_sheet.*", "godot/ui/tooltip.*", "godot/tests/province_sheet_test.gd"}
    assert path_allowed("godot/ui/province_sheet.gd", {"godot/ui/province_sheet.*"})
    assert not path_allowed("godot/ui/other.gd", {"godot/ui/province_sheet.*"})
    assert ticket_paths("Files: sim/a.cs, sim/b.cs.") == {"sim/a.cs", "sim/b.cs"}
    _, f8 = check_pr("Agent: opencode\nCloses #5\n", ticket, True, [{"filename": "docs/ledger/B9.json", "additions": 2, "patch": ""}])
    assert f8 is False, "docs-only worker PR needs no hash lines"
    print("selftest ok")
    return 0


def main(a):
    if not a:
        print(__doc__)
        return 2
    if a[0] == "--selftest":
        return selftest()
    return run_pr(int(a[0]))


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
