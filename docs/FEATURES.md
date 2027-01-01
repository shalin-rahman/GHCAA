# GHCAA Feature Catalog

A granular, module-by-module breakdown of the platform's features — including the primary screens, API endpoints, validation rules, and dependencies for each. For the formal specification, see the [Software Requirements Specification](SRS.md); for architecture diagrams, see [Architecture & Data Flow](ARCHITECTURE.md).

---

## 1. Membership & Identity Management

### 1.1 Automated Member Registration
- **Business description**: Alumni apply for association membership through a guided, multi-step process.
- **User roles**: Public (Alumni).
- **Inputs / outputs**:
  - Screen: `/register` (multi-step wizard: Personal, Academic, Professional, Attachments, Verification).
  - API: `POST /api/auth/register`, `GET /api/auth/status/:id`.
  - Key fields: Full Name, NID (sanitized), Mobile, Batch, Degree, Email (OTP-verified).
- **Validations & rules**:
  - Duplicate prevention: global uniqueness check on NID, Email, and Mobile No.
  - Academic prerequisite: at least one academic record from "Govt. Haraganga College".
  - Digital sanitization: automatic removal of spaces/formatting from NID and Mobile strings.
- **Dependencies**: Email service (OTP), ID Card service (metadata).

### 1.2 Secure Authentication & Authorization
- **Business description**: Secure access to the portal based on identity and role.
- **User roles**: Public, Member, Admin, SuperAdmin.
- **Inputs / outputs**:
  - Screen: `/login`, `/verify-email`.
  - API: `POST /api/auth/login`, `POST /api/auth/verify-email`.
  - Key fields: NID/Mobile/Email as identifier, Password (BCrypt-hashed), OTP code.
- **Validations & rules**:
  - Verification requirement: email must be OTP-verified before login is permitted.
  - Role-based access: granular JWT claims for Member vs Admin vs SuperAdmin.
  - `memberGuard` (2026-08-31): an Admin/SuperAdmin account with no linked Member record (e.g. a
    `ProtectedSuperAdminSeeder`-created account) is now redirected away from `/portal/*` to
    `/admin/dashboard` instead of reaching member-only pages (Profile, Payments, Dashboard) that
    assume a real `memberId` and previously rendered broken/blank. Web-only — mobile's own auth flow
    isn't affected by this route guard.
  - Social sign-in buttons show only when the provider is usable: `Features.EnableSocialAuth` is on,
    the provider row is enabled, and its client id is set (and the secret, for Facebook).
    `GET /api/auth/providers` returns an empty list otherwise, and the login page hides the section.
  - A system-admin user who holds election records (appointments, approvals, or rules unlocks) cannot
    be hard-deleted. The API answers 409 and the admin deactivates the user instead.
- **Dependencies**: JWT token service.

### 1.2a Admin Step-Up Verification (2FA)
- **Business description**: A second, email-OTP verification required before destructive/financial/identity admin actions (member archive, EC hard-delete, financial ledger writes, system-admin delete, payment-config delete, role assignment, admin-account creation, bulk member archive, admin-initiated password reset, alumni sync) even for an already-authenticated Admin/SuperAdmin session.
- **User roles**: Admin, SuperAdmin.
- **Inputs / outputs**:
  - API: `POST /api/auth/admin/step-up/request`, `POST /api/auth/admin/step-up/verify`.
  - Key fields: 6-digit OTP code, delivered to the admin's registered email.
