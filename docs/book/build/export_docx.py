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
import os
import re
import shutil
import sys
import tempfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import build
import devtools
import printer

from docx import Document
from docx.enum.section import WD_SECTION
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
    instr.text = 'TOC \\o "1-3" \\h \\z \\u'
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
        run.font.size = Pt(9)


def fit_columns(table, rows, total=180.0):
    """Share the text width between columns: the longest word first, then by content."""
    plain = [[re.sub(r"[`*]", "", c) for c in r] for r in rows]
    cols = [[r[i] for r in plain if i < len(r)] for i in range(len(table.columns))]
    low = [min(40.0, 5.5 + 1.5 * max(len(w) for c in col for w in (c.split() or [""])))
           for col in cols]
    if sum(low) > total:
        low = [w * total / sum(low) for w in low]
    want = [max(l, 5.5 + 1.35 * max(len(c) for c in col)) for l, col in zip(low, cols)]
    extra = [(w - l) ** 0.7 for w, l in zip(want, low)]
    if sum(extra) == 0:
        extra = [1.0] * len(low)
    spare = total - sum(low)
    widths = [l + spare * e / sum(extra) for l, e in zip(low, extra)]
    table.autofit = False
    for column, width in zip(table.columns, widths):
        column.width = Mm(width)
    for index, row in enumerate(table.rows):
        props = row._tr.get_or_add_trPr()
        props.append(OxmlElement("w:cantSplit"))
        if index == 0:
            props.append(OxmlElement("w:tblHeader"))
        for cell, width in zip(row.cells, widths):
            cell.width = Mm(width)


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
    for source_row in body:
        row = table.add_row().cells
        for cell, text in zip(row, source_row):
            add_inline(cell.paragraphs[0], text)
            compact_cell(cell)
    fit_columns(table, ([head] if head else []) + body)
    gap = document.add_paragraph().paragraph_format
    gap.space_after = Pt(0)
    gap.line_spacing = Pt(5)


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
            self.doc.add_picture(path, width=Inches(7.05 if landscape else 6.85))
            self.doc.paragraphs[-1].alignment = WD_ALIGN_PARAGRAPH.CENTER
        else:
            p = self.doc.add_paragraph()
            p.add_run("[diagram %d could not be captured]" % self.diagram_index).italic = True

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
        self.doc.paragraphs[-1].alignment = WD_ALIGN_PARAGRAPH.CENTER

    def figure(self, num, caption, note, landscape, image=None):
        if image:
            self.screenshot_picture(image)
        else:
            self.diagram_picture(landscape)
        self.note(note)
        cap = self.doc.add_paragraph()
        cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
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
        h.paragraph_format.page_break_before = not self.fresh_page
        h.paragraph_format.space_before = Pt(0)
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
                    else:
                        self.doc.add_page_break()
                    h = self.doc.add_heading(level=min(level, 9))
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
                    if not after_part:
                        self.doc.add_page_break()

                h = self.doc.add_heading(level=min(level, 9))
                if level == 1:
                    h.alignment = WD_ALIGN_PARAGRAPH.CENTER
                add_inline(h, text)
                if level == 1:
                    for run in h.runs:
                        set_letter_spacing(run, 0.15)   # 0.01em at 15pt
                i += 1
                continue

            if kind == "p":
                p = self.doc.add_paragraph()
                add_inline(p, payload)
                if self.on_signature_page:
                    p.alignment = WD_ALIGN_PARAGRAPH.LEFT
                    p.paragraph_format.space_after = Pt(24)
                    for run in p.runs:
                        run.font.size = Pt(13)
            elif kind == "table":
                add_table(self.doc, payload)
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
                for item in payload:
                    add_inline(self.doc.add_paragraph(style="List Number"), item)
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
    section = document.sections[0]
    section.page_width = Mm(210)
    section.page_height = Mm(297)
    section.top_margin = Mm(15)
    section.bottom_margin = Mm(17)
    section.left_margin = Mm(15)
    section.right_margin = Mm(15)

    normal = document.styles["Normal"]
    normal.font.name = "Times New Roman"
    normal.font.size = Pt(BODY_PT)
    normal.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    normal.paragraph_format.line_spacing = 1.0
    normal.paragraph_format.space_after = Pt(4)

    # (size, bold, italic, space_before, space_after) per ieee-print.css:
    # h1..h4 share font-weight: bold, margin: 0 0 0.5em, overridden per level below.
    heading_rules = {
        0: (25, True, False, None, None),
        1: (14, True, False, Pt(0), Pt(10)),
        2: (BODY_PT, True, False, Pt(9), Pt(3)),
        3: (10.5, True, True, Pt(7), Pt(2.5)),
        4: (10.5, False, True, Pt(6), Pt(2.5)),
    }
    for level, (size, bold, italic, space_before, space_after) in heading_rules.items():
        style_name = "Title" if level == 0 else "Heading %d" % level
        if style_name in document.styles:
            style = document.styles[style_name]
            style.font.name = "Times New Roman"
            style.font.size = Pt(size)
            style.font.bold = bold
            style.font.italic = italic
            if space_before is not None:
                style.paragraph_format.space_before = space_before
            if space_after is not None:
                style.paragraph_format.space_after = space_after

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
