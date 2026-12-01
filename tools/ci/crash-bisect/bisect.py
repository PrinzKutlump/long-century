"""Bisect only an identical, reproducible campaign exception from the nightly artifact."""
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile


def git(*args, cwd=None):
    return subprocess.check_output(["git", *args], cwd=cwd, text=True).strip()


def signature(record):
    return (record.get("error") or "").splitlines()[:1]


def replay(tree, sha, seed, target):
    git("checkout", "--detach", "--force", sha, cwd=tree)
    result = tree / "replayed.json"
    result.unlink(missing_ok=True)
    try:
        env = os.environ.copy()
        if (tree / "tools/build_source.js").exists():
            subprocess.run(["npm", "ci"], cwd=tree, check=True, timeout=180)
            subprocess.run(["npm", "run", "build"], cwd=tree, check=True, timeout=120)
            env["LC_BUILD"] = str(tree / "dist/lc-app-bundle.js")
        else:
            subprocess.run(["python3", "build.py"], cwd=tree, check=True, timeout=120)
            env["LC_BUILD"] = str(tree / "dist/long-century.html")
        subprocess.run(["node", "tools/stress/run.js", "--seed", str(seed), "--player", "SWI",
                        "--resume", "240,720,1080", "--out", str(result)], cwd=tree, env=env, timeout=600)
        if not result.exists():
            return "skip"
        record = json.loads(result.read_text())
        if signature(record) == target:
            return "bad"
        return "good" if record.get("ok") and record.get("final", {}).get("year")==1936 else "skip"
    except (subprocess.SubprocessError, ValueError):
        return "skip"


def locate(tree, good, bad, seed, target):
    if not good or subprocess.run(["git","merge-base","--is-ancestor",good,bad]).returncode:
        return "No comparable green ancestor."
    if replay(tree, good, seed, target)!="good" or replay(tree, bad, seed, target)!="bad":
        return "The two endpoints did not reproduce a clean good/bad pair."
    todo = git("rev-list", "--first-parent", "--reverse", f"{good}..{bad}").splitlines()
    if not todo or git("rev-parse", todo[0]+"^1") != good:
        return "The green revision is outside the first-parent interval."
    low, high = -1, len(todo)-1
    while high-low > 1:
        mid = (low+high)//2
        status = replay(tree, todo[mid], seed, target)
        if status=="skip":
            return f"Ambiguous interval. Untestable revision {todo[mid]}."
        if status=="bad":
            high = mid
        else:
            low = mid
    first = todo[high]
    if replay(tree, first, seed, target)=="bad" and replay(tree, first+"^1", seed, target)=="good":
        return "Verified first bad mainline commit: " + first
    return "Candidate or parent did not reproduce on confirmation."


reports = []
green, bad = Path("green").read_text().strip(), os.environ["BAD"]
for source in sorted(Path("incoming").glob("*/stress.json")):
    match = re.fullmatch(r"measurements-(\d+)", source.parent.name)
    record = json.loads(source.read_text())
    if not match or not signature(record):
        continue
    seed = int(match[1])
    with tempfile.TemporaryDirectory() as tmp:
        tree = Path(tmp)/"game"
        git("worktree","add","--detach",str(tree),bad)
        try:
            finding = locate(tree,green,bad,seed,signature(record))
        finally:
            git("worktree","remove","--force",str(tree))
    reports.append(dict(seed=seed, error=signature(record)[0], finding=finding))
Path("bisect.json").write_text(json.dumps(reports))
