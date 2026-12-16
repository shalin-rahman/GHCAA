using static GHCAA.Domain.Enums;

namespace GHCAA.Domain.Models;

public class Election
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public int ECPeriodId { get; set; }
    public ElectionPhase Phase { get; set; } = ElectionPhase.Announced;
    public DateTime AnnouncedOn { get; set; }
    public DateTime NominationOpensOn { get; set; }
    public DateTime NominationClosesOn { get; set; }
    public DateTime? ScrutinyOn { get; set; }
    public DateTime? WithdrawalClosesOn { get; set; }
    public DateTime PollingOpensOn { get; set; }
    public DateTime PollingClosesOn { get; set; }
    public DateTime? DeclaredOn { get; set; }
    // 37.14m. Printed on the notice and calendar (ER-01, ER-02). Silence runs from SilenceStartsAt
    // until polling closes, so it has no end date of its own.
    public DateTime? FinalListOn { get; set; }
    public DateTime? CampaignOpensOn { get; set; }
    public DateTime? CampaignClosesOn { get; set; }
    public DateTime? SilenceStartsAt { get; set; }
    public string? Venue { get; set; }
    public string? NoticeReference { get; set; }
    // The ballot key may not be recorded as destroyed until this has passed.
    public DateTime? RecountWindowEndsOn { get; set; }
    public ElectionTieRule TieRule { get; set; } = ElectionTieRule.DrawingLots;
    // Spec 023 FR-047 (37.13d). A rehearsal run. Public reads hide it and Declare writes no ECMember rows.
    public bool IsTest { get; set; }
    // The returning officer's public key (SPKI, base64). Choices are sealed under it at cast and
    // only the officer's private key, brought to the count, opens them.
    public string? BallotPublicKey { get; set; }
    public string? BallotKeyFingerprint { get; set; }
    // Which BallotSeal format this election's ballots use. Elections that existed before the
    // version 2 format were set to 1 by the migration, so their ballots still open.
    public int BallotSealVersion { get; set; } = Constants.Elections.BallotSealVersion;
    // 37.14d. How many times polling has been extended. Counted against MaxPollingExtensions.
    public int PollingExtensionCount { get; set; }
    // Limits for this election alone. Null means the OrgConfig default applies. A value above the
    // default is refused when it is saved.
    public int? MaxPollingExtensions { get; set; }
    public int? MaxExtensionHours { get; set; }
    public int? NominationReopenDays { get; set; }
    public bool IsActive { get; set; } = true;
    public int CreatedBy { get; set; }
    public ECPeriod? ECPeriod { get; set; }
    public ICollection<ElectionSeat> Seats { get; set; } = new List<ElectionSeat>();
    public ICollection<ElectionAppointment> Appointments { get; set; } = new List<ElectionAppointment>();
    public ICollection<VoterRoll> VoterRoll { get; set; } = new List<VoterRoll>();
}

public class ElectionSeat
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    // 95.2: EcPosition.Id.
    public int Position { get; set; }
    public int SeatCount { get; set; } = 1;
    // Nominations for this seat stay open until this time after the election reopened them.
    public DateTime? NominationsReopenedUntil { get; set; }
    public Election? Election { get; set; }
    public EcPosition? EcPosition { get; set; }
    public ICollection<Nomination> Nominations { get; set; } = new List<Nomination>();
}

