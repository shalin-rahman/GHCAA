# Authorization Policy Catalog

**Reviewed**: 2026-09-26, sections 2 and 3 regenerated 2026-10-21. Built for
[../tasks.md](../tasks.md) T014 and tracker item 84.5 from the files in `GHCAA.API/Controllers`, `GHCAA.API/Extensions/ServiceExtensions.cs`
(`AddAppAuthorization`), `GHCAA.API/Filters/RequireStepUpAttribute.cs`,
`GHCAA.API/Extensions/RateLimitingExtensions.cs` and the tests named in section 5. Sections 2 and
3 come from `docs/api/authz_catalog.py`, which reads the route, policy, step-up and rate-limit
attributes on each action and its controller. Run it with `--write` after changing a controller,
and with `--check` to see whether this file is stale. The other sections are written by hand. It is not a runtime dump, so an attribute added through a convention or filter
registered in `Program.cs` would not show here. None was found.

## 1. Policies defined

| Policy | Rule | Defined at |
|---|---|---|
| `SuperAdminOnly` | `RequireRole(SuperAdmin)` | `ServiceExtensions.cs` `AddAppAuthorization` |
| `AdminOnly` | `RequireRole(SuperAdmin, Admin)` | same |
| `MemberOnly` | `RequireRole(SuperAdmin, Admin, Member)` | same |
| `ElectionStaff` | `RequireRole(SuperAdmin, Admin, ElectionOfficial)` | same. Spec 023 (37.12d). The service then checks the caller's appointment for that election |
| Fallback | `RequireAuthenticatedUser()` | same. Any action with no attribute needs a signed-in user |

No `[Authorize(Roles = ...)]` string is used anywhere. Every role gate is either one of the three
policies or an `IsInRole` check inside the method body, and every `IsInRole` call uses
`Constants.Roles`.

Two further layers sit on top of the policy:

- **Step-up** (`[RequireStepUp]`): the caller must hold a recent `step_up` claim from
  `POST /api/auth/step-up/verify`. Without it the filter answers 403 with a ProblemDetails body whose `code` is `STEP_UP_REQUIRED`.
  See [error-catalog.md](./error-catalog.md), section 2, for the body.
- **Rate limits** (`[EnableRateLimiting]`): per-endpoint policies on top of the global `Api` limit
  that `Program.cs` applies to every controller with `MapControllers().RequireRateLimiting(...)`.

SignalR hubs: `ChatHub` and `NotificationHub` both carry a bare `[Authorize]`. `NotificationHub`
then puts Admin and SuperAdmin callers into the admin group with `IsInRole("Admin")` and
`IsInRole("SuperAdmin")` (`GHCAA.API/Hubs/NotificationHub.cs:21` and `:41`).

## 2. Combinations in use

One row per route template, so an action with a legacy alias route counts once per alias. The
script found 443 routes. That matches the 443 `[Http*]` attributes in the folder.

| Combination | Routes | Controllers |
|---|---|---|
| Anonymous | 76 | Archive, Auth, Campaigns, Contact, CredentialVerification, ElectionContent, Elections, Events, Financials, Gallery, Gateways, Governance, Health, JobHub, Lookups, Networking, News, OrgConfig, PaymentConfig, Registration, Scholarships, SiteContent, Theme, Unsubscribe |
| Anonymous + in-body Admin or SuperAdmin | 1 | News |
| Authenticated | 82 | Activity, Assistant, Auth, Campaigns, ElectionAppointments, ElectionPersonasRead, Elections, Events, FamilyLink, Financials, Forum, Governance, MemberCommunications, Mentorship, Messaging, Networking, News, Notification, PendingApprovals, Poll, Profile |
| Authenticated + in-body Admin | 1 | Events |
| Authenticated + in-body Admin or SuperAdmin | 10 | Archive, FamilyLink, Financials, JobHub, News, SecureFiles |
| Authenticated + in-body SuperAdmin | 5 | Events, Financials, Forum |
| Authenticated + step-up | 5 | Auth, ElectionAppointments, Elections |
| MemberOnly | 6 | Gallery, Scholarships |
| MemberOnly + in-body Admin or SuperAdmin | 1 | Gallery |
| ElectionStaff | 9 | ElectionAppointments, Elections |
| ElectionStaff + step-up | 39 | AdminElections, ElectionAppointments, Elections |
| AdminOnly | 155 | Activity, Admin, AdminGovernance, AdminPoll, AdminSocialAuth, Archive, Campaigns, Communication, ElectionContent, Elections, Events, Financials, Gallery, JobHub, Lookups, MemberImport, Mentorship, News, PendingApprovals, Scholarships, SiteContent, Theme |
| AdminOnly + in-body SuperAdmin | 4 | Admin |
| AdminOnly + step-up | 9 | Admin, AdminElections, AdminGovernance, CredentialVerification, Elections |
| AdminOnly + step-up + in-body SuperAdmin | 1 | Admin |
| SuperAdminOnly | 17 | Activity, Admin, AdminDevTracker, AdminErrorLogs, ElectionPersonas, FinancialLedger, Financials, OrgConfig, PaymentConfig, Roles |
| SuperAdminOnly + in-body SuperAdmin | 2 | PaymentConfig |
| SuperAdminOnly + step-up | 23 | Admin, ElectionPersonas, ElectionRulesUnlock, Elections, FinancialLedger, PaymentConfig, Roles |

"In-body" means the policy lets the caller in and the method then branches on
`User.IsInRole(...)`, usually to widen what an Admin can see or do. 25 routes do this.

Where the policy was set:

| Policy | On the action | On the controller | Fallback only |
|---|---|---|---|
| Anonymous | 77 | 0 | 0 |
| Authenticated | 24 | 79 | 0 |
| MemberOnly | 7 | 0 | 0 |
<<<<<<< HEAD
| ElectionStaff | 30 | 18 | 0 |
| AdminOnly | 99 | 67 | 0 |
| SuperAdminOnly | 15 | 27 | 0 |
=======
| ElectionStaff | 29 | 18 | 0 |
| AdminOnly | 103 | 64 | 0 |
| SuperAdminOnly | 15 | 28 | 0 |
>>>>>>> a4ee7f4f9ea4d3778fe3c27dcc7e08e205cd34fb

No route relies on the fallback policy alone. Every action or its controller names its rule.

Class and action attributes both apply. Where a controller and an action name different policies,
the stricter one is shown, and `[AllowAnonymous]` on either one wins over both.

## 3. Endpoints by combination

Paths are built from the controller's `[Route]` and the action's template.
`MessagingController` also answers under `/api/chat` and `NotificationController` under `/api/notification`, because each has a second class-level `[Route]`.
Those copies are not repeated below.

### 3.1 Anonymous

