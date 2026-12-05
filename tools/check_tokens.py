#!/usr/bin/env python3
"""FE1 (#596): check src/styles/tokens.css.

Fails if a required token is missing from the Day (:root) or Night
(html[data-theme="dark"]:root) block, if a hex value is malformed, or if a
Day/Night hex value that docs/ART_STYLE_GUIDE.md lists differs from tokens.css.
Usage: python3 tools/check_tokens.py
"""
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TOKENS = os.path.join(ROOT, "src", "styles", "tokens.css")
GUIDE = os.path.join(ROOT, "docs", "ART_STYLE_GUIDE.md")

REQUIRED = ["paper", "glass", "ink", "gold", "brass-deep", "crimson",
            "sea", "good", "muted", "on-gold"]
HEX_OK = re.compile(r"^#([0-9a-fA-F]{3,4}|[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$")
# guide token -> tokens.css names, in the order their light-column hex values appear
GUIDE_MAP = {"--paper": ["paper"], "--ink": ["ink"],
             "--gold": ["gold", "brass-deep"], "--crimson": ["crimson"],
             "--sea": ["sea"]}

errors = []


def block(text, selector):
    m = re.search(re.escape(selector) + r"\s*\{([^}]*)\}", text)
    if not m:
        errors.append(f"no block for {selector}")
        return {}
    return dict(re.findall(r"--lc-([a-z0-9-]+)\s*:\s*([^;]+);", m.group(1)))


def main():
    with open(TOKENS, encoding="utf8") as f:
        text = re.sub(r"/\*.*?\*/", "", f.read(), flags=re.S)
    day = block(text, ":root")
    night = block(text, 'html[data-theme="dark"]:root')
    print(f"tokens.css: {len(day)} Day and {len(night)} Night declarations")

    for name in REQUIRED:
        for label, tab in (("Day", day), ("Night", night)):
            if name not in tab:
                errors.append(f"{label} block lacks --lc-{name}")
    print(f"required names checked in both blocks: {', '.join(REQUIRED)}")

    hexes = 0
    for label, tab in (("Day", day), ("Night", night)):
        for name, val in tab.items():
            for h in re.findall(r"#[0-9A-Za-z]+", val):
                hexes += 1
                if not HEX_OK.match(h):
                    errors.append(f"{label} --lc-{name}: malformed hex {h}")
    print(f"hex values checked for format: {hexes}")

    with open(GUIDE, encoding="utf8") as f:
        rows = [r for r in f.read().splitlines() if r.startswith("|")]
    compared = 0
    for row in rows:
        cells = [c.strip() for c in row.strip("|").split("|")]
        if len(cells) < 4:
            continue
        names = GUIDE_MAP.get(cells[1].strip("`"))
        if not names:
            continue
        light = re.findall(r"#[0-9a-fA-F]{6}", cells[2])
        dark = re.findall(r"#[0-9a-fA-F]{6}", cells[3])
        for css_name, guide_hex in zip(names, light):
            compared += 1
            got = day.get(css_name, "").lower()
            if got != guide_hex.lower():
                errors.append(f"Day --lc-{css_name} is {got}, guide says {guide_hex}")
        for guide_hex in dark[:1]:
            compared += 1
            got = night.get(names[0], "").lower()
            if got != guide_hex.lower():
                errors.append(f"Night --lc-{names[0]} is {got}, guide says {guide_hex}")
    print(f"Day/Night hex values compared with ART_STYLE_GUIDE.md: {compared}")

    if errors:
        print("FAIL")
        for e in errors:
            print(" -", e)
        return 1
    print("PASS")
    return 0


if __name__ == "__main__":
    sys.exit(main())
