# PART III — CONSTRUCTION AND VALIDATION

# Chapter 7 — Implementation

This chapter tells how the system was built: the mechanisms that were difficult, the alternatives weighed while writing them, and what the code does that the design did not anticipate.

The reasons for the architecture are in Chapter 6, threats and controls in Chapter 8, testing in Chapter 9 and measured results in Chapter 12.

Unless a paragraph says otherwise, the counts in this chapter were taken from the source tree on 31 December 2026.

## 7.1 Development Environment, Toolchain and Reproducibility

The backend targets `net11.0` and was built with SDK 11.0.101. NuGet lock files fix the package versions, but no `global.json` fixes the SDK version. A contributor with a newer .NET 11 patch would build with that patch. This costs nothing while one developer builds the system, but it should be closed before a second one joins.

The web client uses Angular 21.2 and TypeScript 5.9. Its `npm run build` script runs five steps in order: `gen:org-config`, `gen:site-content`, `apply-brand`, `type-check` and `ng build`. The first three write files that `ng build` then reads as ordinary source. Running `ng build` on its own skips them and uses whatever they last produced.

The mobile client targets Dart SDK `>=3.3.0 <4.0.0` and is checked with the standard `flutter_lints` rule set.

Continuous integration runs on GitHub Actions. Four of the eight workflows build, test or deploy the system. `ghcaa-ci-standard.yml` runs on pushes and pull requests to `dev`, `main` and `master`, and `ghcaa-ci-preprod.yml` does the same for `preprod`. `mobile_deployment.yml` builds the Flutter app. `neon_workflow.yml` gives each pull request its own temporary PostgreSQL branch, so pull requests do not share a database. The other four scan the code for security faults, score the repository's supply-chain practice, check links and label pull requests.

## 7.2 Solution and Module Structure

The repository has nine main folders. `GHCAA.Domain`, `GHCAA.Application`, `GHCAA.Infrastructure` and `GHCAA.API` form the layered backend of Chapter 6. `GHCAA.Export` is a small helper project and `GHCAA.Tools` is a folder of scripts, both kept separate because they change for different reasons from the layers. `GHCAA.Web` (Angular) and `GHCAA.Mobile` (Flutter) are the two clients. `GHCAA.Tests` holds the backend tests, and each client keeps its own tests.

Table 7.1 gives the size of each folder. Backend rows count `.cs` files only, without build output.

### Table 7.1 — Size metrics by layer: files and lines of code

| Folder | Files | Lines |
|---|---|---|
| GHCAA.Domain | 71 | 3,338 |
| GHCAA.Application | 126 | 4,710 |
| GHCAA.Infrastructure (excluding EF migrations) | 154 | 25,815 |
| GHCAA.Infrastructure — EF migrations (`Data/Migrations`) | 90 | 356,277 |
| GHCAA.API | 80 | 9,799 |
| GHCAA.Export | 1 | 119 |
| GHCAA.Tools | 3 | 107 |
| GHCAA.Tests | 176 | 40,796 |
| GHCAA.Web (`src/**/*.ts`) | 357 | 43,143 |
| GHCAA.Mobile (`lib/**/*.dart`) | 177 | 35,903 |

The migrations have their own row because EF Core generates them. One generated file, the designer file of the baseline migration, is 75,201 lines long. Counting migrations as hand-written code would overstate the backend about nine times.

## 7.3 Coding Standards, Conventions and Static Enforcement

Each part of the system enforces its standards differently. All four backend layers turn on nullable reference types, so a possible null-reference mistake becomes a compiler warning. None of them sets `TreatWarningsAsErrors`, so a warning can still be merged. The only analyzer package is `NUnit.Analyzers`, which checks test code and not production code. C# formatting is enforced: both backend workflows run `dotnet format --verify-no-changes`.

The web client has formatting settings in `.editorconfig`, but it has no ESLint configuration and nothing in continuous integration checks its style. Its one static check is `type-check`, so dead code or poor style that compiles is not reported. The mobile client is the only part checked against a general lint rule set, through `flutter analyze`, with no project rules added.

## 7.4 Implementation of the Domain and Persistence Layers

`ApplicationDbContext` declares 93 tables as `DbSet` properties. Ninety-two hold domain entities. The other, `DataProtectionKeys`, keeps ASP.NET Core's encryption keys across a redeploy. Before it was added, each redeploy created new keys, which ended every session and made every value encrypted with the old key unreadable.