Base policy: `[AllowAnonymous]`, no sign-in.

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| GET | `/api/Theme/active` | `ThemeController.GetActiveTheme` (line 23) |  |
| GET | `/api/archive/items/{id:int}` | `ArchiveController.PublicItem` (line 24) |  |
| GET | `/api/archive/public` | `ArchiveController.PublicCollections` (line 19) |  |
| POST | `/api/auth/facebook` | `AuthController.FacebookLogin` (line 68) | Auth, SignIn |
| POST | `/api/auth/forgot-password` | `AuthController.ForgotPassword` (line 383) | Auth, PasswordReset |
| POST | `/api/auth/google` | `AuthController.GoogleLogin` (line 57) | Auth, SignIn |
| POST | `/api/auth/login` | `AuthController.Login` (line 44) | Auth, SignIn |
| GET | `/api/auth/providers` | `AuthController.GetProviders` (line 35) | Auth |
| POST | `/api/auth/refresh` | `AuthController.Refresh` (line 80) | Auth, Refresh |
| POST | `/api/auth/refresh-mobile` | `AuthController.RefreshMobile` (line 114) | Auth, Refresh |
| POST | `/api/auth/register` | `RegistrationController.Register` (line 28) | Registration |
| POST | `/api/auth/resend-otp` | `RegistrationController.ResendOtp` (line 121) | Registration, Auth |
| POST | `/api/auth/reset-password` | `AuthController.ResetPassword` (line 393) | Auth |
| GET | `/api/auth/status/{id:int}` | `RegistrationController.GetStatus` (line 88) | Registration |
| POST | `/api/auth/verify-email` | `RegistrationController.VerifyEmail` (line 106) | Registration, Auth |
| GET | `/api/campaigns/public` | `CampaignsController.GetPublicCampaigns` (line 23) |  |
| GET | `/api/campaigns/{slug}` | `CampaignsController.GetBySlug` (line 30) |  |
| GET | `/api/campaigns/{slug}/honour-roll` | `CampaignsController.GetHonourRoll` (line 38) |  |
| POST | `/api/campaigns/{slug}/pledges` | `CampaignsController.CreatePledge` (line 49) |  |
| GET | `/api/config` | `OrgConfigController.GetConfig` (line 18) |  |
| POST | `/api/contact` | `ContactController.Submit` (line 21) |  |
| GET | `/api/election-content` | `ElectionContentController.GetPublished` (line 28) |  |
| GET | `/api/election-content/{kind}/{key}` | `ElectionContentController.GetPublishedByKey` (line 36) |  |
| GET | `/api/elections/current` | `ElectionsController.GetCurrent` (line 138) |  |
| GET | `/api/elections/latest-declared` | `ElectionsController.GetLatestDeclared` (line 145) |  |
<<<<<<< HEAD
| GET | `/api/elections/print-records/{printId:guid}/verification` | `ElectionsController.VerifyPrint` (line 683) | PrintVerification |
=======
| GET | `/api/elections/print-records/{printId:guid}/verification` | `ElectionsController.VerifyPrint` (line 674) | PrintVerification |
>>>>>>> a4ee7f4f9ea4d3778fe3c27dcc7e08e205cd34fb
| GET | `/api/elections/{id:int}` | `ElectionsController.Get` (line 52) |  |
| GET | `/api/elections/{id:int}/audit/verify` | `ElectionsController.VerifyAudit` (line 110) |  |
| GET | `/api/elections/{id:int}/board` | `ElectionsController.Board` (line 63) |  |
| GET | `/api/elections/{id:int}/candidate-list` | `ElectionsController.CandidateList` (line 70) |  |
<<<<<<< HEAD
| GET | `/api/elections/{id:int}/documents/{formCode}/verification` | `ElectionsController.VerifyDocument` (line 727) | CredentialVerification |
| GET | `/api/elections/{id:int}/nominations` | `ElectionsController.Nominations` (line 264) |  |
=======
| GET | `/api/elections/{id:int}/documents/{formCode}/verification` | `ElectionsController.VerifyDocument` (line 718) | CredentialVerification |
| GET | `/api/elections/{id:int}/nominations` | `ElectionsController.Nominations` (line 255) |  |
>>>>>>> a4ee7f4f9ea4d3778fe3c27dcc7e08e205cd34fb
| GET | `/api/elections/{id:int}/opened-ballots` | `ElectionsController.OpenedBallots` (line 100) |  |
| GET | `/api/elections/{id:int}/results` | `ElectionsController.Results` (line 89) |  |
| GET | `/api/elections/{id:int}/tracking-codes` | `ElectionsController.TrackingCodes` (line 128) |  |
| GET | `/api/events` | `EventsController.GetActiveEvents` (line 29) |  |
| POST | `/api/events/register` | `EventsController.RegisterForEventForm` (line 60) |  |
| POST | `/api/events/register` | `EventsController.RegisterForEventJson` (line 68) |  |
| GET | `/api/events/{id}` | `EventsController.GetEventById` (line 51) |  |
| GET | `/api/events/{id}/participants` | `EventsController.GetPublicParticipants` (line 42) |  |
| GET | `/api/financials/fees/applicable` | `FinancialsController.GetApplicableFee` (line 26) |  |
| GET | `/api/gallery` | `GalleryController.GetGalleries` (line 50) |  |
| GET | `/api/gallery/{id}` | `GalleryController.GetGallery` (line 97) |  |
| GET | `/api/gateways/callback/bkashgateway` | `GatewaysController.BkashCallbackGet` (line 215) |  |
| GET | `/api/gateways/callback/dgepay` | `GatewaysController.DGePayCallback` (line 243) |  |
| POST | `/api/gateways/callback/sslcommerz` | `GatewaysController.SSLCommerzCallback` (line 188) |  |
| POST | `/api/gateways/initiate` | `GatewaysController.InitiatePayment` (line 50) |  |
| POST | `/api/gateways/webhook/{gateway}` | `GatewaysController.GatewayWebhook` (line 272) |  |
| GET | `/api/governance/constitution` | `GovernanceController.GetCurrentConstitution` (line 54) |  |
| GET | `/api/governance/constitution/history` | `GovernanceController.GetConstitutionHistory` (line 63) |  |
| GET | `/api/governance/current` | `GovernanceController.GetCurrentEC` (line 27) |  |
| GET | `/api/governance/ec/current` | `GovernanceController.GetCurrentEC` (line 27) |  |
| GET | `/api/governance/ec/history` | `GovernanceController.GetECHistory` (line 45) |  |
| GET | `/api/governance/positions` | `GovernanceController.GetPositions` (line 39) |  |
| GET | `/api/jobs` | `JobHubController.GetActiveJobs` (line 26) |  |
| GET | `/api/jobs/{id}` | `JobHubController.GetJob` (line 69) |  |
| GET | `/api/lookups` | `LookupsController.GetAllLookups` (line 35) |  |
| GET | `/api/lookups/stats` | `LookupsController.GetPublicStats` (line 26) |  |
| GET | `/api/lookups/{group}` | `LookupsController.GetByGroup` (line 44) |  |
| GET | `/api/networking/committee` | `NetworkingController.GetExecutiveCommittee` (line 67) |  |
| GET | `/api/networking/directory` | `NetworkingController.Search` (line 23) |  |
| GET | `/api/networking/organizations/public` | `NetworkingController.GetPublicOrganizations` (line 52) |  |
| GET | `/api/networking/periods` | `NetworkingController.GetPeriods` (line 75) |  |
| GET | `/api/networking/search` | `NetworkingController.Search` (line 23) |  |
| GET | `/api/networking/updates` | `NetworkingController.GetLatestUpdates` (line 83) |  |
| GET | `/api/news` | `NewsController.GetActiveNews` (line 29) |  |
| GET | `/api/payment-config/active` | `PaymentConfigController.GetActivePaymentMethods` (line 23) |  |
| POST | `/api/scholarships/calls/{callId:int}/applications` | `ScholarshipsController.Apply` (line 26) |  |
| GET | `/api/scholarships/public/calls` | `ScholarshipsController.PublicCalls` (line 23) |  |
| GET | `/api/scholarships/public/funds` | `ScholarshipsController.PublicFunds` (line 20) |  |
| GET | `/api/scholarships/status/{referenceCode}` | `ScholarshipsController.Status` (line 34) | ScholarshipStatus |
| GET | `/api/site-content` | `SiteContentController.GetByGroup` (line 25) |  |
| GET | `/api/unsubscribe` | `UnsubscribeController.Unsubscribe` (line 25) | Unsubscribe |
| POST | `/api/unsubscribe/undo` | `UnsubscribeController.Undo` (line 33) | Unsubscribe |
| GET | `/api/verify/{shortCode}` | `CredentialVerificationController.Verify` (line 26) | CredentialVerification |
| GET | `/health` | `HealthController.GetHealth` (line 32) |  |

### 3.2 Anonymous + in-body Admin or SuperAdmin

Base policy: `[AllowAnonymous]`, no sign-in.

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| GET | `/api/news/{id:int}` | `NewsController.GetNewsById` (line 39) |  |

### 3.3 Authenticated

