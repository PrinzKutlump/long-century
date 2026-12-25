#!/usr/bin/env python3
"""Check the required CI workflows parse, keep their job names, and godot.yml needs no JS bundle.

Usage: python3 tools/test_workflow_yaml.py   (exit 0 = pass)
"""
import sys
from pathlib import Path

import yaml

ROOT = Path(__file__).resolve().parent.parent
FILES = [".github/workflows/quick.yml", ".github/workflows/full.yml", ".github/workflows/coord.yml",
         ".github/workflows/godot.yml"]
# Branch protection on main requires checks with these names.
REQUIRED = {"quick.yml": "quick", "full.yml": "full", "coord.yml": "coord"}


def check(rel: str) -> list[str]:
    path = ROOT / rel
    text = path.read_text(encoding="utf-8")
    try:
        data = yaml.safe_load(text)
    except yaml.YAMLError as err:
        return [f"{rel}: YAML does not parse: {err}"]
    errors = []
    if not isinstance(data, dict) or not isinstance(data.get("jobs"), dict):
        errors.append(f"{rel}: no jobs mapping")
    wanted = REQUIRED.get(path.name)
    if wanted and wanted not in [job.get("name", key) for key, job in data["jobs"].items()]:
        errors.append(f"{rel}: no job reports the required check `{wanted}`")
    if rel.endswith("godot.yml"):
        for needle in ("LC_BUILD", "dist/long-century.html"):
            if needle in text:
                errors.append(f"{rel}: still needs the JS bundle ({needle})")
    return errors


def main() -> int:
    errors = [e for rel in FILES for e in check(rel)]
    for e in errors:
        print("FAIL", e)
    if not errors:
        print("ok", ", ".join(FILES))
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
