"""Tests for the repository counts check in lint.py.

Run: python -m unittest discover -s docs/book/build -p 'test_*.py'
"""
import io
import os
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import lint  # noqa: E402

LIVE = {"entity set": 93, "controller": 50, "endpoint": 436, "enum": 48,
        "configuration class": 81, "migration": 44}


def drift(text):
    return [(kind, quoted) for _, kind, quoted, _ in lint.structure_drift(text, LIVE)]


class StructureDrift(unittest.TestCase):
    def test_words_after_an_article(self):
        self.assertEqual(lint.structure_drift("the seventy-one mapped entities", LIVE),
                         [(1, "entity set", 71, 93)])

    def test_digits_before_a_capitalised_noun(self):
        self.assertEqual(drift("48 Controllers"), [("controller", 48)])

    def test_right_count_passes(self):
        self.assertEqual(drift("ninety-three mapped entities"), [])

    def test_page_range_is_not_a_count(self):
        self.assertEqual(drift("pages 45 to 50"), [])

    def test_small_part_of_a_set_is_not_a_total(self):
        self.assertEqual(drift("six controllers"), [])

    def test_dbset_forms(self):
        for phrase in ("72 `DbSet` properties", "seventy-two `DbSet<>` properties",
                       "72 public `DbSet<T>` properties", "72 `public DbSet<...>` properties",
                       "72 entity sets", "72 entities"):
            self.assertEqual(drift(phrase), [("entity set", 72)], phrase)

    def test_endpoint_forms(self):
        for phrase in ("284 endpoints", "a 284-endpoint surface", "284 endpoint attributes",
                       "two hundred and eighty-four endpoints", "284 route attributes"):
            self.assertEqual(drift(phrase), [("endpoint", 284)], phrase)

    def test_enum_and_configuration_and_migration_forms(self):
        self.assertEqual(drift("47 enums"), [("enum", 47)])
        self.assertEqual(drift("forty-seven enumerations"), [("enum", 47)])
        self.assertEqual(drift("72 entity configuration classes"), [("configuration class", 72)])
        self.assertEqual(drift("39 migrations"), [("migration", 39)])

    def test_fences_and_tables_are_read(self):
        text = "```mermaid\nA[48 Controllers]\n```\n| Enums | 47 enums |\n"
        self.assertEqual(drift(text), [("controller", 48), ("enum", 47)])

    def test_count_split_over_a_line_break(self):
        self.assertEqual(lint.structure_drift("x\nthrough 53\ncontrollers", LIVE),
                         [(2, "controller", 53, 50)])

    def test_two_counts_in_one_list(self):
        self.assertEqual(drift("93 entity sets, 47 enums"), [("enum", 47)])

    def test_dated_exception_covers_only_its_own_number(self):
        allowed = {("endpoint", 432)}
        text = "432 endpoints and 431 endpoints"
        self.assertEqual([q for _, _, q, _ in lint.structure_drift(text, LIVE, allowed)], [431])

    def test_live_counts_are_found_in_the_tree(self):
        counts = lint.structure_counts()
        self.assertEqual(set(counts), set(LIVE))
        self.assertTrue(all(counts.values()), counts)


class WrappedNumbers(unittest.TestCase):
    def found(self, text):
        with tempfile.TemporaryDirectory() as folder:
            path = os.path.join(folder, "05-x.md")
            with io.open(path, "w", encoding="utf-8") as fh:
                fh.write(text)
            return [item[1] for item in lint.wrapped_numbers([path])]

    def test_number_wrapped_to_a_line_start_is_reported(self):
        self.assertEqual(self.found("The run ended in\n2025. The next began later.\n"), [2])

    def test_list_after_a_blank_line_passes(self):
        self.assertEqual(self.found("Three steps follow.\n\n1. One\n2. Two\n   carried on\n3. Three\n"), [])

    def test_fences_tables_and_headings_pass(self):
        self.assertEqual(self.found("```\ntext\n1. x\n```\n| a |\n1. x\n# Head\n1. y\n"), [])


if __name__ == "__main__":
    unittest.main()
