# Chapter 6 — System Architecture and Design

Chapter 5 modelled what the system does. This chapter records how it is built to do it, and, because
§6.2 argues the point in earnest rather than as a formality, why it is built that way rather than one
of the alternatives a reviewer would reasonably ask about. The chapter ends, in §6.9, by
naming every design principle and pattern the codebase actually uses and giving each one a place a
reader can go and check.

## 6.1 Design Goals, Principles and Constraints

Four goals governed every decision in this chapter, ranked in the order they were actually traded off
against each other when they conflicted. The system must be operable by one volunteer with no on-call duty (NFR-M4). It must run at a cost the Association can sustain from subscription income (§10.6). It must meet the quality-attribute scenarios of §3.4, most of which are about correctness and auditability and not throughput. Only after those does speed matter, because a few hundred members do not stress a conventional web stack. Where a textbook recommendation would have improved a quality
attribute the Association does not need at the cost of one it does, the textbook recommendation lost;
§6.2 records the clearest instance of that trade.

## 6.2 Architectural Alternatives Considered and the Decision Taken


Four alternatives were assessed against the quality-attribute scenarios of §3.4 and the sustainability
constraint of §6.1: a conventional layered architecture without an explicit dependency rule, clean
architecture with the dependency rule enforced [1], a modular monolith with service-style internal
boundaries but a single deployable, and a microservices decomposition [17]. Full microservices was
rejected first and least controversially: Newman's own case for the style rests on independent
deployability and independent scaling paying for the operational cost of running several services
[17], and neither benefit applies to a single maintainer deploying to a single small container.
Fowler's advice to start monolithic and split later applies here in its strongest form, because there
is no team boundary to relieve by splitting [16]. A conventional layered architecture without a dependency rule was rejected next. The DI registration comment in §6.10 below shows why. The project once let an infrastructure detail, the runtime type of a pooled `DbContext`, leak into a place where it silently broke migrations in every environment. Layering that nothing enforces would have made that kind of defect ordinary.

Clean architecture was chosen over a modular monolith whose internal boundaries rest on convention alone. The dependency rule is enforced by project references, so a violation is a compile error and not a review finding. NFR-M1 asks for exactly the property a compiler can check: "no compile-time dependency shall point from an inner layer to an outer one." A convention can be broken by mistake. A project reference that does not exist cannot. The four assemblies of
§6.3, `GHCAA.Domain`, `GHCAA.Application`, `GHCAA.Infrastructure` and `GHCAA.API`, are the mechanism,
and §7.2 shows the reference graph that makes the rule enforceable rather than aspirational.

What this decision cost is stated rather than glossed. Clean architecture's ceremony, meaning an
interface in `GHCAA.Application` for every service implemented in `GHCAA.Infrastructure`, is
overhead when there is exactly one implementation and no plan for a second; §6.9.4 returns to this
as the clearest instance of a principle applied further than its payoff in this project actually
warrants.

## 6.3 Architectural Design — Clean Architecture

Dependencies point one way only, inward from the Infrastructure and API layers to Application and Domain.

### 6.3.1 Domain layer

`GHCAA.Domain` holds ninety-three entity sets, which extend the analysis model of §5.6, the forty-seven enumerations
of `Enums.cs`, and constants. The attributes and multiplicities the analysis model of Figure 3.3 left out are in the ER sub-models below. It references nothing else in the solution, which is the dependency rule's
starting point: if the domain depended on anything, the rule would already be broken at its centre.

### 6.3.2 Application layer

`GHCAA.Application` holds the service interfaces (sixty are declared, and the fifty-two
implementations in `GHCAA.Infrastructure/Services` are bound to them by the assembly-scanning
registration of §6.9.9) and the data transfer objects that cross the API boundary. It depends only on
`GHCAA.Domain`.

### 6.3.3 Infrastructure layer

`GHCAA.Infrastructure` holds the service implementations, the two EF Core provider shims described
in §6.5.4, the payment gateway adapters, and `ApplicationDbContext`. It depends on `GHCAA.Application`
and `GHCAA.Domain`, and is the only layer that depends on Entity Framework Core, on `HttpClient`, and
on the file system. The interface-to-implementation pairs across that boundary are where the dependency rule is kept or broken.

### 6.3.4 API layer

`GHCAA.API` holds the thirty-eight controllers of Table 6.3, the two SignalR hubs, and the middleware
pipeline of §6.4. It composes the other three layers at startup through `Program.cs` and the
`AddInfrastructure` extension method, and depends on all of them.

One implementation lives here rather than in Infrastructure, and the reason is worth stating because
it looks like a violation of §6.3.6 and is not. `IRealTimeService` is declared in the Application
layer, and the services that push notifications (member, financial, family and notification) depend
on that interface like any other. Its implementation, `RealTimeService`, needs `IHubContext<T>`, which
is an ASP.NET Core hosting type, so it sits in `GHCAA.API` beside the hubs it drives. The dependency
still points inwards: Infrastructure knows only the interface, and the arrow from the service
implementations to the hubs in Figure 6.1 is a call at run time, not a compile-time reference.

