#!/usr/bin/env python3
"""Tests for tools/sim_size_report.py (OC-T13, B479). Standard library only."""
import tempfile
import unittest
from pathlib import Path

import sim_size_report


class SimSizeReportTests(unittest.TestCase):
    def test_rows_mark_large_files_and_skip_build_dirs(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            sim = root / "sim"
            (sim / "nested").mkdir(parents=True)
            (sim / "obj").mkdir()
            (sim / "bin").mkdir()
            (sim / "Big.cs").write_text("x\n" * 601, encoding="utf-8")
            (sim / "nested" / "Small.cs").write_text("x = 1;\n", encoding="utf-8")
            (sim / "obj" / "Ignored.cs").write_text("x\n" * 700, encoding="utf-8")
            (sim / "bin" / "Ignored.cs").write_text("x\n" * 700, encoding="utf-8")
            out = root / "report.md"

            self.assertEqual(0, sim_size_report.main(["--sim-dir", str(sim), "--out", str(out)]))
            text = out.read_text(encoding="utf-8")
            self.assertIn("| File | Lines | Over 600 |", text)
            self.assertIn("| sim/Big.cs | 601 | yes |", text)
            self.assertIn("| sim/nested/Small.cs | 1 | no |", text)
            self.assertNotIn("Ignored.cs", text)
            self.assertLess(text.index("sim/Big.cs"), text.index("sim/nested/Small.cs"))

            first = out.read_bytes()
            self.assertEqual(0, sim_size_report.main(["--sim-dir", str(sim), "--out", str(out)]))
            self.assertEqual(first, out.read_bytes())


if __name__ == "__main__":
    unittest.main()
