namespace GHCAA.Application.DTOs
{
    using GHCAA.Domain;

    public record OrgConfigDto
    {
        public string OrgId { get; init; } = "default";
        public int SchemaVersion { get; init; } = 1;
        public BrandingDto Branding { get; init; } = new();
        public ContactDto Contact { get; init; } = new();
        public CurrencyDto Currency { get; init; } = new();
        // Gateway names (matching Enums.PaymentGateway) this institution accepts online. An empty
        // list means manual-payment only — the app already supports that (Work Package 29); this
        // just lets a profile outside Bangladesh declare it without an appsettings.json edit.
        public List<string> EnabledGatewayMethods { get; init; } = new();
        public FeatureToggleDto Features { get; init; } = new();
        public WorkflowDto Workflow { get; init; } = new();
        public LocalizationDto Localization { get; init; } = new();
        // General governing-document registry (bylaws, policies, amendment PDFs). Separate from
        // Branding.ConstitutionPdfUrl, which stays as the one link the public constitution page has
        // always used — this is the broader list an admin can add to without touching that field.
        public List<DocumentEntryDto> Documents { get; init; } = new();
        // Spec 023 (37.12a). A ConfigJson row saved before this section existed reads these defaults.
        public ElectionSettingsDto Elections { get; init; } = new();
    }

