# Chapter 6 — System Architecture and Design

Chapter 5 modelled what the system does. This chapter says how it is built, and why it is built that
way and not one of the other ways that were open. Section 6.9 names the design principles and patterns in the
code and says where each can be checked.

## 6.1 Design Goals, Principles and Constraints

Four goals governed the design, ranked in the order they won when they conflicted. One volunteer with
no on-call duty must be able to run the system (NFR-M4). Its cost must be one the Association can
pay from subscriptions (§10.6, on operating cost). It must meet the quality-attribute scenarios of
Section 3.4, most of which concern correctness and auditability. Speed comes last, because a few hundred
members do not stress a conventional web stack.

## 6.2 Architectural Alternatives Considered and the Decision Taken

Four alternatives were assessed against those scenarios and goals: a conventional layered
architecture with no explicit dependency rule, clean architecture with the rule enforced [1], a modular monolith
with service-style boundaries and one deployable, and microservices [17].

Microservices went first. Newman's case for them is that independent deployment and scaling pay for the cost of
running several services [17]. Neither helps one maintainer deploying to one small container. Fowler's
advice to start with a monolith and split later [16] applies strongly here, because there is no
team boundary to relieve by splitting. Layering without a dependency rule went next. An infrastructure
detail, the runtime type of a pooled `DbContext`, had once leaked and silently broken migrations in
every environment (ADR-02 in Table 6.4). Layering that nothing enforces makes that kind of defect ordinary.

Clean architecture was chosen over a modular monolith whose boundaries rest on convention.
Project references enforce the rule, so breaking it is a compile error and not a review finding.
NFR-M1 asks for a property a compiler can check: no compile-time dependency from an inner layer to an
outer one.

The decision has a cost. Every service needs an interface in `GHCAA.Application`, and most of those
interfaces have one implementation and no planned second. That is overhead.

## 6.3 Architectural Design — Clean Architecture

Figure 6.1 shows the four layers, the two clients and the stores. Dependencies point inward only.

**Domain.** `GHCAA.Domain` holds the classes behind 92 of the 93 entity sets, which extend the analysis model
of Section 5.6, with the enumerations and constants. It references no other project.

**Application.** `GHCAA.Application` holds 64 service interfaces and the data transfer objects (DTOs) that
cross the API boundary. It depends only on `GHCAA.Domain`.

**Infrastructure.** `GHCAA.Infrastructure` holds the service implementations, the payment gateway
adapters, the file stores and `ApplicationDbContext`. It depends on the two inner layers. Entity Framework Core, outgoing
HTTP calls and stored files are its concern.

**API.** `GHCAA.API` holds the 50 controllers, two SignalR hubs and the middleware pipeline. It joins
the other layers at startup. `RealTimeService` also lives here, because it needs a SignalR hosting type. Its interface
is in the Application layer, so the services that push notifications still depend inwards, and the arrow
from them to the hubs in Figure 6.1 is a call at run time.

**Clients.** `GHCAA.Web` is an Angular 21 single-page application that serves the public site, the
member portal, the election officials' pages and the admin console. `GHCAA.Mobile` is a Flutter application for Android and
iOS. Both depend only on the API's HTTP and SignalR contract.

The `.csproj` project references enforce the rule. No project in an inner layer references an outer
one, so the reverse dependency does not compile. No separate architecture test repeats the check.

## 6.4 Component and Interface Design

Figure 6.8 draws one request path as a component diagram. A controller depends on a service interface,
the container supplies the service, and the service reads and writes through `ApplicationDbContext`.

Figure 6.9 gives the pipeline a request crosses first. Three points in its order matter.
Forwarded headers are read at the start, because the host ends TLS at its edge and passes plain HTTP to the container;
the HSTS header and the HTTPS redirect both rely on the corrected scheme. Rate limiting runs before
authentication, so a flood of anonymous requests is refused before any token is checked.
`SecurityStampMiddleware` runs after authentication and before authorisation, which is what makes
BR-11, on ending sessions after a role or credential change, hold.

Routes follow `/api/[controller]`, with sub-resources as path segments, for example
`/api/events/{id}/register`. `ExceptionMiddleware` turns an unhandled exception into one JSON shape with no
stack trace, as NFR-U4 requires. Table 6.1 lists the main controllers. The generated OpenAPI document
has the full request and response shapes.

