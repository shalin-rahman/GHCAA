"""Print the page numbers onto the finished PDF.

Chrome counts every sheet from 1 and cannot restart, so its own footer cannot
number the front matter in Roman and the body from Arabic 1. The PDF is printed
without a footer and the numbers are added here. Needs PyMuPDF:

    python -m pip install pymupdf
"""

import os

UNPRINTED = 2  # the cover and the title page are counted but carry no number
FONT, SIZE = "tiro", 9  # Times Roman, one of the fonts every PDF viewer holds
BASELINE = 26  # points above the foot of the sheet, inside the bottom margin
ROMAN = ((100, "c"), (90, "xc"), (50, "l"), (40, "xl"), (10, "x"), (9, "ix"),
         (5, "v"), (4, "iv"), (1, "i"))


def roman(number):
    out = ""
    for value, letters in ROMAN:
        while number >= value:
            out += letters
            number -= value
    return out


def label(physical, body_start):
    """What sheet number `physical` prints, given the sheet the body opens on."""
    if physical >= body_start:
        return str(physical - body_start + 1)
    return "" if physical <= UNPRINTED else roman(physical)


def stamp(pdf_path, body_start):
    """Write the label at the foot of every page and set the viewer's page labels."""
    import fitz

    width = fitz.Font(FONT)
    part = pdf_path + ".part"
    with fitz.open(pdf_path) as doc:
        for index, page in enumerate(doc):
            text = label(index + 1, body_start)
            if not text:
                continue
            # Chrome leaves its own scale in force at the end of a page.
            page.wrap_contents()
            left = (page.rect.width - width.text_length(text, SIZE)) / 2
            page.insert_text((left, page.rect.height - BASELINE), text,
                             fontname=FONT, fontsize=SIZE)
        rules = [{"startpage": body_start - 1, "prefix": "", "style": "D", "firstpagenum": 1}]
        if body_start > 1:
            rules.insert(0, {"startpage": 0, "prefix": "", "style": "r", "firstpagenum": 1})
        doc.set_page_labels(rules)
        doc.save(part)
    os.replace(part, pdf_path)
