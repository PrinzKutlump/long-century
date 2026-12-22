"""Tests for the ticket close sweep and the filing check (22 Dec 2026).
A merged PR closes the open ticket named in its Closes line; a closed PR, a Refs line or an old merge never does.
A new ticket with an empty body, or one that repeats another ticket's test file, is not left Ready.
Run: python3 tools/test_coord_close.py"""
import os, sys, unittest
from datetime import datetime, timezone

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from coord_close import closing_tickets, filing_problems  # noqa: E402

NOW = datetime(2026, 12, 22, 12, 0, tzinfo=timezone.utc)
RECENT = "2026-12-22T10:00:00Z"
OLD = "2026-12-01T10:00:00Z"


def pr(body, merged_at=RECENT, number=2000):
    return {"number": number, "body": body, "merged_at": merged_at}


class ClosingTicketsTest(unittest.TestCase):
    def test_merged_pr_closes_open_ticket(self):
        self.assertEqual(closing_tickets(pr("Closes #1977\nLedger: B556"), {1977}, NOW), [1977])

    def test_closed_without_merge_closes_nothing(self):
        self.assertEqual(closing_tickets(pr("Closes #1977", merged_at=None), {1977}, NOW), [])

    def test_refs_line_closes_nothing(self):
        self.assertEqual(closing_tickets(pr("Refs #1977\nLedger: B556"), {1977}, NOW), [])

    def test_already_closed_ticket_is_not_returned(self):
        self.assertEqual(closing_tickets(pr("Closes #1977"), set(), NOW), [])

    def test_merge_older_than_seven_days_closes_nothing(self):
        self.assertEqual(closing_tickets(pr("Closes #1977", merged_at=OLD), {1977}, NOW), [])

    def test_several_keywords_and_numbers(self):
        body = "Fixes #10\nResolves #11\nRefs #12\nCloses #13"
        self.assertEqual(closing_tickets(pr(body), {10, 11, 12, 13}, NOW), [10, 11, 13])


class FilingProblemsTest(unittest.TestCase):
    def ticket(self, body, number=1990):
        return {"number": number, "body": body}

    def test_empty_body_is_flagged(self):
        self.assertTrue(filing_problems(self.ticket(""), []))

    def test_body_that_is_only_a_file_path_is_flagged(self):
        self.assertTrue(filing_problems(self.ticket("sim/LongCentury.Tests/FooTests.cs"), []))

    def test_real_body_passes(self):
        body = ("Add unit tests that pin the current behaviour of Foo.\n"
                "Files: sim/LongCentury.Tests/FooTests.cs (new), sim/LongCentury.Sim/Foo.cs\n"
                "Test: dotnet test sim/LongCentury.Tests --filter FullyQualifiedName~FooTests")
        self.assertEqual(filing_problems(self.ticket(body), []), [])

    def test_same_new_test_file_as_closed_ticket_is_flagged(self):
        new = self.ticket("Add unit tests for Foo one more time.\nFiles: sim/LongCentury.Tests/FooTests.cs (new)")
        old = {"number": 1942, "state": "closed",
               "body": "Unit tests for Foo.\nFiles: sim/LongCentury.Tests/FooTests.cs (new), sim/LongCentury.Sim/Foo.cs"}
        problems = filing_problems(new, [old])
        self.assertEqual(len(problems), 1)
        self.assertIn("#1942", problems[0])
        self.assertIn("closed", problems[0])

    def test_same_file_in_own_ticket_or_non_test_file_is_not_flagged(self):
        body = "Change the shared file for a reason here.\nFiles: sim/LongCentury.Sim/Foo.cs"
        other = {"number": 7, "state": "open", "body": "Other.\nFiles: sim/LongCentury.Sim/Foo.cs"}
        self.assertEqual(filing_problems(self.ticket(body), [other]), [])
        mine = {"number": 1990, "state": "open", "body": "Same ticket.\nFiles: sim/LongCentury.Tests/FooTests.cs"}
        self.assertEqual(filing_problems(self.ticket(body.replace("Foo.cs", "FooTests.cs")), [mine]), [])


if __name__ == "__main__":
    unittest.main()
