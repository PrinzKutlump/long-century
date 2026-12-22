#!/usr/bin/env python3
"""Unit tests for the helpers of tools/check_port_harbours.py (standard library only)."""

import json
import math
import tempfile
import unittest
from pathlib import Path

import check_port_harbours as cph


class PortHarboursTests(unittest.TestCase):
    def setUp(self):
        self._saved = (cph.SPOTS, cph.ANCHORS, cph.REPORT)

    def tearDown(self):
        cph.SPOTS, cph.ANCHORS, cph.REPORT = self._saved

    def test_haversine_km_known_distances(self):
        self.assertAlmostEqual(0.0, cph.haversine_km(12.3, 45.6, 12.3, 45.6), 12)
        self.assertAlmostEqual(111.19492664455873, cph.haversine_km(0, 0, 0, 1), 8)
        self.assertAlmostEqual(math.pi * cph.EARTH_KM, cph.haversine_km(0, 0, 180, 0), 8)
        self.assertAlmostEqual(111.19492664455873, cph.haversine_km(10, 20, 10, 21), 8)

    def test_nearest_coast_km_filters_the_degree_window_then_falls_back(self):
        self.assertEqual(0.0, cph.nearest_coast_km(0, 0, [(0.0, 0.0), (5.0, 5.0)]))
        windowed = cph.nearest_coast_km(0, 0.5, [(2.1, 0.5), (1.9, 1.9)])
        self.assertAlmostEqual(cph.haversine_km(0, 0.5, 1.9, 1.9), windowed, 12)
        self.assertAlmostEqual(
            cph.haversine_km(40, 40, 50, 50),
            cph.nearest_coast_km(40, 40, [(0.0, 0.0), (50.0, 50.0), (10.0, 10.0)]),
            12,
        )
        self.assertTrue(math.isinf(cph.nearest_coast_km(0, 0, [])))

    def test_load_rows_keeps_only_snapped_ports_sorted_with_anchor_fields(self):
        inland = next(iter(cph.INLAND))
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            spots = root / "spots.json"
            anchors = root / "anchors.csv"
            spots.write_text(json.dumps({
                "B": ["port snapped to coast"], "A": ["port snapped to coast", "other"],
                "C": ["not snapped"], inland: ["port snapped to coast"],
            }), encoding="utf-8")
            anchors.write_text(
                "id,anchor_place,lon,lat\n"
                "A,Alpha,0,0\nB,Beta,0,1\nC,Gamma,0,2\n"
                f"{inland},Inland,5,5\n",
                encoding="utf-8",
            )
            cph.SPOTS, cph.ANCHORS = spots, anchors
            rows = cph.load_rows([(0.0, 0.0), (0.0, 1.0), (5.0, 5.0)])
            self.assertEqual(["A", "B", inland], [row[0] for row in rows])
            self.assertEqual(("A", "Alpha", 0.0), rows[0])
            self.assertEqual("Beta", rows[1][1])
            self.assertEqual(0.0, rows[1][2])
            self.assertEqual("Inland", rows[2][1])
            self.assertEqual(0.0, rows[2][2])

    def test_write_report_lists_far_ports_and_inland_exception(self):
        inland = next(iter(cph.INLAND))
        with tempfile.TemporaryDirectory() as tmp:
            report = Path(tmp) / "docs" / "audit" / "report.md"
            cph.REPORT = report
            rows = [("P1", "Near", 10.04), ("P2", "Far", 30.14), (inland, "Inside", 99.0)]
            cph.write_report(rows)
            text = report.read_text(encoding="utf-8")
            self.assertTrue(text.startswith("# Port harbour check (MAP4c, B424)\n"), text)
            self.assertIn("| P1 | Near | 10.0 |\n", text)
            self.assertIn("| P2 | Far | 30.1 |\n", text)
            self.assertIn(f"| {inland} | Inside | 99.0 |\n", text)
            self.assertIn("## Ports more than 30 km from the coast\n\n- P2 (Far): 30.1 km\n", text)
            self.assertNotIn("- P1 (Near)", text)
            self.assertIn(f"## Inland by design\n\n- {inland} (Inside): 99.0 km", text)
            self.assertTrue(text.endswith("threshold\n"), text)

            cph.write_report([("P1", "Near", 1.0)])
            clean = report.read_text(encoding="utf-8")
            self.assertIn("## Ports more than 30 km from the coast\n\nnone\n", clean)
            self.assertIn("## Inland by design\n\nnone\n", clean)


if __name__ == "__main__":
    unittest.main()
