#!/usr/bin/env python
"""Build the GHCAA documentation book into a Word (.docx) file.

Reuses build.py's markdown parser rather than re-reading the chapters, and
reuses printer.py/devtools.py's headless-Chrome plumbing rather than adding a
new one. The one new dependency is python-docx, already on this machine.

Diagrams are Mermaid, drawn by JavaScript only once a browser opens the page
(build.py's docstring covers why: the saved HTML holds no <svg>, only
<pre class="mermaid"> source). A markup-to-docx pass can carry over headings,
paragraphs, tables and captions, but not a diagram that only exists once a
browser has rendered it — so this opens the same built HTML in the same
headless Chrome/Edge the PDF path uses, waits for Mermaid the same way
print_pdf() does, and screenshots each rendered diagram as a PNG to embed.

    python docs/book/build/export_docx.py
    python docs/book/build/export_docx.py -o out.docx
"""

import argparse
import base64
import io
import json
import math
import os
import re
import shutil
import sys
import tempfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import build
import devtools
import printer

from PIL import Image, ImageChops, ImageFont
from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.style import WD_STYLE_TYPE
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Mm, Pt, RGBColor

HERE = os.path.dirname(os.path.abspath(__file__))
BOOK = os.path.dirname(HERE)

# The contents carry the PDF's page numbers, which a Word file cannot reproduce
# (its page count depends on the reader's fonts). A native Word field replaces them.
CONTENTS_HEADING = "table of contents"

# Matches --body in ieee-print.css. Word holds whole and half points only.
BODY_PT = 11
TEXT_MM = 165.5                  # A4 less a 1.10in left and a 0.65in right margin

# Same four spans as build.inline(), renumbered for one combined pattern:
# 1 code, 2 link label, 3 link target (dropped — a docx run carries no href
# without extra XML this one-off export does not need), 4 bold, 5 italic.
_INLINE = re.compile(
    r"`([^`]+)`"
    r"|\[([^\]\[]+)\]\(([^)\s]+)\)"
    r"|\*\*([^*]+)\*\*"
    r"|(?<![*\w])\*([^*\n]+)\*(?!\*)"
)


def add_inline(paragraph, text):
    """Append text to a paragraph as styled runs, using the book's inline markup."""
    text = text.replace("<br>", "\n")
    pos = 0
    for m in _INLINE.finditer(text):
        if m.start() > pos:
            paragraph.add_run(text[pos:m.start()])
        if m.group(1) is not None:
            run = paragraph.add_run(m.group(1))
            run.font.name = "Consolas"
            run.font.size = Pt(9)
        elif m.group(2) is not None:
            paragraph.add_run(m.group(2))
        elif m.group(4) is not None:
            paragraph.add_run(m.group(4)).bold = True
        elif m.group(5) is not None:
            paragraph.add_run(m.group(5)).italic = True
        pos = m.end()
    if pos < len(text):
        paragraph.add_run(text[pos:])


def set_letter_spacing(run, points):
    """python-docx has no letter-spacing API; ieee-print.css tracks a few
    labels (h1, .part-title, table captions), so add the raw run property."""
    rPr = run._element.get_or_add_rPr()
    spacing = OxmlElement("w:spacing")
    spacing.set(qn("w:val"), str(int(round(points * 20))))
    rPr.append(spacing)


def set_left_border(paragraph, color="999999", size_pt=1.5):
    """Mirrors blockquote's CSS border-left; python-docx has no paragraph-border API."""
    pPr = paragraph._p.get_or_add_pPr()
    borders = OxmlElement("w:pBdr")
    left = OxmlElement("w:left")
    left.set(qn("w:val"), "single")
    left.set(qn("w:sz"), str(int(size_pt * 8)))
    left.set(qn("w:space"), "4")
    left.set(qn("w:color"), color)
    borders.append(left)
    pPr.append(borders)


def add_page_number(footer):
    """Centre the current page number in a section footer."""
    footer.is_linked_to_previous = False
    paragraph = footer.paragraphs[0]
    paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
    field = OxmlElement("w:fldSimple")
    field.set(qn("w:instr"), "PAGE")
    paragraph._p.append(field)


