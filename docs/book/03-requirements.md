# Chapter 3 — Requirements Engineering

This chapter follows the structure of ISO/IEC/IEEE 29148 [19]. Requirements are stated in the "shall" form, each
with an identifier, a source and a priority. Appendix A lists them and Appendix B gives the traceability matrix.
Part of the set is not open to negotiation, because the constitution and the election documents dictate it. Those
rules carry DC identifiers and are collected in Section 3.7, on domain constraints.

## 3.1 Sources of the Requirements

Requirements came from four sources: the Association's governing documents, interviews with office holders and
members, observation of current practice, and the survey of products in Section 2.9. The Source column of
Appendix A names the source of each one; the value R marks the few that arrived as dated requests after
elicitation had closed. Section 4.6 describes how each source was worked, and Section 4.8 the ethical position.

## 3.2 Requirements Analysis and Negotiation

Analysis produced three conflicts.

**Directory openness against member privacy.** Officers wanted a browsable directory with contact details. Several
members objected to their mobile number being visible to several hundred people they do not all know. The directory
therefore masks personal fields by default and each member chooses which to disclose (FR-03, FR-05). Officers keep
unmasked access for administration, and that access is logged.

**Automatic termination for non-payment against Article X.** An officer asked for membership to end automatically
once dues had been outstanding for a set period, and I first accepted it. Article X requires a procedure with
notice and a right of appeal within thirty days. The clause won: the
system computes standing, flags arrears and raises the work item, and an officer changes the status with a reason
(FR-24, DC-07).

**A payment gateway against the Association's position.** The Association holds no merchant account and cannot yet
supply the documents a gateway asks for, and the interim route, an individual's personal account, is the
arrangement the project exists to end. Uploaded proof with officer verification is therefore the primary path, and
the gateway abstraction is in place but not configured. Section 8.7 gives the cost to officers.

Requirements that arrived as solutions were rewritten as needs: "a Facebook login button" became FR-10, which asks
for a lighter credential burden at first contact and admits other means.

## 3.3 Requirements Specification

The catalogue holds fifty-seven functional requirements in nine areas: FR-01 to FR-55, with FR-29a and FR-29b
counted separately. Priorities are MoSCoW. The points below are those a table row cannot carry. The full wording,
acceptance criteria and use cases are in the requirements catalogue delivered beside this dissertation.

- **Membership and profile.** An application needs thirteen particulars, among them the national identity number,
  a photograph, and at least one academic and one professional record. The membership number, `GHC-[Year]-[Serial]`,
  is allocated at approval, because allocating it earlier would put a number on a card the Association had not
  authorised. FR-55 renames the `IsGHC` flag to `IsOrgProfile` so that a second institution can use the platform.
- **Authentication and sessions.** FR-11 requires a change of role, password or membership status to take effect
  without waiting for the token to expire; otherwise a terminated member keeps an active member's rights for a time.
- **Events and gallery.** FR-53 treats a member's album as content until an officer has approved it.
- **Payments and dues.** Members pay by bKash, Nagad, bank transfer or cash, always outside the platform, which
  holds the claim, the evidence and the officer's verification, and no payment credential. FR-25 makes the ledger
  append-only, so that the treasurer can answer a challenge about an old figure.
- **News and notices.** A notice is an official act under Article IV; a news item is content. FR-27 refuses a
  member's notice at submission and does not rely on a hidden button. FR-29a and FR-29b give members their own
  outbound communication history.
- **Governance.** FR-36, FR-37 and FR-39 carry the project's answer to RQ3. The system decides eligibility, a
  question of fact traceable to Article III Section B, and records the count. It does not declare adoption. For an
  office it runs the ballot mechanics the Commission directs.
- **Administration.** FR-41 to FR-47 let officers run the platform without a developer: fees, payment instructions,
  page text and the theme are configuration, administrative acts are recorded, and deleted records are recoverable.
- **Mobile.** FR-49 exists because members present the card at venues where mobile data is unreliable. FR-52, that
  a dropped connection must not clear a form, answers the commonest complaint about the interim tools.
- **Job board.** FR-54, on approval of postings, and FR-53 came from one request of 26 August 2026. The request and
  its date survive but not the discussion behind it, so both are marked R.

Figure 3.1 draws the analysis-level model of membership and payment. `Obligation` and `PaymentDeclaration` are
related many to many, because one payment may settle several obligations and an obligation may be settled in parts.
The paper ledger joined them, which is what made arrears unanswerable. For an amendment vote, the analysis asks for
a record of why the voter was admitted at the moment of voting; the built class stores the tier, the status and the
absence of overdue dues.

## 3.4 Non-Functional Requirements and Quality-Attribute Scenarios

The thirty-seven non-functional requirements are classified by ISO/IEC 25010:2011 characteristic [6] and
cross-referenced to FURPS+ [20]. Every entry has a measurable acceptance criterion; entries that could not be given
one were rejected. The 2023 edition [59] renames usability and portability and adds safety. I kept the 2011 names
because the identifiers are used throughout the book.

