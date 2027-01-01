"""Ranges and compound words take a plain hyphen, not an n-dash."""
import os
import sys

import pytest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lint  # noqa: E402


@pytest.mark.parametrize("text, count", [
    ("pp. 75-105, 2004.", 0),
    ("pp. 75\u2013105, 2004.", 1),
    ("Entity&ndash;relationship", 1),
    ("### Table 2.1 \u2014 Standards", 0),
])
def test_n_dash(tmp_path, text, count):
    path = tmp_path / "01-x.md"
    path.write_text(text, encoding="utf-8")
    assert len(lint.n_dashes([str(path)])) == count
