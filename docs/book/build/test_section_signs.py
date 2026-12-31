"""The section sign is for brackets and tables; running text says "Section"."""
import os
import sys

import pytest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lint  # noqa: E402


def findings(tmp_path, text):
    path = tmp_path / "01-x.md"
    path.write_text(text, encoding="utf-8")
    return lint.section_signs([str(path)])


@pytest.mark.parametrize("text", [
    "As Section 3.2 shows, it holds.",
    "It holds (see §3.2).",
    "It holds (planned and\nnot run, §3.2, on testing).",
    "It holds (§§3.2 and 3.3).",
    "| Rule | §3.2 |",
    "It rests on Art. III §E of the constitution.",
    "```mermaid\nA[see Section 3.2]\n```",
])
def test_allowed(tmp_path, text):
    assert findings(tmp_path, text) == []


@pytest.mark.parametrize("text", [
    "As §3.2 shows, it holds.",
    "It holds (see Section 3.2).",
    "| Rule | Section 3.2 |",
    "It holds (§ 3.2).",
    "It holds (§3.2 and §3.3).",
    "| Rule | §3.2, §3.3 |",
    "An open bracket (left here\n\nAs §3.2 shows.",
])
def test_reported(tmp_path, text):
    assert len(findings(tmp_path, text)) == 1
