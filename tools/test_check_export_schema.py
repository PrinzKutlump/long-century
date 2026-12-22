#!/usr/bin/env python3
"""Unit tests for the pure helpers of tools/check_export_schema.py."""

import contextlib
import io
import tempfile
import unittest
from pathlib import Path

import check_export_schema as ces


class CheckExportSchemaTests(unittest.TestCase):
    def test_check_dir_prints_sorted_counts_for_objects_and_arrays(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / "b.json").write_text('[1, 2, 3]', encoding="utf-8")
            (root / "a.json").write_text('{"x": 1, "y": 2}', encoding="utf-8-sig")
            (root / "ignore.txt").write_text("not json", encoding="utf-8")
            out, err = io.StringIO(), io.StringIO()
            with contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
                code = ces.check_dir(root)
            self.assertEqual(0, code)
            self.assertEqual("a.json 2\nb.json 3\n", out.getvalue())
            self.assertEqual("", err.getvalue())

    def test_check_dir_returns_zero_and_prints_nothing_for_empty_directory(self):
        with tempfile.TemporaryDirectory() as tmp:
            out, err = io.StringIO(), io.StringIO()
            with contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
                code = ces.check_dir(Path(tmp))
            self.assertEqual(0, code)
            self.assertEqual("", out.getvalue())
            self.assertEqual("", err.getvalue())

    def test_check_dir_rejects_bad_json_and_non_object_roots(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            bad = root / "bad.json"
            bad.write_text("{bad", encoding="utf-8")
            out, err = io.StringIO(), io.StringIO()
            with contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
                code = ces.check_dir(root)
            self.assertEqual(1, code)
            self.assertEqual("", out.getvalue())
            self.assertTrue(err.getvalue().startswith(f"{bad}: line 1: "), err.getvalue())
            bad.unlink()

            scalar = root / "scalar.json"
            scalar.write_text("42", encoding="utf-8")
            out, err = io.StringIO(), io.StringIO()
            with contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
                code = ces.check_dir(root)
            self.assertEqual(1, code)
            self.assertEqual("", out.getvalue())
            self.assertEqual(
                f"{scalar}: line 1: top-level JSON must be an object or array, got int\n",
                err.getvalue(),
            )

            (root / "1.json").write_text('{"ok": true}', encoding="utf-8")
            (root / "2.json").write_text('"text"', encoding="utf-8")
            out, err = io.StringIO(), io.StringIO()
            with contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
                code = ces.check_dir(root)
            self.assertEqual(1, code)
            self.assertEqual("1.json 1\n", out.getvalue())
            self.assertIn("top-level JSON must be an object or array, got str", err.getvalue())

    def test_main_checks_directory_and_reports_missing_directory(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / "x.json").write_text("{}", encoding="utf-8")
            out, err = io.StringIO(), io.StringIO()
            with contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
                code = ces.main(["--dir", str(root)])
            self.assertEqual(0, code)
            self.assertEqual("x.json 0\n", out.getvalue())
            self.assertEqual("", err.getvalue())

            missing = root / "missing"
            out, err = io.StringIO(), io.StringIO()
            with contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
                code = ces.main(["--dir", str(missing)])
            self.assertEqual(1, code)
            self.assertEqual("", out.getvalue())
            self.assertEqual(f"{missing}: not a directory\n", err.getvalue())


if __name__ == "__main__":
    unittest.main()