## 6.5 Data Design

### 6.5.1 Conceptual, logical and physical progression

The conceptual model is Figures 3.1 and 3.2, and the logical model is the 93 mapped entity sets. Eighty-one
configuration classes keep persistence rules out of the domain classes. The other twelve sets rely on
EF Core's conventions, which is a gap and not a decision.

One diagram of 93 tables cannot be read on a page, so the core of the schema is drawn as six
sub-models: identity and records (Figure 6.2), standing and money (Figure 6.3), events and
participation (Figure 6.4), governance (Figure 6.5), the election roll and nominations (Figure 6.6),
and voting and the count (Figure 6.7). Appendix C lists the columns that carry a business rule. The remaining tables
are in the EF Core model snapshot.

Figure 6.7 keeps who voted apart from what was voted. `SeatVote` records that a member voted for a
seat and when. The choices go to `PendingBallot` in the same transaction, sealed with the election's
public key, with no member column and no time column. At the count the sealed rows are opened with the
returning officer's private key, shuffled, written to `Ballot` and `BallotVote` under random keys, and
deleted. No key joins a `SeatVote` row to a `Ballot` row, and the tracking code in `BallotReceipt` is
not linked to the ballot. Each `ElectionAuditEntry` carries the hash of the one before it. The tables
for appointments and two-person approvals are left out of both election figures to keep each to one
page. Section 8.8, on governance integrity, compares this design with the attributable `PollVote` used for
member polls. The test suite checks the design. It has not been used in a live election.

### 6.5.2 Normalisation and its deliberate exceptions

Most of the schema is in third normal form. Two exceptions are deliberate. `OrganizationConfig` keeps
its whole document in one JSON column, `ConfigJson`, so a new setting needs no migration; the cost is
that the DTO layer and not the database checks its shape. `NewsPost` holds both news and official notices, told
apart by `PostType`, because they differ only in who may create them (BR-03), and the controller
enforces that.

DC-16 requires exactly one active constitution. No database constraint enforces it;
`ConstitutionSeeder.SyncAsync` and the activation service keep it true. A partial unique index would be stronger, and its absence is
a real gap.

### 6.5.3 Indexing strategy

Unique business rules are held by the database as well as by the application. Email address, national
identity number and mobile number each have a unique index, as NFR-S4 requires. A composite unique index on
constitution and member enforces the one-vote rule (BR-02), and the same shape prevents a
duplicate event registration or a repeated vote for the same poll option. Payment records have unique
indexes on the transaction reference and the gateway payment identifier. These cannot catch a wrong
amount, but they stop one gateway transaction being credited twice (BR-13). Two more on the ledger allow one entry for each
payment and one reversal for each entry (BR-07). A composite index on
status and archive flag serves the approval queue of FR-23.

### 6.5.4 Multi-provider portability

`ApplicationDbContext` is abstract, with one subclass for PostgreSQL and one for SQLite, chosen by a
setting at startup. Production uses PostgreSQL, the only provider with migrations. Tests use SQLite and
EF Core's in-memory provider. A MySQL subclass was removed after an audit found that it claimed support it never
had. The cost of this portability is the defect recorded in ADR-02.

### 6.5.5 Seeding and runtime data-synchronisation strategy

Schema and reference data are handled separately at startup.

**Schema.** `Database.EnsureCreated()` builds a schema on an empty database and does nothing on any
other. The preprod database was built that way, had no migration history, and silently skipped every
later migration. This surfaced on 27 August 2026 as HTTP 500 from two endpoints whose columns did not
exist. `MigrationBootstrapper.EnsureMigratedAsync` now runs before anything else touches the database.
If an object already exists, the migration is marked as applied; any other failure stops the start.
If a migration is recorded but its column or table is missing, the record is dropped so that the
next run applies it.

**Reference data.** A migration suits text that never changes, and the constitution is revised.
`ConstitutionSeeder.SyncAsync` runs at every start. It adds a new version, refreshes one whose text
changed, and supersedes an old one without deleting it.

Seed files carry their own risk: the JSON reader drops any key that matches no property. A
stale `Category` key once left several thousand records with the wrong value. The test
`SeedDataIntegrityTests` now checks every key against its class.

