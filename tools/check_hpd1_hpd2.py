#!/usr/bin/env python3
"""Verify HPD1 (#171) and HPD2 (#172) province CSVs and Natural Earth PD cut files."""
import csv
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def load_csv(rel_path):
    with open(os.path.join(ROOT, rel_path), encoding="utf-8") as f:
        return list(csv.DictReader(f))


def check_dataset(csv_rel, cuts_dir_rel, expected_count):
    rows = load_csv(csv_rel)
    assert len(rows) == expected_count, f"{csv_rel}: expected {expected_count} rows, got {len(rows)}"

    req_cols = {
        "id", "name", "owner_1836", "capital", "terrain",
        "population_1836", "population_kind", "population_source",
        "coastal", "neighbours", "region", "ne_admin1_codes",
        "cut_required", "source_url",
    }
    missing_cols = req_cols - set(rows[0].keys())
    assert not missing_cols, f"{csv_rel}: missing columns {missing_cols}"

    plan = {r["id"]: r for r in load_csv("data/provinces/plan.csv")}
    seen = set()
    for r in rows:
        pid = r["id"]
        assert pid and pid not in seen, f"{csv_rel}: duplicate/empty id {pid}"
        seen.add(pid)
        assert pid in plan, f"{csv_rel}: unknown id {pid} not in plan.csv"
        assert r["owner_1836"] == plan[pid]["owner_1836"], f"{pid}: owner mismatch"
        assert int(r["population_1836"]) == int(plan[pid]["population_1836"]), f"{pid}: pop mismatch"
        assert r["population_kind"] == "planning_estimate", f"{pid}: population_kind must be planning_estimate"
        assert r["coastal"] in ("yes", "no"), f"{pid}: invalid coastal {r['coastal']}"
        assert r["source_url"].startswith("https://"), f"{pid}: invalid source_url {r['source_url']}"
        for nb in [x.strip() for x in r["neighbours"].split(";") if x.strip()]:
            assert nb in plan, f"{pid}: unknown neighbour {nb}"
            nb_nbs = [x.strip() for x in plan[nb]["neighbours"].split(";") if x.strip()]
            assert pid in nb_nbs, f"{pid}: asymmetric neighbour {nb}"

    geojson_path = os.path.join(ROOT, cuts_dir_rel, "cuts.geojson")
    md_path = os.path.join(ROOT, cuts_dir_rel, "cuts.md")
    assert os.path.exists(geojson_path) and os.path.exists(md_path), f"Missing cut files in {cuts_dir_rel}"
    cuts = json.load(open(geojson_path, encoding="utf-8"))
    for feat in cuts["features"]:
        props = feat["properties"]
        assert props["id"] in seen, f"{geojson_path}: cut id {props['id']} not in {csv_rel}"
        assert props.get("cut_note") and props.get("cut_source"), f"{props['id']}: missing cut note/source"
        assert "Natural Earth" in props["cut_source"], f"{props['id']}: must cite Natural Earth PD source"

    print(f"PASS {csv_rel}: {len(rows)} rows, {len(cuts['features'])} Natural Earth PD cuts, 0 errors")


def main():
    check_dataset("data/provinces/europe.csv", "art/geo/europe", 195)
    check_dataset("data/provinces/sasia-namerica.csv", "art/geo/sasia-namerica", 87)


if __name__ == "__main__":
    main()
