#!/usr/bin/env python3
"""Check that every data/export JSON file parses and has an object or array root.

Usage: python3 tools/check_export_schema.py [--dir DIR]
Reads only; prints one `<file> <count>` line per file and exits 0 on success.
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path


def check_dir(directory: Path) -> int:
    files = sorted(directory.glob("*.json"))
    for path in files:
        try:
            with path.open(encoding="utf-8-sig") as handle:
                data = json.load(handle)
        except json.JSONDecodeError as exc:
            print(f"{path}: line {exc.lineno}: {exc.msg}", file=sys.stderr)
            return 1
        except OSError as exc:
            print(f"{path}: {exc}", file=sys.stderr)
            return 1
        if not isinstance(data, (dict, list)):
            kind = type(data).__name__
            print(f"{path}: line 1: top-level JSON must be an object or array, got {kind}", file=sys.stderr)
            return 1
        print(f"{path.name} {len(data)}")
    return 0


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dir", default="data/export", type=Path, help="directory to scan (default: data/export)")
    args = parser.parse_args(argv)
    if not args.dir.is_dir():
        print(f"{args.dir}: not a directory", file=sys.stderr)
        return 1
    return check_dir(args.dir)


if __name__ == "__main__":
    sys.exit(main())
