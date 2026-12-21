# PART III — CONSTRUCTION AND VALIDATION

# Chapter 7 — Implementation

**What this chapter owns.** How the artefact was built: the mechanisms that were difficult, the
alternatives weighed while writing them, and what the code does that the design did not anticipate.

**What it must not repeat.** Why the architecture is shaped this way, which is Chapter 6. Threats and
controls, which are Chapter 8. How anything was tested, which is Chapter 9. Any measured result,
which is Chapter 12. No section here is a walk through the source tree, and no listing appears unless
the surrounding argument fails without it.

Unless a paragraph says otherwise, the counts in this chapter were taken against the working tree at
commit `4c0f733f` on 16 September 2026, with the commands named beside each figure.

## 7.1 Development Environment, Toolchain and Reproducibility

The backend targets `net9` (`dotnet --version` reports SDK 9.0.310) with nullable reference types
turned on in `GHCAA.Domain`, `GHCAA.Application` and `GHCAA.Infrastructure` (`<Nullable>enable</Nullable>`
in each `.csproj`). No `global.json` pins that SDK version to the solution, so a contributor with a
newer .NET 9 patch installed builds against whatever is on their machine rather than a version the
repository states explicitly, a reproducibility gap that costs nothing today because only one
developer has built this solution, but would need closing before a second one does.

The web client is Angular 21.2.22 with TypeScript 5.9.2 (`GHCAA.Web/package.json`). Its `npm run build`
script is a chain rather than a single compiler invocation: `sync:docs`, `gen:org-config`,
`gen:site-content`, `apply-brand`, `type-check`, then `ng build`, in that order. The middle three steps
generate files `ng build` then reads as ordinary source (`apply-brand` is the institution-profile
rewrite described in §7.14) so a build run without `npm run build` (an `ng build` invoked directly, say)
silently skips them and builds against whatever those generators last produced. There is no ESLint
configuration in the project (`package.json` carries no `lint` script and no `eslint` dependency); the
only static check the build chain runs is `type-check`, the TypeScript compiler in no-emit mode, so a
style or dead-code problem that type-checks cleanly reaches `ng build` unflagged.

The mobile client targets Dart SDK `>=3.3.0 <4.0.0` (`GHCAA.Mobile/pubspec.yaml`) and is linted through
`analysis_options.yaml`, which includes `package:flutter_lints/flutter.yaml` rather than a custom rule
set.

Continuous integration runs from four GitHub Actions workflows in `.github/workflows/`. `ghcaa-ci-standard.yml` runs on pushes and pull requests against `dev`, `main` and `master`. `ghcaa-ci-preprod.yml` runs on the same events against `preprod`. `mobile_deployment.yml` builds the Flutter app and store artefacts. `neon_workflow.yml` creates and removes a Neon Postgres branch for each pull request, so PR builds do not share one database.

## 7.2 Solution and Module Structure

The solution (`GHCAA.sln`) has nine projects, not only the classic four layers. `GHCAA.Domain`, `GHCAA.Application`, `GHCAA.Infrastructure` and `GHCAA.API` make up the layered backend of Chapter 6. `GHCAA.Export` and `GHCAA.Tools` sit beside them as small projects with one purpose each. `GHCAA.Export` is one file (121 lines) and `GHCAA.Tools` is three (107 lines). Each stays separate because it shares no reason to change with the layer it would otherwise join. `GHCAA.Web` (Angular) and `GHCAA.Mobile` (Flutter) are the two clients, and `GHCAA.Tests` holds the
backend test suite; the clients carry their own test trees under their own roots rather than in
`GHCAA.Tests`.

Table 7.1 gives file and line counts by project (`.cs` files only for the backend projects, counted
with `find` and `wc -l`, excluding `bin/` and `obj/`):

### Table 7.1 — Size metrics by layer: files and lines of code