Base policy: any signed-in user (`[Authorize]` or the fallback policy).

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| GET | `/api/Family/links` | `FamilyLinkController.GetFamily` (line 96) |  |
| GET | `/api/Family/search` | `FamilyLinkController.Search` (line 117) |  |
| GET | `/api/Forum/categories` | `ForumController.GetCategories` (line 23) |  |
| GET | `/api/Forum/categories/{categoryId}/topics` | `ForumController.GetTopics` (line 29) |  |
| POST | `/api/Forum/topics` | `ForumController.CreateTopic` (line 50) |  |
| GET | `/api/Forum/topics/{topicId}` | `ForumController.GetTopic` (line 35) |  |
| GET | `/api/Forum/topics/{topicId}/posts` | `ForumController.GetPosts` (line 44) |  |
| POST | `/api/Forum/topics/{topicId}/posts` | `ForumController.CreatePost` (line 70) |  |
| GET | `/api/activity/me` | `ActivityController.GetMyActivity` (line 22) |  |
| POST | `/api/assistant/ask` | `AssistantController.Ask` (line 20) |  |
| POST | `/api/auth/admin/step-up/request` | `AuthController.RequestStepUp` (line 175) | Auth |
| POST | `/api/auth/admin/step-up/verify` | `AuthController.VerifyStepUp` (line 198) | Auth |
| GET | `/api/auth/authenticator` | `AuthController.GetAuthenticator` (line 238) | Auth |
| POST | `/api/auth/authenticator/confirm` | `AuthController.ConfirmAuthenticator` (line 297) | Auth |
| POST | `/api/auth/authenticator/setup-with-password` | `AuthController.SetupAuthenticatorWithPassword` (line 264) | Auth, SignIn |
| POST | `/api/auth/logout` | `AuthController.Logout` (line 158) |  |
| GET | `/api/auth/me` | `AuthController.Me` (line 135) |  |
| POST | `/api/auth/step-up/request` | `AuthController.RequestStepUp` (line 175) | Auth |
| POST | `/api/auth/step-up/verify` | `AuthController.VerifyStepUp` (line 198) | Auth |
| GET | `/api/campaigns/my-pledges` | `CampaignsController.GetMyPledges` (line 72) |  |
| GET | `/api/communications/me` | `MemberCommunicationsController.GetMine` (line 14) |  |
| GET | `/api/election-personas` | `ElectionPersonasReadController.List` (line 76) |  |
| POST | `/api/elections/nominations/{nominationId:int}/withdraw` | `ElectionsController.Withdraw` (line 397) |  |
| GET | `/api/elections/{id:int}/ballot` | `ElectionsController.Ballot` (line 78) |  |
| POST | `/api/elections/{id:int}/nominations` | `ElectionsController.Nominate` (line 269) |  |
| POST | `/api/elections/{id:int}/nominations/{nominationId:int}/photo` | `ElectionsController.UploadNominationPhoto` (line 343) |  |
| GET | `/api/elections/{id:int}/seats` | `ElectionsController.Seats` (line 255) |  |
| POST | `/api/events/registrations/{id:int}/cancel` | `EventsController.CancelRegistration` (line 174) |  |
| GET | `/api/family-links/my-family` | `FamilyLinkController.GetFamily` (line 96) |  |
| GET | `/api/family-links/received` | `FamilyLinkController.GetReceived` (line 85) |  |
| DELETE | `/api/family-links/remove/{requestId}` | `FamilyLinkController.Remove` (line 56) |  |
| POST | `/api/family-links/respond` | `FamilyLinkController.Respond` (line 47) |  |
| GET | `/api/family-links/search` | `FamilyLinkController.Search` (line 117) |  |
| POST | `/api/family-links/send` | `FamilyLinkController.Send` (line 32) |  |
| GET | `/api/family-links/sent` | `FamilyLinkController.GetSent` (line 76) |  |
| POST | `/api/family-links/{requestId}/cancel` | `FamilyLinkController.Cancel` (line 66) |  |
| POST | `/api/financials/record-payment` | `FinancialsController.RecordPayment` (line 50) |  |
| GET | `/api/financials/saved-methods` | `FinancialsController.GetSavedPaymentMethods` (line 268) |  |
| POST | `/api/financials/saved-methods` | `FinancialsController.AddSavedPaymentMethod` (line 278) |  |
| DELETE | `/api/financials/saved-methods/{id}` | `FinancialsController.DeleteSavedPaymentMethod` (line 288) |  |
| GET | `/api/governance/amendments` | `GovernanceController.GetAmendments` (line 70) |  |
| POST | `/api/governance/constitution/{id:int}/vote` | `GovernanceController.VoteOnAmendment` (line 74) |  |
| GET | `/api/me/election-appointments` | `ElectionAppointmentsController.Mine` (line 52) |  |
| POST | `/api/me/election-appointments/{id:int}/decline` | `ElectionAppointmentsController.Decline` (line 73) |  |
| GET | `/api/members/family` | `FamilyLinkController.GetFamily` (line 96) |  |
| POST | `/api/members/family` | `FamilyLinkController.Send` (line 32) |  |
| POST | `/api/mentorship` | `MentorshipController.SendRequest` (line 30) |  |
| GET | `/api/mentorship/received` | `MentorshipController.GetReceived` (line 58) |  |
| GET | `/api/mentorship/sent` | `MentorshipController.GetSent` (line 49) |  |
| POST | `/api/mentorship/{id}/complete` | `MentorshipController.MarkComplete` (line 77) |  |
| POST | `/api/mentorship/{id}/respond` | `MentorshipController.Respond` (line 67) |  |
| GET | `/api/messaging/conversations` | `MessagingController.GetConversations` (line 23) |  |
| GET | `/api/messaging/history/{otherUserId}` | `MessagingController.GetChatHistory` (line 33) |  |
| POST | `/api/messaging/mark-read/{messageId}` | `MessagingController.MarkAsRead` (line 55) |  |
| PATCH | `/api/messaging/read/{messageId}` | `MessagingController.MarkAsRead` (line 55) |  |
| GET | `/api/messaging/recent` | `MessagingController.GetConversations` (line 23) |  |
| POST | `/api/messaging/send` | `MessagingController.SendMessage` (line 67) |  |
| GET | `/api/messaging/unread` | `MessagingController.GetUnreadCount` (line 44) |  |
| GET | `/api/networking/member/{id}` | `NetworkingController.GetPublicProfile` (line 33) |  |
| GET | `/api/networking/organizations` | `NetworkingController.GetOrganizations` (line 42) |  |
| GET | `/api/news/my-submissions` | `NewsController.GetMySubmissions` (line 99) |  |
| POST | `/api/news/upload-image` | `NewsController.UploadImage` (line 168) |  |
| GET | `/api/notifications` | `NotificationController.GetMyNotifications` (line 45) |  |
| POST | `/api/notifications/device-token` | `NotificationController.RegisterDeviceToken` (line 30) |  |
| POST | `/api/notifications/read-all` | `NotificationController.MarkAllAsRead` (line 75) |  |
| POST | `/api/notifications/{id}/read` | `NotificationController.MarkAsRead` (line 63) |  |
| GET | `/api/pending/me/summary` | `PendingApprovalsController.GetMySummary` (line 69) |  |
| GET | `/api/polls/active` | `PollController.GetActivePolls` (line 32) |  |
| GET | `/api/polls/{id:int}/comments` | `PollController.GetComments` (line 64) |  |
| POST | `/api/polls/{id:int}/comments` | `PollController.PostComment` (line 74) |  |
| DELETE | `/api/polls/{id:int}/comments/{commentId:int}` | `PollController.RemoveComment` (line 83) |  |
| GET | `/api/polls/{id}` | `PollController.GetPoll` (line 41) |  |
| POST | `/api/polls/{id}/vote` | `PollController.Vote` (line 51) |  |
| GET | `/api/profile` | `ProfileController.GetProfile` (line 41) |  |
| PUT | `/api/profile` | `ProfileController.UpdateProfile` (line 53) |  |
| GET | `/api/profile/certificate` | `ProfileController.GetCertificate` (line 127) |  |
| GET | `/api/profile/certificate/pdf` | `ProfileController.GetCertificatePdf` (line 137) |  |
| POST | `/api/profile/change-password` | `ProfileController.ChangePassword` (line 74) |  |
| GET | `/api/profile/id-card` | `ProfileController.GetIDCard` (line 107) |  |
| GET | `/api/profile/id-card/pdf` | `ProfileController.GetIDCardPdf` (line 117) |  |
| POST | `/api/profile/photo` | `ProfileController.UploadPhoto` (line 147) |  |
| POST | `/api/profile/signature` | `ProfileController.UploadSignature` (line 166) |  |

### 3.4 Authenticated + in-body Admin

Base policy: any signed-in user (`[Authorize]` or the fallback policy).

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| GET | `/api/events/registration/{id}` | `EventsController.GetRegistrationForInvitation` (line 147) |  |

### 3.5 Authenticated + in-body Admin or SuperAdmin

Base policy: any signed-in user (`[Authorize]` or the fallback policy).

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| POST | `/api/archive/items` | `ArchiveController.CreateItem` (line 63) |  |
| GET | `/api/family-links/{memberId}/family` | `FamilyLinkController.GetPublicFamily` (line 105) |  |
| GET | `/api/financials/membership-history/{memberId}` | `FinancialsController.GetMembershipHistory` (line 233) |  |
| GET | `/api/financials/receipt/{paymentId}` | `FinancialsController.DownloadReceipt` (line 126) |  |
| POST | `/api/jobs` | `JobHubController.PostJob` (line 37) |  |
| PATCH | `/api/jobs/deactivate/{id}` | `JobHubController.DeactivateJob` (line 78) |  |
| DELETE | `/api/jobs/{id}` | `JobHubController.DeactivateJob` (line 78) |  |
| PUT | `/api/jobs/{id}` | `JobHubController.UpdateJob` (line 51) |  |
| POST | `/api/news/submit` | `NewsController.SubmitArticle` (line 111) |  |
| GET | `/api/secure-files/{*filePath}` | `SecureFilesController.GetSecureFile` (line 27) |  |

