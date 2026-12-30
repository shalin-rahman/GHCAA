"""Tests for the printed page numbers: Roman before Chapter 1, Arabic after.

Run: python docs/book/build/test_folio_stamp.py
"""

import os
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import folio_stamp

BODY = 6  # first page of the body in these cases


class Label(unittest.TestCase):
    def test_cover_and_title_page_print_nothing(self):
        self.assertEqual([folio_stamp.label(p, BODY) for p in (1, 2)], ["", ""])

    def test_front_matter_is_roman_and_counts_the_unprinted_pages(self):
        self.assertEqual([folio_stamp.label(p, BODY) for p in (3, 4, 5)], ["iii", "iv", "v"])

    def test_body_restarts_at_one(self):
        self.assertEqual([folio_stamp.label(p, BODY) for p in (6, 7, 95)], ["1", "2", "90"])

    def test_roman_subtractive_forms(self):
        self.assertEqual([folio_stamp.roman(n) for n in (9, 14, 19, 40)],
                         ["ix", "xiv", "xix", "xl"])


class Stamp(unittest.TestCase):
    def setUp(self):
        import fitz
        self.fitz = fitz
        handle, self.path = tempfile.mkstemp(suffix=".pdf")
        os.close(handle)
        doc = fitz.open()
        for number in range(1, 8):
            wide = number == 7
            page = doc.new_page(width=842 if wide else 595, height=595 if wide else 842)
            page.insert_text((72, 72), "text of sheet")
        doc[2].insert_link({"kind": fitz.LINK_GOTO, "from": fitz.Rect(72, 60, 200, 80),
                            "page": 5, "to": fitz.Point(0, 0)})
        doc.set_toc([[1, "Chapter 1", 6]])
        doc.save(self.path)
        doc.close()

    def tearDown(self):
        os.remove(self.path)

    def words(self, page):
        return [w for w in page.get_text("words") if w[4] not in ("text", "of", "sheet")]

    def test_each_page_carries_its_label_centred_at_the_foot(self):
        folio_stamp.stamp(self.path, BODY)
        with self.fitz.open(self.path) as doc:
            found = [[w[4] for w in self.words(page)] for page in doc]
            self.assertEqual(found, [[], [], ["iii"], ["iv"], ["v"], ["1"], ["2"]])
            for page in (doc[2], doc[6]):
                x0, y0, x1, y1 = self.words(page)[0][:4]
                self.assertAlmostEqual((x0 + x1) / 2, page.rect.width / 2, delta=1)
                self.assertGreater(y0, page.rect.height - 50)
                self.assertLess(y1, page.rect.height)

    def test_viewer_labels_links_and_outline(self):
        folio_stamp.stamp(self.path, BODY)
        with self.fitz.open(self.path) as doc:
            self.assertEqual([doc[i].get_label() for i in (2, 5, 6)], ["iii", "1", "2"])
            self.assertEqual(doc[2].get_links()[0]["page"], 5)
            self.assertEqual(doc.get_toc(), [[1, "Chapter 1", 6]])


if __name__ == "__main__":
    unittest.main()
