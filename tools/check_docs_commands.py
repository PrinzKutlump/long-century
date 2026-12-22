#!/usr/bin/env python3
"""Flag old JS test commands in the agent quickstart and ops docs (standard library only)."""
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOCS = ("docs/AGENT_QUICKSTART.md", "docs/AGENT_OPS.md")
TOKENS = ("run_tests.js", "npm run", "npm test")
HISTORY = re.compile(r"^\s*HISTORY\b")


def scan():
    hits = []
    for rel in DOCS:
        path = os.path.join(ROOT, rel)
        with open(path, encoding="utf-8") as f:
            for number, line in enumerate(f, 1):
                if HISTORY.match(line):
                    continue
                if any(token in line for token in TOKENS):
                    hits.append(f"{rel}:{number}")
    return hits


def main():
    hits = scan()
    for hit in hits:
        print(hit)
    return 1 if hits else 0


if __name__ == "__main__":
    sys.exit(main())
