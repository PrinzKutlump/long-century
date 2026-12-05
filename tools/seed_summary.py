#!/usr/bin/env python3
"""Summarize eight century JSONL runs, optionally paired with their PR base."""
import json
import sys
from pathlib import Path

SEEDS = (7, 3, 11, 21, 5, 13, 17, 29)
DECADES = tuple(range(1830, 1940, 10))


def outcomes(path, seed):
    rows = [json.loads(line) for line in (path / f"{seed}.jsonl").read_text().splitlines()]
    header, *decades, summary = rows
    if header != {"seed": seed, "player": None} or len(decades) != 10 or decades[-1]["year"] != 1936:
        raise ValueError(f"Incomplete AI century: {path}, seed {seed}")
    final = decades[-1]
    wars = summary["warsByDecade"]
    if sum(wars.values()) != final["wars"]:
        raise ValueError(f"Inconsistent war totals: {path}, seed {seed}")
    formations = summary["formations"]
    prices = [price for row in decades for price in row["prices"].values()]
    return [
        " / ".join(str(wars.get(str(decade), 0)) for decade in DECADES),
        str(final["destroyed"]),
        *(formations.get(tag, "—") for tag in ("GER", "ITA", "japan", "union")),
        f"{min(prices):.2f}–{max(prices):.2f}",
        f"{max(row['msPerMonth'] for row in decades):.1f}",
        str(max(row["saveBytes"] for row in decades)),
    ]


def main(head, base=None):
    print("## Eight AI-only centuries")
    print("\nWars are listed by decade from the 1830s through the 1930s. "
          "Price range spans all sampled decades and tracked goods. Timing and save bytes are maxima of decade samples.")
    print("\n| Seed | Revision | Wars by decade | States ended | Germany | Italy | Japan westernised | Union | Price range | ms/month | Save bytes |")
    print("|---:|---|---|---:|---|---|---|---|---|---:|---:|")
    revisions = [("PR", head), ("Main base", base)] if base else [("Current", head)]
    for seed in SEEDS:
        for label, path in revisions:
            row = outcomes(Path(path), seed)
            print("| " + " | ".join([str(seed), label, *row]) + " |")


if __name__ == "__main__":
    main(*sys.argv[1:])