Persistence is EF Core on PostgreSQL. The backend tests use SQLite, for the reasons given in Chapter 6. The domain layer has no EF Core reference, and its entities are plain classes. Table mapping, value converters and query filters, such as the one that hides inactive events, all live in `GHCAA.Infrastructure`. A domain class can therefore be read without knowing how it is stored.

The early migrations, 31 of them, were merged into one baseline, `20260907193705_InitialBaseline`, on 8 September 2026. Forty-four later migrations follow it. Section 7.12, on configuration management, gives the cost of that step.

## 7.5 Implementation of the Application and Business Services

`GHCAA.Application` defines the interfaces and `GHCAA.Infrastructure` implements most of them, which is the direction Chapter 6 sets as a rule. There are 64 interfaces, and each has an implementing class.

Two conventions recur. A method that performs several writes that must succeed or fail together opens its own transaction. A service that calls an external system, such as mail or the real-time hub, does so through an interface. Section 7.13, on implementation challenges, shows why both matter.

**Communication.** `CommunicationService` fills a template with member and organisation values, chooses the channel and writes a log row for each attempted delivery. A member's history query takes the member from the signed-in user's claims, so a client cannot ask for another member's history.

**Elections.** The election service enforces the phase order, a frozen voter roll, officer permissions, candidate rules, a secret ballot and one vote per voter. The rules are frozen while an election is waiting, polling or counting, and a change is refused with a 409. A SuperAdmin can lift the freeze for a short, audited period with a stated reason. Revoking an official in an emergency is allowed during the freeze, but it needs a second official's approval, and a SuperAdmin cannot bypass that. A user who holds election records cannot be hard deleted.

**Scholarships and archive.** The data sent to a scholarship reviewer leaves out the applicant's identity. Paying an award writes one ledger entry, and an award already marked as paid returns without writing another, so a repeated request cannot pay twice. The oral-history archive groups transcripts, recordings and scans into collections. Both were built beyond the requirements of Appendix A (§1.7, on scope and assumptions).

## 7.6 Implementation of the API Layer

`GHCAA.API/Controllers` holds 50 controllers with 443 endpoints in 7,398 lines, about 17 lines for each endpoint. Controllers are thin by design. They translate requests and responses and check authorisation, and the services hold the business logic. The archive, scholarship and credential controllers follow the same shape.

Step-up checks and the security-stamp check, both described in Section 7.8 on security, are applied in this layer. Both need the signed-in user's claims and the HTTP status code, which the application layer does not know about.

## 7.7 Web Client, Mobile Client and Real-Time Features

The web client has 357 TypeScript files. It uses Angular's standalone components throughout and has no `NgModule`. One global stylesheet of 3,960 lines holds the shared design tokens and utility classes, and component styles sit beside it. The `apply-brand` step rewrites `index.html`, the sitemap and the favicons before the build. The first page therefore already shows the institution's branding, before the API has answered.

The mobile client has 177 Dart files. It manages state with `flutter_riverpod` and routes with `go_router`. The access and refresh tokens are stored through one class, `StorageService`, which wraps `flutter_secure_storage`. That kept one of the fixes in Section 7.13, on implementation challenges, to a single file.

Real-time delivery uses SignalR with two hubs, `ChatHub` and `NotificationHub`. Services reach them through one interface, implemented by `RealTimeService`. Changing the push technology would not change the services that send messages.

## 7.8 Security Implementation

This section covers three mechanisms. Their threat model is in Section 8.3, on authentication and session security.

**Session revocation.** A token normally stays valid until it expires, so a disabled account would keep working until then. `SecurityStampMiddleware` compares a stamp in the token with the one stored for the user and returns 401 when they differ. The stamp changes on revocation, on account changes and at approval steps that change a member's standing. The stored value is kept in memory for 30 seconds, so the cost is at most one database read per user in that time. A save that changes the stamp clears the stored copy. Unit tests cover the middleware.

**Refresh-token reuse.** Replacing a refresh token on every use does not by itself reveal theft, because either holder may use it first. `TokenService` treats a token that has already been revoked as a replay. It then revokes every refresh token of that user and changes the stamp, which also ends the access tokens already issued. Tests cover the replay, rotation and revoke-all paths.