### 3.6 Authenticated + in-body SuperAdmin

Base policy: any signed-in user (`[Authorize]` or the fallback policy).

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| DELETE | `/api/Forum/posts/{postId}` | `ForumController.DeletePost` (line 106) |  |
| DELETE | `/api/Forum/topics/{topicId}` | `ForumController.DeleteTopic` (line 94) |  |
| GET | `/api/events/my-registrations` | `EventsController.GetMyRegistrations` (line 130) |  |
| GET | `/api/financials/my-dues` | `FinancialsController.GetMyDues` (line 149) |  |
| GET | `/api/financials/my-history` | `FinancialsController.GetMyPaymentHistory` (line 33) |  |

### 3.7 Authenticated + step-up

Base policy: any signed-in user (`[Authorize]` or the fallback policy).

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| DELETE | `/api/auth/authenticator` | `AuthController.RemoveAuthenticator` (line 325) | Auth |
| POST | `/api/auth/authenticator/recovery-codes` | `AuthController.RegenerateRecoveryCodes` (line 311) | Auth |
| POST | `/api/auth/authenticator/setup` | `AuthController.SetupAuthenticator` (line 250) | Auth |
| POST | `/api/elections/{id:int}/vote` | `ElectionsController.Vote` (line 411) |  |
| POST | `/api/me/election-appointments/{id:int}/accept` | `ElectionAppointmentsController.Accept` (line 62) |  |

### 3.8 MemberOnly

Base policy: `MemberOnly`: SuperAdmin, Admin or Member.

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| POST | `/api/gallery` | `GalleryController.SubmitMemberPhoto` (line 164) |  |
| POST | `/api/gallery/albums` | `GalleryController.CreateAlbum` (line 184) |  |
| GET | `/api/gallery/albums/mine` | `GalleryController.GetMyAlbums` (line 194) |  |
| GET | `/api/scholarships/applications/{applicationId:int}/review` | `ScholarshipsController.ReviewApplication` (line 44) |  |
| POST | `/api/scholarships/applications/{applicationId:int}/review` | `ScholarshipsController.SubmitReview` (line 51) |  |
| GET | `/api/scholarships/review-queue` | `ScholarshipsController.ReviewQueue` (line 41) |  |

### 3.9 MemberOnly + in-body Admin or SuperAdmin

Base policy: `MemberOnly`: SuperAdmin, Admin or Member.

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| POST | `/api/gallery/albums/{id}/photos` | `GalleryController.AddPhotoToAlbum` (line 204) |  |

### 3.10 ElectionStaff

Base policy: `ElectionStaff`: SuperAdmin, Admin or ElectionOfficial.

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| GET | `/api/elections/{id:int}/appointments` | `ElectionAppointmentsController.List` (line 18) |  |
| GET | `/api/elections/{id:int}/audit` | `ElectionsController.Audit` (line 122) |  |
<<<<<<< HEAD
| GET | `/api/elections/{id:int}/conflicts` | `ElectionsController.Conflicts` (line 335) |  |
| POST | `/api/elections/{id:int}/conflicts` | `ElectionsController.DeclareConflict` (line 315) |  |
| GET | `/api/elections/{id:int}/documents/{formCode}` | `ElectionsController.Document` (line 658) |  |
| GET | `/api/elections/{id:int}/key-copies` | `ElectionsController.KeyCopies` (line 598) |  |
| GET | `/api/elections/{id:int}/print-records` | `ElectionsController.ListPrints` (line 691) |  |
=======
| GET | `/api/elections/{id:int}/conflicts` | `ElectionsController.Conflicts` (line 326) |  |
| POST | `/api/elections/{id:int}/conflicts` | `ElectionsController.DeclareConflict` (line 306) |  |
| GET | `/api/elections/{id:int}/documents/{formCode}` | `ElectionsController.Document` (line 649) |  |
| GET | `/api/elections/{id:int}/key-copies` | `ElectionsController.KeyCopies` (line 589) |  |
| GET | `/api/elections/{id:int}/print-records` | `ElectionsController.ListPrints` (line 682) |  |
>>>>>>> a4ee7f4f9ea4d3778fe3c27dcc7e08e205cd34fb
| GET | `/api/elections/{id:int}/readiness` | `ElectionsController.Readiness` (line 174) |  |
| GET | `/api/elections/{id:int}/voter-roll` | `ElectionsController.GetVoterRoll` (line 249) |  |

### 3.11 ElectionStaff + step-up

