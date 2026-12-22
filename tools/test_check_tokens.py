#!/usr/bin/env python3
"""Unit tests for the pure helpers of tools/check_tokens.py."""

import contextlib
import io
import tempfile
import unittest
from pathlib import Path

import check_tokens as ct


class CheckTokensTests(unittest.TestCase):
    DAY = {
        "paper": "#111111", "glass": "#222222", "ink": "#333333", "gold": "#aaaaaa",
        "brass-deep": "#bbbbbb", "crimson": "#cccccc", "sea": "#dddddd", "good": "#eeeeee",
        "muted": "#ffffff", "on-gold": "#000000",
    }
    NIGHT = {
        "paper": "#eeeeee", "glass": "#dddddd", "ink": "#cccccc", "gold": "#bbbbbb",
        "brass-deep": "#aaaaaa", "crimson": "#999999", "sea": "#888888", "good": "#777777",
        "muted": "#666666", "on-gold": "#555555",
    }
    GUIDE = (
        "| name | token | light | dark |\n"
        "|---|---|---|---|\n"
        "| Paper | `--paper` | #111111 | #eeeeee |\n"
        "| Ink | `--ink` | #333333 | #cccccc |\n"
        "| Gold | `--gold` | #aaaaaa #bbbbbb | #bbbbbb |\n"
        "| Crimson | `--crimson` | #cccccc | #999999 |\n"
        "| Sea | `--sea` | #dddddd | #888888 |\n"
    )

    def setUp(self):
        self._saved = (ct.TOKENS, ct.GUIDE, list(ct.errors))
        ct.errors = []

    def tearDown(self):
        ct.TOKENS, ct.GUIDE, ct.errors = self._saved

    def tokens(self, day=None, night=None):
        def body(values):
            return "".join(f"--lc-{name}: {value};" for name, value in values.items())

        return f":root {{ {body(day or self.DAY)} }}\nhtml[data-theme=\"dark\"]:root {{ {body(night or self.NIGHT)} }}\n"

    def test_block_parses_declarations_and_records_missing_selector(self):
        text = ":root { --lc-paper: #fff; --lc-sea: #000; --lc-paper: #eee; }\n" \
            "html[data-theme=\"dark\"]:root { --lc-paper: #111; }"
        self.assertEqual({"paper": "#eee", "sea": "#000"}, ct.block(text, ":root"))
        self.assertEqual({"paper": "#111"}, ct.block(text, 'html[data-theme="dark"]:root'))
        self.assertEqual([], ct.errors)
        self.assertEqual({}, ct.block(text, "missing"))
        self.assertEqual(["no block for missing"], ct.errors)

    def test_hex_pattern_accepts_valid_lengths_and_rejects_malformed(self):
        for value in ["#fff", "#abcd", "#123456", "#ABCDEF12"]:
            self.assertIsNotNone(ct.HEX_OK.match(value), value)
        for value in ["#", "#ff", "#fffff", "#1234567", "#ggg", "123456", "#123456789"]:
            self.assertIsNone(ct.HEX_OK.match(value), value)

    def test_main_passes_tokens_and_guide_comparison(self):
        with tempfile.TemporaryDirectory() as tmp:
            tokens = Path(tmp) / "tokens.css"
            guide = Path(tmp) / "guide.md"
            tokens.write_text("/* --lc-fake: #zzz; */\n" + self.tokens(), encoding="utf-8")
            guide.write_text(self.GUIDE, encoding="utf-8")
            ct.TOKENS, ct.GUIDE = str(tokens), str(guide)
            out = io.StringIO()
            with contextlib.redirect_stdout(out):
                code = ct.main()
            self.assertEqual(0, code)
            self.assertEqual(
                "tokens.css: 10 Day and 10 Night declarations\n"
                "required names checked in both blocks: paper, glass, ink, gold, brass-deep, crimson, sea, good, muted, on-gold\n"
                "hex values checked for format: 20\n"
                "Day/Night hex values compared with ART_STYLE_GUIDE.md: 11\n"
                "PASS\n",
                out.getvalue(),
            )

    def test_main_reports_missing_names_malformed_hex_and_guide_mismatch(self):
        with tempfile.TemporaryDirectory() as tmp:
            tokens = Path(tmp) / "tokens.css"
            guide = Path(tmp) / "guide.md"
            day = dict(self.DAY)
            day.pop("glass")
            day["paper"] = "#12"
            night = dict(self.NIGHT)
            night.pop("glass")
            night["ink"] = "#wrong"
            tokens.write_text(self.tokens(day, night), encoding="utf-8")
            guide.write_text(self.GUIDE.replace("#111111", "#123456"), encoding="utf-8")
            ct.TOKENS, ct.GUIDE = str(tokens), str(guide)
            out = io.StringIO()
            with contextlib.redirect_stdout(out):
                code = ct.main()
            self.assertEqual(1, code)
            text = out.getvalue()
            self.assertTrue(text.startswith("tokens.css: 9 Day and 9 Night declarations\n"), text)
            self.assertIn("\nFAIL\n", text)
            self.assertIn(" - Day block lacks --lc-glass", text)
            self.assertIn(" - Night block lacks --lc-glass", text)
            self.assertIn(" - Day --lc-paper: malformed hex #12", text)
            self.assertIn(" - Night --lc-ink: malformed hex #wrong", text)
            self.assertIn(" - Day --lc-paper is #12, guide says #123456", text)
            self.assertIn(" - Night --lc-ink is #wrong, guide says #cccccc", text)


if __name__ == "__main__":
    unittest.main()