- **Validations & rules**:
  - Once verified, a 30-minute grace period applies (tracked via a JWT claim carried forward across normal token refreshes) — not a per-action or per-login re-prompt. (Originally 30 days; a 2026-08-29 security review found that let the claim ride along on every hourly token refresh for the full window, so a stolen or left-open session almost always already carried a valid one, defeating the control's purpose.)
  - A fresh login always starts unverified; the grace period only survives continued activity within an existing session.
  - OTP codes are purpose-scoped (`OtpPurpose.AdminStepUp`), so a registration or password-reset code can never satisfy a step-up challenge.
  - The "code sent" message names the masked email address the code went to. If the code email fails, the API answers 503 with a "try again in a few minutes" message instead of a generic error.
- **Dependencies**: Existing `IOtpService`/email template plumbing (no new OTP infrastructure).

### 1.3 Personal Profile & Privacy Control
- **Business description**: Members manage personal, academic, and professional information with granular privacy toggles.
- **User roles**: Member.
- **Inputs / outputs**:
  - Screen: `/portal/profile`.
  - API: `GET /api/profile`, `PUT /api/profile/update`.
  - Key fields: privacy toggles (mask NID, Email, Mobile, Address).
- **Validations & rules**:
  - PII masking: sensitive fields are masked for other members unless the corresponding public toggle is active.
- **Dependencies**: Profile controller, infrastructure services.

### 1.4 Digital ID Card & Certificate
- **Business description**: Automatic generation of secure, downloadable digital ID cards and certificates for verified members.
- **User roles**: Approved Member.
- **Inputs / outputs**:
  - Screen: `/portal/profile` (download buttons).
  - API: `GET /api/profile/id-card`, `GET /api/profile/certificate`.
  - Key fields: QR code data stream, Membership ID.
- **Validations & rules**:
  - Eligibility: generation locked until `MembershipStatus == Active`.
  - Format: auto-generated sequential serials during approval.
- **Dependencies**: ID Card generation service.

---

## 2. Events & Participation

### 2.1 Event Listings & Catalog
- **Business description**: Centralized hub for discovering upcoming and past alumni events.
- **User roles**: Public, Member.
- **Inputs / outputs**: Screen `/events`; API `GET /api/events`.
- **Dependencies**: Events service.

### 2.2 Event Registration
- **Business description**: Members and guests register for events with integrated payment tracking.
- **User roles**: Member, Guest (if allowed) — here "Guest" means an *unregistered event
  attendee* (see the `GuestName` / `GuestEmail` / `GuestMobile` fields on the registration
  record). This is **not** the `Guest` value of the `MembershipType` enum, which is a membership
  tier assigned to an actual member. The two are unrelated; do not wire one to the other.
- **Inputs / outputs**:
  - Screen: `/events/:id`.
  - API: `POST /api/events/register`.
  - Key fields: payment reference, receipt upload, contribution amount.
- **Validations & rules**:
  - Lifecycle: registration permitted only for active events before the deadline, and now also
    hard-blocked once the event's own `EndDate` has passed even if no `RegistrationEndDate` was
    ever set (2026-08-31 fix — previously an event with no registration deadline stayed open for
    registration indefinitely after it had already ended).
  - Deduplication: prevents multiple registrations per user/guest for the same event.
  - Member enforcement: guest entry restricted by the event's `AllowNonMembers` policy.
- **Display**: event lifecycle status (Unpublished / Upcoming / Ongoing / Ended) is now computed
  from dates via `getEventStatus`/`getEventStatusMeta` (`GHCAA.Web/src/app/core/utils/date.util.ts`)
  and shown on both the admin events list and the public/member events list — the admin's manual
  publish flag (`IsActive`) only controls Unpublished vs. published, it no longer implies "currently
  happening."
- **Dependencies**: Financial service, file storage (receipts).

### 2.3 Event Management (Admin)
- **Business description**: CRUD operations for events, including registration capping and deadline management.
- **User roles**: Admin, SuperAdmin.
- **Inputs / outputs**: Screen `/admin/events`; API `POST /api/events/create`, `PUT /api/events/update`.
- **Dependencies**: Admin controller.

---

## 3. Financial Management & Payments

The platform operates without live payment-gateway credentials. All payment methods are administrator-configurable and function manually (see the [Payment Workflow](PAYMENT_GATEWAY_WORKFLOW.md)).

### 3.1 Manual, Admin-Configurable Payments
- **Business description**: Members pay through administrator-configured channels and upload proof; administrators verify and approve.
- **User roles**: Member (pays), Admin (verifies).
- **Inputs / outputs**:
  - Admin configures wallet, bank, and mobile-financial-service (bKash / Nagad / bank transfer) instructions.
  - Member uploads a payment reference and receipt image against a due or event registration.
  - API: financial endpoints for recording and approving payments; optional gateway endpoints (`POST /api/gateways/initiate`, `POST /api/gateways/callback`) exist but are inactive without gateway keys.
- **Validations & rules**:
  - Verification: an administrator confirms the paid amount matches the expected fee/due before approving.
  - Optional automation: if gateway keys are later supplied, callback handling can auto-verify amounts — not required for operation.
- **Dependencies**: Financial service, file storage.

### 3.2 Financial Ledger & Audit
- **Business description**: Tracks all income and expenses with categorized, audit-ready ledger entries.
- **User roles**: Admin (Finance), SuperAdmin.
- **Inputs / outputs**: Screen `/admin/ledger`; API `GET /api/financialledger`.
- **Dependencies**: Financial ledger controller.

### 3.3 Payment & Fee Configuration (Admin)
- **Business description**: Manages membership fees, registration costs, and payment-channel settings.
- **User roles**: SuperAdmin.
- **Inputs / outputs**:
  - Screen: `/admin/fee-configs`.
  - API: `GET /api/financials/fees/config`, `POST /api/financials/fees/config`, `PUT /api/financials/fees/config`.
- **Validations & rules**:
  - Temporal logic: fees applied based on the most recent `EffectiveDate` relative to the current year.
- **Dependencies**: Financials controller.

---

## 4. Networking & Social Features

### 4.1 Alumni Directory (Search & Networking)
- **Business description**: High-performance infinite-scroll directory for finding alumni.
- **User roles**: Public (limited), Member (full).
- **Inputs / outputs**:
  - Screen: `/directory`.
  - API: `GET /api/networking/search`, `GET /api/networking/member/{id}` (signed-in only since 2026-10-15).
  - Anonymous visitors get name, photo and batch only, and can filter by name and batch only. The other filters and the membership details are hidden on the public page.
  - A signed-in Admin or SuperAdmin sees an Edit button on each public directory card. It opens `/admin/members?edit=<id>` with that member's modal already in edit mode.
  - The member table shows Membership No., profession and affiliation (organisation and location), sector and category, batch, blood group and contact. The contact column shows the mobile number only when the member made it public, and "Private" otherwise.
  - Signed-in members also get an Organisations tab (`GET /api/networking/organizations`, since 2026-12-21). It groups members by their current employer and lists each organisation's sector, location and the members who work there, with sector chips and a search box.
  - When an admin turns on `Features.EnablePublicOrganizations` (off by default), the landing page and the public directory list employers with a member count (`GET /api/networking/organizations/public`). Visitors never see names. A count links to the portal Organisations view filtered to that employer, so a visitor has to sign in to see who works there.
  - Key fields: search query, batch/department filters.
- **Validations & rules**: results are strictly governed by each member's privacy toggles; masked fields never leak in response DTOs.
- **Display**: defaults to a `.data-table` view (Table/Card toggle) on the full `/directory` page; the compact embedded mode (used as an in-app picker elsewhere) always stays card-based regardless. The public landing page also shows a "Recently Joined Haragangians" preview (photo/name/batch, no membership number) between the Membership and Jobs sections, reusing this same anonymous `search` endpoint (2026-08-31). Since 2026-10-15 that endpoint returns only name, photo and batch to anonymous callers, which is all the preview uses.
- **Dependencies**: Networking service.

### 4.2 Professional Job Hub
- **Business description**: Internal portal for sharing and applying for job opportunities within the alumni network.
- **User roles**: Member.
- **Inputs / outputs**: Screen `/portal/jobs`; API `GET /api/jobs`, `POST /api/jobs`.
- **Display**: defaults to a `.data-table` view (Table/Card toggle); "Mentorship" is also a Job Hub posting category for job-style listings, separate from the dedicated request/respond workflow in 4.2a (2026-08-31).
- **Dependencies**: Job Hub service.

### 4.2a Mentorship Requests
- **Business description**: A direct request/respond/complete workflow between members, separate from the Job Hub's "Mentorship" posting category above — a member sends a mentorship request to another member, the recipient accepts or declines, and either side can mark it complete. Backend, API, mobile, and Angular web are all live end-to-end (`docs/TODO.md` Work Package 89).
- **User roles**: Member (send, respond, complete), Admin (oversight list of all requests).
- **Inputs / outputs**:
  - Mobile: `lib/screens/member/mentorship_hub_screen.dart` (send, view sent/received, respond, complete).
  - Web (member): `/portal/requests`, the combined family-links/mentorship page (`member/requests`) — mentorship tab has send-request form, sent/received lists, respond and mark-complete actions.
  - Web (admin): `/admin/mentorship` — oversight list of all requests (requester, mentor, domain, status), filterable by search.
  - API: `api/mentorship` — `send`, `sent`, `received`, `respond`, `complete`, and `admin/all`, all behind class-level `[Authorize]`.
  - Key fields: `MentorshipRequest` (requester, mentor, status, timestamps).
- **Dependencies**: `IMentorshipService`/`MentorshipService`, `MentorshipService` (Angular), `PageHeaderComponent`/`SearchBarComponent`/`LoadingPanelComponent`.

### 4.3 Direct Peer Messaging
- **Business description**: Secure real-time channel for members to network without exposing private contact data.
- **User roles**: Member.
- **Inputs / outputs**:
  - Screen: chat overlay or `/portal/chat`.
  - API: `POST /api/chat/send`, `GET /api/chat/history/{otherId}`.
- **Dependencies**: Chat service, real-time (SignalR) hub.

### 4.4 Gamification & Member Standing
- **Business description**: Rewards member engagement with contribution points, ranks, and category badges.
- **User roles**: Member.
- **Inputs / outputs**:
  - API: `GET /api/profile` (includes points/rank).
  - Logic: points awarded for `PROFILE_VERIFIED` (50 pts) and `EVENT_ATTENDANCE` (100 pts).
- **Validations & rules**: category thresholds — Legend (1000+), Elite (500+), Active (200+).
- **Dependencies**: Gamification service.

---

## 5. Governance & Operations

### 5.1 Executive Committee (EC) Management & Governance
- **Business description**: Manages committee periods, roles, and historical governance records.
- **User roles**: Admin, SuperAdmin.
- **Inputs / outputs**:
  - Screen: `/admin/governance`.
  - API: `POST /api/admin/governance/periods`, `POST /api/admin/governance/periods/{id}/members`.
- **Validations & rules**:
  - Continuity: prevents temporal overlaps between EC periods.
  - Exclusivity: core roles (President, GS, Treasurer) must be unique per term.
  - Eligibility: restricted to members with 'Active' status.
- **Dependencies**: Governance service.

### 5.1a Constitution Hub & Election Document Library
- **Business description**: Publishes the ratified constitution and the election procedure documents to
  everyone, and lets Voting Members vote on an amendment while its voting is open.
- **User roles**: Public (read), Member (vote), Admin/SuperAdmin (open an amendment, read its tally and the
  quorum). No route publishes a new version yet (TODO 84.93); it is done with the publishing command.
- **Inputs / outputs**:
  - Screens: `/constitution` (full text, in-page article ToC, PDF download, collapsible version history),
    `/elections` (the seven `docs/Elections/*.md` documents, viewable and downloadable, with the forms
    handbook split into 18 individually printable forms), `/governance` (one voting card for each amendment open for voting).
    `Constitution` is reached from the footer reference links, not the public top nav.
  - Each split form renders as a **ready-to-use A4 sheet**, not a specimen: association letterhead,
    reference/date rule, form code chip, ruled write-on fields, tick-box lists, signature grid and
    seal box. `renderFormMarkdown` (`core/utils/markdown.util.ts`) drives it from a small directive
    DSL in the source markdown (`:: grid`, `:: sign`, `:: lines`, `Label: ____`, `[ ]`).
  - The public `/elections` page opens with a board for the current election: the stage, the accepted
    officials by group (name and role only, no contact details), a turnout line once it may be shown,
    the ballot key fingerprint, and after the result is declared the audit chain head with a link to
    the chain check. `GET api/elections/{id}/board`, anonymous (FR-033). The member election page and
    the mobile election screen show the same officials, and tell a member they are on the roll.
  - The server-rendered forms ER-09, 10, 13, 14, 19, 23, 29, 30 and 31 fill their tables from stored
    records (FR-025). ER-01, 02, 11, 26, 28 and 33 stay generic until their source records exist.
  - API: `GET /api/governance/constitution`, `GET /api/governance/constitution/history`,
    `GET /api/governance/amendments`, `POST /api/governance/constitution/{id}/vote`. For admins:
    `POST /api/admin/governance/amendments`, `GET /api/admin/governance/amendments/{id}/tally` and
    `GET /api/admin/governance/periods/{id}/quorum`. The three admin routes have no screen yet (TODO 84.93).
- **Validations & rules**:
  - One vote per member per version, enforced by a unique `(ConstitutionId, MemberId)` index.
  - Voting opens at least 14 days after the circulation date. An earlier date, or a version name already in
    use, is refused with 409 and nothing is saved.
  - A vote is refused outside the voting dates, and for a member with overdue dues.
  - The tally reports whether two thirds of the votes cast were in favour. It does not adopt the amendment:
    the general meeting does. A proposal stays out of the public history until it is published.
  - The quorum is half of the elected committee members, rounded up. Advisory members are not counted.
  - Voting rights are limited to Founding, Executive and General members (Article III Section K);
    Associate, Honorary and Advisory members may read but not ratify.
  - The published text is the ratified v4.2 document (effective 01 Jul 2026), kept in sync at boot
    by `ConstitutionSeeder` because `EnsureCreated()` never re-seeds an existing database.
  - **Every surface follows the latest ratified version automatically.** No page pins a version:
    the reader renders whichever row is `IsActive`, the landing hero routes to `/constitution`
    rather than to a PDF, and superseded versions stay readable in the history panel with their
    own `PdfUrl`. Republishing is one command — see `docs/CONSTITUTION_PUBLISHING.md`.
  - The letterhead carries **no hardcoded organisational text**: name, crest, address, phone, email,
    motto and founding date (`branding.establishedOn`) all come from `OrgConfigService`, so a
    re-branded deployment prints its own forms without a code change.
  - The sheet is a paper document on both themes: the `--paper-*` tokens are defined once in
    `:root` in `styles.scss` and deliberately have no dark-theme override, so the form is
    ink-on-white on screen and on the printer alike (`@page { size: A4 portrait; margin: 14mm 13mm }`).
- **Dependencies**: Governance service, `ConstitutionSeeder`, in-repo markdown renderer
  (`core/utils/markdown.util.ts`) — no markdown npm dependency.
  `tools/constitution/publish_constitution.py` (PyMuPDF) is a build-time documentation tool, not
  an application dependency.

### 5.1b Election Officials, Rules Freeze and Rules Unlock
- **Business description**: Lets administrators appoint and revoke election officials, and keeps the
  election rules fixed while an election is running, so nobody can change who may count or approve
  during the vote.
- **User roles**: Admin and SuperAdmin (officials panel), SuperAdmin (rules unlock, emergency revoke),
  election officials with the Approve or Count permission (approve an emergency revoke, run a count).
- **Inputs / outputs**:
  - Screens: the Officials panel on each row of `/admin/elections` and the "Officials" bottom sheet on the
    mobile election card; the SuperAdmin-only rules unlock box on `/admin/elections` and the rules unlock
    sheet in the mobile app bar.
  - API: `POST/GET api/elections/{id}/appointments`, `POST api/elections/appointments/{id}/revoke`,
    `POST api/elections/appointments/{appointmentId}/emergency-revoke`,
    `GET/POST api/admin/elections/rules-unlock`, `POST api/admin/elections/rules-unlock/close`,
    `GET api/elections/{id}/readiness` and `POST api/elections/{id}/readiness/attest`.
  - Key fields: persona, member or (name and email), Returning Officer flag, revoke reason, unlock
    reason (20 to 1000 characters) and minutes (1 to 60, default 30).
- **Validations & rules**:
  - Freeze: while any election has an open-polling request waiting for approval, or is in Polling or Counting, the shared election
    settings, ballot and count rules, personas and their permissions, appointments and the ballot key
    cannot change. The API refuses with 409 (`ELECTION_RULES_FROZEN`) and writes an activity row for the
    refused attempt. Reading the audit or monitoring is never locked.
  - Rules unlock: a SuperAdmin with step-up can open one site-wide unlock with a written reason. It lasts
    30 minutes by default and 60 at most. Any SuperAdmin can close it early. Each change it lets through
    is recorded with the unlock id and reason. It never covers a plain appointment revoke.
  - Emergency revoke: while the rules are frozen an official is removed only by an emergency revoke. A
    SuperAdmin with step-up asks, with a reason. Another active official on that election who holds
    Approve approves it, and that person cannot be the requester or the target. SuperAdmin cannot skip
    the approval. With nobody eligible the request is refused. If nobody acts, the request expires, and a
    background sweep every 15 minutes writes the `expired` audit row.
  - Returning Officer: marked by a flag on the appointment. There is one live Returning Officer per
    election. Appointing a new one expires the old row.
  - Count: approving a count does not run it. The requester runs it with the key file. Unless the
    `CountRequesterOnly` org setting (default off) is on, any official with Count other than the approver
    can run it. The executor is recorded (`ElectionCountRun` audit row).
  - Readiness gate before polling (37.12w). The system checks the frozen roll, the ballot order,
    the key, the signed declarations and the polling window. Officials with ChangePhase record the
    mock election, technical audit, decided appeals and paper stock with step-up on the web
    officials dashboard. A request to open polling and its approval answer 400 `POLLING_NOT_READY`
    naming the unmet items. The admin elections page shows the same list read-only, and mobile shows
    it read-only on the officials dashboard. Fewer than 2 live officials holding Approve is a warning
    on the list and does not block.
  - Access ends by itself: declaring the result sets an end date on every appointment, the declared date
    plus `AccessEndsDaysAfterDeclare` days (default 21). After it the permission check, the current-user
    read, login, social login and token refresh stop treating the appointment as live, with no job running.
    A non-member whose only role is ElectionOfficial is then refused at sign-in. A member official keeps
    normal member access and loses only the official role. Archiving the election revokes every
    appointment at once with the reason "Election archived".
  - Vote audit row: the row written when a ballot is cast keeps the device class, OS and browser parsed
    from the user agent. It carries the date only, no time of day. Location by IP is not built.
  - Two identical approval requests cannot both be stored.
  - Member search in the officials panel is admin-only. On mobile an election official sees a note to
    give a name and email instead.
- **Dependencies**: `ElectionFreezeService`, `ElectionApprovalService`, `ElectionAppointmentService`,
  `ExpiredRevokeSweep` hosted service, step-up verification (1.2a). Spec 023, FR-034 to FR-041.
- **Election audit chain and opened ballots**: `ElectionAuditWriter` keeps a hash chain per election in
  `ElectionAuditEntries`; `GET api/elections/{id}/audit/verify` names the first broken entry. After
  Declared, `GET api/elections/{id}/opened-ballots` lists each seat's ballots in an order unrelated
  between seats. Spec 023, FR-048 and FR-049.

### 5.1c Member Ballot
- **Business description**: Lets an eligible member fill in the whole ballot, review it and cast it
  once during polling, on web and mobile.
- **User roles**: Member on the frozen voter roll, with step-up.
- **Inputs / outputs**:
  - Screens: `/member/election` on web, the election screen on mobile.
  - API: `GET api/elections/{id}/ballot`, `POST api/elections/{id}/vote` (returns the tracking code
    and `receiptPdfBase64`).
  - Key fields: seats with candidates and places, `hasVoted`, `isEligible`, `ineligibilityReason`.
- **Validations & rules**:
  - Every seat needs a candidate or an explicit "Abstain on this seat". An untouched seat is undecided and
    keeps review closed. The help line on abstain reads "Your ballot still counts, but no candidate on this seat gets your vote."
  - `isEligible` false shows the reason and locks the paper. Null means the roll is not frozen yet.
    The field only warns. The vote endpoint checks the roll again and refuses an ineligible member.
  - Review shows every seat, with "Abstained" where the voter chose it. Only the confirm sends the
    ballot. A member who has voted sees a locked screen after a reload or on another device.
  - Candidates are listed in an order fixed when the election enters CandidateList, shuffled or by
    name as the `CandidateOrder` setting says. Every voter sees the same order.
  - A seat with more than one place says "Pick up to N" and takes up to that many candidates. A
    further pick is blocked, and abstain clears the seat. The review step and the web printed receipt
    list every name picked.
  - Receipt PDF (37.14o): the server returns it with the vote, with the tracking code, the election
    title and the cast time to the minute in Association time, and no choices. Noto Sans Bengali is
    the fallback font for every election PDF. Web and mobile keep it on the device behind a Download
    receipt button until the election is Archived or the member signs out. If the PDF fails, the vote
    still stands and only the code is returned.
  - The create form asks which rule settles a tie for the last place (drawing lots, a run-off or the
    returning officer's casting vote), each with a one-line description, and takes optional
    scrutiny and withdrawal dates. A missing nomination or polling date, or dates out of phase
    order, are refused.
  - An admin can create an election as a test run. Members and the public do not see it in the
    current-election read, its results, documents and tracking codes answer 404, and declaring it
    puts nobody on the committee. The admin list marks it "Test". It still needs the four recorded
    readiness items before polling.
- **Dependencies**: `ElectionService`, step-up verification (1.2a). Spec 023, FR-011 to FR-014,
  FR-044 to FR-047.

### 5.2 Bulk Member Import & Export
- **Business description**: Excel-to-database bridging for migrating legacy records and exporting registry data.
- **User roles**: SuperAdmin.
- **Inputs / outputs**:
  - Screen: `/admin/members`.
  - API: `POST /api/admin/members/import`, `GET /api/admin/members/import/export`.
- **Validations & rules**:
  - Deduplication: automatic NID/Email collision detection.
  - Auto-provisioning: creation of user accounts with NID-based credentials during import.
- **Dependencies**: Member Import service.

---

## 6. In-App Assistant

The assistant runs entirely on internal data with a rule-based engine — it has no external LLM dependency. The service is structured so a generative provider could be added later without changing its API surface.

### 6.1 Alumni Assistant
- **Business description**: A rule-based assistant that helps members find alumni and information by mapping their questions to internal directory lookups.
- **User roles**: Member.
- **Inputs / outputs**: Screen `/portal/assistant`; API `POST /api/assistant/ask`.
- **Validations & rules**: Intent/keyword classification for years, sectors, and help topics (no generative model call).
- **Dependencies**: Assistant service, Networking service (directory data).

### 6.2 Support Chat
- **Business description**: Real-time support for common queries and system navigation.
- **User roles**: Public, Member.
- **Inputs / outputs**: Screen — floating chat widget; API `POST /api/chat/message`.
- **Dependencies**: Chat service.

---

## 7. Global Content Management (CMS)

### 7.1 News & Notices
- **Business description**: One board for both association news and official notices, discriminated by a `PostType` field on the same `NewsPost` entity. News may carry an image; notices may additionally carry a PDF document. Admins manage both from a single admin screen with a News/Notice tab filter.
- **User roles**: Public (read), Member (may submit *news* articles for approval), Admin (CRUD on both). **Notices are admin-post-only** — the member-facing submit endpoint rejects `PostType.Notice` from non-admins.
- **Inputs / outputs**: Screens `/news` (public + portal feed, tab-filtered; `/news?type=Notice` deep-links the Notices tab from the public nav) and `/admin/news`; APIs `GET /api/news?postType=`, `POST /api/news`, `POST /api/news/upload-image`, `POST /api/news/upload-document` (AdminOnly, PDF, 10 MB).
- **Display**: `/news` defaults to a `.data-table` view (Table/Card toggle), and admin/news does too. The public landing page's "Latest Announcements" preview instead uses a compact feed-list (dot/title/excerpt/date, matching the member dashboard's "Latest News" widget design) rather than a card grid — a deliberate, News-only style exception (2026-08-31).
- **Dependencies**: News service, file storage, file-validation service.

### 7.1a Site Content CMS (About Us / Contact intro)
- **Business description**: Admin-editable content blocks that render the public About Us page and the Contact page intro, so institutional copy changes without a redeploy. Each block is a keyed record (`about-origin`, `about-association`, `about-logo`, `about-objectives`, `contact-intro`) with a title, rich-text body, display order, and active flag. Seeded from the GHCAA Constitution; the public page falls back to its previous static markup if the API returns nothing.
- **User roles**: Public (read active blocks), Admin (CRUD, reorder, activate/deactivate).
- **Inputs / outputs**: Screens `/about`, `/contact`, `/admin/site-content`; APIs `GET /api/site-content?group=` (anonymous), `GET /api/site-content/admin`, `POST`/`PUT /{id}`/`DELETE /{id}` (all AdminOnly).
- **Official Emblem & Flag (2026-08-31)**: `/about`'s static fallback (shown when no CMS blocks exist) now also shows an "Official Emblem"/"Official Flag" card pair, both rendered from the existing `assets/logo.png` — the flag shown centered on a solid white panel per Constitution Article I §7 ("a solid white background with the association's logo positioned prominently in the center"). No separate flag image asset; not admin-editable via CMS (it's a fixed, constitution-derived design, not free-form copy).
- **Dependencies**: SiteContent service, `HtmlSanitizer` (body HTML is sanitized server-side on every write), shared rich-text editor component.

### 7.1b Contact details configuration
- **Business description**: The Contact page's address/phone/email/social panel is driven by `OrgConfig.Contact` rather than hardcoded markup — including an **on-campus address**, a list of phone numbers, and an optional map embed URL, all editable from the SuperAdmin org-config screen and shared by web and mobile.
- **User roles**: Public (read), SuperAdmin (edit).
- **Inputs / outputs**: Screens `/contact`, `/admin/org-config`; API `GET`/`PUT /api/config`.
- **Dependencies**: OrgConfig service. The admin-supplied map URL is treated as untrusted: it passes an allow-list check before the iframe is trusted, and no iframe renders if it fails.

### 7.2 Media Gallery & Albums
- **Business description**: Visual records of association history categorized by events. Members may also create their own albums and upload photos to them; member-submitted albums/photos enter a `Pending` approval queue and only appear publicly once an Admin/SuperAdmin approves them (or are hidden with a rejection reason).
- **User roles**: Public (read approved only), Member (create own albums, upload photos, submit for approval), Admin (CRUD, approve/reject submissions).
- **Inputs / outputs**: Screen `/gallery`; API `POST /api/gallery`, plus member-album and admin approve/reject endpoints under `/api/gallery`.
- **Display**: both `/gallery` (member/public) and `/admin/gallery` default to a `.data-table` view (Table/Card toggle); card view (cover-photo grid) remains available for visual browsing (2026-08-31).
- **Dependencies**: Gallery service, file storage, shared admin-notification/email fan-out on new submissions (see AdminNotificationService).

### 7.3 Theme Management (Special Days)
- **Business description**: Dynamic UI transformation for special occasions (e.g., Independence Day).
- **User roles**: Admin.
- **Inputs / outputs**: Screen `/admin/themes`; API `POST /api/theme/activate`.
- **Contrast check**: the form shows the text contrast on the solid or gradient banner and warns
  below 4.5:1. A gradient is checked at every color it renders, not only at its ends. No check runs
  when an image replaces the banner text. "Use suggested text color" fills the field only on click,
  and only with a color that passes everywhere; if none passes, the field stays as it is. Saved
  colors and the live banner are not changed.
- **Dependencies**: Theme service.

---

## 8. Alumni Programs & Verification

### 8.1 Scholarship & Student-Aid Programme
- **Business description**: Fund → open call → application → blind review → award → disbursement, for scholarships given to schoolchildren (not association members) out of named endowment funds.
- **User roles**: Public (apply, check status), Member (reviewer queue for panel members), Admin/SuperAdmin (funds, calls, shortlist, award, disburse).
- **Inputs / outputs**:
  - Screens: `/scholarships` (call listing, apply form, status check), `portal/scholarships` (reviewer queue), `admin/scholarships` (funds, calls, shortlist, award, disburse).
  - API: `api/scholarships` — public apply and `GET api/scholarships/status/{referenceCode}` are anonymous; member review-queue and admin fund/call/award/disburse endpoints require auth.
  - Key fields: `ScholarshipFund`, `ScholarshipCall`, `ScholarshipApplication` (identified by `ReferenceCode` + email, not a Member record), `ScholarshipDocument`, `ScholarshipReview`, `ScholarshipAward`.
- **Validations & rules**:
  - Applicants are not members: the public application form never creates `Member`/`User` rows.
  - Blind review is enforced at the query layer — `GetApplicationForReviewAsync` projects a DTO that omits `ApplicantName`, `ApplicantEmail`, `ApplicantPhone` and `GuardianName`, exposing only `ReferenceCode`.
  - Marking an award `Paid` writes an idempotent `FinancialRecord` (`RecordType = Expense`, `FinancialCategory = Grant`) and stores its id back on `ScholarshipAward.FinancialRecordId`.
  - A flag column `enableScholarships` exists on `OrgConfigDto`/profile packs, but it is not wired to any runtime feature-flag mechanism — none exists project-wide yet.
- **Dependencies**: `IScholarshipService`/`ScholarshipService`, existing `FileUpload` + `IFileValidationService` path for supporting documents (no new upload plumbing), Financial Ledger service.

### 8.1a Fundraising Campaigns
- **Business description**: Named giving campaigns (a target amount, a story, a live window) that the public can browse and pledge to, with admin-confirmed receipts feeding the same financial ledger as scholarships and reunion fees. Built (`f960d216`), including the member giving-history page and Flutter mobile (browse, detail/pledge, my-pledges); see `docs/TODO.md` item 37.3.
- **User roles**: Public (browse, pledge), Member (pledge, view own giving history), Admin (create/edit campaigns, confirm receipts, manage donor tiers).
- **Inputs / outputs**:
  - Screens: `/campaigns` (public browse + detail by slug), `admin/campaigns` (create, edit, confirm receipts, donor tiers), `member/giving` (own pledge history against `GET api/campaigns/my-pledges`, already built). Mobile: `campaigns_screen.dart` (browse), `campaign_detail_screen.dart` (detail, honour roll, pledge form), `my_pledges_screen.dart`.
  - API: `api/campaigns` — public list/detail/pledge are anonymous; `my-pledges` requires a member; admin CRUD, tier, and receipt-confirmation routes require admin auth.
  - Key fields: `Campaign` (title, slug, story, cover image, target amount, active window), `CampaignPledge` (amount, message, optional member linkage, anonymous flag).
- **Validations & rules**:
  - Progress is calculated from confirmed cash received, not from unconfirmed pledges.
  - Confirming a pledge's receipt writes exactly one linked `FinancialRecord`; repeated confirmation attempts do not create a second ledger row (the same idempotent-confirmation pattern 8.1's award-disbursement flow uses).
  - Anonymous donors show as `Anonymous` in public honour-roll projections; private donor contact fields never appear in public output.
  - `Campaign`/`CampaignPledge` are already in `InitialBaseline`, so the tables exist on a migrated database too. The app still boots via `EnsureCreated()` rather than `MigrateAsync()` — that's `docs/TODO.md` item 37.0, a separate unbuilt swap — but no new Campaigns migration is needed once it lands.
