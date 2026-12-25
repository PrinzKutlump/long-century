"""Run: python3 tools/test_visual_proof.py  (the same checks run in pr_check.py --selftest, which CI runs)."""
import os, sys, unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import visual_proof  # noqa: E402


class VisualProofTest(unittest.TestCase):
    def test_selftest(self):
        self.assertEqual(visual_proof.selftest(), 0)


if __name__ == "__main__":
    unittest.main()
