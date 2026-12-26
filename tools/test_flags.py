#!/usr/bin/env python3
"""Checks the four redrawn flags: Texas, Chile, Sardinia and Brazil."""
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

FLAGS = Path(__file__).resolve().parent.parent / "godot" / "art" / "flags"
DRAWN = ("TEX.svg", "CHL.svg", "SAR.svg", "BRA.svg")


def shape(path):
    """The SVG tree with colours removed, so only the drawing is compared."""
    root = ET.parse(path).getroot()
    elements = tuple(
        (element.tag, tuple(sorted((key, value) for key, value in element.attrib.items() if key != "fill")))
        for element in root.iter()
    )
    return (root.tag, root.attrib.get("viewBox"), elements)


class FlagTests(unittest.TestCase):
    def test_viewbox(self):
        for name in DRAWN:
            root = ET.parse(FLAGS / name).getroot()
            self.assertEqual(root.attrib.get("viewBox"), "0 0 30 20", name)

    def test_texas_and_chile_stars(self):
        for name in ("TEX.svg", "CHL.svg"):
            root = ET.parse(FLAGS / name).getroot()
            tags = [element.tag.rsplit("}", 1)[-1] for element in root.iter()]
            self.assertNotIn("circle", tags, name)
            points = [
                len(element.attrib.get("points", "").split())
                for element in root.iter()
                if element.tag.rsplit("}", 1)[-1] == "polygon"
            ]
            self.assertIn(10, points, name)

    def test_no_other_flag_has_the_same_bytes(self):
        flags = {path.name: path.read_bytes() for path in FLAGS.glob("*.svg")}
        for name in DRAWN:
            same = [other for other, data in flags.items() if data == flags[name]]
            self.assertEqual(same, [name], name)

    def test_sardinia_is_not_swiss_or_danish(self):
        sardinia = shape(FLAGS / "SAR.svg")
        self.assertNotEqual(sardinia, shape(FLAGS / "SWI.svg"))
        self.assertNotEqual(sardinia, shape(FLAGS / "DEN.svg"))


if __name__ == "__main__":
    unittest.main()