| Project | Files | Lines |
|---|---|---|
| GHCAA.Domain | 52 | 1,700 |
| GHCAA.Application | 96 | 2,924 |
| GHCAA.Infrastructure (excluding EF migrations) | 105 | 14,488 |
| GHCAA.Infrastructure — EF migrations (`Data/Migrations`) | 3 | 157,079 |
| GHCAA.API | 73 | 6,917 |
| GHCAA.Export | 1 | 121 |
| GHCAA.Tools | 3 | 107 |
| GHCAA.Tests | 87 | 15,723 |
| GHCAA.Web (`src/**/*.ts`) | 268 | 26,601 |
| GHCAA.Mobile (`lib/**/*.dart`) | 126 | 25,159 |

The migrations row is split out because it is not hand-written code: `20260907193705_InitialBaseline.cs`,
its `.Designer.cs` and `ApplicationDbContextModelSnapshot.cs` together account for 157,079 of
`GHCAA.Infrastructure`'s 171,567 lines, all of it EF Core's generated model-building code for the single
squashed baseline migration referenced in §5.6 and §6.3.2. Reading the project's size from the combined
figure without separating that row would overstate the hand-written backend by an order of magnitude.

## 7.3 Coding Standards, Conventions and Static Enforcement

Static enforcement differs by layer rather than following one house rule uniformly. The backend project files turn on `<Nullable>enable</Nullable>` in `GHCAA.Domain`, `GHCAA.Application` and `GHCAA.Infrastructure`. That turns a null-reference mistake into a compiler warning and not a runtime `NullReferenceException`. None of the four backend projects sets `TreatWarningsAsErrors` or uses a general-purpose Roslyn analyzer package. The only analyzer in the solution is `NUnit.Analyzers` in `GHCAA.Tests.csproj`, and it checks test-writing mistakes, such as a missing `await` on an assertion, not production code. A
warning can therefore be introduced and merged without failing a build.

`GHCAA.Web/.editorconfig` sets formatting conventions (two-space indent, UTF-8, single quotes in
TypeScript) that editors and `ng build`'s formatter honour, but nothing in CI runs a linter against them;
the enforcement that does exist for the web client is the `type-check` step described in §7.1, which
catches a type error, not a style one. `GHCAA.Mobile/analysis_options.yaml` is the one place a rule set
is actually enforced at build time, through `flutter analyze` against `package:flutter_lints/flutter.yaml`,
with no project-specific rule added on top of that default set at the time of writing.

## 7.4 Implementation of the Domain and Persistence Layers

`ApplicationDbContext` declares 72 `public DbSet<...>` properties (`grep -c "public DbSet<" GHCAA.Infrastructure/Data/ApplicationDbContext.cs`),
71 of them domain models and the 72nd `DataProtectionKeys`, a framework table `docs/adr/0007-data-protection-keys-in-database.md`
records adding so that ASP.NET Core's data-protection keys survive a Render redeploy rather than being
regenerated, and, before that fix, silently invalidating every session and every value the application
had encrypted with the previous key. The schema's migration history is a single file: the prior 31-migration
history was squashed into `20260907193705_InitialBaseline.cs` on 8 September 2026, discussed in §7.12 as
the change that closed the build-time-out problem the old history had started causing.

Persistence is EF Core against PostgreSQL in production and SQLite in the test and local-development
path, a split Chapter 6 sets out the reasoning for. The domain layer (`GHCAA.Domain`, 52 files, 1,700 lines) has no EF Core reference. Entities are plain classes. Every EF-specific concern lives in `GHCAA.Infrastructure`: fluent configuration, converters such as the ISO-8601 `DateTime` converter that §5.3 and §6.4 describe, and the `IsActive` global query filter on `AlumniEvent`. A domain type can therefore be read without reading how it is stored.

## 7.5 Implementation of the Application and Business Services

`GHCAA.Application` defines the interfaces the API layer depends on and `GHCAA.Infrastructure` implements them, the direction Chapter 6 states as a rule. A count on the tree finds 45 service interfaces and 42 matching implementations, close enough to confirm the interface-per-service convention without claiming an exact mapping.

