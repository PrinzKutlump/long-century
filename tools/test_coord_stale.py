"""Tests for the stale-claim release (22 Dec 2026): a claim whose PR already merged is not stale, so its ticket is never
returned to Ready. Run: python3 tools/test_coord_stale.py"""
import os, sys, unittest
from unittest import mock

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import coord  # noqa: E402
from coord_checks import merged_pr_number  # noqa: E402

OLD = "2026-12-21T00:00:00Z"  # more than STALE_HOURS ago


class MergedPrNumberTest(unittest.TestCase):
    def test_merged_pr_is_found(self):
        self.assertEqual(merged_pr_number([{"number": 1835, "merged_at": "2026-12-21T18:18:05Z"}]), 1835)

    def test_closed_unmerged_or_empty_is_not_merged(self):
        self.assertIsNone(merged_pr_number([{"number": 7, "merged_at": None}]))
        self.assertIsNone(merged_pr_number([]))
        self.assertIsNone(merged_pr_number(None))


class StaleClaimsTest(unittest.TestCase):
    def run_stale(self, pulls):
        ticket = {"number": 1497, "labels": [{"name": "claimed"}, {"name": "ready"}]}
        patches = [
            mock.patch.object(coord, "last_claim", return_value=("opencode", "t/1497-p4-ui4d", OLD)),
            mock.patch.object(coord, "paged", return_value=[]),
            mock.patch.object(coord, "branch_age", return_value=5.0),
            mock.patch.object(coord, "branch_pulls", return_value=pulls),
        ]
        for p in patches:
            p.start()
            self.addCleanup(p.stop)
        return coord.stale_claims([ticket])

    def test_merged_claim_is_not_stale(self):
        self.assertEqual(self.run_stale([{"number": 1835, "merged_at": "2026-12-21T18:18:05Z"}]), [])

    def test_unmerged_old_claim_is_stale(self):
        rows = self.run_stale([{"number": 9, "merged_at": None}])
        self.assertEqual(len(rows), 1)
        self.assertEqual(rows[0][0]["number"], 1497)


if __name__ == "__main__":
    unittest.main()
