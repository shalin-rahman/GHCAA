# Documentation book — sources and build

The dissertation text lives here as plain Markdown, one file per chapter. Presentation is not baked
into the sources: IEEE conventions (caption above tables, caption below figures, chapter page breaks,
figure and table numbering labels) are applied at build time by `build/build.py`, so the Markdown
stays readable and diffable.

The rule this directory is maintained under is that **the book is deliverable at every commit**. A
build either reports `status : clean, ready to deliver` or names what is wrong. Nothing is left in a
state that only the author knows how to finish.

## Contents

| File | Part |
|---|---|
| `00-front-matter.md` | Cover, title page, signature page, declaration, acknowledgements, abstract, contents, lists of tables and figures, abbreviations |
| `01-introduction.md` | Part I, Chapter 1 — Introduction |
| `02-literature-review.md` | Part I, Chapter 2 — Literature and systems review |
| `03-requirements.md` | Part I, Chapter 3 — Requirements engineering |
| `04-methodology.md` | Part II, Chapter 4 — Methodology |
| `05-system-analysis.md` | Part II, Chapter 5 — System analysis and behavioural modelling |
| `06-architecture.md` | Part II, Chapter 6 — System architecture and design |
| `07-implementation.md` | Part III, Chapter 7 — Implementation |
| `08-security.md` | Part III, Chapter 8 — Security, Privacy and Trust |
| `09-verification.md` | Part III, Chapter 9 — Verification, Validation and Quality Assurance |
| `10-deployment.md` | Part III, Chapter 10 — Deployment and Operations |
| `11-project-management.md` | Part III, Chapter 11 — Project Management |
| `12-results.md` | Part IV, Chapter 12 — Results |
| `13-conclusion.md` | Part IV, Chapter 13 — Conclusion |
| `99-references.md` | IEEE numbered bibliography and the Association's governing documents |
| `99-appendices.md` | Appendix A, the requirements and domain constraints as short tables; Appendix B, the traceability matrix |
| `supplement-requirements.md` | The full requirements catalogue: every requirement in full, use cases, acceptance criteria, specification defects, the matrix and the data dictionary. Printed as its own PDF, not bound in the book |

Every chapter is written and no `*[` placeholder is open. The appendices are printed after the References and
count towards the page limit. Their tables carry no caption number and are cited by section, as "Appendix A.1".

The bound order is fixed by the `CHAPTERS` list at the top of `build/build.py`. Adding a chapter means
adding its filename there; the builder does not glob the directory, so a stray draft cannot wander
into the book by accident.

## The tools

| Command | What it does |
|---|---|
| `python docs/book/build/build.py` | builds the HTML and runs every source check |
| `python docs/book/build/build.py --pdf` | the same, then measures A4 fit, prints the PDF with page numbers, and fills the Page columns from it |
| `python docs/book/build/export_docx.py` | builds a Word file, `GHCAA-Documentation-Book.docx`, from the same chapter sources |
| `powershell -File docs/book/build/word_pdf.ps1 <book.docx> <book.pdf>` | opens the Word file in Word, fills the contents and page numbers, saves it and its PDF, and prints the page each chapter starts on. Needs Word |
| `python docs/book/build/traceability.py --check` | compares the traceability matrix in Appendix B with the test tags in the tree |
| `python -m pytest -q docs/book/build` | runs the tests of these scripts. `test_appendices.py` guards the appendix tables and `test_table_widths.py` the column widths of the Word file |
| `python docs/book/build/export_presentation.py` | writes `docs/presentation`: the FR/NFR list, taken from Appendix A and `supplement-requirements.md`, and the SRS as print PDFs |
| `python docs/book/build/renumber.py --apply` | renumbers figures and tables into bound order and rebuilds the contents and the front-matter lists |
| `python docs/book/build/prose.py refs` | checks every section reference: none broken, and each names what is at the destination. Prints the destination title beside every reference, which is how a reference that resolves to the wrong section is caught |
| `python docs/book/build/prose.py prose 03` | lists the sentences in a chapter likely to need a second reading. A filter for a human pass, not a gate |
| `python docs/book/build/tracker_page.py` | writes `tracker.html`, a filterable view of every open item in `docs/TODO.md`. Generated, git-ignored, republish after a tracker change |
| `python docs/book/build/wbs.py` | regenerates Chapter 11 evidence from git and `docs/TODO.md`: component durations, the critical path, task counts, and how the work arrived. `--check` fails if a component has no commits or no tracker areas; `--sync` writes a `<!-- wbs: ... -->` marker into any tracker area that has none, so a newly added area maps itself |

