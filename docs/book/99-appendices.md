# Appendix A — Requirement Tables

This appendix holds the requirements that Chapter 3 specifies. The Source and Pri columns use the
codes of Section 3.3, on the requirements specification: D document analysis, I interview, O observation, C competitor analysis and R a
dated request, then M must, S should and C could.

## A.1 Membership, Registration and Profile

| ID | Requirement | Source | Pri |
| --- | --- | --- | --- |
| FR-01 | The system shall provide a public multi-step registration wizard that captures personal, academic and professional particulars, permits an applicant to save progress and resume, and validates each step before advancing. | I, C | M |
| FR-02 | The system shall create an application in status *Applied* on submission, record the submission timestamp, and expose the application state to the applicant through a status view. Statuses shall be limited to Applied, Active, Inactive by non-payment, Inactive by resignation, Terminated and Rejected. | D (Art. III §E), I | M |
| FR-03 | The system shall allow a member to maintain his own profile and to control, per field, whether that field is disclosed in the directory, with non-disclosure as the default for contact and identity fields. | I, D | M |
| FR-04 | The system shall require at least one academic record at Govt. Haraganga College before an application may be submitted, and shall permit any number of additional academic and professional records. | D (Art. III), O | M |
| FR-05 | The system shall provide a directory searchable by name, batch, academic session, subject, profession and location, returning only fields the owning member has disclosed, except to administrative users. | I, C | M |
| FR-06 | The system shall issue each active member a digital identity card bearing the membership number, photograph, tier and a machine-readable code that resolves to a verification endpoint. | I, C | S |
| FR-07 | The system shall present each member his own standing, comprising membership number, tier, status, dues raised, dues settled and outstanding balance. | I, O | M |
| FR-55 | The system shall identify the institution-defining academic record through a flag evaluated against the active organisation profile, rather than a name specific to one institution, preserving the existing true/false meaning and the first-record rule of FR-04, and shall accept the field's legacy name from a client not yet updated, mapping it to the same stored value. | R | S |

## A.2 Authentication, OTP and Session Management

| ID | Requirement | Source | Pri |
| --- | --- | --- | --- |
| FR-08 | The system shall authenticate members by membership number or registered email address together with a password, storing passwords only as an adaptive salted hash. | I | M |
| FR-09 | The system shall verify a registered email address and mobile number by a single-use, time-limited code, and shall reset a forgotten password by a single-use, time-limited link. | I | M |
| FR-10 | The system shall permit sign-in by a federated identity provider, associating the federated identity with exactly one member record and requiring completion of the member profile before portal access is granted. | I, C | S |
| FR-11 | The system shall issue a short-lived access token and a rotating refresh token, shall support explicit sign-out, and shall invalidate all outstanding sessions for a member when his credentials, roles or status change. | D, I | M |
| FR-12 | The system shall prevent a member whose mandatory profile particulars are incomplete from using member functions other than profile completion, and shall indicate what remains outstanding. | O | M |

## A.3 Events, Registration, Attendance and Gallery

| ID | Requirement | Source | Pri |
| --- | --- | --- | --- |
| FR-13 | The system shall allow an administrator to publish an event with title, description, venue, start and end, capacity, fee and registration deadline, and to amend or cancel it with notification to registrants. | I | M |
| FR-14 | The system shall allow a member to register for a published event, subject to capacity, deadline and any fee condition, and to cancel his registration. | I | M |
| FR-15 | The system shall place registrations beyond capacity on an ordered waiting list and shall promote from the head of that list, in order, when a place is released. | C | S |
| FR-16 | The system shall record attendance by scanning the member's identity code at the venue, and shall reject a code that does not correspond to a valid registration for that event. | I, C | S |
| FR-17 | The system shall maintain a per-event photograph gallery, uploaded by administrators, visible according to the event's publication setting. | I | C |
| FR-18 | The system shall report per event the registered count, the waitlisted count, the attended count and the fee collected. | I | S |
| FR-53 | The system shall permit a member to submit a photograph or album to an event's gallery, and shall hold the submission unpublished until an administrator approves or rejects it, with a recorded reason on rejection. | R | C |

## A.4 Payments, Dues and Financial Records

