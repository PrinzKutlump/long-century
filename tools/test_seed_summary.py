#!/usr/bin/env python3
"""OC-T18 (#1882, B513): unittest for the pure helpers of tools/seed_summary.py."""
import contextlib
import io
import json
import os
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import seed_summary  # noqa: E402


def write_run(root, seed, decades, summary, header=None):
    """Write <root>/<seed>.jsonl with a header, decade rows and a summary row."""
    path = Path(root) / f"{seed}.jsonl"
    header = header if header is not None else {"seed": seed, "player": None}
    lines = [json.dumps(header)] + [json.dumps(row) for row in decades] + [json.dumps(summary)]
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")
    return path


def sample_decades():
    rows = []
    for i in range(10):
        rows.append({
            "year": 1936 if i == 9 else 1900 + i,
            "wars": 7 if i == 9 else 0,
            "destroyed": 3 if i == 9 else 0,
            "prices": {"grain": 2.0 + i * 0.5, "coal": 1.0 + i * 0.1},
            "msPerMonth": 10.0 + i,
            "saveBytes": 100000 + i * 1000,
        })
    return rows


class SeedSummaryTests(unittest.TestCase):
    def test_constants_are_fixed(self):
        self.assertEqual((7, 3, 11, 21, 5, 13, 17, 29), seed_summary.SEEDS)
        self.assertEqual((1830, 1840, 1850, 1860, 1870, 1880, 1890, 1900, 1910, 1920, 1930),
                         seed_summary.DECADES)

    def test_outcomes_formats_all_columns(self):
        with tempfile.TemporaryDirectory() as temp:
            summary = {
                "warsByDecade": {"1830": 1, "1850": 2, "1930": 4},
                "formations": {"GER": "1871", "japan": "1868", "union": "1865"},
            }
            write_run(temp, 7, sample_decades(), summary)
            row = seed_summary.outcomes(Path(temp), 7)
        self.assertEqual([
            "1 / 0 / 2 / 0 / 0 / 0 / 0 / 0 / 0 / 0 / 4",
            "3", "1871", "—", "1868", "1865", "1.00–6.50", "19.0", "109000",
        ], row)

    def test_outcomes_defaults_missing_values_to_zero_and_dash(self):
        with tempfile.TemporaryDirectory() as temp:
            summary = {"warsByDecade": {"1930": 0}, "formations": {}}
            decades = sample_decades()
            decades[-1]["wars"] = 0
            write_run(temp, 3, decades, summary)
            row = seed_summary.outcomes(Path(temp), 3)
        self.assertEqual("0 / 0 / 0 / 0 / 0 / 0 / 0 / 0 / 0 / 0 / 0", row[0])
        self.assertEqual(["—", "—", "—", "—"], row[2:6])

    def test_outcomes_checks_header_and_requires_ten_decades_ending_1936(self):
        with tempfile.TemporaryDirectory() as temp:
            summary = {"warsByDecade": {}, "formations": {}}
            path = write_run(temp, 5, sample_decades(), summary, header={"seed": 5, "player": "SWI"})
            with self.assertRaisesRegex(ValueError, "Incomplete AI century"):
                seed_summary.outcomes(Path(temp), 5)
            little = sample_decades()[:9]
            little[-1]["year"] = 1936
            write_run(temp, 5, little, summary)
            with self.assertRaisesRegex(ValueError, "Incomplete AI century"):
                seed_summary.outcomes(Path(temp), 5)
            wrong_year = sample_decades()
            wrong_year[-1]["year"] = 1935
            write_run(temp, 5, wrong_year, summary)
            with self.assertRaisesRegex(ValueError, "Incomplete AI century"):
                seed_summary.outcomes(Path(temp), 5)
            self.assertTrue(path.exists())

    def test_outcomes_checks_war_total_matches_final_decade(self):
        with tempfile.TemporaryDirectory() as temp:
            summary = {"warsByDecade": {"1930": 4}, "formations": {}}
            write_run(temp, 11, sample_decades(), summary)
            with self.assertRaisesRegex(ValueError, "Inconsistent war totals"):
                seed_summary.outcomes(Path(temp), 11)

    def test_main_prints_one_current_row_per_seed(self):
        def fake_outcomes(path, seed):
            return [f"w{seed}", "x", "G", "I", "J", "U", "1.00–2.00", "9.9", "123"]

        out = io.StringIO()
        with mock.patch.object(seed_summary, "outcomes", side_effect=fake_outcomes) as outcomes:
            with contextlib.redirect_stdout(out):
                seed_summary.main("/head")
        lines = out.getvalue().splitlines()
        self.assertEqual("## Eight AI-only centuries", lines[0])
        self.assertEqual("", lines[1])
        self.assertEqual(6 + len(seed_summary.SEEDS), len(lines))
        self.assertEqual("| 7 | Current | w7 | x | G | I | J | U | 1.00–2.00 | 9.9 | 123 |", lines[6])
        self.assertEqual("| 29 | Current | w29 | x | G | I | J | U | 1.00–2.00 | 9.9 | 123 |", lines[13])
        self.assertEqual([(Path("/head"), 7), (Path("/head"), 3)],
                         [c.args for c in outcomes.call_args_list[:2]])

    def test_main_with_base_prints_pr_and_main_base_rows(self):
        out = io.StringIO()
        calls = []

        def fake_outcomes(path, seed):
            calls.append((path, seed))
            return ["r", "x", "G", "I", "J", "U", "1.00–2.00", "9.9", "123"]

        with mock.patch.object(seed_summary, "outcomes", side_effect=fake_outcomes):
            with contextlib.redirect_stdout(out):
                seed_summary.main("HEAD", "BASE")
        lines = out.getvalue().splitlines()
        self.assertEqual(len(lines), 6 + 2 * len(seed_summary.SEEDS))
        self.assertEqual("| 7 | PR | r | x | G | I | J | U | 1.00–2.00 | 9.9 | 123 |", lines[6])
        self.assertEqual("| 7 | Main base | r | x | G | I | J | U | 1.00–2.00 | 9.9 | 123 |", lines[7])
        self.assertEqual((Path("HEAD"), 7), calls[0])
        self.assertEqual((Path("BASE"), 7), calls[1])


if __name__ == "__main__":
    unittest.main()
