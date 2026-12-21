#!/usr/bin/env python3
"""OC-T15 (#1726, B479): unittest for tools/check_strings_keys.py on a temporary folder."""
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

SCRIPT = Path(__file__).with_name("check_strings_keys.py")


def run_check(root, *args):
    return subprocess.run(
        [sys.executable, str(SCRIPT), *args],
        cwd=root,
        capture_output=True,
        text=True,
        encoding="utf-8",
    )


class CheckStringsKeysTests(unittest.TestCase):
    def make_tree(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        root = Path(temp.name)
        (root / "godot" / "ui").mkdir(parents=True)
        (root / "godot" / "scripts").mkdir(parents=True)
        (root / "godot" / "scenes").mkdir(parents=True)
        (root / "godot" / "ui" / "strings.csv").write_text(
            "keys,en\nUI_PRESENT,Present\n", encoding="utf-8", newline="\n"
        )
        (root / "godot" / "scripts" / "sample.gd").write_text(
            'var a = "UI_PRESENT"\nvar b = "UI_MISSING"\n', encoding="utf-8", newline="\n"
        )
        (root / "godot" / "scenes" / "sample.tscn").write_text(
            'text = "UI_PRESENT"\n', encoding="utf-8", newline="\n"
        )
        return root

    def test_default_mode_reports_missing_key_and_exits_zero(self):
        root = self.make_tree()
        result = run_check(root)
        self.assertEqual(0, result.returncode)
        self.assertIn("missing keys: 1", result.stdout)
        self.assertIn("UI_MISSING", result.stdout)
        self.assertNotIn("UI_PRESENT", result.stdout)

    def test_strict_mode_exits_one_when_a_key_is_missing(self):
        root = self.make_tree()
        result = run_check(root, "--strict")
        self.assertEqual(1, result.returncode)
        self.assertIn("missing keys: 1", result.stdout)

    def test_strict_mode_exits_zero_when_all_keys_present(self):
        root = self.make_tree()
        (root / "godot" / "scripts" / "sample.gd").write_text(
            'var a = "UI_PRESENT"\n', encoding="utf-8", newline="\n"
        )
        result = run_check(root, "--strict")
        self.assertEqual(0, result.returncode)
        self.assertIn("missing keys: 0", result.stdout)


if __name__ == "__main__":
    unittest.main()
