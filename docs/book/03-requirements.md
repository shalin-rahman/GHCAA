# Chapter 3 — Requirements Engineering

This chapter follows the structure of ISO/IEC/IEEE 29148 [19]. Requirements are stated in the "shall" form,
each with an identifier, a source and a priority. The full tables are in Appendix A and the traceability
matrix is in Appendix B; the chapter explains what they contain and why. Quality requirements are classified by ISO/IEC 25010 characteristic [6] and cross-referenced to FURPS+
[20].

A substantial part of the requirement set is not open to negotiation, because the Association's constitution
and election documents dictate it. Those rules carry DC identifiers and are collected in Section 3.7, on domain
constraints. Section 3.2, on analysis and negotiation, records three
conflicts, one of them with a clause; the clause won.

## 3.1 Sources of the Requirements

Requirements came from four sources: the Association's governing documents, interviews with office holders and
members, observation of current practice, and the survey of existing products in Section 2.9. The Source column of
Appendix A names one of the four for every requirement. The value R marks the few that arrived as dated
requests after elicitation had closed. How each source was worked and who took part are part of the method in
Section 4.6, and the ethical position is in Section 4.8.

## 3.2 Requirements Analysis and Negotiation

Analysis produced three conflicts.

**Directory openness against member privacy.** Officers wanted a browsable directory with contact details.
Several members objected to their mobile number being visible to several hundred people they do not all know.
The directory therefore masks personal fields by default and each member chooses which to disclose (FR-03,
FR-05; the masking is described in §8.9, on personal data). Officers keep unmasked access for administration,
and that access is logged.

**Automatic termination for non-payment against Article X.** An officer asked for membership to end
automatically once dues had been outstanding for a set period, and I first accepted it. Article X requires a
procedure with notice and a right of appeal, and Article III Section E gives fifteen working days to appeal.
The requirement was reduced: the system computes standing, flags arrears and raises the work item, and an
officer changes the status with a reason (FR-24, DC-07).

**A payment gateway against the Association's position.** A gateway would have removed the verification work.
The Association holds no merchant account and cannot yet supply the documents a gateway asks for, and the
interim route, an individual's personal account, is the arrangement the project exists to end. The manual
path, with uploaded proof and officer verification, is therefore primary, and the gateway abstraction is in
place but not configured. Section 8.7 gives the reasoning and the cost to officers.

Requirements that arrived as solutions were rewritten as needs: "a Facebook login button" became FR-10, which
asks for a lighter credential burden at first contact and admits other means. Features that were never going to
be built were classed as out of scope, not deferred.

## 3.3 Requirements Specification

The catalogue holds fifty-seven functional requirements in nine areas: FR-01 to FR-55, with FR-29a and
FR-29b counted separately. Appendix A gives each in full; the sections below record only what a table row cannot. Priorities are MoSCoW: M must, S
should, C could. Sources are D for document analysis, with the clause cited, I for interview, O for
observation, C for competitor analysis and R for a dated stakeholder request.

Figures 3.1 and 3.2 draw the analysis-level domain model behind them, in two halves.

### 3.3.1 Membership, Registration and Profile

An application cannot be submitted until thirteen particulars are present: full name, email address, mobile
number, date of birth, gender, national identity number, father's name, mother's name, permanent address, blood
group, photograph, at least one college academic record and at least one professional record. The membership
number, `GHC-[Year]-[Serial]`, is allocated at approval and then serves as the login identifier and the identity
on the card and receipts. Allocating it earlier would put a number on a card the Association had not authorised.

FR-55 renames the `IsGHC` flag to `IsOrgProfile`, because a college-specific name is wrong once a second
institution uses the platform. No stored value or rule changes; FR-04 still governs which record is required.

### 3.3.2 Authentication, OTP and Session Management

FR-11 requires a change of role, a password reset or a change of membership status to take effect without
waiting for the token to expire; otherwise a terminated member keeps the rights of an active one for a time.
The mechanism is in Section 7.8, on security implementation, and the threat in Section 8.3, on authentication and session
security.

