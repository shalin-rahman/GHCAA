using System.ComponentModel.DataAnnotations;
using static GHCAA.Domain.Enums;

namespace GHCAA.Application.DTOs;

// 84.36. These rules used to sit in FluentValidation validators that nothing ran. Positional records
// cannot carry property attributes that MVC will read, so the rules live in Validate.
public record CreateElectionDto(string Title, int ECPeriodId, DateTime NominationOpensOn, DateTime NominationClosesOn, DateTime PollingOpensOn, DateTime PollingClosesOn, int CreatedBy, ElectionTieRule TieRule = ElectionTieRule.DrawingLots, bool IsTest = false, DateTime? ScrutinyOn = null, DateTime? WithdrawalClosesOn = null, int? MaxPollingExtensions = null, int? MaxExtensionHours = null, int? NominationReopenDays = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var problem in ElectionLimitRules.Check(MaxPollingExtensions, MaxExtensionHours, NominationReopenDays))
            yield return problem;
        if (string.IsNullOrWhiteSpace(Title) || Title.Length > 200)
            yield return new ValidationResult("Title is required and must be 200 characters or fewer.", [nameof(Title)]);
        if (ECPeriodId <= 0)
            yield return new ValidationResult("Choose the EC period.", [nameof(ECPeriodId)]);
        if (NominationOpensOn == default)
            yield return new ValidationResult("Nomination opening date is required.", [nameof(NominationOpensOn)]);
        if (NominationClosesOn <= NominationOpensOn)
            yield return new ValidationResult("Nominations must close after they open.", [nameof(NominationClosesOn)]);
        if (PollingOpensOn <= NominationClosesOn)
            yield return new ValidationResult("Polling must open after nominations close.", [nameof(PollingOpensOn)]);
        if (PollingClosesOn <= PollingOpensOn)
            yield return new ValidationResult("Polling must close after it opens.", [nameof(PollingClosesOn)]);
    }
}
// 37.14d. The three limits are optional. Null keeps the OrgConfig default; a value above it is refused by the service.
public record CreateAdminElectionRequest(string Title, int ECPeriodId, DateTime NominationOpensOn, DateTime NominationClosesOn, DateTime PollingOpensOn, DateTime PollingClosesOn, string? Description, IReadOnlyList<AdminElectionPositionRequest>? Positions, ElectionTieRule TieRule = ElectionTieRule.DrawingLots, bool IsTest = false, DateTime? ScrutinyOn = null, DateTime? WithdrawalClosesOn = null, int? MaxPollingExtensions = null, int? MaxExtensionHours = null, int? NominationReopenDays = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        => ElectionLimitRules.Check(MaxPollingExtensions, MaxExtensionHours, NominationReopenDays);
}

// 37.14d. Floors are checked in Check. The ceiling is the OrgConfig default, checked by Exceeded.
public static class ElectionLimitRules
{
    // Returns the message for the first limit above its default, or null when all are within it.
    public static string? Exceeded(ElectionSettingsDto defaults, int? maxPollingExtensions, int? maxExtensionHours, int? nominationReopenDays)
    {
        if (maxPollingExtensions > defaults.MaxPollingExtensions)
            return $"Polling extensions cannot be above {defaults.MaxPollingExtensions}, the default in the organisation settings.";
        if (maxExtensionHours > defaults.MaxExtensionHours)
            return $"An extension cannot be longer than {defaults.MaxExtensionHours} hours, the default in the organisation settings.";
        if (nominationReopenDays > defaults.NominationReopenDays)
            return $"Nominations cannot reopen for more than {defaults.NominationReopenDays} days, the default in the organisation settings.";
        return null;
    }

    public static IEnumerable<ValidationResult> Check(int? maxPollingExtensions, int? maxExtensionHours, int? nominationReopenDays)
    {
        if (maxPollingExtensions is < 0)
            yield return new ValidationResult("Polling extensions cannot be below 0.", [nameof(maxPollingExtensions)]);
        if (maxExtensionHours is < 1)
            yield return new ValidationResult("An extension must be at least 1 hour.", [nameof(maxExtensionHours)]);
        if (nominationReopenDays is < 1)
            yield return new ValidationResult("Nominations must reopen for at least 1 day.", [nameof(nominationReopenDays)]);
    }
}
// Spec 023 FR-001. The returning officer's public key, base64 SPKI. The private half never reaches the server until the count.
// 37.12y. Hours to add to the polling close time, and why.
public record ExtendPollingRequest(int Hours, string? Reason);
public record SetBallotKeyRequest(string PublicKey, IReadOnlyList<int>? HolderAppointmentIds = null);

