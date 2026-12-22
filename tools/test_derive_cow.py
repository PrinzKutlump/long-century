#!/usr/bin/env python3
"""Unit tests for the pure helpers of tools/derive_cow.py."""

import csv
import tempfile
import unittest
from pathlib import Path

import derive_cow


def write_csv(path, rows):
    with path.open("w", encoding="utf-8", newline="") as stream:
        csv.writer(stream).writerows(rows)


class DeriveCowTests(unittest.TestCase):
    def test_csv_rows_strips_bom_keys_and_blank_values(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "rows.csv"
            path.write_text(
                "\ufeff WarNum , StartYear ,Note,\n W1 , 1836 , hello ,x,extra\n W2 , , ,\n",
                encoding="utf-8",
            )
            self.assertEqual(
                list(derive_cow.csv_rows(path)),
                [
                    {"warnum": "W1", "startyear": "1836", "note": "hello"},
                    {"warnum": "W2", "startyear": "", "note": ""},
                ],
            )

    def test_summarize_wars_counts_decades_great_powers_and_earliest_year(self):
        header = ["warnum", "startyear1", "startyear", "ccode", "ccode1", "ccode2", "ccodea", "ccodeb"]
        rows = [
            ["W1", "1835", "", "", "", "", "", ""],
            ["W1", "1838", "", "", "", "", "", ""],
            ["W2", "1836", "", "2", "", "", "", ""],
            ["W3", "1841", "", "999", "", "", "", ""],
            ["W4", "", "1845", "", "325", "", "", ""],
            ["W5", "1936", "", "999", "", "", "", ""],
            ["W6", "1937", "", "200", "", "", "", ""],
            ["W7", "0", "", "999", "", "", "", ""],
            ["W7", "1850", "", "", "640", "", "", ""],
            ["W8", "1900", "", "", "", "", "", ""],
            ["W8", "1900", "", "", "", "", "710", ""],
        ]
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "wars.csv"
            write_csv(path, [header, *rows])
            result = derive_cow.summarize_wars(path)
        self.assertEqual(
            result,
            {
                "total": [1, 2, 1, 0, 0, 0, 0, 1, 0, 0, 1],
                "great_powers": [1, 1, 1, 0, 0, 0, 0, 1, 0, 0, 0],
            },
        )

    def test_summarize_nmc_clamps_snapshots_ranks_pool_and_counts_states(self):
        header = ["year", "ccode", "milper", "irst", "tpop", "cinc"]
        rows = []
        for cc in range(1, 9):
            rows.append(["1850", str(cc), str(0 if cc == 1 else (2 if cc == 2 else (-3 if cc == 3 else cc))),
                         str(0 if cc == 2 else (10 if cc == 1 else cc * 10)), "5", str(cc)])
        for cc in range(1, 9):
            rows.append(["1880", str(cc), str(cc), str(cc), str(cc), str(cc)])
        rows.append(["1880", "9", "0", "100", "100", "9.5"])
        for cc in range(1, 9):
            rows.append(["1914", str(cc), "0", "0", "0", str(cc)])
        for year, cc in [("1836", "20"), ("1837", "21"), ("1936", "22"),
                         ("1935", "23"), ("1937", "24"), ("1835", "25")]:
            rows.append([year, cc, "", "", "", ""])
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "nmc.csv"
            write_csv(path, [header, *rows])
            states, aggregate = derive_cow.summarize_nmc(path)

        self.assertEqual(
            states,
            {
                "formed": [1, 0, 8, 0, 0, 1, 0, 0, 0, 0, 2],
                "destroyed": [2, 0, 0, 0, 0, 1, 0, 0, 8, 0, 1],
            },
        )
        year1850 = aggregate[1850]
        self.assertEqual(year1850["pool"], [8, 7, 6, 5, 4, 3, 2, 1])
        self.assertEqual(
            year1850["metrics"]["milper"],
            {
                "shares": [0.25, 0.21875, 0.1875, 0.15625, 0.125, 0.0, 0.0625, 0.0],
                "top": [8, 7, 6, 5, 4, 2, 1, 3],
            },
        )
        self.assertEqual(
            year1850["metrics"]["irst"]["shares"],
            [0.23529412, 0.20588235, 0.17647059, 0.14705882,
             0.11764706, 0.08823529, 0.0, 0.02941176],
        )
        self.assertEqual(year1850["metrics"]["irst"]["top"], [8, 7, 6, 5, 4, 3, 1, 2])
        self.assertEqual(year1850["metrics"]["tpop"]["shares"], [0.125] * 8)
        self.assertEqual(year1850["metrics"]["tpop"]["top"], [1, 2, 3, 4, 5, 6, 7, 8])

        year1880 = aggregate[1880]
        self.assertEqual(year1880["pool"], [9, 8, 7, 6, 5, 4, 3, 2])
        self.assertEqual(
            year1880["metrics"]["milper"],
            {
                "shares": [0.0, 0.22857143, 0.2, 0.17142857, 0.14285714,
                           0.11428571, 0.08571429, 0.05714286],
                "top": [8, 7, 6, 5, 4, 3, 2, 1],
            },
        )
        self.assertEqual(
            year1880["metrics"]["irst"]["shares"],
            [0.74074074, 0.05925926, 0.05185185, 0.04444444,
             0.03703704, 0.02962963, 0.02222222, 0.01481481],
        )
        self.assertEqual(year1880["metrics"]["irst"]["top"], [9, 8, 7, 6, 5, 4, 3, 2])

        year1914 = aggregate[1914]
        self.assertEqual(year1914["pool"], [8, 7, 6, 5, 4, 3, 2, 1])
        for metric in derive_cow.METRICS:
            self.assertEqual(year1914["metrics"][metric]["shares"], [0.0] * 8)
            self.assertEqual(year1914["metrics"][metric]["top"], [1, 2, 3, 4, 5, 6, 7, 8])

    def test_summarize_nmc_rejects_fewer_than_eight_snapshot_countries(self):
        header = ["year", "ccode", "milper", "irst", "tpop", "cinc"]
        rows = [["1850", str(cc), "1", "1", "1", "1"] for cc in range(1, 8)]
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "short.csv"
            write_csv(path, [header, *rows])
            with self.assertRaisesRegex(ValueError, "at least eight countries for 1850"):
                derive_cow.summarize_nmc(path)


if __name__ == "__main__":
    unittest.main()
