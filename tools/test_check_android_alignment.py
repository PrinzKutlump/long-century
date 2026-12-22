#!/usr/bin/env python3
"""Unit tests for tools/check_android_alignment.py with mocked tools and temp files."""

import contextlib
import io
import json
import subprocess
import tempfile
import unittest
from pathlib import Path
from unittest import mock
from zipfile import ZipFile

import check_android_alignment as mod


def load_line(offset="0x0", address="0x0", alignment="0x4000"):
    return (
        f"  LOAD           {offset} {address} 0x0 "
        f"0x1000 0x1000 R E {alignment}\n"
    )


class CheckAndroidAlignmentTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)

    def make_zip(self, name, members):
        path = self.root / name
        with ZipFile(path, "w") as archive:
            for member_name, data in members.items():
                archive.writestr(member_name, data)
        return path

    def capture(self, func, *args):
        out, err = io.StringIO(), io.StringIO()
        with contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
            result = func(*args)
        return result, out.getvalue(), err.getvalue()

    def test_check_elf_accepts_aligned_load_segments_and_builds_readelf_command(self):
        headers = "Program Headers:\n" + load_line("0x1000", "0x5000") + load_line("0x0", "0x20000")
        with mock.patch.object(mod.subprocess, "check_output", return_value=headers) as output:
            self.assertIsNone(mod.check_elf("/tmp/library.so"))
        output.assert_called_once_with(
            ["readelf", "--program-headers", "--wide", "/tmp/library.so"], text=True
        )

    def test_check_elf_rejects_missing_load_segments_and_bad_alignment(self):
        cases = [
            ("no load", "  PHDR 0x0 0x0 0x0 0x10 0x10 R 0x8\n", "ELF has no LOAD segments"),
            ("small alignment", load_line(alignment="0x1000"),
             "LOAD segment at 0x0 has alignment 0x1000"),
            ("non power alignment", load_line(alignment="0x6000"),
             "LOAD segment at 0x0 has alignment 0x6000"),
        ]
        for name, headers, pattern in cases:
            with self.subTest(name):
                with mock.patch.object(mod.subprocess, "check_output", return_value=headers):
                    with self.assertRaisesRegex(ValueError, pattern):
                        mod.check_elf("/tmp/library.so")

    def test_check_elf_rejects_non_congruent_load_segment(self):
        headers = load_line("0x1000", "0x0", "0x4000")
        with mock.patch.object(mod.subprocess, "check_output", return_value=headers):
            with self.assertRaisesRegex(
                ValueError, "LOAD segment at 0x1000 is not congruent with address 0x0"
            ):
                mod.check_elf("/tmp/library.so")

    def test_check_artifact_apk_passes_and_counts_only_shared_libraries(self):
        apk = self.make_zip("app.apk", {
            "lib/arm64-v8a/libone.so": b"one",
            "lib/armeabi-v7a/libtwo.so": b"two",
            "AndroidManifest.xml": b"xml",
            "assets/readme.txt": b"text",
        })
        run = mock.Mock(returncode=0)
        with mock.patch.object(mod, "check_elf") as check_elf, \
                mock.patch.object(mod.subprocess, "run", return_value=run) as run_mock:
            result, out, err = self.capture(mod.check_artifact, apk, "zipalign", "bundletool.jar")
        self.assertTrue(result)
        self.assertEqual(
            f"{apk}: 16 KiB alignment checks passed (2 native libraries)\n", out
        )
        self.assertEqual("", err)
        self.assertEqual(2, check_elf.call_count)
        self.assertEqual(["library.so", "library.so"], [c.args[0].name for c in check_elf.call_args_list])
        run_mock.assert_called_once_with(["zipalign", "-c", "-P", "16", "4", apk])

    def test_check_artifact_apk_reports_elf_and_zipalign_failures(self):
        apk = self.make_zip("bad.apk", {
            "lib/arm64-v8a/libone.so": b"one",
            "lib/armeabi-v7a/libtwo.so": b"two",
        })
        run = mock.Mock(returncode=1)
        side_effect = [ValueError("bad alignment"), subprocess.CalledProcessError(2, "readelf")]
        with mock.patch.object(mod, "check_elf", side_effect=side_effect), \
                mock.patch.object(mod.subprocess, "run", return_value=run):
            result, out, err = self.capture(mod.check_artifact, apk, "zipalign", "bundletool.jar")
        self.assertFalse(result)
        self.assertEqual("", out)
        lines = err.splitlines()
        self.assertEqual(f"{apk}:lib/arm64-v8a/libone.so: bad alignment", lines[0])
        self.assertIn(f"{apk}:lib/armeabi-v7a/libtwo.so: Command 'readelf'", lines[1])
        self.assertIn("returned non-zero exit status 2.", lines[1])
        self.assertEqual(
            f"{apk}: zipalign failed; use zipalign -c -P 16 -v 4 to show offsets", lines[2]
        )

    def test_check_artifact_aab_checks_bundle_config_and_pages_alignment(self):
        aab = self.make_zip("app.aab", {"base/lib/arm64-v8a/libone.so": b"one"})
        good = {"optimizations": {"uncompressNativeLibraries": {"alignment": "PAGE_ALIGNMENT_16K"}}}
        with mock.patch.object(mod, "check_elf"), \
                mock.patch.object(mod.subprocess, "check_output", return_value=json.dumps(good)) as config, \
                mock.patch.object(mod.subprocess, "run") as run:
            result, out, err = self.capture(mod.check_artifact, aab, "zipalign", "bundletool.jar")
        self.assertTrue(result)
        self.assertEqual(f"{aab}: 16 KiB alignment checks passed (1 native libraries)\n", out)
        self.assertEqual("", err)
        config.assert_called_once_with(
            ["java", "-jar", "bundletool.jar", "dump", "config", f"--bundle={aab}"], text=True
        )
        run.assert_not_called()
        for config_text in (json.dumps({"optimizations": {}}), "{}"):
            with self.subTest(config=config_text):
                with mock.patch.object(mod, "check_elf"), \
                        mock.patch.object(mod.subprocess, "check_output", return_value=config_text):
                    result, out, err = self.capture(
                        mod.check_artifact, aab, "zipalign", "bundletool.jar"
                    )
                self.assertFalse(result)
                self.assertEqual("", out)
                self.assertEqual(
                    f"{aab}: bundle config does not request PAGE_ALIGNMENT_16K\n", err
                )
        empty = self.make_zip("empty.aab", {"base/assets/readme.txt": b"text"})
        with mock.patch.object(mod, "check_elf"), \
                mock.patch.object(mod.subprocess, "check_output") as config, \
                mock.patch.object(mod.subprocess, "run") as run:
            result, out, err = self.capture(mod.check_artifact, empty, "zipalign", "bundletool.jar")
        self.assertTrue(result)
        self.assertEqual(f"{empty}: 16 KiB alignment checks passed (0 native libraries)\n", out)
        self.assertEqual("", err)
        config.assert_not_called()
        run.assert_not_called()


if __name__ == "__main__":
    unittest.main()
