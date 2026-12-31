# Book Counts, Chapter Review and Size Copies: Implementation Plan

> **Status, 31 December 2026: start from `2026-12-31-book-cut-handover.md`.** The owner changed the job.
> The Chapter 5 counts in Task 1 are done; the README and H02 lines are not. Task 2 goes on there, one
> chapter at a time. Task 3 and the size copies in Task 4 are dropped: there is one 11pt book, its tables
> are 11pt, and Word gives the page counts. Where the two files differ, the handover wins.

> **For agentic workers:** REQUIRED SUB-SKILL: use superpowers:executing-plans and work inline, task by
> task. The owner's standing rule is no subagents for this kind of work, except one reviewer at the end.

**Goal:** Correct the Chapter 5 counts to 93, review every chapter against the code and against each
other, and deliver matching copies of the book at 9.5pt, 10.5pt, 11pt and 11.25pt beside the main one.

**Approach:** Take the counts once and fix the text first. Turn the throwaway size scripts into one
tool in the book's build folder. Build every copy last, from the final text, so no copy is out of step.

**Tools:** Python, headless Chrome (PDF), python-docx, PyMuPDF, Word (page counts only).

**Spec:** the owner's request of 30 December 2026: "fix chapter 5 counts to 93 and rebuild, also review
others chapters ... on a new session, create a solid plan, with validations. also, making a book version
of 11pt and 11.25pt". `docs/book/README.md` and `.claude/rules/book.md` also bind.

## Global Constraints

- No commit, push or merge. Leave all changes in the working tree.
- The tree starts dirty on branch `preprod`. Work in this checkout, not a worktree or a fresh clone:
  the uncommitted book edits are the starting point. Never restore or stash them.
- Work Package 101 text in `docs/TODO.md` and `docs/MASTER_EXECUTION_PLAN.md`, and
  `docs/specs/030-entity-change-history/`, belong to other work. Add to the two files only where a
  task below says so.
- Every number comes from a command run on the tree, with its date. No invented evidence.
- The outline (`docs/DOCUMENTATION_BOOK_OUTLINE.md`) and the chapters change together.
- Plain words, short sentences. The book cites no tracker ids, repo docs or commits.
- `docs/book/build/ieee-print.css` keeps CRLF line endings. Edit it at byte level.
- Page limit: 99 pages from Chapter 1 to the References (`PAGE_LIMIT` in `build/pages.py`).
- Run Python with `PYTHONIOENCODING=utf-8` and `</dev/null`. Run at most three Chrome builds at once.

## Decisions already made

| Point | Decision |
| --- | --- |
| Chapter 5 count | 93, by the owner on 30 December 2026. This replaces the rule in the book README and card H02 that kept 72 as an analysis-time figure. Both must be updated (Task 1). |
| 11.25pt Word copy | Not made. Word stores font sizes in half points, and python-docx writes 11.25 as 11. The 11.25pt copy is PDF only. The 11pt copy is PDF and DOCX. |
| Layout of the new sizes | The compact layout of the 9.5pt and 10.5pt copies: body printed at its true size, tables 7.5pt, no HTML. |
| Main book | True 11pt in the compact layout (owner, 30 December 2026). It replaces the separate 11pt copy. |
| Length | 70 to 80 pages, Chapter 1 to the References (owner, 30 December 2026). About 16 pages at 10.5pt come out of repeated prose in Chapters 1 to 4, 6 to 8 and 11. Targets at 10.5pt: 4, 7, 9, 6, 7, 10, 6, 6, then 11 at 6. |
| What a cut may not lose | A research question, requirement, finding, limitation, citation, figure, table or calculation. A cut that would lose one is not made. |

## Starting point (measured 30 December 2026)

| Fact | Value | Command |
| --- | --- | --- |
| `DbSet` properties | 93 (one is `DataProtectionKeys`) | `grep -c 'public DbSet<' GHCAA.Infrastructure/Data/ApplicationDbContext.cs` |
| Controllers | 50 | `ls GHCAA.API/Controllers/*Controller.cs \| wc -l` |
| Endpoint attributes | 436 | `grep -rhoE '\[(HttpGet\|HttpPost\|HttpPut\|HttpDelete\|HttpPatch)' GHCAA.API/Controllers --include=*.cs \| wc -l` |
| Enumerations in the domain | 48 | `grep -rhE '^\s*public enum ' GHCAA.Domain --include=*.cs \| wc -l` |

Pages: main PDF 80 (75 counted), 9.5pt 90 (84), 10.5pt 97 (91). The main strict build is clean.

Counts already known to disagree:

| Place | Says | Tree |
| --- | --- | --- |
| Front matter, contribution statement (lines 438-439) | 284 endpoints, 53 entities | 436, 93 |
| `03-requirements.md:505` | 45 API controllers | 50 |
| `05-system-analysis.md:39` and `:155` | 71 mapped entities, 72 `DbSet` | 93 |
| `06-architecture.md:45` | forty-seven enumerations (the figure at line 438 says 48) | 48 |
| `06-architecture.md:65` and `:425` | thirty-eight, and 48, controllers | 50 |
| `06-architecture.md:109` | eighty-one configuration classes | recount classes, not files |
| `07-implementation.md:84-85` | 72 `DbSet`, 71 domain models | 93, 92 |
| `07-implementation.md:86-87` | one migration file | recount |
| `07-implementation.md:56-57, :90` | file and line counts | recount |
| Front matter 104, chapters 7, 11 and the outline | 432 endpoints | 436 |

## Review Focus

1. A count is right in one chapter and old in another. Task 1's `counts.py` covers all chapters.
2. A sentence argues from the old number and is false with the new one. Task 2 checks each by reading.
3. A copy claims a size it does not print. Task 3 measures the size in the PDF and the DOCX.
4. A copy is built from older text than the others. Task 4 compares the text of all copies.
5. A larger body size makes a subheading smaller than the text, or passes the page limit. Tasks 3 and 4.

---

### Task 1: One set of counts, and Chapter 5 fixed

**Files:** create `docs/book/build/counts.py` and `docs/book/build/test_counts.py`; modify the places in
the table above, `docs/book/README.md` ("Keeping the numbers true"), the outline, and card H02 and its
"Do not touch" line in `docs/MASTER_EXECUTION_PLAN.md`.

**Produces:** `take() -> dict[str, int]` with keys `dbsets`, `controllers`, `endpoints`, `enums`,
`configurations`, `migrations`; `find_drift(text: str, counts: dict[str, int]) -> list[tuple[int, str, int, int]]`
(line, key, quoted, actual). `counts.py` prints both; `--check` exits 1 on drift.

- [ ] **Step 1:** Copy `docs/book`, the outline, `docs/TODO.md` and the master plan to the scratch
  folder as the baseline. Run `build.py --pdf --strict`. Expected: `status    : clean, ready to deliver`.
  If not, stop and report.
- [ ] **Step 2:** Look at what `build/lint.py` already checks under "repository counts". It passes with
  the errors above in place, so find out why. If its check can be widened, widen it and skip `counts.py`.
- [ ] **Step 3:** Write the tests, and see them fail:
  - `"the seventy-one mapped entities"` with `dbsets=93` gives one drift, 71 against 93.
  - `"48 Controllers"` with `controllers=50` gives one drift, 48 against 50.
  - `"ninety-three mapped entities"` with `dbsets=93` gives none.
  - `"pages 45 to 50"` gives none.
  - `"six controllers"` gives none: a small part of a set is not a total. Only check numbers above 30.
- [ ] **Step 4:** Implement it. Run `python -m unittest discover -s docs/book/build -p 'test_*.py'`. Expected: OK.
- [ ] **Step 5:** Run `counts.py --check` on the unchanged text. Expected: exit 1, naming at least every
  `DbSet`, controller, enumeration and endpoint row in the table. A missing row is a fault in the check.
- [ ] **Step 6:** Fix Chapter 5 at lines 39 and 155: ninety-three in both. Then read the rest of §5.6.1. It
  says nothing in the progression introduces a table without an analysis noun, but one of the 93 is the
  framework table `DataProtectionKeys`. Name that exception if the sentence would otherwise be untrue.
- [ ] **Step 7:** Fix the other rows. Use one date for all of them. Function points and effort in
  Chapter 11 are worked out from 432 endpoints and dated 21 December: either re-run that whole set
  on one date, or keep the dated 432 there and say so. Do not change 432 alone.
- [ ] **Step 8:** Replace the README and H02 lines that freeze 72 with the owner's decision. Update the
  README's counts and date.
- [ ] **Step 9:** Check: `counts.py --check` exits 0 (a dated Chapter 11 figure may be a named
  exception), `wbs.py --check` exits 0, and
  `python scripts/backlog_inventory.py --check docs/MASTER_EXECUTION_PLAN.md` gives the same result as
  before the edit.

### Task 2: Review every chapter

**Files:** `docs/book/00-front-matter.md` to `13-conclusion.md`, `99-references.md`, the outline. Findings go in
`docs/superpowers/plans/2026-12-30-book-review-findings.md`: place, what it says, evidence, action.

Read in this order: 5, 6, 7 (most drift), 3, 4, 8, 9, 10, 11, 12, 1, 2, 13, front matter, references.
For each chapter, check:

1. Every number, against a command or against the table it came from.
2. Every named class, method, file, route and line number, against the code (`graphify query`, then grep).
3. Every claim that something is done, missing or partly done, against the code as it is now.
4. Agreement with other chapters: the abstract, Chapter 1 and Chapter 13 must match Chapters 9 to 12.
5. Every section, figure and table reference names the right target; every citation has an entry.
6. Table totals and percentages add up. Recalculate them.
7. Spelling, grammar, plain wording, and no tracker ids or commit hashes.

