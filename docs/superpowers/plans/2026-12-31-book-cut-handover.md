# Book cut to 70-75 pages: handover, 31 December 2026

Read this first, then `docs/book/README.md`, then `2026-12-30-book-review-findings.md` beside this file.
The ready Chapter 3 text is in `2026-12-31-chapter-3-draft.md`. This file replaces the size-copy tasks
and layout decisions in `2026-12-30-book-counts-review-and-sizes.md`; that plan's review rules still hold.

## Goal

One 11pt book as a Word file and a PDF saved from Word, 70 to 75 pages for the whole file, front pages and
appendices included, every chapter checked against the code and the latest plans.

## Owner's decisions (they govern)

Latest, 31 December 2026 (these win over the lists below):

- The limit of 70 to 75 pages covers the whole Word file: front pages, chapters, references and appendices.
- Margins are 1.10 inch on the left and 0.65 inch at the top, right and bottom. Type stays 11pt and spacing 1.15.
- To reach the limit, some tables, figures and pages were dropped. They were listed for the owner. The book before
  this cut, 104 pages, is in `2026-12-31-book-cut-tools/book-104-pages.zip` with its sources.
- Full requirement tables, use cases, acceptance criteria, specification defects and the data dictionary are in
  `docs/book/supplement-requirements.md`, printed as `docs/presentation/GHCAA-FR-NFR-List.pdf`.

30 and 31 December 2026:

- Chapter 5 says 93 entities.
- Body and tables 11pt, Word spacing 1.15. Nothing in print should look small.
- Reach the page count by cutting words, about a third of the prose (some 15,000 words).
- Long tables (FR and NFR, data dictionary and the like) move to an appendix after the References,
  about 14 pages, outside the 70-75. The department accepts this (owner, 2026-12-31).
- Every requirement, finding, limitation, figure and citation stays in the book.
- Word gives the page counts and the PDF. Do not rely on the HTML or Chrome.
- Only the 11pt book. The 9.5pt and 10.5pt files stay as they are. No 11.25pt copy and no `variant.py`.
- Chapter 7 is approved. Do the rest without waiting, and post each chapter's major cuts in chat as it ends.
- Review each chapter against the latest code and plans, and review the styles against the instructions.
- Anything that would change an argument or a finding is listed for the owner, not edited.
- At the end, one list of everything removed.
- Contents list in one column, before the front-matter lists. Each Roman-numbered section starts a new
  page. Front pages follow `docs/book/sample_book/Project Report Template.docx`. An extra grey cover
  carries IIT and its logo.

Standing: no commit, push or merge. Never restore or stash; the tree holds uncommitted work. Work inline,
with one fresh `code-reviewer` at the end. Test first for build-script code. No invented evidence.

## State

Finished on 31 December 2026: 75 Word pages from Chapter 1 to the References, 106 in all. The table below is
the state at the handover, kept for the record. The owner questions at the end are all answered.

| Part | State |
| --- | --- |
| Front matter | Sample order, pages and styles done. Stale counts remain (below) |
| Chapter 1 | Done, cuts posted. 3,693 to 3,071 words |
| Chapter 2 | Done, cuts posted. 5,715 to 4,711 words |
| Chapter 3 | **Next.** Not edited. Draft text ready |
| Chapter 5 | Counts and wording fixed (16 edits, already in HEAD). Not cut |
| Chapter 7 | Done and approved. 4,951 to 3,055 words |
| Chapters 4, 6, 8 to 13 | Not started |
| Appendix file | `docs/book/99-appendices.md` made: A.1-A.14 and B. No Appendix C yet |
| Outline | Not updated |
| Repo `.docx` | Old. Rebuild at the end |
| Repo `.pdf` | Older than the sources. Rebuild at the end |

Uncommitted and part of this work: `docs/book/00-front-matter.md`, `01-introduction.md`,
`02-literature-review.md`, `07-implementation.md`, `99-appendices.md` (new), the book `.html` and `.pdf`,
and in `docs/book/build/`: `build.py`, `export_docx.py`, `ieee-print.css`, `pages.py`, `renumber.py`,
`traceability.py`, `test_appendices.py` (new). The old text of Chapters 1, 2 and 7 is in git HEAD
(771e9e37).

