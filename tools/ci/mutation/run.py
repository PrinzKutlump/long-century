"""Test an inverted guard from each eligible file in the production engine manifest."""
from collections import Counter
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile

CONDITION = re.compile(r"(?m)^(?P<lead>[ \t]*if[ \t]*\()(?P<negation>!?)(?P<name>[A-Za-z_$][\w$]*(?:\.[A-Za-z_$][\w$]*)*)\)")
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


def sample(source, original):
    """Invert one simple branch condition from the middle of each manifest file."""
    matches = list(CONDITION.finditer(original))
    if not matches:
        return None
    match = matches[len(matches)//2]
    negation = "" if match["negation"] else "!"
    replacement = match["lead"] + negation + match["name"] + ")"
    mutant = original[:match.start()] + replacement + original[match.end():]
    line = original.count("\n", 0, match.start()) + 1
    return mutant, dict(file=source.name, line=line, mutation=match.group().strip(), replacement=replacement.strip())


def probe(tree, source, baseline, index, tests):
    original = source.read_text()
    chosen = sample(source, original)
    if not chosen:
        return dict(file=source.name, status="uncovered", why="No supported branch pattern")
    mutation, details = chosen
    source.write_text(mutation)
    try:
        result = run(tree, [["python3", "build.py"]], f"{index}-build.log")
        if result != "pass":
            return dict(details, status="invalid")
        bundle = tree / "dist/long-century.html"
        if bundle.read_bytes() == baseline:
            return dict(details, status="not bundled")
        result = run(tree, tests, f"{index}-tests.log")
        return dict(details, status={"fail": "killed", "pass": "survived", "timeout": "timeout"}[result])
    finally:
        source.write_text(original)


with tempfile.TemporaryDirectory() as temp:
    tree = Path(temp)
    archive = subprocess.check_output(["git", "archive", "HEAD"])
    subprocess.run(["tar", "-x", "-C", temp], check=True, input=archive)
    tests = [["node", name] for name in TESTS]
    if run(tree, [["python3","build.py"], *tests], "baseline.log") != "pass":
        raise SystemExit("Baseline tests must pass before measuring mutations")
    manifest = json.loads((tree / "engine-files.json").read_text())
    baseline = (tree / "dist/long-century.html").read_bytes()
    reports = [probe(tree, tree / "src" / name, baseline, index, tests)
               for index, name in enumerate(manifest)]
    by_file = {name: dict(Counter(r["status"] for r in reports if r["file"] == name)) for name in manifest}
    (OUT / "report.json").write_text(json.dumps(dict(files=by_file, mutations=reports), indent=2))
    summary = "\n".join(f"- {name}: {counts}" for name, counts in by_file.items())
    print(summary)
    if "GITHUB_STEP_SUMMARY" in os.environ:
        with open(os.environ["GITHUB_STEP_SUMMARY"], "a") as file:
            print(summary, file=file)