Two conventions recur. A method that performs more than one write opens its own transaction, because one business operation may span several saves that must succeed or fail together (§7.13). A service that calls an external system, such as mail, the real-time hub or a payment provider, does so through its own interface, which let the fix in §7.13 move those calls out of the transaction.

`CommunicationService` resolves a template, fills in member and organisation values, picks the channel and writes one log row per attempted delivery, recording the recipient, channel, scope, status and time. A missing number or a provider refusal is logged as unavailable and an exception as failed. The member history query takes the member from the caller's authenticated claims, so a client cannot ask for another member's history.

The election workflow is a persisted service that enforces phase changes, a frozen voter roll, officer permissions, candidate rules, a secret ballot and one vote per voter. Election rules are frozen while an election is waiting, polling or counting, and a change is refused with a 409. A SuperAdmin can lift the freeze for a short, audited period with a stated reason. An emergency revoke of an official is the one change allowed during the freeze, and it needs a second official's approval with no SuperAdmin bypass. A user who holds election records cannot be hard deleted.

The scholarship programme follows the same fund, call, application and award shape. A reviewer scoring an application never sees the applicant, because the review query is built without that join. An award writes a ledger entry through the idempotency guard of §7.8, so a retried disbursement cannot pay twice.

The oral-history archive groups transcripts, recordings and scans into collections, and its public page reuses the document layout of the profile packs in §7.14.

## 7.6 Implementation of the API Layer

`GHCAA.API/Controllers` holds 50 controllers with 432 endpoint attributes (`grep -rhoE '\[(HttpGet|HttpPost|HttpPut|HttpDelete|HttpPatch)' GHCAA.API/Controllers --include=*.cs | wc -l`, run on 21 December 2026). The project as a whole has 9,597 lines in 80 files, and the controllers account for 7,209 of them. That is about 17 lines per endpoint, counting routing attributes, `[Authorize]` and `[RequireStepUp]`, model binding and the call into the service. Controllers are thin by design, because their job is to translate requests and responses and to check authorisation, not to hold business logic. `ArchiveController`, `ScholarshipsController` and
`CredentialVerificationController` (Work Packages 37.6, 37.2 and 37.8) follow the same shape as the
rest of the layer: routing and authorisation only, with the archive lookup, blind-review scoring and
short-code verification itself left to their respective application services. Two real-time
hubs live in the same project rather than a separate one (`Hubs/ChatHub.cs`, `Hubs/NotificationHub.cs`),
covered in §7.7.

`RequireStepUpAttribute` (§7.8) and the `SecurityStampMiddleware` check (also §7.8) are both applied at
this layer rather than in `GHCAA.Application`, because both depend on the HTTP claims principal and the
response status code convention, neither of which the application layer has a reason to know about.

## 7.7 Web Client, Mobile Client and Real-Time Features

`GHCAA.Web/src` is 268 TypeScript files and 26,601 lines (re-counted 23 September 2026), of which 102
components are declared `standalone: true`; Angular's module-free component style, used throughout
rather than mixed with `NgModule`-declared components. The public `/legacy` and `/scholarships` pages
(Work Packages 37.6 and 37.2) and their `ArchiveService`/`ScholarshipService` HTTP clients account for
part of that growth. `styles.scss` is 3,468 lines, the shared token and utility layer §8.5's
theme audit and the design-system skill both work against; component-scoped styles sit alongside it
rather than replacing it, which is also the source of the scoping bugs recorded in §7.13 and the
`:host-context()` pattern those bugs led to.

The build chain in §7.1 is what makes the client's institution-profile awareness (§7.14) a compile-time
concern rather than a runtime one: `apply-brand` rewrites `index.html`, the sitemap and the favicon set
before `ng build` runs, so the shipped bundle already carries the active profile's branding rather than
fetching it after first paint.

