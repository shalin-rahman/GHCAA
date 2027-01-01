# Chapter 6 — System Architecture and Design

Chapter 5 modelled what the system does. This chapter says how it is built, and why it is built that
way and not one of the other ways that were open.

## 6.1 Design Goals, Principles and Constraints

Four goals governed the design, ranked in the order they won when they conflicted. One volunteer with
no on-call duty must be able to run the system (NFR-M4). Its cost must be one the Association can
pay from subscriptions (§10.6, on operating cost). It must meet the quality-attribute scenarios of
Section 3.4, most of which concern correctness and auditability. Speed comes last, because a few hundred
members do not stress a conventional web stack.

## 6.2 Architectural Alternatives Considered and the Decision Taken

Four alternatives were assessed against those goals: a layered architecture with no explicit dependency
rule, clean architecture with the rule enforced [1], a modular monolith with one deployable, and
microservices [17].

Microservices went first. Newman's case for them is that independent deployment and scaling pay for the cost of
running several services [17]. Neither helps one maintainer deploying to one small container. Fowler's
advice to start with a monolith and split later [16] applies strongly here. Layering without a dependency
rule went next. An infrastructure detail, the runtime type of a pooled `DbContext`, had once leaked and
silently broken migrations in every environment (ADR-02 in Table 6.1). Layering that nothing enforces makes
that kind of defect ordinary.

Clean architecture was chosen over a modular monolith whose boundaries rest on convention, because project
references enforce the rule and breaking it is a compile error. NFR-M1 asks for exactly that: no
compile-time dependency from an inner layer to an outer one. The decision has a cost. Every service needs an
interface in `GHCAA.Application`, and most of those interfaces have one implementation and no planned second.

## 6.3 Architectural Design — Clean Architecture

Figure 6.1 shows the four layers, the two clients and the stores. Dependencies point inward only.

- **Domain** (`GHCAA.Domain`) holds the classes behind 93 of the 94 entity sets, with the enumerations and
  constants. It references no other project.
- **Application** (`GHCAA.Application`) holds 64 service interfaces and the data transfer objects (DTOs)
  that cross the API boundary. It depends only on the domain.
- **Infrastructure** (`GHCAA.Infrastructure`) holds the service implementations, the payment gateway
  adapters, the file stores and `ApplicationDbContext`. It depends on the two inner layers.
- **API** (`GHCAA.API`) holds the 50 controllers, two SignalR hubs and the middleware pipeline, and joins the
  other layers at startup.
- **Clients.** `GHCAA.Web` is an Angular 21 single-page application with the public site, the member portal,
  the election officials' pages and the admin console. `GHCAA.Mobile` is a Flutter application for Android
  and iOS. Both depend only on the API's HTTP and SignalR contract.

## 6.4 Component and Interface Design

A controller depends on a service interface, the container supplies the service, and the service reads and
writes through `ApplicationDbContext`.

A request first crosses the middleware pipeline, and three points in its order matter. Forwarded headers are
read at the start, because the host ends TLS at its edge and the HTTPS redirect relies on the corrected
scheme. Rate limiting runs before authentication, so a flood of anonymous requests is refused before any
token is checked. `SecurityStampMiddleware` runs after authentication and before authorisation, which is what
makes BR-11, on ending sessions after a role or credential change, hold.

Routes follow `/api/[controller]`, with sub-resources as path segments, for example
`/api/events/{id}/register`. `ExceptionMiddleware` turns an unhandled exception into one JSON shape with no
stack trace, as NFR-U4 requires. The generated OpenAPI document has the full request and response shapes.

## 6.5 Data Design

### 6.5.1 Conceptual, logical and physical progression

The conceptual model is Figure 3.1, and the logical model is the 94 mapped entity sets. Eighty-two
configuration classes keep persistence rules out of the domain classes. The other twelve sets rely on
EF Core's conventions, which is a gap and not a decision.

