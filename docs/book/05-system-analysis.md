# Chapter 5 — System Analysis and Behavioural Modelling

Chapter 3 said what the system must do and what it must not violate. This chapter turns those
statements into a model that can be built from. Its main result is the business rules catalogue of Section 5.5,
which gives each constitutional rule a named place in the code. Chapter 8 audits those rules and
Chapter 9 tests them.

## 5.1 Analysis Approach

Structured analysis uses data-flow diagrams to show what moves through the system and where it is stored.
Object-oriented analysis shows what the lasting things in the system are and what each is responsible for.
State modelling is added because the member, the payment and the constitution pass through official states,
which neither of the other views shows. The literature is divided on mixing the first two [36]. They are
kept side by side here and not merged.

## 5.2 Structured Analysis: Data-Flow Modelling

The context boundary is the one drawn in Figure 1.1. Figure 5.1 divides the platform into seven processes,
one for each subsystem in the use-case model of Section 3.5, and four data stores. A store is coarser than a
table. D1 Member Records, for instance, stands for the member, academic, professional and membership-history
tables, which are read and written together at this level.

Payment processing, membership approval and constitution publication each hide a decision that this diagram
cannot show. The requirements catalogue specifies the four processes that carry a rule and defines the data
stores they use.

## 5.3 Object-Oriented and Behavioural Analysis

The requirement statements of Section 3.3 give a short list of recurring nouns: member, application, payment,
event, post, constitution, committee and vote. Each became a stored analysis class. The verbs attached to
them (apply, approve, declare, verify, register, publish, vote, supersede) became operations on services,
not always on the domain objects. A `Member` does not approve itself; an administrator does, through
`MemberService`. State lives on the domain object, and the decision to change it lives on a service. For
this reason Section 6.9.3, on design patterns, calls the model anaemic.

Three flows between people are drawn. Figure 5.2 shows registration and approval, where an administrator
takes the decision. Figure 5.3 shows how a member declares a payment and an officer verifies it. Figure 5.4
shows the election cycle in BPMN, because its readers are the Association's officers and not engineers.

## 5.4 State Modelling of Long-Lived Entities

The member, registration and payment states are read from enumerations in the code, so the model follows the code.

**Member** (Figure 5.5) moves through `MembershipStatus`: `Applied`, `Active`, `InactivePayment`,
`InactiveResigned`, `Terminated` and `Rejected`. Under DC-07's disciplinary procedure, a move to
`Terminated` carries a reason, recorded in `MembershipHistory` with the old status, the new status and the
administrator who made the change.

**Event registration** moves through `Pending`, `Approved`, `Rejected`, `Waitlisted` and `Cancelled`. When a
place is released, `EventService` promotes from the waitlist in order of registration (FR-15).

**Constitution** has two stored states: active, and inactive with a `SupersededDate`. DC-16 needs exactly
one active row at any time. No single row can hold that rule, so `ConstitutionSeeder.SyncAsync` enforces it
at start-up. It supersedes the earlier version and does not delete it, so the version's `AmendmentVote`
rows survive. DC-16 and FR-33 also speak of a Draft; a draft is a file that has not yet been loaded.

**Payment** moves through `PaymentStatus`: `Pending`, `Completed`, `Failed` and `Refunded`. This is the
state the payment gateway sees. The member's own declaration under FR-22 is a separate step from unverified
to verified, recorded on `PaymentHistory`. The ledger rule of FR-25 depends on keeping the two apart. An
unverified declaration is not yet a `FinancialRecord`. Once a `FinancialRecord` exists it is not edited, only
corrected by a compensating entry.

## 5.5 Business Rules Catalogue

Table 5.1 takes the constraints of Section 3.7 and the operating rules that came from the officers, and gives each
the place in the code where it is enforced.

### Table 5.1 — Business rules catalogue