## 6.6 Security Architecture

Chapter 8 holds the threat model, the controls and the residual risk. Four security decisions are
structural.

1. **Session invalidation.** `SecurityStampMiddleware` compares each token with the user's current
   security stamp. The stamp is cached for 30 seconds, and saving a changed stamp clears the cached copy,
   so a role or credential change takes effect on the next request.
2. **Two ways to carry the token.** The browser holds it in a cookie that scripts cannot read, and
   `XsrfMiddleware` refuses a state-changing request without the matching anti-forgery header. The
   mobile application sends an authorisation header. A token in the query string is accepted only on
   the SignalR hub addresses.
3. **No stored gateway credentials.** Section 8.7, on payment-related risk, explains this position.
4. **Step-up authentication.** Seventy-five destructive, financial or identity-changing actions in
   twelve controllers ask a signed-in administrator for a one-time code,
   sent by email or taken from an authenticator application. The result is a claim
   in the token, because the API keeps no session store, and hourly token refreshes carry it
   forward. It first lasted 30 days. A security review found that a stolen session would almost always
   hold a valid claim, so the limit is now 30 minutes.

## 6.7 Web and Mobile User-Interface Design

The web client is read here against Pressman and Maxim's design pyramid [44]. Its architecture layer is
Figure 6.1.

**Interface and navigation.** Figure 6.10 maps the route trees. The public tree is open. The portal,
the officials' pages and the admin console each sit behind a guard, and a further guard keeps some admin
pages for the SuperAdmin role.

**Aesthetics.** One global stylesheet of 3,960 lines holds the colour, spacing and type tokens for every tree. One
maintainer can change a brand colour in one place instead of searching 123 component files.

**Content.** Officers edit the `SiteContent` blocks without a deployment (FR-45).

**Components.** Pagination, notifications and the footer are each written once and shared. Editing a member's
record is not. The member's profile page and the admin's member window show the same
fields through two templates that had already drifted apart in order and labels. A set of shared
editors has been designed and not built, so this duplication remains.

**Responsiveness and accessibility.** The layout follows Marcotte's fluid grid [32], because NFR-P3
and Section 1.7, on scope and assumptions, take a phone as the member's main device. The accessibility target is WCAG 2.1 level AA (NFR-U1), and
Section 9.10, on usability and accessibility testing, reports the check.

**Mobile.** The Flutter client covers the same member features as the web client (FR-48). It saves the member's
profile each time it loads and draws the QR code on the device, so the identity card
still shows with no network at a venue (FR-49). It shrinks a photograph before upload, because
upload is the slow step on the connections Section 1.7 assumes, and the server then brings a displayed image within the
limit of NFR-P4. Payment proofs, certificates, notices and signatures are kept as uploaded, because they are evidence.

## 6.8 Configuration-Driven Design

The study covers one association, but the code should not hold that association's name.
`OrganizationConfig` holds branding, contact details, currency, feature switches such as `enableForum`
and workflow settings such as the approval mode. Both clients read it from the public
`GET /api/config`, and only a SuperAdmin can change it. The service looks first in a ten-minute cache, then in the
database, then in built-in defaults, so a missing row cannot stop the application.

The interface text is an exception to this order: apart from the date format, it comes from the built-in defaults on every read. No
screen edits it, yet each save wrote the whole document back. On 31 August 2026 a corrected
Bengali tagline still showed its old text for that reason.

## 6.9 Design Principles and Patterns

### 6.9.1 Principles applied

- **Separation of concerns and dependency inversion.** The four projects of Section 6.3 enforce both.
- **Single responsibility.** Services follow the subsystem boundaries of Section 3.5. Raising a due and posting a
  ledger entry are separate services, because BR-07 depends on that split.
- **Open/closed.** A new payment gateway is a new `IPaymentGatewayService` class and one registration.
  File storage shows the same: the S3 store was added beside the local one behind `IFileStorageService`, and a
  setting chooses between them.
- **Liskov substitution and interface segregation.** The four gateways can replace one another without
  the caller asking which it holds. File storage and upload records have separate interfaces.
- **Information hiding.** No controller uses the database context. Eight did until 6 September 2026, when each was
  moved behind an Application interface.