| ID | Requirement | Source | Pri |
| --- | --- | --- | --- |
| FR-19 | The system shall raise the admission fee and the first annual subscription as ledger obligations at the moment a membership is approved, at the rates then configured. | D (Art. VI), O | M |
| FR-20 | The system shall raise the annual subscription for each active member on the anniversary configured for the purpose, and shall not raise it for members whose tier is exempt. | D (Art. III, Art. VI) | M |
| FR-21 | The system shall record, for every payment, the amount, the date, the channel, the member concerned, the transaction reference supplied by the member, the uploaded evidence, the verifying officer and the verification timestamp. | O | M |
| FR-22 | The system shall permit a member to declare a payment made through an external channel by supplying a transaction reference and uploading evidence, and shall hold that declaration unverified until an officer acts on it. | I, D | M |
| FR-23 | The system shall present administrators a queue of unverified payment declarations and of pending applications, ordered by age, and shall indicate any item older than thirty days. | D (Art. III §E), O | M |
| FR-24 | The system shall compute each member's standing from raised and settled obligations, shall flag arrears, and shall require an administrative act, with a recorded reason, for any change of membership status arising from arrears. | D (Art. X), I | M |
| FR-25 | The system shall issue a downloadable receipt bearing the membership number, the amount, the channel, the reference and the verifying officer, for every verified payment, and shall not permit a verified financial record to be amended or deleted; corrections shall be made by a compensating entry. | D (Art. VI), I | M |

## A.5 News, Notices and Communication

| ID | Requirement | Source | Pri |
| --- | --- | --- | --- |
| FR-26 | The system shall maintain posts of two kinds, news and notice, with a common structure and differing authorship rules. | D (Art. IV), I | M |
| FR-27 | The system shall permit members to submit news items for editorial approval, and shall refuse any member submission of kind notice; notices shall be creatable only by an authorised officer. | D (Art. IV), I | M |
| FR-28 | The system shall permit an officer to publish, unpublish, pin, edit and archive posts, retaining the archived record rather than deleting it. | I | M |
| FR-29 | The system shall permit an officer to compose and dispatch an email or SMS communication to a selected segment of the membership, where a segment may be defined by tier, status, batch or event participation, and shall record the channel, recipient member, delivery status, scope and time. | C, I | S |
| FR-29a | The system shall let a member view only the member's own paginated outbound communication history, including channel, status, scope, message detail and delivery time. | I | S |
| FR-29b | The system shall record unavailable and failed provider outcomes without exposing failure detail on successful history rows. | I | S |
| FR-30 | The system shall deliver in-application notifications for events material to a member, including application decision, payment verification, event promotion from the waiting list, and notices. | I | S |
| FR-31 | The system shall provide member-to-member and member-to-officer messaging in real time, subject to the privacy settings of FR-03. | I, C | C |

## A.6 Governance

| ID | Requirement | Source | Pri |
| --- | --- | --- | --- |
| FR-32 | The system shall publish the constitution to members and to the public, presenting always the version in force by effective date, and shall not require any page or link to name a version. | D (Art. VIII), I | M |
| FR-33 | The system shall retain every ratified version of the constitution with its version identifier, effective date and summary of change, shall present that history, and shall supersede rather than remove a version when a later one takes effect. | D (Art. VIII) | M |
| FR-34 | The system shall maintain the Executive Committee record, comprising the fifteen positions, the holder of each, the term start and end, and whether the position is elected or ex officio, and shall retain past committees. | D (Art. IV) | M |
| FR-35 | The system shall permit an authorised officer to open an amendment proposal for voting, recording the proposing route, the circulation date and the closing date, and shall enforce a minimum circulation period of fourteen days before the vote opens. | D (Art. VIII) | M |
| FR-36 | The system shall admit a vote on an amendment proposal only from a member who is a voting member in good standing at the time of voting, shall admit exactly one vote per eligible member, and shall record the eligibility determination together with the vote. | D (Art. III §B, Art. V) | M |
| FR-37 | The system shall report an amendment vote as the count of votes cast for and against, the number of eligible voters, and whether the two-thirds threshold was met, and shall not itself declare the amendment adopted. | D (Art. VIII) | M |
| FR-38 | The system shall maintain the roll of members eligible to vote at a forthcoming election, derived from tier and standing, and shall make that roll available to the Election Commission in a form that can be published and challenged. | D (Art. V), election regulations | M |
| FR-39 | The system shall support a persisted election workflow for authorized administration, including a frozen voter roll, nominations, secret ballots, counting and declaration, while detailed legal form wording and institutional adoption remain governed by the Election Commission's election documents. | D (Art. V), election regulations, I | M |
| FR-40 | The system shall support non-binding member polls, open to a configurable eligibility set, reporting counts only. | I | C |

