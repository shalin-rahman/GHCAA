# Appendix A — Requirement Tables

These tables list every requirement in short form. The full wording, the acceptance criteria, the
quality-attribute scenarios, the use cases, the specification defects and the data dictionary are in the requirements catalogue delivered
beside this dissertation. Source codes are D document analysis, I interview, O observation, C
competitor analysis and R a dated request. Priorities are M must, S should and C could.

## A.1 Functional Requirements

| ID | The system shall | Source | Pri |
| --- | --- | --- | --- |
| FR-01 | Offer a public multi-step registration wizard that saves progress and validates each step | I, C | M |
| FR-02 | Create an application as *Applied*, show its state and allow only the defined statuses | D, I | M |
| FR-03 | Let members maintain a profile and choose which fields the directory shows | I, D | M |
| FR-04 | Require at least one academic record at the college before submission | D, O | M |
| FR-05 | Provide a searchable directory that returns only disclosed fields | I, C | M |
| FR-06 | Issue each active member a digital identity card with a verifiable code | I, C | S |
| FR-07 | Show each member their tier, status, dues and balance | I, O | M |
| FR-08 | Sign members in by membership number or email, with hashed passwords | I | M |
| FR-09 | Verify email and mobile by one-time code; reset passwords by one-time link | I | M |
| FR-10 | Allow federated sign-in tied to one member record and a complete profile | I, C | S |
| FR-11 | Issue short access tokens and rotating refresh tokens; end sessions on a change of role, status or credentials | D, I | M |
| FR-12 | Hold member functions back until the mandatory profile is complete | O | M |
| FR-13 | Let administrators publish, amend and cancel events, and notify registrants | I | M |
| FR-14 | Let members register for an event and cancel, subject to capacity, deadline and fee | I | M |
| FR-15 | Keep an ordered waiting list and promote from its head | C | S |
| FR-16 | Record attendance by scanning the identity code | I, C | S |
| FR-17 | Keep a photograph gallery for each event | I | C |
| FR-18 | Report registered, waitlisted and attended counts and fees for each event | I | S |
| FR-19 | Raise the admission fee and first subscription on approval | D, O | M |
| FR-20 | Raise the annual subscription for each active member who is not exempt | D | M |
| FR-21 | Record the full particulars, evidence and verifying officer of every payment | O | M |
| FR-22 | Let a member declare an outside payment and hold it until an officer verifies it | I, D | M |
| FR-23 | Queue pending payments and applications by age and flag any older than 30 days | D, O | M |
| FR-24 | Compute standing and flag arrears; leave any status change to an officer, with a reason | D, I | M |
| FR-25 | Issue receipts for verified payments; correct records only by a compensating entry | D, I | M |
| FR-26 | Maintain news and notices with separate authorship rules | D, I | M |
| FR-27 | Accept member news for approval; allow notices only from an authorised officer | D, I | M |
| FR-28 | Let an officer publish, unpublish, pin, edit and archive posts | I | M |
| FR-29 | Send email or SMS to a chosen segment and record its delivery | C, I | S |
| FR-29a | Show a member only their own communication history | I | S |
| FR-29b | Record unavailable and failed provider outcomes | I | S |
| FR-30 | Deliver in-application notifications for events that concern a member | I | S |
| FR-31 | Provide real-time messaging subject to privacy settings | I, C | C |
| FR-32 | Publish the constitution in force by effective date | D, I | M |
| FR-33 | Retain every ratified version of the constitution and its history | D | M |
| FR-34 | Maintain the fifteen-post Executive Committee record and past committees | D | M |
| FR-35 | Open amendment proposals for voting after at least 14 days of circulation | D | M |
| FR-36 | Admit one vote from each eligible member and record the eligibility decision | D | M |
| FR-37 | Report the vote count and the two-thirds threshold without declaring adoption | D | M |
| FR-38 | Maintain the roll of eligible voters for the Election Commission | D | M |
| FR-39 | Support the election from frozen roll and nominations to secret ballot, count and declaration | D, I | M |
| FR-40 | Support non-binding polls that report counts only | I | C |
| FR-41 | Provide a searchable administrative console limited by role and enabled feature | I | M |
| FR-42 | Hold fees, payment channels, limits and contact details as configuration | I, O | M |
| FR-43 | Record who changed a status, a payment or the configuration, and when | O, D | M |
| FR-44 | Archive records and never destroy membership or financial ones | D, I | M |
| FR-45 | Let administrators edit public pages without redeployment | I | S |
| FR-46 | Present a public site with news, office holders, constitution and election information | I, C | M |
| FR-47 | Let administrators select the theme from a configured set | I | C |
| FR-48 | Provide the main member functions in one mobile code base for both platforms | I, C | M |
| FR-49 | Show the identity card on the phone without a network | I | S |
| FR-50 | Compress images on the phone before upload | O | M |
| FR-51 | Discourage screenshots of the identity card and profile where the platform allows | I | C |
| FR-52 | Report a failed network call helpfully and keep the data entered | O | M |
| FR-53 | Let members submit event photographs for approval | R | C |
| FR-54 | Let members post jobs for approval | R | C |
| FR-55 | Mark the college's own academic record by a flag, not by one institution's name | R | S |

## A.2 Non-Functional Requirements

The groups are the characteristics of ISO/IEC 25010:2011 [6].