- **Convention over configuration.** `AddInfrastructure` finds the service classes and registers each
  under its interface. It stops the start if two classes claim one interface; the few with a choice of
  provider, a typed HTTP client or a longer lifetime are registered by hand.
- **Least astonishment.** The membership number `GHC-[Year]-[Serial]`, the route shape and the single error
  shape are predictable.
- **Responsibility assignment (GRASP).** Controllers only delegate. `FinancialService` writes the
  membership-history row, and `MemberService` calls it in the same operation that changes the membership type.
  `PaymentGatewayFactory` exists only to keep gateway choice out of controllers (pure fabrication).

Section 4.5, on the evaluation strategy, planned a measure of coupling and cohesion. It has not been taken, as
Section 9.12.3 records.

### 6.9.2 Principles deliberately traded away

Three were given up on purpose. A second file store was not written until the host's temporary disk
made one necessary. Independent deployment was given up for a single unit that one
person can run (§6.2, on alternatives). DTOs repeat many domain fields, which is duplication, so
that a schema change does not alter what clients receive.

### 6.9.3 Patterns applied

Table 6.2 lists the patterns in use, where each is found and what was rejected for it.
The domain model is anaemic in Fowler's sense [2], as Section 5.3.1, on noun and verb analysis, noted: the
rules are in the services and the entities hold data.

### 6.9.4 Anti-patterns identified

Table 6.3 records three. One was avoided, one has a design that is not built, and one is accepted.

## 6.10 Architecture Decision Records and Design Verification

Table 6.4 indexes the six decisions whose reversal would change the shape of the system.

Table 6.5 checks the design against the utility tree of Figure 3.3, one row per scenario. The tactics are
present in the code. Chapter 9 says which of the targets have been measured. Two are weak: QAS-05 has no
automatic retry of failed mail, and QAS-09 has a tested restore procedure but no daily schedule.

## 6.11 Summary

Clean architecture was chosen because a compiler can enforce its one rule, and one maintainer cannot rely
on review to do so. Interfaces around the database provider, the payment gateways and the file store
allow each to be replaced. The gaps are named: no database constraint on the
active constitution, twelve entity sets without configuration, duplicated member editors, and no
daily backup schedule. Chapter 7 reports how the design was built.

---

## Figures and Tables

### Figure 6.1 — High-level architecture diagram

