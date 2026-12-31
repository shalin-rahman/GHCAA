"""Fill the Page columns of the contents and the lists from the printed PDF.

A page number cannot be known before the document is paginated, and the only
thing that paginates it is the browser. So the order is: print, read back which
page each heading and caption landed on, write those numbers into the front
matter, print again.

This is the one part of the build that needs a package outside the standard
library, because reading text out of a PDF is not something the standard
library does. It is therefore optional: `pypdf` or `PyMuPDF`, whichever is
installed. Without either, the build still produces the whole book and says the
Page columns were left empty, rather than failing or filling them with guesses.

    python -m pip install pypdf
"""

import io
import os
import re

import folio_stamp

# pypdf's own read error, so a caller can catch one name regardless of which
# reader (pypdf or PyMuPDF) is installed. A locked or truncated PDF raises this
# from pypdf.PdfReader, not OSError, so a caller only catching OSError still
# sees the traceback.
try:
    from pypdf.errors import PyPdfError as PdfError
except ImportError:
    class PdfError(Exception):
        pass


def reader():
    """A callable pdf_path -> list of page texts, or None if no library is present."""
    try:
        import pypdf

        def read(path):
            document = pypdf.PdfReader(path)
            return [(page.extract_text() or "") for page in document.pages]
        return read
    except ImportError:
        pass
    try:
        import fitz

        def read(path):
            with fitz.open(path) as document:
                return [page.get_text() for page in document]
        return read
    except ImportError:
        return None


SPACE = re.compile(r"\s+")
MARKUP = re.compile(r"[`*_]")


def _flat(text):
    """Whitespace-insensitive, so a heading broken across lines still matches."""
    return SPACE.sub(" ", text).strip()


def _caption_head(title, words=5):
    """The first few words of a caption title, as the printed page shows them."""
    clean = MARKUP.sub("", title)
    clean = clean.split(":")[0].split("(")[0]
    return " ".join(_flat(clean).split()[:words])


def _tight(text):
    """No whitespace at all.

    A table caption prints its label and its text as two blocks, and the
    extractor runs them together as "Table 2.1Review protocol summary". Rather
    than guess where a space survived, both sides are compared with every space
    removed.
    """
    return SPACE.sub("", text)


def locate(pages, anchors, start_page=1):
    """anchor -> 1-based page it first appears on, searching from start_page."""
    flattened = [_flat(page) for page in pages]
    tightened = [_tight(page) for page in pages]
    found = {}
    for anchor in anchors:
        needle = _flat(anchor)
        if not needle:
            continue
        tight_needle = _tight(anchor)
        for index in range(start_page - 1, len(flattened)):
            if needle in flattened[index] or tight_needle in tightened[index]:
                found[anchor] = index + 1
                break
    return found


# Upper case and at the very top of the page. The contents page names every
# part too, but always after its "Part, chapter and section" header row.
# Word puts the page number first and spaces the letters of the Part heading.
PART_OPENS_PAGE = re.compile(r"(?:\d+\s+)?P\s?A\s?R\s?T\s+[IVX]+\b")


def body_start(pages):
    """The first page of the body, so front-matter echoes are not matched.

    The contents page lists every chapter title, so a search beginning at page
    one reports the contents page for all of them. The body starts on the first
    page whose text opens with a Part heading. That holds whether the Part has
    a divider page of its own or, since 67.5 dropped the dividers, sits at the
    top of its first chapter's first page. An earlier test for a short page
    stopped matching once the dividers went, and every folio then pointed at
    the contents page.
    """
    for index, page in enumerate(pages, 1):
        if PART_OPENS_PAGE.match(_flat(page)):
            return index
    return 1


CONTENTS_HEADER = "Part, chapter and section"
CHAPTER_ROW = re.compile(r"^\|\s*\*\*(.+?)\*\*\s*\|")
# The section sign is optional: contents rows carry the bare number, but a
# hand-written row may still use it.
SECTION_ROW = re.compile(r"^\|\s*§?(\d+\.\d+)\s+(.+?)\s*\|")
# The title cell only: stopping at the next pipe keeps a page number that is
# already in the row out of the anchor.
FRONT_ROW = re.compile(r"^\|\s*([A-Z][^|]*?)\s*\|\s*(?:\d*|[ivxlc]*)\s*\|$")
LABEL_ROW = re.compile(r"^\|\s*(\d+\.\d+)\s*\|\s*([^|]+?)\s*\|")