Not part of this work, leave alone: Work Package 101 text in the tracker and master plan,
`docs/specs/030-entity-change-history/`, `GHCAA-Documentation-Book-2col.html`,
`GHCAA-Documentation-BookV1.pdf`, `docs/book/build/_to_delete`.

**Until Chapter 3 is edited, its tables stand in both the chapter and the appendix.** Do not deliver a build
from this state.

### Last check results

- Build unit tests: 84 passed, run again at the close of the session.
- `backlog_inventory.py --check`: **1 problem**, not from the book work. The tracker marks 98.34 done on
  30 December (the .NET 11 crypto packages), while section 6 of the master plan still holds 98.34 for a fixed
  undici. Resolved 2026-12-31: the owner had the row removed, and the check reports no problems.
- `build.py --strict --no-folios`: last run after Chapter 2 and before the appendix existed. It left five
  known items, all "436 endpoints" where the tree gives 440: `00-front-matter.md:107` and `:497`,
  `11-project-management.md:187` and `:292`, `12-results.md:20`.
- `traceability.py --check`: **fails with 19 differences** (see Chapter 3, step 4).
- Not run since the change: full `--pdf --strict`, Word count of the whole book, `wbs.py --check`.

### Page targets (Word)

With the new Chapter 7 but the old Chapters 1 and 2, the whole file was 128 pages. Chapter starts were
1:14, 2:20, 3:30, 4:50, 5:61, 6:69, 7:85, 8:90, 9:101, 10:106, 11:108, 12:119, 13:123, References:125.

| Ch. | Now | Target | Prose + table words before cutting |
| --- | --- | --- | --- |
| 1 | 6 | 4 | done |
| 2 | 10 | 7 | done; if over 7 in Word, trim §2.10 |
| 3 | 20 | 8 | 4,068 + 6,014 |
| 4 | 11 | 7 | 4,288 + 1,083 |
| 5 | 8 | 6 | 1,961 + 782 |
| 6 | 16 | 11 | 5,161 + 977 |
| 7 | 5 | 5 | done |
| 8 | 11 | 7 | 4,701 + 1,050 |
| 9 | 5 | 4 | 3,096 |
| 10 | 2 | 2 | 1,277 |
| 11 | 11 | 6 | 6,375 + 1,128 |
| 12 | 4 | 3 | 1,495 |
| 13 | 2 | 1 | 744 |
| Refs | 4 | 4 | 1,527 |

The "Now" column for Chapters 1 and 2 is from before their cut.

## Next: finish Chapter 3

1. In `03-requirements.md`, `03:NNN` line numbers in this file are for the unedited chapter. Before moving
   any table, change every "Table 3.2" that means the matrix to "Appendix B". Outside Chapter 3:
   `02-literature-review.md:425`; `04-methodology.md:142`, `:231`, `:456`, `:458`; `12-results.md:39`.
   Also `11-project-management.md:479` "Table 3.4" becomes Appendix A.13, and `04-methodology.md:290`
   "Source column of §3.3" becomes Appendix A.
2. Replace each prose section with the text in `2026-12-31-chapter-3-draft.md`, using `sec()` in
   `2026-12-31-book-cut-tools/ed.py`. The draft marks what to keep word for word and what to check first.
3. Remove captioned Tables 3.1 (use cases, now A.12), 3.2 (matrix, now B), 3.4 (defects, now A.13) and
   3.5 (as-built specs, now A.14). Only the feasibility table, old 3.3, stays. Then run
   `renumber.py --apply`, which makes it Table 3.1. Read the diff: it must not turn an appendix reference
   back into a table number.
4. Correct the section numbers in `ROWS` of `build/traceability.py` and in Appendix B, which disagree:
   FR-01 §5.4, FR-02 §5.4 (the state machine; confirm), FR-03 §8.9, FR-19 §5.4, FR-21 §5.3 (confirm),
   FR-25 §5.5, FR-32 §5.5, FR-33 §5.5, FR-36 §5.5, FR-37 §5.5, FR-44 §6.5, NFR-S5 §8.3. Then regenerate the
   Test column. Some first tests it picks look wrong (FR-21 gives `ER11_PrintsConsentTime_OrNotRecorded`,
   NFR-S5 gives `AbandonedTransaction_...`), so check they suit the row. Reword the script comment above
   `ROWS`, which contradicts itself about the extract.
