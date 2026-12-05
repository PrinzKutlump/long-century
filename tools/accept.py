"""Pass/fail acceptance runner (ticket ACC1, ledger B114).

  python3 tools/accept.py <ticket-id>      run docs/accept/<id>.json
  python3 tools/accept.py <ticket-id> -v   also print each check

Prints one line: "PASS <id> (n checks)" or "FAIL <id>: <check name> (<why>)".
Exit code 0 on PASS, 1 on FAIL, 2 when the check file is missing or invalid.
Format: docs/accept/README.md.
"""
import json
import os
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def load(tid):
    path = os.path.join(ROOT, "docs", "accept", tid + ".json")
    if not os.path.isfile(path):
        return None, "no check file docs/accept/%s.json" % tid
    try:
        with open(path, encoding="utf-8") as f:
            data = json.load(f)
        checks = data["checks"]
        for c in checks:
            c["name"], c["cmd"]
    except (ValueError, KeyError, TypeError) as e:
        return None, "invalid check file (%s)" % e
    return checks, None


def run_check(c):
    """Return None when the check passes, else a short reason."""
    try:
        r = subprocess.run(c["cmd"], shell=True, cwd=ROOT, capture_output=True,
                           text=True, timeout=c.get("timeout", 120))
    except subprocess.TimeoutExpired:
        return "timeout"
    out = (r.stdout or "") + (r.stderr or "")
    want = c.get("exit", 0)
    if r.returncode != want:
        tail = out.strip().splitlines()[-1:] or [""]
        return "exit %d, wanted %d: %s" % (r.returncode, want, tail[0][:120])
    for s in c.get("contains", []):
        if s not in out:
            return "output lacks %r" % s
    for s in c.get("not_contains", []):
        if s in out:
            return "output has %r" % s
    return None


def main(argv):
    args = [a for a in argv if not a.startswith("-")]
    verbose = "-v" in argv
    if len(args) != 1:
        print("usage: python3 tools/accept.py <ticket-id> [-v]")
        return 2
    tid = args[0]
    checks, err = load(tid)
    if err:
        print("FAIL %s: %s" % (tid, err))
        return 2
    for c in checks:
        why = run_check(c)
        if verbose:
            print("  %s %s" % ("ok  " if why is None else "FAIL", c["name"]))
        if why is not None:
            print("FAIL %s: %s (%s)" % (tid, c["name"], why))
            return 1
    print("PASS %s (%d checks)" % (tid, len(checks)))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
