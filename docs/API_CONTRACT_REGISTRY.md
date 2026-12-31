# API Contract Registry

A changelog of changes to the API surface: what changed, when, and whether the
Web and Mobile clients were updated to match. Add an entry here whenever a
route, request DTO, or response DTO changes — see the "Add a new API
endpoint" row in `docs/PROJECT_MAP.md`'s Impact Guide and the workflow note
in `.github/copilot-instructions.md`.

This complements ADR-0005 (`docs/adr/0005-no-api-versioning-compatibility-rule-instead.md`),
which sets the *rule* for how endpoints may change (additive only, never
remove or rename). This file is the *record* of each time that rule was
applied — one entry per change, so a client left behind is visible at a
glance.

### 2027-01-01 — scholarship review routes; GET, POST and DELETE /api/scholarships/admin/reviewers
- Change: `GET review-queue` and `GET` and `POST applications/{id}/review` now answer 403 to a member who is not an admin or a current reviewer. Any member could use them before. An admin with no member record can read and gets 401 on the POST. New AdminOnly routes: `GET admin/reviewers` lists `{ memberId, fullName, membershipNumber, appointedAt, canReview }`; `POST admin/reviewers` takes `{ memberId }` and answers 200, 404 for an unknown member, 409 for a member who is not active or is already a reviewer; `DELETE admin/reviewers/{memberId}` answers 204, or 404 when the member is not a reviewer.
- Reason: TODO 84.110, who may review scholarship applications (owner, 2027-01-01).
- Web: no change needed. No screen calls these routes yet (TODO 84.65, the scholarships admin page).
- Mobile: no change needed. The app does not call these routes.

### 2026-12-31 — POST /api/scholarships/admin/awards
- Change: sending a different amount for an award that is not yet paid or cancelled now updates it. For a paid or cancelled award the route answers 409. Before, the new amount was ignored and the reply was a success.
- Reason: code review of 2026-12-31.
- Web: no change needed. No screen calls the route yet (TODO 84.65, the scholarships admin page).
- Mobile: no change needed. The app does not call the route.

### 2026-12-31 — POST /api/ledger/{id}/reverse; PUT and DELETE /api/ledger/{id} removed
- Change: the ledger is append-only. `POST /api/ledger/{id}/reverse` (SuperAdmin, step-up) takes `{ reason }` (3 to 400 characters), adds a second entry that cancels the first and answers 200 with it. 404 for an unknown entry; 409 when the entry was already reversed, is itself a reversal, or belongs to a payment (delete the payment instead). Reversing a pledge or scholarship entry puts the pledge or award back to unpaid. `PUT` and `DELETE /api/ledger/{id}` are gone. `FinancialRecord` gains `paymentHistoryId` and `reversesRecordId`, both ignored when a client sends them on `POST /api/ledger`. A verified payment posts one linked entry, and `DELETE /api/financials/payment/{id}` posts a reversal of it.
- Reason: TODO 84.109. FR-25, BR-07.
- Web: the ledger page has a Reverse action with a reason in place of edit and delete.
- Mobile: no change needed. The app has no ledger screen.

### 2026-12-31 — POST /api/financials/{id}/verify, PATCH /api/financials/update-status/{id} removed
- Change: verify answers 409 when the member has open dues and none equals the declared amount. The admin rejects the payment with a reason and the member declares it again, one payment per due. A member with no open due can still be verified. The deprecated `PATCH update-status/{id}` is removed; verify and reject replace it.
- Reason: TODO 84.109. BR-13.
- Web: the pending payments page shows the server's message; the last caller of the old route moved to verify.
- Mobile: no change needed. The app has no verify screen.

### 2026-12-31 — POST /api/admin/members/{id}/reactivate, MemberSummaryDto.hasArrears
- Change: reactivate needs a body `{ reason }` (3 to 500 characters) and answers 400 without one. Every status change that needs a reason now writes a `MembershipHistories` row. The member list rows gain `hasArrears`, true when a due is unpaid past its date. Approval raises the first annual subscription, due on the usual annual date or 30 days after approval, whichever is later.
- Reason: TODO 84.109. FR-19, FR-23, BR-06.
- Web: `AdminService.reactivateMember` sends the reason, but no screen calls it yet. The member list shows an Arrears badge.
- Mobile: no change needed. The app does not call the route.

### 2026-12-31 — amendment and quorum routes, POST /api/governance/constitution/{id}/vote
- Change: `POST /api/admin/governance/amendments` opens a proposal for voting (409 when a rule refuses it, such as under 14 days of circulation). `GET /api/admin/governance/amendments/{id}/tally` answers the count and whether two thirds is met. `GET /api/admin/governance/periods/{id}/quorum` answers the elected members, the advisors left out and the number required. `GET /api/governance/amendments` lists proposals for members. The vote route now answers 404 for an unknown proposal, 409 when voting is not open or the member has voted, and 403 for a member in arrears or in a tier without a vote. It answered 400 for all of these before.
- Reason: TODO 84.109. FR-35 to FR-37, BR-01, BR-14.
- Web: the governance page lists each amendment open for voting and takes the vote. Opening a proposal, the tally and the quorum have no screen; they belong with TODO 84.93.
- Mobile: the constitution tab of the governance screen does the same.

### 2026-12-31 — GET /api/elections/{id}/voter-roll, founding-check-missing
- Change: `GET /api/elections/{id}/voter-roll` (staff with `ManageVoterRoll`) lists the frozen roll as `{ membershipNumber, fullName, isEligible, ineligibilityReason, frozenAt }`. It never says who voted. 404 for an unknown election. `POST /api/elections/{id}/nominations/{nominationId}/scrutinise` with `accepted: true` answers 409 `founding-check-missing` for President, General Secretary and Treasurer unless the candidate is a Founding Member or the founding-member item of the checklist is ticked. The checklist can now be ticked for a late filing on a reopened seat.
- Reason: TODO 84.109. FR-38, DC-10.
- Web: the elections page has a "Download voter roll" button; the scrutiny screen shows a message for the new code.
- Mobile: the scrutiny sheet shows a message for the new code. The roll download is on the web only.

### 2026-12-31 — sign-in rate limit
- Change: `POST /api/auth/login`, `google`, `facebook` and `authenticator/setup-with-password` answer 429 after 5 requests a minute from one address. The limit was 10. The other auth routes stay at 10.
- Reason: TODO 84.109. NFR-S3.
- Web: no change needed.
- Mobile: no change needed.

### 2026-12-31 — GET /api/elections/{id}/key-copies, own row for every official
- Change: the route no longer needs `SetBallotKey`. An official with that permission still gets every row. Any other official gets only their own, or an empty list. Each row gains `isMine`.
- Reason: TODO 37.14a. A second key holder could not see the row they have to confirm.
- Web: the officials dashboard key card (S31).
- Mobile: no screen calls this route yet.

### 2026-12-31 — GET /api/admin/elections/purge-candidates, POST /api/admin/elections/{id}/purge, GET /api/admin/elections/{id}/purge-record
- Change: new routes, all admin with step-up. `purge-candidates` lists `{ electionId, title, declaredOn }` for elections declared more than ten years ago and not yet purged. `POST {id}/purge` takes no body and answers 202 with a pending `PurgeBallotData` approval; 404 no election; 409 under ten years or already purged. A second person answers it through the existing approve route: a live election approver who was not appointed by the requester, directly or through others, or a SuperAdmin when there is no such approver. The approve route answers 403 to anyone else, saying which rule refused them. `POST {id}/purge` also needs the Approve permission on that election, checked like the other election permissions. The audit verify route counts purged entries in its total. `GET {id}/purge-record` answers `{ electionId, title, declaredOn, requestedByUserId, requestedBy, approvedByUserId, approvedBy, purgedAt, summary { ballotsCast, spoiled, ballotsPerSeat, rowsDeleted, auditChainHead } }`, 404 when not purged. `ElectionApprovalAction` gains `PurgeBallotData`. Public results keep their ballot totals after a purge.
- Reason: TODO 37.14f, plan session S30.
- Web: not yet. The screen and the approval label come in S32; until then a pending purge approval shows no label.
- Mobile: not applicable.

### 2026-12-30 — paper-count routes, POST /api/admin/elections/{id}/declare-uncontested, isUnopposed
- Change: `POST /api/elections/{id}/paper-count` takes `{ issued, unused, spoiled }` (staff, step-up, `Count` permission) and answers 204. It is open in Polling and Counting, and a new entry replaces one that is not approved. 400 for negative numbers, unused plus spoiled above issued, or another phase; 409 once approved; 404 no election. `POST /api/elections/{id}/paper-count/approve` (staff, step-up, `Declare` permission) answers 204, or 409 when the caller entered the counts or nothing is waiting. `GET /api/elections/{id}/paper-count` (staff, step-up, `ViewDashboard`) answers `{ issued, unused, spoiled, enteredByUserId, enteredAt, approvedByUserId, approvedAt }`, 404 when none. `POST /api/admin/elections/{id}/declare-uncontested` (`Declare` permission) answers 202 with the pending approval and a second official approves it through the existing approve route; 409 when a seat is contested, 400 outside CandidateList or with no unopposed seat. The count route now refuses with 400 while entered paper counts are unapproved. A seat with one accepted nomination is left off the ballot, and a ballot that names it is refused. `ElectionResultDto` and `PublicSeatResultDto` gain `isUnopposed` (additive). `ElectionApprovalAction` gains `DeclareUncontested`.
- `POST /api/elections/{id}/paper-count/approve` takes `{ issued, unused, spoiled }`, the figures the approver checked. It answers 409 `paper-changed` if the entry no longer matches.
- Also: `POST /api/elections/{id}/paper-count` answers 409 `already-recorded` once results exist. Setting the phase to Campaign is refused when candidates were accepted but no seat is contested. Declaring an uncontested election answers 409 while a seat is reopened for late nominations or a late filing is undecided. The count statement shows 0 abstentions for an unopposed seat.
- Reason: TODO 37.1p. Spec 023 FR-023 and FR-024.
- Web: not yet. The screens, the `isUnopposed` display and the `DeclareUncontested` approval label come in S32; until then the pending-approval list shows no label for it.
- Mobile: not yet, S33.

