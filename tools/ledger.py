#!/usr/bin/env python3
"""Feature ledger tool. Source of truth: docs/ledger/*.json (per-row files). docs/LEDGER.md is generated.

  python3 tools/ledger.py --open      list open items
  python3 tools/ledger.py --check     validate; fail on removed ids, stale md, dead probes
  python3 tools/ledger.py --render    rewrite docs/LEDGER.md (no Totals line; see --totals)
  python3 tools/ledger.py --totals    print status counts on demand (B304)
  python3 tools/ledger.py --add ID "ask text" --src "who/where"   append a new ask as 'unverified'

Status values: done, partial, missing, unverified, closed (owner dropped it). Rows are never deleted.
A done or partial row needs a probe (or nosrc:true for process rows): a regex that must match somewhere in src/*.js. If a PR removes the
feature, the probe stops matching and --check fails, so features cannot vanish silently.
"""
import json, re, subprocess, sys, glob, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DIR = os.path.join(ROOT, "docs", "ledger")
META = os.path.join(DIR, "_meta.json")
JS = os.path.join(ROOT, "docs", "LEDGER.json")
MD = os.path.join(ROOT, "docs", "LEDGER.md")
STATUS = ["done", "partial", "missing", "unverified", "closed"]
OPEN = ["partial", "missing", "unverified"]
LEDGER_FILE_RE = re.compile(r"(?:^|/)docs/ledger/([A-Za-z]+\d+[a-z]*)\.json$")


def next_ids(taken, n=1, prefix="B"):
    """The next n free ids above every id in `taken` (an id on an open branch counts as taken)."""
    nums = [int(m.group(1)) for i in taken for m in [re.fullmatch(prefix + r"(\d+)[a-z]*", i)] if m]
    start = max(nums, default=0)
    return [f"{prefix}{start + k}" for k in range(1, n + 1)]


def _sort_key(row_id):
    m = re.match(r"^([A-Za-z]+)(\d+)(.*)$", row_id)
    return (m.group(1), int(m.group(2)), m.group(3)) if m else (row_id, 0, "")


def load(path=JS):
    if os.path.exists(META):
        with open(META, encoding="utf-8") as f:
            meta = json.load(f)
        items = []
        for p in sorted(glob.glob(os.path.join(DIR, "*.json"))):
            if os.path.basename(p) == "_meta.json":
                continue
            with open(p, encoding="utf-8") as f:
                items.append(json.load(f))
        items.sort(key=lambda r: _sort_key(r["id"]))
        meta["items"] = items
        return meta
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def save_row(row):
    os.makedirs(DIR, exist_ok=True)
    p = os.path.join(DIR, f"{row['id']}.json")
    with open(p, "w", encoding="utf-8") as f:
        json.dump(row, f, indent=1, ensure_ascii=False)
        f.write("\n")


def render(d):
    out = [
        "# Feature ledger",
        "",
        "Generated from docs/ledger/*.json by tools/ledger.py. Do not edit by hand.",
        "Rules: CLAUDE.md. Done rows stay forever for later audits.",
        "",
    ]
    for g in d["groups"]:
        out += ["", f"## {g['id']}. {g['title']}", "", "| ID | Ask | Status | Ticket or evidence | Done on |", "|---|---|---|---|---|"]
        for r in d["items"]:
            if r["id"].startswith(g["id"]):
                out.append(f"| {r['id']} | {r['ask']} | {r['status']} | {r.get('note','')} | {r.get('done','')} |")
    return "\n".join(out) + "\n"


def totals(d):
    """One-line status counts, computed on demand (not written to LEDGER.md: every PR would clash on it)."""
    n = {s: sum(1 for r in d["items"] if r["status"] == s) for s in STATUS}
    return "Totals: " + ", ".join(f"{s} {n[s]}" for s in STATUS) + "  (audited " + d["audited"] + ")"


def strip_totals(text):
    """Drop any Totals line so an old or hand-merged one does not fail --check."""
    return "\n".join(line for line in text.split("\n") if not line.startswith("Totals: "))


def src_text():
    t = {}
    for p in glob.glob(os.path.join(ROOT, "src", "**", "*.js"), recursive=True) + glob.glob(os.path.join(ROOT, "src", "**", "*.ts"), recursive=True):
        rel = os.path.relpath(p, os.path.join(ROOT, "src"))
        with open(p, encoding="utf-8", errors="replace") as f:
            content = f.read()
            t[rel] = content
            t[os.path.basename(p)] = content
    return t