// Spec 023 (37.12d). One person holding one persona on one election. The person always has a
// User row; MemberId is set only when they are also a member. DisplayName and Email are copied
// at appointment time so the record still reads correctly if the member changes their details.
public class ElectionAppointment
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    public int PersonaId { get; set; }
    public int UserId { get; set; }
    public int? MemberId { get; set; }
    public string DisplayName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Phone { get; set; }
    public int AppointedByUserId { get; set; }
    public DateTime AppointedAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? DeclarationSignedAt { get; set; }
    public string? DeclarationTextSnapshot { get; set; }
    public string? SignedFromIp { get; set; }
    public DateTime? RevokedAt { get; set; }
    public int? RevokedByUserId { get; set; }
    public string? RevokedReason { get; set; }
    public DateTime? ExpiresAt { get; set; }
    // 37.13s. Code that needs the Returning Officer reads this flag, never the persona name.
    public bool IsReturningOfficer { get; set; }
    public Election? Election { get; set; }
    public ElectionPersona? Persona { get; set; }
    public User? User { get; set; }

    // Only a live appointment grants anything. Keep this in step with LiveAt below, which is the
    // same rule written so EF can translate it to SQL.
    public bool IsLive(DateTime now) =>
        AcceptedAt != null && DeclarationSignedAt != null && RevokedAt == null && (ExpiresAt == null || ExpiresAt > now);

    public static System.Linq.Expressions.Expression<Func<ElectionAppointment, bool>> LiveAt(DateTime now) =>
        a => a.AcceptedAt != null && a.DeclarationSignedAt != null && a.RevokedAt == null && (a.ExpiresAt == null || a.ExpiresAt > now);

    // Use after LiveAt. The persona must be active and grant Approve.
    public static readonly System.Linq.Expressions.Expression<Func<ElectionAppointment, bool>> GrantsApprove =
        a => a.Persona!.IsActive && (a.Persona.Permissions & ElectionPermission.Approve) == ElectionPermission.Approve;
}

// Spec 023 (37.12f). A sensitive step held until a second person with Approve agrees. The row
// itself records who asked, who decided and when. PayloadJson carries what the step needs, such as
// the new ballot key, so the approver sees exactly what they approve.
public class ElectionApproval
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    public ElectionApprovalAction Action { get; set; }
    public string? PayloadJson { get; set; }
    public int RequestedByUserId { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public int? RejectedByUserId { get; set; }
    public DateTime? RejectedAt { get; set; }
    public string? RejectReason { get; set; }
    public DateTime? ExecutedAt { get; set; }
    // Count only (37.13h). Approving a count does not run it, because the key is never stored.
    // The count claims the approved row by setting this, so one approval allows one count.
    public DateTime? ConsumedAt { get; set; }
    // 37.13m. Who ran the count. Set and cleared with ConsumedAt, so a failed count leaves none.
    public int? ExecutedByUserId { get; set; }
    // 37.13w. Set while the row can still block a new request for the same step, and unique, so two
    // requests sent at once cannot both be stored. Cleared when the row is rejected, runs or expires.
    public string? OpenKey { get; set; }
    public Election? Election { get; set; }

    public bool IsOpenAt(DateTime now) => ExecutedAt == null && RejectedAt == null && ExpiresAt > now;

    // The migration that backfills OpenKey builds the same string in SQL. Change both together.
    public static string KeyFor(int electionId, ElectionApprovalAction action, int? appointmentId = null) =>
        appointmentId is null ? $"{electionId}:{(int)action}" : $"{electionId}:{(int)action}:{appointmentId}";
}

public class VoterRoll
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    public int MemberId { get; set; }
    public bool IsEligible { get; set; }
    public string? IneligibilityReason { get; set; }
    public DateTime FrozenAt { get; set; }
    public DateTime? VotedAt { get; set; }
    public Election? Election { get; set; }
    public Member? Member { get; set; }
}

