"""Tests for the appendix file: contents rows, page count and the matrix check.

Run: python docs/book/build/test_appendices.py
"""

import io
import os
import re
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import build
import export_presentation
import pages
import renumber
import traceability

SOURCE = """# Appendix A — Requirement Tables

## A.1 Membership

| ID | Requirement |
| --- | --- |
| FR-01 | One |

# Appendix B — Traceability Matrix

| Req | DC | Use case | Design | Artefact | Test |
| --- | --- | --- | --- | --- | --- |
| FR-01 | - | UC-01 | §6.3 | X | Y |
"""


class Appendices(unittest.TestCase):

    def setUp(self):
        self.dir = tempfile.TemporaryDirectory()
        self.path = os.path.join(self.dir.name, "99-appendices.md")
        with io.open(self.path, "w", encoding="utf-8") as handle:
            handle.write(SOURCE)

    def tearDown(self):
        self.dir.cleanup()

    def test_bound_after_the_references(self):
        self.assertEqual(build.CHAPTERS[-2:], ["99-references.md", "99-appendices.md"])

    def test_contents_lists_each_appendix(self):
        table = renumber.build_contents([self.path])
        self.assertIn("| **Appendix A — Requirement Tables** |", table)
        self.assertIn("| **Appendix B — Traceability Matrix** |", table)

    def test_first_appendix_ends_the_references(self):
        titles = pages.chapter_titles(self.dir.name, ["99-appendices.md"])
        self.assertEqual(titles, [("Appendices", "Appendix A — Requirement Tables")])

    def test_front_and_appendix_pages_count_against_the_limit(self):
        out = io.StringIO()
        counts = {"Front": 1, "1": pages.PAGE_LIMIT - 15, "Appendices": 14}
        self.assertEqual(pages.report(counts, [], {}, out), 0)
        counts["Front"] = 2
        self.assertEqual(pages.report(counts, [], {}, io.StringIO()), 1)
        self.assertIn("14", out.getvalue())

    def test_matrix_is_read_from_appendix_b(self):
        self.assertEqual(traceability.doc_table_rows(self.path),
                         [("FR-01", "-", "UC-01", "§6.3", "X", "Y")])


class MatrixTests(unittest.TestCase):

    def test_named_test_is_shown_while_it_is_tagged(self):
        tagged = {"FR-21": ["Alpha", "RecordPaymentAsync_ShouldAddPaymentAndReturnDto"]}
        self.assertEqual(traceability.test_column("FR-21", tagged),
                         "RecordPaymentAsync_ShouldAddPaymentAndReturnDto (+1 more)")

    def test_election_files_keep_only_the_election_requirement(self):
        path = os.path.join("Services", "ElectionFormServiceTests.cs")
        self.assertFalse(traceability.tag_counts("FR-21", path))
        self.assertTrue(traceability.tag_counts("FR-39", path))
        self.assertTrue(traceability.tag_counts("NFR-S5", path))
        self.assertTrue(traceability.tag_counts("FR-21", "FinancialServiceTests.cs"))

    def test_first_test_is_shown_when_the_named_one_is_gone(self):
        self.assertEqual(traceability.test_column("FR-21", {"FR-21": ["Beta", "Alpha"]}),
                         "Alpha (+1 more)")

    def test_printed_matrix_agrees_with_the_tests(self):
        self.assertEqual(traceability.check(), [])


class RequirementPrintout(unittest.TestCase):

    def setUp(self):
        self.text = export_presentation.read(*export_presentation.REQUIREMENTS)
        self.groups = export_presentation.requirement_groups(self.text)

    def test_counts_match_the_catalogue(self):
        fr, nfr, qas = self.groups
        self.assertEqual([len(fr), sum(len(rows) for _, _, rows in fr)], [9, 57])
        self.assertEqual([len(nfr), sum(len(rows) for _, _, rows in nfr)], [8, 37])
        self.assertEqual([len(qas), len(qas[0][2])], [1, 11])

    def test_no_book_reference_reaches_the_printout(self):
        body, _ = export_presentation.catalogue(self.text, "2026-12-31")
        export_presentation.check("catalogue", re.sub(r"<[^>]+>", "", "".join(body)))

    def test_an_appendix_reference_is_caught(self):
        with self.assertRaises(SystemExit):
            export_presentation.check("x", "see Appendix B")


if __name__ == "__main__":
    unittest.main()
