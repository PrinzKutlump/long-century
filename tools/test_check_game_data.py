#!/usr/bin/env python3
"""Tests for tools/check_game_data.py: the real data passes, and each kind of damage is reported."""

import json
import shutil
import tempfile
import unittest
from pathlib import Path

import check_game_data as cgd

REAL = cgd.ROOT / "data" / "game"


class CheckGameDataTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.dir = Path(tmp.name) / "game"
        shutil.copytree(REAL, self.dir)

    def edit(self, file, change):
        path = self.dir / file
        data = json.loads(path.read_text(encoding="utf-8"))
        change(data)
        path.write_text(json.dumps(data), encoding="utf-8")

    def assertReports(self, text):
        errors = cgd.check_dir(self.dir)
        self.assertTrue(any(text in e for e in errors), errors)

    def test_real_data_passes(self):
        self.assertEqual([], cgd.check_dir(REAL))

    def test_bad_json_duplicate_key_and_bare_nan(self):
        for text in ("{bad", '{"a": 1, "a": 2}', '{"a": NaN}'):
            (self.dir / "GOODS.json").write_text(text, encoding="utf-8")
            self.assertReports("GOODS.json")

    def test_missing_extra_and_wrong_kind(self):
        (self.dir / "GOODS.json").unlink()
        self.assertReports("GOODS.json, which is missing")
        (self.dir / "STRAY.json").write_text("{}", encoding="utf-8")
        self.assertReports("STRAY.json: not listed")
        (self.dir / "GK.json").write_text("{}", encoding="utf-8")
        self.assertReports("GK.json: index.json says array")

    def test_broken_ref_and_constant(self):
        self.edit("WORLD.json", lambda w: w["provs"].__setitem__(0, {"$ref": "WORLD_PROVINCES_1/999"}))
        self.assertReports("points to nothing")
        self.edit("constants.json", lambda c: c.pop("DAYS"))
        self.assertReports("the constant DAYS")

    def test_contradicting_provinces_and_nations(self):
        def damage(p):
            p[0].update(o="ZZZ", pop=-1, farm="nothing", adj=["NOPE"])
        self.edit("WORLD_PROVINCES_1.json", damage)
        for text in ("owner ZZZ", "population", "farm nothing", "neighbour NOPE", "does not list it back", "capital LON"):
            self.assertReports(text)

    def test_marker_types_bad_population_and_unlisted_province(self):
        self.edit("GK.json", lambda g: g.__setitem__(0, {"$set": "iron"}))
        self.assertReports("$set must hold a list")
        self.setUp()
        self.edit("WORLD_PROVINCES_1.json", lambda p: p[0].update(pop={"$num": "NaN"}))
        self.assertReports("population")
        self.setUp()
        self.edit("WORLD_PROVINCES_1.json", lambda p: p.append(dict(p[0], id="NEW", adj=[])))
        self.assertReports("not in WORLD.provs")

    def test_map_file_must_agree(self):
        self.edit("WORLD.json", lambda w: w["nats"][0].update(col="#000000"))
        self.assertReports("GBR: col differs")


if __name__ == "__main__":
    unittest.main()