One diagram of 94 tables cannot be read on a page. Four sub-models that carry most of the constitutional
rules are drawn: standing and money (Figure 6.2), governance (Figure 6.3), the election roll and
nominations (Figure 6.4), and voting and the count (Figure 6.5). The remaining tables are in the EF Core model snapshot, and the requirements catalogue lists the
columns that carry a business rule.

Figure 6.5 keeps who voted apart from what was voted. `SeatVote` records that a member voted for a
seat and when. The choices go to `PendingBallot` in the same transaction, sealed with the election's
public key, with no member column and no time column. At the count the sealed rows are opened with the
returning officer's private key, shuffled, written to `Ballot` and `BallotVote` under random keys, and
deleted. No key joins a `SeatVote` row to a `Ballot` row, and the tracking code in `BallotReceipt` is
not linked to the ballot. Each `ElectionAuditEntry` carries the hash of the one before it. Section 8.8, on
governance integrity, compares this design with the attributable `PollVote` used for member polls. The test
suite checks the design. It has not been used in a live election.

### 6.5.2 Normalisation and its deliberate exceptions

Most of the schema is in third normal form. Two exceptions are deliberate. `OrganizationConfig` keeps
its whole document in one JSON column, so a new setting needs no migration; the cost is that the DTO layer
and not the database checks its shape. `NewsPost` holds both news and official notices, told apart by
`PostType`, because they differ only in who may create them (BR-03).

DC-16 requires exactly one active constitution. No database constraint enforces it;
`ConstitutionSeeder.SyncAsync` and the activation service keep it true. A partial unique index would be
stronger, and its absence is a real gap.

### 6.5.3 Indexing strategy

Unique business rules are held by the database as well as by the application. Email address, national
identity number and mobile number each have a unique index (NFR-S4). A composite unique index on
constitution and member enforces the one-vote rule (BR-02), and the same shape prevents a duplicate event
registration. Unique indexes on the transaction reference and the gateway payment identifier stop one
gateway transaction being credited twice (BR-13). Two more on the ledger allow one entry for each payment and
one reversal for each entry (BR-07).

### 6.5.4 Multi-provider portability

`ApplicationDbContext` is abstract, with one subclass for PostgreSQL and one for SQLite. Production uses
PostgreSQL, the only provider with migrations. Tests use SQLite and EF Core's in-memory provider. A MySQL
subclass was removed after an audit found that it claimed support it never had.

### 6.5.5 Seeding and runtime data-synchronisation strategy

`Database.EnsureCreated()` builds a schema on an empty database and does nothing on any other. The preprod
database was built that way, had no migration history, and silently skipped every later migration. This
surfaced on 27 August 2026 as HTTP 500 from two endpoints whose columns did not exist.
`MigrationBootstrapper.EnsureMigratedAsync` now runs before anything else touches the database. If an object
already exists, the migration is marked as applied; any other failure stops the start. If a migration is
recorded but its column or table is missing, the record is dropped so that the next run applies it.

The constitution is revised, so a migration does not suit its text. `ConstitutionSeeder.SyncAsync` runs at
every start. It adds a new version, refreshes one whose text changed, and supersedes an old one without
deleting it. Seed files carry their own risk: the JSON reader drops any key that matches no property. A stale
`Category` key once left several thousand records with the wrong value. The test `SeedDataIntegrityTests` now
checks every key against its class.

## 6.6 Security Architecture

Chapter 8 holds the threat model, the controls and the residual risk. Four security decisions are
structural.

1. **Session invalidation.** `SecurityStampMiddleware` compares each token with the user's current
   security stamp. The stamp is cached for 30 seconds, and saving a changed stamp clears the cached copy,
   so a role or credential change takes effect on the next request.
2. **Two ways to carry the token.** The browser holds it in a cookie that scripts cannot read, and
   `XsrfMiddleware` refuses a state-changing request without the matching anti-forgery header. The
   mobile application sends an authorisation header.
