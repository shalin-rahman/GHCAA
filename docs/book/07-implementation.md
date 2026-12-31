# PART III — CONSTRUCTION AND VALIDATION

# Chapter 7 — Implementation

This chapter tells how the system was built: the mechanisms that were difficult, and what the code does that the design did not anticipate. Unless a paragraph says otherwise, its counts were taken from the source tree on 1 January 2027.

## 7.1 Development Environment, Toolchain and Reproducibility

The backend targets `net11.0` and was built with SDK 11.0.101. NuGet lock files fix the package versions, but no `global.json` fixes the SDK version. That should be closed before a second developer joins.

The web client uses Angular 21.2 and TypeScript 5.9. Its `npm run build` script writes the settings, page text and branding files first, checks the types, and then runs `ng build`. The mobile client targets Dart SDK `>=3.3.0 <4.0.0`.

Continuous integration runs on GitHub Actions. Four of the eight workflows build, test or deploy the system: one for `dev`, `main` and `master`, one for `preprod`, one for the Flutter app, and one that gives each pull request its own temporary PostgreSQL branch. The other four scan the code for security faults, score the repository's supply-chain practice, check links and label pull requests.

## 7.2 Solution and Module Structure

`GHCAA.Domain`, `GHCAA.Application`, `GHCAA.Infrastructure` and `GHCAA.API` form the layered backend of Chapter 6. `GHCAA.Export` is a small helper project and `GHCAA.Tools` a folder of scripts. `GHCAA.Web` and `GHCAA.Mobile` are the two clients. `GHCAA.Tests` holds the backend tests, and each client keeps its own. Table 7.1 gives the size of each folder. The count was taken on 1 January 2027. Backend rows count `.cs` files only, without build output. The web row counts TypeScript only and includes its test files. Section 9.12.1 counts the code differently and on an earlier date, so its totals are not the same.

### Table 7.1 — Size metrics by layer: files and lines of code

| Folder | Files | Lines |
|---|---|---|
| GHCAA.Domain | 71 | 3,367 |
| GHCAA.Application | 126 | 4,747 |
| GHCAA.Infrastructure (excluding EF migrations) | 154 | 26,100 |
| GHCAA.Infrastructure — EF migrations (`Data/Migrations`) | 94 | 370,922 |
| GHCAA.API | 80 | 9,870 |
| GHCAA.Export | 1 | 119 |
| GHCAA.Tools | 3 | 107 |
| GHCAA.Tests | 176 | 41,638 |
| GHCAA.Web (`src/**/*.ts`) | 364 | 44,247 |
| GHCAA.Mobile (`lib/**/*.dart`) | 177 | 36,124 |

The migrations have their own row because EF Core generates them. One generated file, the designer file of the baseline migration, is 75,201 lines long. Counting migrations as hand-written code would overstate the backend about nine times.

## 7.3 Coding Standards, Conventions and Static Enforcement

Each part of the system enforces its standards differently. All four backend layers turn on nullable reference types, so a possible null-reference mistake becomes a compiler warning. None of them sets `TreatWarningsAsErrors`, so a warning can still be merged. C# formatting is enforced: both backend workflows run `dotnet format --verify-no-changes`. The web client has no ESLint configuration, and its one static check is `type-check`, so dead code or poor style that compiles is not reported. The mobile client is the only part checked against a general lint rule set, `flutter_lints`.

## 7.4 Implementation of the Domain and Persistence Layers

`ApplicationDbContext` declares 94 tables as `DbSet` properties. Ninety-three hold domain entities. The other, `DataProtectionKeys`, keeps ASP.NET Core's encryption keys across a redeploy. Before it was added, each redeploy created new keys, which ended every session and made every value encrypted with the old key unreadable.

The domain layer has no EF Core reference, and its entities are plain classes. Table mapping, value converters and query filters all live in `GHCAA.Infrastructure`. The early migrations, 31 of them, were merged into one baseline on 8 September 2026, and forty-six later migrations follow it.

## 7.5 Implementation of the Application and Business Services

Two conventions recur in the services. A method that performs several writes that must succeed or fail together opens its own transaction. A service that calls an external system, such as mail or the real-time hub, does so through an interface. Section 7.13, on implementation challenges, shows why both matter.

**Elections.** The election service enforces the phase order, a frozen voter roll, officer permissions, candidate rules, a secret ballot and one vote per voter. The rules are frozen while an election is waiting, polling or counting, and a change is refused with a 409. A SuperAdmin can lift the freeze for a short, audited period with a stated reason. Revoking an official in an emergency is allowed during the freeze, but it needs a second official's approval, and a SuperAdmin cannot bypass that. A user who holds election records cannot be hard deleted.

**Scholarships and archive.** The data sent to a scholarship reviewer leaves out the applicant's identity, and only an administrator or an appointed reviewer can open it. Paying an award writes one ledger entry, and a repeated request cannot pay twice. The oral-history archive groups transcripts, recordings and scans into collections. Both were built beyond the requirements of Appendix A (§1.7, on scope and assumptions).

## 7.6 Implementation of the API Layer

`GHCAA.API/Controllers` holds 50 controllers with 449 endpoints in 7,470 lines, about 17 lines for each endpoint. Controllers are thin by design. They translate requests and responses and check authorisation, and the services hold the business logic.

## 7.7 Web Client, Mobile Client and Real-Time Features

The web client uses Angular's standalone components throughout. The `apply-brand` step rewrites `index.html`, the sitemap and the favicons before the build, so the first page already shows the institution's branding before the API has answered. The mobile client manages state with `flutter_riverpod` and routes with `go_router`, and stores its tokens through one class, `StorageService`. Real-time delivery uses SignalR with two hubs, `ChatHub` and `NotificationHub`, which services reach through one interface.