`GHCAA.Mobile/lib` is 126 files and 25,159 lines, state managed with `flutter_riverpod` and routing with
`go_router` (`pubspec.yaml`). Secure, on-device storage of the JWT and refresh token goes through a single
`StorageService` (`GHCAA.Mobile/lib/core/storage/storage_service.dart`) wrapping `flutter_secure_storage`,
rather than each screen touching the platform storage plugin directly, the wrapper is what made the
fix in §7.13 a one-file change instead of a search-and-fix across every caller. `tool/apply_profile.dart`
is the mobile equivalent of the web client's `apply-brand` script (§7.14): it rewrites the Android manifest
label, the iOS display name and the launcher-icon/splash-screen generation inputs from the active profile
before a platform build runs.

Real-time delivery is SignalR, wired in `GHCAA.API/Extensions/ServiceExtensions.cs` and `Program.cs`
through two hubs: `ChatHub` and `NotificationHub` (`GHCAA.API/Hubs/`). `RealTimeService`
(`GHCAA.API/Services/RealTimeService.cs`) is the single point application services call through to reach
either hub (`MemberService`'s admin alert on a new registration (§7.8, §7.13) is one caller among
several) rather than a controller or service pushing to a hub context directly, which keeps the
transport detail (SignalR specifically, as opposed to a different push mechanism) behind one interface.

## 7.8 Security Implementation

This section covers three mechanisms. Their threat model is in §8.3.

**Instant session revocation.** A token is normally valid until it expires, so a disabled account would keep working for the rest of its lifetime. `SecurityStampMiddleware` reads a stamp claim from the token, compares it with the value stored for the user and returns 401 when they differ. The stamp is rotated on revocation, on account changes and at approval steps that change a member's standing. The cost is one database read per authenticated request, which was accepted in preference to a short-lived token with a window of exposure. No unit test instantiates the middleware; it is exercised through the authentication controller tests and the mobile session test.

**Refresh-token reuse detection.** Rotating a refresh token on every use does not by itself reveal theft, because either holder may redeem first. `TokenService` treats a token that matches an already revoked row as a replay, revokes every refresh token of that user and rotates the stamp, which also kills the access tokens already issued. Tests cover the replay, rotation and revoke-all paths.

**Step-up re-authentication.** A session valid for browsing should not be trusted to delete a user, change a role or alter a financial record without asking again. `RequireStepUpAttribute` checks a claim set when the user last re-confirmed their identity and returns 403 `STEP_UP_REQUIRED` when it is missing or expired. It guards 15 actions on six controllers. The time limit was cut from 30 days to 30 minutes after the security review of 29 August 2026. Unit tests cover the filter and two of the actions it protects.

## 7.9 Document Generation

One service, `IDCardService`, generates every printable member artefact: an ID card, a membership certificate and a PDF of each. It holds no state beyond the member record and the organisation configuration, so there is no card record to keep in step with the member. Each artefact comes as an inline image for preview on the web and mobile clients, or as a PDF for download.

Each generated card or certificate first issues a credential. The service creates a 10-character code, retries on collision, stores an `IssuedCredential` row (member, type, code, time) and builds the verification URL from that code. An earlier card pointed its QR code at the membership number, which never expired, could not be revoked without renumbering the member and could be guessed from any other document. A new card now issues a new credential, so an old printout and a fresh one point at separate rows that can be revoked independently.

The verification endpoint is anonymous, since a person checking a printed card has no account. It rejects a code of the wrong length before touching the database, then returns only validity, name, tier, issue date and status. An unknown code gets a 404 and a revoked or expired one gets `Valid: false`, so a failed lookup tells the caller nothing more. An admin can revoke one credential, with a required reason. The page layout shared by the artefacts is not yet factored into one template.

## 7.10 Constitution Publication Pipeline

The application always serves the latest ratified constitution, and no page or stored link may pin a version. Publishing a new version is one command, a documentation-side Python script that reads the ratified PDF, extracts the text in the form the Angular reader parses, rewrites the seed file as a single active record and repoints the one fallback PDF path in the client.

