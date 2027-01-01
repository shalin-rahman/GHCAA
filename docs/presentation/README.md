# Progress presentation

Material for the 12-slide progress review on the election module and the data model.

## Files

| File | What it is |
| --- | --- |
| [GHCAA-Mid.pptx](GHCAA-Mid.pptx) | The 12-slide deck. Every diagram is made of native PowerPoint shapes and can be edited |
| [GHCAA-FR-NFR-List.pdf](GHCAA-FR-NFR-List.pdf) | Requirements catalogue for printing: 57 functional, 37 non-functional, 11 quality-attribute scenarios |
| [GHCAA-SRS.pdf](GHCAA-SRS.pdf) | Software Requirements Specification for printing |
| [VIVA_CHECKLIST.md](VIVA_CHECKLIST.md) | Likely viva questions with answers from the book, and the demo steps |
| [deck/build_deck.py](deck/build_deck.py) | Builds GHCAA-Mid.pptx |
| [deck/GHCAA-Mid.original.pptx](deck/GHCAA-Mid.original.pptx) | The first 5-slide draft, kept for reference |
| [../archive/presentation/GHCAA-Mid_v1.pptx](../archive/presentation/GHCAA-Mid_v1.pptx) | The earlier version of the deck, moved to the archive on 2026-11-07 |

The deck and both PDFs are generated. Do not edit them by hand, because the next build will
overwrite the edits. Rebuild from the repo root:

    python docs/presentation/deck/build_deck.py
    python docs/book/build/export_presentation.py

The first command needs python-pptx. The second reads Appendix A of the book and
docs/SRS.md, removes references that only make sense inside the book, and stops if any are left.

## Numbers on the slides

Every count was taken from the repository on 2027-01-01:

| What | Count |
| --- | --- |
| API controllers | 50 |
| HTTP endpoints | 449 |
| Entity types | 94, of which 28 are for elections and polls |
| PostgreSQL migrations | 47 |
| Commits | 460 |
| Backend tests, `[Test]` and `[TestCase]` | 1,961 and 519 |
| Angular specs | 1,326 |
| Flutter tests | 473 |
| Election test attributes in the backend | 709, in 19 files: `[Test]` and `[TestCase]` in files with `Election` in the name |
| Tracker | 86 TODO, 19 PARTIAL, 5 IN PROGRESS |

These figures are written into build_deck.py. If code has landed since that date, recount them
and change the script before the talk. The test figures count declarations, not passing tests.
Run the suites and quote the pass result separately.

## Demo setup

From the repo root, on the local machine only, never preprod:

    scripts\run-election-walkthrough.bat setup        (before the talk: election up to Campaign)
    scripts\run-election-walkthrough.bat resume slow  (in the talk: polling to results, visible, 400 ms per step)
    scripts\run-election-walkthrough.bat full demo    (one go, polling dates moved to now)
    scripts\clean-election-test-data.bat              (afterwards: remove test data, restore accounts)

The script starts the API and web server if they are not running, and opens its report at the end.
Rehearse the full run the day before. Step-up codes are sent by real email, so the machine needs
network access.

The amendment and quorum steps (FR-35 and FR-37) have no screens. They run through the API, and
[VIVA_CHECKLIST.md](VIVA_CHECKLIST.md) has the script and the expected answers. The election clean-up does
not remove a proposal saved in that demo.