Python 3 only — no pandoc, no Node packages, no `node_modules`. The PDF step additionally needs
Chrome or Edge, which it finds by itself (override with the `BOOK_BROWSER` environment variable).
The docx export needs the same browser, for the same reason: a Mermaid diagram only exists as a
rendered SVG once a browser has drawn it (see "What the docx carries" below), so it opens the built
HTML in headless Chrome/Edge and screenshots each diagram rather than converting markup that was
never there. Its one added dependency is `python-docx`; it does not use pandoc or LibreOffice, and
none of `build.py`'s other outputs change because of it.

`PyMuPDF` is needed for the PDF. It reads page numbers back out of the printed copy to fill the contents and
the two lists, and it stamps the page numbers. Without it the build reports a defect.

### What the PDF carries

- page numbers as the department's sample sets them: none on the cover and title page, lower-case
  Roman through the front matter, Arabic from 1 at Chapter 1. Chrome has one footer template for all
  pages, so the PDF is printed without one and `build/folio_stamp.py` writes the numbers in
  afterwards. This needs `PyMuPDF`; without it the build reports a defect
- background graphics, so table rules and shaded cells print as designed
- A4 portrait throughout; an A4 landscape page is available for a figure that cannot fit
- page numbers in the Table of Contents, read back from the
  printed copy and re-verified after the reprint

### What the docx carries

- every chapter, in bound order, with heading levels, figure/table captions, body text and inline
  formatting carried over from the same parser `build.py` uses
- a native Word field for the table of contents (right-click it, Update Field) instead of the PDF's
  hand-filled page numbers, since a docx paginates differently on every reader's machine
- every Mermaid diagram as an embedded PNG, screenshotted from the rendered page at twice the print
  step's resolution, since a docx cannot hold the CDN-drawn SVG live the way the HTML does

- the same page numbering as the PDF, as Word page-number fields in three sections

The Word file is the reference for length and layout. The whole file, from the cover to the last appendix page, is
at most 78 pages, counted in Word (owner, 1 January 2027). Body and tables are 11pt with 1.15 spacing. Margins are
1.10 inch on the left and 0.65 inch on the other three sides. They are set in `@page` in `build/ieee-print.css`, in
`margins_mm` in `build/devtools.py` and in `export_docx.py`, and the three must match. The Chrome PDF paginates differently, so its page count is
not the one to quote. The PDF handed in is the one saved from Word.

The front pages follow `sample_book/Project Report Template.docx`: its order, headings and title-page
wording. A grey cover is added before the title page. The declaration and abbreviations are
not in the sample. The glossary was dropped on 31 December 2026. Contributions are in Section 1.9 and research ethics
in Sections 4.8 and 8.9.
There is no running head.

## Building

```
python docs/book/build/build.py                    # single-column manuscript (default)
python docs/book/build/build.py --two-column       # IEEE Transactions two-column layout
python docs/book/build/build.py -o path/out.html   # choose the output path
python docs/book/build/build.py --audit            # measure A4 fit, do not print
python docs/book/build/build.py --pdf              # HTML, A4 audit, then the PDF
python docs/book/build/build.py --pdf --strict     # the same, non-zero exit on any defect
python docs/book/build/build.py --pdf --strict --no-placeholders   # the submission gate
```

Output defaults to `docs/book/GHCAA-Documentation-Book.html` (self-contained, stylesheet embedded)
and `docs/book/GHCAA-Documentation-Book.pdf`.

A clean run reports:

```
  layout    : single-column
  figures   : 20 captioned, 17 diagrams
  tables    : 18 captioned
  measured  : 47 figures and tables laid out
  pages     : whole file, limit 78
  status    : clean, ready to deliver
```

If a caption has no table or figure beneath it, the build lists it on a "captions with no artefact
beneath them" line. Any name on that line is a caption that has drifted away from its artefact, and
the build reports it as a defect. `build/lint.py:ALLOWED_ORPHANS` holds the names allowed to stay
without an artefact.

