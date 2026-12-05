"""Offline fixture checks for populated and absent CI trend series."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

SCRIPT = Path(__file__).with_name("build.py")
SPEC = importlib.util.spec_from_file_location("trend_build", SCRIPT)
TREND = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TREND)

RUN = {"databaseId": 123, "createdAt": "2026-12-01T07:00:00Z", "headSha": "abc1234",
       "url": "https://example.invalid/run/123", "event": "schedule"}
FIXTURES = {
    ("night.yml", "bench.json"): {"monthMs": 14.5, "saveBytes": 1200},
    ("weak-machine.yml", "metrics.json"): {"monthMs": 29.0, "frameMs": 18.0,
                                               "monthSamples": 120, "frameSamples": 50},
    ("arm-parity.yml", "map.json"): {"frameMedianMs": 7.0, "samples": 60},
    ("crash-bisect.yml", "bisect.json"): [{"seed": 7, "error": "fixture crash"}],
    ("flaky-tests.yml", "retries.json"): {"test_example.js": ["fail", "pass", "pass"]},
}


def fixture_gh(*args):
    if args[:2] == ("run", "list"):
        workflow = args[args.index("--workflow") + 1]
        return type("Result", (), {"returncode": 0, "stdout": json.dumps([dict(RUN, workflow=workflow)])})()
    if args[:2] == ("run", "download"):
        artifact = args[args.index("-n") + 1]
        destination = Path(args[args.index("-D") + 1])
        fixture = next(value for (workflow, file), value in FIXTURES.items()
                       if TREND.SOURCES[[source[0] for source in TREND.SOURCES].index(workflow)][1] == artifact)
        filename = next(file for (_, file), value in FIXTURES.items() if value is fixture)
        (destination / filename).write_text(json.dumps(fixture))
        return type("Result", (), {"returncode": 0, "stdout": ""})()
    raise AssertionError(args)


class TrendBuildTest(unittest.TestCase):
    def setUp(self):
        TREND.runs.cache_clear()

    def tearDown(self):
        TREND.runs.cache_clear()

    def test_populated_fixture_has_all_five_series_and_metadata(self):
        with patch.object(TREND, "gh", side_effect=fixture_gh):
            records = list(TREND.rows())
        self.assertEqual({"month", "frame", "save", "crash", "flaky"},
                         {record["metric"] for record in records})
        for record in records:
            self.assertEqual(RUN["databaseId"], record["databaseId"])
            self.assertEqual(RUN["headSha"], record["headSha"])
            self.assertEqual(RUN["url"], record["url"])
            self.assertTrue(record["runner"])
            self.assertIsNotNone(record["samples"])

    def test_missing_series_is_explicit(self):
        for metric in TREND.METRICS:
            self.assertIn("No results available", TREND.chart(metric, []))

    def test_page_renders_five_fixture_charts(self):
        with patch.object(TREND, "gh", side_effect=fixture_gh), tempfile.TemporaryDirectory() as temp:
            TREND.build(temp)
            page = (Path(temp) / "index.html").read_text()
            data = json.loads((Path(temp) / "data.json").read_text())
        self.assertEqual(5, page.count("<section>"))
        self.assertEqual(7, len(data))
        self.assertEqual(2, sum(record["metric"] == "month" for record in data))


if __name__ == "__main__":
    unittest.main()