public record ElectionKeyCopyDto(int AppointmentId, string HolderName, DateTime RecordedAt, DateTime? ConfirmedAt, DateTime? DestroyedAt, bool IsMine = false);
// The private key, base64 PKCS#8. It is used for the count and not stored. Left out once the count has run, to read the stored results.
public record CountElectionRequest(string? PrivateKey);
// 95.2: PositionId is an EcPosition.Id. Title is matched against position keys and names when it is left out.
public record AdminElectionPositionRequest(string Title, int Seats = 1, string? Description = null, int? PositionId = null);
public record SaveCandidateRequest(int MemberId, int PositionId, string? Statement, int ProposerMemberId, int SeconderMemberId);
public record ElectionSeatDto(int PositionId, int SeatCount);
// 95.2: PositionId is an EcPosition.Id.
public record ElectionSeatRequestDto(int PositionId, int SeatCount = 1) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (PositionId <= 0)
            yield return new ValidationResult("Choose a position.", [nameof(PositionId)]);
        if (SeatCount < 1 || SeatCount > 20)
            yield return new ValidationResult("Seat count must be from 1 to 20.", [nameof(SeatCount)]);
    }
}

// The controller fills ProposerMemberId from the caller after binding, so it is not checked here.
// The service checks the proposer against the candidate.
public record NominationDto(int ElectionSeatId, int CandidateMemberId, int ProposerMemberId, int SeconderMemberId, string Statement, string? PhotoPath) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ElectionSeatId <= 0)
            yield return new ValidationResult("Choose a seat.", [nameof(ElectionSeatId)]);
        if (CandidateMemberId <= 0)
            yield return new ValidationResult("Choose a candidate.", [nameof(CandidateMemberId)]);
        if (SeconderMemberId <= 0)
            yield return new ValidationResult("Choose a seconder.", [nameof(SeconderMemberId)]);
        else if (SeconderMemberId == CandidateMemberId)
            yield return new ValidationResult("The candidate cannot second their own nomination.", [nameof(SeconderMemberId)]);
        if (string.IsNullOrWhiteSpace(Statement) || Statement.Length > 4000)
            yield return new ValidationResult("Statement is required and must be 4000 characters or fewer.", [nameof(Statement)]);
    }
}
public record ScrutinyDto(bool Accepted, string? Reason);
// 37.16h. PhotoPath is the photo the official looked at, so a newer upload is never decided by
// mistake. The reason is required on reject and ignored on approve.
public record NominationPhotoDecisionDto(
    [System.ComponentModel.DataAnnotations.Required] string PhotoPath,
    [System.ComponentModel.DataAnnotations.StringLength(500)] string? Reason = null);
public record NominationPhotoResultDto(string PhotoPath, NominationPhotoStatus PhotoStatus);
// Spec 023 FR-005: the whole paper in one request. Every seat appears once. An empty
// NominationIds list is an abstention for that seat.
public record CastBallotDto(IReadOnlyList<BallotSeatChoiceDto> Seats);
public record BallotSeatChoiceDto(int ElectionSeatId, IReadOnlyList<int> NominationIds);
// 37.14o. The receipt PDF comes in the same reply, so no later request ties the voter to the code.
// It is null if the PDF could not be made; the vote still stands.
public record CastBallotResultDto(string TrackingCode, string? ReceiptPdfBase64 = null);
// BallotKeyFingerprint lets a voter check the key their ballot is sealed under (37.1v).
public record ElectionSummaryDto(int Id, string Title, ElectionPhase Phase, int ECPeriodId, int VoterCount, int EligibleVoterCount, string? BallotKeyFingerprint = null);
public record AdminElectionPositionDto(int Id, string Title, string? Description, int Seats);
public record AdminElectionCandidateDto(int Id, int MemberId, string Name, string? PhotoUrl, string? Statement, int PositionId, string PositionTitle);
public record AdminElectionDto(int Id, string Title, string? Description, ElectionPhase Phase, DateTime? AnnouncedOn, DateTime? NominationOpensOn, DateTime? NominationClosesOn, DateTime? ScrutinyOn, DateTime? WithdrawalClosesOn, DateTime? PollingOpensOn, DateTime? PollingClosesOn, DateTime? DeclaredOn, bool IsActive, IReadOnlyList<AdminElectionPositionDto> Positions, IReadOnlyList<AdminElectionCandidateDto> Candidates, int EligibleVoterCount, bool HasVoted, ElectionTieRule TieRule, string? BallotKeyFingerprint = null, IReadOnlyList<string>? MyPermissions = null, bool AdminHandedOver = false, bool TooFewApprovers = false, bool IsTest = false, ElectionFormDetailsDto? FormDetails = null, int PollingExtensionCount = 0, int? MaxPollingExtensions = null, int? MaxExtensionHours = null, int? NominationReopenDays = null);
// ConsentAt is the ER-10 time the candidate signed consent. It is null until recorded, and always null on the public list.
// CandidateName and PositionTitle also go out on the admin list only, so officials scrutinise by name, not by row ids.
public record NominationViewDto(int Id, int ElectionSeatId, int CandidateMemberId, NominationStatus Status, string Statement, DateTime? ConsentAt = null,
    string? CandidateName = null, string? PositionTitle = null, string? PhotoPath = null, NominationPhotoStatus PhotoStatus = NominationPhotoStatus.None);
