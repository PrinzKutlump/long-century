"""Save the final record from a fresh century on the requested architecture."""
import json
from pathlib import Path
import subprocess
import sys

seed, arch = sys.argv[1:]
actual = subprocess.check_output(["node", "-p", "process.arch"], text=True).strip()
if actual != arch:
    sys.exit(f"expected {arch}, running {actual}")
subprocess.run(["node", "century.js", seed, "SWI", "--quiet"], check=True)
records = [json.loads(line) for line in Path("/tmp/lc_last_run.txt").read_text().splitlines() if line.startswith("{")]
last = next(record for record in reversed(records) if "year" in record)
assert last["year"] == 1936 and len(last["stateHash"]) == 64, last
Path(f"{arch}-{seed}.json").write_text(json.dumps(dict(seed=int(seed), arch=arch, **last)))