| Rule | Statement | Source | Enforcement point |
| --- | --- | --- | --- |
| BR-01 | Only Founding, Executive and General members may vote on an amendment | Art. III §B | `GovernanceService`, membership-type and arrears check; the basis is stored with the vote |
| BR-02 | A member may cast at most one vote per constitution version | Art. VIII | `GovernanceService`, prior-vote check |
| BR-03 | A notice is an official act and may not be created by a member submission | Art. IV | `NewsController`, refuses a member's notice |
| BR-04 | The constitution in force is always the latest ratified version; no page names it | Art. VIII | `GovernanceService` reads the one active row, which `ConstitutionSeeder` maintains at start-up |
| BR-05 | A superseded constitution version is retained, so votes tied to it survive | Art. VIII | `ConstitutionSeeder` sets `SupersededDate` and deletes no version with votes |
| BR-06 | Membership status changes to Terminated require a recorded reason | Art. X | `MembershipHistory`, written by `MemberService` with every status change |
| BR-07 | A verified financial record cannot be amended or deleted; correction is by compensating entry | Art. VI | `FinancialRecord` exposed through no update or delete endpoint; `FinancialLedgerController` corrects an entry by posting a reversing one |
| BR-08 | Event capacity is enforced across every status that occupies a place, not just Approved | Officer requirement, §3.2 | `EventService`, occupying-status count corrected |
| BR-09 | Waitlist promotion is first-in, first-out by registration time | Officer requirement, FR-15 | `EventService`, ordered by `RegisteredAt` |
| BR-10 | A public directory entry discloses a field only if the owning member has opted in | Officer/member negotiation, §3.2 | `MemberService` masks the fields; only the administrator route is unmasked |
| BR-11 | A change of credentials, role or status invalidates every outstanding session immediately | Design position, §8.3 | `SecurityStampMiddleware` |
| BR-12 | Every mutating request is attributed to the acting user, not to a default identifier | Audit integrity | Acting id read from the token's `MemberId` claim in every approval and rejection |
| BR-13 | A payment declaration is not credited until the callback or officer-verified amount matches the originating record | Financial integrity | Gateway amount compared with the `PaymentHistory` row; at verification, the declared amount compared with the open dues |
| BR-14 | Advisory members are excluded from the Executive Committee quorum computation | Art. IV, Art. III | `GovernanceService.GetQuorumAsync`, which counts elected members only; review finding, §3.8 |
| BR-15 | Wire-format dates are ISO-8601; `dd-MM-yyyy` is display and input only | Data-integrity finding | `DateFormatConverter`, pinned by twenty-one tests |
| BR-16 | The Association's name, crest and motto are used only as the constitution prescribes | Art. I §5 | Site content read from `OrgConfig.branding` |

FR-36 admits a vote only from "a voting member in good standing". `GovernanceService`
checks the membership tier, any overdue subscription and any earlier vote. The amendment proposal, its vote
count and the quorum figure are served by the API. Members read an open proposal and vote on it in both
clients. Opening a proposal, the count and the quorum have no screen yet.

## 5.6 Data Modelling and Analysis Model Review

The conceptual model is the domain class diagram of Figure 3.1. The logical model is the 94 `DbSet`
properties on `ApplicationDbContext`, one per mapped entity. The tables trace back to the nouns of
Section 5.3, with two kinds of exception. `DataProtectionKeys` is a framework table for encryption keys. The
others, such as `AmendmentVote` and `MembershipHistory`, are relationships that became entities because they
carry attributes of their own, such as a time or a reason.

A `Member` has one `User` account, at least one `AcademicRecord` (FR-04), and any number of professional,
committee, payment and event-registration records. Exactly one `Constitution` row is active, a rule kept by
procedure and not by a database constraint. Section 6.5.2, on normalisation, returns to that decision.

The model was checked in two passes: against the constitution clause by clause, and against the code rule
by rule. The first pass gave BR-14, which the review of Section 3.8 had already found. The second found that
the vote of FR-36 did not check arrears. The code now enforces both.

