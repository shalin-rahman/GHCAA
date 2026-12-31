"""Checks for the cover, the title page and the front sections, in both the HTML and the Word output.

    python docs/book/build/test_front_pages.py
"""

import os
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import build

FRONT = """![Logo](figures/iit-logo-grey.png)

Institute

# The Book

## Its subtitle

---

A longer title

By

---

## Signature Page

**PROJECT:** A longer title

---

## Abstract

Text.

# PART I — CONTEXT

# Chapter 1 — Introduction

## 1.1 Background

Body text.

---
""".splitlines(True)


def html():
    renderer = build.Renderer()
    renderer.render(build.parse_blocks(FRONT))
    return "\n".join(renderer.out)


class HtmlTests(unittest.TestCase):
    def test_the_blocks_split_at_the_first_two_rules(self):
        cover, title, rest = build.split_opening(build.parse_blocks(FRONT))
        self.assertEqual([k for k, _ in cover], ["p", "p", "h", "h"])
        self.assertEqual(title, [("p", "A longer title"), ("p", "By")])
        self.assertEqual(rest[0], ("h", (2, "Signature Page")))

    def test_cover_and_title_page_are_sections_of_their_own(self):
        out = html()
        self.assertEqual(out.count('<section class="cover">'), 1)
        self.assertEqual(out.count('<section class="title-page">'), 1)
        cover = out[out.index('class="cover"'):out.index('class="title-page"')]
        self.assertIn("<img", cover)
        self.assertIn('<h1 class="title">The Book</h1>', cover)
        self.assertIn('<div class="subtitle">Its subtitle</div>', cover)

    def test_every_front_section_is_wrapped_and_closed_before_the_body(self):
        out = html()
        self.assertEqual(out.count('<section class="front"'), 2)
        self.assertEqual(out.count("<section"), out.count("</section>"))
        self.assertLess(out.rindex("</section>"), out.index("PART I"))

    def test_rules_print_in_the_body_only(self):
        out = html()
        self.assertEqual(out.count("<hr"), 1)
        self.assertGreater(out.index("<hr"), out.index("Body text"))


class WordTests(unittest.TestCase):
    def setUp(self):
        import export_docx
        self.doc = export_docx.new_document()
        builder = export_docx.DocxBuilder(self.doc, tempfile.gettempdir())
        builder.render(build.parse_blocks(FRONT))

    def numbering(self, section):
        from docx.oxml.ns import qn
        node = section._sectPr.find(qn("w:pgNumType"))
        return None if node is None else (node.get(qn("w:fmt")), node.get(qn("w:start")))

    def test_roman_then_arabic_page_numbers(self):
        sections = list(self.doc.sections)
        self.assertEqual(len(sections), 3)
        self.assertEqual(self.numbering(sections[1]), ("lowerRoman", "3"))
        self.assertEqual(self.numbering(sections[2]), ("decimal", "1"))

    def test_cover_and_title_page_carry_no_number(self):
        first, second = list(self.doc.sections)[:2]
        self.assertNotIn("PAGE", first.footer._element.xml)
        self.assertIn("PAGE", second.footer._element.xml)

    def test_the_logo_is_on_the_cover(self):
        self.assertEqual(len(self.doc.inline_shapes), 1)

    def test_signature_page_details_line_up_in_a_column_of_their_own(self):
        import export_docx
        doc = export_docx.new_document()
        builder = export_docx.DocxBuilder(doc, tempfile.gettempdir())
        lines = [l.replace("**PROJECT:** A longer title", "**SUPERVISED BY:** A Name<br>Professor") for l in FRONT]
        builder.render(build.parse_blocks(lines))
        self.assertIn("SUPERVISED BY:\tA Name\nProfessor", [p.text for p in doc.paragraphs])
        self.assertIn("A Name<br>Professor", build.inline("**SUPERVISED BY:** A Name<br>Professor"))

    def test_front_headings_start_a_page_in_capitals(self):
        heads = [p for p in self.doc.paragraphs if p.text in ("Signature Page", "Abstract")]
        self.assertEqual(len(heads), 2)
        self.assertTrue(all(run.font.all_caps for p in heads for run in p.runs))
        # The section break already starts the first one on a new page.
        self.assertTrue(heads[1].paragraph_format.page_break_before)


if __name__ == "__main__":
    unittest.main()
