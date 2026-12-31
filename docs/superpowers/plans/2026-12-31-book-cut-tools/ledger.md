# SDD ledger — plan: docs/superpowers/plans/2026-12-30-book-counts-review-and-sizes.md
Ruling: no commits, no worktree, ledger in scratch — owner rules and plan constraints — baseline copy in base/ replaces git ranges
Pre-flight: Task 4 uses variant.py (T3) and counts.py (T1); names match
T1: Ruling: widen lint.py repository_counts instead of counts.py — plan T1 S2 allows it; lint only knew commits/work packages and _words_to_int returned None on leading words
Owner 2026-12-30: 70-80 pages (Ch1-Refs); cut ~16 pages (at 10.5pt) in Ch 1-4,6-8,11; keep every RQ, requirement, finding, limitation, citation, figure, table; MAIN BOOK = true 11pt compact layout and replaces the separate 11pt copy; run it all.
T1: Ruling: controllers = 50 files (51 classes, ElectionPersonasController.cs holds two) — build check counts files — wording only
T1: Ruling: endpoints 436 (30 Dec) in front matter, ch 6, 7; ch 11/12 stay 432 dated 21 Dec — function-point chain is worked from it — a reader sees two dated figures
T1: Ruling: outline 276/49/898 stay as dated page-estimate inputs — history — none
Owner mid-run: 'make index single column' -> contents list single column. Ruling: abbreviations stay two columns — owner said index, meaning the contents — one CSS line if wrong
- Owner feedback 30 Dec: "contents before index, all except one, others roman numbered section will be be started with new page, one will be merge or removed, check earlier provided sample/format/guidelines doc file, also check front page format, add an addition cover page grayscale with IIT and logo suitablly positioned."
- Owner (30 Dec, mid-turn): "also check chapters name on sample, it would be good use those names on as title of chapters suitably somehow"; "follow sample formats and contents those pages which are started before chapters start"
- Ruling: Ch 4 "Methodology", 12 "Results", 13 "Conclusion"; 1 and 7 already match; the other eight keep their names — the template has five chapter names, we have thirteen — cost if wrong: three titles to change back.
- Ruling: front matter in sample order and heading style (centred capitals, no numerals; Roman page numbers), title section merged into the title page, Keywords under the Abstract, List of Listings removed (it lists nothing). Declaration, Abbreviations, Glossary, Contributions, Ethics kept though not in the sample, since the body cites them / integrity statement — cost if wrong: delete a page.
- Ruling: page numbers are stamped on the finished PDF with PyMuPDF (Roman front, Arabic from 1 at Part I; cover and title page counted, not printed) — Chrome cannot restart @page counters and fails printing on some layouts — cost if wrong: one module; PyMuPDF becomes required for a numbered PDF.
Ruling: every front-matter section starts a new page; Keywords is merged under Abstract and List of Listings is removed — owner asked for new pages with one merged or removed — a few extra uncounted pages if wrong.
Ruling: Signature Page drops the Examiner line and the certifying sentence of the old Certificate of Approval — owner said follow the sample — add one paragraph back if the department wants an examiner.
- 2026-12-31 Owner decisions: cut a third of prose + long tables (FR/NFR, data dictionary, similar) to an appendix after References, outside the 70-75 count; Word 1.15 spacing; Chapter 7 first with old/new Word file, then WAIT for approval; only the 11pt book (docx + PDF saved from Word), 9.5/10.5 files left, no 11.25, variant.py dropped. Word pages now: 118 (Ch1-Refs).
- 2026-12-31: Ch7 reworded counts, strict check leaves only the five 436 lines; old/new Word file in Downloads (cmp7.py makes it). WAITING for owner approval before other chapters.
Ruling: owner approved Ch7 31 Dec; do rest, post main cuts after each chapter, check against latest code/plans, review styles
Ch1 done 31 Dec (c1.py), cuts posted. Ruling: election 'does not run ballot' wording (01 §1.7, 02 §2.7, 03 §3.7, 08 §8.8, 12 §12.6) left; ask owner once at end — tracker 84.96 — text stays out of step with code until then
Ch2 done 31 Dec (c2.py) 5715->4711. Owner list: Table 2.1 Included column sums 63, total says 56. Orphan fig 12.x resolved (#### captions)
