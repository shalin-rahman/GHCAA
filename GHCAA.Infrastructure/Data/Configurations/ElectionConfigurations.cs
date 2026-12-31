using GHCAA.Domain;
using GHCAA.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GHCAA.Infrastructure.Data.Configurations;

public sealed class ElectionConfiguration : IEntityTypeConfiguration<Election>
{
    public void Configure(EntityTypeBuilder<Election> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.BallotPublicKey).HasMaxLength(2000);
        b.Property(x => x.BallotKeyFingerprint).HasMaxLength(64);
        b.Property(x => x.IsTest).HasDefaultValue(false);
        b.Property(x => x.Venue).HasMaxLength(300);
        b.Property(x => x.NoticeReference).HasMaxLength(100);
        b.HasIndex(x => new { x.ECPeriodId, x.IsActive });
        // 37.1t. One election per EC period unless the older one is archived. CreateAsync checks
        // first; this stops two admins who create at the same moment. The filter is stored as the
        // number 9, so reordering ElectionPhase needs a migration that rebuilds this index.
        // A rehearsal (IsTest) is left out so it cannot block the real election.
        b.HasIndex(x => x.ECPeriodId).IsUnique().HasFilter($"\"Phase\" <> {(int)Enums.ElectionPhase.Archived} AND NOT \"IsTest\"")
            .HasDatabaseName(Constants.Elections.LiveIndexName);
        b.HasOne(x => x.ECPeriod).WithMany().HasForeignKey(x => x.ECPeriodId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ElectionSeatConfiguration : IEntityTypeConfiguration<ElectionSeat>
{
    public void Configure(EntityTypeBuilder<ElectionSeat> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ElectionId, x.Position }).IsUnique();
        b.HasOne(x => x.Election).WithMany(x => x.Seats).HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.EcPosition).WithMany().HasForeignKey(x => x.Position).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ElectionAppointmentConfiguration : IEntityTypeConfiguration<ElectionAppointment>
{
    public void Configure(EntityTypeBuilder<ElectionAppointment> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.DisplayName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(30);
        b.Property(x => x.DeclarationTextSnapshot).HasMaxLength(4000);
        b.Property(x => x.SignedFromIp).HasMaxLength(64);
        b.Property(x => x.RevokedReason).HasMaxLength(500);
        // Quoted identifiers, so the same filter works on Postgres and on the Sqlite test database.
        b.HasIndex(x => new { x.ElectionId, x.PersonaId, x.UserId }).IsUnique().HasFilter("\"RevokedAt\" IS NULL");
        // One live Returning Officer per election. A revoked one frees the slot.
        b.HasIndex(x => x.ElectionId).IsUnique().HasFilter("\"IsReturningOfficer\" = true AND \"RevokedAt\" IS NULL")
            .HasDatabaseName("IX_ElectionAppointments_ElectionId_ReturningOfficer");
        b.HasIndex(x => x.UserId);
        // EF warning 10622 asks for a filter on User.IsArchived (ignored globally in DependencyInjection). Adding it would hide an archived user's
        // appointment from admins, who still need to see and revoke it. Instead no appointment query
        // includes x.User, and ElectionAccessService drops archived users' appointments itself (94.5).
        b.HasOne(x => x.Election).WithMany(x => x.Appointments).HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Persona).WithMany().HasForeignKey(x => x.PersonaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Member>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ElectionApprovalConfiguration : IEntityTypeConfiguration<ElectionApproval>
{
    public void Configure(EntityTypeBuilder<ElectionApproval> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.PayloadJson).HasMaxLength(8000);
        b.Property(x => x.RejectReason).HasMaxLength(500);
        b.HasIndex(x => new { x.ElectionId, x.Action, x.ExecutedAt, x.RejectedAt });
        b.Property(x => x.OpenKey).HasMaxLength(64);
        b.HasIndex(x => x.OpenKey).IsUnique();
        b.HasOne(x => x.Election).WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.RequestedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.ApprovedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.RejectedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.ExecutedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ElectionRulesUnlockConfiguration : IEntityTypeConfiguration<ElectionRulesUnlock>
{
    public void Configure(EntityTypeBuilder<ElectionRulesUnlock> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Reason).HasMaxLength(Constants.Elections.RulesUnlockReasonMaxLength).IsRequired();
        b.HasIndex(x => new { x.ClosedAt, x.ExpiresAt });
        b.HasOne<User>().WithMany().HasForeignKey(x => x.OpenedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.ClosedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class VoterRollConfiguration : IEntityTypeConfiguration<VoterRoll>
{
    public void Configure(EntityTypeBuilder<VoterRoll> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.IneligibilityReason).HasMaxLength(500);
        b.HasIndex(x => new { x.ElectionId, x.MemberId }).IsUnique();
        b.HasOne(x => x.Election).WithMany(x => x.VoterRoll).HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Cascade);
        // Do not add a filter on Member.IsArchived here (EF warning 10622 suggests it). An archived
        // member's row would drop out of the roll and the turnout counts, changing a published result.
        // No query includes x.Member, so the rows stay. The warning is ignored globally in DependencyInjection.
        b.HasOne(x => x.Member).WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class NominationConfiguration : IEntityTypeConfiguration<Nomination>
{
    public void Configure(EntityTypeBuilder<Nomination> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Statement).HasMaxLength(4000).IsRequired();
        // 37.16h: a photo decision must not land on a photo uploaded after the official read it.
        b.Property(x => x.PhotoPath).IsConcurrencyToken();
        b.Property(x => x.PhotoStatus).IsConcurrencyToken();
        b.HasOne(x => x.Election).WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.ElectionSeat).WithMany(x => x.Nominations).HasForeignKey(x => x.ElectionSeatId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ElectionSeatId, x.CandidateMemberId }).IsUnique();
    }
}

public sealed class ScrutinyDecisionConfiguration : IEntityTypeConfiguration<ScrutinyDecision>
{
    public void Configure(EntityTypeBuilder<ScrutinyDecision> b)
    {
        b.HasKey(x => x.Id);
        b.HasOne<Nomination>().WithMany().HasForeignKey(x => x.NominationId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.DecidedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class NominationScrutinyCheckConfiguration : IEntityTypeConfiguration<NominationScrutinyCheck>
{
    public void Configure(EntityTypeBuilder<NominationScrutinyCheck> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.NominationId, x.Item }).IsUnique();
        b.HasOne<Nomination>().WithMany(x => x.ScrutinyChecks).HasForeignKey(x => x.NominationId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.SetByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ElectionRecountRequestConfiguration : IEntityTypeConfiguration<ElectionRecountRequest>
{
    public void Configure(EntityTypeBuilder<ElectionRecountRequest> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.ApplicantName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Grounds).HasMaxLength(2000).IsRequired();
        b.Property(x => x.Explanation).HasMaxLength(4000);
        b.Property(x => x.DecisionReason).HasMaxLength(2000);
        b.HasIndex(x => new { x.ElectionId, x.ElectionSeatId });
        b.HasOne(x => x.Election).WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<ElectionSeat>().WithMany().HasForeignKey(x => x.ElectionSeatId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Member>().WithMany().HasForeignKey(x => x.ApplicantMemberId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.RecordedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.DecidedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.RecountedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ElectionFormPrintConfiguration : IEntityTypeConfiguration<ElectionFormPrint>
{
    public void Configure(EntityTypeBuilder<ElectionFormPrint> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.FormCode).HasMaxLength(16).IsRequired();
        b.Property(x => x.ContentHash).HasMaxLength(64).IsRequired();
        b.Property(x => x.PrintedByRole).HasMaxLength(100).IsRequired();
        b.Property(x => x.RevokeReason).HasMaxLength(500);
        // Two officials revoking at once: the second save fails instead of overwriting the first.
        b.Property(x => x.RevokedAt).IsConcurrencyToken();
        b.HasIndex(x => new { x.ElectionId, x.FormCode });
        b.HasOne(x => x.Election).WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.PrintedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.RevokedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ElectionRecountFigureConfiguration : IEntityTypeConfiguration<ElectionRecountFigure>
{
    public void Configure(EntityTypeBuilder<ElectionRecountFigure> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.RecountRequestId, x.NominationId }).IsUnique();
        b.HasOne<ElectionRecountRequest>().WithMany(x => x.Figures).HasForeignKey(x => x.RecountRequestId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Nomination>().WithMany().HasForeignKey(x => x.NominationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BallotConfiguration : IEntityTypeConfiguration<Ballot>
{
    public void Configure(EntityTypeBuilder<Ballot> b)
    {
        b.HasKey(x => x.Id);
        // Npgsql makes time-ordered GUIDs by default, which would put the vote order back into
        // the key. The service sets a random Guid.NewGuid() instead.
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => x.ElectionId);
        b.HasOne(x => x.Election).WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class BallotVoteConfiguration : IEntityTypeConfiguration<BallotVote>
{
    public void Configure(EntityTypeBuilder<BallotVote> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.BallotId, x.ElectionSeatId, x.NominationId }).IsUnique();
        b.HasOne(x => x.Ballot).WithMany(x => x.Votes).HasForeignKey(x => x.BallotId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<ElectionSeat>().WithMany().HasForeignKey(x => x.ElectionSeatId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Nomination>().WithMany().HasForeignKey(x => x.NominationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class PendingBallotConfiguration : IEntityTypeConfiguration<PendingBallot>
{
    public void Configure(EntityTypeBuilder<PendingBallot> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.SealedChoices).IsRequired();
        b.HasIndex(x => x.ElectionId);
        b.HasOne<Election>().WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class BallotReceiptConfiguration : IEntityTypeConfiguration<BallotReceipt>
{
    public void Configure(EntityTypeBuilder<BallotReceipt> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.TrackingCode).HasMaxLength(80).IsRequired();
        b.HasIndex(x => new { x.ElectionId, x.TrackingCode }).IsUnique();
        b.HasOne<Election>().WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class SeatVoteConfiguration : IEntityTypeConfiguration<SeatVote>
{
    public void Configure(EntityTypeBuilder<SeatVote> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ElectionId, x.ElectionSeatId, x.MemberId }).IsUnique();
        b.HasOne(x => x.Election).WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<ElectionSeat>().WithMany().HasForeignKey(x => x.ElectionSeatId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ElectionResultConfiguration : IEntityTypeConfiguration<ElectionResult>
{
    public void Configure(EntityTypeBuilder<ElectionResult> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ElectionId, x.ElectionSeatId, x.NominationId }).IsUnique();
        b.HasOne<Election>().WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ElectionAuditEntryConfiguration : IEntityTypeConfiguration<ElectionAuditEntry>
{
    public void Configure(EntityTypeBuilder<ElectionAuditEntry> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Action).HasMaxLength(100).IsRequired();
        b.Property(x => x.DetailJson).IsRequired();
        b.Property(x => x.PrevHash).HasMaxLength(64).IsRequired();
        b.Property(x => x.Hash).HasMaxLength(64).IsRequired();
        b.HasIndex(x => new { x.ElectionId, x.Seq }).IsUnique();
        // 37.13e. A key is destroyed once per election. The service checks first and holds a lock;
        // this stops a second API instance that records at the same moment.
        b.HasIndex(x => new { x.ElectionId, x.Action }).IsUnique()
            .HasFilter($"\"Action\" = '{Constants.Elections.AuditActions.KeyDestroyed}'")
            .HasDatabaseName("IX_ElectionAuditEntries_KeyDestroyed_Once");
        // 37.14d. Restrict, so deleting an election cannot take its chain with it.
        b.HasOne<Election>().WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ElectionConflictDeclarationConfiguration : IEntityTypeConfiguration<ElectionConflictDeclaration>
{
    public void Configure(EntityTypeBuilder<ElectionConflictDeclaration> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => x.NominationId);
        b.HasIndex(x => new { x.AppointmentId, x.NominationId, x.Relation }).IsUnique();
        b.HasOne<ElectionAppointment>().WithMany().HasForeignKey(x => x.AppointmentId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Nomination>().WithMany().HasForeignKey(x => x.NominationId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.DeclaredByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ElectionKeyCopyConfiguration : IEntityTypeConfiguration<ElectionKeyCopy>
{
    public void Configure(EntityTypeBuilder<ElectionKeyCopy> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => x.ElectionId);
        // One copy per holder per election.
        b.HasIndex(x => new { x.ElectionId, x.HolderAppointmentId }).IsUnique();
        b.HasOne<Election>().WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<ElectionAppointment>().WithMany().HasForeignKey(x => x.HolderAppointmentId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ElectionPaperCountConfiguration : IEntityTypeConfiguration<ElectionPaperCount>
{
    public void Configure(EntityTypeBuilder<ElectionPaperCount> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => x.ElectionId);
        // Every entry moves EnteredAt and every approval sets ApprovedAt, so a stale write fails.
        b.Property(x => x.EnteredAt).IsConcurrencyToken();
        b.Property(x => x.ApprovedAt).IsConcurrencyToken();
        b.HasOne<Election>().WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.EnteredByUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.ApprovedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ElectionPurgeRecordConfiguration : IEntityTypeConfiguration<ElectionPurgeRecord>
{
    public void Configure(EntityTypeBuilder<ElectionPurgeRecord> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.SummaryJson).IsRequired();
        b.HasIndex(x => x.ElectionId).IsUnique();
        b.HasOne<Election>().WithMany().HasForeignKey(x => x.ElectionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.RequestedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.ApprovedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ElectionPersonaConfiguration : IEntityTypeConfiguration<ElectionPersona>
{
    public void Configure(EntityTypeBuilder<ElectionPersona> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.GroupName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.DeclarationText).HasMaxLength(4000).IsRequired();
        b.HasIndex(x => x.Name).IsUnique();
    }
}