5. `build.py` and CI do **not** run `traceability.py --check`. The book must not say the build fails on a
   mismatch unless the check is wired in, test first. Appendix B has been worded for the present state.
6. `build/export_presentation.py`, test first:
   - docstring line 4 names Appendix A;
   - the two `EXACT` strings (lines 55-61) quote "Table 3.4"; the source rows now say "Appendix B";
   - `LEFTOVER` also catches `Appendix [A-Z]`;
   - `requirement_groups` slices `# Appendix A` to `# Appendix B` with headings `## A\.[1-9] (.+)`;
   - `main()` near line 221 reads `99-appendices.md`, not `03-requirements.md`.
7. `build/lint.py`: revisit `ALLOWED_ORPHANS` (line 76) and the dated controller count for Chapter 3 (45 in
   the script, 50 in the chapter on 26 September). Check `folios.py:173` comment, and that
   `export_docx.py` carries the appendix with readable tables.
8. Update the outline's Chapter 3 block, then run the checks and post the cuts.

References into Chapter 3 that must stay true: 00:65, 00:487 (§3.7), 00:524 (§3.2); 01:86, 126, 212, 240
(§3.7), 95 (§3.6), 114 (§3.8); 02:8, 420 (§3.3.1), 121 (NFR-P3, §3.4), 194 (§3.3.2), 421-423 (§3.3.6),
424 (§3.3.4); 04:68, 210, 318, 378 (§3.8), 117, 352, 425 (§3.5), 156 (§3.4), 253 (§3.7); 05:38 (§3.5),
57 (§3.3), 73, 154 (Figure 3.3), 114 (§3.7), 129, 131 (§3.2), 135, 145, 172, 176 (§3.8); 06:19 (§3.4),
46, 109 (Figure 3.3), 282 (§3.5), 390 (§3.2), 394 (Figure 3.5); 08:13, 122, 441 (§3.4), 178 (§3.8);
09:34 and 11:50 (§3.8); 11:175-176 (§3.6); 12:11, 77 and 13:20 (§3.7); 12:50, 55 (§3.4);
99-references:10, 32 (§3.4); README:342 (§3.4).

## Then: Chapters 4, 5, 6, 8, 9, 10, 11, 12, 13 and the front matter

For each: check it, cut it, build, post the cuts. The seven checks are: numbers; named code and routes;
claims of done or missing; agreement with other chapters; references; sums; language. Then compare with
the latest plans. The findings file lists what is already known per chapter.

Where the words are (prose, plus table words as t):

- **4:** 4.4 544; 4.7 220+468t; 4.5.x about 1,056+282t; 4.6.x about 927. 4.5 and 4.6 overlap.
- **5:** 5.5 188+489t; 5.4 357. Tables 5.3 and 5.4 are candidates for the appendix.
- **6:** 6.5.x about 1,164; 6.9.x about 850; 6.6 406; 6.2 335; 6.4 300. §6.5, §6.9 and Tables 6.4-6.6 overlap.
  Table 6.2 (`06-architecture.md:733`) becomes Appendix C, Data Dictionary.
- **8:** 8.11 625; 8.9 583; 8.6 423; 8.5 372. The prose repeats Tables 8.1-8.5.
- **9:** 9.10 321.
- **11:** 11.5.x about 1,123+74t; 11.4.x about 1,015+373t; 11.3.x about 872+483t; 11.2 524; 11.9 398+198t;
  11.10 381; opening 329. The calculations stay.

References into finished chapters, to keep true. Into Chapter 1: 02 (§1.9), 03:395 (§1.7), 04:14 (§1.3), 04:23
(§1.7), 04:65-66 (§1.2, §1.3, §1.6), 06:240, 248, 252 (§1.7). Into Chapter 2: 03:206, 08:30, 149, 165, 438
(§2.7), 04:265 (Figure 2.2), 08:245 (§2.8). Into Chapter 7: 02 Table 2.3 (§7.10), 03:123 (says §7.4, should be
§7.8), 04:52, 06:31, 84, 406, 08:7, 61, 66, 71, 78, 194, 252, 407, 09:77, 10:7, 00:60, 504.

Plan facts that bind the text (master plan, track H, about lines 3960-4170):