### 6.3.5 Presentation layers

Two independent clients consume the API and sit outside the solution's dependency graph. `GHCAA.Web` is an Angular 21 single-page application. It serves the public site, the member portal and the admin console from one codebase, with route guards separating the three. `GHCAA.Mobile` is a Flutter application that uses Riverpod for state and Dio for HTTP. It targets Android and iOS from one codebase. Neither client has a compile-time dependency on the API's implementation; both depend only
on its HTTP and SignalR contract.

### 6.3.6 The dependency rule and the mechanism that enforces it

The compiler enforces the rule through `.csproj` project references, not a linter or a convention. `GHCAA.Domain.csproj` references no other project in the solution. No `.csproj` in an inner layer references one in an outer layer. §7.2's dependency structure matrix shows that this holds for the delivered solution, not only for its intended design.

## 6.4 Component and Interface Design

Figure 6.8 draws the request path as a component diagram: a controller depends on a service
interface it does not implement, the concrete service is supplied by the DI container built in
§6.9.9, and the service depends on `ApplicationDbContext` as its persistence port. The middleware pipeline, drawn in Figure 6.9, is what a request crosses before it reaches a controller, and its order matters. `ExceptionMiddleware` wraps everything, so any unhandled exception below it reaches the client only as a JSON error. Rate limiting runs before authentication, so a flood of unauthenticated requests is rejected before any token is verified. `SecurityStampMiddleware` runs after authentication and before authorisation. That order makes BR-11 hold: a request must be authenticated before its security stamp can be checked, and the stamp must be checked before authorisation decides what the request may do.
`WwwRedirectMiddleware` sits just after `CorrelationIdMiddleware` and before `ExceptionMiddleware`. It
answers a request for `www.` plus the host of `AppSettings:ClientUrl` with a redirect to that origin,
a 301 for `GET` and `HEAD` and a 308 for other methods so that a `POST` stays a `POST`, and it does
nothing when `ClientUrl` is unset, is a loopback or IP address, or is itself a `www` host. Figure 6.9
leaves it out, as it leaves out the correlation-ID stage and CORS, to keep the checks that decide
access in view.

At the interface, the API resource model follows a `/api/[controller]` convention with sub-resources expressed as path
segments, for example `/api/events/{id}/register`. Errors are returned as JSON with a consistent
shape from `ExceptionMiddleware` rather than as provider stack traces, which is NFR-U4's requirement
enforced at the one place that can guarantee it for every unhandled case. Table 6.3 catalogues every
controller with its route and authorisation level; the full request and response shapes are in the
generated OpenAPI document.

## 6.5 Data Design

### 6.5.1 Conceptual, logical and physical progression

The conceptual model is Figure 3.3. The logical model is the ninety-three mapped entity sets that grew from §5.6. Eighty-one Fluent API configuration classes sit under `GHCAA.Infrastructure/Data/Configurations/`, which keeps persistence concerns out of the domain classes. Twelve entity sets have none and use EF Core's conventions alone. That is a gap and not a decision, and it is recorded as one. The physical model is whichever of the two schemas in §6.5.4 the running environment selects. Figures 6.2 to 6.7 draw that schema as six sub-models, being identity and
records, standing and money, events and participation, governance, election roll and nominations, and
voting and the count, each with its keys and cardinalities. They are split this way rather than drawn as one diagram because one diagram of
ninety-three tables cannot be printed at a size anyone can read; the content, communication and
configuration tables are in the generated schema documentation.

Figure 6.6 draws the election, its seats, the frozen voter roll, nominations and declared results.
Figure 6.7 draws the voting tables, and it keeps who voted apart from what was voted. `SeatVote` records
that a member voted for a seat and when. The choices go to `PendingBallot` in the same transaction,
sealed with the election's public key, with no member column and no time column. At the count the
sealed rows are opened with the returning officer's private key, shuffled, written to `Ballot` and
`BallotVote` under random GUID keys, and deleted. No key joins a `SeatVote` row to a `Ballot` row, and
`BallotReceipt` gives the voter a tracking code that is not linked to the ballot either.
`ElectionAuditEntry` chains each entry to the hash of the one before it. The appointment and approval
tables, which hold the officials and the two-person sign-off on each phase change, are left out of
both figures to keep each to one page. §8.8, on governance integrity, sets this design against the
attributable `PollVote` used for member polls. The design is checked by the test suite; it has not yet
been used in a live election.

### 6.5.2 Normalisation and its deliberate exceptions

