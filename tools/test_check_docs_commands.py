#!/usr/bin/env python3
"""Unit tests for tools/check_docs_commands.py."""

import contextlib
import io
import os
import tempfile
import unittest
from unittest import mock

import check_docs_commands as cdc


class CheckDocsCommandsTests(unittest.TestCase):
    def make_docs(self, root, quickstart, ops):
        docs = os.path.join(root, "docs")
        os.makedirs(docs, exist_ok=True)
        for name, text in zip(cdc.DOCS, (quickstart, ops)):
            with open(os.path.join(root, name), "w", encoding="utf-8") as f:
                f.write(text)

    def test_scan_returns_empty_when_no_tokens_are_present(self):
        with tempfile.TemporaryDirectory() as tmp:
            self.make_docs(tmp, "Use dotnet test.\n", "No old commands here.\n")
            with mock.patch.object(cdc, "ROOT", tmp):
                self.assertEqual([], cdc.scan())

    def test_scan_reports_each_token_line_in_document_order(self):
        with tempfile.TemporaryDirectory() as tmp:
            self.make_docs(
                tmp,
                "ok\nrun_tests.js now\nnpm run build\n",
                "npm test\nalso run_tests.js\n",
            )
            with mock.patch.object(cdc, "ROOT", tmp):
                self.assertEqual(
                    [
                        "docs/AGENT_QUICKSTART.md:2",
                        "docs/AGENT_QUICKSTART.md:3",
                        "docs/AGENT_OPS.md:1",
                        "docs/AGENT_OPS.md:2",
                    ],
                    cdc.scan(),
                )

    def test_scan_skips_only_lines_starting_with_history(self):
        with tempfile.TemporaryDirectory() as tmp:
            self.make_docs(
                tmp,
                "HISTORY npm test\n   HISTORY run_tests.js\n",
                "HISTORY npm run\nhistory npm run\nx HISTORY npm test\n",
            )
            with mock.patch.object(cdc, "ROOT", tmp):
                self.assertEqual(
                    ["docs/AGENT_OPS.md:2", "docs/AGENT_OPS.md:3"],
                    cdc.scan(),
                )

    def test_scan_uses_custom_docs_tuple(self):
        with tempfile.TemporaryDirectory() as tmp:
            os.makedirs(os.path.join(tmp, "docs"))
            with open(os.path.join(tmp, "docs", "OTHER.md"), "w", encoding="utf-8") as f:
                f.write("npm run check\n")
            with mock.patch.object(cdc, "ROOT", tmp), mock.patch.object(cdc, "DOCS", ("docs/OTHER.md",)):
                self.assertEqual(["docs/OTHER.md:1"], cdc.scan())

    def test_main_prints_hits_and_returns_one(self):
        with tempfile.TemporaryDirectory() as tmp:
            self.make_docs(tmp, "safe\nnpm test\n", "npm run x\n")
            out, err = io.StringIO(), io.StringIO()
            with mock.patch.object(cdc, "ROOT", tmp), contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
                code = cdc.main()
            self.assertEqual(1, code)
            self.assertEqual("docs/AGENT_QUICKSTART.md:2\ndocs/AGENT_OPS.md:1\n", out.getvalue())
            self.assertEqual("", err.getvalue())

    def test_main_prints_nothing_and_returns_zero_when_clean(self):
        with tempfile.TemporaryDirectory() as tmp:
            self.make_docs(tmp, "safe\n", "HISTORY npm test\n")
            out, err = io.StringIO(), io.StringIO()
            with mock.patch.object(cdc, "ROOT", tmp), contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
                code = cdc.main()
            self.assertEqual(0, code)
            self.assertEqual("", out.getvalue())
            self.assertEqual("", err.getvalue())


if __name__ == "__main__":
    unittest.main()