- H00: the claim that the matrix is generated returns only after S82 (73.5), which is not marked done.
- H00: the Meetings feature appears in Chapters 3, 6 and 7 only once built. The role matrix in §8.4 follows
  S75 when done. Do not name tools the owner is removing (99.8).
- H03: DC-15 wording, and the §4.7 risk table with impact 1-5 and exposure = probability x impact.
- H02 card, plan lines 4167-4168, still freezes 72 entities: record the owner's 93.

### Outline (`docs/DOCUMENTATION_BOOK_OUTLINE.md`)

- Ch. 1: only Figure 1.1. Ch. 2: Figures 2.1 study selection flow, 2.2 as-is process model, 2.3 positioning
  chart.
- Ch. 3: Figures 3.1 system use cases, 3.2 actor hierarchy, 3.3 and 3.4 domain model halves, 3.5 utility
  tree; only Table 3.1, feasibility. Lines 203-212 list others. Line 198 "twenty-one spec folders" becomes
  thirty. Check line 188 (§3.3.9). Line 601 "Table 3.8" becomes Appendix A.13.
- Ch. 7 block, lines 390-424, against the new chapter.
- Lines 8-88: page budget and appendix policy ("sixteen appendices"). Lines 768-785, Back Matter: A
  Requirement Tables, B Traceability Matrix, C Data Dictionary.
- Line 78: 40 mapped entities becomes 93. Lines 55 and 783-784: add "when they were specified". Lines 668 and
  671: 432 endpoints dated 21 December 2026.

### Style review

11pt and 1.15 in the Word file, table widths, captions (9pt now), code (9.5pt now), headings, the sample's
format, contents page numbers in Word, the grey cover (not yet looked at with the transparent logo), and
diagram labels (about 7.4 to 7.6pt, a few 6 to 7). Tell the owner about anything smaller than 11pt.

### README and tracker

`docs/book/README.md`: figure page area 180 x 265 mm near line 158; sample clean-run output; PyMuPDF is
needed; the paragraph calling Chapters 7-13 placeholders; file table (add `99-appendices.md`,
`test_appendices.py`); Word as the reference for pages; "Keeping the numbers true" (93, not 72).
`docs/TODO.md` 63.18 (front-matter numbering) is solved: mark it done. 63.34 was closed by the owner on 2026-12-31.

## Delivery and closing checks

1. `build.py --pdf --strict` ends "status : clean, ready to deliver".
2. Build tests, `wbs.py --check`, `traceability.py --check` and `prose.py refs` pass. Run
   `python scripts/backlog_inventory.py --check docs/MASTER_EXECUTION_PLAN.md`; expect only the 98.34 line described under "Last check results", unless it has been settled.
3. Export `docs/book/GHCAA-Documentation-Book.docx`, count pages in Word, save the PDF from Word to
   `docs/book/GHCAA-Documentation-Book.pdf`. `build.py --pdf` writes the same PDF path from Chrome, so do
   the Word save last.
4. Look at every page image at least once.
5. One `code-reviewer` over the whole diff. Fix what is confirmed.
6. Final validation pass, asked for by the owner on 31 December 2026, after everything else is complete.
   Read the whole finished book once against: every item in the findings file, the owner's feedback in this
   file and in the memory notes on the book, broken references, broken or cut-off figures and tables,
   overlapping labels or text on the page, and content said twice in two chapters. Fix, rebuild, re-export.
7. `graphify update .`, memory, then the final message: files, page counts, everything removed, rulings,
   deferred minors, owner questions. Ask before deleting `2026-12-30-book-variant-drafts/`.

## Commands and traps

Run from the repo root with `PYTHONIOENCODING=utf-8` and `</dev/null`.

- Full build: `python docs/book/build/build.py --pdf --strict` (about 100 s). Quick: `--strict --no-folios`.
- Word: `python docs/book/build/export_docx.py -o <scratch>/book.docx`, then
  `powershell -NoProfile -ExecutionPolicy Bypass -File docs/superpowers/plans/2026-12-31-book-cut-tools/wc.ps1 "<scratch>" "book"`.
  It prints the total and each chapter's first page and saves `book.pdf` beside the docx. Use a Windows path.
