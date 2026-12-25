#!/usr/bin/env python3
"""Unit tests for the pure helpers of tools/next_ticket.py (B513, ticket #1884).

No network, GitHub or repository files: coord calls are mocked; json output uses a StringIO.
Run: python3 tools/test_next_ticket.py
"""
import contextlib
import io
import json
import os
import sys
import unittest
from unittest import mock

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import next_ticket  # noqa: E402


class SplitTitleTests(unittest.TestCase):
    def test_known_prefixes_are_lowered_and_rest_trimmed(self):
        self.assertEqual(("gd17c-a", "campaign month speed"),
                         next_ticket.split_title("GD17c-a: campaign month speed"))
        self.assertEqual(("b516", "Next ticket and release"), next_ticket.split_title("B516: Next ticket and release"))
        self.assertEqual(("p1", "Fix things"), next_ticket.split_title("P1 Fix things"))
        self.assertEqual(("b123a-x", "Tail"), next_ticket.split_title("B123a-x: Tail"))

    def test_no_leading_id_returns_none_and_whole_title(self):
        for title in ("[P2] CLK3c Auto-show decision", "no-id title", "Longprefix1: too many letters", ""):
            self.assertEqual((None, title), next_ticket.split_title(title))

    def test_separator_and_empty_tail(self):
        self.assertEqual(("b5", "Title"), next_ticket.split_title("  B5::  Title"))
        self.assertEqual(("gd1", ""), next_ticket.split_title("GD1"))
        self.assertEqual((None, "123 leading digits"), next_ticket.split_title("123 leading digits"))


class SlugTests(unittest.TestCase):
    def test_slug_joins_first_six_words_with_hyphens(self):
        self.assertEqual("campaign-month-speed", next_ticket.slug("campaign month speed"))
        self.assertEqual("the-xinhai-revolution-1911", next_ticket.slug("The Xinhai Revolution (1911)!"))
        self.assertEqual("one-two-three-four-five-six", next_ticket.slug("One two three four five six seven eight"))

    def test_slug_falls_back_to_ticket_when_no_words(self):
        self.assertEqual("ticket", next_ticket.slug(""))
        self.assertEqual("ticket", next_ticket.slug("!!!"))
        self.assertEqual("ticket", next_ticket.slug("   ---   "))
        self.assertEqual("mixed-case-42", next_ticket.slug("  Mixed__CASE  42 "))


class CandidatesTests(unittest.TestCase):
    def test_candidates_shapes_picks_and_passes_pool_arguments(self):
        tickets = [
            {"number": 10, "title": "GD17c-a: Campaign month speed",
             "labels": [{"name": "p1"}, {"name": "ready"}],
             "body": "Files: tools/parity.py, godot/ui/shell.gd\n"},
            {"number": 11, "title": "[P2] Fix no id",
             "labels": [{"name": "claimed"}, {"name": "p2"}],
             "body": "Files: sim/X.cs\n"},
            {"number": 12, "title": "B516: Next ticket",
             "labels": [{"name": "ready"}],
             "body": "Files: sim/Y.cs\n"},
        ]
        pool = [tickets[0], tickets[2]]
        with mock.patch.object(next_ticket.coord, "gather",
                               return_value=([{"number": 10}, {"number": 11}], [{"n": 1}], tickets, [])) as gather, \
                mock.patch.object(next_ticket.coord, "open_pr_tickets", return_value={"w9"}) as open_pr, \
                mock.patch.object(next_ticket.coord, "needs_resolution", return_value={"B516": [10]}) as needs, \
                mock.patch.object(next_ticket, "ready_pool", return_value=pool) as ready_pool:
            picks = next_ticket.candidates(5)
        gather.assert_called_once_with()
        open_pr.assert_called_once_with([{"n": 1}])
        needs.assert_called_once_with(tickets)
        ready_pool.assert_called_once_with(tickets, {10, 11}, {"w9"}, {"sim/X.cs"}, {"B516": [10]})
        self.assertEqual([
            {
                "number": 10, "title": "GD17c-a: Campaign month speed", "priority": "p1",
                "branch": "t/gd17c-a-campaign-month-speed",
                "files": ["godot/ui/shell.gd", "tools/parity.py"],
                "claim": "/claim opencode t/gd17c-a-campaign-month-speed",
            },
            {
                "number": 12, "title": "B516: Next ticket", "priority": "p3",
                "branch": "t/b516-next-ticket", "files": ["sim/Y.cs"],
                "claim": "/claim opencode t/b516-next-ticket",
            },
        ], picks)

    def test_candidates_handles_no_claims_and_no_pool(self):
        issues, prs, tickets = [{"number": 3}], [], []
        with mock.patch.object(next_ticket.coord, "gather", return_value=(issues, prs, tickets, [])), \
                mock.patch.object(next_ticket.coord, "open_pr_tickets", return_value=set()), \
                mock.patch.object(next_ticket.coord, "needs_resolution", return_value={}), \
                mock.patch.object(next_ticket, "ready_pool", return_value=[]) as ready_pool:
            self.assertEqual([], next_ticket.candidates(2))
        ready_pool.assert_called_once_with(tickets, {3}, set(), set(), {})

    def test_candidates_uses_count_to_slice_pool(self):
        ticket = {"number": 4, "title": "X9: One", "labels": [], "body": "Files: tools/a.py\n"}
        with mock.patch.object(next_ticket.coord, "gather", return_value=([], [], [ticket], [])), \
                mock.patch.object(next_ticket.coord, "open_pr_tickets", return_value=set()), \
                mock.patch.object(next_ticket.coord, "needs_resolution", return_value={}), \
                mock.patch.object(next_ticket, "ready_pool", return_value=[ticket]):
            self.assertEqual([], next_ticket.candidates(0))
            picks = next_ticket.candidates(1)
        self.assertEqual(1, len(picks))
        self.assertEqual("t/x9-one", picks[0]["branch"])