`--strict` is the gate to run after every edit: it fails on any lint finding, any drifted caption
and any figure that will not print on A4. Open placeholders and not-yet-cited references are always
listed but do not fail it, because a chapter in progress legitimately carries both. Add
`--no-placeholders` for the copy being handed in, which must carry neither.

## Making the PDF

`--pdf` does what the manual route did, without the manual steps. It serves the built HTML from
`http://127.0.0.1` on a spare port, drives headless Chrome or Edge over it, and prints A4 with the
browser's own headers and footers off. The local server exists because Chrome refuses ES-module
imports from `file://` and Mermaid is an ES module.

Before printing, the same browser measures the page and refuses to print if the diagrams did not all
draw, naming the ones that failed. That check exists because a Mermaid syntax error used to leave a
figure printed as a box of source, which is easy to miss in a hundred-page document.

To print by hand instead — open the HTML in Chrome or Edge and use Save as PDF, paper size A4,
margins Default, scale 100%, headers and footers off. Wait for the diagrams to draw first: the body
carries `data-diagrams="rendered"` when they are done, `partial` if some failed, `source` if Mermaid
could not load at all. Firefox and Safari honour `break-inside` and `column-span` less faithfully, so
figures and wide tables may split across pages; use Chrome or Edge for a copy that will be submitted.

## Fitting A4

Every diagram is scaled at view time to fit inside one page, which is why no figure splits across a
page break. The fit is computed in JavaScript rather than left to CSS because the landscape page is
wider than anything the screen preview can show, so its scale has to be calculated:

- portrait figures fit 165 x 224 mm (the A4 text block, less room for the caption)
- landscape figures fit 257 x 148 mm
- a diagram smaller than its box is left at its natural size, never enlarged, to hold the
  page budget set in the outline (at most 78 Word pages for the whole file)

`--audit` then reports any figure or table that still does not work on paper, in five kinds:

- **too wide** — it runs past the text block, so the edge would be cut
- **too tall** — it cannot fit a page and is not marked breakable
- **labels too small** — it fits, but only by shrinking its labels below 7pt
- **labels overprinted** — two labels sit on top of each other, so neither reads
- **labels clipped** — a title or label is wider than the drawing and is cut off at the frame

The last two are about the words rather than the box, and neither is visible in the page count or the
figure size. Mermaid overprints whenever two chart points share a coordinate or two edges join the
same pair of nodes: give the points distinct positions, or replace the pair of arrows with one
double-headed arrow whose label says which flow goes which way. It clips whenever a `title` or a
point label is wider than the chart, because the viewBox is sized from the drawing and everything
outside it is simply cut: shorten the title, or drop it and let the figure caption carry the name.

The last one is the common one, and marking it `{landscape}` is usually the wrong fix. A diagram is
too small because its shape does not match the page: a fan-out tree drawn `TB` grows sideways, a
process chain drawn `LR` grows sideways, and either way the page has to shrink it to fit the width
while most of the page height goes unused. The fixes, in the order to try them:

1. **Turn it.** A fan-out tree wants `flowchart LR`; a step chain or pipeline wants `flowchart TB`.
   The audit prints the diagram's wide-to-tall ratio against the ~0.78 the portrait page wants and
   the ~1.74 the landscape page wants.
2. **Shorten the labels.** Diagram width is set by the longest label, not by the node count. Break
   labels with `<br/>` and cut words that carry nothing.
3. **Stack what sits side by side.** `direction TB` inside a subgraph, or invisible links (`~~~`)
   between nodes, turn a row into a column. Mermaid ignores `direction` on a subgraph that has edges
   crossing its boundary, so check the result rather than assuming.
4. **Split it.** Four entity-relationship sub-models print better than one diagram of forty-nine
   tables. Splitting is not a compromise; a diagram nobody can read conveys nothing.
5. **Set it as a table.** Some artefacts are tabular in the first place, such as a set of class cards.
6. **Only then, `{landscape}`.** It buys 257mm of width and costs a page of its own. Word gives
   a landscape figure no more width than a portrait one, so its labels print smaller there than the
   build reports. No figure uses it now; Figure 6.1 was reshaped to fit portrait.

Close the PDF before building. A viewer holding `GHCAA-Documentation-Book.pdf` open locks the file;
the build now stops and says so, because the older behaviour was worse — it fell back to the
command-line switch and produced a copy with no page numbers and no background graphics.