### 3.3.3 Events, Registration, Attendance and Gallery

FR-53 treats a member's album as content until an officer has approved it, as FR-27 does for news. Like FR-54 in
Section 3.3.9, it came as a dated request after elicitation had closed.

### 3.3.4 Payments, Dues and Financial Records

The ledger is append-only by requirement: FR-25 forbids amendment so that the treasurer can answer a challenge
about an old figure, which the paper ledger did not allow. Members pay by bKash, Nagad, bank transfer or cash,
always outside the platform. The platform holds the member's claim, the evidence and the officer's
verification, and no payment credential of any kind (§8.7, on payment security).

### 3.3.5 News, Notices and Communication

A notice is an official act of the Association under Article IV; a news item is content. FR-27 therefore refuses
a member's notice at submission, and does not rely on a hidden button. FR-29a and FR-29b give members their own
outbound communication history, with queued, sent, failed and unavailable states. That a member sees only their
own rows is NFR-S9, implemented as Section 8.4 describes, on authorisation.

### 3.3.6 Governance

The relationship between FR-36, FR-37 and FR-39 is the substance of this project's answer to RQ3.
The system decides eligibility, which is a question of fact traceable to Article III Section B and to
the standing computation of FR-24, and it records the count. It does not declare adoption. For an
office, it runs the ballot mechanics the Commission directs, and authority over conduct and result stays with
the Commission. The reasoning is in Section 2.7, the mechanism in Section 5.5, and
the defence in Section 8.8.

### 3.3.7 Administration, Configuration and Site Content

FR-41 to FR-47 let officers run the platform without a developer: fees, payment instructions, page text and the
theme are configuration, administrative acts are recorded, and a deleted record is archived and stays
recoverable.

### 3.3.8 Mobile Application Requirements

FR-49 exists because members present the card at venues where mobile data is unreliable, which was observed.
FR-52, that a dropped connection must not clear a form, answers the most common complaint about the interim tools
the Association had tried.

### 3.3.9 Job Board

FR-54, on approval of job postings, came from the same dated request as FR-53, of 26 August 2026. The request and
its date survive but not the discussion behind it, so both are marked R. Both were specified from the request
and then implemented.

## 3.4 Non-Functional Requirements and Quality-Attribute Scenarios

Appendix A groups the thirty-seven non-functional requirements by ISO/IEC 25010:2011 characteristic [6], with the
FURPS+ category beside each [20]. Every entry has a measurable acceptance criterion; entries that could not be
given one were rejected. The 2023 edition [59] renames usability as interaction capability and portability as
flexibility and adds safety. I kept the 2011 names because the identifiers are used throughout the book.

Eleven quality-attribute scenarios restate the most important of them in the six-part form of Bass, Clements and
Kazman: source, stimulus, artefact, environment, response and response measure [13]. Figure 3.3 places them in a
utility tree and Section 6.10 uses them to verify the design. QAS-08 makes the audit trail of a rule a quality
attribute, because that separates this platform from the configured alternatives assessed in Section 2.10.

## 3.5 Use Cases, User Stories and the Definition of Done

Figure 3.4 is the system-level use-case model and Appendix A.12 gives four of the highest-value use cases in
full. The actor hierarchy in Figure 3.5 is the model the authorisation policy implements. Guest is
unauthenticated; Member is an authenticated member in any tier; Voting Member is the subset admitted by DC-03; EC
Member holds a position under Article IV; Admin and SuperAdmin hold administrative and configuration rights. An
EC Member's system access comes from an assigned role and not from the position, so a committee position can be
recorded without granting access.

Delivery used user stories in Cohn's form [35], each citing its requirement and carrying given-when-then
acceptance criteria.

