"""Unit tests for the pure helpers in tools/worker_pr_check.py (standard library only)."""
import io
import os
import subprocess
import sys
import unittest
from contextlib import redirect_stdout
from unittest import mock

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import worker_pr_check as w


class TicketPathsTests(unittest.TestCase):
    def test_plain_bold_and_bullet_lines(self):
        self.assertEqual(w.ticket_paths("Files: sim/A.cs, sim/B.cs."), {"sim/A.cs", "sim/B.cs"})
        self.assertEqual(w.ticket_paths("**Files:** `godot/ui/x.gd`; `godot/ui/y.gd`"),
                         {"godot/ui/x.gd", "godot/ui/y.gd"})
        self.assertEqual(w.ticket_paths("- Files: docs/a.md (notes here, ignored)"),
                         {"docs/a.md"})

    def test_notes_globs_and_ignored_entries(self):
        body = "**Files:** godot/ui/province_sheet.*, godot/ui/tooltip.*, godot/tests/p.gd (test)"
        self.assertEqual(w.ticket_paths(body),
                         {"godot/ui/province_sheet.*", "godot/ui/tooltip.*", "godot/tests/p.gd"})
        self.assertEqual(w.ticket_paths("Files: docs/"), {"docs/"})
        self.assertEqual(w.ticket_paths("Files: word without path"), set())
        self.assertEqual(w.ticket_paths("Goal: no files"), set())
        self.assertEqual(w.ticket_paths(""), set())

    def test_and_separator(self):
        self.assertEqual(w.ticket_paths("Files: sim/a.cs and sim/b.cs"), {"sim/a.cs", "sim/b.cs"})


class PathAllowedTests(unittest.TestCase):
    def test_exact_folder_glob_and_trailing_slash(self):
        self.assertTrue(w.path_allowed("sim/a.cs", {"sim/a.cs"}))
        self.assertFalse(w.path_allowed("sim/b.cs", {"sim/a.cs"}))
        self.assertTrue(w.path_allowed("godot/ui/province_sheet.gd", {"godot/ui/province_sheet.*"}))
        self.assertFalse(w.path_allowed("godot/ui/other.gd", {"godot/ui/province_sheet.*"}))
        self.assertTrue(w.path_allowed("docs/x/y.md", {"docs"}))
        self.assertFalse(w.path_allowed("docs/x/y.md", {"docs/x.md"}))
        self.assertTrue(w.path_allowed("docs/x/y.md", {"docs/"}))
        self.assertTrue(w.path_allowed(".github/ISSUE_TEMPLATE/ticket.yml", {".github/ISSUE_TEMPLATE"}))

    def test_ledger_paths_always_allowed(self):
        self.assertTrue(w.path_allowed("docs/LEDGER.md", set()))
        self.assertTrue(w.path_allowed("docs/ledger/B165.json", set()))
        self.assertFalse(w.path_allowed("docs/ledgerish/x.json", set()))

    def test_question_and_bracket_globs(self):
        self.assertTrue(w.path_allowed("a/b1.cs", {"a/b?.cs"}))
        self.assertTrue(w.path_allowed("a/bx.cs", {"a/b[xy].cs"}))
        self.assertFalse(w.path_allowed("a/bz.cs", {"a/b[xy].cs"}))


class AddedLinesTests(unittest.TestCase):
    def test_keeps_only_body_additions(self):
        patch = "--- a/f\n+++ b/f\n@@ -1 +1,2 @@\n old\n+new\n+++\n+second\n-new\n"
        self.assertEqual(w.added_lines(patch), ["new", "second"])
        self.assertEqual(w.added_lines(None), [])
        self.assertEqual(w.added_lines(""), [])