public record ElectionResultDto(int ElectionSeatId, int NominationId, int VoteCount, bool IsElected, bool IsTie, bool IsUnopposed = false);

// Spec 023 FR-011 to FR-014: the member's ballot paper. HasVoted comes from SeatVote, so a
// reload or a second device shows the vote as cast. Places is how many names a seat takes.
// IsEligible is null until the voter roll is frozen. It only lets the screen warn early; CastBallotAsync checks the roll itself.
public record BallotViewDto(int ElectionId, string Title, ElectionPhase Phase, bool HasVoted, string? BallotKeyFingerprint, IReadOnlyList<BallotSeatViewDto> Seats,
    bool? IsEligible, string? IneligibilityReason);
public record BallotSeatViewDto(int SeatId, string PositionTitle, int Places, IReadOnlyList<BallotCandidateDto> Candidates);
public record BallotCandidateDto(int NominationId, string Name, string? PhotoUrl, string Statement);
// 84.52. The seats a member can be nominated for. The ballot has none until CandidateList.
public record ElectionSeatViewDto(int SeatId, string PositionTitle, int Places, DateTime? NominationsReopenedUntil = null);
public record ReopenNominationsResultDto(DateTime NominationsReopenedUntil);
// Public after the candidate list is finalized; proposer, seconder and consent data stay private.
public record PublicCandidateSeatDto(int SeatId, string PositionTitle, int Places, IReadOnlyList<BallotCandidateDto> Candidates);

// Spec 023 FR-017: the declared result. Abstentions on a seat are valid ballots that named
// nobody for it. Turnout is BallotsCast against EligibleVoters on the frozen roll.
// Spec 023 FR-033 (37.12i): the public board. No email, phone or user id on any member of it.
// Turnout is null while it must stay hidden. AuditHeadHash is set only once the election is Declared,
// and it is the hash of the Declared audit row.
public record ElectionBoardMemberDto(string PersonaName, string DisplayName, DateTime AcceptedAt);
public record ElectionBoardGroupDto(string GroupName, IReadOnlyList<ElectionBoardMemberDto> Members);
public record ElectionBoardTurnoutDto(int BallotsCast, int RollSize);
public record ElectionBoardDto(int Id, string Title, ElectionPhase Phase, bool IsTest, DateTime? AnnouncedOn, DateTime? NominationOpensOn, DateTime? NominationClosesOn,
    DateTime? ScrutinyOn, DateTime? WithdrawalClosesOn, DateTime? PollingOpensOn, DateTime? PollingClosesOn, DateTime? DeclaredOn,
    IReadOnlyList<ElectionBoardGroupDto> Groups, ElectionBoardTurnoutDto? Turnout, string? KeyFingerprint, string? AuditHeadHash);
