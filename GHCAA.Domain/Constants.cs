namespace GHCAA.Domain
{
    public static class Constants
    {
        public static class Roles
        {
            public const string SuperAdmin = "SuperAdmin";
            public const string Admin = "Admin";
            public const string Member = "Member";
            // Spec 023 (37.12c). Held by people appointed to run an election. Seeded at boot, not in roles.json.
            public const string ElectionOfficial = "ElectionOfficial";
        }

        // Authorization POLICY names (registered once in ServiceExtensions.AddAppAuthorization),
        // referenced from every [Authorize(Policy = ...)] attribute. Distinct from Roles above —
        // a policy can require more than one role, so the two are not interchangeable even where
        // a policy happens to share a role's name today.
        public static class Policies
        {
            public const string AdminOnly = "AdminOnly";
            public const string SuperAdminOnly = "SuperAdminOnly";
            public const string MemberOnly = "MemberOnly";
            public const string ElectionStaff = "ElectionStaff";
        }

        // Output Cache policy names (registered once in Program.cs's AddOutputCache), referenced
        // from every [OutputCache(PolicyName = ...)] attribute. Only [AllowAnonymous] endpoints
        // that return the same body to every caller may use one — see the comment above
        // AddOutputCache in Program.cs for why an authenticated route must never opt in.
        // Rate-limiter policy names (registered once in Program.cs's AddRateLimiter), referenced
        // from every [EnableRateLimiting] attribute and from the "api" fallback applied to
        // MapControllers().
        public static class RateLimitPolicies
        {
            public const string Auth = "auth";
            public const string SignIn = "signIn";
            public const string Refresh = "refresh";
            public const string Registration = "registration";
            public const string Api = "api";
            public const string PasswordReset = "passwordReset";
            public const string ScholarshipStatus = "scholarshipStatus";
            public const string CredentialVerification = "credentialVerification";
            // 37.16k. Numbers come from OrgConfig Elections.PrintVerifyLimit and PrintVerifyWindowMinutes.
            public const string PrintVerification = "PrintVerification";
            // 100.3. Anonymous unsubscribe link and its undo.
            public const string Unsubscribe = "unsubscribe";
        }

        public static class OutputCachePolicies
        {
            public const string PublicReference = "PublicReference";
            public const string PublicContent = "PublicContent";

            // The query names the PublicContent actions read. Any other name is left out of the
            // cache key, so made-up query strings cannot add entries. OutputCacheVaryKeyTests fails
            // when an action reads a name missing here.
            public static readonly IReadOnlyList<string> PublicContentQueryKeys =
                ["page", "pageSize", "jobCategory", "query", "articleCategory", "postType", "group", "kind"];
        }

        public static class ConfigKeys
        {
            public const string MaxFileSizeBytes = "FileStorage:MaxFileSizeBytes";
            public const string UploadsRelativePath = "FileStorage:UploadsRelativePath";
            public const string SecureRelativePath = "FileStorage:SecureRelativePath";

            public const string ImageCompressionEnabled = "FileStorage:ImageCompression:Enabled";
            public const string ImageCompressionQuality = "FileStorage:ImageCompression:Quality";
            public const string ImageCompressionFallbackQuality = "FileStorage:ImageCompression:FallbackQuality";
            public const string ImageCompressionTargetSizeKB = "FileStorage:ImageCompression:TargetSizeKB";
            public const string ImageCompressionMaxDimensionPx = "FileStorage:ImageCompression:MaxDimensionPx";

            public const string AllowedOrigins = "AppSettings:AllowedOrigins";
            public const string ClientUrl = "AppSettings:ClientUrl";
            public const string ProtectedSuperAdmins = "AppSettings:ProtectedSuperAdmins";
            public const string SuperAdminBootstrapPasswordFilePath = "AppSettings:SuperAdminBootstrapPasswordFilePath";
            public const string RealDataPath = "AppSettings:RealDataPath";
            public const string SystemAdminId = "GeneralSettings:SystemAdminId";
            public const string PortalBaseUrlOverride = "GeneralSettings:PortalBaseUrl";
            public const string SSLCommerzSandboxUrl = "PaymentGateways:SSLCommerz:SandboxUrl";
            public const string SSLCommerzProductionUrl = "PaymentGateways:SSLCommerz:ProductionUrl";
            public const string ForcePasswordResetOnBoot = "AppSettings:ForcePasswordResetOnBoot";
        }

        public static class TemplateCodes
        {
            public const string Otp = "OTP_EMAIL";
            public const string Welcome = "WELCOME_EMAIL";
            public const string FeeReminder = "FEE_REMINDER";
            public const string PasswordReset = "PASSWORD_RESET";
            public const string PaymentReceived = "PAYMENT_RECEIVED";
            public const string PaymentStatusUpdated = "PAYMENT_STATUS_UPDATED";
            public const string ApplicationRejected = "APPLICATION_REJECTED";
            public const string EventParticipationReceived = "EVENT_PARTICIPATION_RECEIVED";
            public const string EventParticipationApproved = "EVENT_PARTICIPATION_APPROVED";
            public const string FamilyLinkRequest = "FAMILY_LINK_REQUEST";
            public const string FamilyLinkAccepted = "FAMILY_LINK_ACCEPTED";
        }

        // 100.3. The kinds of email a member may get. The first five follow one Notify flag each on
        // Member; the always-sent four (spec 029 D8) ignore the flags and carry no unsubscribe link.
        public static class MailKinds
        {
            public const string EventCreation = "event-creation";
            public const string ParticipationApproval = "participation-approval";
            public const string RegistrationUpdate = "registration-update";
            public const string RelevantUpdates = "relevant-updates";
            public const string CommitteeChanges = "committee-changes";

            public const string AccountSecurity = "account-security";
            public const string PaymentReceipt = "payment-receipt";
            public const string ElectionNotice = "election-notice";
            public const string MembershipStatus = "membership-status";

            public static readonly IReadOnlySet<string> FlagKinds = new HashSet<string>
            {
                EventCreation, ParticipationApproval, RegistrationUpdate, RelevantUpdates, CommitteeChanges
            };

            public static readonly IReadOnlySet<string> AlwaysSent = new HashSet<string>
            {
                AccountSecurity, PaymentReceipt, ElectionNotice, MembershipStatus
            };

            private static readonly IReadOnlyDictionary<string, string> TemplateKinds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [TemplateCodes.Otp] = AccountSecurity,
                [TemplateCodes.PasswordReset] = AccountSecurity,
                // A family link changes who can act on the account, so the member always hears of it.
                [TemplateCodes.FamilyLinkRequest] = AccountSecurity,
                [TemplateCodes.FamilyLinkAccepted] = AccountSecurity,
                [TemplateCodes.PaymentReceived] = PaymentReceipt,
                [TemplateCodes.PaymentStatusUpdated] = PaymentReceipt,
                [TemplateCodes.Welcome] = MembershipStatus,
                [TemplateCodes.ApplicationRejected] = MembershipStatus,
                [TemplateCodes.FeeReminder] = MembershipStatus,
                [TemplateCodes.EventParticipationReceived] = RegistrationUpdate,
                [TemplateCodes.EventParticipationApproved] = ParticipationApproval,
            };

            // Templates an admin adds later, election notices sent by batch included, count as general updates.
            public static string ForTemplate(string? templateCode) =>
                templateCode != null && TemplateKinds.TryGetValue(templateCode, out var kind) ? kind : RelevantUpdates;
        }

        public static class Unsubscribe
        {
            public const string ProtectorPurpose = "GHCAA.Unsubscribe.v1";
            // Path of the web page that reads the token (S112 builds it).
            public const string WebPath = "/unsubscribe";
        }

        // 82.9: header carrying the per-request correlation id (CorrelationIdMiddleware in
        // GHCAA.API). One constant so the client-visible name never drifts from what the
        // middleware reads/writes.
        public static class Headers
        {
            public const string CorrelationId = "X-Correlation-Id";
        }

        public static class Defaults
        {
            public const long MaxFileSizeBytes = 52428800; // 50MB
            public const int ImageQuality = 85;
            public const int FallbackImageQuality = 70;
            public const int TargetImageSizeKB = 350;
            public const int ImageMaxDimensionPx = 1920; // longest side; display images never need more
            public const int GalleryThumbnailMaxPx = 480; // grid tiles are at most ~400px wide
            public const string ThumbnailFolder = "thumbs"; // sits beside the full photo, same file name
            // A small file can claim huge dimensions and take gigabytes to decode. 100 MP is past any
            // normal camera; a bigger image is stored as uploaded, without compression or thumbnail.
            public const long MaxDecodePixels = 100_000_000;

            // ImportEmailBase/MembershipPrefix moved to the org-config pack (ContactDto.ImportEmailBase,
            // BrandingDto.MembershipNumberPrefix) — see MemberImportService for the new consumer.
            public const string UnknownValue = "Unknown";
            public const string ImportPrefix = "IMPORT";

            // Fallback name for the file BootstrapFirstSuperAdminAsync writes the generated
            // password to, when AppSettings:SuperAdminBootstrapPasswordFilePath isn't set.
            public const string SuperAdminBootstrapPasswordFileName = "superadmin-bootstrap-password.txt";

            // Forgot-password waits at least this long whether or not the email matched. Without it
            // an unknown email answers at once while a known one waits on the mail server, which
            // tells anyone which emails have accounts. Set above a normal SMTP send.
            public const int PasswordResetResponseFloorMs = 3000;

            // Fallbacks for Jwt:ExpiryMinutes and OtpSettings:MaxAttempts when the key is missing or not positive.
            public const int AccessTokenExpiryMinutes = 60;
            public const int OtpMaxAttempts = 5;
        }

        // Site content rows behind /privacy, /terms and /faq. The web reads the same names from app.constants.ts.
        public static class PolicyPages
        {
            public const string Group = "policy";
            public const string Privacy = "privacy-policy";
            public const string Terms = "terms-of-use";
            public const string Faq = "faq";
        }

        public static class AcademicYears
        {
            public const int EarliestPassingYear = 1950;
            public const int PassingYearFutureYears = 6;
        }

        public static class Login
        {
            public const int MaxFailedAttempts = 5;
            public const int LockoutMinutes = 15;
        }

        // Registration and profile edit check the same rule. The mobile app keeps its own copy.
        public static class Nid
        {
            public const string Pattern = @"^(\d{10}|\d{13}|\d{17})$";
            public const string Message = "NID must be 10, 13 or 17 digits.";
        }

        // The creator's account. ProtectedSuperAdminSeeder recreates it on boot if it is missing,
        // so it lives in code rather than appsettings, where a deploy could drop it.
        public static class CreatorAccount
        {
            public const string Username = "shalin";
            public const string Email = "shalin.rahman@gmail.com";
        }

        public static class Elections
        {
            // Spec 023 FR-003. The count refuses to run on fewer ballots than this, so a result
            // never shows how one or two known voters voted.
            public const int MinimumBallotsToCount = 10;
            // 37.16h. Same limit as the member profile photo.
            public const long NominationPhotoMaxBytes = 5 * 1024 * 1024;
            // Item 84.53. How many times a vote runs its Serializable transaction before giving
            // up, when PostgreSQL drops it for clashing with another vote cast at the same time.
            // Ten ballots sent together on local PostgreSQL lost four of them at 4 tries with no pause.
            public const int CastAttempts = 8;
            // Each retry waits a random time up to this many ms times the attempt number, so votes
            // that clashed do not clash again on the next try.
            public const int CastRetryMaxDelayMs = 50;
            // Spec 023 FR-001. The returning officer's ballot key is RSA-OAEP with SHA-256.
            public const int BallotKeyMinBits = 3072;
            public const int BallotKeyMaxBits = 4096;
            // Sealed choices are padded to a multiple of this many bytes, so the sealed length
            // does not show how many seats were left blank.
            public const int SealedChoicesBlockBytes = 512;
            // Version 2 seals bind the election id into AES-GCM as associated data, so a ballot
            // moved to another election will not open. Version 1 ballots, sealed before that,
            // carry no prefix. ':' is not a base64 character, so the two cannot be confused.
            public const int BallotSealLegacyVersion = 1;
            public const int BallotSealVersion = 2;
            public const string BallotSealPrefix = "v2:";
            public const string BallotSealAssociatedDataFormat = "ghcaa-ballot:v2:election:{0}";
            // Crockford base 32 leaves out I, L, O and U, so a printed code is hard to misread.
            public const string TrackingCodeAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
            public const int TrackingCodeGroups = 3;
            public const int TrackingCodeGroupLength = 4;
            public const string VoteAuditType = "ElectionVote";
            // 37.13p. ActivityLog type for a saved change to OrgConfig's Elections section.
            public const string SettingsChangedAuditType = "ElectionSettingsChanged";
            // 37.13q. ActivityLog type for a change refused because an election's rules are frozen.
            public const string FrozenChangeRefusedAuditType = "ElectionFrozenChangeRefused";
            // 37.13r. ActivityLog type for every outcome of an emergency revocation request.
            public const string EmergencyRevokeAuditType = "ElectionEmergencyRevoke";
            // 37.13m. ActivityLog type for a count run under a second person's approval.
            public const string CountRunAuditType = "ElectionCountRun";
            // 37.14s. Election pages and form layouts an admin edits. Body is a text column;
            // the cap only stops a runaway paste.
            public const int ContentKeyMaxLength = 64;
            public const int ContentTitleMaxLength = 200;
            public const int ContentSummaryMaxLength = 1000;
            public const int ContentGroupMaxLength = 50;
            public const int ContentBodyMaxLength = 200_000;
            // Reply codes a service returns when it refuses a step. Controllers map them to a status.
            public static class Replies
            {
                public const string NotFound = "not-found";
                public const string NotDeclared = "not-declared";
                public const string AlreadyRecorded = "already-recorded";
                public const string SamePerson = "same-person";
                public const string PurgeApproverAppointedByRequester = "purge-approver-appointed";
                public const string PurgeApproverNotIndependent = "purge-approver-not-independent";
                // 37.12p. Another audit write on the same election landed first and the step was
                // rolled back. Nothing changed, so the caller can try again.
                public const string Busy = "busy";
                // 37.14m. The recount window has no end date yet, or has not ended.
                public const string RecountWindowOpen = "recount-window-open";
                public const string WrongPhase = "wrong-phase";
                public const string SeatContested = "seat-contested";
                public const string NominationsOpen = "nominations-open";
                public const string NothingToApprove = "nothing-to-approve";
                public const string PaperCountUnapproved = "paper-not-approved";
                public const string PaperCountChanged = "paper-changed";
                public const string Invalid = "invalid";
                // 37.14d. A per-election limit is above the OrgConfig default.
                public const string LimitAboveDefault = "limit-above-default";
                // 37.12w. Polling was asked for while a readiness item is unmet.
                public const string PollingNotReady = "polling-not-ready";
                // 37.1p. A recount for this position is already waiting for a decision.
                public const string RecountPending = "recount-pending";
                // 37.14f.
                public const string PurgeTooEarly = "purge-too-early";
                public const string AlreadyPurged = "already-purged";
                // 37.1p. The nominee has not recorded consent, so the nomination cannot be accepted.
                public const string ConsentMissing = "consent-missing";
                // DC-10. The seat is reserved for Founding Members, the candidate is not one, and no
                // official has ticked the Founding Member item on the scrutiny checklist.
                public const string FoundingCheckMissing = "founding-check-missing";
                // 37.1p. Reopening is refused: the position has an accepted candidate, the phase is
                // wrong, or the new end date falls after the roll freeze or polling start.
                public const string SeatHasCandidate = "seat-has-candidate";
                public const string ReopenTooLate = "reopen-too-late";
                // 37.14a. Why a set of key holders was refused, or a copy could not be confirmed.
                public const string HolderCountWrong = "holder-count-wrong";
                public const string HolderNotAppointed = "holder-not-appointed";
                public const string HolderDuplicate = "holder-duplicate";
                public const string HolderConflict = "holder-conflict";
                public const string NotAHolder = "not-a-holder";
                // 37.12y. Why a polling extension was refused. The used-up reply points to the
                // void-and-rerun section of the officials handbook.
                public const string ExtensionReasonRequired = "extension-reason-required";
                public const string ExtensionHoursInvalid = "extension-hours-invalid";
                public const string ExtensionTooLong = "extension-too-long";
                public const string ExtensionCountUsed = "extension-count-used";
                public const string PollingClosed = "polling-closed";
            }
            // 37.16e. Why a step was refused for a tie between an official and a nominee.
            public static class ConflictErrors
            {
                public const string ActorIsCandidate = "conflict-actor-candidate";
                public const string ActorIsProposer = "conflict-actor-proposer";
                public const string ActorIsSeconder = "conflict-actor-seconder";
                public const string ActorDeclared = "conflict-actor-declared";
                public const string NomineeIsOfficial = "conflict-nominee-is-official";
                public const string AppointeeIsNominee = "conflict-appointee-is-nominee";
            }

            // 37.13a. Action names written to the election's audit chain.
            public static class AuditActions
            {
                public const string PhaseChanged = "PhaseChanged";
                public const string CandidateOrderSet = "CandidateOrderSet";
                public const string Counted = "Counted";
                public const string Declared = "Declared";
                public const string CountApproved = "CountApproved";
                public const string PaperCountRecorded = "PaperCountRecorded";
                public const string PaperCountApproved = "PaperCountApproved";
                public const string EmergencyRevoke = "EmergencyRevoke";
                public const string RulesChangeRefused = "RulesChangeRefused";
                public const string RulesChangeUnlocked = "RulesChangeUnlocked";
                public const string Appointed = "Appointed";
                public const string AppointmentAccepted = "AppointmentAccepted";
                public const string AppointmentRevoked = "AppointmentRevoked";
                public const string BallotKeySet = "BallotKeySet";
                // 37.12q. A frozen voter roll was thrown away so it can be frozen again.
                public const string VoterRollUnfrozen = "VoterRollUnfrozen";
                // FR-050. An official records that the key file was destroyed after the declare.
                public const string KeyDestroyed = "KeyDestroyed";
                // 37.14m. The printed-form fields: calendar, notice details, consent, scrutiny
                // ticks and recounts.
                public const string FormDetailsChanged = "FormDetailsChanged";
                public const string ConsentRecorded = "ConsentRecorded";
                public const string ScrutinyChecked = "ScrutinyChecked";
                public const string RecountRequested = "RecountRequested";
                public const string RecountDecided = "RecountDecided";
                public const string RecountDecisionRequested = "RecountDecisionRequested";
                public const string NominationsReopened = "NominationsReopened";
                public const string RecountCounted = "RecountCounted";
                // 37.12w. An official confirms a readiness item that no stored data can show.
                public const string ReadinessAttested = "ReadinessAttested";
                // 37.14t. A printed form's record was marked revoked; its QR code now reads as revoked.
                public const string FormPrintRevoked = "FormPrintRevoked";
                // 37.16h. An official decided a nominee's uploaded photo.
                public const string NominationPhotoApproved = "NominationPhotoApproved";
                public const string NominationPhotoRejected = "NominationPhotoRejected";
                // 37.16e. An official or the Chief Commissioner recorded a tie to a nomination.
                public const string ConflictDeclared = "ConflictDeclared";
                // 37.14a. A key holder confirmed receipt of their own copy.
                public const string KeyCopyConfirmed = "KeyCopyConfirmed";
                // 37.12y. Polling was asked to run longer, then a second official approved it.
                public const string PollingExtensionRequested = "PollingExtensionRequested";
                public const string PollingExtensionApproved = "PollingExtensionApproved";
            }
            // 37.12w. The items checked before polling opens (Regulations Article 11). Approvers is
            // the 37.13t warning and does not stop polling.
            public static class Readiness
            {
                public const string RollFrozen = "roll-frozen";
                public const string CandidateList = "candidate-list";
                public const string BallotKey = "ballot-key";
                public const string Appointments = "appointments";
                public const string PollingWindow = "polling-window";
                public const string KeyCopies = "key-copies";
                public const string MockElection = "mock-election";
                public const string TechnicalAudit = "technical-audit";
                public const string AppealsDecided = "appeals-decided";
                public const string PaperStock = "paper-stock";
                public const string Approvers = "approvers";
                public static readonly IReadOnlyList<string> Attested = [MockElection, TechnicalAudit, AppealsDecided, PaperStock];
                // Named in the 400 reply when polling is refused. The web and mobile lists keep their own copy.
                public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
                {
                    [RollFrozen] = "the voter roll is frozen",
                    [CandidateList] = "every candidate has a place on the ballot",
                    [BallotKey] = "the ballot key is set",
                    [KeyCopies] = "every key holder has confirmed their copy",
                    [Appointments] = "every appointed official has signed the declaration",
                    [PollingWindow] = "the polling window has not closed",
                    [MockElection] = "a mock election was run",
                    [TechnicalAudit] = "the technical audit is done",
                    [AppealsDecided] = "every nomination appeal is decided",
                    [PaperStock] = "paper stock is ready",
                };
            }
            // Previous hash of the first chain entry.
            public static readonly string AuditGenesisHash = new('0', 64);
            // 37.13t. Below this many live officials with Approve, asking for polling warns that an
            // emergency revocation may find nobody to approve it.
            public const int MinApproversBeforePolling = 2;
            // RevokedReason written on an expired returning officer row when a new one is appointed.
            public const string AppointmentExpiredReason = "Expired";
            // 37.12g. RevokedReason written on every appointment when an election is archived.
            public const string ElectionArchivedReason = "Election archived";
            // 37.1t. The unique index that keeps one live election per EC period. Startup warns when
            // it is missing (37.14e).
            public const string LiveIndexName = "IX_Elections_ECPeriodId_Live";
            // 37.13v. A SuperAdmin unlock of the frozen rules. Short by default, capped, and it
            // needs a written reason long enough to say what went wrong.
            public const int RulesUnlockDefaultMinutes = 30;
            public const int RulesUnlockMaxMinutes = 60;
            public const int RulesUnlockReasonMinLength = 20;
            public const int RulesUnlockReasonMaxLength = 1000;
            public const string RulesUnlockOpenedAuditType = "ElectionRulesUnlockOpened";
            public const string RulesUnlockClosedAuditType = "ElectionRulesUnlockClosed";
            // A frozen rule changed because an unlock was open. Carries the unlock id and reason.
            public const string FrozenChangeUnlockedAuditType = "ElectionFrozenChangeUnlocked";
            // 37.13x. How often the API looks for emergency revokes that expired untouched.
            public const int ExpiredRevokeSweepMinutes = 15;
            public static class EmergencyRevokeOutcomes
            {
                public const string Requested = "requested";
                public const string Revoked = "revoked";
                public const string Rejected = "rejected";
                public const string Expired = "expired";
                public const string RefusedPrefix = "refused:";
            }
            public static class RulesUnlockErrors
            {
                public const string ReasonTooShort = "reason-too-short";
                public const string ReasonTooLong = "reason-too-long";
                public const string InvalidMinutes = "invalid-minutes";
                public const string NotFrozen = "not-frozen";
                public const string AlreadyOpen = "already-open";
                public const string NotOpen = "not-open";
            }
            public static class FrozenRules
            {
                public const string Settings = "ElectionSettings";
                public const string Persona = "ElectionPersona";
                public const string Appointment = "ElectionAppointment";
                // 37.13v. Security configuration: the returning officer's ballot key.
                public const string BallotKey = "ElectionBallotKey";
                // A plain revoke. Kept apart from Appointment so a SuperAdmin unlock cannot open it;
                // a revoke while frozen goes through the two-person emergency path instead.
                public const string AppointmentRevoke = "ElectionAppointmentRevoke";
                public static readonly IReadOnlySet<string> NeverUnlocked = new HashSet<string> { AppointmentRevoke };
            }

            // Sections of the public election board. A persona must sit in one of these, so a
            // typo cannot open a section nobody else is in.
            public static class PersonaGroups
            {
                public const string SearchCommittee = "Search Committee";
                public const string ElectionCommission = "Election Commission";
                public const string Officials = "Officials";
                public const string Observers = "Observers";
                public const string AppealTribunal = "Appeal Tribunal";

                public static readonly IReadOnlyList<string> All =
                    [SearchCommittee, ElectionCommission, Officials, Observers, AppealTribunal];
            }
        }

        // ActivityLog.Source values. System marks a row written by the server on its own account.
        public static class ActivitySources
        {
            public const string System = "System";
            public const string Web = "Web";
            public const string Mobile = "Mobile";
        }

        // 84.92. Admin review of a member's declared payment.
        public static class PaymentReview
        {
            public const string VerifiedAuditType = "Payment Verified";
            public const string RejectedAuditType = "Payment Rejected";
            public const int MinReasonLength = 3;
            public const int MaxReasonLength = 500;
        }

        public static class LedgerReversal
        {
            // The ledger description holds 500 and also names the reversed entry.
            public const int MaxReasonLength = 400;
        }

        // 84.80. A member cancels their own event registration.
        public static class EventCancellation
        {
            public const string RefundDueAuditType = "Event Refund Due";
            public const string RefundDueTitle = "Refund to be handled";
            public const string CautionTitle = "Registration cancelled";
            public const string RefundCaution = "Any refund depends on approval by the authority. If the refund is not approved, the amount will not be returned.";
            public const string PromotedTitle = "You have a place";
        }

        // 37.1r. Values the user agent parser writes into the vote row's Metadata.
        public static class UserAgentDevices
        {
            public const string Mobile = "mobile";
            public const string Tablet = "tablet";
            public const string Desktop = "desktop";
            public const string Unknown = "unknown";
            public const string IOs = "iOS";
            public const string Android = "Android";
            public const string Windows = "Windows";
            public const string MacOs = "macOS";
            public const string ChromeOs = "ChromeOS";
            public const string Linux = "Linux";
            public const string Flutter = "Flutter";
            public const string Edge = "Edge";
            public const string Opera = "Opera";
            public const string SamsungInternet = "Samsung Internet";
            public const string Firefox = "Firefox";
            public const string Chrome = "Chrome";
            public const string Safari = "Safari";
            public const string FlutterApp = "Flutter app";
        }

        // 7.18. Startup checks on deploy settings that the app cannot see being changed.
        public static class Deploy
        {
            // Activity row written when AllowedOrigins differs from the list last recorded.
            // Its metadata holds the list, so the newest row is the record to compare against.
            public const string AllowedOriginsChangedAuditType = "AllowedOriginsChanged";
            public const string WildcardOrigin = "*";

            // 98.10. /health is HealthController's full report (database, storage, email) and
            // answers 503 when one fails. /health/live runs no checks, so a Neon cold start does
            // not make the host restart a process that is running fine. Render polls the latter.
            public const string HealthPath = "/health";
            public const string LivenessPath = "/health/live";

            // 98.10. Retries for a dropped or timed-out Postgres call outside a transaction.
            public const int DbRetryCount = 3;
            public const int DbRetryMaxDelaySeconds = 5;

            // 7.28. The SDK's own timeout and retries can hold /health for minutes on a dead endpoint.
            public const int StorageProbeTimeoutSeconds = 5;
        }

        // 95.6. Authenticator app step-up (RFC 6238). A code is taken one step either side of now,
        // to allow for a phone clock that runs a little fast or slow.
        public static class Authenticator
        {
            public const int StepSeconds = 30;
            public const int Digits = 6;
            public const int DriftSteps = 1;
            public const int SecretBytes = 20;
            public const int RecoveryCodeCount = 10;
            public const int MaxFailedAttempts = 5;
            public const int LockoutMinutes = 15;
            public const int RecoveryCodeHalfLength = 5;
            // No 0, O, 1 or I, so a code copied onto paper reads one way only.
            public const string RecoveryCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            public const string ProtectorPurpose = "GHCAA.Totp.v1";
            public const string MethodEmail = "email";
            public const string MethodApp = "app";
            public const string AdminResetAuditType = "AuthenticatorResetByAdmin";
            public const string PasswordSetupAuditType = "AuthenticatorSetupWithPassword";
            public const string AdminUnlockAuditType = "AccountUnlockedByAdmin";
        }

        public static class SecurityStamps
        {
            // 98.8. How long the middleware trusts a cached stamp. A rotation evicts it at once,
            // so this only bounds the gap when the eviction misses: another instance, a rolled-back
            // save, or a request that reads the old stamp before the rotating transaction commits.
            public const int CacheSeconds = 30;
            public const string ClaimType = "SecurityStamp";

            public static string CacheKey(int userId) => $"security-stamp:{userId}";
        }

        // 98.14. How long each log table keeps its rows. Periods agreed 2026-10-14. Election tables
        // are never trimmed (37.12s, the ten-year rule), and neither is an election audit row in
        // ActivityLogs: every election audit type starts with KeptActivityTypePrefix.
        // 84.81. Defaults and limits for the WorkflowDto reminder lead days.
        public static class Reminders
        {
            public const int SweepHours = 24;
            public const int DefaultDueLeadDays = 14;
            public const int MaxDueLeadDays = 365;
            public const int DefaultEventLeadDays = 2;
            public const int MaxEventLeadDays = 60;
        }

        public static class Retention
        {
            public const int SweepHours = 24;
            // Rows per DELETE. The first pass on an old database can have a large backlog, and one
            // statement for all of it holds locks and can hit the command timeout.
            public const int DeleteBatchSize = 5000;
            public const int OtpDays = 7;
            // Counted from expiry for a live token, or from creation for a revoked one.
            public const int RefreshTokenDays = 30;
            // Read notifications only. Unread ones are kept.
            public const int ReadNotificationDays = 90;
            public const int EmailLogDays = 180;
            public const int ActivityLogDays = 365;
            public const string KeptActivityTypePrefix = "Election";
            public static readonly string[] KeptActivityTypes = [Deploy.AllowedOriginsChangedAuditType];
            // 37.14f. Ballot data is kept this long after the declaration, then purged only on request.
            public const int ElectionBallotYears = 10;
        }

        // 100.4. Batch email is queued as one row per member and sent by MailBatchWorker.
        public static class MailBatches
        {
            public const int PollSeconds = 10;
            // Rows claimed per pass, so one large batch does not hold a single long query.
            public const int ChunkSize = 50;
            public const int ErrorMaxLength = 500;
            public const string Queued = "Queued";
            public const string Completed = "Completed";
            public const string Pending = "Pending";
            public const string Sending = "Sending";
            public const string Sent = "Sent";
            public const string Failed = "Failed";
            public const string Skipped = "Skipped";
            public const string InterruptedError = "The server stopped while sending. Not resent, so the member is not mailed twice.";
        }

        // ID cards and certificates (spec 013).
        public static class Credentials
        {
            public const int DefaultValidityMonths = 12;
            public const int MaxValidityMonths = 600;
            public const int ReasonMaxLength = 500;
            public const string RevokedAuditType = "CredentialRevoked";
            public const string ReissuedAuditType = "CredentialReissued";
        }

        public static class Membership
        {
            public const int FirstDueGraceDays = 30;
            public const int MaxChangeReasonLength = 500;

            // Constitution Article III Section K: Voting Members. Read it through MembershipRules.IsVotingMember.
            public static readonly IReadOnlyList<Enums.MembershipType> VotingTypes = new[]
            {
                Enums.MembershipType.Founding,
                Enums.MembershipType.Executive,
                Enums.MembershipType.General,
            };
        }

        public static class MemberImport
        {
            // Mapping targets that write a PaymentHistory row instead of a Member field (spec 008 FR-3).
            public const string PaymentAmountTarget = "PaymentAmount";
            public const string PaymentTransactionIdTarget = "PaymentTransactionId";
            public const string PaymentDateTarget = "PaymentDate";
            public const string PaymentCategoryTarget = "PaymentCategory";
            public const string ImportedPaymentNote = "Imported";
            public const string CsvExtension = ".csv";
            public const string XlsxExtension = ".xlsx";
            public const long MaxFileBytes = 10 * 1024 * 1024;
            public static readonly string[] PaymentDateFormats = { "dd-MM-yyyy", "dd/MM/yyyy", "yyyy-MM-dd" };

            // Join table of User.Roles; it has no DbSet to take a name from (spec 008 FR-5).
            public const string UserRolesTable = "UserRoles";
        }

        public static class Governance
        {
            // Set by Articles VIII and IV of the constitution, so these two are not settings.
            public const int AmendmentCirculationDays = 14;
            public const int QuorumPercent = 50;

            // 95.3: longest note an admin can give when a committee term ends.
            public const int VacancyNoteMaxLength = 500;

            // 95.2: committee position key and name lengths.
            public const int PositionKeyMaxLength = 64;
            public const int PositionNameMaxLength = 100;
            public const int PositionMaxSeats = 20;
            public const int PositionMaxDisplayOrder = 999;

            // Signature captions used when no active position carries the signatory flag.
            public const string DefaultHeadCaption = "President";
            public const string DefaultSecretaryCaption = "General Secretary";

            // Row kinds the position repair list returns and accepts.
            public static class RepairKinds
            {
                public const string CommitteeTerm = "committee-term";
                public const string ElectionSeat = "election-seat";
            }
        }

        public static class Localization
        {
            public const string DayMonthYearDateFormat = "dd-MM-yyyy";
            public const string UsDateFormat = "MM/dd/yyyy";

            public static string NormalizeDateFormat(string? value, string? fallback) =>
                IsSupported(value)
                    ? value!
                    : IsSupported(fallback) ? fallback! : DayMonthYearDateFormat;

            private static bool IsSupported(string? value) =>
                string.Equals(value, DayMonthYearDateFormat, StringComparison.Ordinal)
                || string.Equals(value, UsDateFormat, StringComparison.Ordinal);
        }

        // 45.2/45.6: ErrorLog levels and retention. Rows older than RetentionDays are opportunistically
        // deleted from ErrorLogService's write path — see the comment there for why that's a cheaper
        // fit here than a dedicated background job.
        public static class ErrorLogs
        {
            public const string LevelError = "Error";
            public const string LevelWarning = "Warning";
            public const int RetentionDays = 90;
            public const int MaxPageSize = 100;
        }

        // 98.17: page sizes for the public events, jobs and gallery lists when a client asks for a page.
        public static class Paging
        {
            public const int DefaultPageSize = 20;
            public const int MaxPageSize = 100;
        }

        // Spec 028 (84.71): comment threads on polls and meetings, stored as forum topics with a context.
        public static class Discussion
        {
            public const string ContextPoll = "Poll";
            public const string ContextMeeting = "Meeting";
            public const int MaxCommentLength = 2000;
            public const int DefaultPageSize = 50;
            public const string CategoryLookupGroup = "DiscussionCategory";
            public const string DefaultCategory = "Other";
            // Web route of the member poll page, linked from a poll announcement.
            public const string PollPagePath = "/portal/polls";

            public static class AuditTypes
            {
                public const string CommentRemoved = "DiscussionCommentRemoved";
                public const string ThreadLocked = "DiscussionThreadLocked";
                public const string ThreadUnlocked = "DiscussionThreadUnlocked";
                public const string CommentsSwitched = "DiscussionCommentsSwitched";
            }
        }

        public static class Scholarships
        {
            public static class AuditTypes
            {
                public const string ReviewerAppointed = "ScholarshipReviewerAppointed";
                public const string ReviewerRemoved = "ScholarshipReviewerRemoved";
            }
        }

        // 84.45: machine-readable codes on ProblemDetails.Extensions["code"], for clients that need
        // to branch on the failure rather than just show its text. Only failures a client actually
        // reacts to get a code — everything else stays a plain Problem(detail:, statusCode:).
        public static class ErrorCodes
        {
            public const string StepUpRequired = "STEP_UP_REQUIRED";
            // Spec 023 (37.12e): the caller lacks the named permission on this election.
            public const string ElectionPermission = "ELECTION_PERMISSION";
            // Spec 023 (37.12f): the same step is already waiting for a second person.
            public const string ApprovalPending = "APPROVAL_PENDING";
            // Spec 023 (37.13q): election rules are frozen from an OpenPolling request until Declared.
            public const string ElectionRulesFrozen = "ELECTION_RULES_FROZEN";
            // 37.12p: a step clashed with another write on the same election and was rolled back.
            public const string ElectionBusy = "ELECTION_BUSY";
            // 37.12w: polling was asked for while a readiness item is unmet.
            public const string PollingNotReady = "POLLING_NOT_READY";
            // 37.16g: declare stopped because a winner could not be put on the committee.
            public const string CommitteeRefused = "COMMITTEE_REFUSED";
            public const string AlreadyVoted = "ALREADY_VOTED";
            public const string OtpInvalid = "OTP_INVALID";
            public const string PaymentMethodDisabled = "PAYMENT_METHOD_DISABLED";
            public const string PaymentFailed = "PAYMENT_FAILED";
            public const string RateLimited = "RATE_LIMITED";
            public const string Unauthenticated = "UNAUTHENTICATED";
            public const string Forbidden = "FORBIDDEN";
            public const string AccountLocked = "ACCOUNT_LOCKED";
            public const string UnsubscribeTokenInvalid = "UNSUBSCRIBE_TOKEN_INVALID";
        }
    }
}