### 2026-12-23 — POST /api/admin/elections/{id}/polling-extension, AdminElectionDto extension fields
- Change: `POST /api/admin/elections/{id}/polling-extension` takes `{ hours, reason }` (staff with the phase permission, step-up). It answers 202 with the pending approval, and a second official approves it through the existing approve route. Refusals: 404 no election; 409 not in Polling, polling already closed, extensions used up (the reply names "Void and rerun an election" in the officials handbook), or a request already pending; 400 no reason, under one hour, or over the election's hour limit. On approval the closing time moves, the count goes up, every eligible voter gets one notice and both steps are audited. `AdminElectionDto` gains `pollingExtensionCount`, `maxPollingExtensions`, `maxExtensionHours` and `nominationReopenDays` (all additive).
- Reason: TODO 37.12y. Spec 023.
- Web: not yet. The request form and the new closing time on the board come in S31.
- Mobile: not applicable.

### 2026-12-23 — POST /api/elections/{id}/key-copy/confirm, GET /api/elections/{id}/key-copies, ballot-key holders
- Change: `POST /api/admin/elections/{id}/ballot-key` takes an optional `holderAppointmentIds` next to `publicKey`. Without the configured number of distinct holders it answers 400 (wrong count, a holder named twice, no live appointment in this election, or a candidate, proposer or seconder as holder). `POST /api/elections/{id}/key-copy/confirm` (staff, step-up, no body) lets a named holder confirm their own copy: 204, 403 for anyone else, 409 if already confirmed, 404 for an unknown election. `GET /api/elections/{id}/key-copies` (staff, `SetBallotKey` permission) lists `{ appointmentId, holderName, recordedAt, confirmedAt, destroyedAt }`. Readiness gains the item `key-copies`, so polling stays shut until every copy is confirmed.
- Reason: TODO 37.14a. Spec 023.
- Web: not yet. The holder picker and the confirm button come in S31 and S33, so the web client still sends no holders and its key replacement is refused until then.
- Mobile: not applicable.

### 2026-12-21 — GET /api/networking/organizations/public, OrgConfig Features.EnablePublicOrganizations
- Change: new anonymous route. Optional `sector` and `limit` queries. Answers `PublicOrganizationDto[]` (`name`, `sector`, `location`, `memberCount`), the same groups and order as `GET /api/networking/organizations` but with no member details. It returns at most 100 rows, whatever `limit` asks for. It answers 404 unless the new OrgConfig flag `Features.EnablePublicOrganizations` is on. The flag is off by default in both profile packs. Additive only.
- Reason: TODO 100.23. Owner asked for employers and member counts on the public directory and landing page, behind a setting, with the list of names kept to signed-in members.
- Web: `NetworkingService.getPublicOrganizations` and the shared `<app-public-organizations>` section on the landing page (six rows) and the public directory. Each count links to `/portal/directory?view=orgs&org=<name>`, so a visitor signs in first. The portal directory opens its Organisations view from those query params. `OrgConfig.features.enablePublicOrganizations` added.
- Mobile: `OrgConfig.enablePublicOrganizations` parsed, no screen uses it.

### 2026-12-21 — GET /api/networking/organizations
- Change: new members-only route. Optional `sector` query. Answers `OrganizationDirectoryDto[]` (`name`, `sector`, `location`, `members` as `OrganizationMemberDto[]` with `id`, `fullName`, `membershipNumber`, `designation`, `photoPath`). It groups the current professional records of active, unarchived members by organisation name, ignoring case. Blank, "Unknown" and "N/A" names are left out. Sector and location are the most common value in each group. Sorted by member count, then name. Additive only.
- Reason: TODO 100.22. Owner asked for an organisations view in the portal directory.
- Web: `NetworkingService.getOrganizations` and the Organisations tab on the directory. `MemberSummary.companyName`, which the API never sent, is now `organizationName`, and `location` is added.
- Mobile: no change. The app does not call the route.

### 2026-12-17 — POST /api/admin/elections/{id}/seats/{seatId}/reopen-nominations, recount decision approval, consent refusal, seat DTO
- Change: additive, with two behaviour changes. `POST api/admin/elections/{id}/seats/{seatId}/reopen-nominations` (ManageSetup, step-up) opens nominations for one seat and answers 200 `{nominationsReopenedUntil}`. It answers 404 for an unknown election or seat and 409 with the reply as detail: `wrong-phase` (outside Scrutiny, Withdrawal and CandidateList), `seat-has-candidate` (a nomination is already accepted), `reopen-too-late` (the new end would pass `PollingOpensOn`; the roll has no freeze date field, so the polling start is the limit). The period is `Election.NominationReopenDays`, else OrgConfig `Elections.NominationReopenDays` (default 3). While it runs the seat takes nominations and scrutiny decisions in those phases. `GET` seats now carry `nominationsReopenedUntil` (null when not reopened).
- Change: `POST api/admin/elections/{id}/recounts/{recountId}/decide` now always needs a second official. The first call answers 202 with the pending approval (action `DecideRecount`, new last value of `ElectionApprovalAction`, stored under the recount id); the second official's approval records the decision. The action is not in the OrgConfig `TwoPersonActions` list and cannot be switched off. A second request for a seat with an undecided request answers 409 `recount-pending` on `POST .../recounts`. A decision already recorded stays 409 `already-recorded`. Audit: `RecountDecisionRequested`, then the existing decision entry on approval.
- Change: `POST api/elections/{id}/nominations/{nominationId}/scrutinise` with `accepted: true` answers 409 `consent-missing` when `Nomination.ConsentAt` is empty. A rejection is still allowed. New audit entry `NominationsReopened`.
- Reason: TODO 37.1p (recount, consent, reopen), plan session S26. No schema change; the columns came with S24.
- Web: no change yet (S32); the recount screens must handle the 202 and the new 409 codes. Mobile: no change yet (S33), same for `election_form_records_sheet.dart`.

### 2026-12-17 — POST/GET /api/elections/{id}/conflicts, and 409 conflict codes on nominate, scrutinise, add candidate, appoint, accept
- Change: additive. `POST api/elections/{id}/conflicts` (ElectionStaff) takes `{appointmentId, nominationId, relation}` (relation: Spouse, Parent, Child, Sibling, Proposer, Seconder) and answers 204. It answers 400 for an unknown relation, 403 for another official's appointment without the AppointOfficials permission, and 404 when the appointment or nomination is not in that election. A repeated declaration is a 204 and writes nothing. `GET api/elections/{id}/conflicts` (ViewDashboard) lists `{id, appointmentId, officialName, nominationId, relation, declaredAt}`. Nominate, scrutinise, add candidate (admin), appoint and accept can now answer 409 with the problem detail set to one of `conflict-actor-candidate`, `conflict-actor-proposer`, `conflict-actor-seconder`, `conflict-actor-declared`, `conflict-nominee-is-official` or `conflict-appointee-is-nominee`.
- Reason: TODO 37.16e, plan session S25. Each declaration writes a `ConflictDeclared` audit entry.
- Web: no change yet (S32). Mobile: no change yet (S33).

### 2026-12-17 — POST /api/admin/elections, PUT /api/admin/elections/{id}/form-details, GET /api/config (ElectionSettingsDto)
- Change: additive. The create and edit election requests take three optional limits for that election: `maxPollingExtensions`, `maxExtensionHours` and `nominationReopenDays`. Null means "use the OrgConfig default" and is stored as null. A value above the OrgConfig default answers 400 with the reply `limit-above-default` ("A limit cannot be above the organisation default."). A negative or zero value is rejected by validation (extensions at least 0, hours and days at least 1). The OrgConfig election section gains `keyCopyCount` (2), `maxExtensionHours` (24), `maxPollingExtensions` (2) and `nominationReopenDays` (3). The form-details audit entry records the three limits.
- Reason: TODO 37.14d, plan session S24. Migration `20261217100000_ElectionF2` adds the columns and the tables the later election sessions use (conflict declarations, key copies, paper counts, purge records) and sets the audit entry foreign key to Restrict, so an election with audit entries cannot be deleted. No route uses the new tables yet.
- Web: no change yet. The election models do not send the three limits.
- Mobile: no change yet.

### 2026-12-27 — POST /api/admin/members/import/preview (new), POST /api/admin/members/import (whole-file refusal)
- Change: preview is additive; import is breaking. Preview takes the same form fields and policy as import and writes nothing. It answers 200 with `{ columns: [{ key, header }], rows: [{ rowIndex, cells }], errors: [{ rowIndex, columnKey, message }], canCommit }`. `cells` is an array in the same order as `columns`. A column key is the mapping target, or the file header when the column is not mapped. `rowIndex` counts data rows from 1, and 0 means the error is about the whole file. Preview answers 400 for an unknown extension or an empty file. Import now answers 400 `{ errors }` and saves nothing when any row has an error, including payment errors. Before, it saved the good rows and skipped the bad ones. Values the server fills in by itself still do not block. A date of birth, year, gender, blood group, membership type or category that cannot be read is an error; before, it was dropped. Dates are `dd-MM-yyyy`, `dd/MM/yyyy`, `yyyy-MM-dd` or a date cell. Blood groups may be written as `A+` or `O-`. A default value now also applies to gender, blood group, category and a new member's membership type.
- Reason: TODO 88.5, plan session S17. Spec 008 FR-6.
- Web: the import modal lists the refused rows with sheet row, column and message. The editable preview grid comes in S18.
- Mobile: no change. The mobile app has no import screen.