3. **No stored gateway credentials.** Section 8.7, on payment-related risk, explains this position.
4. **Step-up authentication.** Seventy-five destructive, financial or identity-changing actions in
   twelve controllers ask a signed-in administrator for a one-time code. The result is a claim in the token.
   It first lasted 30 days. A security review found that a stolen session would almost always hold a valid
   claim, so the limit is now 30 minutes.

## 6.7 Web and Mobile User-Interface Design

The web client is read here against Pressman and Maxim's design pyramid [44]. The public route tree is open.
The portal, the officials' pages and the admin console each sit behind a guard, and a further guard keeps
some admin pages for the SuperAdmin role. One global stylesheet of 4,010 lines holds the colour, spacing and
type tokens for all of them. Officers edit the site's text blocks without a deployment (FR-45).

Pagination, notifications and the footer are each written once and shared. Editing a member's record is not.
The member's profile page and the admin's member window show the same fields through two templates that had
already drifted apart. A set of shared editors has been designed and not built, so this duplication remains.

The layout follows Marcotte's fluid grid [32], because NFR-P3 and Section 1.7, on scope and assumptions, take
a phone as the member's main device. The accessibility target is WCAG 2.1 level AA (NFR-U1), and
Section 9.10, on usability and accessibility testing, reports the check.

The Flutter client covers the same member features as the web client (FR-48). It saves the member's profile
each time it loads and draws the QR code on the device, so the identity card still shows with no network at a
venue (FR-49). It shrinks a photograph before upload, because upload is the slow step on the connections
Section 1.7 assumes. Payment proofs, certificates, notices and signatures are kept as uploaded, because they
are evidence.

## 6.8 Configuration-Driven Design

The study covers one association, but the code should not hold that association's name.
`OrganizationConfig` holds branding, contact details, currency, feature switches such as `enableForum`
and workflow settings such as the approval mode. Both clients read it from the public
`GET /api/config`, and only a SuperAdmin can change it. The service looks first in a ten-minute cache, then in the
database, then in built-in defaults, so a missing row cannot stop the application.

The interface text is an exception: apart from the date format, it comes from the built-in defaults on every
read. No screen edits it, yet each save wrote the whole document back. On 31 August 2026 a corrected Bengali
tagline still showed its old text for that reason.

## 6.9 Design Principles and Patterns

### 6.9.1 Principles applied

The four projects of Section 6.3 enforce separation of concerns and dependency inversion. Services follow the
subsystem boundaries of Section 3.5, and a ledger entry is posted when an officer verifies a payment, not when
a due is raised (BR-07). A new payment gateway is a new `IPaymentGatewayService` class and one
registration. No controller uses the database context. Eight did until 6 September 2026, when each was moved
behind an Application interface. `AddInfrastructure` registers each service class under its interface and
stops the start if two classes claim one interface.

Section 4.5, on the evaluation strategy, planned a measure of coupling and cohesion. It has not been taken, as
Section 9.12.3 records.

### 6.9.2 Principles deliberately traded away

Three were given up on purpose. A second file store was not written until the host's temporary disk
made one necessary. Independent deployment was given up for a single unit that one person can run (§6.2, on
alternatives). DTOs repeat many domain fields, which is duplication, so that a schema change does not alter
what clients receive.

### 6.9.3 Patterns and anti-patterns

The payment gateways show most of the patterns in one place. `PaymentGatewayFactory` returns a gateway by key
(factory), the four gateways are interchangeable (strategy), and each turns a foreign payment API into one
contract (adapter). The services stand in front of the database context as a service layer. EF Core already
supplies the unit of work and the repository, so a repository per entity was rejected.

Three anti-patterns were looked for. One finance service for everything was avoided only in part: manual ledger
entries have their own service, but `FinancialService` posts the entry for a payment. The duplicated member editors of Section 6.7
remain. The domain model is anaemic in Fowler's sense [2]: the rules are in the services and the entities
hold data. That was noticed and accepted, since a richer model would move authorisation out of the layer where
the API enforces it uniformly.

