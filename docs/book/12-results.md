# PART IV — EVALUATION AND CLOSURE

# Chapter 12 — Results

This chapter reports what the evidence showed, read against the evaluation plan of Section 4.5. How each result was measured is in Chapter 9. Five of the commitments made in the plan were reduced or not run.

## 12.1 Overview of the Delivered Artefact

The delivered system has three parts: an API that holds the rules and the data, a web client for members and office holders, and a mobile client for members. It covers membership, dues, events, committees, elections and the Association's published constitution. It is deployed to the shared test environment described in Section 10.1.

On 1 January 2027 the API had 50 controllers with 449 endpoints. The backend suite had 2,112 test methods with 519 parameterised case rows, the web client 1,326 unit test cases and 32 end-to-end and visual spec files, and the mobile client 473 test cases. These count tests written, not tests passing.

Figures 12.1 to 12.3 show three screens of the web client. They come from local runs with demo data, Figure 12.1 on 2 January 2027 and the others on 27 November 2026. No real member appears in them.

#### Figure 12.1 — Approvals queue of the admin portal, with two pending applications

![Approvals queue](figures/ui-approvals-queue.png)

#### Figure 12.2 — Member dashboard after the first login

![Member dashboard](figures/ui-member-dashboard.png)

#### Figure 12.3 — Digital membership card

![Digital ID card](figures/ui-digital-id-card.png)

## 12.2 Functional Evaluation

The first commitment of the evaluation plan is that every requirement of priority Must is traced to a test. It is met: all 38 Must requirements have a test tagged with their number, which is what NFR-F1 asks. Ten had none until 31 December 2026, and the tests were added then.

- Five are backend rules: FR-19 (first fees raised at approval), FR-24 (standing and suspension), FR-35 (one open amendment proposal), FR-37 (vote count) and FR-38 (electoral roll).
- Five concern the clients: FR-41 (admin console), FR-46 (public site), and FR-48, FR-50 and FR-52 (mobile application).

A tag shows that a test touches the requirement, not that it proves all of it. Appendix B prints an extract of the matrix.

Two results need a note. The admission fee of FR-19 is recorded with the application, so approval raises only the first subscription. Members can read an open amendment and vote on it in both clients. Opening the proposal, its vote count and the quorum (FR-35 and FR-37) work through the API, but have no screen yet.

## 12.3 Quality Evaluation against ISO/IEC 25010

Table 12.1 sets each metric of Table 4.1 beside its result. A metric that was not taken is shown as such, because an empty row is a finding too.

### Table 12.1 — Quality metrics: target and result

| Characteristic | Metric | Target | Result |
| --- | --- | --- | --- |
| Functional suitability | Must requirements with a tagged test | 100% | 38 of 38; met |
| Maintainability | Line coverage | No fixed target | 69% to 89% in the backend, 62% in the web client |
| Maintainability | Cyclomatic complexity | Flagged above 10 | Mean 3.8; 102 of 1,728 methods above 10, 27 above 20 |
| Maintainability | Coupling, maintainability index, mutation score | Table 4.1 | Not measured |
| Performance efficiency | Response time, 95th percentile | NFR-P1, P2, P5 | Not measured |
| Usability | System Usability Scale | 68 or more | Not measured |
| Security | ASVS families at level 2 | All applicable | 6 met, 3 partial, 5 not assessed |

On 1 January 2027 the backend suite passed 2,548 tests with one skipped, the web suite passed all 1,326 and the mobile suite passed all 473, with its image comparisons left out. The backend figure counts cases and not methods. The 2,112 test methods give 2,551 cases, because some run once for each row of data. Two are started only by hand, which leaves the 2,549 above. Compatibility, reliability and portability have no metric in the plan, so nothing is claimed for them.

## 12.4 Performance, Security and Usability Results

**Performance.** No measurement exists. The one attempt, on 21 December 2026, was refused by the host's bot challenge (§9.9), so the targets of Section 3.4 are open.

**Security.** The ASVS verdicts are my own assessment. Nobody independent has checked a family marked as met. Table 8.2 gives the evidence for each.

**Usability.** No user has been tested. The automated accessibility check of Section 9.10 found faults on four of 15 public pages. They were fixed, and the rerun on 22 December 2026 found none. That is a pass on automated rules for public pages in the light theme, not a usability score.

Table 12.2 puts each technical claim beside the way it was checked and what that check leaves out.

### Table 12.2 — Technical assurance: claims, checks and gaps

| Claim | How it was checked | Level | Not covered |
| --- | --- | --- | --- |
| Must requirements work | A tagged test for each of the 38 (§12.2) | Tested | Acceptance by an office holder |
| Data rules hold in the database | Tests on SQLite and an in-memory store (§9.4.2) | Tested | PostgreSQL, the database actually used |
| Access rules are enforced | Refusal tests, and a catalogue of endpoint rules compared in the pipeline (§9.8) | Tested | An independent audit; a penetration test |
| Security controls are in place | ASVS 4.0.3 level 2 checklist (§8.11) | Assessed | Five families; edition 5.0.0 |
| Code and packages are scanned for known faults | CodeQL and package checks (§9.8) | Tested | Dart code, container image, running system |
| A backup can be restored | One drill, 95 tables and 7,811 rows (§10.5) | Tested | A daily schedule; the hosted database |
| Public pages are accessible | axe-core on 15 pages (§9.10) | Tested | Signed-in pages, dark theme, keyboard, screen readers |
| Response time meets its target | None (§9.9) | Not measured | All of it |

## 12.5 Stakeholder and Expert Evaluation

The only source is the two formal reviews of Section 9.2. The specification review found five defects and the architecture audit raised fifteen items. No office holder has signed an acceptance checklist.

