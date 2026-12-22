#!/usr/bin/env python3
"""Unit tests for tools/generate_hpd_data.py using a temporary repository root."""

import contextlib
import io
import tempfile
import unittest
from pathlib import Path
from unittest import mock

import generate_hpd_data as mod


class GenerateHpdDataTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.plan = self.root / "data" / "provinces" / "plan.csv"

    def write_plan(self, text):
        self.plan.parent.mkdir(parents=True, exist_ok=True)
        self.plan.write_text(text, encoding="utf-8")

    def patched_file(self):
        return mock.patch.object(mod, "__file__", str(self.root / "tools" / "generate_hpd_data.py"))

    def test_get_base_provinces_reads_plan_rows_under_repo_root(self):
        self.write_plan(
            "id,name,owner_1836,population_1836\n"
            "P1,Alpha,Owner,100\n"
            "P2,Beta,Owner,200\n"
        )
        with self.patched_file():
            rows = mod.get_base_provinces()
        self.assertEqual(
            [
                {"id": "P1", "name": "Alpha", "owner_1836": "Owner", "population_1836": "100"},
                {"id": "P2", "name": "Beta", "owner_1836": "Owner", "population_1836": "200"},
            ],
            rows,
        )

    def test_get_base_provinces_handles_quotes_unicode_and_header_only(self):
        self.write_plan(
            "id,name,note\n"
            "P1,\"Nombre, Ñandú\",\"first line\nsecond line\"\n"
            "P2,Plain,simple\n"
        )
        with self.patched_file():
            rows = mod.get_base_provinces()
        self.assertEqual(
            [
                {"id": "P1", "name": "Nombre, Ñandú", "note": "first line\nsecond line"},
                {"id": "P2", "name": "Plain", "note": "simple"},
            ],
            rows,
        )
        self.write_plan("id,name,note\n")
        with self.patched_file():
            self.assertEqual([], mod.get_base_provinces())

    def test_main_prints_loaded_row_count_and_returns_none(self):
        self.write_plan("id,name\nP1,Alpha\nP2,Beta\nP3,Gamma\n")
        out = io.StringIO()
        with self.patched_file(), contextlib.redirect_stdout(out):
            result = mod.main()
        self.assertIsNone(result)
        self.assertEqual("Base provinces loaded: 3\n", out.getvalue())
        self.write_plan("id,name\n")
        out = io.StringIO()
        with self.patched_file(), contextlib.redirect_stdout(out):
            mod.main()
        self.assertEqual("Base provinces loaded: 0\n", out.getvalue())


if __name__ == "__main__":
    unittest.main()
