#!/usr/bin/env python3
"""Standard-library unit tests for tools/publish_ticket.py (no network, temp dirs only)."""
from __future__ import annotations

import io
import json
import sys
import tempfile
import unittest
from contextlib import redirect_stderr, redirect_stdout
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parent))
import publish_ticket as pt  # noqa: E402


GOOD_ORIGIN = "https://github.com/PrinzKutlump/long-century.git"
GOOD_MESSAGE = "Title\n\nCloses #42\nLedger: B7\nAgent: opencode"


def fake_run(calls, message=GOOD_MESSAGE, origin=GOOD_ORIGIN, branch="t/42-test"):
    def run(*args, input_text=None):
        calls.append((args, input_text))
        if args == ("git", "branch", "--show-current"):
            return branch
        if args[:3] == ("git", "remote", "get-url"):
            return origin
        if args[:2] == ("git", "log"):
            return message
        if args[:2] == ("git", "rev-parse"):
            return "abc123"
        if args[:2] == ("git", "push"):
            return ""
        raise AssertionError(f"unexpected command {args}")
    return run


def fake_api(issue=None, comments=None, existing=None, created=None):
    issue = issue or {
        "state": "open", "title": "Fix it",
        "labels": [{"name": "ticket"}, {"name": "claimed"}, {"name": "agent:opencode"}],
    }
    comments = comments or [[{"body": "/claim opencode t/42-test"}]]
    existing = existing if existing is not None else []
    created = created or {"html_url": "https://example.test/pr/1"}

    def api(path, *args, data=None):
        if path == "issues/42":
            return issue
        if path.startswith("issues/42/comments"):
            return comments
        if path == "pulls":
            return created if data is not None else existing
        raise AssertionError(f"unexpected api {path} {args}")
    return api