### 2026-12-16 — POST /api/elections/{id}/nominations/{nominationId}/photo, POST /api/elections/nominations/{nominationId}/photo/approve, POST /api/elections/nominations/{nominationId}/photo/reject
- Change: additive, with one ignored field. The nominee uploads a candidate photo as multipart field `photo` (an image, at most 5 MB) while the election is in its Nomination phase. The reply is `{ photoPath, photoStatus }` and the photo waits as `Pending`. A new upload after a decision goes back to `Pending`. Errors: 400 for a bad file, phase closed, or a rejected or withdrawn nomination; 403 when the caller is not the nominee; 404 when the nomination is not in that election; 409 when an official decided the photo while it was uploading. Approve and reject need ElectionStaff, step-up and the DecideNominations permission on the election. Both take `{ photoPath, reason? }`, where `photoPath` is the photo the official looked at (required, so approve has a body too). Reject answers 400 "Give a reason for rejecting the photo." without a reason; the reason is at most 500 characters. Both answer 409 when no photo is pending, and 409 when the stored photo is no longer the one named or another official decided it first. Each decision writes one election audit entry with the photo path. `NominationViewDto` gains `photoPath` and `photoStatus` (`None`, `Pending`, `Approved`, `Rejected`); staff see both, others see them only once approved and get `None` before that. Ballot and public candidate list show the approved nomination photo, else the member's profile photo. `photoPath` in the nomination request body is now ignored.
- Reason: TODO 37.16h, plan session S22. Migration `20261216130000_AddNominationPhotoApproval` sets photos on Declared or Archived elections to Approved and the rest to Pending.
- Web: no change yet. The web nomination model still has `photoPath`; S23 adds the upload and the official's decision buttons.
- Mobile: no change yet. `election_service.dart` reads `photoPath` from nominations; S23 adds the upload.

### 2026-12-16 — POST /api/admin/members/import (row counts)
- Change: additive. The response gains `tables`, a list of `{ table, inserted, updated, skipped }` with one entry for each of `Members`, `AcademicRecords`, `ProfessionalRecords`, `PaymentHistories`, `Users` and `UserRoles`, in that order. `successCount`, `failureCount` and `errors` stay. A run is now one database transaction. If a write fails, nothing from the run is kept, `successCount` is 0, every table shows 0 inserted and 0 updated, and `errors` names the row and says nothing was saved. Photos are stored only after the commit; if that step fails, the members stay and `errors` says their photos could not be stored. A row whose NID is already the username of another account is skipped with an error instead of failing the run. A missing Member role stops the run before any write. `Members.skipped` counts rows rejected before saving. An existing role link or payment counts as skipped, and so does a payment whose transaction ID belongs to another member.
- Reason: TODO 88.2 and 88.3, plan session S16.
- Web: the import modal stays open after the call and shows the counts in a table with the messages below it; Done closes it. Before, it closed on any reply.
- Mobile: no change. The mobile app has no import screen.

### 2026-12-16 — POST /api/admin/members/import
- Change: additive. The upload may be a `.csv` file as well as `.xlsx`, with the same headers and column map. CSV is read as UTF-8 with or without BOM and allows quoted fields. Any other extension answers 400, and an empty or missing file answers 400 "No file uploaded". A CSV one over 10 MB or one with NUL bytes (UTF-16 included) answers 400. Four new optional mapping targets add one payment row per member: `PaymentAmount`, `PaymentTransactionId`, `PaymentDate` (`dd-MM-yyyy`, `dd/MM/yyyy` or `yyyy-MM-dd`, read day first) and `PaymentCategory` (default `MembershipFee`). An imported payment is `Pending` with method `ManualReceipt` and note "Imported", so an admin verifies it. With no transaction ID the server makes `IMPORT-<NID>-<yyyyMMdd>`. A rerun adds no second payment, academic, professional, user or role row. A row whose membership number belongs to another member, or repeats one used earlier in the file, is skipped with an error. Response shape unchanged.
- Reason: TODO 88.1, plan session S15.
- Web: no change yet. The import modal still accepts `.xlsx` only and offers no payment targets; recorded for S16 to S18 in the 88.1 entry.
- Mobile: no change. The mobile app has no import screen.

### 2026-12-15 — GET /api/config, PUT /api/config (WorkflowDto)
- Change: additive. `workflow` gains `dueReminderLeadDays` (int, default 14, 0 to 365) and `eventReminderLeadDays` (int, default 2, 0 to 60). A value out of range answers 400. 0 turns that reminder off. No route changes; the new daily `ReminderSweep` reads both.
- Reason: TODO 84.81, plan session S14.
- Web: no change. The model does not list the fields, but the settings save spreads the stored `workflow` object, so the values survive a save.
- Mobile: no change. The mobile config model reads named keys only and never writes the config.

### 2026-12-15 — POST /api/admin/comm/send-batch/preview, POST /api/admin/comm/send-batch, GET /api/admin/comm/batches/{id}
- Change: `POST send-batch/preview` is new. It takes the same body as `send-batch` (`passingYears`, `templateCode`), sends nothing, and answers 200 `{ recipients, optedOut }` from the same member query the send uses. `send-batch` now answers **202** instead of 200, with `{ batchId, recipients, skipped, message }`. It writes one batch row and one recipient row per member who may get the mail, and a background worker (`MailBatchWorker`, every 10 seconds, 50 rows at a time) sends them. An unknown template answers 400 on both routes. `GET batches/{id}` is new and answers 200 `{ id, status, recipients, pending, sent, failed, skipped, createdAt, completedAt }`, or 404. `status` is `Queued` until no row is waiting, then `Completed`. `recipients` counts the queued rows; `skipped` adds the members left out at queue time to rows skipped at send time (archived or opted out since). A row that was being sent when the server stopped is marked failed and not sent again, so no member gets the mail twice. The `send-type` and `send-custom` messages now say "sent" instead of "queued", since those routes still send inside the request.
- Reason: TODO 100.4, plan session S113.
- Web: the Broadcast tab calls the preview first and shows the counts in a confirm dialog; nothing is queued until Send is pressed. After that it polls `batches/{id}` and shows a progress bar until `Completed`. The toast names the opted-out count (closes the last part of 100.3).
- Mobile: no change. The mobile admin area has no batch email screen.

### 2026-12-15 — POST /api/elections/{id}/declare, POST /api/elections/approvals/{approvalId}/approve
- Change: no route or DTO change. A new 409 Problem reply with `code` `COMMITTEE_REFUSED`. A declare now seats each winner through the same checks as a manual committee assignment. When a winner is no longer an Active member, or the committee position is already full or held, nothing is declared and `detail` names the cause, such as "Nothing was declared. B could not join the committee: Member 1 is held by A. End their term first. Fix that, then declare again." The election stays in Counting. On the approve route the approval stays open, so the same request can be approved again once the cause is fixed. There is no override: a SuperAdmin ends the holder's term, reactivates the member or restores the position, then declares again.
- Reason: TODO 37.16g, plan session S21.
- Web: no change needed. Declare already shows `detail`, and the HTTP interceptor shows it on approve.
- Mobile: the admin election screen showed "Action failed: DioException ..." around the reason; it now shows the reason alone. The officials approvals screen already showed `detail`.

### 2026-12-14 — GET /api/unsubscribe, POST /api/unsubscribe/undo, POST /api/admin/comm/send-batch, send-type, send-custom
- Change: two new anonymous routes under the `unsubscribe` rate-limit policy (20 calls per IP in 15 minutes). `GET /api/unsubscribe?token=` turns one kind of mail off for the member named in the signed token and answers 200 `{ kind, subscribed: false }`. `POST /api/unsubscribe/undo` with body `{ token }` turns it back on and answers 200 `{ kind, subscribed: true }`. Using the same token again gives the same answer. A changed, unknown, empty or missing token (no query value, no body, or no `token` in the body), or one for a member who is gone, answers 400 Problem with `code` `UNSUBSCRIBE_TOKEN_INVALID`; `token` is optional in the schema so a missing one gets that code rather than a validation error. Tokens have no expiry. The three send routes are additive: their 200 body gains `skipped` (int), the number of members left out because they turned that kind of mail off. Account security mail (OTP, password reset, family link request and accepted), payment receipts, election notices and membership status mail are always sent. Other mail now carries a "Stop getting emails like this" footer link to `{PortalBaseUrl}/unsubscribe?token=`. `PUT` profile now saves `notifyRelevantUpdates`; before, it was dropped.
- Reason: TODO 100.3, plan session S111. The Notify flags were saved but no email send read them.
- Web: S112 added the public `/unsubscribe` page, which calls the GET once on open and offers Undo, and an "Email Preferences" section on the profile with all five flags. The skipped count on the admin compose page moved to plan session S113, which rebuilds that screen.
- Mobile: S112 added an "Email Preferences" section to profile edit with all five switches; they save through the existing profile update.

### 2026-12-07 — GET /api/events/{id}/participants
- Change: no route or DTO change. Rejected registrations are now left out of the list, as cancelled ones already were. The list now matches `participantCount`, which already skipped both.
- Reason: found during TODO 84.80 (plan session S12); the list had shown a member whom an admin turned down.
- Web: no change needed; the events page shows whatever rows come back.
- Mobile: does not call this route.

