#!/usr/bin/env python3
"""Unit tests for the pure helpers of tools/ledger.py (standard library only)."""

import json
import os
import tempfile
import unittest

import ledger


class LedgerPureHelpersTests(unittest.TestCase):
    def test_sort_key_orders_prefix_number_and_suffix(self):
        rows = ["B10", "B2", "A1", "B2b", "B02", "weird", "B2a"]
        self.assertEqual(
            ["A1", "B2", "B02", "B2a", "B2b", "B10", "weird"],
            sorted(rows, key=ledger._sort_key),
        )
        self.assertEqual(("A", 12, "x"), ledger._sort_key("A12x"))
        self.assertEqual(("x", 0, ""), ledger._sort_key("x"))
        self.assertEqual(("12", 0, ""), ledger._sort_key("12"))

    def test_strip_totals_drops_only_totals_lines(self):
        text = "one\nTotals: done 1\n two\n Totals: kept\nTotals:\nthree\n"
        self.assertEqual("one\n two\n Totals: kept\nTotals:\nthree\n", ledger.strip_totals(text))
        self.assertEqual("", ledger.strip_totals(""))
        self.assertEqual("a\nb", ledger.strip_totals("Totals: x\na\nb"))

    def test_render_builds_exact_markdown_by_group_prefix(self):
        data = {
            "groups": [
                {"id": "A", "title": "Alpha"},
                {"id": "B", "title": "Beta"},
            ],
            "items": [
                {"id": "A2", "ask": "second", "status": "done", "done": "2026-01-02", "note": "PR #1"},
                {"id": "A1", "ask": "first", "status": "missing"},
                {"id": "B1", "ask": "bee", "status": "partial", "note": "ticket #2"},
            ],
        }
        expected = (
            "# Feature ledger\n\n"
            "Generated from docs/ledger/*.json by tools/ledger.py. Do not edit by hand.\n"
            "Rules: docs/DEV_WORKFLOW.md section 'Feature ledger'. Done rows stay forever for later audits.\n\n"
            "\n## A. Alpha\n\n"
            "| ID | Ask | Status | Ticket or evidence | Done on |\n"
            "|---|---|---|---|---|\n"
            "| A2 | second | done | PR #1 | 2026-01-02 |\n"
            "| A1 | first | missing |  |  |\n"
            "\n## B. Beta\n\n"
            "| ID | Ask | Status | Ticket or evidence | Done on |\n"
            "|---|---|---|---|---|\n"
            "| B1 | bee | partial | ticket #2 |  |\n"
        )
        self.assertEqual(expected, ledger.render(data))

    def test_totals_counts_all_statuses_in_fixed_order(self):
        data = {
            "audited": "2026-12-22",
            "items": [
                {"id": "A1", "status": "done"},
                {"id": "A2", "status": "done"},
                {"id": "A3", "status": "partial"},
                {"id": "A4", "status": "missing"},
                {"id": "A5", "status": "unverified"},
                {"id": "A6", "status": "closed"},
            ],
        }
        self.assertEqual(
            "Totals: done 2, partial 1, missing 1, unverified 1, closed 1  (audited 2026-12-22)",
            ledger.totals(data),
        )
        empty = {"audited": "today", "items": []}
        self.assertEqual(
            "Totals: done 0, partial 0, missing 0, unverified 0, closed 0  (audited today)",
            ledger.totals(empty),
        )


class LedgerFileHelpersTests(unittest.TestCase):
    def setUp(self):
        self._saved = (ledger.ROOT, ledger.DIR, ledger.META, ledger.JS, ledger.MD)

    def tearDown(self):
        ledger.ROOT, ledger.DIR, ledger.META, ledger.JS, ledger.MD = self._saved

    def test_load_reads_per_row_files_and_sorts_meta_item_ids(self):
        with tempfile.TemporaryDirectory() as tmp:
            ledger.DIR = tmp
            ledger.META = os.path.join(tmp, "_meta.json")
            led = os.path.join(tmp, "LEDGER.json")
            ledger.JS = led
            with open(ledger.META, "w", encoding="utf-8") as f:
                json.dump({"audited": "2026-12-22", "groups": [{"id": "B", "title": "Beta"}]}, f)
            rows = [
                {"id": "B10", "ask": "ten", "status": "missing"},
                {"id": "B2", "ask": "two", "status": "done"},
                {"id": "A1", "ask": "one", "status": "closed"},
            ]
            for row in rows:
                with open(os.path.join(tmp, row["id"] + ".json"), "w", encoding="utf-8") as f:
                    json.dump(row, f)
            data = ledger.load()
            self.assertEqual("2026-12-22", data["audited"])
            self.assertEqual([{"id": "B", "title": "Beta"}], data["groups"])
            self.assertEqual(["A1", "B2", "B10"], [r["id"] for r in data["items"]])
            self.assertEqual("two", data["items"][1]["ask"])

            with open(led, "w", encoding="utf-8") as f:
                json.dump({"audited": "old", "items": [{"id": "Z9", "status": "done"}]}, f)
            os.remove(ledger.META)
            self.assertEqual("Z9", ledger.load(led)["items"][0]["id"])

    def test_save_row_writes_indented_utf8_json_in_temp_dir(self):
        with tempfile.TemporaryDirectory() as tmp:
            ledger.DIR = os.path.join(tmp, "rows")
            row = {"id": "B99", "ask": "café", "status": "unverified"}
            ledger.save_row(row)
            path = os.path.join(ledger.DIR, "B99.json")
            with open(path, encoding="utf-8") as f:
                text = f.read()
            self.assertEqual(json.dumps(row, indent=1, ensure_ascii=False) + "\n", text)
            self.assertIn("café", text)

    def test_src_text_reads_js_and_ts_by_relative_and_base_name(self):
        with tempfile.TemporaryDirectory() as tmp:
            ledger.ROOT = tmp
            os.makedirs(os.path.join(tmp, "src", "sub"))
            with open(os.path.join(tmp, "src", "a.js"), "w", encoding="utf-8") as f:
                f.write("var a = 1;")
            with open(os.path.join(tmp, "src", "sub", "b.ts"), "w", encoding="utf-8") as f:
                f.write("const b = 2;")
            with open(os.path.join(tmp, "src", "sub", "skip.txt"), "w", encoding="utf-8") as f:
                f.write("ignored")
            texts = ledger.src_text()
            self.assertEqual("var a = 1;", texts["a.js"])
            self.assertEqual("const b = 2;", texts[os.path.join("sub", "b.ts")])
            self.assertEqual("const b = 2;", texts["b.ts"])
            self.assertNotIn("skip.txt", texts)
            self.assertEqual(3, len(texts))


if __name__ == "__main__":
    unittest.main()