class CheckPrTests(unittest.TestCase):
    BODY = "Closes #5\nAgent: opencode\nState hash, seed 7, before: abc\nState hash, seed 7, after: abc\n"
    TICKET = "Goal: x\nFiles: `sim/LongCentury.Sim/Foo.cs`, docs/a.md.\n"
    FILE = {"filename": "sim/LongCentury.Sim/Foo.cs", "additions": 5, "patch": "@@\n+int a = 1;\n"}

    def test_clean_worker_pr_passes(self):
        lines, failed = w.check_pr(self.BODY, self.TICKET, True, [self.FILE])
        self.assertFalse(failed)
        self.assertTrue(all(line.startswith("PASS ") for line in lines))
        self.assertEqual(len(lines), 7)

    def test_missing_hash_lines_fail_code_but_pass_docs(self):
        _, failed = w.check_pr("Closes #5\nAgent: opencode\n", self.TICKET, True, [self.FILE])
        self.assertTrue(failed)
        docs = {"filename": "docs/a.md", "additions": 2, "patch": "@@\n+x\n"}
        lines, failed = w.check_pr("Closes #5\nAgent: opencode\n", self.TICKET, True, [docs])
        self.assertFalse(failed)
        self.assertIn("PASS body has seed-7 state hash lines (before and after) (not needed: no code changed)",
                      lines[0])

    def test_ticket_ok_false_and_missing_files_line(self):
        _, failed = w.check_pr(self.BODY, self.TICKET, False, [self.FILE])
        self.assertTrue(failed)
        lines, failed = w.check_pr(self.BODY, "Goal: x\n", True, [self.FILE])
        self.assertTrue(failed)
        self.assertIn("FAIL ticket has a Files: line", lines)
        self.assertIn("FAIL only ticket-listed files change; not listed: sim/LongCentury.Sim/Foo.cs", lines)

    def test_unlisted_file_fails_and_ledger_file_passes(self):
        other = {"filename": "sim/Other.cs", "additions": 1, "patch": ""}
        lines, failed = w.check_pr(self.BODY, self.TICKET, True, [other])
        self.assertTrue(failed)
        self.assertEqual([line for line in lines if "not listed" in line],
                         ["FAIL only ticket-listed files change; not listed: sim/Other.cs"])
        ledger = {"filename": "docs/ledger/B1.json", "additions": 2, "patch": ""}
        _, failed = w.check_pr(self.BODY, self.TICKET, True, [ledger])
        self.assertFalse(failed)

    def test_size_limit_and_planner_override(self):
        at_limit = dict(self.FILE, additions=300)
        _, failed = w.check_pr(self.BODY, self.TICKET, True, [at_limit])
        self.assertFalse(failed)
        over = dict(self.FILE, additions=301)
        lines, failed = w.check_pr(self.BODY, self.TICKET, True, [over])
        self.assertTrue(failed)
        self.assertIn("FAIL adds 301 lines (limit 300)", lines)
        lines, failed = w.check_pr(self.BODY + "Size-approved: yes\n", self.TICKET, True,
                                   [dict(self.FILE, additions=450)])
        self.assertFalse(failed)
        self.assertIn("PASS adds 450 lines; size approved by the planner (Size-approved: yes)", lines)

    def test_nation_branch_only_checked_in_code_files(self):
        branch_line = 'if (c == "' + "GBR" + '") {'
        bad = dict(self.FILE, patch="@@\n+" + branch_line + "\n")
        lines, failed = w.check_pr(self.BODY, self.TICKET, True, [bad])
        self.assertTrue(failed)
        self.assertIn("FAIL no nation-tag branch in code; in sim/LongCentury.Sim/Foo.cs", lines)
        doc = {"filename": "docs/a.md", "additions": 1, "patch": "@@\n+" + branch_line + "\n"}
        _, failed = w.check_pr(self.BODY, self.TICKET, True, [doc])
        self.assertFalse(failed)

    def test_long_line_limit(self):
        ok = dict(self.FILE, patch="@@\n+" + "x" * 300 + "\n")
        _, failed = w.check_pr(self.BODY, self.TICKET, True, [ok])
        self.assertFalse(failed)
        bad = dict(self.FILE, patch="@@\n+" + "x" * 301 + "\n")
        lines, failed = w.check_pr(self.BODY, self.TICKET, True, [bad])
        self.assertTrue(failed)
        self.assertIn("FAIL no added line over 300 characters; in sim/LongCentury.Sim/Foo.cs", lines)


class ModuleHelperTests(unittest.TestCase):
    def test_regex_constants(self):
        self.assertTrue(w.WORKER_RE.search("Agent: opencode\n"))
        self.assertTrue(w.WORKER_RE.search("**Agent**: deepseek\n"))
        self.assertFalse(w.WORKER_RE.search("Agent: claude\n"))
        self.assertTrue(w.CLOSES_RE.search("Closes #12\n"))
        self.assertTrue(w.CLOSES_RE.search("fixes #13\n"))
        self.assertTrue(w.SIZE_OK_RE.search("Size-approved: yes\n"))
        self.assertTrue(w.NATION_RE.search('x == "' + "GBR" + '"'))
        self.assertFalse(w.NATION_RE.search('x == "' + "GB" + '"'))

    def test_gh_json_merges_paginated_arrays_without_network(self):
        done = subprocess.CompletedProcess([], 0, '[{"a":1}][{"b":2}]', "")
        with mock.patch.object(w.gh_retry, "run", return_value=done) as run:
            self.assertEqual(w.gh_json("repos/x/y"), [{"a": 1}, {"b": 2}])
            run.assert_called_once_with(["gh", "api", "--paginate", "repos/x/y"])
        failed = subprocess.CompletedProcess([], 1, "", "bad")
        with mock.patch.object(w.gh_retry, "run", return_value=failed):
            with self.assertRaises(SystemExit) as raised:
                w.gh_json("repos/x/y")
            self.assertIn("gh api repos/x/y failed: bad", str(raised.exception))

    def test_main_without_arguments_prints_docs(self):
        buf = io.StringIO()
        with redirect_stdout(buf):
            self.assertEqual(w.main([]), 2)
        self.assertIn("worker_pr_check.py <pr-number>", buf.getvalue())

    def test_selftest_runs_offline(self):
        buf = io.StringIO()
        with redirect_stdout(buf), mock.patch.object(w.gh_retry, "run", side_effect=AssertionError("network")):
            self.assertEqual(w.selftest(), 0)
        self.assertIn("selftest ok", buf.getvalue())


if __name__ == "__main__":
    unittest.main(verbosity=2)