### 2026-12-05 — POST /api/events/registrations/{id:int}/cancel, event registration status
- Change: new route for any signed-in member, no body. It answers 204 when the member's own registration is cancelled, 403 for someone else's registration or a user with no member account, 404 for an unknown registration, and 409 (Problem, reason in `detail`) when it is already cancelled or rejected. `EventRegistrationStatus` gains `Cancelled` as its last value, so registration rows and `my-registrations` can now carry the string "Cancelled". A cancelled registration no longer counts in `participantCount` on the event routes and is left out of `GET /api/events/{id}/participants`. When the cancelled registration held a place and the event has room, the oldest waitlisted one of that event (archived members skipped) moves up: to Pending on a paid event, to Approved on a free one. POST /api/events/admin/approve-registration now answers 409 for a cancelled registration, for approve and reject alike. POST /api/events/register still answers 409 "already registered" for a member who cancelled, because one row per member and event is a unique index.
- Reason: TODO 84.80, plan session S12.
- Web: done 2026-12-08 (plan session S13). `EventsService.cancelRegistration` posts to the route. My Participations shows a Cancel action on Pending, Approved and Waitlisted rows, a confirm that adds the refund caution on a paid event, and the "Cancelled" label. A register again after a cancel shows the API's 409 reason.
- Mobile: done 2026-12-08 (plan session S13). `EventsService.cancelRegistration` posts to the route and keeps the 409 reason. The event details screen shows the member's own registration with the same Cancel action and caution.

### 2026-11-28 — GET /api/financials/pending
- Change: additive. `PendingPaymentDto` gains `memberArchived` (bool). `memberName` is now filled for a member who was archived after paying; before, it was null.
- Reason: TODO 84.105, plan session S134. Owner chose to keep these payments in the list and name the member.
- Web: the admin pending payments page shows an Archived tag next to the name.
- Mobile: no admin review screen, so no change.

### 2026-11-27 — GET /api/financials/my-history, POST /api/financials/{id}/reject
- Change: additive. `PaymentHistoryDto` gains `rejectionReason` (string or null), so the my-history rows and the transaction snapshot carry it. POST `{id}/reject` now stores the trimmed reason in the new `PaymentHistories.RejectionReason` column and leaves `notes` as the member wrote it; it no longer appends " | reason" to `notes`. A gateway failure keeps `rejectionReason` null.
- Migration `20261127120000_AddPaymentRejectionReason` adds the column and fills it for payments already rejected, from the reason in each payment's latest "Payment Rejected" activity row. When `notes` ends with exactly " | reason" (or equals the reason), that suffix is removed so the reason does not show twice. A malformed activity row is skipped. A payment rejected with no activity row keeps the reason in `notes` and gets no `rejectionReason`. Down writes the reason back into `notes` before the column goes.
- Reason: TODO 84.92, plan session S11. The clients had been splitting the reason out of `notes` on " | ", which broke when the member's own note or the reason held that text.
- Web: member payments page and admin pending payments page (`/admin/payments-pending`) done in S11; the payments page reads `rejectionReason`.
- Mobile: `LedgerEntry.rejectionReason` reads the field; the financial portal shows it on a failed row. No admin review screen on mobile.

### 2026-11-27 — PUT /api/admin/members/{id}, all routes on a server error
- Change: no route or DTO change. A request that fails no longer stores the changes it made before the throw: the error log write clears the request's change tracker before saving its row. A PUT /api/admin/members/{id} refused by the Lifelong Patron rule, the academic record rule or a committee seat check leaves the member and the membership change history as they were.
- Reason: TODO 84.104, plan session S133.
- Web: no change needed.
- Mobile: `AdminService.updateMember` now rethrows, and the profile edit screen shows the server's `detail` for a refused admin save.

### 2026-11-27 — GET /api/financials/pending, POST /api/financials/{id}/verify, POST /api/financials/{id}/reject, PATCH /api/financials/update-status/{id}
- Change: three new AdminOnly routes for reviewing declared payments. GET `pending` returns the Pending payments, oldest first, as `PendingPaymentDto[]` (`id`, `memberId`, `memberName`, `dueId`, `amount`, `transactionReference`, `proofPath`, `submittedAt`). POST `{id}/verify` sets the payment Completed and answers 200 `{ dueId }`. POST `{id}/reject` takes `{ reason }`, sets the payment Failed, appends the trimmed reason to `notes` and answers 204. Both answer 404 for an unknown id and 409 when the payment is not Pending; reject answers 400 when the reason has fewer than 3 visible characters or more than 500. Both record the acting admin, write an activity row and notify the member with the `PAYMENT_STATUS_UPDATED` template (`Status` is `Completed` or `Failed`; reject adds `Reason`).
- A payment row has no due link. `dueId` is the one unpaid, unlinked membership due of the same member and amount, and only for a MembershipFee payment; it is null when none or several fit. Verify marks that due paid and links it, and leaves dues alone when `dueId` is null. Verify answers 200 with a body, not the 204 the plan card asked for, so the admin can see whether a due was settled. `submittedAt` is the payment's `PaidAt`, because the row keeps no created time.
- Verify claims the payment and the due in one transaction. A due already linked to another payment is never relinked, so a second payment of the same amount gets `dueId: null`.
- Reject's 400 is a validation problem with the message under `errors.Reason`, whether the empty or short reason was caught by the DTO rules or by the visible-character check.
- Deprecated, and removed on 2026-12-31: `PATCH /api/financials/update-status/{id}`. It wrote no activity row and never touched a due. New callers use verify or reject.
- Reason: TODO 84.92, plan session S10.
- Web: done in plan session S11, see the my-history entry above.
- Mobile: done in plan session S11 for the member view only, see the my-history entry above.

### 2026-11-27 — PUT /api/profile, POST /api/auth/register, PUT /api/admin/members/{id}
- Change: a broken academic record rule now answers 400 with the reason in `detail`. The rules are: at least one record, the first record is the configured college, and only the first record is the institutional one. PUT /api/profile and POST /api/auth/register answered 500 for these; PUT /api/admin/members/{id} answered 409. A refused profile save no longer stores the NID or any other field the request carried. "The institution name is not configured" stays a 500. No shape change.
- Reason: TODO 84.103, plan session S132.
- Web: no change needed. The global interceptor toasts `detail` for the profile, registration and admin member pages.
- Mobile: profile edit and registration already show the server reason. `AdminService.updateMember` swallows every error and returns false, as it did for the old 409; tracked in TODO 84.104.

### 2026-11-25 — GET /api/elections/{id}/print-records
- Change: new route (ElectionStaff, `Count` and `ManageSetup`, no step-up) that lists an election's filled print records, newest first, as `ElectionFormPrintRowDto[]` (`id`, `formCode`, `printedAt`, `printedByRole`, `phaseAtPrint`, `revokedAt`, `revokeReason`). 404 for an unknown election, 403 without both permissions. Additive only; the revoke route does not change.
- Reason: TODO 37.16i, plan session S05.
- Web: `ElectionsService.getPrintRecords` and `revokePrint`; the "Print records" section on the admin elections page lists the rows and revokes one with a reason.
- Mobile: `ElectionService.getPrintRecords` and a read-only "Print records" sheet on the election management screen. No revoke on mobile.

### 2026-11-25 — GET /api/elections/print-records/{printId}/verification, GET /api/elections/{id}/documents/{formCode}, GET/PUT /api/config
- Change: the print verification route now has its own `PrintVerification` rate limit instead of sharing `CredentialVerification`. It answers 429 after `elections.printVerifyLimit` checks (default 60) per IP in `elections.printVerifyWindowMinutes` (default 15). Hitting it no longer uses up the ID card check at `GET /api/verify/{shortCode}`, which keeps its 30 per 15 minutes. `ElectionSettingsDto` gains `printVerifyLimit` (int, 1 to 1000) and `printVerifyWindowMinutes` (int, 1 to 1440). A filled download by the same official of unchanged content (same election, form and content hash, not revoked) now returns the existing print record and its QR code instead of adding a row; a revoked record is never reused. This replaces "two prints of the same content give two records" in the 2026-11-12 entry.
- Reason: TODO 37.16k, plan session S04.
- Web: `ElectionSettings` and `DEFAULT_ELECTION_SETTINGS` carry the two fields; the settings page spreads the server values, so a save keeps them. No screen edits them yet.
- Mobile: no change. `OrgConfig` reads only the election fields it shows, and the 429 is handled like any other.

### 2026-11-13 — POST /api/auth/register, POST /api/events/register
- Change: a refused request now answers with a status and the reason in `detail` instead of a 500 with no detail. POST /api/auth/register answers 409 "Member with same Email, NID, or Mobile already exists." for a duplicate application. POST /api/events/register answers 409 with the reason when the member is already registered, the event is members only, inactive, not open yet, closed, ended or full, and 404 for an unknown event. Success replies do not change. The services throw `RequestConflictException` (a subclass of `InvalidOperationException`) for these cases, and only that type is mapped; any other fault still reaches `ExceptionMiddleware` as a 500.
- Reason: TODO 84.102, found while writing the membership and event walkthroughs.
- Web: the registration page leaves the message to the global interceptor toast and no longer adds a second, generic one; the event registration form shows the reason inline through `serverErrorMessage`.
- Mobile: `AuthService.register` already returned the server message. `EventsService.registerForEvent` keeps it in `lastRegisterError`, and the events list and event detail screens show it in place of the old guess.