Eleven quality-attribute scenarios restate the most important ones in the six-part form of Bass, Clements and
Kazman [13]. Ranked by business value and technical risk in the ATAM convention [30], the heaviest are QAS-02, first
paint on a handset; QAS-04, no disclosure of one member's data to another; QAS-08, an auditable trace from rule to
code; and QAS-09, restoring from backup. Section 6.10 uses the scenarios to verify the design.

## 3.5 Use Cases, User Stories and the Definition of Done

Figure 3.2 is the system-level use-case model. Guest is unauthenticated; Member is an authenticated member in any
tier; Voting Member is the subset admitted by DC-03; EC Member holds a position under Article IV; Admin and
SuperAdmin hold administrative and configuration rights. An EC Member's system access comes from an assigned role
and not from the position, so a committee position can be recorded without granting access. Delivery used user
stories in Cohn's form [35], each citing its requirement and carrying given-when-then acceptance criteria.

**Definition of done**, reported against in Section 11.10, on quality-assurance activities: the acceptance criteria
pass; automated tests exist at the appropriate level and the whole suite is green; the architecture test of NFR-M1
passes; authorisation is asserted for every new endpoint; input validation and, where applicable, sanitisation are
present; the traceability matrix is updated; user-facing text meets NFR-U4 and NFR-U5; the change is deployed to
pre-production and exercised there; and the documentation is updated in the same change.

## 3.6 Requirements Prioritisation and Traceability

Of the fifty-seven requirements, thirty-eight are Must, twelve Should and seven Could [36]. Anything the constitution
mandates was Must without discussion. Eight items are recorded as Won't for this release: live gateway payment,
election balloting outside the Commission's direction, statutory accounting output, offline-first mobile
synchronisation, a native desktop client, machine-learning recommendation, an external language-model assistant,
and multi-organisation tenancy. Real-time messaging (FR-31) fell from Should to Could, because members already have
messaging channels.

Gotel and Finkelstein show that the hard part of tracing is knowing where a requirement came from [37]. Here the
source is often a clause, so a reviewer can follow Article III Section B to DC-03, FR-36, the rule in Section 5.5,
the guard and the named test. Appendix B prints an extract of the matrix. A script fills its Test column from the
requirement tags on the tests, reports any row that no longer agrees, and lists any Must requirement with no tagged
test. The other columns are kept by hand. Section 12.2, on functional evaluation, gives the result.

## 3.7 Domain Constraints

These are the rules the software may not violate. They derive from the constitution at version 4.2 and from the
election documents. Where the wording abbreviates the clause, the clause governs. Each carries one of five classes,
used to answer RQ3 in Section 12.6:

- **Deterministic.** Decided from data the system holds; the software enforces it outright.
- **State.** A standing that follows from recorded events; the software computes and shows it.
- **Evidence.** Turns on a judgement; the software collects evidence and leaves the decision to a person.
- **Procedural.** A sequence with notices and deadlines; the software tracks the steps and not the outcome.
- **Authority.** Belongs to a body other than the platform's operator; the software carries out what that body
  directs and does not decide.


| ID | Constraint | Class | Source | Enforced by |
| --- | --- | --- | --- | --- |
| DC-01 | The Association's name, crest and motto shall be used only as the constitution prescribes, and the college's institutional identity shall not be represented as the Association's own. | Deterministic | Art. I §5 | FR-46, §7.14 |
| DC-02 | The Association shall be non-political; no member shall use it for partisan purpose, and a Founding Member holding partisan office is suspended automatically. | Evidence | Art. I, Art. III, Art. VII | FR-24, §5.5 |
| DC-03 | Only Founding, Executive and General members may vote. Associate, Honorary and Advisory members may not. | Deterministic | Art. III §B | FR-36, FR-38 |
| DC-04 | Founding membership requires at least twenty years since higher secondary completion, a bachelor's degree, documented contribution to the Association or the college, no partisan office, and a signed non-political declaration. | Evidence | Art. III | Administrative, recorded; §5.5 |
| DC-05 | Executive membership requires at least ten years since completion, existing General membership in good standing, and a meeting-attendance record of at least sixty percent. | State | Art. III | Administrative, recorded; §5.5 |
| DC-06 | Every membership tier is assigned by the Association; an applicant may not select a tier, and Honorary membership requires a two-thirds decision of the Executive Committee. | Procedural | Art. III | FR-01, FR-41 |
| DC-07 | Membership shall be terminated only by the disciplinary procedure, with notice and a right of appeal exercisable within thirty days; false information in an application is ground for immediate termination under that procedure. | Procedural | Art. III §I, Art. X | FR-24, §3.2 |
| DC-08 | An application shall be verified within thirty days of submission. | State | Art. III §I | FR-23 |
| DC-09 | The Executive Committee comprises fifteen positions, thirteen elected and two ex officio without vote, for a term of three years. | Deterministic | Art. IV | FR-34 |
| DC-10 | For the first fifteen years, three elected positions, being President, General Secretary and Treasurer, are reserved for Founding Members. | Deterministic | Art. IV | FR-34, FR-38 |
| DC-11 | The Executive Committee shall meet at least half-yearly, with a quorum of fifty percent of elected members; Advisory members are excluded from the quorum computation. | State | Art. IV, Art. III | FR-34, §5.5 |
| DC-12 | Elections for all voting members in good standing shall be held every three years, conducted under the authority of Article V and the election documents. | Authority | Art. V | FR-38, FR-39 |
| DC-13 | An amendment may be proposed by the Executive Committee or by a petition of twenty percent of Voting Members, shall be circulated at least fourteen days before the Annual General Meeting, and requires a two-thirds majority at that meeting. | Procedural | Art. VIII | FR-35, FR-37 |
| DC-14 | Financial records shall be maintained and reported to the membership; the Treasurer is accountable for receipts and disbursements. | Deterministic | Art. VI | FR-21, FR-25, FR-44 |
| DC-15 | The conduct of a ballot, its sealing, counting and the declaration of result rest with the Election Commission under the election documents, and not with the platform. | Authority | Art. V, election regulations, ballot sealing certificate, counting authorisation | FR-39, §8.8 |
| DC-16 | The constitution in force is the latest ratified version by effective date; earlier versions are superseded and retained, not destroyed. | Deterministic | Art. VIII | FR-32, FR-33 |

