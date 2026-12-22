#!/usr/bin/env python3
"""Tests for tools/agent_stats.py (B513). Run: python3 tools/test_agent_stats.py"""
import contextlib
import io
import json
import os
import sys
import unittest
from datetime import datetime, timezone
from types import SimpleNamespace
from unittest import mock

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import agent_stats  # noqa: E402


def run_result(code=0, stdout="", stderr=""):
    return SimpleNamespace(returncode=code, stdout=stdout, stderr=stderr)


class AgentStatsTest(unittest.TestCase):
    def test_gh_runs_gh_api_and_reports_failure_stderr(self):
        with mock.patch.object(agent_stats.subprocess, "run", return_value=run_result(stdout="ok\n")) as run:
            self.assertEqual(agent_stats.gh("endpoint", "arg"), "ok\n")
        run.assert_called_once_with(["gh", "api", "endpoint", "arg"], capture_output=True, text=True, encoding="utf-8")
        err = "x" * 400
        with mock.patch.object(agent_stats.subprocess, "run", return_value=run_result(1, stderr=err)):
            with self.assertRaises(SystemExit) as caught:
                agent_stats.gh("endpoint")
        self.assertEqual(str(caught.exception), "gh api endpoint failed: " + "x" * 300)

    def test_rows_parses_json_lines_and_skips_blanks(self):
        with mock.patch.object(agent_stats, "gh", return_value='{"a": 1}\n\n{"b": 2}\n') as gh:
            self.assertEqual(agent_stats.rows("repos/x", ".[]"), [{"a": 1}, {"b": 2}])
        gh.assert_called_once_with("repos/x", "--jq", ".[]")

    def test_closed_prs_filters_cutoff_and_pages_until_short_page(self):
        cutoff = "2026-12-01T00:00:00Z"
        page1 = [
            {"number": 1, "closed_at": "2026-12-02T00:00:00Z", "updated_at": "2026-12-02T00:00:00Z"},
            {"number": 2, "closed_at": "2026-11-30T00:00:00Z", "updated_at": "2026-12-01T00:00:00Z"},
        ]
        with mock.patch.object(agent_stats, "rows", side_effect=[page1]) as rows:
            self.assertEqual([p["number"] for p in agent_stats.closed_prs(cutoff)], [1])
        self.assertEqual(rows.call_count, 1)
        self.assertIn("page=1", rows.call_args.args[0])
        full_page = [
            {"number": i, "closed_at": cutoff, "updated_at": "2026-12-05T00:00:00Z"} for i in range(100)
        ]
        page2 = [{"number": 100, "closed_at": cutoff, "updated_at": "2026-11-01T00:00:00Z"}]
        with mock.patch.object(agent_stats, "rows", side_effect=[full_page, page2]) as rows:
            result = agent_stats.closed_prs(cutoff)
        self.assertEqual(len(result), 101)
        self.assertEqual(rows.call_count, 2)
        self.assertIn("page=2", rows.call_args.args[0])

    def test_all_issues_maps_numbers_to_title_and_labels(self):
        out = '{"number": 7, "title": "QUE1 test", "labels": ["model:haiku"]}\n{"number": 8, "title": "Other", "labels": []}\n'
        with mock.patch.object(agent_stats, "gh", return_value=out) as gh:
            issues = agent_stats.all_issues()
        self.assertEqual(issues, {7: ("QUE1 test", ["model:haiku"]), 8: ("Other", [])})
        self.assertIn("--paginate", gh.call_args.args)
        self.assertIn("state=all", gh.call_args.args[0])

    def test_pr_activity_queries_graphql_and_defaults_missing_nodes(self):
        stdout = json.dumps({"data": {"repository": {
            "p1": {"commits": {"totalCount": 2}, "comments": {"totalCount": 0}, "reviews": None},
            "p3": None,
        }}})
        with mock.patch.object(agent_stats, "REPO", "OWN/REPO"), \
                mock.patch.object(agent_stats.subprocess, "run", return_value=run_result(stdout=stdout)) as run:
            out = agent_stats.pr_activity([1, 2, 3])
        self.assertEqual(out, {
            1: {"commits": 2, "comments": 0, "reviews": 0},
            2: {"commits": 0, "comments": 0, "reviews": 0},
            3: {"commits": 0, "comments": 0, "reviews": 0},
        })
        argv = run.call_args.args[0]
        self.assertEqual(argv[:3], ["gh", "api", "graphql"])
        self.assertEqual(argv[3], "-f")
        self.assertIn('repository(owner:"OWN", name:"REPO")', argv[4])
        self.assertIn("p2: pullRequest(number:2)", argv[4])
        with mock.patch.object(agent_stats.subprocess, "run", return_value=run_result(1, stderr="bad\n")):
            with self.assertRaises(SystemExit) as caught:
                agent_stats.pr_activity([1])
        self.assertEqual(str(caught.exception), "gh api graphql failed: bad")

    def test_reworked_checks_any_activity_counter(self):
        self.assertFalse(agent_stats.reworked({"commits": 1, "comments": 0, "reviews": 0}))
        self.assertTrue(agent_stats.reworked({"commits": 2, "comments": 0, "reviews": 0}))
        self.assertTrue(agent_stats.reworked({"commits": 1, "comments": 1, "reviews": 0}))
        self.assertTrue(agent_stats.reworked({"commits": 1, "comments": 0, "reviews": 1}))

    def test_main_prints_sorted_table_and_totals(self):
        class FixedDateTime(datetime):
            @classmethod
            def now(cls, tz=None):
                return datetime(2026, 12, 21, 12, 0, 0, tzinfo=timezone.utc)

        prs = [
            {"number": 1, "merged_at": "2026-12-20T00:00:00Z", "body": "Closes #10"},
            {"number": 2, "merged_at": "2026-12-20T00:00:00Z", "body": "Closes #11"},
            {"number": 3, "merged_at": "2026-12-20T00:00:00Z", "body": ""},
            {"number": 4, "merged_at": None, "body": "Fixes #12"},
        ]
        meta = {10: ("QUE1 test", ["model:haiku"]), 11: ("Planner: x", ["model:sonnet"]),
                12: ("GD9a test", [])}
        activity = {1: {"commits": 2, "comments": 0, "reviews": 0}, 2: {"commits": 1, "comments": 0, "reviews": 0},
                    3: {"commits": 1, "comments": 0, "reviews": 0}, 4: {"commits": 0, "comments": 1, "reviews": 0}}
        out = io.StringIO()
        with mock.patch.object(agent_stats, "datetime", FixedDateTime), \
                mock.patch.object(agent_stats, "closed_prs", return_value=prs) as closed, \
                mock.patch.object(agent_stats, "all_issues", return_value=meta), \
                mock.patch.object(agent_stats, "pr_activity", return_value=activity), \
                contextlib.redirect_stdout(out):
            self.assertEqual(agent_stats.main(["--days", "10"]), 0)
        closed.assert_called_once_with("2026-12-11T12:00:00Z")
        expected = (
            "Agent routing stats, last 10 days (from 2026-12-11). Reworked: merged with review comments, "
            "ordinary comments or more than one commit. Rejected: closed without merge.\n"
            "Model       Type       Merged  Reworked  Rejected\n"
            "----------  ---------  ------  --------  --------\n"
            "haiku       QUE        1       1         0\n"
            "sonnet      untitled   1       0         0\n"
            "unlabelled  GD         0       0         1\n"
            "unlabelled  no-ticket  1       0         0\n"
            "TOTAL                  3       1         1\n"
        )
        self.assertEqual(out.getvalue(), expected)


if __name__ == "__main__":
    unittest.main()