## 6.10 Architecture Decision Records and Design Verification

Table 6.1 indexes the six decisions whose reversal would change the shape of the system.

The design was also checked against each quality-attribute scenario of Section 3.4, and a tactic for each is
present in the code. Chapter 9 says which of the targets have been measured. Two are weak: QAS-05, on a mail
outage, has no automatic retry of failed mail, and QAS-09, on loss of the database, has a tested restore
procedure but no daily schedule.

---

## Figures and Tables

### Figure 6.1 — High-level architecture diagram

```mermaid
%%{init: {"flowchart": {"rankSpacing": 20, "subGraphTitleMargin": {"top": 2, "bottom": 8}}}}%%
flowchart TB
    subgraph Clients
      direction LR
      WEB[Angular 21 Web<br/>public, portal,<br/>admin]
      MOB[Flutter Mobile<br/>Android + iOS]
    end
    subgraph API_L["GHCAA.API"]
      direction TB
      MW[Middleware<br/>pipeline]
      CTRL[50 Controllers]
      HUB[2 SignalR hubs]
    end
    subgraph APP_L["GHCAA.Application"]
      IFACE[64 service<br/>interfaces + DTOs]
    end
    subgraph INF_L["GHCAA.Infrastructure"]
      direction TB
      SVC[Service<br/>implementations]
      GW[4 payment<br/>gateway adapters]
      DBC[2 DbContext<br/>provider shims]
    end
    subgraph DOM_L["GHCAA.Domain"]
      ENT[93 entity<br/>classes,<br/>49 enums]
    end
    subgraph STORE["Storage"]
      direction TB
      DB[(PostgreSQL;<br/>SQLite in<br/>tests only)]
      FS[(File store:<br/>local disk<br/>or S3)]
      EXT[bKash, Nagad,<br/>SSLCommerz,<br/>DGePay]
    end
    Clients -->|HTTPS + JWT| MW
    Clients -.->|WebSocket| HUB
    MW --> CTRL
    CTRL --> IFACE
    SVC --> IFACE
    SVC ---> ENT
    SVC --> DBC --> DB
    SVC --> FS
    SVC --> GW --> EXT
    SVC -.->|IRealTimeService| HUB
```

### Table 6.1 — ADR index

| ADR | Decision | Context | Consequence |
| --- | --- | --- | --- |
| ADR-01 | Clean architecture with a dependency rule the compiler enforces | §6.2: layering by convention had already failed once without warning | NFR-M1 can be checked; four projects for one maintainer |
| ADR-02 | Pool the provider-specific context types and not the base type | EF Core matches migrations to the exact type of the pooled context, so pooling the base type found no migrations on any provider | Migrations apply at startup on PostgreSQL; the MySQL type was removed and SQLite is kept for tests |
| ADR-03 | Never publish constitution text through `HasData` | `HasData` reaches an existing database only through a migration, and the preprod database never received it | `ConstitutionSeeder` handles text and `MigrationBootstrapper` handles schema |
| ADR-04 | Keep manual payment as the main path and gateways optional | The Association has no merchant account and no gateway credentials (§8.7) | Officers verify payments permanently; the platform holds no payment credential |
| ADR-05 | One table for news and notices, separated by `PostType` | The two differ only in who may create them (§6.5.2) | The controller enforces BR-03 |
| ADR-06 | Choose the file store by a setting, behind one interface | The host's disk is cleared on each deployment, so uploads were lost | Local disk for development, S3 for hosting, no change to callers |

### Figure 6.2 — Entity-relationship diagram, standing and money sub-model