public record ElectionAuditVerifyDto(bool Ok, int Entries, int? FirstBrokenSeq);
// 37.14n. What the QR code on a printed form confirms: the election and the form exist.
public record ElectionDocumentVerifyDto(string Reference, int ElectionId, string ElectionTitle, ElectionPhase Phase, string FormCode, string FormTitle);
// 37.14t. Printed is also the reply for a blank print, which has no PrintId.
public enum ElectionPrintOutcome { Printed, NotFound, WrongPhase }
public record ElectionPdfResult(ElectionPrintOutcome Outcome, byte[]? Pdf = null, Guid? PrintId = null);
// 37.14t. Who printed. The service names the role from the live appointment when there is one.
public record ElectionPrinter(int? UserId, IReadOnlyCollection<string> Roles);
// 37.14t. What the QR code on a filled form shows. The reader compares it with the paper.
public record ElectionFormPrintVerifyDto(Guid Id, string Reference, string ElectionTitle, string FormCode, string FormTitle,
    DateTime PrintedAt, string PrintedByRole, ElectionPhase PhaseAtPrint, string ContentHash, bool Revoked, DateTime? RevokedAt);
// 37.16i. One row of the officials' print-record list.
public record ElectionFormPrintRowDto(Guid Id, string FormCode, DateTime PrintedAt, string PrintedByRole, ElectionPhase PhaseAtPrint,
    DateTime? RevokedAt, string? RevokeReason);
public record ElectionFormPrintRevokeDto(
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(500, MinimumLength = 3),
        System.ComponentModel.DataAnnotations.RegularExpression(@"\s*(\S\s*){3,}", ErrorMessage = "Give a reason of at least 3 characters.")] string Reason);
public record ElectionAuditEntryDto(int Seq, DateTime At, int? ActorUserId, string Action, string DetailJson, string Hash);
public record OpenedSeatBallotsDto(int ElectionSeatId, IReadOnlyList<IReadOnlyList<int>> Ballots);
public record OpenedBallotsDto(int ElectionId, IReadOnlyList<OpenedSeatBallotsDto> Seats);
public record PublicElectionResultsDto(int ElectionId, string Title, ElectionPhase Phase, DateTime? DeclaredOn, int EligibleVoters, int BallotsCast, int SpoiledBallots, IReadOnlyList<PublicSeatResultDto> Seats);
public record PublicSeatResultDto(int SeatId, string PositionTitle, int Places, int Abstentions, IReadOnlyList<PublicCandidateResultDto> Candidates, bool IsUnopposed = false);
public record PaperCountDto(int Issued, int Unused, int Spoiled, int EnteredByUserId, DateTime EnteredAt, int? ApprovedByUserId, DateTime? ApprovedAt);
public record SavePaperCountRequest([Range(0, int.MaxValue)] int Issued, [Range(0, int.MaxValue)] int Unused, [Range(0, int.MaxValue)] int Spoiled);
public record PublicCandidateResultDto(int NominationId, string Name, int VoteCount, bool IsElected, bool IsTie);

// Spec 023 (37.12b).
public record ElectionPersonaDto(int Id, string Name, string GroupName, string Description, ElectionPermission Permissions, int MinCount, int? MaxCount, bool ShowOnPublicBoard, bool TakesOverFromAdmin, string DeclarationText, int SortOrder, bool IsActive);

public class SaveElectionPersonaDto : IValidatableObject
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = null!;

    [Required, MaxLength(100)]
    public string GroupName { get; set; } = null!;

    [Required, MaxLength(500)]
    public string Description { get; set; } = null!;

    public ElectionPermission Permissions { get; set; }

    [Range(0, int.MaxValue)]
    public int MinCount { get; set; }

    public int? MaxCount { get; set; }

    public bool ShowOnPublicBoard { get; set; }

    public bool TakesOverFromAdmin { get; set; }

    [Required, MaxLength(4000)]
    public string DeclarationText { get; set; } = null!;

    public int SortOrder { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MaxCount is int max && max < MinCount)
            yield return new ValidationResult("MaxCount cannot be less than MinCount.", new[] { nameof(MaxCount) });
    }
}