```mermaid
%%{init: {"flowchart": {"rankSpacing": 20, "subGraphTitleMargin": {"top": 2, "bottom": 8}}}}%%
flowchart TB
    subgraph Clients
      direction LR
      WEB[Angular 21 Web<br/>public + portal + admin]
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
      ENT[92 entity classes,<br/>49 enums]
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

### Figure 6.2 — Entity–relationship diagram, identity and records sub-model

```mermaid
erDiagram
    MEMBER {
        int Id PK
        string MembershipNumber UK
        string Email UK
        int MembershipType
        int Status
    }
    USER {
        int Id PK
        int MemberId FK
        string PasswordHash
    }
    ACADEMIC_RECORD {
        int Id PK
        int MemberId FK
        string InstitutionName
    }
    PROFESSIONAL_RECORD {
        int Id PK
        int MemberId FK
        string OrganizationName
    }
    MEMBER ||--o| USER : "signs in as"
    MEMBER ||--o{ ACADEMIC_RECORD : "has"
    MEMBER ||--o{ PROFESSIONAL_RECORD : "has"
```

### Table 6.1 — API endpoint catalogue (main controllers)

| Controller | Route | Access | Purpose |
| --- | --- | --- | --- |
| AuthController | /api/auth | Public, rate-limited | Sign-in and token refresh |
| RegistrationController | /api/auth | Public, rate-limited | Registration wizard and codes |
| MemberImportController | /api/admin/members/import | Admin | Bulk import |
| EventsController | /api/events | Public read, member registration, admin management | Capacity and waitlist |
| FinancialLedgerController | /api/ledger | SuperAdmin | Ledger entries; a reversal needs step-up |
| GatewaysController | /api/gateways | Public | Payment start, callbacks and webhook, each verified with the gateway |
| PaymentConfigController | /api/payment-config | Active accounts public, the rest SuperAdmin | Payment account details |
| GovernanceController | /api/governance | Public read, signed-in vote | Constitution, committee record, open amendments and the vote on them |
| AdminGovernanceController | /api/admin/governance | Admin | Committee and amendment administration, vote count, quorum |
| HealthController | /healthz | Public | Liveness and database check |

### Figure 6.3 — Entity–relationship diagram, standing and money sub-model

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

### Figure 6.4 — Entity–relationship diagram, events and participation sub-model

```mermaid
erDiagram
    MEMBER {
        int Id PK
        int Status
    }
    ALUMNI_EVENT {
        int Id PK
        string Title
        int ParticipantLimit
        bool HasWaitlist
    }
    EVENT_REGISTRATION {
        int Id PK
        int EventId FK
        int MemberId FK
        string TicketCode
        int Status
    }
    FAMILY_LINK_REQUEST {
        int Id PK
        int RequesterId FK
        int TargetMemberId FK
        int Status
    }
    ALUMNI_EVENT ||--o{ EVENT_REGISTRATION : "receives"
    MEMBER ||--o{ EVENT_REGISTRATION : "registers"
    MEMBER ||--o{ FAMILY_LINK_REQUEST : "sends or receives"
```

### Figure 6.5 — Entity–relationship diagram, governance sub-model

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

### Table 6.2 — Design pattern catalogue

| Pattern | Where it is used | Reason, or the alternative rejected |
| --- | --- | --- |
| Factory | `PaymentGatewayFactory` returns a gateway by key | Replaced a switch statement in the controller when a second gateway was added |
| Strategy | The four gateways; the two database providers; the two file stores | One class with a branch per provider |
| Adapter | Each gateway class turns a foreign payment API into one contract | One callback controller per gateway |
| Singleton | Container lifetimes, as for the institution profile | Hand-written singletons |
| Facade and Service Layer | Services in front of the database context | Controllers that write their own queries |
| Proxy | Ten-minute cache inside `OrgConfigService` | A database read on every request |
| Chain of Responsibility | Middleware pipeline, Figure 6.9 | Checks repeated in each controller |
| Observer | SignalR group messages; Angular signals | Polling by the client |
| Command | Each action binds one typed DTO and calls one handler | A command class hierarchy, too heavy at this size |
| Repository | `IFileUploadRepository` only | One repository per entity, which EF Core already covers |
| Unit of Work, Identity Map | EF Core's `SaveChangesAsync` and change tracker | Hand-written transaction code for single saves |
| Data Transfer Object | Every controller boundary | Sending domain classes to clients |
| MVC, publish–subscribe | API controllers; SignalR hubs | — |
| Smart and presentational components, guard, interceptor | Angular client; the interceptor renews an expired session | Session handling in each component |
| Observable state | Riverpod providers in the Flutter client | State held in each widget |

### Table 6.3 — Anti-patterns

| Symptom | Diagnosis | Action | Status |
| --- | --- | --- | --- |
| One finance service would own both the workflow and the ledger | God service | `FinancialService` and `FinancialLedgerService` kept separate | Avoided |
| Two templates show the same member fields and drift apart | Duplication in the presentation layer | Shared editors designed, §6.7 | Not yet built |
| State in entities, behaviour in services | Anaemic domain model | Kept, so that access rules stay in the service layer, where the tests find them | Accepted |

### Table 6.4 — ADR index

| ADR | Decision | Context | Consequence |
| --- | --- | --- | --- |
| ADR-01 | Clean architecture with a dependency rule the compiler enforces | §6.2: layering by convention had already failed once without warning | NFR-M1 can be checked; four projects for one maintainer |
| ADR-02 | Pool the provider-specific context types and not the base type | EF Core matches migrations to the exact type of the pooled context, so pooling the base type found no migrations on any provider | Migrations apply at startup on PostgreSQL; the MySQL type was removed and SQLite is kept for tests |
| ADR-03 | Never publish constitution text through `HasData` | `HasData` reaches an existing database only through a migration, and the preprod database never received it | `ConstitutionSeeder` handles text and `MigrationBootstrapper` handles schema |
| ADR-04 | Keep manual payment as the main path and gateways optional | The Association has no merchant account and no gateway credentials (§8.7) | Officers verify payments permanently; the platform holds no payment credential |
| ADR-05 | One table for news and notices, separated by `PostType` | The two differ only in who may create them (§6.5.2) | The controller enforces BR-03 |
| ADR-06 | Choose the file store by a setting, behind one interface | The host's disk is cleared on each deployment, so uploads were lost | Local disk for development, S3 for hosting, no change to callers |

### Figure 6.6 — Entity–relationship diagram, election roll and nominations sub-model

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

### Figure 6.7 — Entity–relationship diagram, voting and count sub-model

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
    ELECTION ||--o{ SEAT_VOTE : "records who voted"
    ELECTION ||--o{ PENDING_BALLOT : "holds sealed"
    ELECTION ||--o{ BALLOT : "opens at count"
    BALLOT ||--o{ BALLOT_VOTE : "contains"
    ELECTION ||--o{ BALLOT_RECEIPT : "issues"
```

### Figure 6.8 — Component diagram with provided and required interfaces

```mermaid
flowchart TB
    C[EventsController] -->|requires| IES[IEventService]
    IES -.->|provided by| ES[EventService]
    ES -->|requires| DBC[ApplicationDbContext]
    ES -->|requires| IFS[IFileStorageService]
    IFS -.->|provided by| LFS[LocalFileStorageService]
    IFS -.->|or by| S3[S3FileStorageService]
```

### Figure 6.9 — Middleware pipeline diagram

```mermaid
flowchart TB
    subgraph R1[" "]
      direction LR
      R([Request]) --> A1[Forwarded<br/>headers] --> A2[Correlation ID] --> A3[www redirect] --> A4[Exception<br/>handling] --> A5[CORS]
    end
    subgraph R2[" "]
      direction LR
      B1[Compression,<br/>output cache] --> B2[HSTS, HTTPS<br/>redirect] --> B3[Security<br/>headers] --> B4[Audit log] --> B5[Rate limiter]
    end
    subgraph R3[" "]
      direction LR
      C1[WebSockets,<br/>static files] --> C2[Authentication] --> C3[Security<br/>stamp] --> C4[Anti-forgery<br/>check] --> C5[Authorisation] --> C6[Controllers,<br/>hubs]
    end
    R1 --> R2 --> R3
    style R1 fill:none,stroke:none
    style R2 fill:none,stroke:none
    style R3 fill:none,stroke:none
```

### Figure 6.10 — Navigation and route map

```mermaid
flowchart TB
    ROOT["/"] --> PUB[Public tree:<br/>landing, login, register,<br/>directory, constitution, elections]
    ROOT --> PORTAL{authGuard +<br/>memberGuard}
    PORTAL --> MEM[Member tree /portal:<br/>dashboard, profile, payments,<br/>id-card, messages, election]
    ROOT --> OFFG{authGuard}
    OFFG --> OFF[Officials tree /officials:<br/>appointments,<br/>assigned elections]
    ROOT --> ADMINROOT{authGuard +<br/>adminGuard}
    ADMINROOT --> ADM[Admin tree /admin:<br/>approvals, members, events,<br/>news, gallery]
    ADMINROOT --> SUPER{+ superAdminGuard}
    SUPER --> SADM[SuperAdmin pages:<br/>ledger, payment config,<br/>roles, audit]
```

### Table 6.5 — Quality-attribute scenario to architectural tactic mapping

| Scenario | Tactic |
| --- | --- |
| QAS-01, directory latency | Index on status and archive flag; paged results |
| QAS-02, first page on a phone | Routes loaded on demand; compressed responses; image size limit |
| QAS-03, session invalidation | Security stamp checked between authentication and authorisation |
| QAS-04, no disclosure between members | Access rule on each endpoint, and ownership checked on the server |
| QAS-05, mail outage | Mail behind one interface; failed bulk messages recorded. No automatic retry, and any step that needs an emailed code waits for mail |
| QAS-06, cost of adding one field | Services registered by convention; one stylesheet; DTOs separate the contract from the schema |
| QAS-07, dependency rule broken | Project references (§6.3) and a layer test (§9.2) |
| QAS-08, audit of the voting rule | Business rules catalogue of §5.5, which names the method behind each rule |
| QAS-09, loss of the database | Schema, constitution and default settings are rebuilt from code; member data comes back from a dump taken by the backup script (§10.5) |