Most of the schema sits at third normal form: an `EventRegistration` row does not repeat event
attributes, a `PaymentHistory` row does not repeat member attributes. Two exceptions were made
deliberately rather than found by accident. `OrganizationConfig` stores its whole configuration document as one JSON column, `ConfigJson`, and not as a table of key-value rows. The configuration schema, given in full in `docs/CONFIG_DRIVEN_FRAMEWORK.md`, changes shape as features are added. A key-value table would need a migration for every new setting, and a JSON column needs none. The cost is that the DTO layer enforces the schema inside that column, not the database. `NewsPost` merges news articles and official notices into one table, told apart by a `PostType` column. The two kinds share every other attribute. They differ only in who may create them, and that is the business rule BR-03, which the controller already enforces and not the schema.

The constitution invariant of DC-16, that exactly one row of `Constitutions` has `IsActive = true`,
is not a database constraint at all; it is a procedural invariant maintained by
`ConstitutionSeeder.SyncAsync`. A partial unique index, in providers that support one, would enforce
it at the database rather than relying on the seeder's discipline, and its absence is recorded here
as a real gap rather than implied to be intentional hardening.

### 6.5.3 Indexing strategy

Every unique business constraint stated as a non-functional requirement is enforced by a database
index, not only by application-level validation, which is what NFR-S4 explicitly demands for national
identity number, mobile number and email address. `MemberConfiguration` places a unique index on
`Email`, `NID` and `MobileNo` individually, plus a composite index on `(Status, IsArchived)` for the
query the administrative queue of FR-23 runs most often. `AmendmentVoteConfiguration` places a unique
composite index on `(ConstitutionId, MemberId)`, which is BR-02's one-vote rule enforced at the
database rather than only in `GovernanceService`; the same shape, a composite unique index preventing
a double insert, recurs in `EventRegistrationConfiguration` on `(EventId, MemberId)`,
`PollVoteConfiguration` on `(PollOptionId, MemberId)`, and `RefreshTokenConfiguration` on `TokenHash`.
`PaymentHistoryConfiguration` uniquely indexes both `TransactionId` and `GatewayPaymentId`, which is
the database-level half of BR-13's amount-matching rule: it cannot prevent a wrong amount, but it can
and does prevent the same gateway transaction being credited twice.

### 6.5.4 Multi-provider portability

`ApplicationDbContext` is abstract: two concrete subclasses, `PgSqlApplicationDbContext` and
`SqliteApplicationDbContext`, are pooled behind it, selected at startup by a `DatabaseProvider`
configuration value read in `GHCAA.Infrastructure.DependencyInjection`. Production runs PostgreSQL,
the only provider with a migration tree; the test suite runs against the SQLite provider for a
migration-free bootstrap path, and against EF Core's in-memory provider for unit-level service tests.
A third subclass, `MySqlApplicationDbContext`, existed earlier and was removed once an audit found it
advertised support it never had; see ADR-02 and `docs/adr/0006-drop-mysql-provider.md`.
The cost of this portability is recorded in the source itself: the migrations assembly must be told
which provider-specific shim type a migration is attributed to, and the DI registration comment
explains, in the maintainer's own words, why pooling the base `ApplicationDbContext` type rather
than the shim silently broke migration detection on every environment until it was found. That
comment is treated in this dissertation as primary evidence, not paraphrased away, because it is a
more honest record of the cost than a tidy retrospective claim would be.

### 6.5.5 Data dictionary

Table 6.2 gives a representative slice of the ninety-three mapped entities; the full dictionary is
generated from the schema and delivered beside this dissertation.

### 6.5.6 Seeding and runtime data-synchronisation strategy

Schema and reference data are handled by two mechanisms at boot.

Schema first. `Database.EnsureCreated()` builds a schema on an empty database and does nothing on a non-empty one. Preprod was built that way, so it had no migration history and every later migration was silently skipped. This surfaced on 27 August 2026 as HTTP 500 from two endpoints whose columns had never been created. Schema management is now `MigrationBootstrapper.EnsureMigratedAsync`, called before anything else touches the database. The migration history was squashed on 8 September 2026 into one baseline, rehearsed against a mirror of production, with a manual history insert so existing databases do not re-run it. Where the database reports that an object already exists, the migration is marked applied without being re-run, and any other failure aborts the boot. Where a migration is recorded as applied but its column or table is absent, the history row is dropped so the next run applies it.

Reference data second, because a migration is the wrong tool for content that is revised. `ConstitutionSeeder.SyncAsync` runs at every boot. It inserts a version it has not seen, refreshes one whose text changed, and supersedes without deleting one a newer version replaced, so an old production database still receives an amendment shipped today.

`LoadSeed<T>` carries a separate risk: the JSON deserialiser silently drops any key that matches no property. A stale `Category` key left several thousand seeded records on the wrong enum value across three seed files. A reflection-based test, `SeedDataIntegrityTests`, now checks that every key matches a property and that every `*Path` or `*Url` value holds at least one alphanumeric character, which catches a placeholder such as `"..."`.

## 6.6 Security Architecture

