#!/usr/bin/env python3
"""Tests for tools/night_report.py (B513). Run: python3 tools/test_night_report.py"""
import contextlib
import io
import json
import os
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import night_report  # noqa: E402


class NightReportTest(unittest.TestCase):
    def test_gh_passes_all_arguments_and_returns_stdout(self):
        with mock.patch.object(night_report.subprocess, "check_output", return_value="output\n") as run:
            self.assertEqual(night_report.gh("api", "repos/x/issues/1"), "output\n")
        run.assert_called_once_with(["gh", "api", "repos/x/issues/1"], text=True)

    def test_report_prints_table_metrics_and_calibration_from_measurements(self):
        jobs = {
            "build": {"result": "success"},
            "publish": {"result": "success"},
            "pages": {"result": "success"},
        }
        env = {
            "JOB_RESULTS": json.dumps(jobs),
            "GITHUB_REPOSITORY": "OWN/repo",
            "GITHUB_RUN_ID": "456",
            "GITHUB_SHA": "abcdef1234567890",
        }
        with tempfile.TemporaryDirectory() as tmp, mock.patch.dict(os.environ, env, clear=False):
            root = Path(tmp)
            (root / "measurements" / "seed-a").mkdir(parents=True)
            (root / "measurements" / "seed-b").mkdir(parents=True)
            (root / "measurements" / "seed-a" / "stress.json").write_text(
                json.dumps({"resume": [{"ok": True}, {"ok": False}]}), encoding="utf-8")
            (root / "measurements" / "seed-b" / "stress.json").write_text(
                json.dumps({"resume": [{"ok": True}]}), encoding="utf-8")
            bench = root / "measurements" / "measurements-bench" / "bench.json"
            bench.parent.mkdir(parents=True)
            bench.write_text(json.dumps({"monthMs": 123.45, "saveBytes": 1234567}), encoding="utf-8")
            cal = root / "measurements" / "cal-7" / "calibration.json"
            cal.parent.mkdir(parents=True)
            cal.write_text(json.dumps({"seed": 7, "wars": [1, 2], "destroyed": [1], "formed": []}), encoding="utf-8")
            out = io.StringIO()
            old = os.getcwd()
            os.chdir(tmp)
            try:
                with contextlib.redirect_stdout(out):
                    night_report.report()
            finally:
                os.chdir(old)
        expected = (
            "<!-- night-run:456 -->\n## Night report\n\n"
            "[Run and artifacts](https://github.com/OWN/repo/actions/runs/456) · commit `abcdef1`\n\n"
            "| Job | Result |\n| --- | --- |\n"
            "| build | success |\n| publish | success |\n| pages | success |\n\n"
            "[Download APK](https://github.com/OWN/repo/releases/download/nightly/long-century-nightly-debug.apk)\n"
            " · [Play web build](https://own.github.io/repo/nightly/)\n\n"
            "Save/resume: 1 divergences across 3 of 24 expected checkpoints.\n\n"
            "4× CPU throttle, 1926–1936: 123.5 ms/month; packed save 1,234,567 B (budget 1,000,000 B).\n"
            "The 130 ms/month budget uses Node. Daily timings will be available once the daily clock lands.\n\n"
            "| Calibration seed | Wars | States ended | States formed |\n| --- | ---: | ---: | ---: |\n"
            "| 7 | 2 | 1 | 0 |\n"
        )
        self.assertEqual(out.getvalue(), expected)

    def test_report_omits_optional_links_and_bench_without_files(self):
        jobs = {"build": {"result": "failure"}, "publish": {"result": "failure"}, "pages": {"result": "failure"}}
        env = {"JOB_RESULTS": json.dumps(jobs), "GITHUB_REPOSITORY": "OWN/repo",
               "GITHUB_RUN_ID": "9", "GITHUB_SHA": "0123456789"}
        with tempfile.TemporaryDirectory() as tmp, mock.patch.dict(os.environ, env, clear=False):
            out = io.StringIO()
            old = os.getcwd()
            os.chdir(tmp)
            try:
                with contextlib.redirect_stdout(out):
                    night_report.report()
            finally:
                os.chdir(old)
        text = out.getvalue()
        self.assertNotIn("Download APK", text)
        self.assertNotIn("Play web build", text)
        self.assertNotIn("4× CPU throttle", text)
        self.assertIn("Save/resume: 0 divergences across 0 of 24 expected checkpoints.\n\n", text)
        self.assertTrue(text.endswith("| --- | ---: | ---: | ---: |\n"))

    def test_post_updates_existing_comment_and_stops_when_jobs_pass(self):
        env = {"GITHUB_REPOSITORY": "OWN/repo", "GITHUB_RUN_ID": "77",
               "JOB_RESULTS": json.dumps({"build": {"result": "success"}})}
        with mock.patch.dict(os.environ, env, clear=False), \
                mock.patch.object(night_report, "gh", return_value="123\n456\n") as gh:
            night_report.post()
        self.assertEqual(gh.call_args_list, [
            mock.call("api", "--paginate", "repos/OWN/repo/issues/167/comments", "--jq",
                      '.[] | select(.body | startswith("<!-- night-run:77 -->")) | .id'),
            mock.call("api", "--method", "PATCH", "repos/OWN/repo/issues/comments/123",
                      "-F", "body=@report.md"),
        ])

    def test_post_creates_comment_and_comments_on_existing_failure_issue(self):
        jobs = {"build": {"result": "success"}, "test": {"result": "failure"}}
        env = {"GITHUB_REPOSITORY": "OWN/repo", "GITHUB_RUN_ID": "77", "JOB_RESULTS": json.dumps(jobs)}
        issues = json.dumps([{"number": 42, "title": "Night shift failures"}])
        with mock.patch.dict(os.environ, env, clear=False), \
                mock.patch.object(night_report, "gh", side_effect=["", "sent", issues, "done"]) as gh:
            night_report.post()
        body = "Jobs requiring attention: test. See the [night run](https://github.com/OWN/repo/actions/runs/77)."
        self.assertEqual(gh.call_args_list, [
            mock.call("api", "--paginate", "repos/OWN/repo/issues/167/comments", "--jq",
                      '.[] | select(.body | startswith("<!-- night-run:77 -->")) | .id'),
            mock.call("issue", "comment", "167", "--repo", "OWN/repo", "--body-file", "report.md"),
            mock.call("issue", "list", "--repo", "OWN/repo", "--label", "bug", "--search",
                      '"Night shift failures" in:title', "--json", "number,title"),
            mock.call("issue", "comment", "42", "--repo", "OWN/repo", "--body", body),
        ])

    def test_post_creates_new_failure_issue_when_none_matches(self):
        jobs = {"lint": {"result": "cancelled"}}
        env = {"GITHUB_REPOSITORY": "OWN/repo", "GITHUB_RUN_ID": "88", "JOB_RESULTS": json.dumps(jobs)}
        issues = json.dumps([{"number": 1, "title": "Other bug"}])
        with mock.patch.dict(os.environ, env, clear=False), \
                mock.patch.object(night_report, "gh", side_effect=["99\n", "sent", issues, "created"]) as gh:
            night_report.post()
        body = "Jobs requiring attention: lint. See the [night run](https://github.com/OWN/repo/actions/runs/88)."
        self.assertEqual(gh.call_args_list[-1], mock.call(
            "issue", "create", "--repo", "OWN/repo", "--title", "Night shift failures",
            "--label", "bug", "--body", body))


if __name__ == "__main__":
    unittest.main()