- **Dependencies**: `ICampaignService`/`CampaignService`, Financial Ledger service (`ConfirmPledgeReceiptAsync`).

### 8.2 Oral-History / Legacy Archive
- **Business description**: Recorded memories and testimony from senior alumni, organized into published collections with a searchable transcript for each item.
- **User roles**: Public (read published items), Member (submit items), Admin (curation and moderation).
- **Inputs / outputs**:
  - Screen: `/legacy` (collections → item with transcript), member submission form, admin curation queue.
  - API: `api/archive` — `GET api/archive/public` and `GET api/archive/items/{id}` are anonymous; submission and curation endpoints require auth.
  - Key fields: `ArchiveCollection`, `ArchiveItem` (`Transcript`, `MediaFileUploadId` or `ExternalMediaUrl`, `DecadeTag`).
- **Validations & rules**:
  - An item must carry at least one of `FileUploadId`, `MediaUrl` or `Transcript` to be accepted; a submission with none of the three is rejected.
  - Unpublished items never appear in the public read endpoints.
  - Flag `enableLegacyArchive` exists on `OrgConfigDto`/profile packs but is not wired to any runtime feature-flag mechanism — none exists project-wide yet.
- **Dependencies**: `IArchiveService`/`ArchiveService`, `FileUpload` + `IFileStorageService` for the upload path (external-link path is the default, upload is opt-in).

