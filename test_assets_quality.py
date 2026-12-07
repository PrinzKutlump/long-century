#!/usr/bin/env python3
"""Focused tests for the asset quality parser and quick-tier manifest policy."""
import ast
import hashlib
import json
import os
import shutil
import struct
import subprocess
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

ROOT = Path(__file__).resolve().parent
TREE = ast.parse((ROOT / "tools/assets_check.py").read_text(encoding="utf-8"))
selected = [node for node in TREE.body if isinstance(node, ast.FunctionDef)
            and node.name in {"webp_info", "audio_info"}]
namespace = {"struct": struct, "subprocess": subprocess, "json": json,
             "os": os, "ValueError": ValueError}
exec(compile(ast.Module(body=selected, type_ignores=[]), "assets_check.py", "exec"), namespace)


def chunk(name, body):
    return name + struct.pack("<I", len(body)) + body + (b"\0" if len(body) & 1 else b"")


def webp_vp8l(width, height):
    bits = (width - 1) | ((height - 1) << 14)
    body = b"\x2f" + bits.to_bytes(4, "little")
    payload = b"WEBP" + chunk(b"VP8L", body)
    return b"RIFF" + struct.pack("<I", len(payload)) + payload


def webp_vp8(width, height):
    body = b"\0\0\0\x9d\x01\x2a" + struct.pack("<HH", width, height)
    payload = b"WEBP" + chunk(b"VP8 ", body)
    return b"RIFF" + struct.pack("<I", len(payload)) + payload


class AssetQualityTests(unittest.TestCase):
    def test_webp_dimensions_and_lossless_mode_come_from_container(self):
        self.assertEqual(namespace["webp_info"](webp_vp8l(768, 1024)),
                         (768, 1024, True))

    def test_lossy_webp_dimensions_and_mode_come_from_frame(self):
        self.assertEqual(namespace["webp_info"](webp_vp8(1600, 900)),
                         (1600, 900, False))

    def test_rejects_truncated_webp(self):
        with self.assertRaisesRegex(ValueError, "not a WebP"):
            namespace["webp_info"](b"invalid")

    def test_audio_fields_are_read_from_probe_and_average_size(self):
        with tempfile.NamedTemporaryFile() as media:
            media.write(b"x" * 100000)
            media.flush()
            output = json.dumps({"streams": [{"codec_type": "audio", "codec_name": "opus", "channels": 2,
                "sample_rate": "48000", "duration": "5"}], "format": {"tags": {}}})
            with patch.object(subprocess, "run", return_value=type("R", (), {"stdout": output})()):
                info = namespace["audio_info"](media.name)
            self.assertEqual((info["channels"], info["rate"]), (2, 48000))
            self.assertEqual(info["bitrate"], 160000)

    def test_manifest_exempts_three_style_samples_and_sets_single_policy(self):
        manifest = json.loads((ROOT / "docs/assets.json").read_text(encoding="utf-8"))
        samples = [item for item in manifest["items"] if item.get("style_sample")]
        self.assertEqual(len(samples), 3)
        rules = manifest["quality_rules"]
        self.assertEqual(rules["pictures"]["minimum_lossy_quality"], 90)
        self.assertEqual(rules["music"]["minimum_stems"], 3)

    def test_registered_picture_cannot_skip_checks_by_omitting_picture_kind(self):
        with tempfile.TemporaryDirectory() as directory:
            repo = Path(directory)
            (repo / "tools").mkdir()
            (repo / "assets").mkdir()
            (repo / "docs").mkdir()
            shutil.copyfile(ROOT / "tools/assets_check.py", repo / "tools/assets_check.py")
            image = webp_vp8(80, 45)
            (repo / "assets/small.webp").write_bytes(image)
            manifest = json.loads((ROOT / "docs/assets.json").read_text(encoding="utf-8"))
            manifest["items"] = [{
                "path": "assets/small.webp",
                "license": "original",
                "asset_class": "event",
                "webp_quality": 92,
                "sha256": hashlib.sha256(image).hexdigest(),
            }]
            (repo / "docs/assets.json").write_text(json.dumps(manifest), encoding="utf-8")
            result = subprocess.run(
                ["python3", "tools/assets_check.py"], cwd=repo, capture_output=True, text=True,
            )
            self.assertEqual(result.returncode, 1)
            self.assertIn("assets/small.webp: 80x45 below minimum", result.stdout)

    def test_quick_checker_accepts_current_manifest(self):
        result = subprocess.run(["python3", "tools/assets_check.py"], cwd=ROOT,
                                capture_output=True, text=True)
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)


if __name__ == "__main__":
    unittest.main()