def anchors_from_front(front_text):
    """What to look for in the PDF, per row of the three front-matter tables.

    Returns a list of (line index, row text, anchor) triples. The anchor for a
    contents row
    is the heading itself; for a figure or table row it is the caption label,
    which is the shortest string unique to the page the artefact sits on.
    """
    pairs = []
    section = None
    for index, line in enumerate(front_text.splitlines()):
        stripped = line.strip()
        if stripped.startswith("## "):
            lowered = stripped.lower()
            if "table of contents" in lowered:
                section = "contents"
            elif "list of figures" in lowered:
                section = "figures"
            elif "list of tables" in lowered:
                section = "tables"
            else:
                section = None
            continue
        if not section or not stripped.startswith("|"):
            continue
        if section == "contents":
            chapter = CHAPTER_ROW.match(stripped)
            if chapter:
                pairs.append((index, line, chapter.group(1)))
                continue
            heading = SECTION_ROW.match(stripped)
            if heading:
                pairs.append((index, line, "%s %s" % (heading.group(1), heading.group(2))))
                continue
            front = FRONT_ROW.match(stripped)
            if front and front.group(1) != CONTENTS_HEADER:
                pairs.append((index, line, front.group(1).upper()))
            continue
        row = LABEL_ROW.match(stripped)
        if row:
            # The label alone is not enough for a table: "Table 3.1" appears in
            # every sentence that refers to it, and the first of those comes
            # before the table itself. Anchor on the label plus the opening of
            # the caption, which only the artefact carries.
            label = ("Fig. %s." % row.group(1)) if section == "figures" else ("Table %s" % row.group(1))
            pairs.append((index, line, "%s %s" % (label, _caption_head(row.group(2)))))
    return pairs


TRAILING_CELL = re.compile(r"\|\s*(?:\d*|[ivxlc]*)\s*\|\s*$")


def write_pages(front_path, numbers):
    """Put a page number in the last cell of each row we found a page for.

    Keyed by line index, not by row text: two byte-identical rows in the front
    matter would otherwise collapse to one entry and both take the same page.

    The cell is overwritten whether it is empty or already holds a number: the
    page a figure sits on moves whenever the text above it changes, so a run
    that only filled blanks would leave yesterday's folios in place.
    """
    lines = io.open(front_path, encoding="utf-8").read().splitlines(True)
    filled = 0
    for index, line in enumerate(lines):
        page = numbers.get(index)
        if not page:
            continue
        stripped = line.rstrip("\n").rstrip()
        if not TRAILING_CELL.search(stripped):
            continue
        lines[index] = TRAILING_CELL.sub("| %s |" % page, stripped) + "\n"
        filled += 1
    if filled:
        with io.open(front_path, "w", encoding="utf-8", newline="") as fh:
            fh.write("".join(lines))
    return filled


def placements(front_text, pages):
    """(line index, row, printed page number) for every row; "" where nothing matched.

    A front-matter heading prints in capitals and its contents row does not, so
    the contents page itself never matches a front-matter anchor.
    """
    start = body_start(pages)
    pairs = anchors_from_front(front_text)
    front = [anchor for _i, row, anchor in pairs if FRONT_ROW.match(row.strip())]
    located = locate(pages[:start - 1], front, start_page=folio_stamp.UNPRINTED + 1)
    located.update(locate(pages, [a for _i, _row, a in pairs if a not in front], start_page=start))
    return [(index, row, folio_stamp.label(located[anchor], start) if anchor in located else "")
            for index, row, anchor in pairs]


def fill(front_path, pdf_path, read=None):
    """Read the PDF, write the folios into the front matter. Returns (filled, total)."""
    read = read or reader()
    if read is None:
        return None, None
    pages = read(pdf_path)
    if not pages:
        return 0, 0
    found = placements(io.open(front_path, encoding="utf-8").read(), pages)
    return write_pages(front_path, {index: page for index, _row, page in found}), len(found)


def stale(front_text, pages):
    """Titles of the rows whose stated page is not the page the PDF prints them on."""
    return [row.split("|")[1].strip(" *") for _i, row, page in placements(front_text, pages)
            if row.rstrip().rstrip("|").split("|")[-1].strip() != page]
