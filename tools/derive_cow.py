#!/usr/bin/env python3
"""Generate publishable COW aggregates from CSV inputs kept in the private archive.

Run in the archive with --inter-state, --extra-state, --intra-state and --nmc
pointing to their source CSVs. Copy only the result of --out to the public
repository as data/derived/cow_summary.json, then run tools/calibrate_cow.py.
"""
import argparse
import csv
import json
from collections import defaultdict
from pathlib import Path

from calibrate_cow import DECADES, SNAP_YEARS, decade

GP_CODES = {2, 200, 220, 255, 300, 325, 365, 640, 710, 740}
METRICS = ("milper", "irst", "tpop")
CITATIONS = (
    "Sarkees and Wayman (2010), Resort to War: 1816–2007 "
    "(inter-state and extra-state v4.0, intra-state v4.1), https://correlatesofwar.org/data-sets/cow-war/",
    "Correlates of War Project, National Material Capabilities v7.0, "
    "https://correlatesofwar.org/data-sets/national-material-capabilities/",
)


def csv_rows(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        for row in csv.DictReader(stream):
            yield {key.strip().lower(): value.strip() for key, value in row.items() if key and value is not None}


def summarize_wars(path):
    first, great_powers = {}, set()
    for row in csv_rows(path):
        war = row["warnum"]
        year = int(row.get("startyear1") or row["startyear"])
        if year > 0:
            first[war] = min(first.get(war, year), year)
        codes = (row.get("ccode"), row.get("ccode1"), row.get("ccode2"), row.get("ccodea"), row.get("ccodeb"))
        if any(int(code) in GP_CODES for code in codes if code):
            great_powers.add(war)
    rows = {"total": [0] * len(DECADES), "great_powers": [0] * len(DECADES)}
    for war, year in first.items():
        if 1836 <= year <= 1936:
            bucket = decade(year)
            rows["total"][bucket] += 1
            rows["great_powers"][bucket] += war in great_powers
    return rows


def summarize_nmc(path):
    snapshots, life = defaultdict(dict), defaultdict(list)
    for row in csv_rows(path):
        year, country = int(row["year"]), int(row["ccode"])
        life[country].append(year)
        if year in SNAP_YEARS:
            snapshots[year][country] = {k: max(0.0, float(row[k])) for k in (*METRICS, "cinc")}
    states = {"formed": [0] * len(DECADES), "destroyed": [0] * len(DECADES)}
    for years in life.values():
        first, last = min(years), max(years)
        if 1837 <= first <= 1936:
            states["formed"][decade(first)] += 1
        if 1836 <= last < 1936:
            states["destroyed"][decade(last + 1)] += 1
    aggregate = {}
    for year in SNAP_YEARS:
        countries = snapshots[year]
        pool = sorted(countries, key=lambda cc: -countries[cc]["cinc"])[:8]
        if len(pool) != 8:
            raise ValueError(f"NMC source must contain at least eight countries for {year}")
        metrics = {}
        for metric in METRICS:
            values = [countries[cc][metric] for cc in pool]
            total = sum(values) or 1
            top = sorted(countries, key=lambda cc: -countries[cc][metric])[:8]
            metrics[metric] = {"shares": [round(value / total, 8) for value in values], "top": top}
        aggregate[year] = {"pool": pool, "metrics": metrics}
    return states, aggregate


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for kind in ("inter-state", "extra-state", "intra-state", "nmc"):
        parser.add_argument(f"--{kind}", type=Path, required=True)
    parser.add_argument("--out", type=Path, required=True)
    args = parser.parse_args()
    states, snapshots = summarize_nmc(args.nmc)
    wars = {
        kind: summarize_wars(getattr(args, kind.replace("-", "_")))
        for kind in ("inter-state", "extra-state", "intra-state")
    }
    result = {"schema": 1, "citations": CITATIONS, "decades": DECADES, "wars": wars,
              "states": states, "snapshots": snapshots}
    args.out.parent.mkdir(parents=True, exist_ok=True)
    args.out.write_text(json.dumps(result, indent=2, allow_nan=False) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