## 7.8 Security Implementation

This section covers three mechanisms, each covered by unit tests. Their threat model is in Section 8.3, on authentication and session security.

**Session revocation.** A token normally stays valid until it expires, so a disabled account would keep working until then. `SecurityStampMiddleware` compares a stamp in the token with the one stored for the user and returns 401 when they differ. The stored value is kept in memory for 30 seconds, so the cost is at most one database read per user in that time.

**Refresh-token reuse.** Replacing a refresh token on every use does not by itself reveal theft, because either holder may use it first. `TokenService` treats a token that has already been revoked as a replay. It then revokes every refresh token of that user and changes the stamp, which also ends the access tokens already issued.

**Step-up re-authentication.** A session that is good enough for browsing should not be enough to delete a user, change a role or alter a financial record. `RequireStepUpAttribute` checks when the user last confirmed their identity and returns 403 `STEP_UP_REQUIRED` if that is missing or older than 30 minutes. A test checks that destructive actions carry it.

## 7.9 Document Generation

One service, `IDCardService`, produces the member ID card and the membership certificate, as an image for preview or a PDF for download. An earlier card pointed its QR code at the membership number. That link never expired, could be guessed, and could not be revoked without renumbering the member. Each document now carries its own credential: a random 10-character code stored with the member, type, issue time and validity period.

The verification page is public, because a person checking a printed card has no account. It is rate limited. For a known code it returns only the validity, name, tier, issue date and status. An administrator can revoke or reissue a credential and must give a reason.

## 7.10 Constitution Publication Pipeline

The application always serves the latest ratified constitution, and no page or stored link may fix a version. A new version is published with one command. A Python script reads the ratified PDF, extracts the text for the web reader, rewrites the seed file as one active record and updates the fallback PDF path. `ConstitutionSeeder` then loads it at the next start (§6.5.5, on seeding).

The source PDFs held three traps. The cover can carry an old version label, so the script trusts only the closing page. The Google Docs export puts zero-width spaces around styled text. A paragraph that crosses a page arrives in two pieces and must be rejoined. Version 4.2 also contains a leftover editing instruction in Article V, Section C, item 6. It is published as it stands, because the script copies the ratified text and does not correct it.

## 7.11 Third-Party Libraries: selection criteria

The backend uses 25 NuGet packages, not counting the test project. The web client lists 14 runtime dependencies, and the mobile client lists 39 with 7 more for development. Most were adopted without a recorded comparison of alternatives, and this chapter does not invent one. One decision does have a written reason, ADR-02 in Section 6.10: the MySQL package was removed because only PostgreSQL ever had a complete set of migrations.

## 7.12 Software Configuration Management

The repository has nine local branches. `dev` is named as the integration branch, but work lands on `preprod`, which deploys to the staging environment described in Chapter 10. There are no version tags and no change log. The workflows of Section 7.1 build and test each change on the main branches, and planned and completed work is kept in one tracker, which Chapter 11 covers.

Merging the early migrations into one baseline was also a configuration decision. The long history had begun to cause build time-outs. The cost is that the earlier schema changes can no longer be replayed one by one.

## 7.13 Notable Implementation Challenges and Their Resolution

**A slow email could undo a registration.** `MemberService.RegisterAsync` writes the member, the first payment and the uploaded files in one Serializable transaction. It also used to send the one-time password and alert the administrators inside that transaction. A slow call held the transaction open and could pass PostgreSQL's limit for idle transactions. The commit then failed, and the registration was lost. The fix moved both calls to after the commit. Each now logs its own failure, so the member stays registered and can ask for the password again. Two tests, one for each call, make it fail and check that the registration is still saved.

**A locked file on Windows could stop a mobile logout.** On Windows, `flutter_secure_storage` keeps its values in an encrypted file that the operating system can hold open for a moment. Deleting a key at that moment throws an exception, which skipped the remaining deletes and the move to the sign-in screen. A small helper, `_safeDelete`, now catches the failure of each delete separately.

Both problems had the same cause: code that assumed a secondary step could not fail.

## 7.14 Institution Profile Packs and White-Label Configuration

The system was built for one association, so its text, seed data and images named Govt. Haraganga College by default. A second association then asked what running the same code would take. The college's test deployment could not be disturbed.

**The profile pack.** A pack is a folder, `profiles/<name>/`, that holds an institution's settings, seed data, page text and images. The application reads `ORG_PROFILE` at start and opens that folder. Any file the pack lacks comes from `profiles/default/`. An unset `ORG_PROFILE` stops the application with a message that names it, because falling back silently to the sample pack would have rebranded the college's site. A test compares the college's pack with a snapshot taken on 4 September 2026, while the values were still in the code, so a lost or renamed setting fails the build.

**Seed data.** Moving the college's own seed files into its pack exposed two old faults. The code that decided whether to read a pack mistook a test run for a migration run, and the test project did not copy one folder of test data. The affected tests had been reading the real seed file, and nobody noticed because both files satisfied the same foreign keys. Both faults were fixed, and the full backend suite passed afterwards (2,343 tests on 21 December 2026).

**The clients.** Two scripts apply the same pack to the web and mobile clients before a build. A third searches the clients for college names that have returned to the code. It only warns, and no workflow runs it yet.

**What remains open.** The baseline migration still contains 631 real alumni records, with their password hashes and payment history. A second institution's database would therefore not start empty, whatever its profile pack holds. The onboarding notes say so to whoever deploys the system next.