Base policy: `ElectionStaff`: SuperAdmin, Admin or ElectionOfficial.

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| GET | `/api/admin/elections` | `AdminElectionsController.List` (line 22) |  |
<<<<<<< HEAD
| POST | `/api/admin/elections/{id:int}/ballot-key` | `AdminElectionsController.SetBallotKey` (line 155) |  |
| POST | `/api/admin/elections/{id:int}/candidates` | `AdminElectionsController.AddCandidate` (line 208) |  |
| DELETE | `/api/admin/elections/{id:int}/candidates/{candidateId:int}` | `AdminElectionsController.RemoveCandidate` (line 229) |  |
| POST | `/api/admin/elections/{id:int}/close` | `AdminElectionsController.Close` (line 191) |  |
| POST | `/api/admin/elections/{id:int}/declare-uncontested` | `AdminElectionsController.DeclareUncontested` (line 104) |  |
| PUT | `/api/admin/elections/{id:int}/form-details` | `AdminElectionsController.UpdateFormDetails` (line 246) |  |
| GET | `/api/admin/elections/{id:int}/nominations` | `AdminElectionsController.Nominations` (line 258) |  |
| PUT | `/api/admin/elections/{id:int}/nominations/{nominationId:int}/consent` | `AdminElectionsController.RecordConsent` (line 264) |  |
| GET | `/api/admin/elections/{id:int}/nominations/{nominationId:int}/scrutiny-checks` | `AdminElectionsController.GetScrutinyChecks` (line 277) |  |
| PUT | `/api/admin/elections/{id:int}/nominations/{nominationId:int}/scrutiny-checks` | `AdminElectionsController.SetScrutinyCheck` (line 282) |  |
| POST | `/api/admin/elections/{id:int}/polling-extension` | `AdminElectionsController.ExtendPolling` (line 132) |  |
| POST | `/api/admin/elections/{id:int}/publish` | `AdminElectionsController.Publish` (line 98) |  |
| GET | `/api/admin/elections/{id:int}/recounts` | `AdminElectionsController.ListRecounts` (line 295) |  |
| POST | `/api/admin/elections/{id:int}/recounts` | `AdminElectionsController.RecordRecount` (line 300) |  |
| PUT | `/api/admin/elections/{id:int}/recounts/{recountId:int}/decision` | `AdminElectionsController.DecideRecount` (line 310) |  |
| PUT | `/api/admin/elections/{id:int}/recounts/{recountId:int}/figures` | `AdminElectionsController.RecordRecountFigures` (line 321) |  |
| POST | `/api/admin/elections/{id:int}/seats/{seatId:int}/reopen-nominations` | `AdminElectionsController.ReopenNominations` (line 178) |  |
| POST | `/api/elections/appointments/{id:int}/revoke` | `ElectionAppointmentsController.Revoke` (line 42) |  |
| POST | `/api/elections/approvals/{approvalId:int}/approve` | `ElectionsController.Approve` (line 606) |  |
| POST | `/api/elections/approvals/{approvalId:int}/reject` | `ElectionsController.Reject` (line 646) |  |
| POST | `/api/elections/nominations/{nominationId:int}/photo/approve` | `ElectionsController.ApproveNominationPhoto` (line 370) |  |
| POST | `/api/elections/nominations/{nominationId:int}/photo/reject` | `ElectionsController.RejectNominationPhoto` (line 378) |  |
| POST | `/api/elections/nominations/{nominationId:int}/scrutiny` | `ElectionsController.Scrutinise` (line 293) |  |
| POST | `/api/elections/{id:int}/appointments` | `ElectionAppointmentsController.Appoint` (line 30) |  |
| GET | `/api/elections/{id:int}/approvals` | `ElectionsController.Approvals` (line 548) |  |
| POST | `/api/elections/{id:int}/count` | `ElectionsController.Count` (line 445) |  |
| POST | `/api/elections/{id:int}/declare` | `ElectionsController.Declare` (line 519) |  |
| POST | `/api/elections/{id:int}/key-copy/confirm` | `ElectionsController.ConfirmKeyCopy` (line 580) |  |
| POST | `/api/elections/{id:int}/key-destroyed` | `ElectionsController.KeyDestroyed` (line 562) |  |
| GET | `/api/elections/{id:int}/paper-count` | `ElectionsController.PaperCount` (line 474) |  |
| POST | `/api/elections/{id:int}/paper-count` | `ElectionsController.RecordPaperCount` (line 482) |  |
| POST | `/api/elections/{id:int}/paper-count/approve` | `ElectionsController.ApprovePaperCount` (line 495) |  |
| POST | `/api/elections/{id:int}/phase` | `ElectionsController.SetPhase` (line 154) |  |
| POST | `/api/elections/{id:int}/print-records/{printId:guid}/revoke` | `ElectionsController.RevokePrint` (line 699) |  |
=======
| POST | `/api/admin/elections/{id:int}/ballot-key` | `AdminElectionsController.SetBallotKey` (line 185) |  |
| POST | `/api/admin/elections/{id:int}/candidates` | `AdminElectionsController.AddCandidate` (line 238) |  |
| DELETE | `/api/admin/elections/{id:int}/candidates/{candidateId:int}` | `AdminElectionsController.RemoveCandidate` (line 259) |  |
| POST | `/api/admin/elections/{id:int}/close` | `AdminElectionsController.Close` (line 221) |  |
| POST | `/api/admin/elections/{id:int}/declare-uncontested` | `AdminElectionsController.DeclareUncontested` (line 104) |  |
| PUT | `/api/admin/elections/{id:int}/form-details` | `AdminElectionsController.UpdateFormDetails` (line 276) |  |
| GET | `/api/admin/elections/{id:int}/nominations` | `AdminElectionsController.Nominations` (line 288) |  |
| PUT | `/api/admin/elections/{id:int}/nominations/{nominationId:int}/consent` | `AdminElectionsController.RecordConsent` (line 294) |  |
| GET | `/api/admin/elections/{id:int}/nominations/{nominationId:int}/scrutiny-checks` | `AdminElectionsController.GetScrutinyChecks` (line 307) |  |
| PUT | `/api/admin/elections/{id:int}/nominations/{nominationId:int}/scrutiny-checks` | `AdminElectionsController.SetScrutinyCheck` (line 312) |  |
| POST | `/api/admin/elections/{id:int}/polling-extension` | `AdminElectionsController.ExtendPolling` (line 162) |  |
| POST | `/api/admin/elections/{id:int}/publish` | `AdminElectionsController.Publish` (line 98) |  |
| GET | `/api/admin/elections/{id:int}/recounts` | `AdminElectionsController.ListRecounts` (line 325) |  |
| POST | `/api/admin/elections/{id:int}/recounts` | `AdminElectionsController.RecordRecount` (line 330) |  |
| PUT | `/api/admin/elections/{id:int}/recounts/{recountId:int}/decision` | `AdminElectionsController.DecideRecount` (line 340) |  |
| PUT | `/api/admin/elections/{id:int}/recounts/{recountId:int}/figures` | `AdminElectionsController.RecordRecountFigures` (line 351) |  |
| POST | `/api/admin/elections/{id:int}/seats/{seatId:int}/reopen-nominations` | `AdminElectionsController.ReopenNominations` (line 208) |  |
| POST | `/api/elections/appointments/{id:int}/revoke` | `ElectionAppointmentsController.Revoke` (line 42) |  |
| POST | `/api/elections/approvals/{approvalId:int}/approve` | `ElectionsController.Approve` (line 597) |  |
| POST | `/api/elections/approvals/{approvalId:int}/reject` | `ElectionsController.Reject` (line 637) |  |
| POST | `/api/elections/nominations/{nominationId:int}/photo/approve` | `ElectionsController.ApproveNominationPhoto` (line 361) |  |
| POST | `/api/elections/nominations/{nominationId:int}/photo/reject` | `ElectionsController.RejectNominationPhoto` (line 369) |  |
| POST | `/api/elections/nominations/{nominationId:int}/scrutiny` | `ElectionsController.Scrutinise` (line 284) |  |
| POST | `/api/elections/{id:int}/appointments` | `ElectionAppointmentsController.Appoint` (line 30) |  |
| GET | `/api/elections/{id:int}/approvals` | `ElectionsController.Approvals` (line 539) |  |
| POST | `/api/elections/{id:int}/count` | `ElectionsController.Count` (line 436) |  |
| POST | `/api/elections/{id:int}/declare` | `ElectionsController.Declare` (line 510) |  |
| POST | `/api/elections/{id:int}/key-copy/confirm` | `ElectionsController.ConfirmKeyCopy` (line 571) |  |
| POST | `/api/elections/{id:int}/key-destroyed` | `ElectionsController.KeyDestroyed` (line 553) |  |
| GET | `/api/elections/{id:int}/paper-count` | `ElectionsController.PaperCount` (line 465) |  |
| POST | `/api/elections/{id:int}/paper-count` | `ElectionsController.RecordPaperCount` (line 473) |  |
| POST | `/api/elections/{id:int}/paper-count/approve` | `ElectionsController.ApprovePaperCount` (line 486) |  |
| POST | `/api/elections/{id:int}/phase` | `ElectionsController.SetPhase` (line 154) |  |
| POST | `/api/elections/{id:int}/print-records/{printId:guid}/revoke` | `ElectionsController.RevokePrint` (line 690) |  |
>>>>>>> a4ee7f4f9ea4d3778fe3c27dcc7e08e205cd34fb
| POST | `/api/elections/{id:int}/readiness/attest` | `ElectionsController.AttestReadiness` (line 182) |  |
| POST | `/api/elections/{id:int}/seats` | `ElectionsController.AddSeat` (line 201) |  |
| POST | `/api/elections/{id:int}/voter-roll/freeze` | `ElectionsController.FreezeRoll` (line 218) |  |
| POST | `/api/elections/{id:int}/voter-roll/unfreeze` | `ElectionsController.UnfreezeRoll` (line 226) |  |

### 3.12 AdminOnly

