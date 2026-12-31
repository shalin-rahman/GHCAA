# PART I — PROBLEM AND CONTEXT

# Chapter 1 — Introduction

## 1.1 Research Context: Alumni Relations as an Institutional Function

An alumni association has members but no employees, obligations but no guaranteed revenue, and
elected officers but no full-time secretariat. Everything it does depends on a record of who its
members are, and that record decays as people move, change employers and telephone numbers, and stop
paying subscriptions.

The higher-education literature treats alumni relations mainly as the front end of fundraising.
Monks, studying young graduates of selective American institutions, found that giving follows the
quality of the undergraduate experience and sustained contact after graduation, not income alone
[8]. Weerts and Ronco separated donors from volunteers and from those who do both, and showed that
the activities which predict money are not the ones which predict time [9]. For a system builder
both findings mean that engagement is a long record, and that an alumni platform is worth having
only if the record survives a decade.

That literature assumes an advancement office, a CRM licence and paid staff. A government college
alumni association in Bangladesh has volunteers, a constitution, and whatever the treasurer keeps in
a notebook. The practical question is therefore how to get a durable, honest record in place and
keep it running on nobody's salary.

The association studied here is also a governed body. It has a written constitution of twelve
articles, five membership tiers with different rights, an Executive Committee of fifteen positions
with a three-year term, a quorum rule, and an amendment procedure requiring a two-thirds majority at
a properly convened Annual General Meeting. A separate set of seven election documents covers
regulations, an operational manual, a code of conduct, manual balloting, forms, ballot sealing and
counting authorisation. Software for such a body is not free to invent rules. Where the code
disagrees with the constitution, the code is wrong.

## 1.2 Problem Domain: the Govt. Haraganga College Alumni Association

Govt. Haraganga College was established on 18 December 1938. The Association, called HARAGANGIAN in
its own documents, records its founding date as 29 November 2025. The current version of its
constitution, v4.2, took effect on 1 July 2026.

Before this project, membership applications were made on paper at reunions or through an officer.
Alumni status was verified by someone looking at a certificate or testimonial. Subscriptions were
collected in cash, or occasionally by transfer to an officer's personal mobile wallet, and written
in the treasurer's ledger. Announcements went out through Facebook groups and word of mouth. The
constitution circulated as a PDF attached to messages, so no member could be certain which version
governed. No election had yet been run under it.

Four consequences of that arrangement drove the project.

**The roll is unknowable.** Payments were recorded in one place and applications in another, so
nobody could state how many members the Association had. The question "who is entitled to vote" had
no answer, although the constitution ties the right to vote to good standing.

**Money and trust are coupled.** Collection through officers' personal wallets works only among
people who know each other. A member had no receipt to keep, and an officer had no statement to show
that what came in matched what was recorded.

**Governance is invisible.** Members could not see the constitution that bound them, the committee
that represented them, or the amendments proposed on their behalf.

**The institutional memory is one person deep.** Individual officers knew who had paid and who had
been approved. The three-year committee term means this knowledge is periodically lost.

## 1.3 Problem Statement

The Association needs four things from a system of record. It must give an auditable membership roll,
with a verification step an officer can defend. It must collect and record money without holding
payment credentials the Association cannot obtain or protect. It must make governance documents and
processes visible to members, without letting software quietly replace the procedures the
constitution sets. And one volunteer must be able to run it indefinitely with no licence budget.
Figure 1.1 draws the boundary this statement implies.

No off-the-shelf product meets all four, as Chapter 2 argues. Commercial alumni platforms assume a
recurring licence and an advancement office. Open-source membership systems assume a payment gateway
and leave governance to plugins. General-purpose CRM offers configurable pipelines but nothing for
constitutional tiers, committee terms or amendment voting. What is missing is the combination:
governance rules in depth at close to zero operating cost, with manual payment as a deliberate
design choice.

Other college alumni bodies have the same need, so the platform is built to be reconfigured for a new
institution and not rebuilt (§6.8, on configuration-driven design).

## 1.4 Conceptual Framework

Three kinds of input govern the work. The first is the Association's own rule set: the constitution
at version 4.2 and the seven election documents, whose binding clauses become the domain constraints
of Section 3.7 and are not negotiable with any stakeholder. The second is current practice, meaning the
paper form, the treasurer's ledger and the recognition-based approval described in Section 1.2, which the
software must preserve or deliberately replace. The third is the operating reality: one volunteer
maintainer, no licence budget, no payment-gateway credentials, and members on mid-range handsets over
mobile data.

The artefact is a running platform, built and revised over increments. The design-science position of
Chapter 4 is what allows its construction to count as research: each increment answers a stated
problem and is evaluated before the next is specified. Each constitutional rule in the design traces
back to its clause, which Section 3.6, on traceability, and Section 9.4.3, on testing the constitutional rules,
show.

The outputs are of two kinds. One is the artefact, deployed to a shared test environment and not
yet in real use. The other is the evidence about it: requirement closure, the quality measurements against
the thresholds declared in advance in Section 4.5, the operating cost of Section 10.6, and the comparison with the
manual practice it is meant to replace in Section 12.8.

