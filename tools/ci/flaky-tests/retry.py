"""Repeat each failed engine test from the scheduled full workflow three times."""
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile

ROOT = Path.cwd()
OUT = ROOT / "retry-results"
OUT.mkdir(exist_ok=True)
FAIL = re.compile(r"^(FAIL|FAILED|ERROR)\b", re.M)


def candidates():
    failed = set()
    for manifest in (ROOT / "original").glob("engine-logs-shard-*/failed.txt"):
        for name in manifest.read_text().splitlines():
            if re.fullmatch(r"test_[A-Za-z0-9_]+\.js", name) and (ROOT / name).is_file():
                failed.add(name)
    return sorted(failed)


def run(name, attempt):
    with tempfile.TemporaryDirectory() as tmp:
        dest = Path(tmp)
        archive = subprocess.Popen(["git", "archive", "HEAD"], stdout=subprocess.PIPE)
        subprocess.run(["tar", "-x", "-C", tmp], stdin=archive.stdout, check=True)
        archive.stdout.close()
        if archive.wait():
            raise RuntimeError("git archive failed")
        subprocess.run(["python3", "build.py"], cwd=dest, check=True)
        env = dict(os.environ, LC_BUILD=str(dest / "dist/long-century.html"))
        try:
            result = subprocess.run(["node", name], cwd=dest, env=env, text=True, stdout=subprocess.PIPE,
                                    stderr=subprocess.STDOUT, timeout=900)
            (OUT / f"{name}.{attempt}.log").write_text(result.stdout)
            return "fail" if result.returncode or FAIL.search(result.stdout) else "pass"
        except subprocess.TimeoutExpired as error:
            (OUT / f"{name}.{attempt}.log").write_bytes(error.stdout or b'')
            return "timeout"


report = {name: [run(name, attempt) for attempt in range(1, 4)] for name in candidates()}
(OUT / "retries.json").write_text(json.dumps(report, indent=2))