Summarised here as a design view; the threat model, control mapping and residual risk are Chapter 8's
subject. Four mechanisms are structural decisions and not local checks. The first is `SecurityStampMiddleware`, which makes a credential or role change take effect within one request and not at token expiry. The second is the query-string token allowance in the middleware pipeline. It exists only so a file download can authenticate without a custom header, and in the pipeline order of Figure 6.9 it runs before the ordinary authentication step and does not replace it. The third is the payment-gateway posture of §8.7, under which the platform never stores a payment credential of its own. The fourth is step-up authentication. Destructive, financial and identity-changing admin actions re-verify an already signed-in Admin or SuperAdmin by email OTP before they reach one of five gated endpoints. The verification result is carried as a claim on the JWT and not as server-side session state, because the API has no session store. The access token is refreshed every hour. At each refresh the API checks the outgoing token's signature and issuer before it trusts the step-up claim forward. It does not run the OTP challenge again. The grace
period since last verification was originally set to 30 days for admin usability, but a security
review found this let the claim ride along on every hourly refresh for the full window, so a stolen
or left-open session almost always already carried a valid one; defeating the control's own stated
purpose. It was reduced to 30 minutes, the usability trade-off now resting on the claim surviving
several refreshes within one working session rather than on a long calendar window.

A fifth mechanism belongs alongside these for the same reason: which scheme a request arrived over is
not a property Kestrel can observe directly once TLS is terminated at the hosting platform's edge and
the request is forwarded to the container over plain HTTP. `ForwardedHeadersOptions`, registered as
the first middleware in the pipeline (ahead of exception handling, CORS and everything else) trusts
the edge's `X-Forwarded-Proto` header so that `HttpContext.Request.IsHttps` reports correctly for
every later stage: the HSTS header, the HTTPS redirect, and any authorization decision that might
otherwise assume an unencrypted request. Placing this ahead of `UseHsts()`/`UseHttpsRedirection()`
rather than treating it as an unrelated Dockerfile or platform concern is the structural point; three
independent controls share one upstream dependency, and only one of them names it.

## 6.7 Web and Mobile User-Interface Design

### 6.7.1 Design principles and information architecture

The public site, the member portal and the admin console are three route trees within one Angular
application, separated by `PublicLayoutComponent`, `PortalLayoutComponent` and
`AdminLayoutComponent` and by the `authGuard` and `adminGuard`/`superAdminGuard` route guards listed
in Table 6.3's companion, the route map of Figure 6.10. A visitor never crosses from the public tree
into a guarded one without authenticating, and the admin tree is itself split by guard between
`Admin` and `SuperAdmin`, matching the role distinction §6.6 sets out.

### 6.7.2 Design-token system, theming and the single-stylesheet decision

Presentation is governed by one stylesheet, `GHCAA.Web/src/styles.scss`, running to 3,363 lines on 7 September 2026. The site keeps one stylesheet and not one per component, for a reason that comes from having one maintainer. A shared design-token set for colour, spacing and type is resolved once and used everywhere. It lets one person change a brand colour in one place and see it apply to three route trees, without hunting through the eighty components that declare one. §6.9.19 records what this decision cost as well as what it bought.

### 6.7.3 Shared control library and the duplication it eliminates, and where it does not yet

Some presentation is genuinely shared: `PaginationComponent`, `ToastComponent`, `FooterComponent`
and similar are each written once under `src/app/common/` and used from every route tree that needs
them. Member-specific record editing is not yet shared to the same degree, and this is recorded
honestly rather than smoothed over. `docs/SHARED_PROFILE_COMPONENTS.md` is a design document,
explicitly marked "design only, not implemented", written because the member-facing profile page and
the admin member-detail modal render the same `Member` fields, being academic history, professional
history, EC history, emergency contact and address, through two independent templates that had
already drifted apart in section order and labelling by the time the document was written. The
proposed remedy is a set of presentational sub-components, `AcademicHistoryEditor`,
`ProfessionalHistoryEditor`, `EcHistoryView`, `EmergencyContactForm` and `AddressForm`, each taking
the relevant model slice as input and emitting change events rather than making its own HTTP calls.
As of this writing that extraction has not been built, and the two templates still drift
independently; it is listed here as an identified but unresolved duplication rather than as a
completed piece of design, and §13.4.2 carries it forward as a named item of technical debt.

### 6.7.4 Responsive design and accessibility strategy

Accessibility is targeted at WCAG 2.1 level AA per NFR-U1, verified by the audit reported in §9.10
rather than asserted here. Responsive layout follows Marcotte's approach of a fluid grid over fixed
breakpoints [32], necessary because NFR-P3 and the assumption of §1.7 both treat a mobile browser,
not a desktop one, as the primary surface for a member.

### 6.7.5 Web application design pyramid

Read against Pressman and Maxim's design pyramid [44], the site maps as follows. Interface design is the guarded, separate route trees of §6.7.1. Aesthetic design is the token system of §6.7.2. Content design is the admin-editable `SiteContent` blocks of the public-content data flow in §5.2.3, which let an officer change wording without a deployment (FR-45). Navigation design is the route map of Figure 6.10. Architecture design is Figure 6.1. Component design is the shared control library of §6.7.3, with the gap just recorded.