### 2026-11-12 — GET /api/elections/{id}/documents/{formCode}, GET /api/elections/print-records/{printId}/verification, POST /api/elections/{id}/print-records/{printId}/revoke
- Change: each filled print now stores a record (table `ElectionFormPrints`) with the SHA-256 of the printed content, the printer's role and the phase. Its QR code holds only the record's random id and opens `verify/form/{printId}`. Two prints of the same content give two records with the same hash. A filled print before the phase that produces the form answers 409 (for example ER-29 before Counting). Blank prints store nothing and keep the old QR target. The new anonymous `GET .../print-records/{printId}/verification` answers `ElectionFormPrintVerifyDto` (`id`, `reference`, `electionTitle`, `formCode`, `formTitle`, `printedAt`, `printedByRole`, `phaseAtPrint`, `contentHash`, `revoked`, `revokedAt`), or 404 for an unknown id or a test election. Rate limited by the `CredentialVerification` policy. The new revoke route (ElectionStaff, step-up, `Count` and `ManageSetup`) takes `{ reason }` (3 to 500 characters) and answers 204, 404 for a record outside that election, or 409 if already revoked. It writes the `FormPrintRevoked` audit entry. The 409 on the document route is the only change a current client can see.
- Reason: TODO 37.14t. Owner decision 2026-11-12: random id in the QR code, stored hash, no signing key.
- Web: `ElectionFormPrintVerifyDto`, `API_ENDPOINTS.ELECTIONS.VERIFY_PRINT` and `ElectionsService.verifyPrint`, shown by the page at `verify/form/:id` (`public/verify/form-print`). `public/elections` names the phase on a 409 from a filled print. No revoke screen yet.
- Mobile: no change. The app does not print forms or call these routes.

### 2026-11-06 — POST /api/jobs, PUT /api/jobs/{id} (CreateJobDto); GET /api/securefiles content type
- Change: `CreateJobDto` now answers 400 when Title or CompanyName is missing, or when a field is over its cap: 200 for title, company and location, 4000 for description and requirements, 256 for email, 500 for link. Secure file downloads now send `image/webp` for a `.webp` file, and the correct type for `.xlsx`, where both used to send `application/octet-stream`.
- Reason: TODO 84.56 (server part) and 84.58.
- Web: no change. A 400 still shows the fixed "Failed to post opportunity." message; the follow-up is tracked under 84.56.
- Mobile: no change. A 400 shows nothing, because `JobService.postJob` returns false; the follow-up is tracked under 84.56.

### 2026-11-06 — GET /api/admin/members/{id}/credentials, POST /api/verify/{shortCode}/reissue, POST /api/verify/{shortCode}/revoke
- Change: two new admin routes. `GET /api/admin/members/{id}/credentials` lists a member's codes as `IssuedCredentialDto` (memberId, shortCode, credentialType as a string, issuedOn, expiresOn, isRevoked, revokedReason, revokedOn), newest first, or 404 for an unknown member. `POST /api/verify/{shortCode}/reissue` takes `{ reason }`, revokes the old code if it is still live, and answers 200 with the new `IssuedCredentialDto`; a blank reason is 400 and an unknown code is 404. If the member already holds a newer valid code of the same type, it answers 409 with a problem body and issues nothing. The existing revoke route now needs a recent step-up. Its body DTO is renamed from `RevokeCredentialRequest` to `CredentialActionRequest`; the JSON shape `{ reason }` is unchanged, and the reason is capped at 500 characters. Revoke and reissue each write a `CredentialRevoked` or `CredentialReissued` activity entry with the admin as actor.
- Reason: TODO 84.68. Owner asked for Revoke and Reissue on the web admin member page.
- Web: `MemberCredentialsComponent` on the admin member detail, through `CredentialVerificationService` and `API_ENDPOINTS.CREDENTIALS`. The step-up prompt comes from the global interceptor.
- Mobile: no change. The app only calls `GET /api/verify/{shortCode}`, which is unchanged. `docs/api/swagger.json` still names `RevokeCredentialRequest` until it is regenerated.

### 2026-11-04 — MemberSummaryDto, MemberProfileDto (GET /api/networking/search, committee, public profile, admin member list, own profile, assistant)
- Change: both DTOs gain `batchLabel`, a string or null. It lists every college record, earliest year first, as "HSC (Science) 2001 / BSc (Physics) 2004". A record with no degree shows only its year; a record with no year goes last. It is null when the member has no college record. `MemberProfileDto` also gains `passingYear` and `degree` from the earliest college record. Existing fields are unchanged. The public listing now shows degree and subject inside the label, not only the year.
- Reason: TODO 84.70. The owner asked for the full batch line everywhere a batch is shown, with the earliest college year first.
- Web: the shared `batch` pipe (`core/pipes/batch.pipe.ts`) shows the label, then the year, then a fallback. Used by the directory, governance, landing preview, admin member list, assistant, profile and digital ID.
- Mobile: `AppUtils.batchText` does the same for the directory and committee screens.

### 2026-10-31 — POST /api/roles/users/{id}/unlock, GET /api/roles/users
- Change: new route. A SuperAdmin ends a user's login lock and authenticator lock early. It needs a recent step-up and answers 204, or 404 for an unknown user. Each unlock writes an `AccountUnlockedByAdmin` activity entry. `GET /api/roles/users` gains `lockedUntil`, set only while the login lock is still running. It does not show an authenticator lock.
- Reason: TODO 84.51, plan Part D. A locked admin used to wait out the timer or need a database edit.
- Web: `admin/roles` shows an unlock button on a locked user, asks for confirmation, then reloads the list.
- Mobile: `PermissionsMatrixScreen` shows the same button on the user card through `RolesService.unlockUser`. The step-up prompt comes from `StepUpInterceptor`.

### 2026-10-31 — PUT /api/profile
- Change: a member can now set or change their own NID. It must be 10, 13 or 17 digits after spaces are removed, and must not belong to another member. A bad or taken NID answers 400 with the reason in `detail`. It used to answer 500. Route and DTO shape are unchanged.
- Reason: TODO 84.51, plan Part C.
- Web: `member/profile` makes the NID field editable with the same pattern. The interceptor shows `detail`, and the page no longer adds a second "check your network" toast.
- Mobile: `ProfileEditScreen` checks `MemberRules.nidPattern` before sending and shows the server's `detail` when the save is refused.

### 2026-10-31 — POST /api/auth/authenticator/setup-with-password
- Change: a wrong password now counts toward the login lockout. The fifth wrong try locks the account for `Constants.Login.LockoutMinutes` minutes, and a locked account answers 423 with code `ACCOUNT_LOCKED` before the password is checked. Request and success response are unchanged.
- Reason: TODO 84.49, plan Part B. Without this the route allowed unlimited password guesses.
- Web: `authenticator-settings` shows `detail` under the password field.
- Mobile: `AuthenticatorScreen` shows `detail` through `ApiException.serverMessage`.

### 2026-10-31 — PUT /api/config
- Change: `workflow.defaultMembershipType` must name a `MembershipType` value, any case. An unknown name, a number, an empty string or null answers 400 with the reason in `detail`, and nothing is saved. A valid name is stored in the enum's spelling, so `associate` saves as `Associate`. Route and DTO shape are unchanged.
- Reason: TODO 34.D20. A typo used to save, and every new member then got `General`.
- Web: `admin/org-config` shows the field as a dropdown of `MEMBERSHIP_TYPE_OPTIONS`.
- Mobile: not applicable. Mobile has no org settings editor.

### 2026-10-27 — GET /api/elections/{id}/candidate-list
- Change: new anonymous route returns accepted candidates by seat, with name, photo, statement and ballot order, only from CandidateList onward. It answers 404 before finalization and for test elections. Proposer, seconder and consent data are not included.
- Reason: owner request 2026-10-27; spec 023 FR-051, TODO 37.16c.
- Web: `ElectionsService.getPublicCandidateList` renders the list on the Elections & Forms public board after CandidateList.
- Mobile: no public election board screen uses this route.

## Current endpoint surface

The full route list lives in one place and this file doesn't duplicate it
line by line: `GHCAA.Web/src/app/core/constants/app.constants.ts`, the
`API_ENDPOINTS` constant (currently ~40 routes across Admin, Auth, Events,
Gallery, News, Financials, Messaging, Governance, Polls, and more). The
Flutter side calls the same routes from `GHCAA.Mobile/lib/**/*_service.dart`
files, without a matching constants file — when adding an endpoint there,
check `API_ENDPOINTS` first so the two clients agree on the literal path.

The CI pipeline (`.github/workflows/ghcaa-ci-standard.yml`) already runs an
API contract snapshot comparison against `docs/api/swagger.json`
(`docs/api/diff_swagger.py`) — that catches an accidental breaking change.
This registry is the complementary manual record: it captures *why* a change
was made and *which client picked it up*, which a snapshot diff can't tell.

## Entry format

One entry per endpoint change, newest first:

```
### YYYY-MM-DD — <endpoint path or DTO name>
- Change: <what changed — new field, new route, deprecated field, etc.>
- Reason: <why>
- Web: <updated in <file> | not applicable | pending>
- Mobile: <updated in <file> | not applicable | pending>
```

Only log a change once it's actually shipped (merged), not while still in
review. If a change lands on the API but a client update is still pending,
say so — that's the point of the registry: a change with no client entry is
a gap someone still needs to close.

## Log

### 2026-11-17 — GET /api/site-content?group=policy
- Change: new site content group `policy` with keys `privacy-policy`, `terms-of-use` and `faq`. The route and DTO are unchanged. The rows arrive by the `SeedPolicySiteContent` migration, or by `PolicyContentSeeder` at startup on a database built without migrations; the seeder runs only while the group is empty, so admin edits and deletes stay. The text is a draft, not legal advice, and admins edit it in Admin → Site Content.
- Reason: TODO 100.6, spec 029 FR-7.
- Web: `public/policy-page` at `/privacy`, `/terms` and `/faq`, footer links, the links on the register page, and the `policy` group in `admin/site-content`.
- Mobile: pending. The links land in plan card S130, which waits on 84.69.

### 2026-11-07 — GET /api/news/{id}
- Change: a post that is not approved and active now answers 404, unless the caller is an admin, its author or a collaborator. Before this, anyone could read drafts, pending and rejected posts by Id. No shape change.
- Reason: TODO 84.86.
- Web: no change needed. No page calls `getNewsById`.
- Mobile: no change needed. `newsDetailsProvider` in `news_details_screen.dart` turns any failed call, a 404 included, into null.

