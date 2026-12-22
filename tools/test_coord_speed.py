#!/usr/bin/env python3
"""Unit tests for the pure helpers in tools/coord_speed.py (B513). Standard library only."""
import io
import json
import os
import sys
import tempfile
import unittest
from contextlib import redirect_stdout
from datetime import datetime, timedelta, timezone
from unittest import mock

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import coord_speed as cs  # noqa: E402

UTC = timezone.utc
NOW = datetime(2026, 12, 21, 12, 0, 0, tzinfo=UTC)


def _iso(value):
    return value.isoformat().replace("+00:00", "Z")


class FixedDateTime(datetime):
    @classmethod
    def now(cls, tz=None):
        return cls(2026, 12, 21, 12, 0, 0, tzinfo=tz or UTC)


class CoordSpeedTests(unittest.TestCase):
    def test_stamp_parses_iso_forms_and_returns_none_on_bad_values(self):
        self.assertEqual(cs.stamp("2026-12-21T12:00:00Z"), NOW)
        offset = cs.stamp("2026-12-21T17:00:00+05:00")
        self.assertEqual(offset, NOW)
        self.assertIsNone(cs.stamp(None))
        self.assertIsNone(cs.stamp(""))
        self.assertIsNone(cs.stamp("not-a-date"))

    def test_linked_ticket_finds_first_closing_reference(self):
        self.assertEqual(cs.linked_ticket({"body": "Closes #123"}), 123)
        self.assertEqual(cs.linked_ticket({"body": "fixes #7\n"}), 7)
        self.assertEqual(cs.linked_ticket({"body": "resolved #9"}), 9)
        self.assertEqual(cs.linked_ticket({"body": "fixed #10"}), 10)
        self.assertEqual(cs.linked_ticket({"body": "CLOSE #12 and resolves #34"}), 12)
        self.assertEqual(cs.linked_ticket({"body": "close #0"}), 0)
        self.assertIsNone(cs.linked_ticket({"body": "no ticket here"}))
        self.assertIsNone(cs.linked_ticket({"body": None}))
        self.assertIsNone(cs.linked_ticket({}))

    def test_speed_text_empty_window(self):
        text = cs.speed_text([], {}, set(), NOW)
        self.assertEqual(
            text,
            "Speed digest for 2026-12-21 (last 7 days). Port PRs merged: 0 (0.0 a day). "
            "Claim to merge: no port PR with a claim in the window. Rework: no PR closed in the window.",
        )

    def test_speed_text_counts_ports_median_and_rework(self):
        closed = [
            {"number": 1, "closed_at": _iso(NOW - timedelta(hours=12)),
             "merged_at": _iso(NOW - timedelta(hours=12)), "body": "Closes #100",
             "head": {"ref": "t/gd12-abc"}},
            {"number": 2, "closed_at": _iso(NOW), "merged_at": _iso(NOW),
             "body": "fixes #200", "head": {"ref": "T/GD77-x"}},
            {"number": 3, "closed_at": _iso(NOW - timedelta(days=2)),
             "merged_at": _iso(NOW - timedelta(days=2)), "body": "Closes #999",
             "head": {"ref": "t/other"}},
            {"number": 4, "closed_at": _iso(NOW - timedelta(days=1)),
             "merged_at": None, "body": "Closes #400", "head": {"ref": "t/gd4"}},
            {"number": 5, "closed_at": _iso(NOW - timedelta(days=1)),
             "merged_at": _iso(NOW - timedelta(days=1)), "body": "Fixes #300",
             "head": {"ref": "t/gd5"}},
            {"number": 6, "closed_at": _iso(NOW - timedelta(days=30)),
             "merged_at": _iso(NOW - timedelta(days=30)), "body": "Closes #600",
             "head": {"ref": "t/gd6"}},
        ]
        claim_at = {
            100: NOW - timedelta(days=2, hours=12),
            200: NOW - timedelta(days=2),
            300: NOW - timedelta(days=2),
        }
        text = cs.speed_text(closed, claim_at, {5}, NOW)
        self.assertEqual(
            text,
            "Speed digest for 2026-12-21 (last 7 days). Port PRs merged: 3 (0.4 a day). "
            "Claim to merge, median: 48.0 h over 3 PR(s). "
            "Rework: 2 of 5 closed PRs (40%): 1 closed unmerged, 1 merged after failed checks.",
        )

    def test_speed_text_filters_closed_window_and_missing_claims(self):
        closed = [
            {"number": 1, "closed_at": _iso(NOW), "merged_at": _iso(NOW),
             "body": "Closes #10", "head": {"ref": "t/gd1"}},
            {"number": 2, "closed_at": None, "merged_at": _iso(NOW),
             "body": "Closes #20", "head": {"ref": "t/gd2"}},
        ]
        text = cs.speed_text(closed, {}, set(), NOW)
        self.assertEqual(
            text,
            "Speed digest for 2026-12-21 (last 7 days). Port PRs merged: 1 (0.1 a day). "
            "Claim to merge: no port PR with a claim in the window. "
            "Rework: 0 of 1 closed PRs (0%): 0 closed unmerged, 0 merged after failed checks.",
        )

    def test_port_branch_pattern_matches_only_gd_number_branches(self):
        self.assertIsNotNone(cs.PORT_BRANCH.match("t/gd1"))
        self.assertIsNotNone(cs.PORT_BRANCH.match("T/GD23-slug"))
        self.assertIsNone(cs.PORT_BRANCH.match("t/gd"))
        self.assertIsNone(cs.PORT_BRANCH.match("t/gdabc"))
        self.assertIsNone(cs.PORT_BRANCH.match("t/other"))

    def test_cmd_speed_reads_sample_from_stdin_with_no_network(self):
        sample = {
            "closed": [
                {"number": 1, "closed_at": _iso(NOW), "merged_at": _iso(NOW),
                 "body": "Closes #10", "head": {"ref": "t/gd1"}},
            ],
            "claims": {"10": _iso(NOW - timedelta(hours=5))},
            "failed": [],
        }
        out = io.StringIO()
        with mock.patch.object(cs, "datetime", FixedDateTime), \
                mock.patch.object(sys, "stdin", io.StringIO(json.dumps(sample))), \
                redirect_stdout(out):
            self.assertEqual(cs.cmd_speed("-"), 0)
        self.assertEqual(
            out.getvalue(),
            "Speed digest for 2026-12-21 (last 7 days). Port PRs merged: 1 (0.1 a day). "
            "Claim to merge, median: 5.0 h over 1 PR(s). "
            "Rework: 0 of 1 closed PRs (0%): 0 closed unmerged, 0 merged after failed checks.\n",
        )

    def test_cmd_speed_reads_sample_from_temporary_file(self):
        sample = {
            "closed": [
                {"number": 2, "closed_at": _iso(NOW), "merged_at": None,
                 "body": "", "head": {"ref": "t/x"}},
            ],
            "claims": {},
            "failed": [2],
        }
        with tempfile.TemporaryDirectory() as tmp:
            path = os.path.join(tmp, "sample.json")
            with open(path, "w", encoding="utf-8") as handle:
                json.dump(sample, handle)
            out = io.StringIO()
            with mock.patch.object(cs, "datetime", FixedDateTime), redirect_stdout(out):
                self.assertEqual(cs.cmd_speed(path), 0)
        self.assertEqual(
            out.getvalue(),
            "Speed digest for 2026-12-21 (last 7 days). Port PRs merged: 0 (0.0 a day). "
            "Claim to merge: no port PR with a claim in the window. "
            "Rework: 1 of 1 closed PRs (100%): 1 closed unmerged, 0 merged after failed checks.\n",
        )


if __name__ == "__main__":
    unittest.main(verbosity=2)