On mobile, the Flutter client mirrors the web client's feature set (FR-48) rather than offering a reduced one,
using `Dio` for HTTP against the same API and `flutter_riverpod` for state. Two concerns are specific to the mobile platform. The identity card is drawn from data cached at first sign-in, so it stays visible without a network at the venue where it is shown (FR-49). Payment evidence images are compressed on the device before upload, to the limit in NFR-P4, because the upload is the costly step on the connections §1.7 assumes.

## 6.8 Configuration-Driven Design

Feature flags and organisation identity are design elements, not afterthoughts, because §1.7's
delimitation to one association does not mean the code should hardcode that association's name.
`OrganizationConfig.ConfigJson`, read through `IOrgConfigService` with a ten-minute in-memory cache
and a fallback chain of cache, then database, then a built-in default so that a missing
configuration row cannot crash the application, holds branding, contact details, currency, feature
toggles such as `enableForum` and `enableMentorship`, and workflow settings such as the membership
approval mode. `GET /api/config` is public and `PUT /api/config` is SuperAdmin-only, which is the
interface design principle of §6.4 applied to configuration itself. One field group is a deliberate
exception to the "database wins" rule. `Localization`, the UI copy strings such as the per-locale
tagline, is overlaid from the built-in defaults on every read, whatever the stored config row holds.
No admin screen edits it, so a stored row only carries it forward by accident: `UpdateConfigAsync`
round-trips the whole DTO on any Branding or Workflow save. Trusting that stale copy would mean a
text fix in the source never reaching production, which is what happened on 2026-08-31, when a
corrected Bengali tagline kept serving the pre-fix value from an old row. At the time of writing the
Angular and Flutter clients' consumption of this configuration is only partially complete, which
`docs/CONFIG_DRIVEN_FRAMEWORK.md` itself records as Phase 2 and Phase 3, "TODO"; §13.4.2 carries the
remaining wiring forward.

## 6.9 Design Principles and Patterns

### 6.9.1 Separation of concerns and the layer boundary

The four-assembly split of §6.3 enforces this. No controller holds a query and no domain class makes an HTTP call.

### 6.9.2 Dependency inversion

The domain depends on nothing, and `GHCAA.Application` defines the interfaces that `GHCAA.Infrastructure` implements, as the reference graph of §6.3.6 enforces.

### 6.9.3 Single responsibility

Services follow the subsystem boundaries of §3.5. Raising a due and posting an append-only ledger entry are separate services, because BR-07 depends on that split. §9.12.3 measures cohesion.

### 6.9.4 Open/closed

A new payment gateway is added by implementing `IPaymentGatewayService` and registering it with the factory, without touching an existing gateway. File storage has one implementation, so its openness to a cloud adapter is structural and not yet demonstrated.

### 6.9.5 Liskov substitution and interface segregation

The four payment gateways are substitutable through the factory without the caller testing which one it holds. File storage and upload metadata sit behind separate interfaces, so no caller depends on methods it does not use.

### 6.9.6 Information hiding and encapsulation

No controller queries the database context directly. Eight did until 2026-09-06; each was moved behind an Application-layer interface, and the rule now holds without exception.

### 6.9.7 Coupling and cohesion

§9.12.3 measures coupling and cohesion and plots the result against the main sequence.

### 6.9.8 Elimination of duplication

The single stylesheet of §6.7.2 and the assembly-scanning registration of §6.9.9 remove recurring duplication. The shared member-record editors of §6.7.3 are the known remaining case.

### 6.9.9 Convention over configuration

`AddInfrastructure` scans for service classes and registers each under its Application interface, so a conforming service needs no line in `Program.cs`. Nine non-conforming services are registered by hand.

### 6.9.10 Principle of least astonishment

The membership number `GHC-[Year]-[Serial]`, the `/api/[controller]` route shape and the uniform error envelope let a reader or client developer guess the next item correctly.

### 6.9.11 GRASP

`Member` computes its own standing (information expert). `MemberService` creates the history row beside the status change (creator). Controllers only delegate. `PaymentGatewayFactory` exists only to keep gateway selection out of controllers (pure fabrication).

### 6.9.12 Principles deliberately traded away

Four principles were traded away on purpose: no second file-storage adapter until one is needed (§6.9.4); a modular monolith in place of microservices, for operation by one person (§6.2); DTOs at every API boundary even where they copy a domain class, to keep the wire contract apart from the persistence model (NFR-C3).

### 6.9.13 Creational patterns

Table 6.4 lists the patterns applied and the alternative rejected for each.

**Factory.** `PaymentGatewayFactory` resolves a gateway by key, so callers never name a concrete type. A switch statement in the controller was the first shape and was replaced when a second gateway made the duplication visible.

**Singleton.** The container's lifetimes replace a hand-written Singleton, as for the configuration cache.

