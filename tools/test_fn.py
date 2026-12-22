#!/usr/bin/env python3
"""Unit tests for the pure helpers in tools/fn.py (B513). Standard library only."""
import io
import os
import sys
import tempfile
import unittest
from contextlib import redirect_stdout
from unittest import mock

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fn  # noqa: E402


class FnHelpersTests(unittest.TestCase):
    def test_resolve_uses_given_existing_file_or_src_js(self):
        with tempfile.TemporaryDirectory() as tmp:
            direct = os.path.join(tmp, "plain.txt")
            with open(direct, "w", encoding="utf8") as handle:
                handle.write("x")
            self.assertEqual(fn.resolve(direct), os.path.abspath(direct))
            src = os.path.join(tmp, "sample.js")
            with open(src, "w", encoding="utf8") as handle:
                handle.write("function a() {}\n")
            with mock.patch.object(fn, "SRC", tmp):
                self.assertEqual(fn.resolve("sample"), src)
                self.assertEqual(fn.resolve("sample.js"), src)
                with self.assertRaises(SystemExit) as caught:
                    fn.resolve("missing")
                self.assertIn("no source file 'missing'", str(caught.exception))

    def test_find_matches_returns_declarations_and_expressions_in_file_order(self):
        text = (
            "function foo(a) { return a; }\n"
            "const foo = 1;\n"
            "obj.foo = function() {};\n"
            "let bar = function() {};\n"
            "foo = function() {};\n"
        )
        matches = fn.find_matches(text, "foo")
        self.assertEqual([kind for _start, kind in matches], ["decl", "expr", "expr"])
        self.assertEqual([pos for pos, _kind in matches], sorted(pos for pos, _kind in matches))
        bar = fn.find_matches(text, "bar")
        self.assertEqual([kind for _start, kind in bar], ["expr", "expr"])
        self.assertLess(bar[0][0], bar[1][0])

    def test_skip_string_handles_escapes_quotes_and_newlines(self):
        text = '"a\\"b" x'
        self.assertEqual(fn.skip_string(text, 0), 6)
        self.assertEqual(text[fn.skip_string(text, 0)], " ")
        backtick = "`line1\nline2` x"
        self.assertEqual(fn.skip_string(backtick, 0), backtick.index("` x") + 1)
        self.assertEqual(fn.skip_string("'abc\nxyz", 0), 4)
        self.assertEqual(fn.skip_string("'abc", 0), 4)

    def test_skip_regex_handles_classes_escapes_flags_and_newline(self):
        text = "/ab\\/c/gi rest"
        self.assertEqual(text[fn.skip_regex(text, 0):], " rest")
        text = "/[a/b]c/d rest"
        self.assertEqual(text[fn.skip_regex(text, 0):], " rest")
        self.assertEqual(fn.skip_regex("/abc\nrest", 0), 4)
        self.assertEqual(fn.skip_regex("/abc", 0), 4)

    def test_code_chars_skips_comments_and_literal_bodies_and_tracks_depth(self):
        text = 'a + "x(y)" + /* {c} */ // line\n{\n b\n}'
        items = list(fn.code_chars(text))
        chars = [c for _i, c, _d in items if c not in "\n "]
        self.assertNotIn("(", chars)
        self.assertNotIn("c", chars)
        self.assertEqual(next(d for _i, c, d in items if c == "b"), 1)
        self.assertEqual(next(d for _i, c, d in items if c == "{"), 0)
        self.assertEqual([c for _i, c, _d in items if c in "(){}"], ["{", "}"])

    def test_code_chars_recognises_regex_after_operators_and_keywords(self):
        self.assertEqual([c for _i, c, _d in fn.code_chars("x = /a{1}/g + y") if c == "{"], [])
        self.assertEqual([c for _i, c, _d in fn.code_chars("return /a[)]b/;") if c in "()"], [])
        self.assertIn("(", [c for _i, c, _d in fn.code_chars("f(a)")])

    def test_function_span_stops_at_matching_body_brace(self):
        text = "function f(a){ if(a){ return '}'; } return 1; }\ntail"
        start = text.index("function")
        self.assertEqual(fn.function_span(text, start, "decl"),
                         "function f(a){ if(a){ return '}'; } return 1; }")
        expr = "const x = function(){ return 1; };\nnext"
        start = expr.index("const")
        self.assertEqual(fn.function_span(expr, start, "expr"), "const x = function(){ return 1; };")
        call = "const x = foo(1)\nnext"
        start = call.index("const")
        self.assertEqual(fn.function_span(call, start, "expr"), "const x = foo(1)")

    def test_top_level_positions_exclude_nested_code(self):
        text = "function f(){\n let a=1;\n}\nbar=2;"
        positions = fn.top_level_positions(text)
        self.assertIn(text.index("bar"), positions)
        self.assertNotIn(text.index("let"), positions)
        self.assertIn(text.index("{"), positions)
        self.assertNotIn(text.index("}"), positions)

    def test_clip_cuts_only_lines_over_300_chars(self):
        self.assertEqual(fn.clip("short\n" + "x" * 300), "short\n" + "x" * 300)
        self.assertEqual(fn.clip("x" * 305), "x" * 300 + "…[5 more chars]")
        self.assertEqual(fn.clip("a\n" + "y" * 301 + "\nb"), "a\n" + "y" * 300 + "…[1 more chars]\nb")

    def test_list_names_prints_top_level_rows_sorted_by_line(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = os.path.join(tmp, "names.js")
            with open(path, "w", encoding="utf8") as handle:
                handle.write("const A = 1;\nfunction b(x) {}\nobj.c = function() {};\nlet d = function() {};\n{ function inner() {} }\n")
            out = io.StringIO()
            with redirect_stdout(out):
                fn.list_names(path)
            self.assertEqual(out.getvalue(), "1\tA\tconst\n2\tb\tfunction\n4\td\tassign\n4\td\tconst\n")

    def test_show_main_and_help_on_temporary_source(self):
        with tempfile.TemporaryDirectory() as tmp:
            src = os.path.join(tmp, "demo.js")
            with open(src, "w", encoding="utf8") as handle:
                handle.write("function foo(x) { return x + 1; }\nconst bar = 2;\n")
            out = io.StringIO()
            with redirect_stdout(out), mock.patch.object(fn, "ROOT", tmp):
                fn.show("foo", src)
            self.assertEqual(out.getvalue(), "function foo(x) { return x + 1; }\n")
            out = io.StringIO()
            with redirect_stdout(out):
                self.assertEqual(fn.main(["--list", src]), 0)
            self.assertEqual(out.getvalue(), "1\tfoo\tfunction\n2\tbar\tconst\n")
            with self.assertRaises(SystemExit):
                fn.show("missing", src)
            out = io.StringIO()
            with redirect_stdout(out):
                self.assertEqual(fn.main(["--help"]), 0)
            self.assertIn("Print one function", out.getvalue())
            with self.assertRaises(SystemExit):
                fn.main(["--list"])
            with self.assertRaises(SystemExit):
                fn.main(["a", "b", "c"])


if __name__ == "__main__":
    unittest.main(verbosity=2)
