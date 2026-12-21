#!/usr/bin/env python3
"""Check the licence manifest in docs/ASSETS.md (V23a/V23b, ledger B392-B393).

Every shipped asset group needs one manifest row with file pattern, source, licence and author.
Every shipped asset file must match a manifest row. Exit 1 when a row or licence line is missing.
Usage: python3 tools/check_licences.py [--selftest]
"""
from __future__ import annotations

import glob
import os
import re
import sys
import tempfile
from pathlib import Path

HEADER = ["Asset files", "Source / tool", "Licence", "Author"]
LICENCE_RE = re.compile(r"\b(AI|CC0|PD|OFL|original|public domain|CC BY 4\.0)\b", re.I)
COVERED_ROOTS = (
    "assets", "public/fonts", "godot/art/flags", "godot/audio", "data/geo", "data/raw/geo/natural_earth",
)
COVERED_FILES = (
    "godot/map/relief.png", "public/icon.svg", "public/apple-touch-icon.png", "public/pwa-192x192.png",
    "public/pwa-512x512.png", "public/pwa-maskable-512x512.png", "src/platform/audio.js", "src/ui_audio.js",
    "src/flags.js", "tools/export_flags.mjs", "tools/gen_pwa_icons.mjs", "tools/gis_land.py", "tools/shapes_1836.py",
)
IGNORE_NAMES = {".gitkeep", "README.md", "SOURCES.md", "SHA256SUMS"}


def expand_braces(pattern: str) -> list[str]:
    match = re.search(r"\{([^{}]+)\}", pattern)
    if not match:
        return [pattern]
    out = []
    for part in match.group(1).split(","):
        out.extend(expand_braces(pattern[:match.start()] + part + pattern[match.end():]))
    return out


def manifest_rows(text: str) -> tuple[list[tuple[int, list[str]]], list[str]]:
    """Return (line number, cells) for the licence manifest table and any format problems."""
    lines = text.splitlines()
    problems = []
    start = next((i for i, line in enumerate(lines) if line.strip() == "| " + " | ".join(HEADER) + " |"), None)
    if start is None:
        return [], ["docs/ASSETS.md: licence manifest table header not found"]
    if start + 1 >= len(lines) or not re.match(r"^\|(?:\s*:?-+:?\s*\|){4}$", lines[start + 1].strip()):
        problems.append(f"docs/ASSETS.md:{start + 2}: manifest table separator missing")
    rows = []
    for ln in range(start + 2, len(lines)):
        raw = lines[ln].strip()
        if not raw.startswith("|"):
            break
        cells = [c.strip() for c in raw.strip("|").split("|")]
        rows.append((ln + 1, cells))
    if not rows:
        problems.append(f"docs/ASSETS.md:{start + 1}: manifest has no rows")
    return rows, problems


def manifest_patterns(cell: str) -> list[str]:
    patterns = []
    inherited_dir = ""
    for token in re.findall(r"`([^`]+)`", cell):
        token = token.strip()
        if "/" in token:
            inherited_dir = token.rsplit("/", 1)[0] + "/"
        elif inherited_dir:
            token = inherited_dir + token
        for expanded in expand_braces(token):
            patterns.append(expanded)
    return patterns


def expand_path(root: Path, pattern: str) -> set[str]:
    matches = glob.glob(str(root / pattern), recursive=True)
    return {os.path.relpath(p, root).replace(os.sep, "/") for p in matches if os.path.isfile(p)}


def covered_files(root: Path) -> set[str]:
    found = set()
    for rel in COVERED_ROOTS:
        base = root / rel
        if not base.exists():
            continue
        for folder, _, names in os.walk(base):
            for name in names:
                if name in IGNORE_NAMES:
                    continue
                found.add(os.path.relpath(os.path.join(folder, name), root).replace(os.sep, "/"))
    for rel in COVERED_FILES:
        if (root / rel).is_file():
            found.add(rel)
    return found


def check(root: Path) -> list[str]:
    assets = root / "docs" / "ASSETS.md"
    if not assets.is_file():
        return [f"{assets}: missing"]
    text = assets.read_text(encoding="utf-8")
    rows, problems = manifest_rows(text)
    if not rows:
        return problems
    listed = set()
    for line_no, cells in rows:
        loc = f"docs/ASSETS.md:{line_no}"
        if len(cells) != len(HEADER):
            problems.append(f"{loc}: expected {len(HEADER)} columns, found {len(cells)}")
            continue
        files_cell, source_cell, licence_cell, author_cell = cells
        patterns = manifest_patterns(files_cell)
        if not patterns:
            problems.append(f"{loc}: no asset file named")
        for index, (label, value) in enumerate(zip(HEADER[1:], (source_cell, licence_cell, author_cell))):
            if not value:
                problems.append(f"{loc}: missing {label.lower()} line")
        if licence_cell and not LICENCE_RE.search(licence_cell):
            problems.append(f"{loc}: licence '{licence_cell}' has no allowed licence kind")
        for pattern in patterns:
            listed.update(expand_path(root, pattern))
    for rel in sorted(covered_files(root) - listed):
        problems.append(f"{rel}: shipped asset has no licence line in docs/ASSETS.md")
    return problems


def selftest() -> int:
    with tempfile.TemporaryDirectory() as tmp:
        root = Path(tmp)
        (root / "docs").mkdir()
        (root / "assets").mkdir()
        (root / "assets" / "pic.webp").write_bytes(b"x")
        good = (
            "# Assets\n\n## Licence manifest\n\n"
            "| Asset files | Source / tool | Licence | Author |\n|---|---|---|---|\n"
            "| `assets/pic.webp` | tool | CC0 | author |\n"
        )
        (root / "docs" / "ASSETS.md").write_text(good, encoding="utf-8")
        if check(root):
            print("selftest: good manifest should pass", file=sys.stderr)
            return 1
        missing_line = good.replace("| `assets/pic.webp` | tool | CC0 | author |\n", "")
        (root / "docs" / "ASSETS.md").write_text(missing_line, encoding="utf-8")
        if not check(root):
            print("selftest: missing licence row was not caught", file=sys.stderr)
            return 1
        missing_cell = good.replace("| CC0 |", "|  |")
        (root / "docs" / "ASSETS.md").write_text(missing_cell, encoding="utf-8")
        if not check(root):
            print("selftest: missing licence cell was not caught", file=sys.stderr)
            return 1
    print("check_licences selftest ok")
    return 0


def main(argv: list[str]) -> int:
    if "--selftest" in argv:
        return selftest()
    root = Path(__file__).resolve().parent.parent
    problems = check(root)
    for item in problems:
        print("FAIL " + item)
    if problems:
        print(f"{len(problems)} licence manifest problem(s)")
        return 1
    print("licence manifest ok")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