**Definition of done**, applied uniformly and reported against in Section 11.10, the record of quality-assurance activities: the acceptance criteria pass;
automated tests exist at the appropriate level and the whole suite is green; the architecture test of
NFR-M1 passes; authorisation is asserted for every new endpoint; input validation and, where
applicable, sanitisation are present; the traceability matrix is updated; user-facing text meets
NFR-U4 and NFR-U5; the change is deployed to the pre-production environment and exercised there; and
the documentation affected is updated in the same change rather than later.

## 3.6 Requirements Prioritisation and Traceability

Counts are over the fifty-seven requirements of Appendix A.

| Priority | Count | Basis |
| --- | --- | --- |
| Must | 38 | Either constitutionally mandated, or the Association cannot operate without it |
| Should | 12 | Substantial value; deferrable by one increment without operational failure |
| Could | 7 | Desirable; first to be dropped under schedule pressure |
| Won't (this release) | 8 | Explicitly excluded, recorded so that the exclusion is a decision rather than an omission |

Anything the constitution mandates was Must without discussion. The Won't set comprises live gateway payment, election
balloting outside the Commission's direction, statutory accounting output, offline-first mobile synchronisation, a native
desktop client, machine-learning recommendation, an external language-model assistant, and
multi-organisation tenancy. Section 1.7, on scope and delimitations, draws the same boundary.

Real-time messaging (FR-31) fell from Should to Could, because members already have messaging channels.
Gamification was excluded, since the engagement literature of Section 2.3 gives it no support.

Gotel and Finkelstein show that the hard part of tracing is knowing where a requirement came from [37]. Here the
source is often a clause, so a reviewer can follow Article III Section B to DC-03, FR-36, the rule in Section 5.5, the
guard and the named test. Appendix B prints an extract of the matrix, from requirement to constraint, use case,
design element, artefact and test. A script fills its Test column from the requirement tags on the backend, web and mobile
tests, reports any row that no longer agrees, and lists any Must requirement with no tagged test. The other columns are
kept by hand. Section 9.4.3 names the domain constraints that have a tagged test, and Section 12.2, on functional evaluation, gives
the result for the requirements.

## 3.7 Domain Constraints

These are the rules the software may not violate, listed below. They derive from the
constitution at version 4.2 and from the election documents, and each cites its source. Where the wording abbreviates the
clause, the clause governs.

Each constraint carries one of five classes, which describe the relationship between a rule and a program:

- **Deterministic.** Decided from data the system holds; the software enforces it outright.
- **State.** A standing that follows from recorded events; the software computes and shows it.
- **Evidence.** Turns on a judgement; the software collects evidence and leaves the decision to a person.
- **Procedural.** A sequence with notices and deadlines; the software tracks the steps and not the outcome.
- **Authority.** Belongs to a body other than the platform's operator; the software carries out what that body directs and does not decide.

The classes are used to answer RQ3 in Section 12.6.

