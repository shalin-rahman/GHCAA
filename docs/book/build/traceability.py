"""Regenerate Appendix B (the requirements traceability matrix extract) from the
[Category] tags in GHCAA.Tests.

    python docs/book/build/traceability.py              # the table, to stdout
    python docs/book/build/traceability.py --markdown   # the same, as a Markdown table
    python docs/book/build/traceability.py --check      # exit non-zero if the Test
                                                         # column this script computes
                                                         # disagrees with the one printed
                                                         # in 99-appendices.md

Appendix B has six columns: requirement, DC or clause, use case, design element,
implementation artefact and test. Only the last one is derivable from the tree — which
NUnit tests actually carry `[Category("FR-NN")]` or `[Category("DC-NN")]` is a fact
about GHCAA.Tests, not a judgement call. The other five are the analyst's reading of
the requirement (which use case it serves, which design section covers it, which
artefact implements it) and stay in ROWS, hand-authored, the way wbs.py keeps CODE and
DOCS hand-authored while deriving effort and dates from git.

A requirement with no tagged test is reported as a gap rather than skipped, because
that is the fact the table exists to surface.

--check also holds NFR-F1 and NFR-F2 for the whole of Appendix A, not only the extract:
every Must requirement has a test on the server, the web or the mobile client, and every
design constraint leads to a test and back. Web and mobile tests carry the requirement at
the start of the test name ("FR-46: ...") because their runners have no category attribute.

A row with more than MAX_TESTS_SHOWN tests prints one (PREFERRED, or the first by name) plus a count rather
than every name, so a requirement covered by six tests doesn't blow the printed table
past the page height on its own. The full name list for any requirement is always the
plain output of this script, not just the doc's rendering of it.
"""

import argparse
import io
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(os.path.dirname(HERE)))
TESTS_DIR = os.path.join(REPO, "GHCAA.Tests")
APPENDICES_DOC = os.path.join(REPO, "docs", "book", "99-appendices.md")
CONSTRAINTS_DOC = os.path.join(REPO, "docs", "book", "03-requirements.md")
CLIENT_TESTS = [
    (os.path.join(REPO, "GHCAA.Web", "src"), ".spec.ts"),
    (os.path.join(REPO, "GHCAA.Mobile", "test"), "_test.dart"),
]

# (requirement, DC/clause, use case, design element, artefact). Appendix B is a
# representative extract, so this list matches it rather than every tagged requirement.
ROWS = [
    ("FR-01", "—", "UC-01", "Registration sequence, §5.4",
     "Registration endpoint and application service"),
    ("FR-02", "DC-08", "UC-01, UC-02", "Membership state machine, §5.4",
     "Membership status transitions"),
    ("FR-03", "—", "UC-04 (profile)", "Masking projection, §8.9",
     "Field-visibility model and directory projection"),
    ("FR-19", "DC-14", "UC-02", "Approval flow, §5.4",
     "Obligation raising on approval"),
    ("FR-21", "DC-14", "UC-04", "Ledger model, §5.4",
     "Payment and verification records"),
    ("FR-25", "DC-14", "UC-04", "Append-only rule, §5.5",
     "Receipt generation; reversal entry"),
    ("FR-32", "DC-16", "UC-07", "Version resolution, §5.5",
     "Always-current reader"),
    ("FR-33", "DC-16", "UC-07", "Supersede-not-delete rule, §5.5",
     "Version synchronisation at start-up"),
    ("FR-36", "DC-03", "UC-09", "Eligibility rule, §5.5",
     "Voting eligibility guard"),
    ("FR-37", "DC-13", "UC-08, UC-09", "Threshold reporting, §5.5",
     "Count and threshold report"),
    ("FR-44", "DC-14", "UC-02, UC-04", "Archival deletion, §6.5",
     "Global filter on archived records"),
    ("NFR-S5", "DC-07", "UC-02", "Session invalidation, §8.3",
     "Security-stamp check per request"),
]

CATEGORY_ATTR = re.compile(r'^\s*\[Category\("((?:FR|DC|NFR)-[A-Za-z0-9]+)"\)\]\s*$')
TEST_ATTR = re.compile(r'^\s*\[(?:Test|TestCase\(.*\))\]\s*$')
METHOD_SIG = re.compile(
    r'^\s*(?:public|private|protected|internal)\s+(?:static\s+)?(?:async\s+)?'
    r'(?:Task(?:<[^>]*>)?|void|[A-Za-z0-9_<>\[\], ]+)\s+([A-Za-z_][A-Za-z0-9_]*)\s*\(')


