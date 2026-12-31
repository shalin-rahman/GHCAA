"""Column widths in the Word tables."""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import export_docx as ex


def test_widths_fill_the_page():
    rows = [["Name", "Text"], ["A", "some words " * 20]]
    assert abs(sum(ex.column_widths(rows, 2)) - ex.TEXT_MM) < 0.5


def test_long_text_gets_the_room():
    rows = [["Criterion"] + ["Product"] * 7,
            ["Governance depth: constitutional tiers, officer terms, versioned instrument"] + ["o"] * 7]
    widths = ex.column_widths(rows, 8)
    assert widths[0] > 2.5 * widths[1]


def test_short_headings_stay_whole():
    rows = [["Risk", "P", "RE", "Mitigation"],
            ["words in a risk " * 6, "5", "25", "words in a mitigation " * 9]]
    widths = ex.column_widths(rows, 4)
    assert ex.lines_needed("RE", widths[2], bold=True) == 1
    assert widths[2] < 20


def test_a_word_wider_than_its_column_takes_more_lines():
    assert ex.lines_needed("ConstitutionSeederSyncAsync", 20.0) > 1


def test_white_edges_are_cut_from_a_diagram(tmp_path):
    from PIL import Image
    path = str(tmp_path / "d.png")
    image = Image.new("RGB", (400, 300), "white")
    image.paste((0, 0, 0), (100, 100, 300, 200))
    image.save(path)
    share = ex.trim_white(path)
    with Image.open(path) as cut:
        assert cut.size == (212, 112)
    assert abs(share - 212 / 400.0) < 0.001


def test_headings_are_black_times():
    style = ex.new_document().styles["Heading 2"]
    assert str(style.font.color.rgb) == "000000"
    assert not [n for n in style.element.rPr.rFonts.attrib if n.endswith("Theme")]


def test_a_long_identifier_stays_whole_when_there_is_room():
    rows = [["Class", "Responsibilities"], ["GovernanceController", "publish the constitution " * 4]]
    widths = ex.column_widths(rows, 2)
    assert ex.lines_needed("GovernanceController", widths[0]) == 1


def test_a_table_header_stays_with_its_first_row():
    document = ex.new_document()
    ex.add_table(document, ["| A | B |", "|---|---|", "| 1 | 2 |"])
    header, first = document.tables[0].rows
    assert all(c.paragraphs[0].paragraph_format.keep_with_next for c in header.cells)
    assert not any(c.paragraphs[0].paragraph_format.keep_with_next for c in first.cells)


def test_each_numbered_list_starts_at_one():
    document = ex.new_document()
    ex.add_numbered_list(document, ["a", "b"])
    ex.add_numbered_list(document, ["c"])
    ids = [p._p.pPr.numPr.numId.val for p in document.paragraphs]
    assert ids[0] == ids[1] != ids[2]
    nums = document.part.numbering_part.element.num_lst
    starts = [n.lvlOverride_lst[0].startOverride.val for n in nums if n.numId in ids]
    assert starts == [1, 1]


def test_long_names_in_cells_break_at_a_separator():
    assert ex.soft_breaks("/api/admin/members/import").split("\u200b") == ["/api/", "admin/", "members/", "import"]
    assert ex.soft_breaks("and/or, 11.0.1, dd-MM-yyyy") == "and/or, 11.0.1, dd-MM-yyyy"
    document = ex.new_document()
    ex.add_table(document, ["| A | B |", "|---|---|", "| `Npgsql.EntityFrameworkCore.PostgreSQL` | 2 |"])
    assert "Npgsql.\u200bEntity" in document.tables[0].cell(1, 0).text


def test_a_long_test_name_also_breaks_between_its_words():
    parts = ex.soft_breaks("DeletePaymentAsync_ShouldRemovePaymentAndLogActivity").split("\u200b")
    assert parts == ["Delete", "Payment", "Async_", "Should", "Remove", "Payment", "And", "Log", "Activity"]
    assert ex.soft_breaks("AdminGovernanceController") == "AdminGovernanceController"


def ids(first, header="ID"):
    return [[header, "Requirement"]] + [[c, "a target the system has to meet " * 5] for c in first]


def test_id_columns_share_one_narrow_width():
    first = [ex.column_widths(ids(c), 2)[0] for c in (["FR-01"], ["NFR-U1", "NFR-U2"], ["NFR-Po1"], ["FR-29a"])]
    assert len(set(first)) == 1
    assert first[0] < 21
    assert ex.lines_needed("NFR-Po1", first[0]) == 1


def test_a_line_break_in_a_cell_is_measured_line_by_line():
    rows = ids(["QAS-01<br>NFR-P1", "QAS-02<br>NFR-P3"], "ID and NFR")
    assert ex.column_widths(rows, 2)[0] < ex.text_width("ID and NFR", True) + ex.CELL_PAD + 2
    assert ex.lines_needed("QAS-01\nNFR-P1", 30) == 2


def test_a_number_column_takes_only_its_own_digits():
    assert ex.column_widths(ids(["1", "10"], "#"), 2)[0] < 10


def test_a_short_column_gives_its_spare_room_to_the_text():
    rows = [["ID", "Requirement", "Priority"]] + [["FR-01", "a target to meet " * n, "Must"] for n in (3, 12)]
    widths = ex.column_widths(rows, 3)
    assert widths[2] < ex.text_width("Priority", True) + ex.CELL_PAD + 2
    assert abs(sum(widths) - ex.TEXT_MM) < 0.5


def test_a_first_column_that_fits_one_line_is_no_wider_than_its_text():
    rows = [["Term", "Yes"], ["EF Core", "No"]]
    widths = ex.column_widths(rows, 2)
    assert widths[0] < ex.text_width("EF Core") + ex.CELL_PAD + 2
    assert abs(sum(widths) - ex.TEXT_MM) < 0.5
