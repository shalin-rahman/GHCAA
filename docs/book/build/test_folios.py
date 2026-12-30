"""Tests for the page numbers written into the contents and the two lists.

Run: python docs/book/build/test_folios.py
"""

import io
import os
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import folios
import lint
import renumber

FRONT = """# Book

## Table of Contents

| Part, chapter and section | Page |
| --- | --- |
| Signature Page |  |
| List of Tables | ix |
| **PART I — CONTEXT** | 7 |
| **Chapter 1 — Introduction** | 7 |
| 1.1 Background |  |

---

## List of Tables

| Table | Title | Page |
| --- | --- | --- |
| 1.1 | Terms used | 9 |
"""
PAGES = ["Cover", "Title", "SIGNATURE PAGE Project",
         "TABLE OF CONTENTS Part, chapter and section Page Signature Page List of Tables "
         "PART I — CONTEXT Chapter 1 — Introduction 1.1 Background",
         "LIST OF TABLES 1.1 Terms used",
         "PART I — CONTEXT Chapter 1 — Introduction words",
         "1.1 Background Table 1.1 Terms used"]
EXPECTED = ["iii", "v", "1", "1", "2", "2"]


class Placements(unittest.TestCase):
    def test_front_rows_are_roman_and_body_rows_restart_at_one(self):
        found = folios.placements(FRONT, PAGES)
        self.assertEqual([page for _i, _r, page in found], EXPECTED)

    def test_a_row_with_no_match_has_no_label(self):
        found = folios.placements(FRONT.replace("1.1 Background", "1.1 Missing"), PAGES)
        self.assertEqual([page for _i, _r, page in found], EXPECTED[:4] + ["", "2"])

    def test_fill_writes_and_overwrites_both_kinds(self):
        with tempfile.TemporaryDirectory() as folder:
            path = os.path.join(folder, "front.md")
            with io.open(path, "w", encoding="utf-8", newline="") as fh:
                fh.write(FRONT)
            self.assertEqual(folios.fill(path, "unused", lambda _p: PAGES), (6, 6))
            text = io.open(path, encoding="utf-8").read()
        self.assertIn("| Signature Page | iii |", text)
        self.assertIn("| List of Tables | v |", text)
        self.assertIn("| **Chapter 1 — Introduction** | 1 |", text)
        self.assertEqual(folios.stale(text, PAGES), [])
        self.assertEqual(folios.stale(text.replace("| iii |", "| iv |"), PAGES),
                         ["Signature Page"])


class Renumber(unittest.TestCase):
    def test_roman_numbers_survive_a_rebuild(self):
        _f, tables, headings = renumber.existing_pages(FRONT)
        self.assertEqual(headings["List of Tables"], "ix")
        self.assertEqual(tables["1.1"], "9")

    def test_contents_lists_the_front_sections_first(self):
        front = ("# Book\n\n## The long subtitle\n\n---\n\n## Signature Page\n\n## Abstract\n\n"
                 "## Table of Contents\n\n## List of Tables\n")
        rows = renumber.front_rows(front, {"Abstract": "vi"})
        self.assertEqual(rows, ["| Signature Page |  |", "| Abstract | vi |",
                                "| List of Tables |  |"])


class Abstract(unittest.TestCase):
    def test_word_count_is_checked_without_a_numeral_in_the_heading(self):
        with tempfile.TemporaryDirectory() as folder:
            path = os.path.join(folder, "front.md")
            with io.open(path, "w", encoding="utf-8") as fh:
                fh.write("## Abstract\n\nThree words here.\n\n**Word count:** 9.\n")
            self.assertEqual(len(lint.abstract_word_count(path)), 1)


if __name__ == "__main__":
    unittest.main()