## A.7 Administration, Configuration and Site Content

| ID | Requirement | Source | Pri |
| --- | --- | --- | --- |
| FR-41 | The system shall provide an administrative console covering membership, payments, events, posts, communication, governance and configuration, with functions available according to the acting user's role, grouped into named sections with a search over them, and shall hide from an administrator other than the super-administrator any function whose feature is disabled. | I | M |
| FR-42 | The system shall hold operational parameters as configuration rather than in code, including fee amounts, payment channel particulars and instructions, the subscription anniversary, rate limits and contact details, and shall permit an authorised administrator to change them without redeployment. | I, O | M |
| FR-43 | The system shall record every administrative act that changes a member's status, verifies a payment, or amends configuration, together with the acting user and the time. | O, D (Art. VI) | M |
| FR-44 | The system shall implement archival deletion, such that a record marked archived is excluded from ordinary retrieval while remaining recoverable, and shall not permit destructive deletion of membership or financial records through the interface. | D (Art. VI), I | M |
| FR-45 | The system shall permit an administrator to edit the text and images of public informational pages without redeployment. | I | S |
| FR-46 | The system shall present a public site giving the Association's purpose, its office holders, published news and notices, the constitution, election information, a gallery, and a route to apply for membership. | I, C | M |
| FR-47 | The system shall permit an administrator to select the presentation theme from a configured set, applying to the public site and to the member portal. | I | C |

## A.8 Mobile Application Requirements

| ID | Requirement | Source | Pri |
| --- | --- | --- | --- |
| FR-48 | The mobile application shall provide sign-in, profile maintenance, the directory, events, the identity card, payment declaration and notices, from a single codebase for both major platforms. | I, C | M |
| FR-49 | The mobile application shall render the identity card and its machine-readable code without a network connection once the member has signed in at least once. | I | S |
| FR-50 | The mobile application shall capture and compress a photograph or evidence image on the device before upload, to the size limit stated in NFR-P4. | O | M |
| FR-51 | The mobile application shall discourage capture of the identity card and profile screens by screen recording or screenshot where the platform provides the means. | I | C |
| FR-52 | The mobile application shall report an unavailable or failed network operation to the member in terms of what to do next, and shall not lose entered data on failure. | O | M |

## A.9 Job Board

| ID | Requirement | Source | Pri |
| --- | --- | --- | --- |
| FR-54 | The system shall permit a member to post a job or career opportunity, and shall hold the posting unpublished until an administrator approves or rejects it, with a recorded reason on rejection. | R | C |

## A.10 Non-Functional Requirements

The groups are the characteristics of ISO/IEC 25010:2011 [6], with the FURPS+ category in brackets [20].

**Functional suitability** *(Functionality)*

| ID | Requirement and acceptance criterion |
| --- | --- |
| NFR-F1 | Every functional requirement of priority M shall have at least one automated test asserting its principal behaviour. Criterion: coverage demonstrated in Appendix B with no M-priority requirement unmapped. |
| NFR-F2 | No enforced constitutional rule shall exist in the implementation without a corresponding DC entry, and no DC entry of priority M shall be unimplemented. Criterion: the DC column of Appendix B is complete in both directions. |

**Performance efficiency** *(Performance)*

| ID | Requirement and acceptance criterion |
| --- | --- |
| NFR-P1 | Read endpoints shall respond within 500 ms at the 95th percentile under a load of 50 concurrent users on the production tier. |
| NFR-P2 | Write endpoints shall respond within 1,000 ms at the 95th percentile under the same load. |
| NFR-P3 | The web client's initial route shall become interactive within 3 s on a mid-range Android handset over a 3G-class connection, with an initial transfer budget of 500 KB compressed. |
| NFR-P4 | Uploaded images shall be reduced to at most 350 KB before storage, without visible loss at the sizes at which they are displayed. Criterion: applies to images shown in the clients. Payment proofs, certificates, notices and signatures are kept as uploaded. |
| NFR-P5 | Directory search over the full membership shall return the first page within 800 ms at the 95th percentile. |

**Compatibility** *(Supportability)*