### 8.3 Public Credential Verification
- **Business description**: Anyone holding a printed ID card or certificate can confirm it is genuine by scanning its QR code or entering its short code.
- **User roles**: Public (verify), Admin (revoke).
- **Inputs / outputs**:
  - Screen: `/verify/:code` plus a code-entry form at `/verify`, rendering a valid / revoked / unknown verdict; admin revocation action on the member detail page.
  - API: `GET api/verify/{shortCode}`, anonymous, rate-limited via `RateLimitPolicies.CredentialVerification`.
  - Key fields: `IssuedCredential` — a 10-character unambiguous-alphabet `ShortCode` (`^[A-HJ-NP-Z2-9]{10}$`), unique per credential.
- **Validations & rules**:
  - The response DTO (`CredentialVerificationDto`) carries only `Valid`, `MemberName`, `MembershipType`, `IssuedOn`, `Status` — no email, phone, address or member id, since the endpoint is publicly enumerable by design.
  - Every generated ID card or certificate records an `IssuedCredential` and embeds a QR code pointing at `/verify/{shortCode}`.
  - Flag `enableCredentialVerification` exists on `OrgConfigDto`/profile packs but is not wired to any runtime feature-flag mechanism — none exists project-wide yet.
- **Dependencies**: `IIDCardService` (extended, not a new parallel service) + `CredentialCodeGenerator`, existing `QRCoder` helper, `LoginRateLimitMiddleware` rate-limit pattern.
- **Election forms** (TODO 37.14n): each official election PDF carries a QR code pointing at `/verify/election/{id}/{formCode}`. The page calls `GET api/elections/{id}/documents/{formCode}/verification`, anonymous and rate-limited by the same policy, which returns the election reference, title and phase and the form code and title, or 404 for an unknown election or code and for a test election. It confirms the record exists; it cannot show that a paper copy was not altered.