Editing the seed file does not make a version live, because `EnsureCreated` does nothing on an existing database. `ConstitutionSeeder.SyncAsync` runs at every boot (§6.5.6). It matches by version, refreshes changed text, and marks versions no longer seeded as superseded without deleting them, because the version history panel and the amendment votes still point at them. An entry that only ever held placeholder text is removed outright.

The reader, the landing-page link, the version banner and the history panel all follow the active row. The fallback PDF path is the only version-bearing string left in application code.

The publishing notes record three traps in the source PDFs. The cover page can carry a stale version label, so only the closing colophon is authoritative. The Google Docs export wraps styled runs in zero-width spaces that the script must interpret and not strip. A paragraph that crosses a page arrives as two blocks and must be rejoined. The v4.2 source also holds one defect of its own, a leftover editing instruction in Article V, Section C, item 6, which is transcribed as published because the script copies the ratified text and does not correct it.

## 7.11 Third-Party Libraries: selection criteria

Twenty-six distinct NuGet package references appear across `GHCAA.API`, `GHCAA.Application`,
`GHCAA.Infrastructure` and `GHCAA.Export` (`grep -rh "PackageReference" ... | sort -u`, run against
this tree). The web client's `package.json` lists 13 runtime dependencies; the mobile client's
`pubspec.yaml` lists roughly 51 dependency entries once dev-only and transitive-only lines are
included in the count. Most of these were adopted without a recorded comparison of alternatives. They are `QuestPDF` (2026.2.3) for PDF generation, `QRCoder` (1.8.0) for the verification codes of §7.9, `MailKit` (4.18.1) for outbound email, `ClosedXML` (0.105.1) for spreadsheet export, and `Dapper` (2.1.72) beside EF Core for the few read paths that suit a raw query better than LINQ. This chapter does not invent a reason for choices the repository does not document.

One removal is documented in enough depth to describe honestly: `docs/adr/0006-drop-mysql-provider.md`
records that `GHCAA.Infrastructure/DependencyInjection.cs` originally switched across three EF Core
providers (SQLite, MySQL, PostgreSQL), but only the PostgreSQL migration tree
(`Data/Migrations/PgSql/`) was ever complete, and nothing in the codebase actually called the MySQL
path. The decision removed `Pomelo.EntityFrameworkCore.MySql` and its supporting classes
(`MySqlApplicationDbContext`, `MySqlDesignTimeDbContextFactory`) entirely rather than leave a
provider branch with no working migrations and no caller, and kept SQLite only as a fast,
migration-free path for the test harness, not a deployment target. It is the one case in this
repository where "why this library and not another" has a written answer rather than an inferred
one.

## 7.12 Software Configuration Management

The repository carries 437 commits on `HEAD` and nine local branches: `dev`, `preprod`,
`release-1`, `release-2`, `release-3_b4_generic_N_refactor`, `release-4_white_paper`,
`prepod-election-refactoring`, `preprod_ui` and `backup/2026-10-01-column-repair`, plus `dev-mobile` and
`mobile_app` that exist only on the remote, as of 21 December 2026. `dev` is named as the integration
branch, but `preprod` (the branch this chapter was written from) is ahead of it, not behind:
`git rev-list --count dev..preprod` gives 210 and `preprod..dev` gives 0. Work has been landing on
`preprod`, the branch that deploys to the staging environment described in §10, and `dev` has not
been brought up to it. The
`release-N` branches are not conventional long-lived release trains; their names
(`release-3_b4_generic_N_refactor`, `release-4_white_paper`) read as snapshots taken before a
specific piece of work, not as a version-numbered release policy; no tag-based release
identification scheme is in force as of this writing, and no `CHANGELOG.md` or equivalent exists at
the repository root.

