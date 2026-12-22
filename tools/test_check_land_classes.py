#!/usr/bin/env python3
"""Unit tests for tools/check_land_classes.py using temporary CSV files."""

import contextlib
import csv
import io
import tempfile
import unittest
import warnings
from pathlib import Path

import check_land_classes as cl


class CheckLandClassesTests(unittest.TestCase):
    def setUp(self):
        self._saved = (cl.ANCHORS, cl.CLASSES)

    def tearDown(self):
        cl.ANCHORS, cl.CLASSES = self._saved

    def make_data(self, tmp, lands=None, anchors=None):
        root = Path(tmp)
        anchor_path = root / "anchors.csv"
        class_path = root / "land_classes.csv"
        if anchors is None:
            anchors = []
            for region, count in cl.SPLIT.items():
                anchors += [{"id": f"{region[:2]}{i}", "region": region} for i in range(count)]
        if lands is None:
            lands = []
            for i, anchor in enumerate(anchors):
                kind = ["owned", "colonizable", "inhospitable"][i % 3]
                owner = "UNADMINISTERED" if kind == "colonizable" else "OWNER"
                lands.append({"id": anchor["id"], "class": kind, "owner_1836": owner})
        with anchor_path.open("w", encoding="utf-8", newline="") as f:
            writer = csv.DictWriter(f, fieldnames=["id", "region"])
            writer.writeheader()
            writer.writerows(anchors)
        with class_path.open("w", encoding="utf-8", newline="") as f:
            writer = csv.DictWriter(f, fieldnames=["id", "class", "owner_1836"])
            writer.writeheader()
            writer.writerows(lands)
        cl.ANCHORS, cl.CLASSES = str(anchor_path), str(class_path)
        return anchors, lands

    def run_main(self):
        out = io.StringIO()
        with warnings.catch_warnings():
            warnings.simplefilter("ignore", ResourceWarning)
            with contextlib.redirect_stdout(out):
                code = cl.main()
        return code, out.getvalue()

    def test_main_passes_with_balanced_fixture(self):
        with tempfile.TemporaryDirectory() as tmp:
            anchors, lands = self.make_data(tmp)
            code, output = self.run_main()
            self.assertEqual(0, code)
            self.assertEqual(
                "rows 280: owned 94, colonizable 93, inhospitable 93\n",
                output,
            )
            self.assertEqual(280, len(anchors))
            self.assertEqual(280, len(lands))

    def test_main_reports_id_mismatch_duplicates_bad_class_and_owned_colonizable(self):
        with tempfile.TemporaryDirectory() as tmp:
            anchors, lands = self.make_data(tmp)
            lands.pop()
            lands[0]["class"] = "weird"
            lands[1]["id"] = lands[2]["id"]
            lands[3]["class"] = "colonizable"
            lands[3]["owner_1836"] = "OWNER"
            self.make_data(tmp, lands=lands, anchors=anchors)
            code, output = self.run_main()
            self.assertEqual(1, code)
            self.assertIn("FAIL ids in land_classes.csv do not match anchors.csv one-for-one\n", output)
            self.assertIn("FAIL duplicate ids\n", output)
            self.assertIn(f"FAIL {lands[0]['id']}: bad class 'weird'\n", output)
            self.assertIn(f"FAIL {lands[3]['id']}: colonizable but owned in 1836\n", output)
            self.assertNotIn("owner split says", output)

    def test_main_reports_region_split_mismatches(self):
        with tempfile.TemporaryDirectory() as tmp:
            anchors, lands = self.make_data(tmp)
            anchors[0]["region"] = "Americas"
            self.make_data(tmp, lands=lands, anchors=anchors)
            code, output = self.run_main()
            self.assertEqual(1, code)
            self.assertIn("FAIL Europe: 149 provinces, owner split says 150\n", output)
            self.assertIn("FAIL Americas: 61 provinces, owner split says 60\n", output)
            self.assertNotIn("East and South-East Asia", output)

    def test_kal_colonizable_exception_allows_an_owned_1836_province(self):
        kal = "K" + "AL"
        with tempfile.TemporaryDirectory() as tmp:
            anchors, lands = self.make_data(tmp)
            anchors[0]["id"] = kal
            lands[0]["id"] = kal
            lands[0]["class"] = "colonizable"
            lands[0]["owner_1836"] = "OWNER"
            self.make_data(tmp, lands=lands, anchors=anchors)
            code, output = self.run_main()
            self.assertEqual(0, code)
            self.assertTrue(output.endswith("\n"))
            self.assertNotIn("FAIL", output)


if __name__ == "__main__":
    unittest.main()