---

## Portal Architecture & Scopes

The platform is divided into three operational scopes, each tailored to a distinct set of users.

### 1. Public Portal (the front gate)
Open access for alumni and the general public.
- Landing hub with dynamic sections (purpose, symbolism, EC highlights).
- Real-time stats counters for registered members, batches represented, and events.
- Multi-step registration wizard with NID sanitization, email OTP verification, and Govt. Haraganga College academic validation.
- Public alumni directory with infinite scroll and batch/professional filtering (privacy-governed).
- News feed and event calendar with archival support.

### 2. Member Portal (the alumni hub)
Secured area for approved alumni using membership-number credentials.
- Personal dashboard with membership status and recent activity.
- Alumni assistant (rule-based guided search over alumni by batch, sector, or profession).
- Self-service profile with dynamic privacy toggles and editable academic/professional history.
- Networking engine: peer chat and career (job) hub.
- Financial transparency: membership-due tracking, payment history, and manual payment-proof upload.
- Event participation: registration for alumni events with manual payment handling.

### 3. Admin Command Center (governance & management)
High-privilege portal for the Executive Committee and system administrators.
- Global analytics: membership growth, financial balance, and pending-workflow metrics.
- Membership governance: side-by-side document review, approval-triggered account creation, and soft-delete archive with one-click restore.
- Management suites: EC management, communication hub (segmented bulk email with HTML templates), media gallery CMS, and payment-channel configuration.
- Power tools: Excel bulk import with column mapping, formatted Excel export, and high-speed member lookup by ID/NID.