After a figure is added, dropped, moved or turned into a table, run
`python docs/book/build/renumber.py --apply`. It relabels captions in bound order, rewrites every mention in the body and rebuilds the contents. It refuses to run while two captions share a label, because
a mention of that label would be ambiguous.

## What the build checks

`build/lint.py` runs on every build. All of it reports a file and a line.

| Check | What fails it |
|---|---|
| outline drift | a section in a chapter and not in the outline, or the reverse, or the two in a different order, or a chapter retitled in one alone |
| wrapped numbers | a sentence number at the start of a line, such as "2025.", which Markdown turns into a list |
| tone | a word or opener the house style rules out (the list is `BANNED` in `lint.py`) |
| section signs | `§9.4` in running text, "Section 9.4" in brackets or a table, a space after the sign, or a repeated sign where `§§` is due |
| n-dashes | an n-dash anywhere; ranges and compound words take a plain hyphen, "pp. 75-105" |
| numbering | a figure or table number used twice, or a chapter's numbering with a gap in it |
| forward references | an artefact printed before the body has named it, which IEEE does not allow |
| citations | a `[n]` marker with no entry in `99-references.md` |
| uncited references | an entry nothing cites yet; a defect for a finished copy |
| placeholders | every `*[` paragraph still open, counted per file; listed line by line under `--no-placeholders` |
| drifted captions | a caption with no artefact under it that is not in the allowed set |

The reference list is exempt from the tone check: it is titles and journal names, not the author's
prose. Headings, tables and code fences are exempt too.

### The outline and the chapters are one structure

`docs/DOCUMENTATION_BOOK_OUTLINE.md` is the approved structure and `docs/book/*.md` is what gets
bound. They are two views of the same thing, so **a change to either is a change to both**: add a
section to a chapter and add its bullet to the outline; renumber, retitle, reorder or drop a section
in the outline and do the same in the chapter. This is not a convention to remember — `lint.py`
compares them on every build and `--strict` fails on any disagreement, in either direction,
including a difference in order alone.

## Diagrams

Diagrams are Mermaid, written as fenced ` ```mermaid ` blocks. The builder emits them as
`<pre class="mermaid">` and loads Mermaid 11 as an ES module from jsDelivr at view time, so the
repository carries no rendering toolchain and needs a network connection the first time a build is
opened.

Each diagram is rendered on its own rather than in one batch call, so a syntax error in one costs one
figure and is reported by caption, instead of silently dropping every diagram in the book back to
source. Diagram type settings (font size, spacing, ER layout direction) are set once in `build.py`
so every figure comes out at one scale.

Two Mermaid traps worth knowing, both of which have already cost a figure here:

- a semicolon ends a statement, so a note or label containing one is cut in half
- an unquoted `/` or `:` in a label is read as syntax; quote any label with punctuation in it

## Markdown conventions the builder understands

- `# Heading` starts a chapter and forces a page break; the first one does not.
- A heading of the form `### Figure 3.1 — Caption text` or `### Table 3.1 — Caption text` becomes a
  caption. The builder attaches it to the Mermaid block or table that follows, placing it below a
  figure and above a table, and will absorb one intervening lead-in paragraph as a note.
- A figure caption ending `{landscape}` (e.g. `### Figure 3.1 — Caption text {landscape}`)
  is set on its own A4 landscape page. See "Fitting A4" above for when that is the right call.
- A paragraph beginning `*[` is treated as an author placeholder and rendered highlighted, so that
  nothing provisional can reach a printed copy unnoticed. `*[` anywhere else in a line, including
  inside a table cell, is reported by the build even though it is not highlighted.
- `{{build-month-year}}` and `{{build-date}}` are filled in at build time, so the title page carries
  the date the copy was printed rather than one nobody remembered to update.
- Tables longer than fourteen rows are allowed to break across pages; shorter ones are kept whole.
- Blockquotes are used for user stories and acceptance criteria.

## House style

Every chapter follows the three rules below.

**IEEE conventions.** Numeric citation markers in square brackets, resolved against the single
book-wide list in `99-references.md` — numbers are assigned in order of first appearance across the
whole book and are never renumbered to suit one chapter, so append new entries at the end. Standards
cited by designation and year of the edition consulted. Figures numbered per chapter with the caption
below; tables numbered per chapter with the caption above; every figure and table named in the body
before it appears, and listed in the front matter. Both of those last two are enforced by the build,
not left to attention. Cross-references by section number, never by page or by "the section
above". Running text spells the word out, "Section 9.4" and "Sections 9.4 and 9.5". The section sign is
for brackets, footnotes and tables, "(§9.4)" and "(§§9.4 and 9.5)", with no space after it. The contents list
carries the bare number, which is the convention a reader expects there.