def number_section(section, style, start):
    # A new section starts as a copy of the last one, numbering included.
    for old in section._sectPr.findall(qn("w:pgNumType")):
        section._sectPr.remove(old)
    node = OxmlElement("w:pgNumType")
    node.set(qn("w:fmt"), style)
    node.set(qn("w:start"), str(start))
    # The schema puts pgNumType after the margins and before the columns.
    section._sectPr.find(qn("w:pgMar")).addnext(node)
    add_page_number(section.footer)


def add_toc_field(document):
    """A native Word table of contents, updated by the reader (right-click, Update Field).

    Word does not paginate until it opens the file, so no tool running here
    can know the page numbers; a field is the only way to get real ones.
    """
    paragraph = document.add_paragraph()
    run = paragraph.add_run()
    fld_begin = OxmlElement("w:fldChar")
    fld_begin.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = 'TOC \\o "1-2" \\h \\z \\u'
    fld_sep = OxmlElement("w:fldChar")
    fld_sep.set(qn("w:fldCharType"), "separate")
    fld_placeholder = OxmlElement("w:t")
    fld_placeholder.text = "Right-click and choose Update Field to build the table of contents."
    fld_end = OxmlElement("w:fldChar")
    fld_end.set(qn("w:fldCharType"), "end")
    r = run._r
    r.append(fld_begin)
    r.append(instr)
    r.append(fld_sep)
    r.append(fld_placeholder)
    r.append(fld_end)


def parse_table_rows(rows):
    cells = [[c.strip() for c in r.strip().strip("|").split("|")] for r in rows]
    head, body = None, cells
    if len(cells) >= 2 and all(re.match(r"^:?-{2,}:?$", c.replace(" ", "")) for c in cells[1]):
        head, body = cells[0], cells[2:]
    return head, body


def compact_cell(cell):
    paragraph = cell.paragraphs[0]
    paragraph.paragraph_format.space_after = Pt(0)
    paragraph.alignment = WD_ALIGN_PARAGRAPH.LEFT
    for run in paragraph.runs:
        run.font.size = Pt(BODY_PT)


CELL_PAD = 3.0   # left and right cell margins together, in mm
SOFT_BREAK = "\u200b"


_FACES = {}


def face(bold):
    """The body face at a size where one unit is 1/100 em, or None where it is not installed."""
    if bold not in _FACES:
        try:
            _FACES[bold] = ImageFont.truetype("timesbd.ttf" if bold else "times.ttf", 100)
        except OSError:
            _FACES[bold] = None
    return _FACES[bold]


def text_width(text, bold=False):
    """Width in mm of text set in the 11pt body face, near enough where the face is missing."""
    font = face(bold)
    ems = font.getlength(text) / 100.0 if font else 0.48 * len(text)
    return ems * BODY_PT * 0.3528


def soft_breaks(text):
    """Let Word break a long path, package or test name at a separator, not mid-word."""
    def split(match):
        word = re.sub(r"(?<=\w)([/._])(?=\w)", r"\1" + SOFT_BREAK, match.group(0))
        if "_" in word:
            word = re.sub(r"(?<=[a-z])(?=[A-Z])", SOFT_BREAK, word)
        return word
    return re.sub(r"\S{18,}", split, text)


def pad_code(match):
    # Code is set in a wider face than the body, so each piece is padded to its Consolas width.
    def pad(piece):
        short = 0.55 * len(piece) * BODY_PT * 0.3528 - text_width(piece)
        return piece + "." * max(0, math.ceil(short / text_width(".")))
    return SOFT_BREAK.join(pad(p) for p in soft_breaks(match.group(1)).split(SOFT_BREAK))