**Step-up re-authentication.** A session that is good enough for browsing should not be enough to delete a user, change a role or alter a financial record. `RequireStepUpAttribute` checks when the user last confirmed their identity and returns 403 `STEP_UP_REQUIRED` if that is missing or too old. It guards 75 actions in twelve controllers. The time limit was cut from 30 days to 30 minutes after the security review of 29 August 2026. Unit tests cover the filter and check that destructive actions carry it.

## 7.9 Document Generation

One service, `IDCardService`, produces the member ID card and the membership certificate, as an image for preview or a PDF for download. It draws each from the member record and the organisation settings.

An earlier card pointed its QR code at the membership number. That link never expired, could be guessed, and could not be revoked without renumbering the member. Each card or certificate now issues its own credential: a random 10-character code stored with the member, type, issue time and validity period. An old printout and a new one point at separate rows, so one can be revoked without the other.

The verification page is public, because a person checking a printed card has no account. It is rate limited and rejects a code of the wrong length before reading the database. For a known code it returns only the validity, name, tier, issue date and status. An unknown code gets a 404. An administrator can revoke or reissue a credential and must give a reason. The page layout shared by the two documents is not yet a single template.

## 7.10 Constitution Publication Pipeline

The application always serves the latest ratified constitution, and no page or stored link may fix a version. A new version is published with one command. A Python script reads the ratified PDF, extracts the text for the web reader, rewrites the seed file as one active record and updates the fallback PDF path, which is the only place in the client that names a version.

Editing the seed file does not change an existing database. `ConstitutionSeeder` therefore runs at every start, as part of the seeding strategy of Section 6.5.5. It matches records by version, updates changed text and marks older versions as superseded. It does not delete them, because the version history and the amendment votes still refer to them.

The source PDFs held three traps. The cover can carry an old version label, so the script trusts only the closing page. The Google Docs export puts zero-width spaces around styled text. A paragraph that crosses a page arrives in two pieces and must be rejoined. Version 4.2 also contains a leftover editing instruction in Article V, Section C, item 6. It is published as it stands, because the script copies the ratified text and does not correct it.

## 7.11 Third-Party Libraries: selection criteria

The backend layers and the export tool use 25 NuGet packages, not counting the test project. The web client lists 14 runtime dependencies, and the mobile client lists 39 with 7 more for development. Most were adopted without a recorded comparison of alternatives, and this chapter does not invent one. Table 7.2 lists a selection.

One decision does have a written reason, recorded as ADR-02 in Section 6.10. The backend once supported SQLite, MySQL and PostgreSQL, but only PostgreSQL ever had a complete set of migrations, and nothing used MySQL. The MySQL package and its classes were removed. SQLite was kept only as a fast database for tests.

## 7.12 Software Configuration Management

The repository has nine local branches. `dev` is named as the integration branch, but work lands on `preprod`, which deploys to the staging environment described in Chapter 10. `preprod` is ahead of `dev`, and `dev` holds nothing that `preprod` lacks. The `release` branches are snapshots taken before a large piece of work and do not follow a release policy. There are no version tags and no change log.

Change control is partly automatic. The workflows of Section 7.1 build and test each change on the main branches. Planned and completed work is kept in one tracker, where each item has a status. Chapter 11 covers the tracker and the effort model built on it.

Merging the early migrations into one baseline, described in Section 7.4 on persistence, was also a configuration decision. The long history had begun to cause build time-outs. The cost is that the earlier schema changes can no longer be replayed one by one. The gain is a shorter chain that applies faster.

## 7.13 Notable Implementation Challenges and Their Resolution

**A slow email could undo a registration.** `MemberService.RegisterAsync` writes the member, the first payment and the uploaded files in one Serializable transaction. It also used to send the one-time password and alert the administrators inside that transaction. Both are calls to outside systems. A slow one held the transaction open, which made conflicts more likely and could pass PostgreSQL's limit for idle transactions. The commit then failed, and the registration was lost. The fix moved both calls to after the commit. Each now logs its own failure, so the member stays registered and can ask for the password again. Two tests, one for each call, make it fail and check that the registration is still saved.