class PublishTicketTests(unittest.TestCase):
    def test_run_and_api_call_subprocess_and_parse_json(self):
        with mock.patch.object(pt.subprocess, "check_output", return_value="  hello \n") as check:
            self.assertEqual(pt.run("git", "status", input_text="x"), "hello")
        check.assert_called_once_with(("git", "status"), input="x", text=True)

        with mock.patch.object(pt, "run", return_value='{"ok": true}') as run:
            self.assertEqual(pt.api("issues/1", "-X", "GET", data={"a": 1}), {"ok": True})
        run.assert_called_once_with(
            "gh", "api", "repos/PrinzKutlump/long-century/issues/1", "-X", "GET", input_text='{"a": 1}')

        with mock.patch.object(pt, "run", return_value='{"ok": false}') as run:
            self.assertEqual(pt.api("pulls"), {"ok": False})
        run.assert_called_once_with(
            "gh", "api", "repos/PrinzKutlump/long-century/pulls", input_text=None)

    def test_publish_rejects_invalid_branch_origin_issue_claim_and_commit(self):
        calls = []
        cases = [
            ("branch", {"branch": "main"}, "Switch to the claimed t/ branch first."),
            ("origin", {"origin": "https://github.com/other/repo.git"}, "origin must point to PrinzKutlump/long-century."),
        ]
        for label, overrides, text in cases:
            with self.subTest(label), \
                 mock.patch.object(pt, "run", side_effect=fake_run(calls, **overrides)), \
                 mock.patch.object(pt, "api", side_effect=fake_api()):
                with self.assertRaisesRegex(ValueError, text.replace(".", r"\.")):
                    pt.publish(42, "notes")

        bad_issues = [
            ({"state": "closed", "title": "x", "labels": [{"name": "ticket"}, {"name": "claimed"}]},
             "The issue must be an open, claimed ticket."),
            ({"state": "open", "title": "x", "labels": [{"name": "ticket"}, {"name": "claimed"}, {"name": "blocked"}]},
             "The ticket is blocked or paused."),
        ]
        for issue, text in bad_issues:
            with self.subTest(text), \
                 mock.patch.object(pt, "run", side_effect=fake_run(calls)), \
                 mock.patch.object(pt, "api", side_effect=fake_api(issue=issue)):
                with self.assertRaisesRegex(ValueError, text.replace(".", r"\.")):
                    pt.publish(42, "notes")

        released = [[{"body": "/claim opencode t/42-test"}], [{"body": "/release done"}]]
        with mock.patch.object(pt, "run", side_effect=fake_run(calls)), \
             mock.patch.object(pt, "api", side_effect=fake_api(comments=released)):
            with self.assertRaisesRegex(ValueError, "does not match the active ticket claim"):
                pt.publish(42, "notes")

        wrong_message = "Title\n\nCloses #42\nAgent: opencode"
        with mock.patch.object(pt, "run", side_effect=fake_run(calls, message=wrong_message)), \
             mock.patch.object(pt, "api", side_effect=fake_api()):
            with self.assertRaisesRegex(ValueError, "Add Closes, Ledger, and Agent trailers"):
                pt.publish(42, "notes")

    def test_publish_pushes_and_opens_draft_pr(self):
        calls = []
        api_calls = []
        base_api = fake_api()

        def api(path, *args, data=None):
            api_calls.append((path, args, data))
            return base_api(path, *args, data=data)

        with mock.patch.object(pt, "run", side_effect=fake_run(calls)), \
             mock.patch.object(pt, "api", side_effect=api):
            url = pt.publish(42, "Tests: ok")
        self.assertEqual(url, "https://example.test/pr/1")
        self.assertIn((("git", "push", "origin", "abc123:refs/heads/t/42-test"), None), calls)
        post = [data for path, args, data in api_calls if path == "pulls" and data is not None]
        self.assertEqual(post, [{
            "base": "main", "head": "t/42-test", "draft": True, "title": "Fix it",
            "body": "Tests: ok\n\nCloses #42\nLedger: B7\nAgent: opencode",
        }])

    def test_publish_returns_existing_open_pr_without_creating(self):
        calls = []
        api_calls = []
        existing = [{"html_url": "https://example.test/pr/9"}]

        def api(path, *args, data=None):
            api_calls.append((path, args, data))
            return fake_api(existing=existing)(path, *args, data=data)

        with mock.patch.object(pt, "run", side_effect=fake_run(calls)), \
             mock.patch.object(pt, "api", side_effect=api):
            url = pt.publish(42, "notes")
        self.assertEqual(url, "https://example.test/pr/9")
        self.assertFalse(any(path == "pulls" and data is not None for path, _, data in api_calls))
        self.assertIn((("git", "push", "origin", "abc123:refs/heads/t/42-test"), None), calls)

    def test_main_reads_notes_and_reports_errors(self):
        with tempfile.TemporaryDirectory() as tmp:
            notes = Path(tmp) / "notes.md"
            notes.write_text("  Tests: ok  \n", encoding="utf-8")
            out = io.StringIO()
            with mock.patch.object(pt, "publish", return_value="https://example.test/pr/2") as publish, \
                 mock.patch.object(sys, "argv", ["publish_ticket.py", "42", "--notes", str(notes)]), \
                 redirect_stdout(out):
                self.assertEqual(pt.main(), 0)
            publish.assert_called_once_with(42, "Tests: ok")
            self.assertEqual(out.getvalue(), "https://example.test/pr/2\n")

            empty = Path(tmp) / "empty.md"
            empty.write_text(" \n", encoding="utf-8")
            err = io.StringIO()
            with mock.patch.object(sys, "argv", ["publish_ticket.py", "42", "--notes", str(empty)]), \
                 redirect_stderr(err):
                self.assertEqual(pt.main(), 1)
            self.assertIn("Include the tests run and any remaining work", err.getvalue())

            err = io.StringIO()
            with mock.patch.object(sys, "argv", ["publish_ticket.py", "42", "--notes", str(Path(tmp) / "missing.md")]), \
                 redirect_stderr(err):
                self.assertEqual(pt.main(), 1)
            self.assertIn("Publication stopped:", err.getvalue())


if __name__ == "__main__":
    unittest.main()
