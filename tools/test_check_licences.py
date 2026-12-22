#!/usr/bin/env python3
"""Unit tests for the pure helpers of tools/check_licences.py."""

import tempfile
import unittest
from pathlib import Path

import check_licences as cl


class PatternHelpersTests(unittest.TestCase):
    def test_expand_braces_expands_lists_and_inner_groups_recursively(self):
        self.assertEqual(["assets/a.svg"], cl.expand_braces("assets/a.svg"))
        self.assertEqual(["assets/a.svg", "assets/b.svg"], cl.expand_braces("assets/{a,b}.svg"))
        self.assertEqual(
            ["x/a.png", "x/b/c.png", "x/a.png", "x/b/d.png"],
            cl.expand_braces("x/{a,b/{c,d}}.png"),
        )
        self.assertEqual(["{}"], cl.expand_braces("{}"))
        self.assertEqual(["a-b"], cl.expand_braces("a-b"))

    def test_manifest_patterns_uses_tokens_and_inherits_the_last_directory(self):
        cell = "`assets/a.webp`, `b.webp` and `sub/c.png` `d.png` `x/{e,f}.svg`"
        self.assertEqual(
            [
                "assets/a.webp",
                "assets/b.webp",
                "sub/c.png",
                "sub/d.png",
                "x/e.svg",
                "x/f.svg",
            ],
            cl.manifest_patterns(cell),
        )
        self.assertEqual([], cl.manifest_patterns("no code tokens here"))
        self.assertEqual(["root.png", "root.png"], cl.manifest_patterns("`root.png` `root.png`"))

    def test_manifest_rows_reads_header_separator_and_rows(self):
        text = (
            "# Assets\n\n"
            "| Asset files | Source / tool | Licence | Author |\n"
            "|:---|---|---|---:|\n"
            "| `assets/a.png` | tool | CC0 | me |\n"
            "| `assets/b.png` | tool | PD | you |\n"
            "after table\n"
            "| ignored | row |\n"
        )
        rows, problems = cl.manifest_rows(text)
        self.assertEqual([], problems)
        self.assertEqual(
            [(5, ["`assets/a.png`", "tool", "CC0", "me"]), (6, ["`assets/b.png`", "tool", "PD", "you"])],
            rows,
        )

    def test_manifest_rows_reports_missing_header_separator_and_rows(self):
        self.assertEqual(
            ([], ["docs/ASSETS.md: licence manifest table header not found"]),
            cl.manifest_rows("no table"),
        )
        missing_sep = "| Asset files | Source / tool | Licence | Author |\n| `assets/a` | t | CC0 | me |\n"
        rows, problems = cl.manifest_rows(missing_sep)
        self.assertEqual([], rows)
        self.assertEqual(
            [
                "docs/ASSETS.md:2: manifest table separator missing",
                "docs/ASSETS.md:1: manifest has no rows",
            ],
            problems,
        )
        no_rows = "| Asset files | Source / tool | Licence | Author |\n|---|---|---|---|\n"
        self.assertEqual(
            ([], ["docs/ASSETS.md:1: manifest has no rows"]),
            cl.manifest_rows(no_rows),
        )


class FileCheckTests(unittest.TestCase):
    GOOD = (
        "# Assets\n\n## Licence manifest\n\n"
        "| Asset files | Source / tool | Licence | Author |\n"
        "|---|---|---|---|\n"
        "| `assets/*.png` | tool | CC0 | author |\n"
    )

    def make_root(self, tmp):
        root = Path(tmp)
        (root / "docs").mkdir()
        (root / "assets").mkdir()
        (root / "assets" / "a.png").write_bytes(b"x")
        (root / "docs" / "ASSETS.md").write_text(self.GOOD, encoding="utf-8")
        return root

    def test_expand_path_and_covered_files_use_temp_tree(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            for rel in [
                "assets/a.png", "assets/sub/b.png", "assets/README.md", "assets/.gitkeep",
                "public/fonts/f.ttf", "public/icon.svg", "other/c.txt", "data/geo/z.json",
                "godot/art/flags/f.svg", "godot/audio/s.wav",
            ]:
                path = root / rel
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_bytes(b"x")
            (root / "assets" / "folder.png").mkdir()
            self.assertEqual({"assets/a.png"}, cl.expand_path(root, "assets/*.png"))
            self.assertEqual({"assets/a.png", "assets/sub/b.png"}, cl.expand_path(root, "assets/**/*.png"))
            self.assertEqual(
                {
                    "assets/a.png", "assets/sub/b.png", "public/fonts/f.ttf", "public/icon.svg",
                    "data/geo/z.json", "godot/art/flags/f.svg", "godot/audio/s.wav",
                },
                cl.covered_files(root),
            )

    def test_check_accepts_good_manifest_and_reports_problems(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = self.make_root(tmp)
            self.assertEqual([], cl.check(root))

            (root / "assets" / "extra.jpg").write_bytes(b"x")
            self.assertEqual(
                ["assets/extra.jpg: shipped asset has no licence line in docs/ASSETS.md"],
                cl.check(root),
            )

            bad = self.GOOD + "| `assets/extra.jpg` |  | no-licence |  |\n"
            (root / "docs" / "ASSETS.md").write_text(bad, encoding="utf-8")
            self.assertEqual(
                [
                    "docs/ASSETS.md:8: missing source / tool line",
                    "docs/ASSETS.md:8: missing author line",
                    "docs/ASSETS.md:8: licence 'no-licence' has no allowed licence kind",
                ],
                cl.check(root),
            )

            malformed = (
                "| Asset files | Source / tool | Licence | Author |\n|---|---|---|---|\n"
                "| `assets/a.png` | tool | CC0 |\n"
                "| | tool | CC0 | author |\n"
            )
            (root / "docs" / "ASSETS.md").write_text(malformed, encoding="utf-8")
            self.assertEqual(
                [
                    "docs/ASSETS.md:3: expected 4 columns, found 3",
                    "docs/ASSETS.md:4: no asset file named",
                    "assets/a.png: shipped asset has no licence line in docs/ASSETS.md",
                    "assets/extra.jpg: shipped asset has no licence line in docs/ASSETS.md",
                ],
                cl.check(root),
            )

    def test_check_reports_missing_manifest_file(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            self.assertEqual(
                [f"{root / 'docs' / 'ASSETS.md'}: missing"],
                cl.check(root),
            )

    def test_selftest_and_main_selftest_exit_zero(self):
        self.assertEqual(0, cl.selftest())
        self.assertEqual(0, cl.main(["--selftest"]))


if __name__ == "__main__":
    unittest.main()