public class Nomination
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    public int ElectionSeatId { get; set; }
    public int CandidateMemberId { get; set; }
    public int ProposerMemberId { get; set; }
    public int SeconderMemberId { get; set; }
    public string Statement { get; set; } = null!;
    public string? PhotoPath { get; set; }
    // 37.16h. Set only through the photo upload route; the ballot falls back to the profile photo until Approved.
    public NominationPhotoStatus PhotoStatus { get; set; } = NominationPhotoStatus.None;
    // The official who approved or rejected the photo, and when.
    public int? PhotoApprovedByUserId { get; set; }
    public DateTime? PhotoApprovedAt { get; set; }
    public NominationStatus Status { get; set; } = NominationStatus.Submitted;
    public DateTime SubmittedAt { get; set; }
    public DateTime? WithdrawnAt { get; set; }
    // Spec 023 FR-046 (37.13b). Place on the ballot within the seat, set once when the election
    // enters CandidateList. Null for nominations made before that change.
    public int? BallotOrder { get; set; }
    // 37.14m. When the candidate consented (ER-10). Null on nominations made before the field
    // existed, which print "not recorded".
    public DateTime? ConsentAt { get; set; }
    public Election? Election { get; set; }
    public ElectionSeat? ElectionSeat { get; set; }
    public ICollection<NominationScrutinyCheck> ScrutinyChecks { get; set; } = new List<NominationScrutinyCheck>();
}

public class ScrutinyDecision
{
    public int Id { get; set; }
    public int NominationId { get; set; }
    public int DecidedByUserId { get; set; }
    public bool Accepted { get; set; }
    public string? Reason { get; set; }
    public DateTime DecidedAt { get; set; }
}

// 37.14m. One row per check per nomination, kept when unticked so the sheet (ER-17) still shows
// who last changed it. Any commissioner may tick; the Chief still decides acceptance.
public class NominationScrutinyCheck
{
    public int Id { get; set; }
    public int NominationId { get; set; }
    public ScrutinyCheckItem Item { get; set; }
    public bool IsChecked { get; set; }
    public int SetByUserId { get; set; }
    public DateTime SetAt { get; set; }
}

// 37.14m. One recount request per filing (ER-28), its decision (ER-28A) and, when allowed, the
// recounted figures that ER-28B prints beside the stored result.
public class ElectionRecountRequest
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    public int ElectionSeatId { get; set; }
    public string ApplicantName { get; set; } = null!;
    public int? ApplicantMemberId { get; set; }
    public string Grounds { get; set; } = null!;
    public string? Explanation { get; set; }
    public DateTime ReceivedAt { get; set; }
    public int RecordedByUserId { get; set; }
    public bool? Allowed { get; set; }
    public string? DecisionReason { get; set; }
    public int? DecidedByUserId { get; set; }
    public DateTime? DecidedAt { get; set; }
    public DateTime? RecountedAt { get; set; }
    public int? RecountedByUserId { get; set; }
    public Election? Election { get; set; }
    public ICollection<ElectionRecountFigure> Figures { get; set; } = new List<ElectionRecountFigure>();
}

// 37.14t. One row per filled form printed. The QR code holds only the random Id; the verify page
// shows the rest so a reader can compare it with the paper. ContentHash covers what the form
// prints except the print time and the Id, so two prints of unchanged records share a hash.
public class ElectionFormPrint
{
    public Guid Id { get; set; }
    public int ElectionId { get; set; }
    public string FormCode { get; set; } = null!;
    public string ContentHash { get; set; } = null!;
    public DateTime PrintedAt { get; set; }
    public int? PrintedByUserId { get; set; }
    public string PrintedByRole { get; set; } = null!;
    public ElectionPhase PhaseAtPrint { get; set; }
    public DateTime? RevokedAt { get; set; }
    public int? RevokedByUserId { get; set; }
    public string? RevokeReason { get; set; }
    public Election? Election { get; set; }
}

public class ElectionRecountFigure
{
    public int Id { get; set; }
    public int RecountRequestId { get; set; }
    public int NominationId { get; set; }
    public int VoteCount { get; set; }
}

// Ballot and BallotVote hold what was voted, never who voted. Keys are random GUIDs set in
// code and there is no time column, so neither key order nor a timestamp can be matched to a
// SeatVote row. Rows arrive here only at the count, all at once and shuffled.
public class Ballot
{
    public Guid Id { get; set; }
    public int ElectionId { get; set; }
    public bool IsSpoiled { get; set; }
    public Election? Election { get; set; }
    public ICollection<BallotVote> Votes { get; set; } = new List<BallotVote>();
}