def load_git_items(ref="origin/main"):
    ls = subprocess.run(["git", "ls-tree", "-r", "--name-only", ref, "docs/ledger"], cwd=ROOT, capture_output=True, text=True)
    if ls.returncode == 0 and ls.stdout.strip():
        out = {}
        for path in ls.stdout.splitlines():
            if not path.endswith(".json") or path.endswith("/_meta.json"):
                continue
            show = subprocess.run(["git", "show", f"{ref}:{path}"], cwd=ROOT, capture_output=True, text=True)
            if show.returncode == 0:
                r = json.loads(show.stdout)
                out[r["id"]] = r
        return out
    s = subprocess.run(["git", "show", f"{ref}:docs/LEDGER.json"], cwd=ROOT, capture_output=True, text=True)
    return {r["id"]: r for r in json.loads(s.stdout)["items"]} if s.returncode == 0 else {}


def reserved_ids():
    """Every ledger id that origin/main, an origin/t/* or an origin/claude/* branch already has (a row file on the branch is a reservation)."""
    refs = subprocess.run(["git", "for-each-ref", "--format=%(refname:short)", "refs/remotes/origin/t/", "refs/remotes/origin/claude/",
                           "refs/remotes/origin/main"],
                          cwd=ROOT, capture_output=True, text=True).stdout.split()
    taken = set()
    for ref in refs:
        ls = subprocess.run(["git", "ls-tree", "-r", "--name-only", ref, "docs/ledger"], cwd=ROOT, capture_output=True, text=True)
        for path in ls.stdout.splitlines():
            m = LEDGER_FILE_RE.search(path)
            if m:
                taken.add(m.group(1))
    return taken


def base_ids():
    try:
        return load_git_items("origin/main")
    except Exception:
        return {}


def check():
    d, bad = load(), []
    ids = [r["id"] for r in d["items"]]
    if len(ids) != len(set(ids)):
        bad.append("duplicate ids")
    for old_id, old in base_ids().items():
        new = next((r for r in d["items"] if r["id"] == old_id), None)
        if not new:
            bad.append(f"{old_id}: row removed (rows may never be deleted; use status closed)")
        elif old["status"] == "done" and new["status"] != "done":
            bad.append(f"{old_id}: was done, now {new['status']} (explain in note and owner must approve)")
    txt = src_text()
    for r in d["items"]:
        if r["status"] not in STATUS:
            bad.append(f"{r['id']}: bad status {r['status']}")
        if r["status"] in ("missing", "partial") and not r.get("note"):
            bad.append(f"{r['id']}: open row needs a ticket or note")
        if r["status"] == "done" and not r.get("done"):
            bad.append(f"{r['id']}: done row needs a date")
        if r["status"] in ("done", "partial") and not r.get("nosrc"):
            if not r.get("probe"):
                bad.append(f"{r['id']}: {r['status']} row needs a probe")
            else:
                f, rx = r["probe"].split("::", 1)
                if not re.search(rx, txt.get(f, ""), re.I):
                    bad.append(f"{r['id']}: probe {r['probe']} no longer matches: feature removed?")
    if not os.path.exists(MD) or strip_totals(open(MD, encoding="utf-8").read()) != strip_totals(render(d)):
        bad.append("docs/LEDGER.md is stale: run python3 tools/ledger.py --render")
    for b in bad:
        print("FAIL", b)
    print("ledger ok" if not bad else f"{len(bad)} problem(s)")
    return 1 if bad else 0


def main(a):
    if "--render" in a:
        open(MD, "w", encoding="utf-8").write(render(load()))
        return 0
    if "--check" in a:
        return check()
    if "--next" in a:
        # B508: next free ids, counting origin/main and every work branch, so parallel pull requests do not collide.
        n = int(a[a.index("--next") + 1]) if len(a) > a.index("--next") + 1 and a[a.index("--next") + 1].isdigit() else 1
        print(" ".join(next_ids(reserved_ids(), n)))
        return 0
    if "--totals" in a:
        print(totals(load()))
        return 0
    if "--add" in a:
        i = a.index("--add")
        d = load()
        src = a[a.index("--src") + 1] if "--src" in a else ""
        row = {"id": a[i + 1], "ask": a[i + 2], "status": "unverified", "note": "from " + src}
        if os.path.exists(META):
            save_row(row)
            d = load()
        else:
            d["items"].append(row)
            json.dump(d, open(JS, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
        open(MD, "w", encoding="utf-8").write(render(d))
        return 0
    d = load()
    for r in d["items"]:
        if r["status"] in OPEN or "--all" in a:
            print(f"{r['id']:5} {r['status']:10} {r['ask'][:80]}  [{r.get('note','')[:40]}]")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