## 12.6 Answering the Research Questions

**RQ1** asks what requirements characterise a platform of this kind. The answer is the requirement set of Chapter 3. The specification review found five defects in it, listed in the requirements catalogue. By the trace of Section 12.2, every Must requirement has a tagged test. No office holder has accepted the result, so the set is shown to be buildable and tested but not accepted.

**RQ2** asks which architecture meets those requirements for a single maintainer on a small budget. The answer offered is the layered single-deployment design of Chapter 6. The evidence is the complexity and coverage of Table 12.1 and the cost of Section 10.6. The cost is an estimate and coupling was not measured, so the answer is supported but not proved.

**RQ3** asks how far the Association's governance can be put into software without losing its legitimacy. Section 3.7 sorts the sixteen constraints into five classes. Nine, the six Deterministic and three State ones, can be decided or computed by code. The two Evidence constraints can be supported by a record that a person still judges. The three Procedural and two Authority constraints stay with people. The software can track the steps, record the outcome and run the ballot mechanics the Election Commission directs. This is what the rules allow, not proof that each is enforced: eight of the sixteen have a tagged test. The criterion of Section 4.5 asked for every mandatory constraint to be enforced and for governance endpoints to conform to ASVS. It is not fully met: half the constraints have no tagged test, and the access-control result is my own assessment (§8.11).

Table 12.3 follows one constraint of each class from its clause to its evidence. It shows how the classes work on this case. It does not validate them for other institutions.

### Table 12.3 — One constraint of each class, from clause to evidence

| Class and constraint | What the code does | Tagged test | What stays with people |
| --- | --- | --- | --- |
| Deterministic: DC-03, who may vote (Art. III §B) | `VoteOnConstitutionAsync` refuses a non-voting tier or a member in arrears and stores the basis with the vote | Yes, DC-03 | Nothing once the tier is assigned |
| State: DC-11, the quorum (Art. IV) | `GetQuorumAsync` computes half of the elected members and leaves advisors out | Yes, DC-11 | Calling the meeting |
| Evidence: DC-02, no partisan office (Art. III) | No check exists. An officer sets the status, and a change to or from termination or arrears needs a written reason | None | Finding out and deciding, although the clause calls suspension automatic |
| Procedural: DC-13, amendment (Art. VIII) | `OpenAmendmentAsync` refuses voting before 14 days of circulation; the tally reports whether two thirds is met | Yes, DC-13 | The meeting's decision and ratification |
| Authority: DC-15, the ballot (Art. V) | `RunOrRequestAsync` holds the election actions that need a second person until one approves | By requirement only, FR-39 | Conduct, count and declaration, which belong to the Election Commission |

**RQ4** asks what measured quality the system reaches. The answer is Table 12.1. Complexity and coverage are measured, security is self-assessed, and performance and usability are unknown.

## 12.7 Discussion

The literature on electronic voting (§2.7) warns against moving a vote online without keeping the checks that made the paper vote trusted. The design here follows that warning. It keeps the offices, the forms and the seals of the paper process and puts the record-keeping and the ballot mechanics into software.

The survey of Section 2.9 found that general alumni products do not carry an institution's own constitution, and Section 2.11 stated the gap: the survey found none that encodes one. This system was built to do so.

## 12.8 Comparison against the Existing Manual System

No task was timed before or after, so this comparison is a description and not a measurement. It follows the four problems of Section 1.2.

- **The roll.** Applications and payments were kept in different places. Both now sit on one member record, from which standing and the electoral roll are worked out.
- **Money.** A member had no receipt. A member now submits proof of payment, an officer verifies it, and the system issues a receipt.
- **Governance.** The constitution circulated as an attachment. The version in force, the committee and open amendments are now published.
- **Memory.** Knowledge left with the office holder. Approvals and payments are now recorded with who acted and when.

The election engine has not been used in a live election, so balloting is still done by hand. Authority over it stays with the Election Commission, as the constitution requires.

## 12.9 Threats to Validity

The threats are grouped in the usual four kinds [28].

**Construct validity** is about whether the measures mean what I say they mean. Coverage is not test quality, and a requirement tag is not proof. I report each measure as what it is.

**Internal validity** is about whether something else explains the results. I built the system, wrote the tests and assessed the security, and one person in all three roles will miss the same things three times. The two formal reviews are the only check on my own reading, and the second records that two of its streams did not complete. The backend tests run almost entirely on SQLite and an in-memory store (§9.4.2), so a fault that only PostgreSQL shows could pass them.

**External validity** is about whether the conclusion holds elsewhere, and here the threat is heaviest. The platform was affordable because I brought my own project library from 2024 and did not charge for my time. The conclusion transfers only to an institution that has such a person. There is also one case, one Association and one constitution.

**Conclusion validity** is about whether the numbers support the claims. There is no usability sample, no response time and no control condition, so no claim is made about speed, ease of use or improvement over the manual system.

## 12.10 Limitations of the Artefact

The system runs as a single instance and cannot be scaled out without first moving its caches out of process. The database backup script and its restore were tried on a local copy only, and no daily backup is scheduled. Code and packages are scanned, but the Dart code, the container image and the running system are not, and there has been no penetration test. No alert is raised when the system fails. The mobile client's layout tests run on one machine only. Mutation testing was not run. One person can maintain the system today.

## 12.11 Reflection on the Design Science Contribution

The artefact is the system. The contribution that may travel is the way of sorting an institution's rules before building anything: which rules a program can enforce, which it can only record, and which must stay with a named office. Another association with a different constitution could use the same five classes and would get a different split.

What does not travel is the cost. Section 12.9 gives the reason.