    public record ElectionSettingsDto
    {
        public bool AdminKeepsControlAfterHandover { get; init; } = false;
        // EmergencyRevoke, DecideRecount, ExtendPolling, DeclareUncontested and PurgeBallotData are left out because they always need a second person and cannot be switched off here.
        public List<string> TwoPersonActions { get; init; } = Enum.GetNames<Enums.ElectionApprovalAction>()
            .Where(n => n != nameof(Enums.ElectionApprovalAction.EmergencyRevoke)
                && n != nameof(Enums.ElectionApprovalAction.DecideRecount)
                && n != nameof(Enums.ElectionApprovalAction.ExtendPolling)
                && n != nameof(Enums.ElectionApprovalAction.DeclareUncontested)
                && n != nameof(Enums.ElectionApprovalAction.PurgeBallotData)).ToList();
        // Decision 1: off by default, an emergency switch only.
        public bool SuperAdminActsAlone { get; init; } = false;
        public int ApprovalExpiryHours { get; init; } = 48;
        // 7-day appeal window plus 14 days for the tribunal (Election Regulations Articles 5 and 16).
        public int AccessEndsDaysAfterDeclare { get; init; } = 21;
        public int InviteLinkHours { get; init; } = 72;
        // Stored as a name so ConfigJson stays readable; OrgConfigService has no enum converter.
        [System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
        public Enums.ElectionCandidateOrder CandidateOrder { get; init; } = Enums.ElectionCandidateOrder.Random;
        public bool ShowTurnoutDuringPolling { get; init; } = false;
        public bool PublishPerSeatBallots { get; init; } = true;
        // 37.13n. Off: any official with Count except the approver may run an approved count.
        // On: only the official who asked for it.
        public bool CountRequesterOnly { get; init; } = false;
        // 37.12q. The frozen voter roll can be thrown away until this many days before nominations
        // close, and only while no nomination has been filed.
        public int UnfreezeCutoffDaysBeforeNominationClose { get; init; } = 2;
        // 37.14s. Blank by default; the other copy stays one click away.
        [System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
        public Enums.ElectionPrintMode DefaultPrintMode { get; init; } = Enums.ElectionPrintMode.Blank;
        // 37.16k. Anonymous QR checks on printed forms, per IP.
        [System.ComponentModel.DataAnnotations.Range(1, 1000)]
        public int PrintVerifyLimit { get; init; } = 60;
        [System.ComponentModel.DataAnnotations.Range(1, 1440)]
        public int PrintVerifyWindowMinutes { get; init; } = 15;
        // 37.14d. Copies of the ballot key, and the ceilings for what one election may set for itself.
        [System.ComponentModel.DataAnnotations.Range(1, 10)]
        public int KeyCopyCount { get; init; } = 2;
        [System.ComponentModel.DataAnnotations.Range(1, 168)]
        public int MaxExtensionHours { get; init; } = 24;
        [System.ComponentModel.DataAnnotations.Range(0, 10)]
        public int MaxPollingExtensions { get; init; } = 2;
        [System.ComponentModel.DataAnnotations.Range(1, 30)]
        public int NominationReopenDays { get; init; } = 3;
    }

    public record DocumentEntryDto
    {
        public string Label { get; init; } = string.Empty;
        public string Url { get; init; } = string.Empty;
        public string Version { get; init; } = string.Empty;
        public string Group { get; init; } = string.Empty;
    }

    public record BrandingDto
    {
        // ASP.NET Core's data-protection key ring name (SetApplicationName in Program.cs). Deliberately
        // separate from ShortName: ShortName is admin-editable through the org-config UI, but changing
        // this value invalidates every existing session token/cookie, so it must stay fixed once a
        // deployment has issued cookies under it — an admin renaming the display name must not also
        // rotate this.
        public string AppName { get; init; } = string.Empty;
        public string ShortName { get; init; } = string.Empty;
        public string FullName { get; init; } = string.Empty;
        public string MemberNickname { get; init; } = string.Empty;
        public string InstitutionName { get; init; } = string.Empty;
        public string InstitutionAcronym { get; init; } = string.Empty;
        public string MembershipNumberPrefix { get; init; } = string.Empty;
        // Keep payment and membership prefixes separate to preserve existing transaction IDs.
        public string TransactionPrefix { get; init; } = string.Empty;
        public string ApprovalSeal { get; init; } = string.Empty;
        /// <summary>Founding date as it is printed on letterhead — Constitution, Article I.</summary>
        public string EstablishedOn { get; init; } = string.Empty;
        public string LogoUrl { get; init; } = string.Empty;
        // Governing-document PDF that predates the versioned Constitution table. Used as the
        // download target whenever the active row carries no pdfUrl of its own.
        public string ConstitutionPdfUrl { get; init; } = string.Empty;
        public string PrimaryColor { get; init; } = "#121212";
        public string AccentColor { get; init; } = "#c5a059";
    }

    public record ContactDto
    {
        public string SupportEmail { get; init; } = string.Empty;
        public string ImportEmailBase { get; init; } = string.Empty;
        public string EmailDomain { get; init; } = string.Empty;
        public string RegisteredOffice { get; init; } = string.Empty;
        public string CampusAddress { get; init; } = string.Empty;
        public List<string> PhoneNumbers { get; init; } = new();
        public string MapEmbedUrl { get; init; } = string.Empty;
        public string PortalBaseUrl { get; init; } = string.Empty;
        public SocialLinksDto SocialLinks { get; init; } = new();
    }

    public record SocialLinksDto
    {
        public string Facebook { get; init; } = "#";
        public string Whatsapp { get; init; } = "#";
        public string Youtube { get; init; } = "#";
        public string Linkedin { get; init; } = "#";
        public string Instagram { get; init; } = "#";
    }

    public record CurrencyDto
    {
        public string Code { get; init; } = "BDT";
        public string Symbol { get; init; } = "৳";
        public string Name { get; init; } = "Bangladeshi Taka";
    }

    public record FeatureToggleDto
    {
        public bool EnableEvents { get; init; } = true;
        public bool EnableJobHub { get; init; } = true;
        public bool EnableGallery { get; init; } = true;
        public bool EnableForum { get; init; } = true;
        public bool EnableMentorship { get; init; } = true;
        public bool EnableFamilyLink { get; init; } = true;
        public bool EnableMagazine { get; init; } = true;
        public bool EnablePolls { get; init; } = true;
        public bool EnableGamification { get; init; } = false;
        public bool EnablePublicDirectory { get; init; } = true;
        // Off by default: shows employer names and member counts to anonymous visitors.
        public bool EnablePublicOrganizations { get; init; } = false;
        public bool EnableDigitalIdCard { get; init; } = true;
        public bool EnableCertificates { get; init; } = true;
        public bool EnableSocialAuth { get; init; } = false;
        public bool RequirePaymentForMembership { get; init; } = true;
        public bool RequireDocumentUpload { get; init; } = true;
        public bool AllowSelfRegistration { get; init; } = true;
        public bool AllowNonMemberEventRegistration { get; init; } = true;

        public bool EnableFundraising { get; init; } = true;
        public bool EnableScholarships { get; init; } = false;
        public bool EnableLegacyArchive { get; init; } = false;
    }

    public record WorkflowDto
    {
        public string MemberApprovalMode { get; init; } = "ManualReview";
        public bool OtpVerificationRequired { get; init; } = true;
        public string DefaultMembershipType { get; init; } = "General";
        public bool AdminEmailOnNewRegistration { get; init; } = true;
        // Which channel member-facing alerts go out on. "Both" matches the behavior before this
        // setting existed (in-app notification always fires; email and SMS were never gated).
        public string NotificationChannel { get; init; } = "Both";
        // "Gmail" or "Brevo". Null means use the server's EmailSettings:Provider. The API key
        // and sender address stay in env vars; only the choice of sender is stored here.
        public string? EmailProvider { get; init; }
        // News image uploads one account may make per UTC day (TODO 84.28). Below 1 means no limit.
        public int NewsImageUploadsPerDay { get; init; } = 20;
        // 84.60. Months a newly issued ID card or certificate stays valid; 0 means it never expires.
        // Not nullable: the stored JSON drops nulls, so a null would read back as the default.
        [System.ComponentModel.DataAnnotations.Range(0, Constants.Credentials.MaxValidityMonths)]
        public int CredentialValidityMonths { get; init; } = Constants.Credentials.DefaultValidityMonths;
        // 84.81. Days before a due date or an event start that ReminderSweep sends its reminder; 0 turns it off.
        [System.ComponentModel.DataAnnotations.Range(0, Constants.Reminders.MaxDueLeadDays)]
        public int DueReminderLeadDays { get; init; } = Constants.Reminders.DefaultDueLeadDays;
        [System.ComponentModel.DataAnnotations.Range(0, Constants.Reminders.MaxEventLeadDays)]
        public int EventReminderLeadDays { get; init; } = Constants.Reminders.DefaultEventLeadDays;
    }

    public record LocalizationDto
    {
        // The selected format is organization data. Profile/bootstrap data supplies the initial
        // value; the service normalizes missing or unsupported stored values.
        public string? DateFormat { get; init; }
        public string DefaultLocale { get; init; } = "en";
        public List<string> SupportedLocales { get; init; } = ["en"];
        public Dictionary<string, LocalePackDto> Locales { get; init; } = [];
    }

    public record LocalePackDto
    {
        public string OrgName { get; init; } = string.Empty;
        public string Tagline { get; init; } = string.Empty;
        public string MemberLabel { get; init; } = string.Empty;
        public string MemberPluralLabel { get; init; } = string.Empty;
        public string MemberNickname { get; init; } = string.Empty;
        public string AlumniLabel { get; init; } = string.Empty;
        public string MembershipLabel { get; init; } = string.Empty;
        public Dictionary<string, string> MembershipTypeLabels { get; init; } = [];
        public Dictionary<string, string> MemberCategoryLabels { get; init; } = [];
        public NavLabelsDto Nav { get; init; } = new();
        public EmailSubjectsDto EmailSubjects { get; init; } = new();
    }

    public record NavLabelsDto
    {
        public string Administration { get; init; } = string.Empty;
        public string MyAccount { get; init; } = string.Empty;
        public string Community { get; init; } = string.Empty;
        public string MediaAndTools { get; init; } = string.Empty;
        public string AdminRoleLabel { get; init; } = string.Empty;
        public string MemberRoleLabel { get; init; } = string.Empty;
        public string BatchPrefix { get; init; } = "Batch: ";
    }

    public record EmailSubjectsDto
    {
        public string PasswordReset { get; init; } = string.Empty;
        public string OtpVerification { get; init; } = string.Empty;
        public string Welcome { get; init; } = string.Empty;
        public string FeeReminder { get; init; } = string.Empty;
    }
}
