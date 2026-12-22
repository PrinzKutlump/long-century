#!/usr/bin/env python3
"""B576: unit tests for tools/check_century.py."""
import contextlib
import importlib.util
import io
import json
import os
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location(
    "check_century", os.path.join(HERE, "check_century.py"))
clc = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(clc)


class CheckCenturyTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        (self.root / "state_hash.txt").write_text("hash-a\n", encoding="utf-8")
        (self.root / "state_core_hash.txt").write_text("hash-core\n", encoding="utf-8")
        self.log = self.root / "bench.log"
        file_patch = mock.patch.object(
            clc, "__file__", str(self.root / "check_century.py"))
        argv_patch = mock.patch.object(
            sys, "argv", ["check_century.py", str(self.log)])
        file_patch.start()
        argv_patch.start()
        self.addCleanup(file_patch.stop)
        self.addCleanup(argv_patch.stop)

    def record(self, **overrides):
        record = {
            "year": 1936,
            "msPerMonth": 120,
            "saveBytes": 500000,
            "stateHash": "hash-a",
            "stateCoreHash": "hash-core",
        }
        record.update(overrides)
        return record

    def write_log(self, *lines):
        text = []
        for line in lines:
            text.append(line if isinstance(line, str) else json.dumps(line))
        self.log.write_text("\n".join(text), encoding="utf-8")

    def run_main(self, *lines):
        self.write_log(*lines)
        output = io.StringIO()
        with contextlib.redirect_stdout(output):
            clc.main()
        return output.getvalue()

    def fail_message(self, *lines):
        self.write_log(*lines)
        with self.assertRaises(SystemExit) as caught:
            clc.main()
        return caught.exception.code

    def test_main_prints_summary_for_latest_year_record(self):
        older = self.record(year=1935, stateHash="old-hash")
        non_year = {"note": "not a year record"}
        latest = self.record(msPerMonth=130.0, saveBytes=1_000_000, stateHash="hash-a",
                             stateCoreHash="hash-core")
        output = self.run_main("plain log line", older, non_year, latest)
        self.assertEqual(
            output,
            "1936: 130.0 ms/month, 1000000 bytes, stateHash hash-a, "
            "stateCoreHash hash-core\n")

    def test_main_requires_latest_year_record_to_be_1936(self):
        self.assertEqual(
            self.fail_message("plain line"),
            "FAIL century run did not reach 1936")
        self.assertEqual(
            self.fail_message(self.record(year=1936), self.record(year=1937)),
            "FAIL century run did not reach 1936")
        self.assertEqual(
            self.fail_message(self.record(year=1935)),
            "FAIL century run did not reach 1936")

    def test_main_rejects_bad_metrics(self):
        cases = [
            ("msPerMonth", 131, 130),
            ("msPerMonth", 0, 130),
            ("msPerMonth", -1, 130),
            ("msPerMonth", "130", 130),
            ("msPerMonth", True, 130),
            ("msPerMonth", None, 130),
            ("msPerMonth", float("inf"), 130),
            ("msPerMonth", float("nan"), 130),
            ("saveBytes", 1_000_001, 1_000_000),
            ("saveBytes", 0, 1_000_000),
            ("saveBytes", False, 1_000_000),
            ("saveBytes", float("inf"), 1_000_000),
        ]
        for metric, value, limit in cases:
            with self.subTest(metric=metric, value=value):
                record = self.record(**{metric: value})
                self.assertEqual(
                    self.fail_message(record),
                    f"FAIL 1936 {metric}: {value!r}, limit {limit}")
        record = self.record()
        del record["saveBytes"]
        self.assertEqual(
            self.fail_message(record),
            "FAIL 1936 saveBytes: None, limit 1000000")

    def test_main_accepts_metric_boundaries_and_float_values(self):
        output = self.run_main(self.record(msPerMonth=130, saveBytes=1))
        self.assertIn("130 ms/month, 1 bytes", output)
        output = self.run_main(self.record(msPerMonth=0.5, saveBytes=1.5))
        self.assertIn("0.5 ms/month, 1.5 bytes", output)

    def test_main_rejects_wrong_hashes(self):
        self.assertEqual(
            self.fail_message(self.record(stateHash="wrong")),
            "FAIL 1936 stateHash: 'wrong', expected hash-a")
        self.assertEqual(
            self.fail_message(self.record(stateCoreHash="wrong-core")),
            "FAIL 1936 stateCoreHash: 'wrong-core', expected hash-core")
        self.assertEqual(
            self.fail_message(self.record(stateHash=None)),
            "FAIL 1936 stateHash: None, expected hash-a")

    def test_main_strips_pin_file_whitespace(self):
        (self.root / "state_hash.txt").write_text("  hash-a \n\n", encoding="utf-8")
        output = self.run_main(self.record())
        self.assertEqual(
            output,
            "1936: 120 ms/month, 500000 bytes, stateHash hash-a, "
            "stateCoreHash hash-core\n")


if __name__ == "__main__":
    unittest.main()