| ID | Requirement and acceptance criterion |
| --- | --- |
| NFR-C1 | The web client shall function on the current and preceding major versions of Chrome, Firefox, Safari and Edge. |
| NFR-C2 | The mobile application shall support Android 8.0 and above and iOS 13 and above. |
| NFR-C3 | The persistence layer shall be provider-neutral to the extent that the system runs against PostgreSQL in production and against a file-based engine for development and test without source change. |

**Usability** *(Usability)*

| ID | Requirement and acceptance criterion |
| --- | --- |
| NFR-U1 | The system shall meet WCAG 2.1 level AA for all member-facing pages [21]. Criterion: automated audit clean, plus manual keyboard checks and testing with users. §9.10 records which of these were run. |
| NFR-U2 | Registration shall be completable on a handset in a single sitting by a member without assistance. Criterion: task completion rate and time. No session with members was held, so neither was measured (§12.4). |
| NFR-U3 | The system shall obtain a System Usability Scale score of at least 68, the published average, from member participants [29]. |
| NFR-U4 | Every error presented to a user shall state what happened and what to do next, and shall not expose an internal identifier, stack trace or provider message. |
| NFR-U5 | All member-facing text shall support Bengali content and shall render Bengali script correctly in all clients, including generated documents. |

**Reliability** *(Reliability)*

| ID | Requirement and acceptance criterion |
| --- | --- |
| NFR-R1 | Monthly availability of the production service shall be at least 99 percent, excluding announced maintenance. |
| NFR-R2 | A daily backup of the production database shall be taken and its restoration verified at least quarterly. Criterion: restoration drill recorded in §10.5. The drill has passed; the daily production backup is not yet scheduled. |
| NFR-R3 | No single user action shall be capable of destroying a membership or financial record; archival deletion per FR-44 shall be the only deletion available through the interface. |
| NFR-R4 | A failed external dependency, being mail delivery or file storage, shall degrade the affected function only and shall not prevent authentication or read access. |
| NFR-R5 | A vote cast by an eligible voter shall be recorded at most once, even if the casting request is submitted more than once. Criterion: the ballot is written in one serializable transaction, and a unique index stops a write that races past the check; a replay is rejected with an already-voted error. |
| NFR-R6 | The mobile client shall keep a rotating on-device log of recent API errors and app events, so a crash can be diagnosed from the device. Criterion: the log is capped at 256 KB and its tail is attached to the in-app error report. |

**Security** *(Functionality, security sub-characteristic)*

| ID | Requirement and acceptance criterion |
| --- | --- |
| NFR-S1 | The system shall satisfy OWASP ASVS level 2 for the control families applicable to it [7], with every non-conformance recorded rather than omitted (§8.11). |
| NFR-S2 | Passwords shall be stored using an adaptive hash with a cost parameter reviewed annually [39]. |
| NFR-S3 | Authentication attempts shall be limited to 5 per minute per source, registration to 10 per 5 minutes, and general API access to 100 per minute. |
| NFR-S4 | National identity number, mobile number and email address shall each be unique across members, enforced in the database and not only in application code. |
| NFR-S5 | A change of a member's credentials, roles or status shall invalidate all outstanding sessions for that member within one request. |
| NFR-S6 | No resource shall be retrievable by a user not entitled to it by role or ownership. Criterion: the authorisation test suite of §9.8 exercises each protected endpoint with an unentitled principal. |
| NFR-S7 | Uploaded files shall be validated by declared type, actual content signature and size, stored outside the web root, and served only through an authorising endpoint. |
| NFR-S8 | Member-supplied rich text shall be sanitised on the server before storage. |
| NFR-S9 | A member's request for their own communication history shall be scoped by the identity in their own token, never by a client-supplied id, and another member's history shall be reachable only under the administrative policy. |

**Maintainability** *(Supportability)*

| ID | Requirement and acceptance criterion |
| --- | --- |
| NFR-M1 | The dependency rule shall hold: no compile-time dependency shall point from an inner layer to an outer one. Criterion: architecture test in §9.4 fails the build on violation. |
| NFR-M2 | A routine change of the kind catalogued in §9.12, being the addition of a field to an existing entity end to end, shall be completable by the maintainer within one working session. |
| NFR-M3 | The automated suite shall run to completion in under 10 minutes on the integration runner, so that it is actually run. |
| NFR-M4 | The system shall be operable by one maintainer with no on-call obligation, and shall require no scheduled manual intervention more often than monthly. |

**Portability** *(Supportability)*