// Spec 023 (37.12d). Name either a member, or a name and email for someone outside the membership.
public class AppointDto : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int PersonaId { get; set; }

    [Range(1, int.MaxValue)]
    public int? MemberId { get; set; }

    [MaxLength(150)]
    public string? DisplayName { get; set; }

    [EmailAddress, MaxLength(256)]
    public string? Email { get; set; }

    [MaxLength(30)]
    public string? Phone { get; set; }

    // 37.13s. Only one live appointment per election may carry this.
    public bool IsReturningOfficer { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var hasContact = !string.IsNullOrWhiteSpace(DisplayName) || !string.IsNullOrWhiteSpace(Email);
        if (MemberId is not null && hasContact)
            yield return new ValidationResult("Give a member or a name and email, not both.", new[] { nameof(MemberId) });
        else if (MemberId is null && (string.IsNullOrWhiteSpace(DisplayName) || string.IsNullOrWhiteSpace(Email)))
            yield return new ValidationResult("A name and email are required when no member is chosen.", new[] { nameof(Email) });
    }
}

// 37.16e. An official's declared tie to a nomination. The relation is the enum's name or number.
public class DeclareConflictDto
{
    [Range(1, int.MaxValue)]
    public int AppointmentId { get; set; }

    [Range(1, int.MaxValue)]
    public int NominationId { get; set; }

    public ElectionConflictRelation Relation { get; set; }
}

public record ElectionConflictDto(int Id, int AppointmentId, string OfficialName, int NominationId, ElectionConflictRelation Relation, DateTime DeclaredAt);

public class AcceptAppointmentDto
{
    public bool AgreeToDeclaration { get; set; }
}

// FR-38. Says who is on the roll and why someone is not eligible. It never says who has voted.
public record VoterRollEntryDto(string? MembershipNumber, string FullName, bool IsEligible, string? IneligibilityReason, DateTime FrozenAt);

public class UnfreezeVoterRollDto
{
    [Required, MaxLength(400)]
    public string Reason { get; set; } = string.Empty;
}

public class AppointmentReasonDto
{
    [MaxLength(400)]
    public string? Reason { get; set; }
}

public record ElectionAppointmentDto(int Id, int ElectionId, string ElectionTitle, int PersonaId, string PersonaName, string DeclarationText, int UserId, int? MemberId, string DisplayName, string Email, string? Phone, DateTime AppointedAt, DateTime? AcceptedAt, DateTime? DeclarationSignedAt, DateTime? RevokedAt, string? RevokedReason, DateTime? ExpiresAt, bool IsLive, bool IsReturningOfficer);

// What /api/auth/me returns for each live appointment.
public record ElectionAppointmentSummaryDto(int ElectionId, string ElectionTitle, string PersonaName, ElectionPermission Permissions);

// Spec 023 (37.12f). KeyFingerprint is set only on a ReplaceBallotKey request, so the approver sees which key they approve.
// ApprovedAt is set only on an approved Count that has not run yet (37.13h).
public record ElectionApprovalDto(int Id, int ElectionId, ElectionApprovalAction Action, int RequestedByUserId, string RequestedBy, DateTime RequestedAt, DateTime ExpiresAt, string? KeyFingerprint, DateTime? ApprovedAt = null, int? ExecutedByUserId = null, bool RequestedByMe = false);

// 37.13v. The open SuperAdmin unlock of the frozen rules.
public record ElectionRulesUnlockDto(int Id, int OpenedByUserId, string OpenedBy, string Reason, DateTime OpenedAt, DateTime ExpiresAt);
// Minutes defaults to Constants.Elections.RulesUnlockDefaultMinutes.
public record OpenElectionRulesUnlockRequest(string Reason, int? Minutes = null);

// What a two-person step did. Pending is set when it was stored for a second person instead of run.
public record ElectionApprovalRunResult(bool Ran, string? Error, ElectionApprovalDto? Pending);

// What a count call did (37.13h): counted, failed, or stored for a second person.
public record ElectionCountRunResult(IReadOnlyList<ElectionResultDto>? Results, string? Error, ElectionApprovalDto? Pending);

public record RejectApprovalRequest(string? Reason);

// 37.12w. Key is an Elections.Readiness value; the client owns the wording. Attestation items are
// met by an official confirming them. An advisory item warns but does not stop polling.
public record ElectionReadinessItemDto(string Key, bool Met, bool Attestation = false, bool Advisory = false);
// Ready is true when every item that is not advisory is met.
public record ElectionReadinessDto(bool Ready, IReadOnlyList<ElectionReadinessItemDto> Items);
public record AttestReadinessRequest([System.ComponentModel.DataAnnotations.Required] string Condition);