Base policy: `AdminOnly`: SuperAdmin or Admin.

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| POST | `/api/Theme` | `ThemeController.CreateTheme` (line 39) |  |
| GET | `/api/Theme/all` | `ThemeController.GetAllThemes` (line 32) |  |
| DELETE | `/api/Theme/{id}` | `ThemeController.DeleteTheme` (line 69) |  |
| PUT | `/api/Theme/{id}` | `ThemeController.UpdateTheme` (line 54) |  |
| GET | `/api/activity/admin/{memberId}` | `ActivityController.GetMemberActivity` (line 34) |  |
| GET | `/api/admin/comm/batches/{id:int}` | `CommunicationController.GetBatch` (line 100) |  |
| GET | `/api/admin/comm/logs` | `CommunicationController.GetLogs` (line 33) |  |
| GET | `/api/admin/comm/member/{memberId:int}` | `CommunicationController.GetMemberLogs` (line 40) |  |
| POST | `/api/admin/comm/send-batch` | `CommunicationController.SendBatch` (line 81) |  |
| POST | `/api/admin/comm/send-batch/preview` | `CommunicationController.PreviewBatch` (line 69) |  |
| POST | `/api/admin/comm/send-custom` | `CommunicationController.SendCustom` (line 123) |  |
| POST | `/api/admin/comm/send-type` | `CommunicationController.SendType` (line 113) |  |
| GET | `/api/admin/comm/templates` | `CommunicationController.GetTemplates` (line 26) |  |
| POST | `/api/admin/comm/templates` | `CommunicationController.CreateTemplate` (line 55) |  |
| DELETE | `/api/admin/comm/templates/{id}` | `CommunicationController.DeleteTemplate` (line 62) |  |
| PUT | `/api/admin/comm/templates/{id}` | `CommunicationController.UpdateTemplate` (line 47) |  |
| GET | `/api/admin/contact-messages` | `AdminController.GetContactMessages` (line 334) |  |
| DELETE | `/api/admin/contact-messages/{id}` | `AdminController.DeleteContactMessage` (line 349) |  |
| POST | `/api/admin/contact-messages/{id}/read` | `AdminController.MarkMessageAsRead` (line 341) |  |
| POST | `/api/admin/governance/amendments` | `AdminGovernanceController.OpenAmendment` (line 203) |  |
| GET | `/api/admin/governance/amendments/{id:int}/tally` | `AdminGovernanceController.GetAmendmentTally` (line 216) |  |
| POST | `/api/admin/governance/members/{ecMemberId}/end-term` | `AdminGovernanceController.EndTerm` (line 107) |  |
| GET | `/api/admin/governance/periods` | `AdminGovernanceController.GetPeriods` (line 25) |  |
| POST | `/api/admin/governance/periods` | `AdminGovernanceController.CreatePeriod` (line 32) |  |
| GET | `/api/admin/governance/periods/{id:int}/handover-checks` | `AdminGovernanceController.GetHandoverChecks` (line 225) |  |
| PUT | `/api/admin/governance/periods/{id:int}/handover-checks` | `AdminGovernanceController.SetHandoverCheck` (line 229) |  |
| GET | `/api/admin/governance/periods/{id:int}/quorum` | `AdminGovernanceController.GetQuorum` (line 220) |  |
| PUT | `/api/admin/governance/periods/{id}` | `AdminGovernanceController.UpdatePeriod` (line 46) |  |
| POST | `/api/admin/governance/periods/{id}/activate` | `AdminGovernanceController.ActivatePeriod` (line 61) |  |
| GET | `/api/admin/governance/periods/{id}/members` | `AdminGovernanceController.GetCommitteeMembers` (line 76) |  |
| POST | `/api/admin/governance/periods/{id}/members` | `AdminGovernanceController.AssignMember` (line 90) |  |
| GET | `/api/admin/governance/periods/{id}/seats` | `AdminGovernanceController.GetCommitteeSeats` (line 83) |  |
| GET | `/api/admin/governance/positions` | `AdminGovernanceController.GetPositions` (line 123) |  |
| POST | `/api/admin/governance/positions` | `AdminGovernanceController.CreatePosition` (line 127) |  |
| GET | `/api/admin/governance/positions/invalid-rows` | `AdminGovernanceController.GetInvalidPositionRows` (line 173) |  |
| POST | `/api/admin/governance/positions/repair` | `AdminGovernanceController.RepairPosition` (line 177) |  |
| DELETE | `/api/admin/governance/positions/{id:int}` | `AdminGovernanceController.DeletePosition` (line 160) |  |
| PUT | `/api/admin/governance/positions/{id:int}` | `AdminGovernanceController.UpdatePosition` (line 140) |  |
| POST | `/api/admin/governance/positions/{id:int}/restore` | `AdminGovernanceController.RestorePosition` (line 157) |  |
| POST | `/api/admin/governance/positions/{id:int}/retire` | `AdminGovernanceController.RetirePosition` (line 154) |  |
| POST | `/api/admin/members/import` | `MemberImportController.Import` (line 34) |  |
| GET | `/api/admin/members/import/export` | `MemberImportController.Export` (line 90) |  |
| POST | `/api/admin/members/import/preview` | `MemberImportController.Preview` (line 26) |  |
| POST | `/api/admin/members/{id}/approve` | `AdminController.ApproveMember` (line 91) |  |
| GET | `/api/admin/members/{id}/certificate` | `AdminController.GetMemberCertificate` (line 320) |  |
| GET | `/api/admin/members/{id}/certificate/pdf` | `AdminController.GetMemberCertificatePdf` (line 327) |  |
| GET | `/api/admin/members/{id}/credentials` | `AdminController.GetCredentials` (line 84) |  |
| GET | `/api/admin/members/{id}/documents` | `AdminController.GetDocuments` (line 76) |  |
| PATCH | `/api/admin/members/{id}/documents` | `AdminController.UpdateMemberDocuments` (line 245) |  |
| GET | `/api/admin/members/{id}/id-card` | `AdminController.GetMemberIDCard` (line 281) |  |
| GET | `/api/admin/members/{id}/id-card/pdf` | `AdminController.GetMemberIDCardPdf` (line 288) |  |
| POST | `/api/admin/members/{id}/photo` | `AdminController.UpdateMemberPhoto` (line 225) |  |
| POST | `/api/admin/members/{id}/reactivate` | `AdminController.ReactivateMember` (line 182) |  |
| POST | `/api/admin/members/{id}/reject` | `AdminController.RejectMember` (line 135) |  |
| POST | `/api/admin/members/{id}/revert-approval` | `AdminController.RevertMemberApproval` (line 118) |  |
| POST | `/api/admin/members/{id}/signature` | `AdminController.UpdateMemberSignature` (line 235) |  |
| GET | `/api/admin/polls` | `AdminPollController.GetAllPolls` (line 32) |  |
| POST | `/api/admin/polls` | `AdminPollController.CreatePoll` (line 39) |  |
| PUT | `/api/admin/polls/{id:int}/comments` | `AdminPollController.SetAllowComments` (line 62) |  |
| PUT | `/api/admin/polls/{id:int}/comments/lock` | `AdminPollController.SetCommentsLocked` (line 55) |  |
| DELETE | `/api/admin/polls/{id}` | `AdminPollController.DeletePoll` (line 78) |  |
| PUT | `/api/admin/polls/{id}/toggle` | `AdminPollController.ToggleStatus` (line 70) |  |
| GET | `/api/admin/social-auth` | `AdminSocialAuthController.GetConfigs` (line 23) |  |
| PUT | `/api/admin/social-auth/{provider}` | `AdminSocialAuthController.UpdateConfig` (line 38) |  |
| POST | `/api/admin/social-auth/{provider}/toggle` | `AdminSocialAuthController.Toggle` (line 53) |  |
| GET | `/api/archive/admin/collections` | `ArchiveController.AdminCollections` (line 37) |  |
| POST | `/api/archive/admin/collections` | `ArchiveController.CreateCollection` (line 42) |  |
| DELETE | `/api/archive/admin/collections/{id:int}` | `ArchiveController.DeleteCollection` (line 58) |  |
| PUT | `/api/archive/admin/collections/{id:int}` | `ArchiveController.UpdateCollection` (line 50) |  |
| GET | `/api/archive/admin/items` | `ArchiveController.AdminItems` (line 32) |  |
| DELETE | `/api/archive/admin/items/{id:int}` | `ArchiveController.DeleteItem` (line 85) |  |
| PUT | `/api/archive/admin/items/{id:int}` | `ArchiveController.UpdateItem` (line 77) |  |
| POST | `/api/archive/admin/items/{id:int}/moderate` | `ArchiveController.ModerateItem` (line 90) |  |
| POST | `/api/campaigns/admin` | `CampaignsController.Create` (line 89) |  |
| PUT | `/api/campaigns/admin` | `CampaignsController.Update` (line 107) |  |
| GET | `/api/campaigns/admin/all` | `CampaignsController.GetAllForAdmin` (line 82) |  |
| POST | `/api/campaigns/admin/pledges/confirm-receipt` | `CampaignsController.ConfirmReceipt` (line 129) |  |
| GET | `/api/campaigns/admin/tiers` | `CampaignsController.GetTiers` (line 140) |  |
| POST | `/api/campaigns/admin/tiers` | `CampaignsController.CreateTier` (line 147) |  |
| GET | `/api/campaigns/admin/{campaignId}/pledges` | `CampaignsController.GetPledgesForAdmin` (line 122) |  |
| POST | `/api/election-content` | `ElectionContentController.Create` (line 59) |  |
| GET | `/api/election-content/admin` | `ElectionContentController.GetAll` (line 44) |  |
| GET | `/api/election-content/admin/{id:int}` | `ElectionContentController.GetById` (line 51) |  |
| PUT | `/api/election-content/{id:int}` | `ElectionContentController.Update` (line 70) |  |
<<<<<<< HEAD
| GET | `/api/elections/forms/{code}/blank` | `ElectionsController.BlankForm` (line 714) |  |
=======
| GET | `/api/elections/forms/{code}/blank` | `ElectionsController.BlankForm` (line 705) |  |
>>>>>>> a4ee7f4f9ea4d3778fe3c27dcc7e08e205cd34fb
| POST | `/api/events/admin` | `EventsController.CreateEvent` (line 202) |  |
| GET | `/api/events/admin/all` | `EventsController.GetAllEventsForAdmin` (line 194) |  |
| POST | `/api/events/admin/approve-registration` | `EventsController.ApproveRegistration` (line 258) |  |
| POST | `/api/events/admin/budget` | `EventsController.UpdateBudget` (line 331) |  |
| POST | `/api/events/admin/checkin/qr` | `EventsController.QRCodeCheckIn` (line 280) |  |
| POST | `/api/events/admin/expenses` | `EventsController.AddExpense` (line 339) |  |
| DELETE | `/api/events/admin/expenses/{id}` | `EventsController.DeleteExpense` (line 347) |  |
| GET | `/api/events/admin/registrations` | `EventsController.GetAllRegistrations` (line 250) |  |
| POST | `/api/events/admin/registrations/{id}/send-invitation` | `EventsController.SendInvitation` (line 272) |  |
| POST | `/api/events/admin/tasks` | `EventsController.CreateTask` (line 299) |  |
| DELETE | `/api/events/admin/tasks/{id}` | `EventsController.DeleteTask` (line 315) |  |
| POST | `/api/events/admin/tasks/{id}/toggle` | `EventsController.ToggleTask` (line 307) |  |
| GET | `/api/events/admin/{eventId}/budget` | `EventsController.GetEventBudget` (line 323) |  |
| GET | `/api/events/admin/{eventId}/tasks` | `EventsController.GetEventTasks` (line 291) |  |
| DELETE | `/api/events/admin/{id}` | `EventsController.DeleteEvent` (line 219) |  |
| PUT | `/api/events/admin/{id}` | `EventsController.UpdateEvent` (line 210) |  |
| POST | `/api/events/admin/{id}/logo` | `EventsController.UploadEventLogo` (line 227) |  |
| POST | `/api/financials/dues/generate` | `FinancialsController.GenerateAnnualDues` (line 176) |  |
| GET | `/api/financials/member/{memberId}/history` | `FinancialsController.GetMemberPaymentHistory` (line 261) |  |
| DELETE | `/api/financials/payment/{id}` | `FinancialsController.DeletePayment` (line 248) |  |
| GET | `/api/financials/pending` | `FinancialsController.GetPendingPayments` (line 79) |  |
| POST | `/api/financials/{id:int}/reject` | `FinancialsController.RejectPayment` (line 104) |  |
| POST | `/api/financials/{id:int}/verify` | `FinancialsController.VerifyPayment` (line 88) |  |
| POST | `/api/gallery/admin` | `GalleryController.CreateGallery` (line 106) |  |
| GET | `/api/gallery/admin/pending` | `GalleryController.GetPendingApprovals` (line 229) |  |
| DELETE | `/api/gallery/admin/photos/{photoId}` | `GalleryController.RemovePhoto` (line 154) |  |
| DELETE | `/api/gallery/admin/{id}` | `GalleryController.DeleteGallery` (line 146) |  |
| PUT | `/api/gallery/admin/{id}` | `GalleryController.UpdateGallery` (line 120) |  |
| POST | `/api/gallery/admin/{id}/approve` | `GalleryController.ApproveGallery` (line 238) |  |
| POST | `/api/gallery/admin/{id}/photos` | `GalleryController.AddPhotos` (line 138) |  |
| POST | `/api/gallery/admin/{id}/reject` | `GalleryController.RejectGallery` (line 246) |  |
| PATCH | `/api/gallery/admin/{id}/toggle-active` | `GalleryController.ToggleActive` (line 72) |  |
| PATCH | `/api/gallery/admin/{id}/toggle-featured` | `GalleryController.ToggleFeatured` (line 84) |  |
| GET | `/api/gallery/all` | `GalleryController.GetAllGalleries` (line 63) |  |
| POST | `/api/gallery/photos/{photoId}/approve` | `GalleryController.ApprovePhoto` (line 254) |  |
| POST | `/api/gallery/photos/{photoId}/reject` | `GalleryController.RejectPhoto` (line 262) |  |
| POST | `/api/gallery/upload-photo` | `GalleryController.UploadPhoto` (line 29) |  |
| GET | `/api/jobs/admin/pending` | `JobHubController.GetPendingJobs` (line 97) |  |
| POST | `/api/jobs/admin/{id}/approve` | `JobHubController.ApproveJob` (line 105) |  |
| POST | `/api/jobs/admin/{id}/reject` | `JobHubController.RejectJob` (line 113) |  |
| POST | `/api/lookups` | `LookupsController.CreateLookup` (line 53) |  |
| DELETE | `/api/lookups/{id}` | `LookupsController.DeleteLookup` (line 70) |  |
| PUT | `/api/lookups/{id}` | `LookupsController.UpdateLookup` (line 61) |  |
| GET | `/api/mentorship/admin/all` | `MentorshipController.GetAllForAdmin` (line 88) |  |
| POST | `/api/mentorship/admin/{id}/close` | `MentorshipController.AdminClose` (line 96) |  |
| POST | `/api/news` | `NewsController.CreateNews` (line 68) |  |
| GET | `/api/news/News/Pending` | `NewsController.GetPendingSubmissions` (line 60) |  |
| GET | `/api/news/admin` | `NewsController.GetAllNewsForAdmin` (line 50) |  |
| GET | `/api/news/admin/pending` | `NewsController.GetPendingSubmissions` (line 60) |  |
| POST | `/api/news/admin/{id:int}/approve` | `NewsController.ApproveArticle` (line 135) |  |
| POST | `/api/news/admin/{id:int}/reject` | `NewsController.RejectArticle` (line 144) |  |
| GET | `/api/news/pending` | `NewsController.GetPendingSubmissions` (line 60) |  |
| POST | `/api/news/upload-document` | `NewsController.UploadDocument` (line 209) |  |
| DELETE | `/api/news/{id:int}` | `NewsController.DeleteNews` (line 91) |  |
| PUT | `/api/news/{id:int}` | `NewsController.UpdateNews` (line 82) |  |
| POST | `/api/news/{id:int}/approve` | `NewsController.ApproveArticle` (line 135) |  |
| DELETE | `/api/news/{id:int}/collaborators/{userId:int}` | `NewsController.RemoveCollaborator` (line 160) |  |
| POST | `/api/news/{id:int}/collaborators/{userId:int}` | `NewsController.AddCollaborator` (line 152) |  |
| POST | `/api/news/{id:int}/reject` | `NewsController.RejectArticle` (line 144) |  |
| GET | `/api/pending/admin/summary` | `PendingApprovalsController.GetAdminSummary` (line 45) |  |
| GET | `/api/scholarships/admin/applications` | `ScholarshipsController.AdminApplications` (line 59) |  |
| POST | `/api/scholarships/admin/awards` | `ScholarshipsController.CreateAward` (line 73) |  |
| POST | `/api/scholarships/admin/awards/{awardId:int}/disburse` | `ScholarshipsController.Disburse` (line 80) |  |
| POST | `/api/scholarships/admin/calls` | `ScholarshipsController.CreateCall` (line 65) |  |
| POST | `/api/scholarships/admin/funds` | `ScholarshipsController.CreateFund` (line 62) |  |
| POST | `/api/site-content` | `SiteContentController.Create` (line 49) |  |
| GET | `/api/site-content/admin` | `SiteContentController.GetAll` (line 33) |  |
| DELETE | `/api/site-content/{id:int}` | `SiteContentController.Delete` (line 76) |  |
| GET | `/api/site-content/{id:int}` | `SiteContentController.GetById` (line 41) |  |
| PUT | `/api/site-content/{id:int}` | `SiteContentController.Update` (line 59) |  |

