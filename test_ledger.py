#!/usr/bin/env python3
"""Focused tests for tools/ledger.py Totals handling (B304, #1405)."""
import importlib.util
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parent
spec = importlib.util.spec_from_file_location("ledger", ROOT / "tools" / "ledger.py")
ledger = importlib.util.module_from_spec(spec)
spec.loader.exec_module(ledger)

DATA = {
    "audited": "2026-12-14",
    "groups": [{"id": "B", "title": "Test"}],
    "items": [
        {"id": "B1", "ask": "a", "status": "done", "note": "", "done": "2026-12-14", "probe": "x::y"},
        {"id": "B2", "ask": "b", "status": "missing", "note": "ticket #1"},
        {"id": "B3", "ask": "c", "status": "unverified", "note": "from x"},
    ],
}


class TotalsTest(unittest.TestCase):
    def test_render_has_no_totals_line(self):
        self.assertNotIn("Totals:", ledger.render(DATA))

    def test_totals_counts_each_status(self):
        self.assertEqual(
            ledger.totals(DATA),
            "Totals: done 1, partial 0, missing 1, unverified 1, closed 0  (audited 2026-12-14)",
        )

    def test_strip_totals_drops_old_and_duplicate_lines(self):
        text = "# Feature ledger\nTotals: done 1  (audited x)\nbody\nTotals: done 2  (audited y)\n"
        self.assertEqual(ledger.strip_totals(text), "# Feature ledger\nbody\n")

    def test_strip_totals_keeps_render_equal(self):
        rendered = ledger.render(DATA)
        with_old = rendered.replace("## B.", "Totals: done 9  (audited old)\n## B.", 1)
        self.assertEqual(ledger.strip_totals(with_old), ledger.strip_totals(rendered))


if __name__ == "__main__":
    unittest.main()
