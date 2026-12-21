#!/usr/bin/env python3
"""OC-T15 (#1726, B479): check UI_* quoted literals in godot files against godot/ui/strings.csv."""
import argparse
import csv
import re
import sys
from pathlib import Path

KEY_RE = re.compile(r"""(["'])(UI_[A-Z0-9_]+)\1""")


def load_keys(csv_path):
    """First-column keys from strings.csv, skipping the header row."""
    keys = set()
    with csv_path.open(newline="", encoding="utf-8") as handle:
        reader = csv.reader(handle)
        for index, row in enumerate(reader):
            if index == 0 or not row:
                continue
            keys.add(row[0])
    return keys


def collect_keys(root):
    """Every quoted UI_* literal in godot/**/*.gd and godot/**/*.tscn."""
    found = set()
    for pattern in ("godot/**/*.gd", "godot/**/*.tscn"):
        for path in root.glob(pattern):
            if not path.is_file():
                continue
            text = path.read_text(encoding="utf-8", errors="replace")
            for match in KEY_RE.finditer(text):
                found.add(match.group(2))
    return found


def missing_keys(root):
    keys = load_keys(Path(root) / "godot" / "ui" / "strings.csv")
    return sorted(collect_keys(Path(root)) - keys)


def render_markdown(missing):
    lines = [
        "# UI string keys",
        "",
        "Missing keys referenced by godot/**/*.gd and godot/**/*.tscn:",
        "",
    ]
    if missing:
        lines.extend("- `" + key + "`" for key in missing)
    else:
        lines.append("- none")
    lines.extend(["", "missing keys: " + str(len(missing)), ""])
    return "\n".join(lines)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--strict", action="store_true", help="exit 1 when any key is missing")
    parser.add_argument("--root", default=".", help="repository root (default: current directory)")
    parser.add_argument("--out", default=None, help="write the Markdown missing-key list here")
    args = parser.parse_args(argv)
    missing = missing_keys(args.root)
    for key in missing:
        print(key)
    print("missing keys: " + str(len(missing)))
    if args.out:
        out = Path(args.out)
        out.parent.mkdir(parents=True, exist_ok=True)
        with out.open("w", encoding="utf-8", newline="\n") as handle:
            handle.write(render_markdown(missing))
    return 1 if args.strict and missing else 0


if __name__ == "__main__":
    sys.exit(main())
