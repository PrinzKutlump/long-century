#!/usr/bin/env python3
"""Unit tests for tools/check_hpd1_hpd2.py using a temporary repository root."""

import contextlib
import csv
import io
import json
import tempfile
import unittest
from pathlib import Path
from unittest import mock

import check_hpd1_hpd2 as mod


COLUMNS = [
    "id", "name", "owner_1836", "capital", "terrain", "population_1836",
    "population_kind", "population_source", "coastal", "neighbours",
    "region", "ne_admin1_codes", "cut_required", "source_url",
]
PLAN_COLUMNS = ["id", "owner_1836", "population_1836", "neighbours"]
DATASET = "data/provinces/test.csv"
CUTS = "art/geo/test"


class CheckHpd1Hpd2Tests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        patcher = mock.patch.object(mod, "ROOT", str(self.root))
        patcher.start()
        self.addCleanup(patcher.stop)
        self.write_csv("data/provinces/plan.csv", PLAN_COLUMNS, self.plan_rows())
        self.write_csv(DATASET, COLUMNS, [self.row("P1", neighbours="P2")])
        self.write_cuts(self.cuts_features())

    def plan_rows(self):
        return [
            {"id": "P1", "owner_1836": "ownerA", "population_1836": "100", "neighbours": "P2"},
            {"id": "P2", "owner_1836": "ownerA", "population_1836": "200", "neighbours": "P1"},
        ]

    def row(self, pid="P1", **overrides):
        data = {
            "id": pid,
            "name": "Name " + pid,
            "owner_1836": "ownerA",
            "capital": "Town",
            "terrain": "plain",
            "population_1836": "100",
            "population_kind": "planning_estimate",
            "population_source": "fixture",
            "coastal": "no",
            "neighbours": "",
            "region": "region",
            "ne_admin1_codes": "NA",
            "cut_required": "no",
            "source_url": "https://example.test/source",
        }
        data.update(overrides)
        return data

    def write_csv(self, rel, fieldnames, rows):
        path = self.root / rel
        path.parent.mkdir(parents=True, exist_ok=True)
        with open(path, "w", encoding="utf-8", newline="") as handle:
            writer = csv.DictWriter(handle, fieldnames=fieldnames)
            writer.writeheader()
            writer.writerows(rows)

    def cuts_features(self, pid="P1"):
        return [{
            "type": "Feature",
            "properties": {"id": pid, "cut_note": "note", "cut_source": "Natural Earth PD"},
            "geometry": None,
        }]

    def write_cuts(self, features):
        cuts_dir = self.root / CUTS
        cuts_dir.mkdir(parents=True, exist_ok=True)
        payload = {"type": "FeatureCollection", "features": features}
        (cuts_dir / "cuts.geojson").write_text(json.dumps(payload), encoding="utf-8")
        (cuts_dir / "cuts.md").write_text("# cuts\n", encoding="utf-8")

    def run_check(self, csv_rel=DATASET, cuts_rel=CUTS, expected=1):
        return mod.check_dataset(csv_rel, cuts_rel, expected)

    def test_load_csv_reads_relative_rows_under_root(self):
        self.write_csv("data/provinces/sample.csv", ["id", "value"], [
            {"id": "A", "value": "1"},
            {"id": "B", "value": "2,3"},
        ])
        self.assertEqual(
            [{"id": "A", "value": "1"}, {"id": "B", "value": "2,3"}],
            mod.load_csv("data/provinces/sample.csv"),
        )
        self.write_csv("data/provinces/empty.csv", ["id"], [])
        self.assertEqual([], mod.load_csv("data/provinces/empty.csv"))

    def test_check_dataset_passes_and_prints_summary(self):
        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            result = self.run_check()
        self.assertIsNone(result)
        self.assertEqual(
            "PASS data/provinces/test.csv: 1 rows, 1 Natural Earth PD cuts, 0 errors\n",
            out.getvalue(),
        )

    def test_check_dataset_rejects_bad_row_count_and_missing_columns(self):
        with self.assertRaisesRegex(AssertionError, "expected 2 rows, got 1"):
            self.run_check(expected=2)
        header = [c for c in COLUMNS if c != "region"]
        row = self.row("P1", neighbours="P2")
        del row["region"]
        self.write_csv(DATASET, header, [row])
        with self.assertRaisesRegex(AssertionError, "missing columns .*region"):
            self.run_check()

    def test_check_dataset_rejects_bad_ids_and_mismatched_plan_fields(self):
        cases = [
            ("duplicate id", [self.row("P1"), self.row("P1")], 2, "duplicate/empty id P1"),
            ("unknown id", [self.row("P9")], 1, "unknown id P9 not in plan.csv"),
            ("owner mismatch", [self.row("P1", owner_1836="ownerB")], 1, "P1: owner mismatch"),
            ("population mismatch", [self.row("P1", population_1836="101")], 1, "P1: pop mismatch"),
        ]
        for name, rows, expected, pattern in cases:
            with self.subTest(name):
                self.write_csv(DATASET, COLUMNS, rows)
                with self.assertRaisesRegex(AssertionError, pattern):
                    self.run_check(expected=expected)

    def test_check_dataset_rejects_bad_field_values_and_asymmetric_neighbours(self):
        bad_rows = [
            ("population kind", {"population_kind": "guess"}, "population_kind must be planning_estimate"),
            ("coastal value", {"coastal": "maybe"}, "invalid coastal maybe"),
            ("source url", {"source_url": "http://example.test"}, "invalid source_url"),
            ("unknown neighbour", {"neighbours": "P9"}, "unknown neighbour P9"),
            ("asymmetric neighbour", {"neighbours": "P2"}, "asymmetric neighbour P2"),
        ]
        for name, overrides, pattern in bad_rows:
            with self.subTest(name):
                plan = self.plan_rows()
                if name == "asymmetric neighbour":
                    plan[1]["neighbours"] = ""
                self.write_csv("data/provinces/plan.csv", PLAN_COLUMNS, plan)
                self.write_csv(DATASET, COLUMNS, [self.row("P1", **overrides)])
                with self.assertRaisesRegex(AssertionError, pattern):
                    self.run_check()

    def test_check_dataset_rejects_bad_cut_files_and_properties(self):
        with self.subTest("missing geojson"):
            (self.root / CUTS / "cuts.geojson").unlink()
            with self.assertRaisesRegex(AssertionError, "Missing cut files in art/geo/test"):
                self.run_check()
        with self.subTest("missing markdown"):
            self.write_cuts(self.cuts_features())
            (self.root / CUTS / "cuts.md").unlink()
            with self.assertRaisesRegex(AssertionError, "Missing cut files in art/geo/test"):
                self.run_check()
        bad_features = [
            ("unknown cut id", self.cuts_features("P9"), "cut id P9 not in data/provinces/test.csv"),
            ("missing note", self.cuts_features(), "P1: missing cut note/source"),
            ("missing source", self.cuts_features(), "P1: missing cut note/source"),
            ("non Natural Earth source", self.cuts_features(), "P1: must cite Natural Earth PD source"),
        ]
        for name, features, pattern in bad_features:
            with self.subTest(name):
                if name == "missing note":
                    features[0]["properties"]["cut_note"] = ""
                elif name == "missing source":
                    features[0]["properties"]["cut_source"] = ""
                elif name == "non Natural Earth source":
                    features[0]["properties"]["cut_source"] = "OpenStreetMap"
                self.write_cuts(features)
                with self.assertRaisesRegex(AssertionError, pattern):
                    self.run_check()


if __name__ == "__main__":
    unittest.main()
