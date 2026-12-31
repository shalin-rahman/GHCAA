# PART I — PROBLEM AND CONTEXT

# Chapter 1 — Introduction

## 1.1 Research Context: Alumni Relations as an Institutional Function

An alumni association has members but no employees, obligations but no guaranteed revenue, and elected
officers but no full-time secretariat. Everything it does depends on a record of who its members are, and
that record decays as people move, change telephone numbers and stop paying subscriptions.

The higher-education literature treats alumni relations mainly as the front end of fundraising. Monks found
that giving follows the quality of the undergraduate experience and sustained contact after graduation, not
income alone [8]. Weerts and Ronco showed that the activities which predict money are not the ones which
predict time [9]. Both findings mean that an alumni platform is worth having only if its record survives a
decade. That literature assumes an advancement office, a CRM licence and paid staff. A government college
alumni association in Bangladesh has volunteers, a constitution and the treasurer's notebook.

The association studied here is also a governed body. Its constitution has twelve articles, five membership
tiers with different rights, an Executive Committee of fifteen positions with a three-year term, a quorum
rule, and an amendment procedure requiring a two-thirds majority at an Annual General Meeting. A separate set
of seven election documents covers regulations, an operational manual, a code of conduct, manual balloting,
forms, ballot sealing and counting authorisation. Where the code disagrees with the constitution, the code is
wrong.

## 1.2 Problem Domain: the Govt. Haraganga College Alumni Association

Govt. Haraganga College was established on 18 December 1938. The Association, called HARAGANGIAN in its own
documents, records its founding date as 29 November 2025. Version 4.2 of its constitution took effect on
1 July 2026.

Before this project, applications were made on paper and alumni status was verified by someone looking at a
certificate. Subscriptions were collected in cash or by transfer to an officer's personal mobile wallet, and
written in the treasurer's ledger. The constitution circulated as a PDF attached to messages. No election had
yet been run under it. Four consequences drove the project:

- **The roll is unknowable.** Payments and applications were recorded in different places, so nobody could
  state how many members there were or who was entitled to vote.
- **Money and trust are coupled.** A member had no receipt, and an officer had no statement to show that what
  came in matched what was recorded.
- **Governance is invisible.** Members could not see the constitution that bound them, the committee that
  represented them, or the amendments proposed on their behalf.
- **The institutional memory is one person deep.** Individual officers knew who had paid and who had been
  approved, and that knowledge is lost when the committee changes.

## 1.3 Problem Statement

The Association needs four things from a system of record: an auditable membership roll, with a verification
step an officer can defend; a way to collect and record money without holding payment credentials it cannot
obtain or protect; governance documents and processes visible to members, without software replacing the
procedures the constitution sets; and a system one volunteer can run indefinitely with no licence budget.
Figure 1.1 draws the boundary this implies.

No off-the-shelf product meets all four, as Chapter 2 argues. What is missing is the combination: governance
rules in depth at close to zero operating cost, with manual payment as a deliberate design choice. Other
college alumni bodies have the same need, so the platform is built to be reconfigured for a new institution
and not rebuilt (§6.8, on configuration-driven design).

## 1.4 Conceptual Framework

Three kinds of input govern the work: the Association's own rules, whose binding clauses become the domain
constraints of Section 3.7; current practice, which the software must preserve or deliberately replace; and
the operating reality of one volunteer maintainer, no licence budget, no gateway credentials, and members on
mid-range handsets over mobile data.

The artefact is a running platform, built and revised over increments. Design science, set out in Chapter 4,
allows its construction to count as research: each increment answers a stated problem and is evaluated before
the next is specified. The outputs are the artefact, deployed to a shared test environment and not yet in real
use, and the evidence about it: requirement closure, quality measured against the thresholds declared in
Section 4.5, the operating cost of Section 10.6, and the comparison with manual practice in Section 12.8.

## 1.5 Research Questions

**RQ1.** What functional and quality requirements characterise an alumni-management platform for a
resource-constrained institution in a low-bandwidth, mobile-first, cash-and-manual-payment context?
*Answered by* Chapter 3 and Section 12.2, the functional evaluation.