---

## Figures

### Figure 5.1 — DFD Level 1

```mermaid
flowchart TB
    G([Guest]):::ext
    M([Member]):::ext
    A([Admin]):::ext

    P1[1 Manage Membership]
    P2[2 Authenticate]
    P3[3 Manage Events]
    P4[4 Process Payments]
    P5[5 Publish Content]
    P6[6 Govern]
    P7[7 Administer]

    D1[(D1 Member Records)]
    D2[(D2 Financial Records)]
    D3[(D3 Content and Events)]
    D4[(D4 Governance Records)]

    G --> P1 --> D1
    M --> P2 --> D1
    M --> P3 --> D3
    M --> P4 --> D2
    M --> P5 --> D3
    M --> P6 --> D4
    A --> P7
    P7 --> D1
    P7 --> D2
    P7 --> D3
    P7 --> D4
    D1 --> P4
    D1 --> P6
    classDef ext fill:#eef,stroke:#446
```

### Figure 5.2 — Activity diagram: registration and administrative approval

```mermaid
%%{init: {"flowchart": {"rankSpacing": 22}}}%%
flowchart TB
    subgraph R1[" "]
      direction LR
      S([Start]) --> A1[Complete registration wizard] --> A2[Save progress if interrupted] --> A3{13 fields present?}
      A3 -->|no| A1
    end
    subgraph R2[" "]
      direction LR
      A4[Submit, status Applied] --> A5[Officer reviews, 30-day flag] --> A6{Approve?}
      A6 -->|yes| A7[Numbered, Active, dues raised] --> E([End])
      A6 -->|no| A8[Rejected, reason recorded] --> E
    end
    R1 -->|yes| R2
    style R1 fill:none,stroke:none
    style R2 fill:none,stroke:none
```

### Figure 5.3 — Sequence diagram: payment declaration and verification

```mermaid
sequenceDiagram
    participant M as Member
    participant A as Officer
    participant C as API
    participant S as FinancialService
    M->>C: POST record-payment<br/>(reference, evidence)
    C->>S: RecordPaymentAsync
    S-->>M: 200, unverified
    A->>C: GET pending,<br/>oldest first
    A->>C: POST {id}/verify
    C->>S: VerifyPaymentAsync
    S->>S: amount vs<br/>open dues
    S->>S: mark due paid,<br/>post FinancialRecord
    S-->>A: 200, settled due
```

### Figure 5.4 — BPMN process diagram of the election cycle

```mermaid
%%{init: {"flowchart": {"rankSpacing": 22}}}%%
flowchart LR
    subgraph EComm["Election Commission"]
      direction LR
      B1([Open<br/>cycle]) --> B2[Request<br/>voter roll] ~~~ B5[Publish<br/>candidates,<br/>direct ballot] ~~~ B7[Declare<br/>result]
    end
    subgraph Sys["GHCAA Platform"]
      direction LR
      B3[Derive roll:<br/>tier, standing] --> B4[Roll open to<br/>challenge] ~~~ B9[Run ballot<br/>and count] ~~~ B8[Publish the<br/>EC results]
    end
    B2 --> B3
    B4 --> B5
    B5 --> B9
    B9 --> B7
    B7 --> B8
```

### Figure 5.5 — State-machine diagram: member lifecycle

```mermaid
stateDiagram-v2
    [*] --> Applied
    Applied --> Active : approved, FR-14, dues raised
    Applied --> Rejected : rejected, reason recorded
    Active --> InactivePayment : arrears flagged,<br/>officer act, DC-07
    Active --> InactiveResigned : resignation recorded
    Active --> Terminated : disciplinary procedure,<br/>Art. X, reason recorded
    InactivePayment --> Active : arrears settled,<br/>officer act
    Active --> [*]
    Terminated --> [*]
    Rejected --> [*]
```