```mermaid
erDiagram
    MEMBER {
        int Id PK
        int Status
    }
    MEMBERSHIP_HISTORY {
        int Id PK
        int MemberId FK
        string ChangedFrom
        string ChangedTo
        string Reason
    }
    MEMBERSHIP_DUE {
        int Id PK
        int MemberId FK
        int Year
        decimal Amount
        bool IsPaid
    }
    PAYMENT_HISTORY {
        int Id PK
        int MemberId FK
        string TransactionId UK
        decimal Amount
        int Status
    }
    MEMBER ||--o{ MEMBERSHIP_HISTORY : "changes recorded in"
    MEMBER ||--o{ MEMBERSHIP_DUE : "owes"
    MEMBER ||--o{ PAYMENT_HISTORY : "declares"
    MEMBERSHIP_DUE }o--o| PAYMENT_HISTORY : "settled by"
```

### Figure 6.3 — Entity-relationship diagram, governance sub-model

```mermaid
erDiagram
    MEMBER {
        int Id PK
        int MembershipType
        int Status
    }
    CONSTITUTION {
        int Id PK
        string Version
        bool IsActive
        datetime SupersededDate
    }
    AMENDMENT_VOTE {
        int Id PK
        int ConstitutionId FK
        int MemberId FK
        bool IsFor
        string EligibilityBasis
    }
    EC_PERIOD {
        int Id PK
        datetime StartDate
        datetime EndDate
    }
    EC_MEMBER {
        int Id PK
        int ECPeriodId FK
        int MemberId FK
        int Position
    }
    CONSTITUTION ||--o{ AMENDMENT_VOTE : "receives"
    MEMBER ||--o{ AMENDMENT_VOTE : "casts"
    EC_PERIOD ||--o{ EC_MEMBER : "seats"
    MEMBER ||--o{ EC_MEMBER : "may hold"
```

### Figure 6.4 — Entity-relationship diagram, election roll and nominations sub-model

```mermaid
erDiagram
    direction LR
    ELECTION {
        int Id PK
        int Phase
    }
    ELECTION_SEAT {
        int Id PK
        int ElectionId FK
    }
    VOTER_ROLL {
        int Id PK
        int ElectionId FK
        int MemberId FK
    }
    NOMINATION {
        int Id PK
        int ElectionSeatId FK
        int CandidateMemberId FK
        int Status
    }
    MEMBER {
        int Id PK
    }
    ELECTION_RESULT {
        int Id PK
        int ElectionId FK
        int NominationId FK
        int VoteCount
    }
    ELECTION_AUDIT_ENTRY {
        int Id PK
        int ElectionId FK
        string PrevHash
        string Hash
    }
    ELECTION ||--o{ ELECTION_RESULT : "declares"
    ELECTION ||--o{ ELECTION_AUDIT_ENTRY : "logs"
    ELECTION ||--o{ ELECTION_SEAT : "offers"
    ELECTION_SEAT ||--o{ NOMINATION : "receives"
    MEMBER ||--o{ NOMINATION : "stands or backs"
    MEMBER ||--o{ VOTER_ROLL : "is listed in"
    ELECTION ||--o{ VOTER_ROLL : "freezes"
```

### Figure 6.5 — Entity-relationship diagram, voting and count sub-model

```mermaid
erDiagram
    direction LR
    SEAT_VOTE {
        int Id PK
        int ElectionId FK
        int MemberId FK
        datetime VotedAt
    }
    ELECTION {
        int Id PK
        string BallotPublicKey
    }
    PENDING_BALLOT {
        guid Id PK
        int ElectionId FK
        string SealedChoices
    }
    BALLOT {
        guid Id PK
        int ElectionId FK
        bool IsSpoiled
    }
    BALLOT_VOTE {
        guid Id PK
        guid BallotId FK
        int NominationId FK
    }
    BALLOT_RECEIPT {
        guid Id PK
        int ElectionId FK
        string TrackingCode
    }
    ELECTION ||--o{ SEAT_VOTE : "records"
    ELECTION ||--o{ PENDING_BALLOT : "holds"
    ELECTION ||--o{ BALLOT : "opens"
    BALLOT ||--o{ BALLOT_VOTE : "contains"
    ELECTION ||--o{ BALLOT_RECEIPT : "issues"
```
