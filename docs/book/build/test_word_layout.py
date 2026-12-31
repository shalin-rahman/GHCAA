"""Page-break, reference and contents rules of the Word output."""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import export_docx as ex


def built(blocks, tmp_path):
    builder = ex.DocxBuilder(ex.new_document(), str(tmp_path))
    builder.title_done = True
    builder.render(blocks)
    return builder.doc


def held(row):
    return all(c.paragraphs[0].paragraph_format.keep_with_next for c in row.cells)


def test_a_table_leaves_no_short_end_on_a_page(tmp_path):
    rows = ["| A | B |", "| --- | --- |"] + ["| x | y |"] * 9
    table = built([("table", rows)], tmp_path).tables[0]
    assert [i for i, row in enumerate(table.rows) if held(row)] == [0, 1, 8]


def test_a_reference_hangs_and_is_not_stretched(tmp_path):
    doc = built([("p", "[58] Vendor, \"Pricing.\" Available: https://example.org/a/long/address/")], tmp_path)
    entry = doc.paragraphs[0]
    assert entry.text.startswith("[58]\tVendor")
    assert entry.alignment == ex.WD_ALIGN_PARAGRAPH.LEFT
    assert entry.paragraph_format.first_line_indent == -entry.paragraph_format.left_indent
    assert entry.paragraph_format.keep_together


def test_a_paragraph_that_opens_with_text_is_left_alone(tmp_path):
    entry = built([("p", "The review [13] covers this.")], tmp_path).paragraphs[0]
    assert entry.paragraph_format.left_indent is None


def test_figure_pages_stay_out_of_the_contents(tmp_path):
    doc = built([("h", (2, "Figures and Tables")), ("h", (2, "Summary"))], tmp_path)
    assert [p.style.name for p in doc.paragraphs] == ["Figures Heading", "Heading 2"]


def test_code_is_measured_at_its_own_width():
    rows = [["Class", "Text"], ["`GovernanceService`", "some words " * 30]]
    width = 17 * 0.55 * ex.BODY_PT * 0.3528
    assert ex.column_widths(rows, 2)[0] >= width + ex.CELL_PAD