Four GitHub Actions workflows enforce change control mechanically rather than by review policy
alone: `ghcaa-ci-standard.yml` (dev/main/master), `ghcaa-ci-preprod.yml` (preprod), a mobile build
workflow (`mobile_deployment.yml`) and a per-pull-request Postgres branch provisioner
(`neon_workflow.yml`) that gives every PR its own disposable database rather than a shared one.
`docs/TODO.md` is the actual change-control ledger for this project (every planned or completed
piece of work is an item there with a status, not a separate issue tracker) and §11 of this book
covers its structure and the effort model built on top of it in full; this section does not repeat
that.

The single squashed `InitialBaseline` migration of §7.4 is also a configuration-management decision. It replaced a history of 31 incremental migrations with one file. The cost is that each past schema change can no longer be replayed step by step. The gain is a much smaller migration chain that applies faster. §6.3.2 gives the reasoning in more depth. Here it is enough to say the choice was deliberate and not a side effect of losing history.

## 7.13 Notable Implementation Challenges and Their Resolution

**Registration could commit a member row without ever sending the OTP that made the account usable.**
`MemberService.RegisterAsync` (`GHCAA.Infrastructure/Services/MemberService.cs`, line 78) writes the
new member, an initial payment record and a set of uploaded files across several `SaveChangesAsync`
calls before the registration is complete. The hypothesis was that either of the two side effects that follow could throw partway through: sending the OTP (`_otp.GenerateAndSendOtpAsync`, line 290) or alerting admins over SignalR (`_realTimeService.SendAdminAlertAsync("NEW_REGISTRATION", ...)`, line 299). A mail provider outage or a disconnected hub would do it. Depending on where the write sat, the member row could be committed with no OTP ever sent, leaving an account nobody could verify. The evidence was in `MemberServiceTests.cs`:
`RegisterAsync_WhenOtpSendFails_ShouldStillCommitRegistration` (line 352) and
`RegisterAsync_WhenAdminAlertFails_ShouldStillCommitRegistration` (line 367) exist specifically to
pin the resolution. The fix wraps the whole registration in one explicit transaction (`_db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken)`, line 80, committed at line 271). Both notification calls move to after the commit, outside the transaction. A failure in either one can no longer roll back a registration that already succeeded, and it can no longer leave a half-written member row. The database write and the two best-effort notifications no longer share a failure path. `docs/TODO.md` item 83.1 records this as done on 16
September 2026; the file shows as modified in the current working tree, and this section describes
that in-progress state, not a settled historical fact.