def lines_needed(text, width, bold=False):
    """Lines a cell takes at a column width; a word too long for it is broken."""
    if "\n" in text:
        return sum(lines_needed(part, width, bold) for part in text.split("\n"))
    room = width - CELL_PAD
    lines, used = 1, 0.0
    for word in text.replace(SOFT_BREAK, " ").split():
        size = text_width(word, bold)
        gap = text_width(" ") if used else 0.0
        if used + gap + size <= room:
            used += gap + size
            continue
        if used:
            lines += 1
        lines += int(size // room) if size > room else 0
        used = size % room if size > room else size
    return lines


ID_CODE = re.compile(r"[A-Z]{2,3}(-[A-Z][a-z]?)?-?\d+[a-z]?")
WIDEST_ID = "NFR-Po1"


def tighten(widths, cols, total):
    """Hold a column to its longest cell on one line and give what is left to the wrapped ones.

    Columns of requirement ids and the like all take one width, so their borders line up
    from table to table."""
    need = [CELL_PAD + 0.8 + max(text_width(part.replace(SOFT_BREAK, ""), n == 0)
                                 for n, c in enumerate(col) for part in c.split("\n")) for col in cols]
    fixed = [min(w, n) for w, n in zip(widths, need)]
    codes = [part for c in cols[0][1:] if c for part in c.split("\n")]
    if codes and all(ID_CODE.fullmatch(c) for c in codes):
        fixed[0] = max(need[0], CELL_PAD + 0.8 + text_width(WIDEST_ID))
    spare = total - sum(fixed)
    short = [max(0.0, n - w) for w, n in zip(fixed, need)]
    if not sum(short):
        short = [0.0] + fixed[1:] if len(fixed) > 1 else [1.0]
    return [w + spare * s / sum(short) for w, s in zip(fixed, short)]


def column_widths(rows, count, total=TEXT_MM):
    """The widths that make the table shortest while keeping ordinary words whole."""
    plain = [[soft_breaks(re.sub(r"`([^`]*)`", pad_code, c).replace("*", "").replace("<br>", "\n"))
              for c in r] for r in rows]
    cols = [[r[i] if i < len(r) else "" for r in plain] for i in range(count)]
    longest = [CELL_PAD + 0.8 + max(text_width(w, n == 0) for n, c in enumerate(col)
                                    for w in (c.replace(SOFT_BREAK, " ").split() or [""]))
               for col in cols]
    # Long identifiers stay whole only where the other columns still have room.
    low = [min(52.0, w) for w in longest]
    if sum(low) > 0.8 * total:
        low = [min(34.0, w) for w in longest]
    if sum(low) >= total:
        return [w * total / sum(low) for w in low]
    widths = [l + (total - sum(low)) / count for l in low]

    # The small share of plain text length gives the search a slope to follow when a
    # move is too small to save a whole line.
    length = [sum(text_width(c, n == 0) for n, c in enumerate(col)) for col in cols]

    def column_lines(i, width):
        return ([lines_needed(c, width, n == 0) for n, c in enumerate(cols[i])]
                + [0.05 * length[i] / (width - CELL_PAD)])

    def cost(lines):
        rows = list(zip(*lines))
        return sum(max(row) for row in rows[:-1]) + sum(rows[-1])

    lines = [column_lines(i, w) for i, w in enumerate(widths)]
    best = cost(lines)
    improved = True
    while improved:
        improved = False
        for step in (24.0, 12.0, 6.0, 3.0, 1.5):
            for give in range(count):
                for take in range(count):
                    if give == take or widths[give] - step < low[give]:
                        continue
                    trial = list(lines)
                    trial[give] = column_lines(give, widths[give] - step)
                    trial[take] = column_lines(take, widths[take] + step)
                    if cost(trial) < best - 1e-6:
                        best, lines, improved = cost(trial), trial, True
                        widths[give] -= step
                        widths[take] += step
    return tighten(widths, cols, total)


def fit_columns(table, rows, total=TEXT_MM):
    widths = column_widths(rows, len(table.columns), total)
    table.autofit = False
    margins = OxmlElement("w:tblCellMar")
    for side in ("left", "right"):
        edge = OxmlElement("w:" + side)
        edge.set(qn("w:w"), str(int(CELL_PAD / 2 / 25.4 * 1440)))
        edge.set(qn("w:type"), "dxa")
        margins.append(edge)
    look = table._tbl.tblPr.find(qn("w:tblLook"))
    if look is not None:
        look.addprevious(margins)
    else:
        table._tbl.tblPr.append(margins)
    for column, width in zip(table.columns, widths):
        column.width = Mm(width)
    for index, row in enumerate(table.rows):
        props = row._tr.get_or_add_trPr()
        props.append(OxmlElement("w:cantSplit"))
        if index == 0:
            props.append(OxmlElement("w:tblHeader"))
        for cell, width in zip(row.cells, widths):
            cell.width = Mm(width)


def hold_ends(table):
    """Keep a page break out of a table's first three rows and its last two."""
    last = len(table.rows) - 1
    for index, row in enumerate(table.rows):
        if index < last and (index <= 1 or index == last - 1):
            for cell in row.cells:
                cell.paragraphs[0].paragraph_format.keep_with_next = True


def add_table(document, rows):
    head, body = parse_table_rows(rows)
    ncols = len(head) if head else (len(body[0]) if body else 0)
    if ncols == 0:
        return
    table = document.add_table(rows=0, cols=ncols)
    table.style = "Table Grid"
    if head:
        row = table.add_row().cells
        for cell, text in zip(row, head):
            add_inline(cell.paragraphs[0], text)
            for run in cell.paragraphs[0].runs:
                run.bold = True
            compact_cell(cell)
            cell.paragraphs[0].paragraph_format.keep_with_next = True
    for source_row in body:
        row = table.add_row().cells
        for cell, text in zip(row, source_row):
            add_inline(cell.paragraphs[0], soft_breaks(text))
            compact_cell(cell)
    fit_columns(table, ([head] if head else []) + body)
    hold_ends(table)
    gap = document.add_paragraph().paragraph_format
    gap.space_after = Pt(0)
    gap.line_spacing = Pt(5)


def add_numbered_list(document, items):
    """A numbered list of its own; the List Number style alone would carry on from the last one."""
    numbering = document.part.numbering_part.element
    style = document.styles["List Number"].element.pPr.numPr.numId.val
    num = numbering.add_num(numbering.num_having_numId(style).abstractNumId.val)
    num.add_lvlOverride(ilvl=0).add_startOverride(1)
    for item in items:
        paragraph = document.add_paragraph(style="List Number")
        props = paragraph._p.get_or_add_pPr().get_or_add_numPr()
        props.get_or_add_ilvl().val = 0
        props.get_or_add_numId().val = num.numId
        add_inline(paragraph, item)


def trim_white(path):
    """Cut the empty edges off a diagram image; returns the share of its width kept."""
    with Image.open(path) as source:
        image = source.convert("RGB")
    box = ImageChops.difference(image, Image.new("RGB", image.size, "white")).getbbox()
    if not box:
        return 1.0
    pad = 6
    box = (max(0, box[0] - pad), max(0, box[1] - pad),
           min(image.width, box[2] + pad), min(image.height, box[3] + pad))
    image.crop(box).save(path)
    return (box[2] - box[0]) / float(image.width)


REFERENCE_ENTRY = re.compile(r"\[\d+\] ")


def set_reference(paragraph):
    """A hanging indent, ragged right so that a long address does not stretch the line above it."""
    paragraph.runs[0].text = paragraph.runs[0].text.replace("] ", "]\t", 1)
    paragraph.alignment = WD_ALIGN_PARAGRAPH.LEFT
    layout = paragraph.paragraph_format
    layout.left_indent = Mm(9)
    layout.first_line_indent = Mm(-9)
    layout.keep_together = True


def leave_out_of_contents(heading):
    """The chapter's figure pages have their own lists, so the contents field passes them by."""
    heading.style = "Figures Heading"


def bookmark_name(what, num):
    return "%s_%s" % (what.lower(), str(num).replace(".", "_"))


def add_bookmark(paragraph, name, number):
    for tag, place in (("w:bookmarkStart", 0), ("w:bookmarkEnd", None)):
        node = OxmlElement(tag)
        node.set(qn("w:id"), str(number))
        if place == 0:
            node.set(qn("w:name"), name)
        paragraph._p.append(node)


def refer_to_pages(table, what):
    """Swap the PDF page numbers of a list for fields that Word fills in."""
    for row in table.rows[1:]:
        num, paragraph = row.cells[0].text.strip(), row.cells[2].paragraphs[0]
        paragraph.clear()
        field = OxmlElement("w:fldSimple")
        field.set(qn("w:instr"), "PAGEREF %s" % bookmark_name(what, num))
        run = OxmlElement("w:r")
        run.append(OxmlElement("w:t"))
        field.append(run)
        paragraph._p.append(field)


class DocxBuilder(object):
    """Walks the same blocks build.Renderer does, emitting docx elements instead of HTML."""

    def __init__(self, document, diagrams_dir):
        self.doc = document
        self.diagrams_dir = diagrams_dir
        self.diagram_index = 0
        self.figures = 0
        self.tables = 0
        self.title_done = False
        self.front = False           # between the title page and PART I
        self.fresh_page = False
        self.on_signature_page = False
        self.missing_captions = []
        self.skip_until_level = None

    def diagram_picture(self, landscape):
        self.diagram_index += 1
        path = os.path.join(self.diagrams_dir, "diagram-%03d.png" % self.diagram_index)
        if os.path.exists(path):
            full = Inches(6.5)
            share = trim_white(path)
            self.doc.add_picture(path, width=int(full * share))
            self.place_picture()
        else:
            p = self.doc.add_paragraph()
            p.add_run("[diagram %d could not be captured]" % self.diagram_index).italic = True

    def place_picture(self):
        """Centre the picture and hold it to its caption, without the text line spacing."""
        paragraph = self.doc.paragraphs[-1]
        paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
        paragraph.paragraph_format.line_spacing = 1.0
        paragraph.paragraph_format.keep_with_next = True

    def note(self, text):
        if not text:
            return
        p = self.doc.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        add_inline(p, text)
        for run in p.runs:
            run.italic = True
            run.font.size = Pt(9)
            run.font.color.rgb = RGBColor(0x44, 0x44, 0x44)

    def screenshot_picture(self, match):
        path = os.path.join(BOOK, match.group(2))
        shape = self.doc.add_picture(path, width=Mm(100))
        if shape.height > Mm(110):
            shape.width = int(shape.width * Mm(110) / shape.height)
            shape.height = Mm(110)
        self.place_picture()

    def figure(self, num, caption, note, landscape, image=None):
        if image:
            self.screenshot_picture(image)
        else:
            self.diagram_picture(landscape)
        self.note(note)
        self.doc.paragraphs[-1].paragraph_format.keep_with_next = True
        cap = self.doc.add_paragraph()
        cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
        add_bookmark(cap, bookmark_name("Figure", num), 1000 + self.figures)
        label = cap.add_run("Fig. %s. " % num)
        label.bold = True
        label.font.size = Pt(9)
        add_inline(cap, caption)
        for run in cap.runs:
            if run.font.size is None:
                run.font.size = Pt(9)
        self.figures += 1

    def table_figure(self, num, caption, rows, note):
        # ieee-print.css renders the label in small caps rather than
        # upper-casing the text (figure.tbl > figcaption .label), so the
        # run stays "Table %s" and only the font-variant changes.
        cap = self.doc.add_paragraph()
        cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
        add_bookmark(cap, bookmark_name("Table", num), 2000 + self.tables)
        label = cap.add_run("Table %s " % num)
        label.bold = True
        label.font.size = Pt(9)
        label.font.small_caps = True
        set_letter_spacing(label, 0.54)   # 0.06em at 9pt
        add_inline(cap, caption)
        for run in cap.runs:
            if run.font.size is None:
                run.font.size = Pt(9)
        self.note(note)
        for paragraph in self.doc.paragraphs[-2 if note else -1:]:
            paragraph.paragraph_format.keep_with_next = True
        add_table(self.doc, rows)
        self.tables += 1

    def centred(self, text, size, before=0, after=0, bold=False):
        p = self.doc.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_before = Pt(before)
        p.paragraph_format.space_after = Pt(after)
        add_inline(p, text)
        for run in p.runs:
            run.font.size = Pt(size)
            run.bold = bold or run.bold
        return p

    def opening(self, cover, title):
        after_title = False
        for kind, payload in cover:
            image = kind == "p" and build.IMAGE_RE.match(payload.strip())
            if kind == "h" and payload[0] == 1:
                h = self.doc.add_heading(level=0)
                h.alignment = WD_ALIGN_PARAGRAPH.CENTER
                h.paragraph_format.space_before = Pt(90)
                h.paragraph_format.space_after = Pt(18)
                add_inline(h, payload[1])
            elif kind == "h":
                self.centred(payload[1], 14, after=130)
                after_title = True
            elif image:
                self.doc.add_picture(os.path.join(BOOK, image.group(2)), width=Mm(62))
                picture = self.doc.paragraphs[-1]
                picture.alignment = WD_ALIGN_PARAGRAPH.CENTER
                picture.paragraph_format.space_before = Pt(60)
                picture.paragraph_format.space_after = Pt(16)
            else:
                self.centred(payload, 13, after=6 if after_title else 0)
        self.doc.add_page_break()
        for index, (_, payload) in enumerate(title):
            if index == 0:
                self.centred(payload, 18, before=40, after=46, bold=True)
            else:
                self.centred(payload, 13, after=14)
        number_section(self.doc.add_section(WD_SECTION.NEW_PAGE), "lowerRoman", 3)
        self.title_done = self.front = self.fresh_page = True

    def front_heading(self, text):
        # Heading 2 keeps these in the contents field at the level of a chapter section.
        h = self.doc.add_heading(level=2)
        h.alignment = WD_ALIGN_PARAGRAPH.CENTER
        run_on = text.lower() in build.RUN_ON
        h.paragraph_format.page_break_before = not self.fresh_page and not run_on
        h.paragraph_format.space_before = Pt(20 if run_on else 0)
        h.paragraph_format.space_after = Pt(14)
        self.fresh_page = False
        self.on_signature_page = text.lower() == "signature page"
        add_inline(h, text)
        for run in h.runs:
            run.font.all_caps = True
            run.font.size = Pt(13)

    def render(self, blocks):
        if not self.title_done and build.opens_book(blocks):
            cover, title, blocks = build.split_opening(blocks)
            self.opening(cover, title)
        i, n = 0, len(blocks)
        while i < n:
            kind, payload = blocks[i]

            if self.skip_until_level is not None:
                if kind == "h" and payload[0] <= self.skip_until_level:
                    self.skip_until_level = None
                else:
                    i += 1
                    continue

            if kind == "caption":
                what, num, caption, landscape = payload
                nxt = blocks[i + 1] if i + 1 < n else (None, None)
                note, step = None, 1
                if nxt[0] == "p" and i + 2 < n and blocks[i + 2][0] in ("fence", "table"):
                    note, nxt, step = nxt[1], blocks[i + 2], 2

                if what == "Figure" and nxt[0] == "fence":
                    self.figure(num, caption, note, landscape)
                    i += step + 1
                    continue
                image = build.IMAGE_RE.match(nxt[1]) if nxt[0] == "p" else None
                if what == "Figure" and image:
                    self.figure(num, caption, None, landscape, image)
                    i += 2
                    continue
                if what == "Table" and nxt[0] == "table":
                    self.table_figure(num, caption, nxt[1], note)
                    i += step + 1
                    continue

                self.missing_captions.append("%s %s" % (what, num))
                h = self.doc.add_heading(level=3)
                h.alignment = WD_ALIGN_PARAGRAPH.CENTER
                label = "Fig. %s." % num if what == "Figure" else "Table %s" % num
                h.add_run(label + " ")
                add_inline(h, caption)
                # h3.orphan-caption overrides h3's italic to normal and sets the
                # whole line, not just the label, in small caps.
                for run in h.runs:
                    run.italic = False
                    run.font.size = Pt(10)
                    run.font.small_caps = True
                    set_letter_spacing(run, 0.5)   # 0.05em at 10pt
                i += 1
                continue

            if kind == "h":
                level, text = payload
                key = re.sub(r"\s+", " ", text).strip().lower()

                if self.front and level == 2:
                    self.front_heading(text)
                    if key == CONTENTS_HEADING:
                        add_toc_field(self.doc)
                        self.skip_until_level = level
                    i += 1
                    continue

                if build.is_part(text):
                    if self.front:
                        number_section(self.doc.add_section(WD_SECTION.NEW_PAGE), "decimal", 1)
                        self.front = False
                        new_page = False
                    else:
                        new_page = True
                    h = self.doc.add_heading(level=min(level, 9))
                    h.paragraph_format.page_break_before = new_page
                    h.alignment = WD_ALIGN_PARAGRAPH.CENTER
                    add_inline(h, text)
                    for run in h.runs:
                        set_letter_spacing(run, 1.82)   # 0.14em at 13pt
                    i += 1
                    continue

                if level == 1:
                    # h1 { break-before: page }, except right after a PART
                    # divider, which already put the chapter on a fresh page
                    # (.part-title + h1 { break-before: avoid }).
                    prev = blocks[i - 1] if i > 0 else (None, None)
                    after_part = prev[0] == "h" and build.is_part(prev[1][1])

                h = self.doc.add_heading(level=min(level, 9))
                if key in ("figures", "figures and tables"):
                    leave_out_of_contents(h)
                if level == 1:
                    h.alignment = WD_ALIGN_PARAGRAPH.CENTER
                    h.paragraph_format.page_break_before = not after_part
                add_inline(h, text)
                if level == 1:
                    for run in h.runs:
                        set_letter_spacing(run, 0.15)   # 0.01em at 15pt
                i += 1
                continue

            if kind == "p":
                p = self.doc.add_paragraph()
                if self.on_signature_page:
                    payload = payload.replace(":** ", ":**\t", 1)
                add_inline(p, payload)
                if REFERENCE_ENTRY.match(payload):
                    set_reference(p)
                if self.on_signature_page:
                    p.paragraph_format.left_indent = Mm(66)
                    p.paragraph_format.first_line_indent = Mm(-66)
                    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
                    p.paragraph_format.space_after = Pt(24)
                    for run in p.runs:
                        run.font.size = Pt(13)
            elif kind == "table":
                add_table(self.doc, payload)
                head = parse_table_rows(payload)[0] or []
                if self.front and head[1:] == ["Title", "Page"]:
                    refer_to_pages(self.doc.tables[-1], head[0])
            elif kind == "fence":
                lang, src = payload
                if lang == "mermaid":
                    self.diagram_picture(False)
                else:
                    p = self.doc.add_paragraph(src)
                    for run in p.runs:
                        run.font.name = "Consolas"
                        run.font.size = Pt(9)
            elif kind == "quote":
                p = self.doc.add_paragraph(style="Intense Quote")
                set_left_border(p)
                add_inline(p, " ".join(payload))
            elif kind == "ul":
                for item in payload:
                    add_inline(self.doc.add_paragraph(style="List Bullet"), item)
            elif kind == "ol":
                add_numbered_list(self.doc, payload)
            # "hr": no docx equivalent worth the XML; the following heading
            # already carries the section break visually.
            i += 1


def capture_diagrams(html_path, out_dir, timeout=300):
    """Screenshot every rendered Mermaid diagram, in document order, as diagram-NNN.png.

    Numbering has to match DocxBuilder.diagram_picture()'s counter exactly: both
    walk the diagrams in source order, one via the DOM, one via parse_blocks.
    """
    executable = printer.find_browser()
    directory = os.path.dirname(html_path)
    with printer.LocalServer(directory) as server:
        url = server.url(os.path.basename(html_path))
        with devtools.Browser(executable, timeout=timeout) as page:
            # Twice the CSS-pixel resolution the print path uses, since a
            # screen-resolution screenshot looks soft next to Times body text.
            page.call("Emulation.setDeviceMetricsOverride",
                      width=1240, height=1754, deviceScaleFactor=2, mobile=False)
            page.open_page(url)
            if not page.wait_for("document.body && document.body.dataset.diagrams",
                                  seconds=timeout):
                raise RuntimeError("the diagrams never finished drawing")
            state = page.evaluate("document.body.dataset.diagrams")
            if state != "rendered":
                raise RuntimeError("the diagrams did not all render (state: %s): %s" % (
                    state, page.evaluate("document.body.dataset.diagramErrors")))
            count = int(page.evaluate("document.querySelectorAll('.diagram').length") or 0)
            for idx in range(count):
                box_json = page.evaluate(
                    "(function(){"
                    "var el=document.querySelectorAll('.diagram')[%d];"
                    "var r=el.getBoundingClientRect();"
                    "return JSON.stringify({x:r.x,y:r.y,width:r.width,height:r.height});"
                    "})()" % idx)
                box = json.loads(box_json)
                if box["width"] <= 0 or box["height"] <= 0:
                    continue
                result = page.call(
                    "Page.captureScreenshot", format="png", captureBeyondViewport=True,
                    clip={"x": box["x"], "y": box["y"], "width": box["width"],
                          "height": box["height"], "scale": 1})
                data = result.get("data")
                if not data:
                    continue
                out_path = os.path.join(out_dir, "diagram-%03d.png" % (idx + 1))
                with open(out_path, "wb") as fh:
                    fh.write(base64.b64decode(data))
    return count


def new_document():
    document = Document()
    properties = document.core_properties
    properties.title = ("Design, Development and Evaluation of a Requirements-Traceable, Reusable Alumni Management "
                        "Platform for Resource-Constrained Institutions: The GHCAA Case")
    properties.author = "Md Habibur Rahman"
    properties.comments = ""
    section = document.sections[0]
    section.page_width = Mm(210)
    section.page_height = Mm(297)
    section.top_margin = Inches(0.65)
    section.bottom_margin = Inches(0.65)
    section.left_margin = Inches(1.10)
    section.right_margin = Inches(0.65)

    normal = document.styles["Normal"]
    normal.font.name = "Times New Roman"
    normal.font.size = Pt(BODY_PT)
    normal.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    normal.paragraph_format.line_spacing = 1.15
    normal.paragraph_format.space_after = Pt(4)

    # (size, bold, italic, space_before, space_after) per ieee-print.css:
    # h1..h4 share font-weight: bold, margin: 0 0 0.5em, overridden per level below.
    heading_rules = {
        0: (25, True, False, None, None),
        1: (14, True, False, Pt(0), Pt(10)),
        2: (BODY_PT, True, False, Pt(9), Pt(3)),
        3: (11, True, True, Pt(7), Pt(2.5)),
        4: (11, False, True, Pt(6), Pt(2.5)),
    }
    for level, (size, bold, italic, space_before, space_after) in heading_rules.items():
        style_name = "Title" if level == 0 else "Heading %d" % level
        if style_name in document.styles:
            style = document.styles[style_name]
            style.font.name = "Times New Roman"
            # The template's headings carry theme fonts and a blue that win over the name.
            fonts = style.element.rPr.rFonts
            for name in [n for n in fonts.attrib if n.endswith("Theme")]:
                del fonts.attrib[name]
            style.font.color.rgb = RGBColor(0, 0, 0)
            style.font.size = Pt(size)
            style.font.bold = bold
            style.font.italic = italic
            if space_before is not None:
                style.paragraph_format.space_before = space_before
            if space_after is not None:
                style.paragraph_format.space_after = space_after

    # Looks like a section heading, but at body level, which the contents field skips.
    # Word's own contents styles inherit wide spacing and take the list to five pages.
    for name, before, indent in (("toc 1", 3, 0), ("toc 2", 0, 12)):
        entry = document.styles.add_style(name, WD_STYLE_TYPE.PARAGRAPH, builtin=True)
        entry.base_style = normal
        entry.paragraph_format.line_spacing = 1.0
        entry.paragraph_format.space_before = Pt(before)
        entry.paragraph_format.space_after = Pt(0)
        entry.paragraph_format.left_indent = Pt(indent)

    figures = document.styles.add_style("Figures Heading", WD_STYLE_TYPE.PARAGRAPH)
    figures.base_style = document.styles["Heading 2"]
    level = OxmlElement("w:outlineLvl")
    level.set(qn("w:val"), "9")
    figures.element.get_or_add_pPr().append(level)

    if "Intense Quote" in document.styles:
        quote = document.styles["Intense Quote"]
        quote.font.size = Pt(BODY_PT)

    return document


def write_docx(output, keep_diagrams=False):
    diagrams_dir = tempfile.mkdtemp(prefix="book-docx-diagrams-")
    html_dir = tempfile.mkdtemp(prefix="book-docx-html-")
    try:
        html_path = os.path.join(html_dir, "book.html")
        renderer, _ = build.write_html(html_path)
        print("captured %d diagram(s) into %s" % (
            capture_diagrams(html_path, diagrams_dir), diagrams_dir))

        document = new_document()
        builder = DocxBuilder(document, diagrams_dir)

        for name in build.CHAPTERS:
            path = os.path.join(BOOK, name)
            with io.open(path, encoding="utf-8") as fh:
                lines = [build.substitute(line) for line in fh.readlines()]
            builder.render(build.parse_blocks(lines))

        document.save(output)
        return builder
    finally:
        shutil.rmtree(html_dir, ignore_errors=True)
        if keep_diagrams:
            print("diagram images kept at %s" % diagrams_dir)
        else:
            shutil.rmtree(diagrams_dir, ignore_errors=True)


def main(argv=None):
    for handle in (sys.stdout, sys.stderr):
        try:
            handle.reconfigure(encoding="utf-8", errors="replace")
        except (AttributeError, ValueError):
            pass
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("-o", "--output",
                    default=os.path.join(BOOK, "GHCAA-Documentation-Book.docx"))
    ap.add_argument("--keep-diagrams", action="store_true",
                    help="do not delete the captured diagram PNGs afterwards (for debugging)")
    args = ap.parse_args(argv)

    builder = write_docx(args.output, args.keep_diagrams)

    print("wrote %s (%.0f KB)" % (args.output, os.path.getsize(args.output) / 1024.0))
    print("  figures : %d captioned, %d diagrams" % (builder.figures, builder.diagram_index))
    print("  tables  : %d captioned" % builder.tables)
    if builder.missing_captions:
        print("  captions with no artefact beneath them: %s"
              % ", ".join(builder.missing_captions))
    return 0


if __name__ == "__main__":
    sys.exit(main())