DC-04 and DC-05 look alike but fall on opposite sides. Every condition in DC-05 is recorded, so it is State. DC-04
adds "documented contribution", which cannot be computed, so the whole rule is Evidence. DC-12 and DC-15 are the
only Authority rules and mark where the platform stops. DC-16 means no page names a constitution version, so none
can go stale.

## 3.8 Feasibility Analysis and Requirements Validation

Six kinds of feasibility were assessed and all were judged feasible. Technically, nothing exceeds a conventional
transactional web system. Economically, it costs tens of dollars a year to run, borne personally until the
Association holds an account (§10.6). Operationally, the verdict carries a reservation: manual payment depends on
officers having the time, which was not measured. On schedule, delivery is incremental, so a slip reduces scope; two
increments slipped. Legally, compliance with the
Personal Data Protection Act 2026 (§2.8) was not assessed, so none is claimed. Ethically,
the sole maintainer's access to member data is an unresolved structural risk (§8.9).

The requirements were validated four ways.

- **Constitutional cross-check.** Every DC entry was checked back against its clause, and every article forward for
  software consequences. The forward pass found FR-27, on who may issue a notice, and DC-11, on leaving Advisory
  members out of the quorum.
- **Formal technical review**, in Fagan's sense [38]: one session on 3 July 2026, module by module, with an officer
  of the Association as domain reviewer. Most findings concern the implementation.
  Five concern the specification. Four were silences. Separately, the Law Secretary found two places
  where a clause had been read wrongly. Three findings changed the specification: automatic
  termination was reduced (§3.2), the membership number moved from application to approval, and the directory default
  changed from disclose to withhold.
- **Testability audit.** Each non-functional requirement was read against a measurement. Four failed and were
  restated or removed.
- **Prototype validation.** Members tried the registration wizard and the payment declaration early. The staged save
  in FR-01 and the failure messages of FR-52 come from that.

One finding stays open: both clients enforce a ten-minute idle timeout and the API enforces none, so a captured
token is valid until it expires. NFR-S5 therefore names credential change, and Table 8.3 lists the
gap as RR-8. Three risks remain: the sample is small and purposive and reflects the officers more than the
members, no election has yet run under the new constitution, and the volumes behind NFR-P1 and NFR-P5 are estimates.

## 3.9 Specification-Driven Development and the Spec Kit Artefacts

A finer specification sits beside the catalogue, written with GitHub's Spec Kit [62]: a feature starts as a written
spec, and the code is checked against it. There were thirty spec folders on 31 December 2026. Nine of them are
as-built domain specs, which restate the platform as 312 smaller requirements and placed each of the 45 API
controllers in the code on 26 September 2026 in exactly one spec. The five controllers added since are in none.

Spec Kit was adopted on 21 September 2026, after most of the platform existed, so the domain specs describe the code
and are not evidence that a specification drove it. They found seven defects, all fixed by 26 September, one a race
that turned a duplicate vote into a server error. One gap is open: FluentValidation validators never run.

---

## Figures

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

### Figure 3.2 — System-level use-case diagram, packaged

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
      P1[["P1 Membership and Profile"]]
      P2[["P2 Authentication and Session"]]
      P3[["P3 Events"]]
      P4[["P4 Payments and Finance"]]
      P5[["P5 News, Notices and Communication"]]
      P6[["P6 Governance"]]
      P7[["P7 Administration and Content"]]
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
