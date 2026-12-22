#!/usr/bin/env python3
"""Tests for tools/format_world.py (B513). Standard library only."""
import tempfile
import unittest
from pathlib import Path

import format_world as fw


class JsTests(unittest.TestCase):
    def test_scalars(self):
        self.assertEqual("null", fw.js(None))
        self.assertEqual("true", fw.js(True))
        self.assertEqual("123", fw.js(123))
        self.assertEqual("1.5", fw.js(1.5))

    def test_containers_use_spaced_separators_and_keep_order(self):
        value = {"b": [1, True, None], "a": []}
        self.assertEqual('{"b": [1, true, null], "a": []}', fw.js(value))
        self.assertEqual("{}", fw.js({}))
        self.assertEqual("[]", fw.js([]))

    def test_non_ascii_is_escaped(self):
        self.assertEqual('"caf\\u00e9"', fw.js("caf\u00e9"))
        self.assertEqual('{"\\u00e9": "caf\\u00e9"}', fw.js({"\u00e9": "caf\u00e9"}))

    def test_quotes_and_backslashes_are_json_escaped(self):
        self.assertEqual('"a\\"b\\\\c"', fw.js('a"b\\c'))


class RenderTests(unittest.TestCase):
    def test_short_scalar_uses_prefix_and_suffix(self):
        self.assertEqual([' "k": "hi",'], fw.render("hi", indent=" ", prefix='"k": ', suffix=","))
        self.assertEqual([' "n": 123,'], fw.render(123, indent=" ", prefix='"n": ', suffix=","))

    def test_short_containers_use_json_layout(self):
        self.assertEqual(['"root": {"a": [1, 2]},'], fw.render({"a": [1, 2]}, prefix='"root": ', suffix=","))
        self.assertEqual(["{}"], fw.render({}))
        self.assertEqual(["[]"], fw.render([]))

    def test_string_boundary_at_280_characters(self):
        text = "a" * 278
        self.assertEqual(['"' + text + '"'], fw.render(text))
        longer = fw.render("a" * 279)
        self.assertEqual(['"' + "a" * 178 + '" +', '  "' + "a" * 101 + '"'], longer)

    def test_long_string_splits_at_180_json_characters_with_prefix_and_suffix(self):
        lines = fw.render("a" * 300, indent=" ", prefix='"k": ', suffix=",")
        self.assertEqual(
            [
                ' "k": "' + "a" * 178 + '" +',
                '   "' + "a" * 122 + '",',
            ],
            lines,
        )

    def test_long_string_splitting_counts_json_escapes(self):
        lines = fw.render("\u00e9" * 50)
        self.assertEqual(['"' + "\\u00e9" * 29 + '" +', '  "' + "\\u00e9" * 21 + '"'], lines)

    def test_long_list_wraps_one_item_per_line(self):
        lines = fw.render(["x" * 10] * 25)
        expected = ["["]
        expected += [' "' + "x" * 10 + '",'] * 24
        expected += [' "' + "x" * 10 + '"', "]"]
        self.assertEqual(expected, lines)

    def test_long_dict_wraps_one_item_per_line_in_order(self):
        value = {f"k{i}": i for i in range(60)}
        lines = fw.render(value)
        expected = ["{"]
        for index, (key, item) in enumerate(value.items()):
            comma = "," if index < len(value) - 1 else ""
            expected.append(f' "{key}": {item}{comma}')
        expected.append("}")
        self.assertEqual(expected, lines)

    def test_long_dict_value_stays_indented_under_its_key(self):
        lines = fw.render({"a": "a" * 300})
        self.assertEqual(
            [
                "{",
                ' "a": "' + "a" * 178 + '" +',
                '   "' + "a" * 122 + '"',
                "}",
            ],
            lines,
        )


class WriteModuleTests(unittest.TestCase):
    def test_writes_utf8_with_trailing_newline(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "mod.js"
            fw.write_module(path, ["const a = 1;", 'const b = "\u00e9";'])
            self.assertEqual('const a = 1;\nconst b = "\u00e9";\n', path.read_text(encoding="utf-8"))

    def test_accepts_600_lines_and_300_char_line(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "mod.js"
            lines = ["x" * 300] + ["y"] * 599
            fw.write_module(path, lines)
            self.assertEqual("\n".join(lines) + "\n", path.read_text(encoding="utf-8"))

    def test_rejects_more_than_600_lines_without_writing(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "mod.js"
            with self.assertRaisesRegex(ValueError, "mod.js exceeds the engine source limits"):
                fw.write_module(path, ["x"] * 601)
            self.assertFalse(path.exists())

    def test_rejects_line_over_300_chars_without_writing(self):
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "mod.js"
            with self.assertRaisesRegex(ValueError, "mod.js exceeds the engine source limits"):
                fw.write_module(path, ["x" * 301])
            self.assertFalse(path.exists())


if __name__ == "__main__":
    unittest.main()