### 6.9.14 Structural patterns

**Adapter.** Each gateway class adapts a foreign payment API to the single `IPaymentGatewayService` contract, so the callback controller is written once.

**Facade.** The service layer fronts the database context, so a controller never composes a query itself.

**Decorator.** The middleware pipeline of Figure 6.9 is ASP.NET Core's own decorator chain.

**Proxy.** The ten-minute cache in `OrgConfigService` stands in front of a configuration read.

### 6.9.15 Behavioural patterns

**Strategy.** The gateways are interchangeable strategies, and the database provider is chosen once at startup in the same way.

**Observer.** SignalR group push, and Angular signals on the client.

**Chain of Responsibility.** The middleware pipeline of §6.4.

**Command.** Each controller action binds a typed DTO and dispatches to one handler. An explicit command hierarchy was judged needless ceremony at this size.

### 6.9.16 Enterprise application patterns

**Repository** is applied to one case only, `IFileUploadRepository`. **Unit of Work** is `DbContext.SaveChangesAsync`, one transaction per call. **Service Layer** is applied throughout. **Data Transfer Object** is used at every controller boundary (§6.9.12). The **Domain Model** is anaemic in Fowler's sense [2], as §5.3.1 noted. EF Core's change tracker serves as the **Identity Map**.

### 6.9.17 Architectural patterns

Layered clean architecture (§6.3), dependency injection, MVC on the API, a smart and presentational split on Angular, publish–subscribe for SignalR, and the API as the single boundary for both clients.

### 6.9.18 Angular and Flutter presentation patterns

Angular components split informally into smart and presentational ones. Reactive state uses signals on the web and Riverpod on mobile. `authGuard` and its admin companions are the guard pattern, and an HTTP interceptor attaches the bearer token and runs the refresh flow of Figure 5.7 on a 401.

### 6.9.19 Anti-patterns identified and remediated during development

Table 6.6 records each one as symptom, diagnosis and what was done. One is remediated, one is designed
against but not yet built, and one is accepted as it stands with the reason given.

**God service, avoided by decomposition rather than discovered as a defect.** Splitting
`FinancialService` from `FinancialLedgerService` (PROJECT_MAP.md records both as separate
registrations) kept the finance service from growing into one that owned both a business workflow
and its append-only record of consequence.

**Anaemic domain drift, noticed and knowingly not corrected.** §5.3.1 and §6.9.16 both record this:
correcting it would have moved authorisation logic out of the service layer where every access-control
test of §9.7 currently finds it uniformly.

**Raw-control styling leak, partially remediated.** The shared control library of §6.7.3 remediates
this for cross-cutting UI elements; the member-record duplication in the same section is the instance
where the anti-pattern is named, designed against, and still present in the shipped code.

## 6.10 Architecture Decision Records and Design Verification

Table 6.1 indexes the six decisions this chapter treats as architectural, meaning that reversing one
would change the shape of the system rather than the contents of a file.

### Table 6.1 — ADR index

| ADR | Decision | Context | Consequence |
| --- | --- | --- | --- |
| ADR-01 | Adopt clean architecture with a compiler-enforced dependency rule | §6.2: layering by convention had already once failed silently | NFR-M1 becomes checkable; four-assembly ceremony for a single-maintainer project |
| ADR-02 | Pool provider-specific `ApplicationDbContext` shim types, not the base type | EF's `IMigrationsAssembly` matches migrations to the pooled context's exact runtime type; pooling the base type made `GetMigrations()` return zero migrations on every provider, so the self-healing boot logic was a silent no-op everywhere | Migrations apply correctly on boot on PostgreSQL, the only provider with a migration tree; the MySQL shim was removed once an audit found it advertised support it never had (`docs/adr/0006-drop-mysql-provider.md`), and SQLite is kept only for a migration-free test-bootstrap path outside this boot logic |
| ADR-03 | Never write live constitution publication through `HasData` | Seed data expressed as `HasData` reaches a populated database only through a migration, which pins revisable text to whichever migration carried it; the `EnsureCreated()`-built preprod database never received it at all | `ConstitutionSeeder.SyncAsync` runs at every boot; schema is handled separately by `MigrationBootstrapper` |
| ADR-04 | Keep the manual payment path primary and leave gateway integration optional | §3.2, §8.7: the Association holds no merchant account and no gateway credentials | Permanent officer verification workload, quantified in §12.4, in exchange for holding no payment credential |
| ADR-05 | Merge news and notices into one table discriminated by `PostType` | §6.5.2: identical shape apart from authorship rule | BR-03 enforced at the controller rather than by two schemas |
| ADR-06 | Defer a second `IFileStorageService` implementation | §6.9.4: no second storage requirement exists yet | Interface segregation is structural, not yet demonstrated |