| ID | Requirement and acceptance criterion |
| --- | --- |
| NFR-Po1 | The system shall be deployable to any container host, with no dependency on a proprietary platform service that lacks a substitutable equivalent. |
| NFR-Po2 | A complete environment shall be reproducible from the repository and a documented set of configuration values, with no undocumented manual step. |
| NFR-Po3 | The Association's data shall be exportable in full in an open format on demand. |

## A.11 Quality-Attribute Scenarios

Each scenario has the six parts of Bass, Clements and Kazman [13].

| ID and NFR | Source | Stimulus | Artefact | Environment | Response | Response measure |
| --- | --- | --- | --- | --- | --- | --- |
| QAS-01<br>NFR-P1 | Member | Opens the directory listing | API and database | Production, 50 concurrent users | Returns the first page | ≤ 500 ms at p95 |
| QAS-02<br>NFR-P3 | Prospective member | Requests the public home page on a mid-range handset over 3G | Web client | Cold cache | Page becomes interactive | ≤ 3 s; ≤ 500 KB transferred |
| QAS-03<br>NFR-S5 | Administrator | Terminates a membership while that member holds a valid access token | API, session store | Normal operation | The member's next request is rejected | Within one request; no successful authenticated call after the act |
| QAS-04<br>NFR-S6 | Signed-in member | Requests another member's payment record by identifier | API access check | Normal operation | Access refused, attempt recorded | 0 unauthorised disclosures across the enumerated protected endpoints |
| QAS-05<br>NFR-R4 | Mail provider | Becomes unavailable for 30 minutes | Notification component | Production | Sign-in and reads continue; queued mail is retried or reported | 0 failed sign-ins attributable to the outage |
| QAS-06<br>NFR-M2 | Maintainer | Adds one field to an existing entity through to both clients | Whole stack | Development | Change completed with the suite green | ≤ 1 working session; file-touch count reported in §9.12 |
| QAS-07<br>NFR-M1 | Maintainer | Introduces a dependency from the domain layer onto the persistence layer | Build | Continuous integration | Build fails with the violation named | Detected on the first run, before merge |
| QAS-08<br>NFR-F2 | Examiner | Asks which code enforces the constitutional restriction on who may vote | Source and specification | Review | A single traced location is produced | Trace from Art. III §B to DC-03 to FR-36 to a named test |
| QAS-09<br>NFR-R2 | Maintainer | Loses the production database | Backup and restore procedure | Disaster | Service restored from backup | ≤ 4 hours; ≤ 24 hours of data lost |
| QAS-10<br>NFR-U1 | Member using a screen reader | Completes registration | Web client | Assistive technology | Registration completed unaided | No level AA violation on the registration route |
| QAS-11<br>NFR-R5 | Voter | Resubmits a vote for an election already voted in | Election API, voter roll | Production | Second submission is rejected; the first vote stands unchanged | 0 ballots with more than one recorded vote per voter per election |

## A.12 Use-Case Descriptions

These are the four highest-value cases of Figure 3.4.

| Use case | Actor and requirements | Main flow | Exceptions | Postcondition |
|---|---|---|---|---|
| UC-01 Submit membership application | Guest; FR-01, FR-02, FR-04 | The applicant completes the wizard (personal particulars, one college record, one professional record, photograph), reviews a summary and submits. Each step is validated on advance. | Duplicate national identity number, mobile number or email is refused with the reason; a missing mandatory particular blocks the step; an oversized image is compressed or refused (FR-50). | An application in Applied status is in the queue of FR-23, and the applicant holds a tracking reference. |
| UC-02 Approve or reject an application | Admin; FR-19, FR-23, DC-06, DC-08 | The administrator opens the queue, checks the particulars and evidence, assigns a tier and approves. The system issues the next `GHC-[Year]-[Serial]` number, sets Active, raises the first subscription and notifies the applicant. | A tier needing a committee decision (DC-06) cannot be assigned by one administrator. Rejection records a reason. | An active member with the first subscription outstanding, or a rejected application, with the act logged. |
| UC-03 Declare an external payment | Member; FR-21, FR-22 | The member picks an obligation, pays outside the platform, then records amount, channel, date and reference and uploads evidence. The declaration is queued as unverified. | Invalid or oversized evidence is refused with guidance; a lost connection keeps the entered data (FR-52). | An unverified declaration exists and the standing shows the payment as pending. |
| UC-08 Open an amendment proposal for voting | EC Member; FR-35, DC-13 | The officer records the proposal, its route (committee or a petition of twenty percent of voting members), its circulation date and the voting window. The system makes it visible to eligible voters on opening. | A window opening less than fourteen days after circulation is refused; an overlapping open proposal on the same article is warned, not refused. | An open proposal with a recorded circulation date and window. |

