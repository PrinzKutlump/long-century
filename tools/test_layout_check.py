#!/usr/bin/env python3
"""Unit tests for the pure helpers of tools/layout_check.py (standard library only)."""

import pathlib
import sys
import types
import unittest
from unittest import mock

playwright = types.ModuleType("playwright")
sync_api = types.ModuleType("playwright.sync_api")
sync_api.sync_playwright = lambda: None
playwright.sync_api = sync_api
sys.modules.setdefault("playwright", playwright)
sys.modules.setdefault("playwright.sync_api", sync_api)
preview = types.ModuleType("game_preview")
preview.chrome_path = lambda: ""
preview.game_url = lambda: ""
sys.modules.setdefault("game_preview", preview)

with mock.patch.object(pathlib.Path, "read_text", return_value=" fixture text \n"):
    import layout_check as lc


class FakePage:
    def __init__(self, audit=None, cover=None):
        self.calls = []
        self.audit = audit if audit is not None else {"missing": False, "v": [["audit", "d", "i"]]}
        self.cover = cover if cover is not None else [["cover", "d", "i"]]

    def evaluate(self, script, arg=None):
        self.calls.append((script, arg))
        if script == lc.AUDIT:
            return self.audit
        if script == lc.COVER:
            return self.cover
        return None

    def wait_for_timeout(self, milliseconds):
        self.calls.append(("wait", milliseconds))


class LayoutCheckTests(unittest.TestCase):
    def test_constants_and_fixture_text(self):
        self.assertEqual("fixture text", lc.FIX1866)
        self.assertEqual(
            {"640x360@125": (640, 360, 1.25), "915x412@125": (915, 412, 1.25)},
            lc.SIZES,
        )
        self.assertIn("control under 44 px", lc.AUDIT)
        self.assertIn("covered at the top", lc.COVER)
        self.assertIn("closeModal", lc.RESET)
        self.assertIn("Select all eligible", lc.CHIPS_JS)
        self.assertIn("first province row is covered (basket)", lc.CHIPS_BASKET_JS)

    def test_screens_lists_expected_names_and_arguments(self):
        rows = lc.screens()
        self.assertEqual(18, len(rows))
        names = [row[0] for row in rows]
        self.assertEqual(
            [
                "month_summary", "decision_card", "ask_sheet", "ask_sheet_queue", "build_review",
                "build_review_warn", "build_result", "build_picker", "works_by_building",
                "works_by_province", "works_grid", "works_orders", "works_open",
                "works_by_building_tools", "works_grid_page2", "province_sheet_peek",
                "province_sheet_half", "province_sheet_full",
            ],
            names,
        )
        self.assertTrue(all(len(row) in (3, 4) for row in rows))
        self.assertEqual("bld", rows[8][3])
        self.assertEqual("prov", rows[9][3])
        self.assertEqual("grid", rows[10][3])
        self.assertEqual("ord", rows[11][3])
        self.assertEqual("peek", rows[15][3])
        self.assertEqual("half", rows[16][3])
        self.assertEqual("full", rows[17][3])
        self.assertEqual("#wbboard", rows[8][2])
        self.assertEqual("#sheet", rows[15][2])

    def test_run_screen_drives_page_and_adds_cover_violations(self):
        page = FakePage()
        row = ("works_open", "() => { open(); }", "#wbboard")
        result = lc.run_screen(page, row, True)
        self.assertEqual([["audit", "d", "i"], ["cover", "d", "i"]], result["v"])
        self.assertEqual(lc.RESET, page.calls[0][0])
        self.assertEqual(("() => { open(); }", None), page.calls[1])
        self.assertEqual(("wait", 350), page.calls[2])
        self.assertEqual((lc.AUDIT, "#wbboard"), page.calls[4])
        self.assertEqual((lc.COVER, True), page.calls[5])

        arg_page = FakePage()
        arg_row = ("works_grid", "() => { grid(); }", "#wbboard", "grid")
        lc.run_screen(arg_page, arg_row, False)
        self.assertEqual(("() => { grid(); }", "grid"), arg_page.calls[1])
        self.assertEqual((lc.COVER, False), arg_page.calls[5])

    def test_run_screen_missing_scope_skips_cover_and_non_works_skips_cover(self):
        missing = FakePage(audit={"missing": True, "v": []})
        result = lc.run_screen(missing, ("works_open", "js", "#wbboard"), False)
        self.assertTrue(result["missing"])
        self.assertEqual(5, len(missing.calls))

        plain = FakePage()
        result = lc.run_screen(plain, ("month_summary", "js", "#modal"), False)
        self.assertEqual([["audit", "d", "i"]], result["v"])
        self.assertEqual(5, len(plain.calls))
        self.assertNotIn(lc.COVER, [call[0] for call in plain.calls])


if __name__ == "__main__":
    unittest.main()
