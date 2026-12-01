"""Run a curated mutation sample in each engine implementation module."""
from collections import Counter
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile

MUTATIONS = {
    "state.ts": [
        ("isLeapYear(year)) return 29", "isLeapYear(year)) return 28"),
        ("g.t = (g.t || 0) + 1", "g.t = (g.t || 0) + 2"),
    ],
    "migrate.ts": [
        ("return clamp(raw, base * PRICE_MIN_MULT, base * PRICE_MAX_MULT);", "return raw;"),
        ("g.marketGoods = {};", "g.marketGoods = [];"),
    ],
    "simulation.ts": [
        ("1 + 0.04 * ex", "1 - 0.04 * ex"),
        ("const minP = base * 0.25;", "const minP = base * 0.10;"),
    ],
}
TESTS = ["test_d0.js", "test_e4.js", "test_aud1.js", "test_save_resume_quick.js", "test_commands.js"]
FAIL = re.compile(r"^(FAIL|FAILED|ERROR)\b", re.M)
OUT = Path("mutation-results").resolve()
OUT.mkdir(exist_ok=True)


def run(tree, commands, logfile):
    env = dict(os.environ, LC_BUILD=str(tree / "dist/long-century.html"))
    with (OUT / logfile).open("w") as log:
        for args in commands:
            try:
                p = subprocess.run(args, cwd=tree, env=env, text=True, stdout=subprocess.PIPE,
                                   stderr=subprocess.STDOUT, timeout=120)
            except subprocess.TimeoutExpired:
                return "timeout"
            log.write(p.stdout)
            if p.returncode or FAIL.search(p.stdout):
                return "fail"
    return "pass"


def probe(tree, source, original, old, new, index, tests):
    if original.count(old) != 1:
        return dict(file=source.name, status="uncovered", mutation=old)
    line = original[:original.index(old)].count("\n") + 1
    source.write_text(original.replace(old, new, 1))
    try:
        result = run(tree, [["python3", "build.py"]], f"{index}-build.log")
        if result != "pass":
            return dict(file=source.name, line=line, status="invalid", mutation=old)
        result = run(tree, tests, f"{index}-tests.log")
        return dict(file=source.name, line=line, status={"fail":"killed", "pass":"survived", "timeout":"timeout"}[result], mutation=old)
    finally:
        source.write_text(original)


with tempfile.TemporaryDirectory() as temp:
    tree = Path(temp)
    archive = subprocess.check_output(["git", "archive", "HEAD"])
    subprocess.run(["tar", "-x", "-C", temp], check=True, input=archive)
    tests = [["node", name] for name in TESTS]
    if run(tree, [["python3","build.py"], *tests], "baseline.log") != "pass":
        raise SystemExit("Baseline tests must pass before measuring mutations")
    reports = []
    for name, patterns in MUTATIONS.items():
        source = tree / "src" / "engine" / name
        original = source.read_text()
        for old, new in patterns:
            reports.append(probe(tree, source, original, old, new, len(reports), tests))
    by_file = {name: dict(Counter(r["status"] for r in reports if r["file"]==name)) for name in MUTATIONS}
    (OUT / "report.json").write_text(json.dumps(dict(files=by_file, mutations=reports), indent=2))
    summary = "\n".join(f"- {name}: {counts}" for name, counts in by_file.items())
    print(summary)
    if "GITHUB_STEP_SUMMARY" in os.environ:
        with open(os.environ["GITHUB_STEP_SUMMARY"], "a") as file:
            print(summary, file=file)