class MainTests(unittest.TestCase):
    def run_main(self, argv, picks):
        out = io.StringIO()
        with mock.patch.object(sys, "argv", ["next_ticket.py", *argv]), \
                mock.patch.object(next_ticket, "candidates", return_value=picks) as candidates, \
                contextlib.redirect_stdout(out):
            code = next_ticket.main()
        return code, out.getvalue(), candidates

    def test_main_json_matches_candidates(self):
        picks = [{"number": 7, "title": "GD17c-a: X", "priority": "p1", "branch": "t/gd17c-a-x",
                  "files": ["a.py", "b.cs"], "claim": "/claim opencode t/gd17c-a-x"}]
        code, out, candidates = self.run_main(["--json"], picks)
        self.assertEqual(0, code)
        self.assertEqual(picks, json.loads(out))
        candidates.assert_called_once_with(1)

    def test_main_text_formats_pick(self):
        picks = [{"number": 7, "title": "GD17c-a: X", "priority": "p1", "branch": "t/gd17c-a-x",
                  "files": ["a.py", "b.cs"], "claim": "/claim opencode t/gd17c-a-x"}]
        code, out, _ = self.run_main(["--count", "3"], picks)
        self.assertEqual(0, code)
        self.assertEqual(
            "#7 [p1] GD17c-a: X\n"
            "  branch: t/gd17c-a-x\n"
            "  files:  a.py, b.cs\n"
            "  claim:  /claim opencode t/gd17c-a-x\n",
            out,
        )

    def test_main_text_with_no_files_and_empty_pool(self):
        pick = {"number": 7, "title": "Plain", "priority": "p3", "branch": "t/7-plain",
                "files": [], "claim": "/claim opencode t/7-plain"}
        code, out, candidates = self.run_main(["--count", "0"], [pick])
        self.assertEqual(0, code)
        candidates.assert_called_once_with(1)
        self.assertIn("  files:  (none listed)\n", out)
        code, out, candidates = self.run_main(["--count", "5"], [])
        candidates.assert_called_once_with(5)
        self.assertEqual(1, code)
        self.assertEqual("NONE: no Ready ticket is free and file-disjoint. Stop and report.\n", out)


class ClaimTests(unittest.TestCase):
    PICKS = [{"number": 1, "branch": "t/a-x"}, {"number": 2, "branch": "t/b-y"}]

    def run_claim(self, winners, labelled):
        posted = []

        def gh(*args, data=None):
            if data:
                posted.append((args[0].split("/")[-2], data["body"]))
                return {"id": 100 + len(posted)}
            return {"labels": [{"name": n} for n in labelled]}

        with mock.patch.object(next_ticket.coord, "gh", gh), \
                mock.patch.object(next_ticket.coord, "paged", lambda path: []), \
                mock.patch.object(next_ticket, "claim_winner", lambda comments: winners.pop(0) if len(winners) > 1 else winners[0]):
            return next_ticket.claim(list(self.PICKS), wait=0, tries=2), posted

    def test_first_claim_wins_and_is_returned(self):
        won, posted = self.run_claim([101], ["claimed"])
        self.assertEqual(1, won["number"])
        self.assertEqual([("1", "/claim opencode t/a-x")], posted)

    def test_a_window_that_was_second_moves_to_the_next_ticket(self):
        won, posted = self.run_claim([55, 102], ["claimed"])
        self.assertEqual(2, won["number"])
        self.assertEqual(2, len(posted))

    def test_a_claim_the_board_never_accepts_is_given_back(self):
        won, posted = self.run_claim([101, 101, 103], [])
        self.assertIsNone(won)
        self.assertIn(("1", "/release claim was not accepted"), posted)


class ParkedTests(unittest.TestCase):
    def test_a_parked_ticket_is_refused_even_when_labelled_ready(self):
        import coord_checks
        issue = {"number": 1, "title": "X", "body": "", "labels": [{"name": "ready"}, {"name": "parked"}]}
        self.assertIn("parked", coord_checks.claim_refusal(issue, set()))


if __name__ == "__main__":
    unittest.main()