Findings from use, review and deployment failures came back into the work as new requirements, and
Section 11.1 reports how much of the delivered work arrived that way. That loop is the design cycle of Section 4.2.

## 1.5 Research Questions

Each question is answerable from evidence presented later in this document.

**RQ1.** What functional and quality requirements characterise an alumni-management platform for a
resource-constrained institution in a low-bandwidth, mobile-first, cash-and-manual-payment context?

*Answered by:* the requirements engineering of Chapter 3, validated in the formal technical review of Section 3.8 and
closed against the delivered artefact in Section 12.2, the functional evaluation.

**RQ2.** Which architectural approach best satisfies those requirements under a single-maintainer,
low-budget sustainability constraint, and at what cost?

*Answered by:* the alternatives assessment of Section 6.2, the decision records of Section 6.10, the operational
cost model of Section 10.6, and the maintainability metrics of Section 9.12.

**RQ3.** To what extent can institutional governance processes, meaning the constitution, elections,
committee terms and member voting, be encoded as software without loss of procedural legitimacy?

*Answered by:* the domain constraints of Section 3.7, the business rules catalogue of Section 5.5, the governance
integrity discussion of Section 8.8, and the argument in Section 12.6 that draws the boundary the project
actually settled on.

**RQ4.** What measurable quality is achieved by the resulting artefact against ISO/IEC 25010
characteristics, and what does that reveal about the approach?

*Answered by:* the evaluation strategy declared in Section 4.5 and executed in Sections 12.3 to 12.5, the
evaluation results.

ISO/IEC 25010 is the international product quality model. It names eight characteristics:
functional suitability, performance efficiency, compatibility, usability, reliability, security,
maintainability and portability. Chapter 3 classifies each quality requirement under one of them,
and Sections 12.3 to 12.5 report the measured result for each.

RQ3 is the central question. RQ1 and RQ2 come first because without an artefact there is nothing to
ask RQ3 about, and RQ4 supplies the measurements behind the answers.

## 1.6 Aims and Objectives

**Aim.** To design, build and evaluate a sustainable alumni-management platform for a governed,
resource-constrained association, and from that to establish how far institutional governance can be
encoded in software before procedural legitimacy is damaged.

| # | Objective | Serves | Delivered in |
| --- | --- | --- | --- |
| O1 | Elicit and specify the requirements of the Association, including the constraints imposed by its constitution and election code, to ISO/IEC/IEEE 29148 | RQ1 | Ch. 3 |
| O2 | Review the alumni-relations, architecture, governance and security literature, and survey existing products, to establish the gap | RQ1, RQ2 | Ch. 2 |
| O3 | Select and justify an architecture against the quality-attribute scenarios and the sustainability constraint, recording the trade-offs | RQ2 | Ch. 6 |
| O4 | Model the system's behaviour and encode the constitutional rules as traceable, testable business rules | RQ3 | Ch. 5 |
| O5 | Implement the API, web and mobile clients, including membership, payments, events, communication and governance | RQ1, RQ2 | Ch. 7 |
| O6 | Verify and validate the artefact at unit, integration, system, security, performance and acceptance levels | RQ4 | Ch. 9 |
| O7 | Design and operate a deployment that a single volunteer can sustain, and cost it | RQ2 | Ch. 10 |
| O8 | Evaluate the artefact against ISO/IEC 25010, against the manual process it replaces, and against the four research questions | RQ4, RQ3 | Ch. 12 |

## 1.7 Scope, Delimitations and Assumptions

**In scope.** Member registration and the approval workflow; profile management with per-field
privacy control; authentication, including one-time password verification and social sign-in; the
membership directory; dues generation and manual payment with proof upload and administrative
verification; the financial ledger; events with registration, waitlisting, QR-coded attendance and a
moderated photograph gallery; news and notices; mass communication; a moderated job board;
mentorship requests; scholarships; fundraising campaigns that record pledges; a document archive; the
constitution hub with version history and amendment voting; Executive Committee records; member
polls; digital identity cards and certificates; and the administration of all of these. The clients
are a public web site, a member portal and admin console in the same Angular application, and a
Flutter mobile application. Mentorship requests, scholarships, fundraising campaigns and the document
archive were built beyond the requirements of Appendix A, the requirement catalogue. No requirement
describes them, so the trace in Appendix B does not cover them.

**Out of scope, by decision.** Live payment gateway integration is present in the codebase but
deliberately unconfigured; Section 8.7, on payment risk, gives the reasoning. Statutory accounting and
audit filing are not attempted; the ledger is a record, not an accounting package. The platform holds
no authority over Executive Committee elections. It keeps the voter roll and the candidate
information, and it runs the ballot mechanics the Election Commission directs. Authority over conduct
and result stays with the Commission, and Section 8.8, on governance integrity, explains why that separation
is deliberate. There is no offline-first mobile synchronisation, no native desktop client,
no machine-learning recommendation, and no external large language model; the in-app assistant is a
rule-based intent classifier over the Association's own data.

**Delimitations.** The study concerns one association. Chapter 12 argues what transfers to
comparable institutions and what does not, but the evaluation is a single case in the sense of
Runeson and Höst [10], with the external-validity limits that implies.

