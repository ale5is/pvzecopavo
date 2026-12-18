#!/usr/bin/env python3
"""Keep the two known unresolved FTRuntime.SwfClip references explicit."""
from pathlib import Path
import csv
import unittest

ROOT = Path(__file__).resolve().parents[1]


class MissingSwfReferenceInventoryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        report = ROOT / "AuditReports/48-missing-swf-reference-audit.csv"
        with report.open(encoding="utf-8", newline="") as stream:
            cls.rows = list(csv.DictReader(stream))

    def test_report_contains_both_exact_missing_clip_references(self):
        self.assertEqual(2, len(self.rows))
        by_guid = {row["missing_guid"]: row for row in self.rows}
        self.assertEqual(
            {
                "86d6e12196d2cea418c30c84446ebf2b",
                "e30b2d486f58dfc4f80a90d78687a533",
            },
            set(by_guid),
        )
        for row in self.rows:
            self.assertEqual("FTRuntime.SwfClip", row["component_type"])
            self.assertEqual("_clip", row["property_path"])
            self.assertEqual("missing-object-reference", row["issue"])

    def test_each_reported_reference_is_still_present_but_has_no_asset_meta(self):
        for row in self.rows:
            with self.subTest(guid=row["missing_guid"]):
                source = ROOT / row["asset_path"]
                self.assertTrue(source.is_file())
                self.assertIn(row["missing_guid"], source.read_text(encoding="utf-8"))
                for search_root in (ROOT / "Assets", ROOT / "Packages"):
                    for metadata in search_root.rglob("*.meta"):
                        self.assertNotIn(row["missing_guid"], metadata.read_text(encoding="utf-8", errors="ignore"))

    def test_disposition_does_not_invent_a_substitute(self):
        self.assertTrue(all("substitute" in row["disposition"].lower() for row in self.rows))


if __name__ == "__main__":
    unittest.main()