### 3.13 AdminOnly + in-body SuperAdmin

Base policy: `AdminOnly`: SuperAdmin or Admin.

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| GET | `/api/admin/members` | `AdminController.GetAllMembers` (line 45) |  |
| GET | `/api/admin/members/{id}` | `AdminController.GetMemberById` (line 67) |  |
| PUT | `/api/admin/members/{id}` | `AdminController.UpdateMemberAdmin` (line 192) |  |
| GET | `/api/admin/stats` | `AdminController.GetStats` (line 29) |  |

### 3.14 AdminOnly + step-up

Base policy: `AdminOnly`: SuperAdmin or Admin.

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| POST | `/api/admin/elections` | `AdminElectionsController.Create` (line 43) |  |
<<<<<<< HEAD
| DELETE | `/api/admin/governance/members/{ecMemberId}/hard-delete` | `AdminGovernanceController.DeleteECMember` (line 250) |  |
=======
| GET | `/api/admin/elections/purge-candidates` | `AdminElectionsController.PurgeCandidates` (line 133) |  |
| POST | `/api/admin/elections/{id:int}/purge` | `AdminElectionsController.Purge` (line 139) |  |
| GET | `/api/admin/elections/{id:int}/purge-record` | `AdminElectionsController.PurgeRecord` (line 156) |  |
| DELETE | `/api/admin/governance/members/{ecMemberId}/hard-delete` | `AdminGovernanceController.DeleteECMember` (line 228) |  |
>>>>>>> a4ee7f4f9ea4d3778fe3c27dcc7e08e205cd34fb
| POST | `/api/admin/sync-members` | `AdminController.SyncMembers` (line 38) |  |
| POST | `/api/elections` | `ElectionsController.Create` (line 28) |  |
| POST | `/api/verify/{shortCode}/reissue` | `CredentialVerificationController.Reissue` (line 53) |  |
| POST | `/api/verify/{shortCode}/revoke` | `CredentialVerificationController.Revoke` (line 37) |  |

### 3.15 AdminOnly + step-up + in-body SuperAdmin