// One row per chosen candidate. A seat with no row on a ballot is an abstention.
public class BallotVote
{
    public Guid Id { get; set; }
    public Guid BallotId { get; set; }
    public int ElectionSeatId { get; set; }
    public int NominationId { get; set; }
    public Ballot? Ballot { get; set; }
}

// Holding row written in the same transaction as the voter's SeatVote rows. It has no member
// and no time column. SealedChoices can only be opened with the returning officer's private
// key, and the row is deleted at the count.
public class PendingBallot
{
    public Guid Id { get; set; }
    public int ElectionId { get; set; }
    public string SealedChoices { get; set; } = null!;
}

// The tracking codes handed to voters. They sit apart from the ballots, so a receipt shows a
// ballot was received but cannot be matched to the choices on it.
public class BallotReceipt
{
    public Guid Id { get; set; }
    public int ElectionId { get; set; }
    public string TrackingCode { get; set; } = null!;
}

public class SeatVote
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    public int ElectionSeatId { get; set; }
    public int MemberId { get; set; }
    public DateTime VotedAt { get; set; }
    public Election? Election { get; set; }
}

public class ElectionResult
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    public int ElectionSeatId { get; set; }
    public int NominationId { get; set; }
    public int VoteCount { get; set; }
    public bool IsElected { get; set; }
    public bool IsTie { get; set; }
}

// Spec 023 FR-039 (37.13v). A SuperAdmin opens this to change frozen rules when something has gone
// wrong. It covers the whole site, closes by itself at ExpiresAt, and any SuperAdmin can close it
// early. Every change it lets through is logged with its id and reason.
public class ElectionRulesUnlock
{
    public int Id { get; set; }
    public int OpenedByUserId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime OpenedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int? ClosedByUserId { get; set; }
    public DateTime? ClosedAt { get; set; }

    public bool IsOpenAt(DateTime now) => ClosedAt == null && ExpiresAt > now;
}

// Spec 023 FR-048 (37.13a). One link in an election's hash chain. It never holds a voter. Hash is
// SHA-256 over the previous hash, Seq, At, Action and DetailJson, so a changed or removed row shows.
public class ElectionAuditEntry
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    public int Seq { get; set; }
    public DateTime At { get; set; }
    public int? ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string DetailJson { get; set; } = "{}";
    public string PrevHash { get; set; } = string.Empty;
    public string Hash { get; set; } = string.Empty;
}

// 37.14d. A commissioner's declared relation to a candidate or to the people who backed one. Written
// before the commissioner acts on that nomination.
public class ElectionConflictDeclaration
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public int NominationId { get; set; }
    public ElectionConflictRelation Relation { get; set; }
    public int DeclaredByUserId { get; set; }
    public DateTime DeclaredAt { get; set; }
}

// 37.14d. One holder of a copy of the ballot key. The key itself is never stored; the row records
// that a copy was handed over, confirmed and later destroyed.
public class ElectionKeyCopy
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    public int HolderAppointmentId { get; set; }
    public DateTime RecordedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? DestroyedAt { get; set; }
}

// 37.14d. The paper ballot figures entered at the count, held for a second person to approve.
public class ElectionPaperCount
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    public int Issued { get; set; }
    public int Unused { get; set; }
    public int Spoiled { get; set; }
    public int EnteredByUserId { get; set; }
    public DateTime EnteredAt { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
}

// 37.14f. Kept after an election's rows are purged. The foreign key restricts deletion, so the
// election row itself cannot be removed while this record exists.
public class ElectionPurgeRecord
{
    public int Id { get; set; }
    public int ElectionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime? DeclaredOn { get; set; }
    public int RequestedByUserId { get; set; }
    public int ApprovedByUserId { get; set; }
    public DateTime PurgedAt { get; set; }
    public string SummaryJson { get; set; } = "{}";
}