- [ ] **Step 1:** Review each chapter. Write its findings before moving on, and "none" if there are none.
- [ ] **Step 2:** Fix at once: wrong counts, names, references, sums and language.
- [ ] **Step 3:** Do not fix, but list for the owner: anything that changes an argument, a research
  finding, a requirement or a conclusion, or that needs a measurement not yet taken.
- [ ] **Step 4:** After each group of three chapters run `build.py --strict --no-folios`, `counts.py --check`,
  and `traceability.py --check`. Each must be clean before the next group.
- [ ] **Step 5:** Diff every chapter against the baseline. Each changed line must match a finding. All 15 files
  must appear in the findings file.

### Task 3: One tool for the size copies

**Files:** create `docs/book/build/variant.py` and `docs/book/build/test_variant.py`; add the tool to the README under
"The tools". The working drafts are in `docs/superpowers/plans/2026-12-30-book-variant-drafts/`:
`variant.py` sets the size, `compact.py` sets the compact layout, `sizes.py` measures a PDF, `chk.py` checks
text and `w.ps1` counts Word pages. They have fixed paths for one session; do not run them as they are.

**Produces:** `python docs/book/build/variant.py 9.5 10.5 11 11.25 [--out DIR]`, writing
`GHCAA-Documentation-Book-<size>pt.pdf` and `.docx`. Also `docx_allowed(size: float) -> bool` and
`subheading_size(body: float) -> float`.

- [ ] **Step 1:** Tests, failing first: `docx_allowed` is true for 9.5, 10.5 and 11 and false for 11.25;
  `subheading_size` gives 10.5 for 9.5 and 10.5, 11 for 11, and 11.25 for 11.25.
- [ ] **Step 2:** Merge the two drafts. Each size is built once, in its own temporary copy of `docs/book`, from the
  current text. The repo's chapters, CSS and front matter are never written to. Keep the `assert`s, so a
  changed source line stops the run. A size Word cannot hold gets a PDF and a printed line saying why there is no DOCX.
- [ ] **Step 3:** Prove the merge: run it for 9.5 and 10.5 on the baseline text, into the scratch folder.
  Expected: 90 and 97 pages, as before.
- [ ] **Step 4:** Check that `git status` and file hashes for `docs/book/*.md` and `docs/book/build/*` are the
  same before and after a run.

### Task 4: Build and check every copy

- [ ] **Step 1:** Add this work to `docs/TODO.md` as the tracker rules say. That can move the task counts
  Chapter 11 quotes, so refresh Chapter 11 and the outline if it does. If a figure or table moved, run `renumber.py --apply`. Run `build.py --pdf --strict`, then
  `export_docx.py`. Expected: clean.
- [ ] **Step 2:** Run `variant.py 9.5 10.5 11 11.25`, two sizes at a time.
- [ ] **Step 3:** Check each copy:

| Check | Pass |
| --- | --- |
| Body size, measured in the PDF | 9.5, 10.5, 11.0 and 11.25 (print two decimals: one decimal hides 11.25) |
| Body size in the DOCX (`w:sz` of Normal) | 19, 21 and 22 |
| Pages, Chapter 1 to References | 99 or fewer |
| Page numbers in the contents | all written, and five spot checks open on the right page |
| Figures and tables | 36 and 33, or the new totals if Task 2 changed them |
| Diagram labels | 7pt or larger |
| Text | same words in all copies apart from page numbers; no old count found |
| Word page count | within one page of the PDF |

- [ ] **Step 4:** Look at every page of the 11pt and 11.25pt PDFs as contact sheets, and at full size at the
  contents, Tables 3.2 and 4.2, Table 11.1, and one page per chapter. Look for cut text, broken words,
  near-empty pages and headings left at a page foot. Do the same for the 11pt DOCX saved as PDF.
- [ ] **Step 5:** If a size passes 99 pages, do not shrink its text or tables. Deliver it, report the count and
  offer choices. The 10.5pt copy already uses 91, so 11.25pt may come close.

### Task 5: Close out

- [ ] **Step 1:** Have one reviewer check the diff and findings file with fresh eyes. Fix what is confirmed,
  and rebuild all copies if any text changed.
- [ ] **Step 2:** Delete `docs/superpowers/plans/2026-12-30-book-variant-drafts/` once `variant.py` passes. Run
  `graphify update .`. Update the memory note `project_book_80_page_cut.md`.
- [ ] **Step 3:** Report the files and page counts, what changed per chapter, and the open questions for the owner.

## Done when

Chapter 5 says 93 in both places; `counts.py --check`, `wbs.py --check` and the strict build pass; all 15 files
have findings recorded; the main book (PDF, DOCX, HTML), 9.5pt, 10.5pt and 11pt (PDF, DOCX) and 11.25pt
(PDF) come from the same final text and pass Task 4; nothing is committed.