### 2026-11-06 — GET /api/news, GET /api/news/{id}, POST/PUT /api/news, POST /api/polls (admin create), GET /api/polls/active
- Change: review fixes to the entry below. `membersOnly` on the news create and update DTOs is now optional. On update, a missing value keeps the stored one, so an older client that does not send it can no longer make a members-only post public. On create, a missing value means false. The two news GET routes are no longer output-cached, because the cache runs before sign-in is read and could have served a member's list to a visitor. A poll category is matched to the lookup ignoring case and stored as the lookup spells it; an unknown category still answers 400. The `Other` filter also returns polls with no category. No shape change.
- Reason: code review of TODO 84.71 and 84.68.
- Web: no change needed.
- Mobile: no change needed.

### 2026-11-06 — GET/POST /api/polls/{id}/comments, DELETE /api/polls/{id}/comments/{commentId}, PUT /api/admin/polls/{id}/comments/lock, PUT /api/admin/polls/{id}/comments, GET /api/polls/active, NewsDto
- Change: new poll discussion routes. GET returns one page of the thread (`page`, `pageSize`) with a closed reason when comments are off, locked or the poll is closed. POST takes `{ content, parentId? }` and answers 403 for a caller with no member link. DELETE takes an optional `{ reason }`; a member can remove their own comment, an admin any. The admin routes take `{ locked }` and `{ allowComments }`. `GET /api/polls/active` adds an optional `category` filter, and the poll DTOs add `category`, `allowComments` and `commentCount`. `NewsDto` and the create DTO add `membersOnly`; anonymous callers never get those posts. All additive.
- Reason: TODO 84.71, spec 028 (poll and meeting discussion), T006b for the news flag.
- Web: `common/comment-thread` under the member and admin polls pages, the category filter on polls, the Members only checkbox in `admin/news` and the badge in `common/news`.
- Mobile: `features/polls/poll_comment_thread.dart`, the category chips in `polls_screen.dart`, and the MEMBERS ONLY label in `screens/member/news_screen.dart`.

### 2026-10-22 — GET /api/elections/{id}/documents/{formCode}, GET /api/elections/{id}/documents/{formCode}/verification
- Change: the form codes follow the Regulations numbers. The route accepts ER-01, ER-02, ER-08, ER-10, ER-11, ER-17, ER-18, ER-19, ER-25, ER-27, ER-27C, ER-28, ER-28B, ER-29, ER-30 and ER-34, any case. The 16 codes it took before are dropped with no aliases, so an old code now answers 404. This is a breaking change to accepted values, against the additive rule in ADR-0005, made on the owner's decision. No client builds a document URL from a code, and the owner accepted that a QR code on a form printed before this change stops resolving. The new anonymous route `.../verification` is the target of the QR code on each form. It answers `reference`, `electionId`, `electionTitle`, `phase`, `formCode` and `formTitle`, or 404 for an unknown election, an unknown code or a test election. Rate limited by the `CredentialVerification` policy.
- Reason: TODO 37.14n. Spec 023 FR-025. Owner decision 2026-10-22: new codes only.
- Web: `ElectionDocumentVerifyDto`, `API_ENDPOINTS.ELECTIONS.VERIFY_DOCUMENT` and `ElectionsService.verifyDocument`, shown by the page at `verify/election/:id/:code` (`public/verify/election-document`).
- Mobile: no change. The app has no form list and does not call either route.

### 2026-10-21 — GET /api/elections/{id}/readiness, POST /api/elections/{id}/readiness/attest, POST /api/elections/{id}/phase, POST /api/elections/approvals/{approvalId}/approve
- Change: new readiness read (ElectionStaff, `ViewDashboard`) returning `{ ready, items: [{ key, met, attestation, advisory }] }`, and new attest route (ElectionStaff, step-up, `ChangePhase`) taking `{ condition }` for one of `mock-election`, `technical-audit`, `appeals-decided`, `paper-stock`. Attest answers 204, 404, 400 for a key that is not attested or once polling is open, and 409 if already recorded. Asking for or approving Polling now answers 400 with code `POLLING_NOT_READY` when an item is unmet. The `detail` names the unmet items and the `unmet` extension lists their keys. The advisory `approvers` item is left out of both. Test elections are no longer exempt.
- Reason: TODO 37.12w, spec 023 delivery plan F4. Regulations Article 11.
- Web: `admin/elections/admin-elections.ts` shows the list read-only. The officials dashboard shows it and offers Record as done. The 400 shows its `detail` as before.
- Mobile: the officials dashboard shows the list read-only. The 400 `detail` shows through `ApiException.serverMessage`. The admin elections screen still shows only the approver warning.

### 2026-10-21 — POST /api/elections/{id}/vote
- Change: `CastBallotResultDto` adds `receiptPdfBase64`, a PDF with the tracking code, election title and cast time, no choices. It is null when the PDF could not be made; the vote still stands. Additive.
- Reason: TODO 37.14o. Spec 023, receipt and print standard.
- Web: `member/election/election.ts` keeps it in `localStorage` per member and election and offers Download receipt until the election is Archived or the member logs out.
- Mobile: `election_screen.dart` keeps it in shared preferences per election and passes it to `Printing.sharePdf`. Sign-out clears it.

### 2026-10-14 — GET /api/events, GET /api/jobs, GET /api/gallery
- Change: added optional `page` and `pageSize` query params. When `page` is sent the
  response is `PagedResult<T>` (default 20 per page, at most 100). Without it the
  response is the same plain list as before, so this is additive per ADR-0005 and
  older mobile builds keep working. `docs/api/swagger.json` was regenerated.
- Reason: TODO 98.17. These three lists came back whole on every open.
- Web: the events, jobs and gallery pages load by page through the shared
  `app-load-more` control. Admin screens still call the unpaged routes.
- Mobile: `events_service.dart`, `job_service.dart` and `content_service.dart`
  send the page; the three member screens load more on scroll. The admin gallery
  still reads `/api/gallery/all` unpaged.

### 2026-10-13 — GET /api/elections/{id}/board, election approval and emergency-revoke routes
- Change: `auditHeadHash` on the board is now the hash of the Declared audit row, not the newest row, so it stays the same after archiving adds revoke rows. A two-person step, an approval or an emergency revoke that clashes with another audit write on the same election now answers 409 with code `ELECTION_BUSY` instead of 500. Nothing is saved, so the caller can try again.
- Reason: TODO 37.12p, spec 023.
- Web: the board label reads "Audit chain head at declaration" in `public/elections/elections.html`. The 409 shows its `detail` like any other refusal.
- Mobile: not applicable. The board on mobile does not show the hash, and the 409 `detail` is shown through `ApiException.serverMessage`.

### 2026-10-11 — GET /api/elections/{id}/documents/{formCode}, GET /api/elections/latest-declared, GET /api/elections/{id}, GET /api/elections/{id}/audit/verify
- Change: the official PDF route is no longer anonymous. It needs sign-in and the `ViewDashboard` election permission on that election. A new anonymous route `GET /api/elections/latest-declared` returns the newest declared or archived non-test election for the results pages. `GET /api/elections/{id}` and `GET /api/elections/{id}/audit/verify` answer 404 for a test election. The board stays readable for a test election. A test election no longer holds its EC period, so a rehearsal does not block the real election for that period.
- Reason: Decided 2026-10-11. TODO 37.12l, 37.13d. Spec 023 FR-042 and FR-047.
- Web and mobile: callers of the PDF route must send the token. Use of `latest-declared` by the results pages is not wired yet.

### 2026-10-10 — GET /api/elections/{id}/board
- Change: new anonymous route. Returns `id`, `title`, `phase`, `isTest`, the timeline dates, `groups` (group name, then members with persona name, display name and `acceptedAt`), `turnout` (`ballotsCast`, `rollSize`), `keyFingerprint` and `auditHeadHash`. Only accepted, signed appointments on active personas shown on the public board are listed, with no email or phone. `turnout` is null until polling has closed (or during polling when `ShowTurnoutDuringPolling` is on) and while fewer than 10 ballots are cast. `auditHeadHash` is null before Declared. Answers 404 for an unknown election; a test election is readable and has `isTest` true. An archived election still lists the officials ended by the archive.
- Reason: TODO 37.12i. Spec 023 FR-033.
- Web: `ElectionBoardDto` and its parts in `core/models/election.models.ts`, `ElectionsService.getBoard`, the "Who runs this election" section in `public/elections`, and the roll and voted lines in `member/election`.
- Mobile: `ElectionBoard`, `BoardGroup`, `BoardMember` and `ElectionService.getBoard` (null on 404) in `features/elections/election_service.dart`; the officials card in `election_screen.dart`.

### 2026-10-10 — POST /api/admin/elections, POST /api/elections/{id}/vote
- Change: the create request takes `scrutinyOn` and `withdrawalClosesOn` (date-time, optional). Dates out of phase order (nominations, scrutiny, withdrawals, polling) answer 400 with the detail "The dates must follow the phase order: nominations, scrutiny, withdrawals, then polling." A missing nomination or polling date now answers 400 too ("Set the dates nominations open and close and polling opens and closes."); before, it was stored as year 1. `tieRule` was already accepted and is now sent by both clients. The vote body is unchanged; both clients now send several nomination ids for a seat with more than one place.
- Reason: TODO 37.1o. Spec 023 FR-018, FR-019, decisions D2 and D3.
- Web: `CreateElectionRequest.tieRule`, `scrutinyOn` and `withdrawalClosesOn`, and `AdminElectionDto.tieRule`, in `core/models/election.models.ts`, sent by the create form in `admin/elections`, which now also has inputs for the four main dates; the ballot in `member/election` sends every pick.
- Mobile: `ElectionTieRule` and `ElectionService.create(tieRule:, scrutinyOn:, withdrawalClosesOn:)` in `features/elections/election_service.dart`, sent by the create dialog in `election_management_screen.dart`; the ballot in `election_screen.dart` sends every pick.