**RQ2.** Which architectural approach best satisfies those requirements under a single-maintainer, low-budget
sustainability constraint, and at what cost? *Answered by* Section 6.2, the alternatives assessment; Section
6.10, the design decisions; Section 10.6, the cost model; and Section 9.12, the size and complexity metrics.

**RQ3.** To what extent can institutional governance processes, meaning the constitution, elections, committee
terms and member voting, be encoded as software without loss of procedural legitimacy? *Answered by* Section
3.7, the domain constraints; Section 5.5, the business rules; Section 8.8, on governance integrity; and
Section 12.6, which draws the boundary the project settled on.

**RQ4.** What measurable quality is achieved by the resulting artefact against ISO/IEC 25010 characteristics,
and what does that reveal about the approach? *Answered by* the strategy of Section 4.5 and the results in
Sections 12.3 to 12.5.

RQ3 is the central question. RQ1 and RQ2 come first because without an artefact there is nothing to ask RQ3
about, and RQ4 supplies the measurements. ISO/IEC 25010 names eight characteristics: functional suitability,
performance efficiency, compatibility, usability, reliability, security, maintainability and portability.

## 1.6 Aims and Objectives

**Aim.** To design, build and evaluate a sustainable alumni-management platform for a governed,
resource-constrained association, and from that to establish how far institutional governance can be encoded in
software before procedural legitimacy is damaged.

| # | Objective | Serves | Delivered in |
| --- | --- | --- | --- |
| O1 | Elicit and specify the requirements, including those the constitution and election code impose, to ISO/IEC/IEEE 29148 | RQ1 | Ch. 3 |
| O2 | Review the literature and existing products to establish the gap | RQ1, RQ2 | Ch. 2 |
| O3 | Select and justify an architecture against the quality scenarios and the sustainability constraint | RQ2 | Ch. 6 |
| O4 | Model the behaviour and encode the constitutional rules as traceable, testable business rules | RQ3 | Ch. 5 |
| O5 | Implement the API, web and mobile clients | RQ1, RQ2 | Ch. 7 |
| O6 | Verify and validate the artefact at every test level | RQ4 | Ch. 9 |
| O7 | Design, operate and cost a deployment that one volunteer can sustain | RQ2 | Ch. 10 |
| O8 | Evaluate the artefact against ISO/IEC 25010, the manual process and the research questions | RQ3, RQ4 | Ch. 12 |

## 1.7 Scope, Delimitations and Assumptions

**In scope.** Registration and approval; profiles with per-field privacy; authentication with one-time
passwords and social sign-in; the directory; dues and manual payment with proof and verification; the ledger;
events with waitlisting, QR attendance and a gallery; news, notices and mass communication; a job board; the
constitution hub with amendment voting; Executive Committee records; member polls; identity cards and
certificates; and the administration of all of these. The clients are one Angular application and one Flutter
application. Mentorship requests, scholarships, fundraising campaigns and the document archive were built
beyond the requirements of Appendix A, so the trace in Appendix B does not cover them.

**Out of scope, by decision.** Payment gateway integration is present in the codebase but unconfigured
(§8.7, on payment risk). The ledger is a record, not an accounting package. The platform keeps the voter roll
and runs the ballot mechanics the Election Commission directs, but authority over conduct and result stays
with the Commission (§8.8, on governance integrity). There is no offline-first mobile synchronisation, no
native desktop client, no machine-learning recommendation and no external large language model; the in-app
assistant is a rule-based intent classifier over the Association's own data.

**Delimitations.** This is a single case in the sense of Runeson and Höst [10], with the external-validity
limits that implies. Chapter 12 argues what transfers to comparable institutions.

**Assumptions.** Members mostly reach the platform on a mobile browser with intermittent connectivity.
Administrators are volunteers, so workflows must be forgiving and reversible. The Association cannot commit to
a recurring licence. The constitution will be amended, so version handling is a requirement.

## 1.8 Research Method in Brief

The work is a design science study in the sense of Hevner et al. [4], organised as the six activities of
Peffers et al. [5]: problem identification, objectives, design and development, demonstration, evaluation and
communication. Delivery was incremental, because a single unpaid maintainer needs a working system after every
increment (§4.4, on the process model). Metrics, instruments and thresholds are declared in Section 4.5 before
any measurement is reported, so that Chapter 12 cannot choose its criteria after seeing the results.