// 37.14m. Fields the printed forms need that the setup screen does not ask for (ER-01, ER-02).
public record ElectionFormDetailsDto(DateTime? FinalListOn, DateTime? CampaignOpensOn, DateTime? CampaignClosesOn, DateTime? SilenceStartsAt, string? Venue, string? NoticeReference, DateTime? RecountWindowEndsOn);

// The whole set is sent each time. A field left empty is cleared.
public class UpdateElectionFormDetailsRequest : IValidatableObject
{
    public DateTime? FinalListOn { get; set; }
    public DateTime? CampaignOpensOn { get; set; }
    public DateTime? CampaignClosesOn { get; set; }
    public DateTime? SilenceStartsAt { get; set; }

    [MaxLength(300)]
    public string? Venue { get; set; }

    [MaxLength(100)]
    public string? NoticeReference { get; set; }

    public DateTime? RecountWindowEndsOn { get; set; }

    // 37.14d. Null leaves the OrgConfig default in force.
    [Range(0, int.MaxValue)]
    public int? MaxPollingExtensions { get; set; }
    [Range(1, int.MaxValue)]
    public int? MaxExtensionHours { get; set; }
    [Range(1, int.MaxValue)]
    public int? NominationReopenDays { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CampaignOpensOn is { } opens && CampaignClosesOn is { } closes && closes < opens)
            yield return new ValidationResult("The campaign cannot close before it opens.", new[] { nameof(CampaignClosesOn) });
    }
}

// ER-10. The time the candidate gave consent, taken from the signed form.
public class RecordConsentRequest
{
    [Required]
    public DateTime? ConsentAt { get; set; }
}

// ER-17. SetByUserId and SetAt show who last changed the tick.
public record ScrutinyCheckDto(ScrutinyCheckItem Item, bool IsChecked, int SetByUserId, DateTime SetAt);

public class SetScrutinyCheckRequest
{
    [EnumDataType(typeof(ScrutinyCheckItem))]
    public ScrutinyCheckItem Item { get; set; }

    public bool IsChecked { get; set; }
}

// ER-28, 28A and 28B. Figures is empty until the recount has been run.
public record RecountFigureDto(int NominationId, int VoteCount);
public record ElectionRecountDto(int Id, int ElectionSeatId, string PositionTitle, string ApplicantName, int? ApplicantMemberId, string Grounds, string? Explanation,
    DateTime ReceivedAt, bool? Allowed, string? DecisionReason, DateTime? DecidedAt, DateTime? RecountedAt, IReadOnlyList<RecountFigureDto> Figures);

public class RecordRecountRequest
{
    [Range(1, int.MaxValue)]
    public int ElectionSeatId { get; set; }

    [Required, MaxLength(150)]
    public string ApplicantName { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int? ApplicantMemberId { get; set; }

    [Required, MaxLength(2000)]
    public string Grounds { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string? Explanation { get; set; }

    // When the paper request was received. It may be earlier than the time it is entered.
    [Required]
    public DateTime? ReceivedAt { get; set; }
}

public class DecideRecountRequest : IValidatableObject
{
    public bool Allowed { get; set; }

    [MaxLength(2000)]
    public string? Reason { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Allowed && string.IsNullOrWhiteSpace(Reason))
            yield return new ValidationResult("Give the reason a recount is refused.", new[] { nameof(Reason) });
    }
}

public class RecordRecountFiguresRequest
{
    [Required, MinLength(1)]
    public List<RecountFigureInput> Figures { get; set; } = new();
}

public class RecountFigureInput
{
    [Range(1, int.MaxValue)]
    public int NominationId { get; set; }

    [Range(0, int.MaxValue)]
    public int VoteCount { get; set; }
}

// 37.14f. An election whose ballot data is old enough to purge.
public record ElectionPurgeCandidateDto(int ElectionId, string Title, DateTime DeclaredOn);

// What the purge record keeps. The ballot figures let the public results read the same after the
// ballot rows are gone. BallotsPerSeat is keyed by ElectionSeatId and leaves spoiled ballots out.
public record ElectionPurgeSummary(int BallotsCast, int Spoiled, Dictionary<int, int> BallotsPerSeat, Dictionary<string, int> RowsDeleted, string AuditChainHead);

public record ElectionPurgeRecordDto(int ElectionId, string Title, DateTime? DeclaredOn, int RequestedByUserId, string RequestedBy, int ApprovedByUserId, string ApprovedBy, DateTime PurgedAt, ElectionPurgeSummary Summary);