---

## Developer Experience & Infrastructure

### Data seeding & transformation
- JSON-based seed data (`members.json`, `users.json`) synchronized into the database on first creation.
- Utilities to batch-transform legacy member data (e.g., generating NID-based credentials with BCrypt hashing).

Note: on a brand-new empty database, the runtime builds the schema and applies seed data via EF Core `EnsureCreated()`. On an existing (already-provisioned) database — preprod/production — `MigrationBootstrapper` runs at boot instead: it baselines any migration whose effect already exists in the live schema (without re-running it) and applies genuinely pending migrations for real via the EF migrator, so schema changes shipped as migrations do reach preprod on the next deploy. Editing seed JSON (`HasData`) still does not retroactively update an already-created database — that still requires a runtime syncer like `ConstitutionSeeder` (see `docs/CONSTITUTION_PUBLISHING.md`).

### Technical infrastructure
- Centralized soft-delete architecture using EF Core global query filters — queries never need to check `IsArchived` manually.
- Clean Architecture separation between domain models, application DTOs, and infrastructure services.
- SCSS design system with CSS custom properties for colors, spacing, and glassmorphism tokens; semantic theme tokens flip between fully-styled light and dark modes.
- Branding colors keep text readable in both modes. From the configured primary and accent, the web
  client derives accent text, hover, focus ring and button label colors that reach 4.5:1 on each
  theme's surfaces and on the primary. The accent gradient narrows when its full spread leaves no
  readable label. Mobile picks the button label the same way (`AppTheme.readableTextOn`).

