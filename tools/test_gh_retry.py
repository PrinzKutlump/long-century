"""Tests for tools/gh_retry.py (B509): rate limits are retried, real errors are not. Run: python3 tools/test_gh_retry.py"""
import os, sys, unittest
from types import SimpleNamespace
from unittest import mock

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gh_retry  # noqa: E402


def result(code, err=""):
    return SimpleNamespace(returncode=code, stdout="{}", stderr=err)


class GhRetryTest(unittest.TestCase):
    def setUp(self):
        self.sleeps = []
        patches = [mock.patch.object(gh_retry, "SLEEP", side_effect=self.sleeps.append)]
        for p in patches:
            p.start()
            self.addCleanup(p.stop)

    def test_transient_messages(self):
        self.assertTrue(gh_retry.transient("gh: API rate limit exceeded (HTTP 403)"))
        self.assertTrue(gh_retry.transient("You have exceeded a secondary rate limit"))
        self.assertTrue(gh_retry.transient("HTTP 429: too many requests"))
        self.assertTrue(gh_retry.transient("HTTP 502 Bad Gateway"))
        self.assertFalse(gh_retry.transient("HTTP 404: Not Found"))
        self.assertFalse(gh_retry.transient("HTTP 403: Resource not accessible by integration"))
        self.assertFalse(gh_retry.transient(None))

    def test_rate_limit_then_success(self):
        seq = [result(1, "HTTP 403: API rate limit exceeded"), result(1, "secondary rate limit"), result(0)]
        with mock.patch.object(gh_retry.subprocess, "run", side_effect=seq) as run:
            r = gh_retry.run(["gh", "api", "x"])
        self.assertEqual(r.returncode, 0)
        self.assertEqual(run.call_count, 3)
        self.assertEqual(self.sleeps, [15, 30])

    def test_real_error_is_not_retried(self):
        with mock.patch.object(gh_retry.subprocess, "run", return_value=result(1, "HTTP 404: Not Found")) as run:
            r = gh_retry.run(["gh", "api", "x"])
        self.assertEqual(r.returncode, 1)
        self.assertEqual(run.call_count, 1)
        self.assertEqual(self.sleeps, [])

    def test_gives_up_after_five_attempts(self):
        with mock.patch.object(gh_retry.subprocess, "run", return_value=result(1, "API rate limit exceeded")) as run:
            r = gh_retry.run(["gh", "api", "x"])
        self.assertEqual(r.returncode, 1)
        self.assertEqual(run.call_count, 5)
        self.assertEqual(self.sleeps, list(gh_retry.WAITS))

    def test_data_is_sent_as_json_and_kwargs_pass_through(self):
        with mock.patch.object(gh_retry.subprocess, "run", return_value=result(0)) as run:
            gh_retry.run(["gh", "api", "x"], data={"a": 1})
        kw = run.call_args.kwargs
        self.assertEqual(kw["input"], '{"a": 1}')
        self.assertTrue(kw["capture_output"] and kw["text"])


if __name__ == "__main__":
    unittest.main()