## 1.9 Contributions of this Work

Three contributions are claimed, and Section 13.1 substantiates them.

1. A method for encoding the written constitution of a voluntary association as traceable software business
   rules. Every rule carries the article that mandates it, and a five-class scheme (deterministic, state,
   evidence, procedural, authority) decides what the software may do with it. The method is applied to all
   sixteen constraints of Section 3.7, enforced through the rules of Section 5.5, pinned for eight of them by
   the tagged tests of Section 9.4.3, and used to answer RQ3 in Section 12.6.
2. An account of an alumni platform whose payment gateway credentials are unavailable by policy, with the
   security and operational consequences of manual payment and uploaded proof (§8.7).
3. A characterisation of the requirements of an alumni association under a single-maintainer,
   zero-licence-budget constraint, with the architecture recorded against those constraints (Chapter 6).

The clients, the API, the schema, the CI pipeline, the document generation and the shared control library are
engineering; no novelty is claimed for them. The work reuses clean architecture [1], the enterprise patterns
of Fowler [2], the design patterns of Gamma et al. [3], ASP.NET Core, Entity Framework Core, Angular and
Flutter, the design science frameworks [4], [5], the ISO/IEC 25010 quality model [6] and the OWASP ASVS
checklist [7]. It does not claim a secure electronic voting scheme.

## 1.10 Stakeholders and Beneficiaries

The core stakeholders run or study the system: the Information and Technology Secretary, who needs a platform
one person can maintain; the Treasurer, who needs an auditable ledger; the General Secretary, who issues
minutes and notices; the Executive Committee officers; and the maintainer as researcher. The direct
stakeholders are the members, whose standing it records, and the Election Commission, which needs a defensible
voter roll. Prospective members, donors, the message and identity providers and the payment channels meet it
from outside. The college administration, the constitution and election code, and the members' expectation of
privacy bind them all.

## 1.11 Structure of the Dissertation

Part I states the problem: Chapter 2 reviews the literature and Chapter 3 specifies the requirements. Part II
covers the method (Chapter 4), the behaviour and business rules (Chapter 5) and the architecture (Chapter 6).
Part III covers implementation (Chapter 7), security (Chapter 8), verification (Chapter 9), deployment and cost
(Chapter 10) and project management (Chapter 11). Part IV evaluates the platform and answers the research
questions (Chapter 12), then concludes (Chapter 13). In the department's report template, Methodology is
Chapters 3 to 6, Implementation is Chapters 7 to 10, and Results is Chapters 9 and 12.

---

## Figures

### Figure 1.1 — Context diagram (DFD Level 0): platform boundary and external entities

```mermaid
flowchart LR
    G([Guest]):::ext
    M([Member]):::ext
    A([Officer / Admin]):::ext
    SA([SuperAdmin]):::ext
    P((GHCAA<br/>Platform)):::sys
    EMAIL([Email / SMS<br/>provider]):::ext
    SOCIAL([Google / Facebook<br/>identity]):::ext
    MFS([bKash / Nagad /<br/>bank channel]):::ext

    G -->|application,<br/>content requests| P
    P -->|public content,<br/>application status| G
    M -->|profile, dues proof,<br/>registration, votes| P
    P -->|ID card, receipt,<br/>notices, results| M
    A -->|approvals,<br/>verifications| P
    P -->|work queues,<br/>ledger, reports| A
    SA -->|config, roles| P
    P -->|audit records| SA
    P -->|codes, notices,<br/>bulk mail| EMAIL
    SOCIAL -->|identity<br/>assertion| P
    M -.->|payment made<br/>outside the platform| MFS
    MFS -.->|reference quoted<br/>as proof| M

    classDef ext fill:#eef,stroke:#446,stroke-width:1px
    classDef sys fill:#ffe9b3,stroke:#8a6d1f,stroke-width:2px
```

The dashed path is the position of Section 8.7, the no-gateway-keys posture. Only a claim with
evidence enters the platform, and an officer verifies it. The platform never holds a payment credential.