Table 6.5 checks the architecture against the utility tree of Figure 3.5. It maps each quality-attribute scenario to the tactic that meets it. QAS-01's directory latency maps to indexed queries (§6.5.3) and the cache in front of configuration reads (§6.8). QAS-03's session invalidation maps to `SecurityStampMiddleware`. QAS-06's maintainability scenario maps to the dependency rule and the risk-weighted coverage of §9.12.5. QAS-08's auditability scenario maps to the business rules catalogue of §5.5, which is as much an architecture artefact as a requirements one. Nothing
in this verification is new measurement; it is a cross-check that the design of this chapter actually
answers the scenarios Chapter 3 set, which Chapter 9 then measures.

## 6.11 Summary

Clean architecture was chosen over a modular monolith and over microservices for a reason specific
to this project, a compiler-enforced rule where a convention had already failed once, not as a
default best practice. The four layers, three persistence providers, four payment-gateway adapters
and one configuration document give the system the substitutability §6.9.4 and §6.9.5 claim, in
the one case that has actually been exercised and honestly not yet in the other. The pattern catalogue
of §6.9 and the principle evidence of §6.9 are written so that a claim in this chapter can be
checked against a file, not only against this chapter's own prose. Chapter 7 now reports how this
design was actually built.

---

## Figures and Tables

### Figure 6.1 — High-level architecture diagram {landscape}