**A locked file on Windows could abort a mobile logout before it reached the sign-in screen.**
`StorageService` (`GHCAA.Mobile/lib/core/storage/storage_service.dart`) wraps every
`flutter_secure_storage` call the mobile app makes, including `clearAll()` (line 159), the method
the logout flow on `dashboard_screen.dart` calls before navigating away. On Windows, the secure storage backend keeps its values in a DPAPI-encrypted file that the OS can briefly hold open. Deleting a key while that lock is held throws. `clearAll()` deleted each key directly, so one exception during logout skipped every delete after it. The navigation that should have followed never ran. The user stayed on the dashboard, behind what looked like a frozen tap. The fix is `_safeDelete` (line 117), a private helper that wraps every delete in its own
try/catch, used at every call site in the file (the JWT key at line 69, the refresh token at line
108, `clearAll()`'s two credential keys at lines 181-182). One locked file can now fail its own
delete without blocking the ones after it or the navigation that follows. Because `StorageService`
is the single wrapper every caller in the app already went through, the fix was contained to this
one file rather than needing a change everywhere secure storage is used.

## 7.14 Institution Profile Packs and White-Label Configuration

Every string, seed row and asset described elsewhere in this chapter names Govt. Haraganga College
by default, because the system was built for one association and had no reason to be otherwise until
Work Package 62 asked what it would take to run the same codebase for a second one. The constraint
that shaped the answer was not technical but organisational: the live deployment could not be
touched. `ORG_PROFILE` was unset on every environment the system ran in when the work began, and any
change whose correctness depended on someone remembering to set it first was rejected on that basis
alone, not because it was hard to build.

The mechanism is a profile pack: a folder under `profiles/<name>/` (`profiles/ghc/`,
`profiles/default/`) holding `org-config.json`, an institution's own seed data, static page text and
image assets. `IInstitutionProfileProvider` reads the `ORG_PROFILE` environment variable at boot,
resolves it to a folder, and falls back file by file to `profiles/default/` for anything the named
profile does not supply, the same defaulting rule `Path.Combine`-based seed resolution elsewhere in
the codebase already used, extended rather than replaced. The first version kept the hardcoded
values as the fallback, so an unset `ORG_PROFILE` behaved exactly as before. Task 62.6b removed that
code. `OrgConfigService.BuildDefaults()` now returns the pack's `org-config.json` in every case, and
an unset `ORG_PROFILE` stops the application at boot with a message naming the variable, because a
silent fall back to the neutral sample pack would rebrand a live association. The constraint is now
met by failing loudly rather than by preserving the old path. `OrgConfigGoldenSnapshotTests` compares
the `profiles/ghc/` output with a snapshot taken on 4 September 2026, while the values were still
hardcoded, so a dropped locale or renamed key in the pack fails the build. The same pack also
supplies the ASP.NET Core data-protection application name, the Angular boot-time branding fallback
and the Flutter mobile application identifier. Each of these protects something that breaks if it
changes under a live deployment: session cookies, first paint before the API responds, and the
published app's store listing.

Seed data required a second decision, independent of the first: `docs/SEED_CLASSIFICATION.md`
grades every seed file by whether its content is structural (every institution needs the same rows),
shared-shape (every institution needs a row here, but not this one's), or historical (an empty table
is the only correct starting state for a new institution). Moving the third class out of
`Data/Seed/` and into `profiles/ghc/demo-data/` exposed two latent defects that had never been
visible before, because the class of data being moved had always been present in the fallback path
that both defects shared. `ApplicationDbContext.LoadSeed` tested whether it was safe to read a profile pack by checking if the EF Core design-time tooling assembly was loaded into the process. That is true for an ordinary test run as well as for a real `dotnet ef` call, because the API project references that package for its migration tooling. Also, the project file that copies seed fixtures into the test build output had never listed the `Data/Seed/Visual/` subfolder. Between
them, every affected integration test had been silently reading the pre-migration seed file instead
of the intended fixture set for as long as either defect existed, undetected because the fixture and
the real data it stood in for happened to satisfy the same foreign keys. Replacing the assembly-scan
check with the framework's own `EF.IsDesignTime` flag and adding the missing copy rule fixed both;
the full backend suite (590 tests) is the evidence that nothing else depended on the accidental
behaviour.

Two build-time generators keep the web and mobile clients honest to the same pack rather than a
second, hand-copied one: `GHCAA.Web/scripts/apply-brand.mjs` rewrites `index.html`, the sitemap and
the favicon set from the active profile before `ng build` runs, and
`GHCAA.Mobile/tool/apply_profile.dart` does the equivalent for the Android manifest label, the iOS
display name, and the launcher-icon/splash-screen generation inputs. Both are idempotent against the
GHC profile specifically so that running them changes nothing observable in the current build; verified
by diffing their output against the committed files rather than assumed. `scripts/brand-lint.mjs`
scans the three client codebases for the literal strings this work package removed and reports any
that return, currently warn-only until Work Package 62.41's acceptance test exists to prove a
`default`-profile build is actually clean before that check is allowed to fail a build.

Work Package 82.58 added the second layer the framework needed before it was useful to a
development environment other than the GHC deployment: `profiles/default/demo-data/` now holds a
minimal but fully-relational sample dataset (members, users, an EC history, news items, gallery
entries, financials and membership dues) sized to exercise every foreign-key path in the schema
without importing any real alumni record. `DatabaseBootstrapperExtensions` seeds this pack when
`ORG_PROFILE` is unset and the environment is non-production, so a clean `dotnet run` in development
reaches a usable state without any manual SQL. A companion `profiles/default/constitution.json`
provides a placeholder constitution for the same reason: the `ConstitutionSeeder` would abort
otherwise, because it enforces the always-latest invariant regardless of profile.

One path-resolution defect surfaced during this work: `ResolveProfilePackPath` had been matching
file names by exact string, so a file stored as `ec_history.json` would not be found when the pack
referenced it as `ec-history.json` (or vice versa). The fix normalises both the stored name and the
lookup key to canonical low-dash delimiters before comparing, with a secondary hyphen-normalised pass, so the resolver
is now format-agnostic. The change is covered by the `SeedDataIntegrityTests` suite, which was
extended in the same work package to validate both the `ghc` and `default` profile packs: every
referenced file must exist, every JSON document must parse, and every foreign-key reference within
the pack must resolve against the schema; run for both profiles on every CI execution.

What this work package does not close is recorded here and not hidden. 631 real alumni records, with their password hashes and payment history, are written as literal values into eight already-committed EF Core migrations. They are not only in the seed files this section describes moving. A second institution's database would therefore still not start empty until that separate problem (Work Package 62.31/82.31) is resolved. `docs/INSTITUTION_ONBOARDING.md` states this plainly to whoever deploys
the system next, rather than letting a profile pack's existence imply a safety the migration chain
does not yet provide.

## 7.15 Summary

The nine projects described in this chapter split cleanly by responsibility (domain, application
interfaces, infrastructure implementations, API, two client front ends, and three small
single-purpose helpers) but the enforcement of that split is uneven. Nullable reference types are
on in the three backend layers that matter most for correctness; nothing stops a warning from being
ignored, and no analyzer beyond `NUnit.Analyzers` runs across the solution. The web client checks
types but not lint rules; the mobile client is the only place `flutter analyze` runs against a real
rule set at build time. A pair of closed work-package items left a durable mark on
how the code is written rather than just what it does: the transaction-and-notification-ordering
fix in `MemberService.RegisterAsync` (§7.13) and the per-call error isolation added to
`StorageService` (§7.13) both replaced an implicit assumption (that a secondary side effect cannot
fail in a way that matters) with an explicit one. The institution-profile-pack mechanism (§7.14)
and the security middleware (§7.8) are the two areas of this codebase with the most deliberate
design behind them, both driven by a constraint that could not be worked around: a live deployment
that could not be touched, and an authentication surface that had to survive a stolen token. Chapter
6 covers the architecture these choices sit inside; Chapter 9 covers how the resulting system was
verified.

## Figures and Tables

Table 7.2 lists a representative sample of the dependencies named across §7.9 and §7.11; the full
backend package list is in the four `.csproj` files under
`GHCAA.API`, `GHCAA.Application`, `GHCAA.Infrastructure` and `GHCAA.Export`, the full web list in
`GHCAA.Web/package.json`, and the full mobile list in `GHCAA.Mobile/pubspec.yaml`. "Alternative
considered" is left blank except where a repository record documents one.

### Table 7.2 — Selected third-party dependencies

| Library | Version | Purpose | Alternative considered |
|---|---|---|---|
| QuestPDF | 2026.2.3 | ID card, certificate and financial document PDFs (§7.9) | None recorded |
| QRCoder | 1.8.0 | Verification QR codes embedded in ID cards and certificates (§7.9) | None recorded |
| Npgsql.EntityFrameworkCore.PostgreSQL | 9.0.4 | Production database provider | Pomelo MySQL provider — removed, ADR-0006 |
| Microsoft.EntityFrameworkCore.Sqlite | 9.0.20 | Test/dev database provider only | — |
| MailKit | 4.18.1 | Outbound email (OTP, notifications) | None recorded |
| ClosedXML | 0.105.1 | Spreadsheet export | None recorded |
| @microsoft/signalr | ^10.0.0 | Web client hub connections (§7.7) | None recorded |
| flutter_secure_storage | ^10.3.2 | Mobile token/credential storage (§7.13) | None recorded |