def tag_counts(tag, path):
    """Say whether a tag in this file refers to the book's own requirement.

    The election specification numbers its requirements FR-NN too, so an election
    test file tagged FR-21 does not test FR-21 of Appendix A.
    """
    if "Election" not in os.path.basename(path) or not tag.startswith("FR-"):
        return True
    return tag == "FR-39"


def scan_tests():
    """Map each FR/DC/NFR tag to the test methods that carry it.

    A method can carry more than one Category attribute (an FR tag and a DC tag
    stacked together, as in FinancialServiceTests.cs), so the same test name can
    appear under several keys.
    """
    tagged = {}
    for root, _dirs, files in os.walk(TESTS_DIR):
        for name in files:
            if not name.endswith(".cs"):
                continue
            path = os.path.join(root, name)
            with io.open(path, encoding="utf-8") as fh:
                lines = fh.readlines()
            pending, seen_test = [], False
            for line in lines:
                cat = CATEGORY_ATTR.match(line)
                if cat:
                    pending.append(cat.group(1))
                    continue
                if TEST_ATTR.match(line):
                    seen_test = True
                    continue
                method = METHOD_SIG.match(line) if seen_test else None
                if method:
                    for tag in pending:
                        if not tag_counts(tag, path):
                            continue
                        tagged.setdefault(tag, []).append(method.group(1))
                    pending, seen_test = [], False
                    continue
                if line.strip():
                    pending, seen_test = [], False
    return tagged


CLIENT_TAG = re.compile(
    r'''\b(?:it|test|testWidgets|describe|group)(?:\.each\([^)]*\))?'''
    r'''\(\s*['"`]((?:FR|DC|NFR)-[A-Z]?\d+): ([^'"`\n]*)''')


def client_tags(text, path):
    """Pairs of (tag, test name) in one web or mobile test file.

    The election screens number their tests by the election specification, as the
    server's election tests do, so the same exception applies to them.
    """
    election = "election" in os.path.normpath(path).replace("\\", "/").lower()
    return [(tag, name) for tag, name in CLIENT_TAG.findall(text)
            if not (election and tag.startswith("FR-") and tag != "FR-39")]


def scan_client_tests():
    tagged = {}
    for base, suffix in CLIENT_TESTS:
        for root, _dirs, files in os.walk(base):
            for name in files:
                if not name.endswith(suffix):
                    continue
                path = os.path.join(root, name)
                with io.open(path, encoding="utf-8") as fh:
                    text = fh.read()
                for tag, test in client_tags(text, os.path.relpath(path, REPO)):
                    tagged.setdefault(tag, []).append(test)
    return tagged


REQUIREMENT_ROW = re.compile(r'^\| (FR-\d+[a-z]?) \|.*\| ([MSC]) \|\s*$', re.M)
CONSTRAINT_ROW = re.compile(r'^\| (DC-\d+) \|.*\| ([^|]*) \|\s*$', re.M)


def coverage_problems(requirements, constraints, tags):
    """NFR-F1 and NFR-F2 against the tags. `requirements` maps an id to its priority,
    `constraints` maps an id to its "Enforced by" cell."""
    problems = ["%s is a Must requirement with no tagged test" % req
                for req, priority in requirements.items()
                if priority == "M" and req not in tags]
    for dc, enforced in constraints.items():
        cited = re.findall(r'FR-\d+', enforced)
        problems += ["%s cites %s, which Appendix A does not have" % (dc, req)
                     for req in cited if req not in requirements]
        # A constraint the Association applies by hand has no code to test.
        if enforced.startswith("Administrative"):
            continue
        if dc not in tags and not any(req in tags for req in cited):
            problems.append("%s leads to no tagged test" % dc)
    problems += ["a test is tagged %s, which is not a design constraint" % tag
                 for tag in sorted(tags) if tag.startswith("DC-") and tag not in constraints]
    return problems


def check_coverage():
    with io.open(APPENDICES_DOC, encoding="utf-8") as fh:
        requirements = dict(REQUIREMENT_ROW.findall(fh.read()))
    with io.open(CONSTRAINTS_DOC, encoding="utf-8") as fh:
        constraints = dict(CONSTRAINT_ROW.findall(fh.read()))
    if not requirements or not constraints:
        return ["could not read the requirement or constraint tables"]
    return coverage_problems(requirements, constraints, set(scan_tests()) | set(scan_client_tests()))


MAX_TESTS_SHOWN = 1

# The test printed for a row whose first test by name says little about the requirement.
PREFERRED = {
    "FR-21": "RecordPaymentAsync_ShouldAddPaymentAndReturnDto",
    "FR-25": "Reverse_AddsOppositeEntry_AndLeavesTheOriginalUntouched",
    "FR-36": "VoteOnConstitutionAsync_AcceptsVotingTierMember",
    "FR-37": "Tally_ReportsTwoThirds_WithoutPublishingTheAmendment",
    "FR-44": "DeletePaymentAsync_ShouldRemovePaymentAndLogActivity",
    "NFR-S5": "RotateRefreshToken_ReplayOfARotatedToken_RevokesWholeFamilyAndRotatesStamp",
}