| ID | Constraint | Class | Source | Enforced by |
| --- | --- | --- | --- | --- |
| DC-01 | The Association's name, crest and motto shall be used only as the constitution prescribes, and the college's institutional identity shall not be represented as the Association's own. | Deterministic | Art. I §5 | FR-46, §7.14 |
| DC-02 | The Association shall be non-political; no member shall use it for partisan purpose, and a Founding Member holding partisan office is suspended automatically. | Evidence | Art. I, Art. III, Art. VII | FR-24, §5.5 |
| DC-03 | Only Founding, Executive and General members may vote. Associate, Honorary and Advisory members may not. | Deterministic | Art. III §B | FR-36, FR-38 |
| DC-04 | Founding membership requires at least twenty years since higher secondary completion, a bachelor's degree, documented contribution to the Association or the college, no partisan office, and a signed non-political declaration. | Evidence | Art. III | Administrative, recorded; §5.5 |
| DC-05 | Executive membership requires at least ten years since completion, existing General membership in good standing, and a meeting-attendance record of at least sixty percent. | State | Art. III | Administrative, recorded; §5.5 |
| DC-06 | Every membership tier is assigned by the Association; an applicant may not select a tier, and Honorary membership requires a two-thirds decision of the Executive Committee. | Procedural | Art. III | FR-01, FR-41 |
| DC-07 | Membership shall be terminated only by the disciplinary procedure, with notice and a right of appeal exercisable within fifteen working days; false information in an application is ground for immediate termination under that procedure. | Procedural | Art. III §E, Art. X | FR-24, §3.2 |
| DC-08 | An application shall be verified within thirty days of submission. | State | Art. III §E | FR-23 |
| DC-09 | The Executive Committee comprises fifteen positions, thirteen elected and two ex officio without vote, for a term of three years. | Deterministic | Art. IV | FR-34 |
| DC-10 | For the first fifteen years, three elected positions, being President, General Secretary and Treasurer, are reserved for Founding Members. | Deterministic | Art. IV | FR-34, FR-38 |
| DC-11 | The Executive Committee shall meet at least half-yearly, with a quorum of fifty percent of elected members; Advisory members are excluded from the quorum computation. | State | Art. IV, Art. III | FR-34, §5.5 |
| DC-12 | Elections for all voting members in good standing shall be held every three years, conducted under the authority of Article V and the election documents. | Authority | Art. V | FR-38, FR-39 |
| DC-13 | An amendment may be proposed by the Executive Committee or by a petition of twenty percent of Voting Members, shall be circulated at least fourteen days before the Annual General Meeting, and requires a two-thirds majority at that meeting. | Procedural | Art. VIII | FR-35, FR-37 |
| DC-14 | Financial records shall be maintained and reported to the membership; the Treasurer is accountable for receipts and disbursements. | Deterministic | Art. VI | FR-21, FR-25, FR-44 |
| DC-15 | The conduct of a ballot, its sealing, counting and the declaration of result rest with the Election Commission under the election documents, and not with the platform. | Authority | Art. V, election regulations, ballot sealing certificate, counting authorisation | FR-39, §8.8 |
| DC-16 | The constitution in force is the latest ratified version by effective date; earlier versions are superseded and retained, not destroyed. | Deterministic | Art. VIII | FR-32, FR-33 |

DC-04 and DC-05 look alike but fall on opposite sides. Every condition in DC-05 is recorded, so it is State. DC-04 adds "documented contribution", which cannot be computed, so the whole rule is Evidence (§2.7). DC-12 and DC-15 are the only Authority rules and mark where the platform stops: it records eligibility under DC-03 and runs the ballot mechanics the Commission directs, while authority over conduct and result stays with the Commission, as Section 8.8 states. DC-16 means no page names a constitution version, so none can go stale.

## 3.8 Feasibility Analysis and Requirements Validation

Table 3.1 gives the six kinds of feasibility assessed. All were judged feasible. The operational verdict carries a
reservation: manual payment depends on officers having the time, which was not measured. Bangladesh's data
protection statute was still in draft, so I claim no compliance with it; Section 8.9 records the principles applied.

The requirements were then validated four ways.

**Constitutional cross-check.** Every DC entry was checked back against its clause, and every article forward for
software consequences. The forward pass found FR-27, on who may issue a notice, and DC-11, on leaving Advisory
members out of the quorum.

**Formal technical review**, in Fagan's sense [38]: one session on 3 July 2026, module by module, with an officer of
the Association as domain reviewer. Most findings concern the implementation and are reported in Chapter 11.
Appendix A.13 gives the five that concern the specification. None was an error of fact; four were silences. Three changed it: automatic termination was reduced (§3.2), the membership number moved
from application to approval, and the directory default changed from disclose to withhold.

**Testability audit.** Each non-functional requirement was read against a measurement. Four failed and were
restated or removed.

**Prototype validation.** Members tried the registration wizard and the payment declaration early. The staged save
in FR-01 and the failure messages of FR-52 come from that.

One finding stays open: both clients enforce a ten-minute idle timeout and the API enforces none, so a captured
token is valid until it expires. Closing it needs server session state, which Section 8.3 avoids, so NFR-S5 names credential change.

Residual risks: the sample is small and purposive and so reflects the officers more than the members, no election
has yet run under the new constitution, and the volumes behind NFR-P1 and NFR-P5 are estimates.