## A.13 Specification Defects Found by the Formal Technical Review

The log identifiers are those of the review described in Section 3.8, on requirements validation.

| Log ID | Class | Defect in the specification | Disposition |
| --- | --- | --- | --- |
| COV-002 | Inconsistency | FR-04 requires a Govt. Haraganga College record before submission but did not say at which layer the rule binds. The rule was implemented in the application service and omitted from the request validator, so a violating submission surfaced as an internal error rather than a rejected field | FR-04 restated to make the rule a submission precondition, binding at the boundary; validator gap logged as still open |
| COV-001 | Omission | The same rule was specified for the profile-update path only. Nothing in the specification said whether it also governed the registration path, and no falsifying condition had been stated for that path | Scope of FR-04 made explicit across both paths; the missing test is recorded as an open coverage gap, not as a passing check |
| COV-003 | Omission | FR-01's thirteen mandatory particulars were specified as a completeness rule, but the specification did not state what should happen on an attempt to approve an incomplete application | Approval precondition stated explicitly; negative case remains untested and is logged as such |
| COV-004 | Omission | The registration fee was specified as payable before approval without stating the effect of its absence at the moment of approval | Same treatment as COV-003; gate specified, negative case logged as open |
| P3-F2 | Omission | Idle-session expiry was implemented in both clients and in neither the specification nor the API. No requirement stated whether inactivity is a client concern or a server one | Not resolved. Carried as a known gap for the reason given in §3.8 |

## A.14 As-Built Domain Specifications

The counts were taken on 26 September 2026.

| Spec | Domain | User stories | Functional requirements | Open clarifications |
| --- | --- | --- | --- | --- |
| 012 | Membership lifecycle and authentication | 8 | 33 | 2 |
| 013 | Profile, family and identity files | 6 | 22 | 4 |
| 014 | Events, news, gallery and content | 5 | 40 | 2 |
| 015 | Payments and finance | 5 | 66 | 1 |
| 016 | Networking and careers | 3 | 28 | 1 |
| 017 | Communication | 6 | 31 | 3 |
| 018 | Governance, elections and polls | 5 | 40 | 2 |
| 019 | Assistant | 2 | 7 | 2 |
| 020 | Platform and operations | 7 | 45 | 3 |
| | Total | 47 | 312 | 20 |

## A.15 Process Specifications

These are the four Level 2 processes of Section 5.2.2 that carry a rule.

| Process | Input | Logic | Output |
| --- | --- | --- | --- |
| 4.1 Declare payment | Reference, evidence file | Validate file type/size (NFR-P4); create unverified `PaymentHistory` row | Declaration in verification queue |
| 4.3 Amount match | Declared amount, originating `MembershipDue` | Equality comparison; no short-circuit on `amount > 0` (BR-13) | Match / mismatch decision |
| 1.2 Review application | Application record, `AppliedDate` | Flag if `AppliedDate` older than 30 days (DC-08) | Prioritised review queue |
| 6.2 Sync constitution | `Seed/constitution.json`, current `Constitutions` table | Insert unknown version; refresh changed text; supersede prior | Exactly one `IsActive` row |

## A.16 Data Stores

These are the stores drawn in Figure 5.1, with the main entities behind each.

| Store | Represents | Backing entities |
| --- | --- | --- |
| D1 Member Records | Identity, standing, history | `Member`, `AcademicRecord`, `ProfessionalRecord`, `MembershipHistory`, `User` |
| D2 Financial Records | Dues, declarations, ledger | `MembershipDue`, `PaymentHistory`, `FinancialRecord`, `PaymentConfiguration` |
| D3 Content and Events | Public and member content | `AlumniEvent`, `EventRegistration`, `NewsPost`, `EventGallery`, `SiteContent`, `JobOpportunity` |
| D4 Governance Records | Constitution, committee, votes | `Constitution`, `AmendmentVote`, `ECPeriod`, `ECMember`, `Poll`, `PollVote` |

# Appendix B — Traceability Matrix

The rows are a representative extract. The first five columns are the author's reading of each
requirement and are kept by hand. A script fills the Test column from the
requirement tags on the backend, web and mobile tests, reports any row that no longer agrees and checks that
every Must requirement has a tagged test.

