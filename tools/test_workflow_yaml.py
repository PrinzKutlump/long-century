#!/usr/bin/env python3
"""Check the C#-only CI workflows parse and godot.yml needs no JS bundle (JR6, B452).

Usage: python3 tools/test_workflow_yaml.py   (exit 0 = pass)
"""
import sys
from pathlib import Path

import yaml

ROOT = Path(__file__).resolve().parent.parent
FILES = [".github/workflows/sim.yml", ".github/workflows/godot.yml"]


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
