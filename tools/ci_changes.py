#!/usr/bin/env python3
"""Say which checks a pull request needs. Reads changed paths on stdin, writes game=, sim= and js= lines.

game: the Godot app and C# tests (anything that is not only documentation).
sim:  the C# against JavaScript parity steps.
js:   the retired JavaScript game's build and tests, only when something it reads changes. It does not read
      data/game, which the new game owns; a change there still runs sim (the C# checks).

  git diff --no-renames --name-only HEAD^1 HEAD | python3 tools/ci_changes.py
  python3 tools/ci_changes.py --all        everything (manual and scheduled runs)
  python3 tools/ci_changes.py --selftest"""
import re
import sys

# Documents that a test reads count as code.
DOC_RE = re.compile(r"^(?!docs/DESIGN\.md$|docs/MASTER_PLAN\.md$)"
                    r"(docs/.*|[^/]*\.md|LICENSE|\.claude/.*|\.opencode/.*|\.github/ISSUE_TEMPLATE/.*"
                    r"|\.github/pull_request_template\.md)$")
JS_RE = re.compile(r"^(src/|testdata/|public/|assets/|android/|data/(?!game/)|tools/stress/"
                   r"|[^/]+\.(js|mjs|cjs|ts|json|html)$|test_[^/]+\.py$|build\.py$|tests-quick\.txt$"
                   r"|tools/[^/]+\.(js|mjs|cjs)$|tools/check_century\.py$|tools/state_(core_)?hash\.txt$"
                   r"|docs/MASTER_PLAN\.md$)")
SIM_RE = re.compile(r"^(sim/|data/game/|tools/parity\.py$|tools/state_core_hash_cs\.txt$)")
ALL_RE = re.compile(r"^(\.github/workflows/|tools/ci_changes\.py$)")


def needs(paths):
    if any(ALL_RE.search(p) for p in paths):
        return {"game": True, "sim": True, "js": True}
    js = any(JS_RE.search(p) for p in paths)
    return {
        "game": any(not DOC_RE.search(p) for p in paths),
        "sim": js or any(SIM_RE.search(p) for p in paths),
        "js": js,
    }


def selftest():
    def got(*paths):
        r = needs(paths)
        return "".join(k for k in ("game", "sim", "js") if r[k])

    assert got("docs/a.md", "README.md", ".claude/agents/x.md") == ""
    assert got("godot/ui/shell.gd") == "game"
    assert got("sim/LongCentury.Sim/War.cs") == "gamesim"
    assert got("src/state.js") == "gamesimjs"
    assert got("data/game/GOODS.json") == "gamesim"
    assert got("docs/DESIGN.md") == "game"
    assert got("docs/MASTER_PLAN.md") == "gamesimjs"
    assert got(".github/workflows/full.yml") == "gamesimjs"
    assert got("tools/pr_check.py") == "game"
    print("selftest ci_changes ok")
    return 0


if __name__ == "__main__":
    if "--selftest" in sys.argv:
        sys.exit(selftest())
    every = "--all" in sys.argv
    result = {"game": True, "sim": True, "js": True} if every else needs(sys.stdin.read().split("\n"))
    print("\n".join(f"{k}={'true' if v else 'false'}" for k, v in result.items()))
