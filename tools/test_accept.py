#!/usr/bin/env python3
"""Unit tests for tools/accept.py helpers (standard library only)."""

import contextlib
import io
import json
import subprocess
import tempfile
import unittest
from pathlib import Path
from types import SimpleNamespace
from unittest import mock

import accept


class AcceptToolTests(unittest.TestCase):
    def setUp(self):
        self._saved = accept.ROOT

    def tearDown(self):
        accept.ROOT = self._saved

    def with_root(self, tmp, checks=None, raw=None, name="T1"):
        accept.ROOT = tmp
        folder = Path(tmp) / "docs" / "accept"
        folder.mkdir(parents=True, exist_ok=True)
        path = folder / f"{name}.json"
        if raw is not None:
            path.write_text(raw, encoding="utf-8")
        if checks is not None:
            path.write_text(json.dumps({"checks": checks}), encoding="utf-8")
        return path

    def test_load_reads_checks_and_keeps_name_and_cmd(self):
        with tempfile.TemporaryDirectory() as tmp:
            self.with_root(tmp, checks=[
                {"name": "first", "cmd": "echo one", "exit": 0, "contains": ["one"]},
                {"name": "second", "cmd": "echo two", "timeout": 7},
            ])
            checks, err = accept.load("T1")
            self.assertIsNone(err)
            self.assertEqual(2, len(checks))
            self.assertEqual("first", checks[0]["name"])
            self.assertEqual("echo one", checks[0]["cmd"])
            self.assertEqual("second", checks[1]["name"])
            self.assertEqual(["one"], checks[0]["contains"])

    def test_load_reports_missing_and_invalid_files(self):
        with tempfile.TemporaryDirectory() as tmp:
            accept.ROOT = tmp
            self.assertEqual(
                (None, "no check file docs/accept/T9.json"),
                accept.load("T9"),
            )
            self.with_root(tmp, raw="{bad json", name="bad")
            checks, err = accept.load("bad")
            self.assertIsNone(checks)
            self.assertTrue(err.startswith("invalid check file ("), err)
            self.with_root(tmp, raw=json.dumps({"checks": [{"name": "x"}]}), name="nocmd")
            checks, err = accept.load("nocmd")
            self.assertIsNone(checks)
            self.assertTrue(err.startswith("invalid check file ("), err)
            self.with_root(tmp, raw=json.dumps({"other": []}), name="nochecks")
            checks, err = accept.load("nochecks")
            self.assertIsNone(checks)
            self.assertTrue(err.startswith("invalid check file ("), err)

    def test_run_check_passes_exit_and_contains_filters(self):
        completed = SimpleNamespace(returncode=0, stdout="hello\nworld\n", stderr="bye\n")
        check = {
            "name": "c", "cmd": "run-me", "contains": ["hello", "bye"],
            "not_contains": ["missing"], "timeout": 9,
        }
        with mock.patch.object(accept.subprocess, "run", return_value=completed) as run:
            self.assertIsNone(accept.run_check(check))
            run.assert_called_once_with(
                "run-me", shell=True, cwd=accept.ROOT, capture_output=True, text=True, timeout=9,
            )

    def test_run_check_reports_timeout_exit_and_output_failures(self):
        def boom(*args, **kwargs):
            raise subprocess.TimeoutExpired(args[0], kwargs.get("timeout", 1))

        with mock.patch.object(accept.subprocess, "run", side_effect=boom):
            self.assertEqual("timeout", accept.run_check({"name": "c", "cmd": "slow"}))

        failed = SimpleNamespace(returncode=3, stdout="", stderr="first\nlast line here\n")
        with mock.patch.object(accept.subprocess, "run", return_value=failed):
            self.assertEqual(
                "exit 3, wanted 0: last line here",
                accept.run_check({"name": "c", "cmd": "run-me"}),
            )
            self.assertIsNone(accept.run_check({"name": "c", "cmd": "run-me", "exit": 3}))

        quiet = SimpleNamespace(returncode=1, stdout="", stderr="")
        with mock.patch.object(accept.subprocess, "run", return_value=quiet):
            self.assertEqual("exit 1, wanted 0: ", accept.run_check({"name": "c", "cmd": "run-me"}))

        ok = SimpleNamespace(returncode=0, stdout="alpha\n", stderr="")
        with mock.patch.object(accept.subprocess, "run", return_value=ok):
            self.assertEqual(
                "output lacks 'beta'",
                accept.run_check({"name": "c", "cmd": "run-me", "contains": ["beta"]}),
            )
            self.assertEqual(
                "output has 'alpha'",
                accept.run_check({"name": "c", "cmd": "run-me", "not_contains": ["alpha"]}),
            )

    def test_main_usage_missing_pass_fail_and_verbose_output(self):
        def call(args):
            out = io.StringIO()
            with contextlib.redirect_stdout(out):
                code = accept.main(args)
            return code, out.getvalue()

        self.assertEqual((2, "usage: python3 tools/accept.py <ticket-id> [-v]\n"), call([]))
        self.assertEqual((2, "usage: python3 tools/accept.py <ticket-id> [-v]\n"), call(["a", "b"]))
        with tempfile.TemporaryDirectory() as tmp:
            self.with_root(tmp, checks=[{"name": "ok", "cmd": "pass"}])
            self.assertEqual((2, "FAIL T9: no check file docs/accept/T9.json\n"), call(["T9"]))
            with mock.patch.object(accept.subprocess, "run") as run:
                run.return_value = SimpleNamespace(returncode=0, stdout="", stderr="")
                self.assertEqual((0, "PASS T1 (1 checks)\n"), call(["T1"]))
                self.assertEqual((0, "  ok   ok\nPASS T1 (1 checks)\n"), call(["T1", "-v"]))

            self.with_root(tmp, checks=[
                {"name": "good", "cmd": "one"},
                {"name": "bad", "cmd": "two", "contains": ["need"]},
            ])
            with mock.patch.object(accept.subprocess, "run") as run:
                run.return_value = SimpleNamespace(returncode=0, stdout="", stderr="")
                self.assertEqual((1, "FAIL T1: bad (output lacks 'need')\n"), call(["T1"]))
                self.assertEqual(
                    (1, "  ok   good\n  FAIL bad\nFAIL T1: bad (output lacks 'need')\n"),
                    call(["T1", "-v"]),
                )


if __name__ == "__main__":
    unittest.main()