### API & tooling
- `WwwRedirectMiddleware` moves `www.<domain>` to the main domain taken from `AppSettings:ClientUrl`
  (301, or 308 for methods other than GET and HEAD). It does nothing for localhost.
- Swagger/OpenAPI interactive documentation for manual API verification.
- Excel-to-database member import utility with column mapping and auto-generation of missing legacy data.
- File storage abstraction (local storage today, with an interface ready for cloud/S3/Azure expansion).

### White-label / multi-institution support (in progress)
- A second institution runs this same codebase by supplying a profile pack
  (`profiles/<name>/org-config.json`, its own seed data, site text, and assets) instead of editing
  source code. Picked at deploy time by the `ORG_PROFILE` environment variable.
- Branding, contact details, currency, enabled payment gateways, and the bilingual locale pack all
  come from the pack. Left unset, `ORG_PROFILE` defaults to today's hardcoded GHC values, so this
  deployment is unaffected either way.
- `scripts/brand-lint.mjs` scans the codebase for GHC-specific literals that slipped in outside the
  profile pack (warns only, does not block a build yet).
- Not finished yet: 631 real alumni records are still written into committed database migrations,
  which a profile pack cannot override, so a second institution should not actually be deployed from
  this repository until that is fixed (Work Package 62.31/82.31 in `docs/TODO.md`). See
  `docs/INSTITUTION_ONBOARDING.md` for what a deployer needs to know.