| ID | Requirement and target |
| --- | --- |
| NFR-F1 | Functional suitability: every Must requirement has an automated test |
| NFR-F2 | Functional suitability: every constitutional rule in the code has a DC entry, and every Must DC is implemented |
| NFR-P1 | Performance: reads within 500 ms at the 95th percentile with 50 concurrent users |
| NFR-P2 | Performance: writes within 1,000 ms under the same load |
| NFR-P3 | Performance: first page interactive within 3 s on a mid-range handset; 500 KB compressed budget |
| NFR-P4 | Performance: displayed images stored at no more than 350 KB |
| NFR-P5 | Performance: directory search within 800 ms at the 95th percentile |
| NFR-C1 | Compatibility: current and preceding versions of Chrome, Firefox, Safari and Edge |
| NFR-C2 | Compatibility: Android 8.0 and iOS 13 or later |
| NFR-C3 | Compatibility: PostgreSQL in production and a file-based engine for tests without source change |
| NFR-U1 | Usability: WCAG 2.1 level AA on member-facing pages [21] |
| NFR-U2 | Usability: a member can register on a handset in one sitting without help |
| NFR-U3 | Usability: System Usability Scale score of at least 68 [29] |
| NFR-U4 | Usability: errors say what happened and what to do next, with no internal detail |
| NFR-U5 | Usability: Bengali text renders correctly in all clients and documents |
| NFR-R1 | Reliability: 99 percent monthly availability |
| NFR-R2 | Reliability: daily production backup and a quarterly restore check |
| NFR-R3 | Reliability: no user action can destroy a membership or financial record |
| NFR-R4 | Reliability: a failed mail or storage service affects only its own function |
| NFR-R5 | Reliability: a vote is recorded at most once, even if it is sent again |
| NFR-R6 | Reliability: the mobile client keeps a rotating error log capped at 256 KB |
| NFR-S1 | Security: OWASP ASVS level 2 where applicable, with every failure recorded [7] |
| NFR-S2 | Security: adaptive password hash with a yearly cost review [39] |
| NFR-S3 | Security: limits of 5 sign-ins a minute, 10 registrations in 5 minutes and 100 API calls a minute |
| NFR-S4 | Security: identity number, mobile and email unique in the database |
| NFR-S5 | Security: a change of credentials, role or status ends all sessions within one request |
| NFR-S6 | Security: no resource reachable without the role or ownership it needs |
| NFR-S7 | Security: uploads checked by type, signature and size and served through an authorising endpoint |
| NFR-S8 | Security: member rich text sanitised on the server before storage |
| NFR-S9 | Security: communication history scoped by the member's own token |
| NFR-M1 | Maintainability: no dependency points from an inner layer to an outer one |
| NFR-M2 | Maintainability: adding a field end to end takes one working session |
| NFR-M3 | Maintainability: the automated suite finishes in under 10 minutes |
| NFR-M4 | Maintainability: one maintainer can run the system, with no manual task more often than monthly |
| NFR-Po1 | Portability: deployable to any container host |
| NFR-Po2 | Portability: environment reproducible from the repository and documented settings |
| NFR-Po3 | Portability: all data exportable in an open format |

# Appendix B — Traceability Matrix

The rows are a representative extract. The first five columns are the author's reading of each
requirement and are kept by hand. A script fills the Test column from the
requirement tags on the backend, web and mobile tests, reports any stale row and checks that
every Must requirement has a tagged test. The package codes are those of Figure 3.2.

| Req | DC / clause | Package | Design element (Ch. 5-8) | Implementation artefact (Ch. 7) | Test (Ch. 9) |
| --- | --- | --- | --- | --- | --- |
| FR-01 | — | P1 | Registration flow, §5.3 | Registration endpoint and application service | RegisterAsync_WithValidData_ShouldCreateMemberAndPaymentHistory (+12 more) |
| FR-02 | DC-08 | P1 | Membership state machine, §5.4 | Membership status transitions | GetStatusAsync_WithInvalidMemberId_ShouldThrowException (+2 more) |
| FR-03 | — | P1 | Masking projection, §8.9 | Field-visibility model and directory projection | GetProfileAsync_WithNonPrivilegedAccess_ShouldReturnMaskedProfile (+2 more) |
| FR-19 | DC-14 | P1 | Approval flow, §5.3 | Obligation raising on approval | ApproveMemberAsync_AwardsPoints_RaisesTheFirstDue_AndRecordsTheChange (+6 more) |
| FR-21 | DC-14 | P4 | Ledger model, §6.5 | Payment and verification records | RecordPaymentAsync_ShouldAddPaymentAndReturnDto (+4 more) |
| FR-25 | DC-14 | P4 | Append-only rule, §5.5 | Receipt generation; reversal entry | Reverse_AddsOppositeEntry_AndLeavesTheOriginalUntouched (+13 more) |
| FR-32 | DC-16 | P6 | Version resolution, §5.5 | Always-current reader | GetActiveConstitutionAsync_ReturnsLatestByEffectiveDate_NotInsertionOrder |
| FR-33 | DC-16 | P6 | Supersede-not-delete rule, §5.5 | Version synchronisation at start-up | ActivateConstitutionAsync_SupersedesPreviousVersion_WithoutDeletingIt |
| FR-36 | DC-03 | P6 | Eligibility rule, §5.5 | Voting eligibility guard | VoteOnConstitutionAsync_AcceptsVotingTierMember (+9 more) |
| FR-37 | DC-13 | P6 | Threshold reporting, §5.5 | Count and threshold report | Tally_ReportsTwoThirds_WithoutPublishingTheAmendment (+1 more) |
| FR-44 | DC-14 | P4 | Archival deletion, §8.10 | Global filter on archived records | DeletePaymentAsync_ShouldRemovePaymentAndLogActivity (+9 more) |
| NFR-S5 | DC-07 | P2 | Session invalidation, §8.3 | Security-stamp check per request | RotateRefreshToken_ReplayOfARotatedToken_RevokesWholeFamilyAndRotatesStamp (+12 more) |