### 2026-10-10 — GET /api/elections/{id}/audit/verify, GET /api/elections/{id}/audit, GET /api/elections/{id}/opened-ballots
- Change: new routes. `audit/verify` is anonymous and returns `ok`, `entries` and `firstBrokenSeq`. `audit` lists the entries for ElectionStaff holding ViewAudit. `opened-ballots` is anonymous and returns, per seat, the nomination ids of each non-spoiled ballot; it answers 404 before Declared, for a test election, or when `PublishPerSeatBallots` is off.
- Reason: TODO 37.13a and 37.13c. Spec 023 FR-048 and FR-049.
- Web: `ElectionsService.verifyAudit`, `getAudit` and `getOpenedBallots`, with the models in `core/models/election.models.ts`.
- Mobile: `ElectionService.firstBrokenAuditEntry` and `getOpenedBallots` in `features/elections/election_service.dart`.

### 2026-10-10 — POST /api/admin/elections, GET /api/admin/elections, GET /api/elections/{id}/results, /document, /tracking-codes, GET /api/elections/{id}/ballot
- Change: the create request takes `isTest` (boolean, default false) and `AdminElectionDto` returns it. For a test election the anonymous results, documents and tracking-codes reads answer 404, the current-election read leaves it out, and declaring it writes no committee members. The ballot read now lists candidates in the order fixed when the election entered CandidateList; elections made before this keep the order by name. No field was added to the ballot.
- Reason: TODO 37.13b and 37.13d. Spec 023 FR-046 and FR-047.
- Web: `CreateElectionRequest.isTest` and `AdminElectionDto.isTest` in `core/models/election.models.ts`, sent by the create form in `admin/elections`, which also marks the row.
- Mobile: `AdminElection.isTest` and `ElectionService.create(isTest:)` in `features/elections/election_service.dart`, sent by the create dialog in `election_management_screen.dart`, which also marks the card.

### 2026-10-09 — GET /api/elections/{id}/ballot
- Change: new route, the member's ballot paper. Returns seats by position title, candidates by name, photo and statement, places per seat, `hasVoted`, `ballotKeyFingerprint`, and `isEligible` with `ineligibilityReason`. `isEligible` is null until the roll is frozen. It only warns; `POST /api/elections/{id}/vote` checks the roll again and answers 400 to an ineligible member.
- Reason: TODO 37.1l and 37.1z. Spec 023 FR-011, FR-014 and FR-044.
- Web: `ElectionsService.getBallot`, read by `member/election`.
- Mobile: `ElectionService.getBallot` and `Ballot.fromJson` in `features/elections/election_service.dart`, read by `election_screen.dart`.

### 2026-10-06 — /api/elections/appointments/{appointmentId}/emergency-revoke, /api/elections/{id}/approvals, /api/elections/approvals/{approvalId}/approve, /api/elections/approvals/{approvalId}/reject
- Change: new routes. `POST .../emergency-revoke` answers 202 with an approval. Another active official with Approve on that election approves it; a SuperAdmin has no bypass. `GET api/elections/{id}/approvals` lists approvals. `POST approvals/{approvalId}/approve` and `.../reject` answer one. A second open request for the same step is refused.
- Reason: TODO 37.13, spec 023. An emergency revoke always needs two people.
- Web: updated in `app.constants.ts` (`EMERGENCY_REVOKE`, `APPROVALS`, `APPROVE`, `REJECT`).
- Mobile: emergency revoke updated in `features/elections/election_service.dart` (`emergencyRevoke`) and the officials sheet. Listing, approving and rejecting approvals: not applicable, approving happens on the web admin (TODO 37.13u, item 5).

### 2026-10-06 — /api/admin/elections/rules-unlock, /api/admin/elections/rules-unlock/close
- Change: new routes, SuperAdmin only. `GET` returns the open unlock, `POST` opens one (`reason` 20-1000 characters, `minutes` 1-60, default 30), `POST .../close` ends it. Every other election rule change now answers 409 with code `ELECTION_RULES_FROZEN` while an election is waiting for polling, polling or counting, unless an unlock is open.
- Reason: TODO 37.13q and 37.13v, spec 023.
- Web: updated in `app.constants.ts` and `admin/elections/election-rules-unlock`.
- Mobile: not applicable. No admin election screens on mobile.

### 2026-10-06 — DELETE /api/roles/users/{id}
- Change: a hard delete of a user with election records (appointments, approvals, rules unlocks, scrutiny decisions) answers 409.
- Reason: those rows must keep their user. `IUserService.HasElectionRecordsAsync` decides.
- Web: not applicable. Mobile: not applicable.

### 2026-10-06 — OrgConfigDto.elections, step-up OTP replies
- Change: `elections.countRequesterOnly` (bool, default false) is new. On, only the official who asked for a count may run it. The `twoPersonActions` default now leaves out `EmergencyRevoke`. Step-up OTP replies carry a masked email, and a failed OTP email answers 503.
- Reason: TODO 37.13n, 7.19.
- Web: updated in `election.models.ts` and `admin/org-config`. Mobile: updated in `org_config.dart`.

### 2026-10-04 — /api/admin/governance/periods/{id}/seats, /api/admin/governance/members/{ecMemberId}/end-term
- Change: new routes, AdminOnly. `GET periods/{id}/seats` lists each committee seat of a period with its current holder, so a vacant seat shows as empty. `POST members/{ecMemberId}/end-term` ends a term and takes `reason` (a `VacancyReason`, required), `note` (optional, capped at `Governance.VacancyNoteMaxLength`) and `notifyMember`. It answers 404 for an unknown member and 409 when the service refuses. It replaced `DELETE members/{ecMemberId}`, which ended a term without a reason. `DELETE members/{ecMemberId}/hard-delete` (step-up) is older and unchanged.
- Reason: TODO 95.3. A seat can fall vacant mid-term and the record has to say why.
- Web: updated in `core/services/admin.service.ts` (`getCommitteeSeats`, `endCommitteeTerm`) and `admin/governance/admin-governance.ts`.
- Mobile: end-term updated in `features/admin/admin_service.dart`. Seats: not used yet; the mobile governance screen lists members only (vacant-seat view is TODO 95.4).

### 2026-09-30 — /api/elections/{id}/appointments, /api/elections/appointments/{id}/revoke, /api/me/election-appointments
- Change: new routes. `GET` and `POST api/elections/{id}/appointments` list and make appointments. `POST api/elections/appointments/{id}/revoke` ends one. `GET api/me/election-appointments` lists the caller's own, and `POST .../{id}/accept` and `.../{id}/decline` answer one. Appoint, revoke and accept need step-up. `POST api/elections/{id}/officers` is removed. This breaks the additive rule in ADR-0005, but no web or mobile code ever called it.
- Reason: TODO 37.12d. An appointment counts only after the person accepts it and signs the declaration. It can be for a member or for someone with no member record.
- Web: pending (37.12d).
- Mobile: pending (37.12d).

### 2026-09-30 — /api/auth/me, TokenResponseDto
- Change: both now carry `roles`, the full role list. `/me` also carries `electionAppointments`, the caller's live appointments, each with the election, the persona name and its permissions.
- Reason: TODO 37.12c and 37.12d. A user can hold ElectionOfficial beside another role, so one role name is not enough.
- Web: `auth.models.ts`, `hasRole` and `electionStaffGuard`.
- Mobile: `auth_models.dart`, stored in `StorageService`.

### 2026-09-29 — /api/admin/election-personas, /api/election-personas
- Change: new routes. Admin list, create, update, set active and delete for election personas. A plain signed-in read route lists the active ones.
- Reason: TODO 37.12b. Election posts, their permissions and their declaration text are data, not code.
- Web: `/admin/election-personas`, through `ElectionPersonasService`.
- Mobile: not applicable.

### 2026-09-29 — /api/auth/step-up/request, /api/auth/step-up/verify
- Change: new routes open to any signed-in user. The old `api/auth/admin/step-up/*` paths still answer.
- Reason: TODO 37.1w. The vote route needs step-up, and members could not reach the admin-only step-up routes.
- Web: `STEP_UP_REQUEST` and `STEP_UP_VERIFY` in `app.constants.ts`.
- Mobile: `step_up_interceptor.dart` and `step_up_dialog.dart`.

### 2026-09-27 — /api/admin/elections/{id}/ballot-key
- Change: new route. Takes `{ publicKey }`, the returning officer's RSA-OAEP public key (SPKI, base64, 3072 bits or more). Stores it with its SHA-256 fingerprint and returns the admin election, which now carries `ballotKeyFingerprint`. Refused once polling has opened. Admin only, with step-up.
- Reason: TODO 37.1s. Ballots are sealed under this key so database access alone cannot read them. Spec 023 FR-001.
- Web: `ElectionsService.setBallotKey`, called from the admin elections page after the key file has downloaded.
- Mobile: reads `ballotKeyFingerprint` and shows it. Making the key is web only.

### 2026-09-27 — /api/elections/{id}/count
- Change: the body is now `{ privateKey }`, the officer's PKCS#8 key as base64. It is needed for the first count only. A later call with no body returns the stored result. A failed count returns 400 with a reason in `detail` (no key, wrong key, fewer than 10 ballots, totals do not match).
- Reason: TODO 37.1s. The count opens the sealed ballots in one shuffled pass.
- Web: the admin page reads the key file and sends it. `public/elections/election-results` calls with no key and gets the stored result.
- Mobile: still posts no body, so it only reads stored results. The service comment says the first count runs from the web admin.