```mermaid
flowchart TB
    subgraph Clients
      direction TB
      WEB[Angular 21 Web<br/>public + portal + admin]
      MOB[Flutter Mobile<br/>Android + iOS]
    end
    subgraph API_L["GHCAA.API"]
      direction TB
      MW[Middleware pipeline]
      CTRL[48 Controllers]
      HUB[2 SignalR hubs]
    end
    subgraph APP_L["GHCAA.Application"]
      IFACE[60 service interfaces + DTOs]
    end
    subgraph INF_L["GHCAA.Infrastructure"]
      direction TB
      SVC[Service implementations]
      GW[4 payment gateway adapters]
      DBC[2 DbContext provider shims]
    end
    subgraph DOM_L["GHCAA.Domain"]
      ENT[93 entity sets, 48 enums]
    end
    subgraph STORE["Storage"]
      direction TB
      DB[(PostgreSQL;<br/>SQLite - tests only)]
      FS[(wwwroot/uploads)]
      EXT[bKash / Nagad /<br/>SSLCommerz / DGePay]
    end
    WEB -->|HTTPS + JWT| MW
    MOB -->|HTTPS + JWT| MW
    WEB -.->|WebSocket| HUB
    MOB -.->|WebSocket| HUB
    MW --> CTRL --> IFACE
    SVC --> IFACE
    SVC --> ENT
    SVC --> DBC --> DB
    SVC --> FS
    GW --> EXT
    SVC --> GW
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
        string Institution
    }
    PROFESSIONAL_RECORD {
        int Id PK
        int MemberId FK
        string Employer
    }
    MEMBER ||--o| USER : "signs in as"
    MEMBER ||--o{ ACADEMIC_RECORD : "has"
    MEMBER ||--o{ PROFESSIONAL_RECORD : "has"
```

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
        string Position
    }
    CONSTITUTION ||--o{ AMENDMENT_VOTE : "receives"
    MEMBER ||--o{ AMENDMENT_VOTE : "casts"
    EC_PERIOD ||--o{ EC_MEMBER : "seats"
    MEMBER ||--o{ EC_MEMBER : "may hold"
```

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
        bool IsElected
    }
    ELECTION_AUDIT_ENTRY {
        int Id PK
        int ElectionId FK
        string PrevHash
        string Hash
    }
    ELECTION ||--o{ ELECTION_SEAT : "offers"
    ELECTION ||--o{ VOTER_ROLL : "freezes"
    MEMBER ||--o{ VOTER_ROLL : "listed in"
    ELECTION_SEAT ||--o{ NOMINATION : "receives"
    MEMBER ||--o{ NOMINATION : "stands or backs"
    ELECTION ||--o{ ELECTION_RESULT : "declares"
    ELECTION ||--o{ ELECTION_AUDIT_ENTRY : "logs"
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
```

### Figure 6.9 — Middleware pipeline diagram

```mermaid
flowchart TB
    subgraph R1[" "]
      direction LR
      R([Request]) --> M1[ExceptionMiddleware] --> M2[SecurityHeadersMiddleware] --> M3[AuditLogMiddleware]
    end
    subgraph R2[" "]
      direction LR
      M4[RateLimiter: named, global] --> M5[WebSockets] --> M6[StaticFiles] --> M7[QueryStringTokenMiddleware]
    end
    subgraph R3[" "]
      direction LR
      M8[Authentication, JWT] --> M9[SecurityStampMiddleware] --> M10[Authorization] --> M11[Controllers / Hubs]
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
    ROOT --> PORTAL{authGuard}
    PORTAL --> MEM[Member tree:<br/>dashboard, profile, payments,<br/>id-card, messages, assistant]
    ROOT --> ADMINROOT{authGuard + adminGuard}
    ADMINROOT --> ADM[Admin tree:<br/>approvals, members, events,<br/>news, gallery, comm, themes]
    ADMINROOT --> SUPER{+ superAdminGuard}
    SUPER --> SADM[SuperAdmin tree:<br/>ledger, fee config,<br/>payment config, roles, audit]
```

### Table 6.2 — Data dictionary (representative slice; the full dictionary is generated from the schema)

| Table | Column | Type | Constraint | Description |
| --- | --- | --- | --- | --- |
| Members | Email | string | Unique index | Login identifier alongside membership number |
| Members | NID | string | Unique index | National identity number, 10/13/17 digits |
| Members | MobileNo | string | Unique index | 11-digit mobile number |
| Members | Status | MembershipStatus enum | Composite index with IsArchived | Drives the state machine of Figure 5.5 |
| AmendmentVotes | (ConstitutionId, MemberId) | composite | Unique index | Enforces BR-02, one vote per member per version |
| EventRegistrations | (EventId, MemberId) | composite | Unique index | Prevents duplicate registration |
| PaymentHistories | TransactionId | string | Unique index | Prevents duplicate crediting of one declared payment |
| PaymentHistories | GatewayPaymentId | string | Unique index | Prevents duplicate crediting of one gateway callback |
| RefreshTokens | TokenHash | string(64) | Unique index | SHA-256 hash; plaintext token never persisted |
| OrganizationConfigs | ConfigJson | text/JSONB | — | Whole configuration document, §6.5.2 |
| Constitutions | IsActive | bool | Not database-enforced | Exactly-one invariant maintained procedurally, §6.5.2 |

### Table 6.3 — API endpoint catalogue (by controller; the full catalogue is the generated OpenAPI document)

| Controller | Route | Authorisation | Notes |
| --- | --- | --- | --- |
| AuthController | /api/auth | Public | Login, social login |
| RegistrationController | /api/registration | Public, rate-limited | Registration wizard, OTP |
| MemberImportController | /api/admin/members/import | SuperAdmin | Bulk import |
| EventsController | /api/events | Public read, Auth register, Admin manage | Capacity and waitlist logic |
| FinancialLedgerController | /api/ledger and /api/financial/ledger | SuperAdmin | Append-only ledger; the controller carries both route attributes, with no comment recording why |
| GatewaysController | /api/gateways | Auth + public webhook | Callback verification |
| PaymentConfigController | /api/payment-config | SuperAdmin write, Auth read | Depends on `IPaymentConfigService` (2026-09-06; was `ApplicationDbContext` directly) |
| GovernanceController | /api/governance | Public read, Admin write | Constitution, EC record |
| AdminGovernanceController | /api/admin/governance | Admin | Committee and amendment administration |
| HealthController | /healthz | Public | Depends on `IDatabaseHealthService` (2026-09-06; was `ApplicationDbContext` directly) |

### Table 6.4 — Design pattern catalogue (selected entries; full catalogue is §6.9 in full)

| Pattern | Category | Problem and forces | Participants here | Alternative rejected |
| --- | --- | --- | --- | --- |
| Factory | Creational | Growing set of interchangeable gateways; callers must not name a concrete type | PaymentGatewayFactory, IPaymentGatewayService | Switch statement in the controller |
| Strategy | Behavioural | Same operation, several incompatible implementations | The four gateway classes; the three DbContext shims | A single class with provider-conditional branches |
| Repository | Enterprise | Isolate persistence detail from a caller | IFileUploadRepository only | Uniform repository per entity, rejected as unneeded ceremony given EF Core's own abstraction |

### Table 6.5 — Quality-attribute scenario to architectural tactic mapping

| Scenario | Tactic |
| --- | --- |
| QAS-01 (directory latency) | Composite database index; ten-minute configuration cache keeps unrelated reads off the hot path |
| QAS-03 (session invalidation) | SecurityStampMiddleware, positioned after authentication and before authorisation |
| QAS-06 (maintainability, one field end to end) | Convention-based DI registration; single stylesheet; DTOs isolate the wire contract from schema change |
| QAS-07 (dependency-rule violation caught at build) | Project-reference enforcement of the dependency rule, §6.3.6 |
| QAS-08 (auditability of the vote-eligibility rule) | Business rules catalogue, §5.5, naming the exact method for every constitutional rule |

### Table 6.6 — Anti-patterns detected and remediated

| Symptom | Diagnosis | Refactoring applied | Status |
| --- | --- | --- | --- |
| A service accreting both workflow and ledger-posting responsibility | God service | FinancialService split from FinancialLedgerService | Remediated |
| Two independent templates rendering the same member fields, drifting in order and labelling | Duplication across presentation layer | AcademicHistoryEditor, EcHistoryView and related sub-components designed | Designed, not yet built (§6.7.3) |
| Business state and behaviour split across entity and service | Anaemic domain model | Not corrected; kept for uniform authorisation, §6.9.16 | Accepted, not remediated |
