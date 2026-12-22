#!/usr/bin/env python3
"""B573: unit tests for tools/check_land_coverage.py pure helpers."""
import contextlib
import importlib.util
import io
import json
import os
import tempfile
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location(
    "check_land_coverage", os.path.join(HERE, "check_land_coverage.py"))
clc = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(clc)


class CheckLandCoverageTests(unittest.TestCase):
    def test_miller_and_inverse_miller_values(self):
        x, y = clc.miller(0.0, 0.0)
        self.assertEqual(x, 0.0)
        self.assertAlmostEqual(y, -8.841550824811861e-13, delta=1e-15)
        x, y = clc.miller(10.0, 20.0)
        self.assertAlmostEqual(x, 1111.950802335329, places=9)
        self.assertAlmostEqual(y, 2253.382262207904, places=9)
        x, y = clc.miller(-120.0, -45.0)
        self.assertAlmostEqual(x, -13343.409628023946, places=9)
        self.assertAlmostEqual(y, -5369.768751980814, places=9)
        lon, lat = clc.inverse_miller(1000.0, 2000.0)
        self.assertAlmostEqual(lon, 8.99320363724538, places=9)
        self.assertAlmostEqual(lat, 17.800267415741825, places=9)
        lon, lat = clc.inverse_miller(*clc.miller(37.5, -12.25))
        self.assertAlmostEqual(lon, 37.5, places=9)
        self.assertAlmostEqual(lat, -12.25, places=9)

    def test_grid_bounds(self):
        xmin, ymin, cols, rows = clc.grid_bounds()
        self.assertAlmostEqual(xmin, -20015.114442035923, places=6)
        self.assertAlmostEqual(ymin, -7625.037274476729, places=6)
        self.assertEqual(cols, 2669)
        self.assertEqual(rows, 1287)

    def test_clip_y_keeps_and_clips_rings(self):
        self.assertEqual(clc.clip_y([], 0.0, 10.0), [])
        inside = [(0.0, 0.0), (10.0, 0.0), (10.0, 10.0)]
        self.assertEqual(clc.clip_y(inside, 0.0, 10.0), inside)
        self.assertEqual(
            clc.clip_y([(0, -15), (10, -15), (10, 5)], 0.0, 10.0),
            [(7.5, 0.0), (10.0, 0.0), (10, 5)])
        self.assertEqual(
            clc.clip_y([(0, 5), (10, 15), (0, 15)], 0.0, 10.0),
            [(0.0, 10.0), (0, 5), (5.0, 10.0)])

    def test_load_provinces_reads_polygons_and_multipolygons(self):
        doc = {
            "features": [
                {"geometry": {"type": "Polygon", "coordinates": [
                    [[0, 0], [1, 0], [1, 1], [0, 1], [0, 0]],
                    [[2, 2], [2, 2]],
                ]}},
                {"geometry": {"type": "MultiPolygon", "coordinates": [
                    [[[0, 0], [2, 0], [2, 2]]],
                    [[[5, 5], [6, 5], [6, 6], [5, 5]]],
                ]}},
                {"geometry": {"type": "Point", "coordinates": [1, 2]}},
                {"geometry": None},
                {"geometry": {"type": "Polygon", "coordinates": [
                    [[0, 0], [1, 0]],
                ]}},
            ],
        }
        with tempfile.TemporaryDirectory() as folder:
            path = os.path.join(folder, "provinces.geojson")
            with open(path, "w", encoding="utf-8") as handle:
                json.dump(doc, handle)
            polygons = clc.load_provinces(path)
        self.assertEqual(polygons, [
            [[(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0), (0.0, 0.0)]],
            [[(0.0, 0.0), (2.0, 0.0), (2.0, 2.0)]],
            [[(5.0, 5.0), (6.0, 5.0), (6.0, 6.0), (5.0, 5.0)]],
        ])

    def test_rasterize_fills_rectangle_cells(self):
        ring = [(0.0, 0.0), (20.0, 0.0), (20.0, 20.0), (0.0, 20.0), (0.0, 0.0)]
        mask = clc.rasterize([[[ring]]][0], 0.0, 0.0, 10.0, 4, 4)
        self.assertEqual(list(mask), [
            1, 1, 0, 0,
            1, 1, 0, 0,
            0, 0, 0, 0,
            0, 0, 0, 0,
        ])

    def test_uncovered_regions_reports_gaps_and_share(self):
        land = bytearray([1] * 16)
        provinces = bytearray([1] * 16)
        provinces[0] = 0
        provinces[5] = 0
        land_area, uncovered_area, share, regions = clc.uncovered_regions(
            land, provinces, 0.0, 0.0, 100.0, 4, 4)
        self.assertEqual(land_area, 160000.0)
        self.assertEqual(uncovered_area, 20000.0)
        self.assertEqual(share, 0.125)
        self.assertEqual(regions, [
            (10000.0, 50.0, 50.0),
            (10000.0, 150.0, 150.0),
        ])

    def test_uncovered_regions_ignores_small_gaps_and_zero_land(self):
        land = bytearray([1] * 16)
        provinces = bytearray([1] * 16)
        provinces[3] = 0
        land_area, uncovered_area, share, regions = clc.uncovered_regions(
            land, provinces, 0.0, 0.0, 10.0, 4, 4)
        self.assertEqual(land_area, 1600.0)
        self.assertEqual(uncovered_area, 100.0)
        self.assertEqual(share, 0.0625)
        self.assertEqual(regions, [])
        empty = bytearray(4)
        self.assertEqual(
            clc.uncovered_regions(empty, bytearray(4), 0.0, 0.0, 10.0, 2, 2),
            (0.0, 0.0, 0.0, []))

    def test_selftest_prints_ok_and_returns_zero(self):
        output = io.StringIO()
        with contextlib.redirect_stdout(output):
            code = clc.selftest()
        self.assertEqual(code, 0)
        self.assertEqual(output.getvalue().strip(),
                         "selftest ok: square 400 km with 100 km hole -> uncovered 10,000 km2 "
                         "(6.25%), hole 10,000 km2 at 200, 200")

    def test_constants(self):
        self.assertEqual(clc.R_KM, 6371.0088)
        self.assertEqual(clc.CELL_KM, 15.0)
        self.assertEqual(clc.GAP_KM2, 5000.0)
        self.assertEqual((clc.LAT_MIN, clc.LAT_MAX), (-60.0, 80.0))


if __name__ == "__main__":
    unittest.main()