**Tone.** Plain declarative English, British spelling, first person singular where the author is the
one who did the thing. Vary sentence length. State what was done and what happened; do not editorialise
about how significant it was. Prefer a concrete figure from the repository over a general claim — 449
endpoints, not "a comprehensive API". Name the limits explicitly: where something was not measured,
not tested, or not achieved, say so in the sentence rather than in a hedge. No bullet lists standing in
for argument, no three-adjective build-ups, and none of the vocabulary in `lint.py:BANNED`. Nothing in
this book should read as though it were generated: no filler openers, no restating the obvious, no
sentence whose only work is to announce that the next sentence is important.

**Honesty rule.** Nothing enters the text that is not in the repository, the governing documents, or a
cited source. Anything else is a bracketed placeholder beginning `*[`, which the builder renders
highlighted and lists after every build. Where a number is reported, name the artefact it came from —
a log file, a test run, a commit range — so an examiner can check it. Figures included: a diagram
states what the code does, and where the two disagree the code is right.

**Keeping the numbers true.** Repository figures quoted in the text go stale as the code moves. These
were re-taken on 1 January 2027 against the tree: 94 `DbSet` properties, 82 Fluent API configuration
classes, 49 enumerations in `GHCAA.Domain`, 449 endpoint attributes (192 GET, 190 POST, 30 PUT, 32 DELETE, 5 PATCH)
in 50 controller files that hold 51 classes, 64 interfaces under `GHCAA.Application/Interfaces`, 60 classes
named `*Service` in `GHCAA.Infrastructure/Services`, the baseline and 46 later migrations under
`GHCAA.Infrastructure/Data/Migrations/PgSql`, 127 web files with a component and 4,010 lines of `styles.scss`. The test
suites hold 2,112 backend test methods with 519 case rows, 146 web spec files, 32 end-to-end and visual files, and
85 mobile test files with 473 cases. Chapter 11 keeps the 432 endpoints and 93 entity sets of 21 December 2026 where the
function-point sum uses them, with that date. `lint.py` compares the structure counts with the tree on every
build. Re-take the rest before submission with the commands in `docs/PROJECT_MAP.md` and the test suites.

The Chapter 11 figures come from two dated counts. Size and effort (endpoints, entity sets, line
counts) are of 21 December 2026. Tasks, work packages and commit-days are of 30 December 2026, from
`python docs/book/build/wbs.py`. The chapter and the outline's Chapter 11 block must quote the same
counts. Re-run and refresh both together.

## Before submission

Every author placeholder is closed. The build reports none, and
`python docs/book/build/build.py --pdf --strict --no-placeholders` passes.

The gates:

| Gate | Adds |
|---|---|
| `--strict` | fails on any defect: lint finding, drifted caption, A4 problem. Run after every edit |
| `--strict --no-placeholders` | also fails while any `*[` placeholder is open. Passes now |
| `--strict --final` | also fails while any reference in the list is uncited |

Two standards in use have been revised since the work was done: ISO/IEC 25010:2011 by the 2023
edition, which renames usability and portability and adds safety, and OWASP ASVS 4.0.3 by 5.0.0. Both
are cited by the edition the work was carried out against, with the successor named and the
consequence stated in Section 2.8, on security baselines, and Section 4.5, on the evaluation strategy. Do not
restate a conformance claim under a newer edition, and do not reclassify the NFR taxonomy to the
2023 model, because the identifiers run through the whole book.

Participants and officers are identified by office, never by name. They are identifiable members of a
small association who agreed verbally; Section 4.8 gives the reasoning.

`docs/materials/` holds the Pressman slide sets and a precedence-diagram exercise used while writing.
It is git-ignored, being third-party copyrighted teaching material. Cite Pressman and Maxim's 8th
edition, reference [44]; nothing is quoted from the slides.

Then run `python docs/book/build/build.py --pdf --strict --no-placeholders`, export the Word file, save its PDF with
`word_pdf.ps1` last, because the build writes the same PDF path, and hand over the Word file and that PDF.