### 2026-09-27 — /api/elections/{id}/vote
- Change: the body is the whole ballot, `{ seats: [{ electionSeatId, nominationIds }] }`, one entry per seat with an accepted candidate. An empty list is an abstention. The response is `{ trackingCode }`, made by the server. The client serial field is gone. The route now needs step-up.
- Reason: spec 023 FR-003, FR-005 and FR-006.
- Web: `ElectionsService.castBallot` from the member election page.
- Mobile: `ElectionService.castBallot` sends the same body.

### 2026-09-22 — /api/admin/elections
- Change: added the admin election list, create, publish, close, and candidate-management routes expected by the Angular admin screen. The list returns the admin election shape used by the dashboard, and the admin lifecycle actions move elections through the documented voting phases.
- Reason: the web admin UI was calling `/api/admin/elections` while the API only exposed the public `/api/elections` route family, so the missing route surface caused 404s.
- Web: implemented in `GHCAA.Web/src/app/core/services/elections.service.ts` and `GHCAA.Web/src/app/admin/elections/admin-elections.ts`.
- Mobile: not required; `GHCAA.Mobile/lib/features/elections/election_service.dart` already uses the public `/elections` contract and remains compatible without any admin-route change.

### 2026-09-22 — /api/verify/{shortCode}
- Change: added an anonymous, rate-limited credential verification endpoint and an
  admin-only credential revocation endpoint. Generated ID cards and membership
  certificates now persist a high-entropy 10-character credential code and embed
  its verification URL in the QR.
- Reason: Work Package 37.8 public credential verification.
- Web: implemented in `core/services/credential-verification.service.ts` and
  the public `/verify` route/page.
- Mobile: implemented in `features/credentials/credential_verification_service.dart`,
  `screens/credential_verification_screen.dart`, and the public `/verify` routes.

### 2026-09-22 — /api/archive
- Change: added approved-only public collection and item routes, transcript search,
  admin incomplete-record listing and moderation, and authenticated item submission.
- Reason: Work Package 37.6 oral-history archive backend/API.
- Web: implemented in `core/services/archive.service.ts` and the `/legacy` public route/page.
- Mobile: implemented in `features/archive/archive_service.dart` and
  `screens/member/legacy_archive_screen.dart`.

### 2026-09-22 — /api/scholarships public application and status routes
- Change: added typed public scholarship funds/calls, application submission, and
  reference/email status lookup support for the existing scholarship API.
- Reason: Work Package 37.2 adds the public application journey.
- Web: implemented in `core/services/scholarship.service.ts` and the
  `/scholarships` public route/page.
- Mobile: implemented in `features/scholarships/scholarship_service.dart` and
  its typed models. The mobile app has no matching public scholarship route or
  screen, so this package exposes the calls for a later surface without
  inventing one in WP37.2.

### 2026-09-21 — AcademicRecordDto / AcademicRecords.IsOrgProfile
- Change: renamed the academic institution flag from `IsGHC`/`isGHC` to
  `IsOrgProfile`/`isOrgProfile` across the Domain, API, database, Web, and
  Mobile contracts.
- Reason: the flag identifies the active organisation profile and must not be
  tied to one institution name.
- Compatibility: the PostgreSQL migration renames the column without changing
  boolean values. The API accepts legacy `isGHC` input during rollout but
  emits only `isOrgProfile`.
- Web: updated registration, member profile, approval, and typed model surfaces.
- Mobile: updated registration, profile editing, typed profile parsing, and
  payloads.

### 2026-09-21 — /api/communications/me, /api/admin/comm/member/{memberId}
- Change: added paginated member communication history and an admin per-member log view, including channel, delivery status, message detail, and targeted/broadcast scope.
- Reason: Work Package 81.1–81.3 makes outbound email and SMS visibility explicit without exposing another member's records.
- Web: implemented in `member-communications.service.ts`, the member communications route, and `admin-comm.service.ts`.
- Mobile: implemented in `notification_service.dart` and the member communications route.
- Delivery: email uses `IEmailService`; configured SMS templates and workflow alerts use `ISmsService` and write `EmailLog` rows. Direct OTP SMS remains outside this history.

### 2026-09-21 — /api/elections
- Change: added the persisted election engine resource and election summary response.
- Reason: Work Package 37.1 creates elections and exposes their current phase.
- Web: implemented in `GHCAA.Web/src/app/core/services/elections.service.ts` and election routes/surfaces.
- Mobile: implemented in `GHCAA.Mobile/lib/features/elections/election_service.dart` and the member election route.

### 2026-09-21 — /api/elections/{id}/phase, /api/elections/{id}/voter-roll/freeze
- Change: added phase transition and frozen voter-roll endpoints.
- Reason: Work Package 37.1 requires an auditable eligibility snapshot.
- Web: phase and voter-roll calls are implemented in the election service; administrative surfaces consume the lifecycle routes.
- Mobile: the typed election service exposes the shared election contract; voter-roll administration remains an administrative API concern.

### 2026-10-12 — /api/elections/{id}/voter-roll/unfreeze
- Change: added `POST /api/elections/{id}/voter-roll/unfreeze`. Body `{ reason }` (required, up to 400 characters). Returns `{ removed }`. 404 for an unknown election, 409 when the phase is past Nomination, the cutoff window has passed, or a nomination exists.
- Reason: TODO 37.12q. A wrongly frozen roll could not be rebuilt.
- Web: `ElectionsService.unfreezeVoterRoll` and the admin elections page.
- Mobile: `ElectionService.unfreezeVoterRoll` and the admin election screen.
- Config: `ElectionSettingsDto.UnfreezeCutoffDaysBeforeNominationClose`, default 2.

### 2026-09-21 — /api/elections/{id}/seats, /api/elections/{id}/officers
- Change: added election seat and officer assignment endpoints.
- Reason: Work Package 37.1 needs position capacity and named returning, polling, and scrutiny officers.
- Web: administrative election surface consumes seat and officer calls.
- Mobile: not exposed in the member surface; the shared typed service remains compatible with the contract.

### 2026-09-21 — /api/elections/{id}/nominations
- Change: added nomination listing and submission endpoints.
- Reason: Work Package 37.1 covers nomination, proposer/seconder eligibility, and candidate status.
- Web: nomination listing and submission are implemented in the member and admin election surfaces.
- Mobile: nomination listing and submission are represented by the typed election service; member UI currently focuses on voting.

### 2026-09-21 — /api/elections/nominations/{nominationId}/scrutiny, /api/elections/nominations/{nominationId}/withdraw
- Change: added scrutiny decision and withdrawal endpoints.
- Reason: Work Package 37.1 requires officer decisions and withdrawal before the final candidate list.
- Web: scrutiny and withdrawal calls are implemented in the admin/member election services.
- Mobile: typed service support is present; officer-only scrutiny remains outside the member UI.

### 2026-09-21 — /api/elections/{id}/vote
- Change: added secret-ballot vote recording. The request identifies the voter only through the authenticated member claim; the ballot vote has no member foreign key.
- Reason: Work Package 37.1 requires one vote per frozen eligible voter without linking voter identity to the selected candidate.
- Web: member voting surface sends the authenticated request contract.
- Mobile: member election screen and typed election service send the same vote contract.

### 2026-09-21 — /api/elections/{id}/count, /api/elections/{id}/declare
- Change: added count, tie, winner, and declaration endpoints.
- Reason: Work Package 37.1 requires persisted results, recount-safe replacement of result rows, and EC roster updates on declaration.
- Web: the public results page reads the results route; the admin election page counts and requests declaration through the two-person approval flow.
- Mobile: typed result support is present; counting and declaration remain administrative operations.

### 2026-09-21 — /api/elections/{id}/documents/{formCode}
- Change: added fixed-layout A4 PDF generation for the approved ER election forms, sourced from the persisted election record and carrying election reference, form code, generation time, page number, evidence state, and verification QR data.
- Reason: Work Package 37.1e requires completed official records rather than raw Markdown handbook downloads.
- Web: `ElectionsService.getOfficialDocument` downloads the PDF blob.
- Mobile: `ElectionService.downloadOfficialDocument` downloads the same PDF contract.

### 2026-09-17 — /networking/search, /networking/directory
- Change: added an optional `cursor` param to `MemberSearchFilterDto` and a
  populated `NextCursor` on `PagedResult<T>`. Sending a cursor switches the
  server from offset Skip/Take to keyset pagination ordered by
  `(FullName, Id)`. Omitting it keeps the old `page`/`pageSize` behavior, so
  this is additive per ADR-0005.
- Reason: TODO 8.3 — offset pagination re-scans and re-sorts the full result
  set on every page for the Alumni Registry list, which gets slower as the
  member count grows. Cursor pagination reads only the next page.
- Web: not applicable — `member-approval`/admin list screens on the Web side
  weren't touched; they still use `page`/`pageSize` and keep working
  unchanged.
- Mobile: updated in `GHCAA.Mobile/lib/features/networking/networking_service.dart`
  and `GHCAA.Mobile/lib/screens/member/directory_screen.dart`
  (`professional_hub_screen.dart` shares the same endpoint but wasn't
  touched — it still sends no cursor and gets the legacy offset behavior).

### 2026-09-17 — docs/API_CONTRACT_REGISTRY.md (this file)
- Change: registry created. No endpoint changed; this establishes the format
  above and the cross-references from `docs/PROJECT_MAP.md` and
  `.github/copilot-instructions.md`.
- Reason: TODO 12.2 — WP12 (Process & Engineering Standards) asked for a
  changelog of endpoint changes and which clients picked each one up. Past
  endpoint changes weren't logged anywhere in this format, so the log starts
  here rather than backfilling guesses.
- Web: n/a
- Mobile: n/a