def test_column(req, tagged):
    tests = sorted(set(tagged.get(req, [])), key=lambda name: (name != PREFERRED.get(req), name))
    if not tests:
        return "no tagged test (gap)"
    if len(tests) <= MAX_TESTS_SHOWN:
        return ", ".join(tests)
    shown = ", ".join(tests[:MAX_TESTS_SHOWN])
    return "%s (+%d more)" % (shown, len(tests) - MAX_TESTS_SHOWN)


def generate():
    tagged = scan_tests()
    return [(req, dc, uc, design, artefact, test_column(req, tagged))
            for req, dc, uc, design, artefact in ROWS]


def print_table(rows, markdown):
    headers = ("Req", "DC / clause", "Use case", "Design element (Ch. 5–6)",
               "Implementation artefact (Ch. 7)", "Test (Ch. 9)")
    if markdown:
        print("| " + " | ".join(headers) + " |")
        print("| " + " | ".join("---" for _ in headers) + " |")
        for row in rows:
            print("| " + " | ".join(row) + " |")
        return
    widths = [max(len(h), max((len(r[i]) for r in rows), default=0))
              for i, h in enumerate(headers)]
    fmt = "  ".join("%-" + str(w) + "s" for w in widths)
    print(fmt % headers)
    for row in rows:
        print(fmt % row)


TABLE_HEADING = "# Appendix B"
TABLE_ROW = re.compile(r'^\|(.+)\|\s*$')


def doc_table_rows(path=None):
    """Read Appendix B as it currently stands in 99-appendices.md.

    Returns a list of tuples in the same shape as generate(), parsed from the
    Markdown table under the "# Appendix B" heading, or None if the heading or
    table is missing.
    """
    text = io.open(path or APPENDICES_DOC, encoding="utf-8").read()
    heading_pos = text.find(TABLE_HEADING)
    if heading_pos < 0:
        return None
    section = text[heading_pos:]
    lines = section.splitlines()
    rows = []
    in_table = False
    for line in lines:
        match = TABLE_ROW.match(line)
        if not match:
            if in_table:
                break
            continue
        cells = [c.strip() for c in match.group(1).split("|")]
        if cells[0] == "Req":
            in_table = True
            continue
        if set(c.strip("- ") for c in cells) == {""}:
            continue
        if in_table:
            rows.append(tuple(cells))
    return rows or None


def check():
    """Compare the generated table against the one printed in the document.

    Like wbs.py --check, this reports every disagreement rather than stopping at the
    first one, so a single run shows the whole gap.
    """
    generated = generate()
    current = doc_table_rows()
    problems = []
    if current is None:
        return ["could not find Appendix B in %s" % APPENDICES_DOC]
    current_by_req = {row[0]: row for row in current}
    for row in generated:
        req = row[0]
        doc_row = current_by_req.get(req)
        if doc_row is None:
            problems.append("%s is in the generator's rows but not in the printed table" % req)
            continue
        if doc_row != row:
            for label, generated_cell, doc_cell in zip(
                    ("DC/clause", "use case", "design element", "artefact", "test"),
                    row[1:], doc_row[1:]):
                if generated_cell != doc_cell:
                    problems.append(
                        '%s %s: doc says "%s", tags say "%s"'
                        % (req, label, doc_cell, generated_cell))
    generated_reqs = {row[0] for row in generated}
    for doc_row in current:
        if doc_row[0] not in generated_reqs:
            problems.append("%s is in the printed table but not in the generator's rows"
                             % doc_row[0])
    return problems


def main(argv=None):
    # A Windows console defaults to cp1252 and cannot encode the section signs
    # this output quotes from the tracker. Same fix as build.py and wbs.py.
    for handle in (sys.stdout, sys.stderr):
        try:
            handle.reconfigure(encoding="utf-8", errors="replace")
        except (AttributeError, ValueError):
            pass
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--markdown", action="store_true", help="emit a Markdown table")
    ap.add_argument("--check", action="store_true",
                    help="exit non-zero if the printed Appendix B disagrees with what "
                         "the [Category] tags in GHCAA.Tests actually support")
    args = ap.parse_args(argv)

    if args.check:
        problems = check() + check_coverage()
        for line in problems:
            sys.stderr.write("  %s\n" % line)
        return 1 if problems else 0

    print_table(generate(), args.markdown)
    return 0


if __name__ == "__main__":
    sys.exit(main())