- `renumber.py --apply` after a figure or table moves; `renumber.py --lists --apply` for front-matter lists.
- Tests: `python -m pytest -q docs/book/build`.
- `build.py` and `ieee-print.css` are CRLF; edit bytes. Other scripts, chapters, outline and README are LF.
- Do not edit sources while a build runs. At most three Chrome builds at once.
- Never plain `grep -r` over `GHCAA.Tests` or whole projects; use `git grep`. Print at most 150 lines of a
  chapter at a time, since reprinting whole chapters filled the last session's context.
- Wrapping code in tables, or tables wider than the page, makes Chrome shrink or grow the whole book. The
  wrap rules for `#tbl-2-2` and `#tbl-8-1` in the CSS are there for that reason.

Tools in `2026-12-31-book-cut-tools/`: `ed.py` (`rep` for exact single replacements, `sec` for a whole
section), `app3.py` (made the appendix; **do not rerun**, it would undo later fixes), `cmp7.py` (made the
old/new Chapter 7 Word file; its paths need changing), `sheet.py` (contact sheet from a PDF), `secs.py`
and `pages.py` (word counts, run in `docs/book`), `drift.py` (count mismatches), `ledger.md` (rulings).

## Rulings made so far (list them in the final message)

- No commits and no worktree, because the owner's rules forbid commits.
- `lint.py` was widened instead of adding `counts.py`.
- Controllers are counted as 50 files (51 classes).
- Chapters 11 and 12 keep 432 endpoints dated 21 December where the function-point sums use it. If wrong, the
  reader sees two dated figures.
- The outline's 276, 49 and 898 stay as dated inputs to its page estimate.
- Contents in one column, abbreviations in two. If wrong, one CSS line.
- Chapter 4 is "Methodology", 12 "Results", 13 "Conclusion"; the others keep their names. If wrong, three titles.
- Declaration and Abbreviations stay though the sample lacks them. The Glossary is gone, Contributions are in
  Section 1.9 and Ethics in Sections 4.8 and 8.9 (second cut, 31 December 2026). Keywords
  sits under the Abstract. The List of Listings is gone.
- Page numbers are stamped on the Chrome PDF with PyMuPDF.
- The Signature Page has no Examiner line and no certifying sentence. If the department wants them, add a paragraph.
- One appendix file; its tables have no caption numbers and are cited as "Appendix A.12". Use cases, review
  defects and the as-built spec table moved there as well.
- Election wording: the owner approved the H03 wording on 2026-12-31 and it is applied.
- Live status: the owner said on 2026-12-31 that only a shared test environment runs and members do not use the
  system for real yet. The book says so and no longer speaks of a production database in use.
- Word count: the owner had the line under the Abstract removed on 2026-12-31, with the build check that read it.
- Section symbol: from 2026-12-31 "§" appears only in brackets, citations, footnotes, tables and labels, with no
  space after it. Running text says "Section 3.2" or "Sections 12.3 to 12.5". `lint.py` checks it.
- Table columns: from 2026-12-31 every column of ids (FR, NFR, DC and so on) has one width in the Word file, and a
  short column is no wider than its longest cell. `tighten()` in `export_docx.py` does it.
- The roll number on the front pages is 2507220. The Signature Page follows the sample: labels on the left, and the
  supervisor's name, title and institution on lines of their own.

## Questions for the owner, asked once at the end

1. **Answered and applied 2026-12-31. Election wording** (tracker 84.96, card H03). The book says in some places that the platform does not run
   the ballot, while the code has a full election engine and FR-39, §8.8 and §12.6 describe it. Conflicting
   places: §1.7, §1.10, §2.7, §2.12, §3.3.6, §3.7 after the DC table, the Won't list, 08:30. H03 default: "the
   platform runs the ballot mechanics the Commission directs; authority over conduct and result stays with
   the Commission".
2. **Answered and applied 2026-12-31. Claims the code contradicted**, the unmet NFRs, the features with no FR and
   the Table 2.1 total. The findings file lists them. The daily part of NFR-R2 waits for a scheduled backup.
3. **Answered 2026-12-31: the department has accepted all of it.** That answer covered the appendix outside the page count; the owner has since put it inside. Does the department accept the appendix outside the page count, the extra front pages, A4 instead of the
   sample's Letter, 11pt instead of 12pt, and no 1.5 inch binding margin?