Base policy: `AdminOnly`: SuperAdmin or Admin.

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| POST | `/api/admin/members/{id}/reset-password-admin` | `AdminController.ResetPasswordAdmin` (line 296) |  |

### 3.16 SuperAdminOnly

Base policy: `SuperAdminOnly`: SuperAdmin only.

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| GET | `/api/activity/admin/global` | `ActivityController.GetGlobalActivity` (line 42) |  |
| GET | `/api/admin/dev-tracker` | `AdminDevTrackerController.GetOpenItems` (line 24) |  |
| GET | `/api/admin/election-personas` | `ElectionPersonasController.List` (line 16) |  |
| GET | `/api/admin/error-logs` | `AdminErrorLogsController.GetErrorLogs` (line 22) |  |
| POST | `/api/admin/members/{id}/restore` | `AdminController.RestoreMember` (line 174) |  |
| PUT | `/api/config` | `OrgConfigController.UpdateConfig` (line 24) |  |
| GET | `/api/financials/fees/config` | `FinancialsController.GetFeeConfigs` (line 184) |  |
| POST | `/api/financials/fees/config` | `FinancialsController.AddFeeConfig` (line 192) |  |
| PUT | `/api/financials/fees/config` | `FinancialsController.UpdateFeeConfig` (line 213) |  |
| GET | `/api/ledger` | `FinancialLedgerController.GetRecords` (line 24) |  |
| GET | `/api/ledger/export/csv` | `FinancialLedgerController.ExportCsv` (line 73) |  |
| GET | `/api/ledger/summary` | `FinancialLedgerController.GetSummary` (line 31) |  |
| POST | `/api/payment-config/admin` | `PaymentConfigController.CreateConfig` (line 75) |  |
| POST | `/api/payment-config/admin/seed-defaults` | `PaymentConfigController.SeedDefaults` (line 157) |  |
| POST | `/api/payment-config/admin/{id}/toggle` | `PaymentConfigController.ToggleConfig` (line 109) |  |
| GET | `/api/roles` | `RolesController.GetRoles` (line 78) |  |
| GET | `/api/roles/users` | `RolesController.GetUsers` (line 30) |  |

### 3.17 SuperAdminOnly + in-body SuperAdmin

Base policy: `SuperAdminOnly`: SuperAdmin only.

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| GET | `/api/payment-config/admin/all` | `PaymentConfigController.GetAllConfigs` (line 53) |  |
| PUT | `/api/payment-config/admin/{id}` | `PaymentConfigController.UpdateConfig` (line 91) |  |

### 3.18 SuperAdminOnly + step-up

Base policy: `SuperAdminOnly`: SuperAdmin only.

| Verb | Path | Action | Rate limit |
|---|---|---|---|
| POST | `/api/admin/election-personas` | `ElectionPersonasController.Create` (line 21) |  |
| DELETE | `/api/admin/election-personas/{id:int}` | `ElectionPersonasController.Delete` (line 49) |  |
| PUT | `/api/admin/election-personas/{id:int}` | `ElectionPersonasController.Update` (line 30) |  |
| POST | `/api/admin/election-personas/{id:int}/active` | `ElectionPersonasController.SetActive` (line 44) |  |
| GET | `/api/admin/elections/rules-unlock` | `ElectionRulesUnlockController.Get` (line 23) |  |
| POST | `/api/admin/elections/rules-unlock` | `ElectionRulesUnlockController.Open` (line 30) |  |
| POST | `/api/admin/elections/rules-unlock/close` | `ElectionRulesUnlockController.Close` (line 50) |  |
| POST | `/api/admin/members/bulk-archive-inactive` | `AdminController.BulkArchiveInactive` (line 166) |  |
| DELETE | `/api/admin/members/{id}` | `AdminController.ArchiveMember` (line 156) |  |
<<<<<<< HEAD
| POST | `/api/elections/appointments/{appointmentId:int}/emergency-revoke` | `ElectionsController.EmergencyRevoke` (line 633) |  |
| POST | `/api/ledger` | `FinancialLedgerController.AddRecord` (line 39) |  |
| POST | `/api/ledger/{id:int}/reverse` | `FinancialLedgerController.ReverseRecord` (line 56) |  |
=======
| POST | `/api/elections/appointments/{appointmentId:int}/emergency-revoke` | `ElectionsController.EmergencyRevoke` (line 624) |  |
| POST | `/api/ledger` | `FinancialLedgerController.AddRecord` (line 38) |  |
| DELETE | `/api/ledger/{id}` | `FinancialLedgerController.DeleteRecord` (line 69) |  |
| PUT | `/api/ledger/{id}` | `FinancialLedgerController.UpdateRecord` (line 54) |  |
>>>>>>> a4ee7f4f9ea4d3778fe3c27dcc7e08e205cd34fb
| DELETE | `/api/payment-config/admin/{id}` | `PaymentConfigController.DeleteConfig` (line 120) |  |
| POST | `/api/roles` | `RolesController.CreateRole` (line 86) |  |
| POST | `/api/roles/assign` | `RolesController.AssignRole` (line 94) |  |
| POST | `/api/roles/remove` | `RolesController.RemoveRole` (line 103) |  |
| POST | `/api/roles/users` | `RolesController.CreateAdmin` (line 50) |  |
| DELETE | `/api/roles/users/{id}` | `RolesController.DeleteUser` (line 112) |  |
| DELETE | `/api/roles/users/{id}/authenticator` | `RolesController.ResetAuthenticator` (line 154) |  |
| POST | `/api/roles/users/{id}/disable` | `RolesController.DisableUser` (line 123) |  |
| POST | `/api/roles/users/{id}/enable` | `RolesController.EnableUser` (line 132) |  |
| POST | `/api/roles/users/{id}/reset-password-admin` | `RolesController.ResetPasswordAdmin` (line 141) |  |
| POST | `/api/roles/users/{id}/unlock` | `RolesController.UnlockUser` (line 166) |  |

## 4. Findings

- `AdminOnly` is written two ways: `Constants.Policies.AdminOnly` and `Policies.AdminOnly` (with a
  `using static`). Both resolve to the same constant, so this is a style gap, not a bug.
- Fixed since the 2026-09-26 review: in-body role checks used the literal strings `"Admin"` and
  `"SuperAdmin"` in 24 routes and in `NotificationHub`; they now use `Constants.Roles`.
  `FinancialsController.DownloadReceipt` called `Forbid(string)`, which takes a scheme name and so
  gave a 500; it now calls `Forbid()` (`FinancialsController.cs:102` explains why). No test read
  the attributes across all controllers; `AuthorizationPolicyReflectionTests` now does (84.44).

## 5. Tests that pin authorization

| Test file | What it pins |
|---|---|
| `GHCAA.Tests/Controllers/AuthorizationPolicyReflectionTests.cs` | every action's effective policy, `[AllowAnonymous]` and `[RequireStepUp]`, read by reflection and compared with a list kept in step with section 3 (84.44) |
| `GHCAA.Tests/Filters/RequireStepUpAttributeTests.cs` | step-up denied when the claim is missing, not a number or expired; allowed when recent; TTL from config; body carries `STEP_UP_REQUIRED` |
| `GHCAA.Tests/Controllers/DestructiveStepUpActionsTests.cs` | results of two step-up actions (`RolesController.DeleteUser`, `AdminGovernanceController.DeleteECMember`), including 401 with no caller id. It does not check that the attribute is present |
| `GHCAA.Tests/Controllers/AuthControllerMutationTests.cs` | 401 on failed Google and Facebook login and on missing, invalid, inactive or archived refresh; step-up request and verify |
| `GHCAA.Tests/Controllers/FinancialsControllerTests.cs` | receipt ownership check (see the `Forbid(string)` finding above) |
| `GHCAA.Tests/Controllers/GalleryControllerTests.cs` | 403 when a non-owner, non-admin adds a photo; 401 with no user id claim |
| `GHCAA.Tests/Controllers/NewsControllerTests.cs` | 403 when a member submits a notice |
| `GHCAA.Tests/Controllers/SecureFilesControllerTests.cs` | 403 for a non-owner, non-admin file read |
| `GHCAA.Tests/Controllers/PendingApprovalsControllerTests.cs` | 401 with no member claim |
| `GHCAA.Tests/Controllers/PollControllerTests.cs` | 401 on member actions with no member claim |
| `GHCAA.Web/src/app/core/interceptors/step-up-interceptor.spec.ts`, `step-up.service.spec.ts` | the web client prompts on `STEP_UP_REQUIRED` and retries |

Apart from the reflection test, these are unit tests that call the controller directly. The
reflection test proves each attribute is present. That the framework then enforces it is left to
ASP.NET.