## 3.9 Specification-Driven Development and the Spec Kit Artefacts

A finer specification sits beside the catalogue, written with GitHub's Spec Kit [62]: a feature starts as a
written spec, and the code is checked against it. Five principles govern it: preserve the product contract, trace
behaviour across clients, keep boundaries clear, require security and privacy, and verify with repository checks.

There were thirty spec folders on 31 December 2026. Nine of them, 012 to 020, are as-built domain specs that placed
each of the 45 API controllers in the code on 26 September 2026 in exactly one spec (Appendix A.14). The five added
since are in none of them. Each spec numbers its requirements from FR-001, not as the FR-01 to FR-55
of Section 3.3, and lists those with no test.

Spec Kit was adopted on 21 September 2026, after most of the platform existed, so the domain specs describe the
code and are not evidence that a specification drove it. They found seven defects, all fixed by 26 September, one
a race that turned a duplicate vote into a server error. One gap is open: FluentValidation validators never run.

## 3.10 Summary

The specification holds fifty-seven functional requirements, of which thirty-eight are Must, thirty-seven
non-functional requirements across the eight ISO/IEC 25010 characteristics, sixteen domain constraints and eleven
quality-attribute scenarios. Nine as-built specs restate the platform as 312 smaller requirements. The line between
what software and a person must decide, seen in DC-04, DC-07 and DC-15, is this chapter's main answer to RQ3.

---

## Figures and Tables

### Figure 3.1 — Domain model, analysis level: membership, obligations and payment

```mermaid
classDiagram
    direction LR
    class Member
    class AcademicRecord
    class ProfessionalRecord
    class FieldVisibility
    class Obligation
    class PaymentDeclaration
    class Verification
    class Receipt
    Member "1" -- "1..*" AcademicRecord
    Member "1" -- "0..*" ProfessionalRecord
    Member "1" -- "0..*" FieldVisibility
    Member "1" -- "0..*" Obligation
    Member "1" -- "0..*" PaymentDeclaration
    Obligation "0..*" -- "0..*" PaymentDeclaration : settles
    PaymentDeclaration "1" -- "0..1" Verification
    Verification "1" -- "0..1" Receipt
```

### Figure 3.2 — Domain model, analysis level: participation, governance and content

```mermaid
classDiagram
    direction LR
    class Member
    class Event
    class EventRegistration
    class Attendance
    class Post
    class ConstitutionVersion
    class AmendmentProposal
    class AmendmentVote
    class CommitteePosition
    class CommitteeTerm
    Member "1" -- "0..*" EventRegistration
    Event "1" -- "0..*" EventRegistration
    EventRegistration "1" -- "0..1" Attendance
    CommitteePosition "1" -- "0..*" CommitteeTerm
    Member "1" -- "0..*" CommitteeTerm
    Member "1" -- "0..*" Post : authors
    ConstitutionVersion "1" -- "0..*" AmendmentProposal : amends
    AmendmentProposal "1" -- "0..*" AmendmentVote
    Member "1" -- "0..*" AmendmentVote : casts
```


Appendix C lists the columns that carry a business rule, and the ER sub-models of Section 6.5 add identity, notification and
configuration. `Obligation` and `PaymentDeclaration` are separate classes related many to many, because one payment
may settle several obligations and an obligation may be settled in parts. The paper ledger joined them, which is what
made arrears unanswerable. The analysis also asks `AmendmentVote` for an `eligibilityBasis`, recording why the voter was
admitted at the moment of voting, so that a later change in the member's standing cannot call the
count into question. The built class stores the tier, the status and the absence of overdue dues.

### Figure 3.3 — Quality-attribute utility tree