**Assumptions.** Members have a smartphone with intermittent connectivity and mostly reach the
platform on a mobile browser. Administrators are volunteers, not trained operators, so administrative
workflows must be forgiving and reversible. The Association cannot commit to a recurring software
licence. The constitution will be amended during the system's life, so version handling is a
requirement.

## 1.8 Research Method in Brief

The work is a design science research study in the sense of Hevner et al. [4], organised as the six
activities of Peffers et al. [5]: problem identification, definition of objectives, design and
development, demonstration, evaluation, and communication. The relevance cycle is the Association's
own process and documents. The rigour cycle is the literature of Chapter 2 and the standards listed
in the front matter. The design cycle is the increments of Chapter 7 and their verification in
Chapter 9.

Delivery was incremental and iterative, because a single unpaid maintainer working irregular hours
needs a working system after every increment (§4.4, the process-model justification). The metrics,
instruments and thresholds are declared in the evaluation strategy of Section 4.5 before any measurement is
reported, so that Chapter 12 cannot choose its own criteria after seeing the results.

## 1.9 Contributions of this Work

The three claims are stated in full in the front matter under Statement of Contributions and are
substantiated in Section 13.1. The first is a traceable method for turning a voluntary association's written
constitution into software business rules. With it comes the five-class scheme of Section 3.7, which decides
for each rule whether the software may enforce it, compute it, collect evidence for a person to
judge, support a procedure it does not decide, or stay out of it. The second is an account of a
payment design that uses no gateway, and what follows from it. The third is a description of the
requirements and architecture for one maintainer with no licence budget, recorded with its costs and
not presented as best practice.

The work does not claim a novel architectural style, a new development process, or a secure
electronic voting scheme. Chapter 6 uses clean architecture as Martin describes it [1] and the
enterprise patterns Fowler catalogues [2]. The contribution lies in the recorded reasoning about their
cost in this setting.

## 1.10 Stakeholders and Beneficiaries

| Ring | Stakeholder | Interest | Where their requirements appear |
| --- | --- | --- | --- |
| Core | Information and Technology Secretary | A platform maintainable by one person; the constitutional office responsible for it | NFR-M1 to NFR-M4 |
| Core | Treasurer | An auditable ledger and evidence for every receipt | FR-19 to FR-25 |
| Core | General Secretary | Minutes, correspondence, notices, AGM circulation | FR-26 to FR-31, FR-35 |
| Core | Executive Committee officer | Approve applications, verify payments, publish notices, run events, manage the committee record | FR-13, FR-23 to FR-31, FR-41 to FR-47 |
| Core | Maintainer as researcher | An artefact whose quality can be measured and reported honestly | Ch. 4, Ch. 12 |
| Direct | Ordinary member | Join, pay, be visible in the directory, attend events, see the constitution, vote where entitled | FR-01 to FR-22, FR-32 to FR-40, FR-48 to FR-54 |
| Direct | Election Commission | A defensible voter roll, ballot mechanics it directs, and authority over conduct and result | FR-38 to FR-40, §8.8 |
| Indirect | Prospective member and general public | Public information, a route to apply, published governance documents | FR-01, FR-32, FR-46, FR-47 |
| Indirect | Donors and sponsors | A campaign page to pledge to, and a record that the money was received | None; built beyond the requirements (§1.7) |
| Indirect | Email and SMS provider | Delivers codes and notices; never holds member data beyond the message | Figure 1.1 |
| Indirect | Google and Facebook identity | Supplies an identity assertion for sign-in; the platform keeps its own account | Figure 1.1 |
| Indirect | bKash, Nagad and bank channels | Money moves outside the platform; the member quotes a reference as proof | §8.7 |
| Outer | College administration | Correct use of the institutional name and crest, per Article I Section 5 | §3.7, DC-01 |
| Outer | Constitution and election code | The rules the software must not contradict | Ch. 3, DC-01 to DC-16 |
| Outer | Personal-data expectations | Members expect their details to be used only for the Association's purposes | §8.9 |

The Ring column gives each stakeholder's distance from the system: those who run or study it, those
whose records it keeps, those who meet its public pages or serve it from outside, and the bodies and
rules that bind them all. Members gain a record of their standing that does not depend on an
officer's memory, and officers can answer questions about the roll and the money.

## 1.11 Structure of the Dissertation

Part I states the problem: Chapter 2 reviews the literature and existing systems, and Chapter 3
specifies the requirements. Part II covers the research method and evaluation plan (Chapter 4), the
behaviour and business rules (Chapter 5) and the architecture (Chapter 6). Part III covers
implementation (Chapter 7), security (Chapter 8), verification (Chapter 9), deployment and cost
(Chapter 10) and project management (Chapter 11). Part IV carries out the evaluation plan and answers
the research questions (Chapter 12), then concludes (Chapter 13).

The department's report template names five chapters: Introduction (Chapter 1), Methodology (Chapters 3 to
6), Implementation (Chapters 7 to 10), Results (Chapters 9 and 12) and Conclusion (Chapter 13).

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
