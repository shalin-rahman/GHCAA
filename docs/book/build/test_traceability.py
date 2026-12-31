import traceability as t

REQS = {"FR-01": "M", "FR-02": "S"}


def test_client_tags_reads_the_name_prefix_only():
    text = """it('FR-46: opens', () => {}); it('FR-05 (84.77): x', f); it('FR-37.12d: y', f);
    testWidgets("DC-10: refused", f); it('shows FR-01: z', f)"""
    assert [tag for tag, _ in t.client_tags(text, "a/b.spec.ts")] == ["FR-46", "DC-10"]


def test_client_tags_leaves_out_election_numbering():
    text = "it('FR-25: a', f); it('FR-39: b', f); it('DC-10: c', f)"
    tags = t.client_tags(text, "src/app/admin/elections/form.spec.ts")
    assert [tag for tag, _ in tags] == ["FR-39", "DC-10"]


def test_a_must_requirement_needs_a_test():
    assert t.coverage_problems(REQS, {}, set()) == ["FR-01 is a Must requirement with no tagged test"]
    assert t.coverage_problems(REQS, {}, {"FR-01"}) == []


def test_a_constraint_leads_to_a_test_directly_or_through_a_requirement():
    tags = {"FR-01"}
    assert t.coverage_problems(REQS, {"DC-01": "FR-01, §5.5"}, tags) == []
    assert t.coverage_problems(REQS, {"DC-01": "FR-02"}, tags | {"DC-01"}) == []
    assert t.coverage_problems(REQS, {"DC-01": "FR-02"}, tags) == ["DC-01 leads to no tagged test"]


def test_an_administrative_constraint_is_exempt():
    assert t.coverage_problems(REQS, {"DC-04": "Administrative, recorded; §5.5"}, {"FR-01"}) == []


def test_unknown_ids_are_reported_both_ways():
    problems = t.coverage_problems(REQS, {"DC-01": "FR-01, FR-99"}, {"FR-01", "DC-88"})
    assert problems == ["DC-01 cites FR-99, which Appendix A does not have",
                        "a test is tagged DC-88, which is not a design constraint"]


def test_the_tree_satisfies_both_rules():
    assert t.check_coverage() == []
