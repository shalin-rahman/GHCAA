# PART IV — EVALUATION AND CLOSURE

# Chapter 12 — Results, Evaluation and Discussion

**What this chapter owns.** What the evidence showed, and what it means. Every result in the
dissertation is reported here and only here.

**What it must not repeat.** How anything was tested or measured, which is Chapter 9, and what was
promised, which is §4.5. This chapter is read against Table 4.3 row by row, including the three
commitments §4.5 records as reduced or not run. §12.6 answers the four research questions directly;
RQ3's answer applies the five-class scheme of §3.7 to the delivered system.

## 12.1 Overview of the Delivered Artefact

The delivered system has three parts: an API that holds the rules and the data, a web client for
members and office holders, and a mobile client for members. It covers membership, dues, events,
committees, elections and the Association's published constitution. It runs today on the shared
test environment described in §10.1, deployment architecture, environments and containers.

On 21 December 2026, the tree held 50 API controllers with 432 route attributes. The backend suite had 1,843 test methods and 454 parameterised case rows. The web client had 140 unit spec files under the source tree, of which the runner executed 138 with 1,240 test cases, plus 32 end-to-end and visual spec files, and the mobile client had 81 test files with 450 cases. Each figure comes from a count command run against the tree on that date. They count tests written, not tests passing. §12.2 and §12.3 report outcomes.

Figures 12.1 to 12.3 show three screens of the web client. They come from the local membership walkthrough run on 27 November 2026 with demo data. No real member appears in them.

#### Figure 12.1 — Approvals queue of the admin portal, with two pending applications

![Approvals queue](figures/ui-approvals-queue.png)

#### Figure 12.2 — Member dashboard after the first login

![Member dashboard](figures/ui-member-dashboard.png)

#### Figure 12.3 — Digital membership card

![Digital ID card](figures/ui-digital-id-card.png)

## 12.2 Functional Evaluation

The first commitment of Table 4.3 is that every requirement of priority Must is traced to code and
to a test. The traceability matrix is Table 3.2 in §3.6, prioritisation and traceability.

## 12.3 Quality Evaluation against ISO/IEC 25010

Each quality characteristic is reported with the metric of Table 4.1 and its threshold. Where a
metric was not taken, the row says so. An empty row is a finding, not something to hide.

Testability is the one characteristic with figures. The backend suite passed 2,343 tests with none failing, and the web suite passed 1,240. Line coverage was between 69% and 89% in the four backend projects and 62% in the web client, as §9.12.5 sets out. Maintainability is only partly covered. Cyclomatic complexity has a mean of 3.8, and 27 of 1,728 backend methods (1.6%) score above 20, led by the member import at 100. Coupling and the maintainability index were not measured. The other characteristics have no figure.

## 12.4 Performance, Security and Usability Results

No performance or load measurement has been run, as §9.9, performance and load testing, explains. The response-time and concurrency targets of §3.4 are open. The one attempt, on 21 December 2026, was refused by the host's bot challenge.

Security is reported as my own assessment against OWASP ASVS level 2. A requirement marked as met
has not been checked by anyone independent.

Usability was not tested with users. No task success rate or System Usability Scale score exists, so the target of 68 in §3.4 is open. The automated accessibility check in §9.10 found four violations on four of 15 public pages. The defects were fixed, and a rerun on 22 December 2026 found none on the 15 pages. That is a pass on automated rules for public pages in the light theme, not a usability score.

## 12.5 Stakeholder and Expert Evaluation

One source is available. The formal reviews of §9.2, the software quality
assurance plan, judged the specification and the architecture, with the findings logged in
the review record.

## 12.6 Answering the Research Questions

Each question is answered below with the evidence behind the answer and how far that evidence
reaches.

**RQ1** asks what requirements characterise a platform of this kind. The answer is the requirement
set of Chapter 3, and its fitness is judged by the trace of §12.2, functional evaluation, and the
defects the specification review found.

**RQ2** asks which architecture meets those requirements for a single maintainer on a small budget.
The answer offered is the layered single-deployment design of Chapter 6, judged by the
maintainability metrics and by the cost of §10.6, operating cost, maintenance and handover.

**RQ3** asks how far the Association's governance can be put into software without losing its
legitimacy. §3.7, domain constraints, sorts each constraint into five classes: Deterministic,
State, Evidence, Procedural and Authority. The method of answering is fixed even though the count
is not. The first two classes can be enforced by code alone. The Evidence class can be supported by
code that keeps a record, but a person still judges the record. The Procedural and Authority
classes stay with people, and the software can only refuse to proceed until the person has acted.

**RQ4** asks what measured quality the system reaches. The answer is §12.3, quality
evaluation against ISO/IEC 25010, and §12.4, performance, security and usability results, taken
together and read with the three reduced commitments in mind.

## 12.7 Discussion

The literature of §2.7, digital governance and e-voting, warns against moving a vote online without
keeping the checks that made the paper vote trusted. The design here follows that warning. It keeps
the offices, the forms and the seals of the paper process and puts the record-keeping into
software. Whether that was enough is a question for the results of §12.6.

The survey of §2.9, existing systems, found that general alumni products do not carry an
institution's own constitution. The gap stated in §2.11, the research gap, was that no reported system
encodes one. The system was built to do so.

## 12.8 Comparison against the Existing Manual System

Before this project the Association kept its records in paper files and spreadsheets and ran its
elections on paper. The comparison is made on what an office holder has to do for the same task,
before and after.

## 12.9 Threats to Validity

The threats are grouped in the usual four kinds [28].

Construct validity is about whether the measures mean what I say they mean. Coverage is not test
quality, and a usability score is not usefulness. I report each measure as what it is and do not
stretch it. The performance figure is the clearest case: it is a single-client response time and is
named as that everywhere.

Internal validity is about whether something else explains the results. I built the system, wrote
the tests and assessed the security. One person in all three roles will miss the same things three
times. The two formal reviews are the only check from outside my own reading, and the second
records that two of its streams did not complete. The backend tests run on SQLite and an in-memory
store and not on PostgreSQL, so a fault that only PostgreSQL shows could pass them.

External validity is about whether the conclusion holds elsewhere, and here the threat is heaviest.
The platform was affordable because I brought my own project library from 2024 and did not charge
for my time. The conclusion that a small institution can build and run such a system transfers only
to an institution that has such a person. There is also one case, one Association and one
constitution.

Conclusion validity is about whether the numbers support the claims. The usability sample is small
and has no control condition, so I describe it and do not test hypotheses on it.

## 12.10 Limitations of the Artefact

The system runs as a single instance and cannot be scaled out without first moving its caches out
of process. No database backup is documented. No automated security scanner runs, and there has
been no penetration test. No alert is raised when the system fails. The mobile client's layout
tests run on one machine only. Mutation testing was not run. One person can maintain the system
today.

## 12.11 Reflection on the Design Science Contribution

The artefact is the system. The contribution that may travel is the way of sorting an institution's
rules before building anything: which rules a program can enforce, which it can only record, and
which must stay with a named office. Another association with a different constitution could use
the same five classes and would get a different split.

What does not travel is the cost. §12.9, threats to validity, gives the reason.

## 12.12 Summary

This chapter sets out where each result belongs and how each research question is answered.
The threats and limitations are stated in full.

## Figures and Tables

The figures and tables of this chapter appear in the sections above.