| Req | DC / clause | Use case | Design element (Ch. 5–6) | Implementation artefact (Ch. 7) | Test (Ch. 9) |
| --- | --- | --- | --- | --- | --- |
| FR-01 | — | UC-01 | Registration sequence, §5.4 | Registration endpoint and application service | RegisterAsync_WithValidData_ShouldCreateMemberAndPaymentHistory (+12 more) |
| FR-02 | DC-08 | UC-01, UC-02 | Membership state machine, §5.4 | Membership status transitions | GetStatusAsync_WithInvalidMemberId_ShouldThrowException (+2 more) |
| FR-03 | — | UC-04 (profile) | Masking projection, §8.9 | Field-visibility model and directory projection | GetProfileAsync_WithNonPrivilegedAccess_ShouldReturnMaskedProfile (+2 more) |
| FR-19 | DC-14 | UC-02 | Approval flow, §5.4 | Obligation raising on approval | ApproveMemberAsync_AwardsPoints_RaisesTheFirstDue_AndRecordsTheChange (+3 more) |
| FR-21 | DC-14 | UC-04 | Ledger model, §5.4 | Payment and verification records | RecordPaymentAsync_ShouldAddPaymentAndReturnDto (+4 more) |
| FR-25 | DC-14 | UC-04 | Append-only rule, §5.5 | Receipt generation; reversal entry | Reverse_AddsOppositeEntry_AndLeavesTheOriginalUntouched (+13 more) |
| FR-32 | DC-16 | UC-07 | Version resolution, §5.5 | Always-current reader | GetActiveConstitutionAsync_ReturnsLatestByEffectiveDate_NotInsertionOrder |
| FR-33 | DC-16 | UC-07 | Supersede-not-delete rule, §5.5 | Version synchronisation at start-up | ActivateConstitutionAsync_SupersedesPreviousVersion_WithoutDeletingIt |
| FR-36 | DC-03 | UC-09 | Eligibility rule, §5.5 | Voting eligibility guard | VoteOnConstitutionAsync_AcceptsVotingTierMember (+9 more) |
| FR-37 | DC-13 | UC-08, UC-09 | Threshold reporting, §5.5 | Count and threshold report | Tally_ReportsTwoThirds_WithoutPublishingTheAmendment (+1 more) |
| FR-44 | DC-14 | UC-02, UC-04 | Archival deletion, §6.5 | Global filter on archived records | DeletePaymentAsync_ShouldRemovePaymentAndLogActivity (+9 more) |
| NFR-S5 | DC-07 | UC-02 | Session invalidation, §8.3 | Security-stamp check per request | RotateRefreshToken_ReplayOfARotatedToken_RevokesWholeFamilyAndRotatesStamp (+12 more) |

# Appendix C — Data Dictionary

These are the columns that carry a business rule. The EF Core model snapshot in the repository lists every column.

| Table | Column | Type | Constraint | Purpose |
| --- | --- | --- | --- | --- |
| Members | Email | string | Unique index | One of the identifiers used to sign in |
| Members | NID | string | Unique index | National identity number, 10, 13 or 17 digits |
| Members | MobileNo | string | Unique index | 11-digit mobile number |
| Members | Status | enumeration | Composite index with IsArchived | Drives the state machine of Figure 5.6 |
| AmendmentVotes | ConstitutionId, MemberId | integers | Composite unique index | BR-02, one vote for each member on a version |
| AmendmentVotes | EligibilityBasis | string | None | FR-36, why the voter was admitted |
| EventRegistrations | EventId, MemberId | integers | Composite unique index | Prevents a duplicate registration |
| PaymentHistories | TransactionId | string | Unique index | Prevents one declared payment being credited twice |
| PaymentHistories | GatewayPaymentId | string | Unique index | Prevents one gateway callback being credited twice |
| FinancialRecords | PaymentHistoryId | integer | Unique index | One ledger entry for each payment |
| FinancialRecords | ReversesRecordId | integer | Unique index | BR-07, an entry is reversed once |
| RefreshTokens | TokenHash | string, 64 characters | Unique index | SHA-256 hash; the token itself is never stored |
| OrganizationConfigs | ConfigJson | text | None | The whole configuration document, §6.5.2 |
| Constitutions | IsActive | boolean | None in the database | One active version, kept true by the code, §6.5.2 |