**A locked file on Windows could stop a mobile logout.** On Windows, `flutter_secure_storage` keeps its values in an encrypted file that the operating system can hold open for a moment. Deleting a key at that moment throws an exception. `clearAll()` deleted the keys one after another, so one exception skipped the remaining deletes and the move to the sign-in screen. The user stayed on the dashboard and the button seemed to do nothing. The fix is a small helper, `_safeDelete`, that catches the failure of each delete separately.

## 7.14 Institution Profile Packs and White-Label Configuration

The system was built for one association, so its text, seed data and images name Govt. Haraganga College by default. A second association then asked what running the same code would take. The college's test deployment could not be disturbed. `ORG_PROFILE` was unset on every environment when the work began, so any change that relied on someone setting it first was rejected.

**The profile pack.** A pack is a folder, `profiles/<name>/`, that holds an institution's settings, seed data, page text and images. The application reads `ORG_PROFILE` at start and opens that folder. Any file the pack lacks comes from `profiles/default/`. In the first version an unset `ORG_PROFILE` kept the old built-in values. Those values were later removed, and an unset variable now stops the application with a message that names it. Falling back silently to the sample pack would have rebranded the college's site. A test compares the college's pack with a snapshot taken on 4 September 2026, while the values were still in the code, so a lost or renamed setting fails the build. The pack also supplies the name that protects session cookies and the mobile application identifier, because changing either would break an existing deployment.

**Seed data.** Each seed file was graded as needed by every institution, needed in the same shape but with different content, or belonging to this college only. Moving the third group into the college's pack exposed two old faults. The code that decided whether to read a pack mistook a test run for a migration run, and the test project did not copy one folder of test data. The affected tests had been reading the real seed file in place of the test data, and nobody noticed because both satisfied the same foreign keys. Both faults were fixed, and the full backend suite passed afterwards (2,343 tests on 21 December 2026).

**The clients.** Two scripts apply the same pack to the clients before a build: `apply-brand.mjs` for the web and `apply_profile.dart` for the Android and iOS names, icons and splash screens. Running them with the college's pack changes nothing in the committed files. A third script searches the clients for college names that have returned to the code. It only warns, and no workflow runs it yet.

**The sample pack.** `profiles/default/` holds a small, complete set of invented data with members, committee history, news, finances and a placeholder constitution. `InstitutionDataSeeder` loads a pack into empty tables only. With `ORG_PROFILE=default`, a new development copy starts in a usable state without manual SQL. Tests check the seed files of both packs: every field name must match the entity it loads into, and no file path may be a leftover placeholder.

**What remains open.** The baseline migration still contains 631 real alumni records, with their password hashes and payment history. A second institution's database would therefore not start empty, whatever its profile pack holds. The onboarding notes say so to whoever deploys the system next.

## 7.15 Summary

The nine folders divide the system by responsibility, but its standards are enforced unevenly. C# formatting is checked on every change and compiler warnings are not. The web client is checked for types and not for style. The mobile client is checked against a standard rule set. The two problems in Section 7.13 had the same cause: code that assumed a secondary step could not fail. Two parts took the most design effort, the profile packs and the session controls. The first had to leave an existing deployment untouched, and the second had to survive a stolen token. Chapter 6 covers the architecture behind these choices, and Chapter 9 covers how the system was verified.

## Figures and Tables

The last column of Table 7.2 is filled only where the repository records an alternative.

### Table 7.2 — Selected third-party dependencies

| Library | Version | Purpose | Alternative considered |
|---|---|---|---|
| QuestPDF | 2026.2.3 | ID card, certificate and financial document PDFs (§7.9) | None recorded |
| QRCoder | 1.8.0 | Verification QR codes on ID cards and certificates (§7.9) | None recorded |
| Npgsql.EntityFrameworkCore.PostgreSQL | 11.0.0 | Production database provider | Pomelo MySQL provider — removed, ADR-02 |
| Microsoft.EntityFrameworkCore.Sqlite | 11.0.1 | Test database provider only | — |
| MailKit | 4.18.1 | Outbound email (OTP, notifications) | None recorded |
| ClosedXML | 0.105.1 | Spreadsheet export | None recorded |
| Dapper | 2.1.72 | Raw queries in the export tool only | None recorded |
| @microsoft/signalr | ^10.0.0 | Web client hub connections (§7.7) | None recorded |
| flutter_secure_storage | ^10.3.2 | Mobile token storage (§7.13) | None recorded |