```mermaid
flowchart LR
    U[Utility]
    subgraph P["Performance efficiency"]
      direction LR
      P1["Directory latency<br/>QAS-01 (H, M)"] ~~~ P2["Mobile first paint<br/>QAS-02 (H, H)"]
    end
    subgraph S["Security"]
      direction LR
      S1["Immediate session revocation<br/>QAS-03 (H, M)"] ~~~ S2["No cross-member disclosure<br/>QAS-04 (H, H)"]
    end
    subgraph M["Maintainability"]
      direction LR
      M1["Routine change cost<br/>QAS-06 (H, M)"] ~~~ M2["Dependency rule held<br/>QAS-07 (M, L)"] ~~~ M3["Rule trace auditable<br/>QAS-08 (H, M)"]
    end
    subgraph Ur["Usability"]
      direction LR
      U1["Unaided registration on a handset<br/>QAS-10 (H, M)"]
    end
    subgraph R["Reliability"]
      direction LR
      R1["Restore from backup<br/>QAS-09 (H, H)"] ~~~ R2["Dependency outage degrades locally<br/>QAS-05 (M, M)"]
    end
    U --> P
    U --> S
    U --> M
    U --> Ur
    U --> R
```

Annotations are (business value, technical risk) on a high, medium, low scale, in the ATAM convention
[30]. QAS-02, QAS-04, QAS-08 and QAS-09 have the highest combined weight. Section 6.10, on design verification, maps every scenario to the tactic that serves it.

### Table 3.1 — Feasibility summary

| Dimension | Principal finding | Verdict | Residual concern | Treated in |
| --- | --- | --- | --- | --- |
| Technical | No requirement exceeds a conventional transactional web system; the maintainer already held the necessary platform competence | Feasible | None material | §6.2 |
| Economic | Operating cost of the order of tens of dollars a year against a commercial licence exceeding the Association's annual income | Feasible | Cost is borne personally until the Association holds an account | §10.6 |
| Operational | The binding constraint is officer time spent verifying payments, not the software | Feasible with reservation | Permanent administrative burden, not measured | §§3.8, 8.7 |
| Schedule | Incremental delivery, so schedule risk reduces scope rather than removing the system | Feasible | Two increments slipped | Ch. 11 |
| Legal | Bangladesh's data protection statute was in draft; no compliance claim is made | Feasible | Obligations may change on enactment | §8.9 |
| Ethical | Personal data handled under a stated declaration; college identity used per DC-01 | Feasible | Sole-maintainer access to member data is an unresolved structural risk | Front matter, §8.9 |

### Figure 3.4 — System-level use-case diagram, packaged

```mermaid
flowchart LR
    G(( Guest )):::a
    M(( Member )):::a
    AD(( Admin )):::a
    V(( Voting Member )):::a
    E(( EC Member )):::a
    SA(( SuperAdmin )):::a
    EC(( Election Commission )):::a

    subgraph SYS["GHCAA Platform"]
      P1[["Membership and Profile"]]
      P2[["Authentication and Session"]]
      P3[["Events"]]
      P4[["Payments and Finance"]]
      P5[["News, Notices and Communication"]]
      P6[["Governance"]]
      P7[["Administration and Content"]]
    end

    G --> P1
    G --> P2
    G --> P7
    M --> P1
    M --> P2
    M --> P3
    M --> P4
    M --> P5
    AD --> P1
    AD --> P3
    AD --> P4
    AD --> P5
    AD --> P6
    AD --> P7
    P6 --> V
    P6 --> E
    P5 --> E
    P7 --> SA
    P6 --> EC

    classDef a fill:#eef,stroke:#446
```

### Figure 3.5 — Actor generalisation hierarchy

```mermaid
flowchart BT
    Guest[Guest]
    Member[Member]
    Voting[Voting Member<br/>Founding, Executive, General<br/>in good standing]
    ECM[EC Member<br/>holds an Art. IV position]
    Admin[Admin]
    SAdmin[SuperAdmin]
    Member --> Guest
    Voting --> Member
    ECM --> Member
    Admin --> Member
    SAdmin --> Admin
```

Administrative capability attaches to Admin by role assignment, not to EC Member by virtue of
position. The two are drawn as separate specialisations of Member for exactly that reason.
